using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

internal sealed class ImportColumn {
    public string Name, Signature;
    public bool Required, HasDefault;
}
internal sealed class ImportTable {
    public string Name;
    public List<ImportColumn> Columns=new List<ImportColumn>();
    public List<string> Keys=new List<string>();
    public List<string> Warnings=new List<string>();
}
internal sealed class ImportResult {
    public string Table, Status;
    public List<string> Warnings=new List<string>();
    public long Inserted, Updated, Skipped;
}
internal sealed class ImportUncertainException : Exception {
    public ImportUncertainException(string message,Exception inner):base(message,inner){}
}
internal static class DataImportEngine {
    static Assembly provider;
    static readonly object providerLock=new object();
    internal static void SelfTest() {
        using(var resource=typeof(DataImportEngine).Assembly.GetManifestResourceStream("FirebirdClient.dll")) {
            if(resource==null||resource.Length==0)throw new InvalidOperationException("Driver ausente.");
            using(var bytes=new MemoryStream()){resource.CopyTo(bytes);Assembly.Load(bytes.ToArray()).GetType("FirebirdSql.Data.FirebirdClient.FbConnection",true);}
        }
        var a=new ImportTable{Name="TEST"};a.Keys.Add("ID");a.Columns.Add(new ImportColumn{Name="ID",Signature="8",Required=true});
        a.Columns.Add(new ImportColumn{Name="SOURCE_ONLY",Signature="8"});
        var b=new ImportTable{Name="TEST"};b.Keys.Add("ID");b.Columns.Add(new ImportColumn{Name="ID",Signature="8",Required=true});
        var plan=Compatible(a,b);
        if(plan.Columns.Count!=1||plan.Warnings.Count!=1)throw new InvalidOperationException("Mapeamento inválido.");
    }
    public static string Quote(string name) { return "\"" + name.Replace("\"","\"\"") + "\""; }
    static DbConnection Connect(string database,string password) {
        lock(providerLock) {
            if(provider==null) {
                using(Stream resource=typeof(DataImportEngine).Assembly.GetManifestResourceStream("FirebirdClient.dll")) {
                    if(resource!=null) { using(var bytes=new MemoryStream()){resource.CopyTo(bytes);provider=Assembly.Load(bytes.ToArray());} }
                }
                if(provider==null)provider=Assembly.LoadFrom(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"FirebirdSql.Data.FirebirdClient.dll"));
            }
        }
        string target=MainForm.FirebirdConnectionTarget(database);
        int colon=target.IndexOf(':');
        if(colon<=0)throw new ArgumentException("Informe o caminho ou alias do banco Firebird.");
        string host=target.Substring(0,colon),path=target.Substring(colon+1);
        int port=3050;int slash=host.IndexOf('/');
        if(slash>=0){port=Int32.Parse(host.Substring(slash+1));host=host.Substring(0,slash);}
        var builder=new DbConnectionStringBuilder();
        builder["DataSource"]=host;builder["Port"]=port;builder["Database"]=path;
        builder["User ID"]="SYSDBA";builder["Password"]=password;builder["Charset"]="UTF8";
        builder["Pooling"]=false;
        var connection=(DbConnection)Activator.CreateInstance(provider.GetType("FirebirdSql.Data.FirebirdClient.FbConnection",true),builder.ConnectionString);
        try {connection.Open();return connection;}catch {connection.Dispose();throw;}
    }
    static DbCommand Command(DbConnection c,DbTransaction tx,string sql) {
        var cmd=c.CreateCommand();cmd.Transaction=tx;cmd.CommandText=sql;return cmd;
    }
    static void Parameter(DbCommand cmd,string name,object value) {
        var p=cmd.CreateParameter();p.ParameterName=name;p.Value=value??DBNull.Value;cmd.Parameters.Add(p);
    }
    static DataTable Read(DbConnection c,DbTransaction tx,string sql,string name) {
        using(var cmd=Command(c,tx,sql)){
            if(name!=null)Parameter(cmd,"@name",name);
            using(var reader=cmd.ExecuteReader()){var table=new DataTable();table.Load(reader);return table;}
        }
    }
    static string S(DataRow row,string col) {return Convert.ToString(row[col]).TrimEnd();}
    public static List<string> ListTables(string database,string password) {
        using(var c=Connect(database,password))
        using(var tx=c.BeginTransaction(IsolationLevel.ReadCommitted)) {
            var data=Read(c,tx,"SELECT TRIM(RDB$RELATION_NAME) AS N FROM RDB$RELATIONS WHERE COALESCE(RDB$SYSTEM_FLAG,0)=0 AND RDB$VIEW_BLR IS NULL AND COALESCE(RDB$RELATION_TYPE,0)=0 ORDER BY RDB$RELATION_NAME",null);
            return data.Rows.Cast<DataRow>().Select(r=>S(r,"N")).ToList();
        }
    }
    static ImportTable Describe(DbConnection c,DbTransaction tx,string name) {
        var table=new ImportTable{Name=name};
        var fields=Read(c,tx,@"SELECT TRIM(R.RDB$FIELD_NAME) AS N, F.RDB$FIELD_TYPE AS T,
            F.RDB$FIELD_SUB_TYPE AS ST, F.RDB$FIELD_LENGTH AS L, F.RDB$FIELD_SCALE AS SC,
            F.RDB$CHARACTER_SET_ID AS CS, F.RDB$CHARACTER_LENGTH AS CL,
            F.RDB$FIELD_PRECISION AS FP, COALESCE(R.RDB$COLLATION_ID,F.RDB$COLLATION_ID,0) AS CI,
            COALESCE(R.RDB$NULL_FLAG,F.RDB$NULL_FLAG,0) AS NN,
            CASE WHEN R.RDB$DEFAULT_VALUE IS NOT NULL OR F.RDB$DEFAULT_VALUE IS NOT NULL THEN 1 ELSE 0 END AS HD
            FROM RDB$RELATION_FIELDS R JOIN RDB$FIELDS F ON F.RDB$FIELD_NAME=R.RDB$FIELD_SOURCE
            JOIN RDB$RELATIONS T ON T.RDB$RELATION_NAME=R.RDB$RELATION_NAME
            WHERE R.RDB$RELATION_NAME=@name AND T.RDB$VIEW_BLR IS NULL
            AND F.RDB$COMPUTED_BLR IS NULL ORDER BY R.RDB$FIELD_POSITION",name);
        foreach(DataRow r in fields.Rows) {
            string signature=String.Join("/",new[]{"T","ST","L","SC","CS","CL","FP","CI"}.Select(k=>r.IsNull(k)?"":Convert.ToString(r[k])).ToArray());
            table.Columns.Add(new ImportColumn{Name=S(r,"N"),Signature=signature,Required=Convert.ToInt32(r["NN"])!=0,HasDefault=Convert.ToInt32(r["HD"])!=0});
        }
        var keys=Read(c,tx,@"SELECT TRIM(S.RDB$FIELD_NAME) AS N FROM RDB$RELATION_CONSTRAINTS C
            JOIN RDB$INDEX_SEGMENTS S ON S.RDB$INDEX_NAME=C.RDB$INDEX_NAME
            WHERE C.RDB$RELATION_NAME=@name AND C.RDB$CONSTRAINT_TYPE='PRIMARY KEY'
            ORDER BY S.RDB$FIELD_POSITION",name);
        foreach(DataRow r in keys.Rows)table.Keys.Add(S(r,"N"));
        return table;
    }
    internal static ImportTable Compatible(ImportTable source,ImportTable dest) {
        if(source.Columns.Count==0||dest.Columns.Count==0)throw new InvalidOperationException("Tabela inexistente ou sem campos graváveis: "+source.Name);
        if(source.Keys.Count==0||source.Keys.Count!=dest.Keys.Count||source.Keys.Any(k=>!dest.Keys.Contains(k)))
            throw new InvalidOperationException("É necessária a mesma chave primária nos dois bancos: "+source.Name);
        var plan=new ImportTable{Name=source.Name,Keys=new List<string>(source.Keys)};
        foreach(var field in source.Columns) {
            var other=dest.Columns.FirstOrDefault(x=>x.Name==field.Name);
            string reason=other==null?"ausente no destino":
                other.Signature!=field.Signature?"tipo ou definição diferente":
                !field.Required&&other.Required?"origem aceita NULL e destino exige valor":null;
            if(reason==null){plan.Columns.Add(field);continue;}
            if(source.Keys.Contains(field.Name))
                throw new InvalidOperationException("Chave primária incompatível em "+source.Name+"."+field.Name+": "+reason);
            if(other!=null&&other.Required&&!other.HasDefault)
                throw new InvalidOperationException("Campo obrigatório sem valor padrão em "+source.Name+"."+field.Name+": "+reason);
            plan.Warnings.Add(field.Name+" · ignorado ("+reason+").");
        }
        foreach(var field in dest.Columns) {
            if(source.Columns.Any(x=>x.Name==field.Name))continue;
            if(field.Required&&!field.HasDefault)
                throw new InvalidOperationException("Campo obrigatório sem valor padrão no destino: "+source.Name+"."+field.Name);
            plan.Warnings.Add(field.Name+" · somente no destino; será omitido.");
        }
        if(source.Keys.Any(k=>!plan.Columns.Any(f=>f.Name==k)))
            throw new InvalidOperationException("Chave primária não gravável: "+source.Name);
        return plan;
    }
    static List<string> Order(DbConnection c,DbTransaction tx,List<string> names) {
        var deps=names.ToDictionary(n=>n,n=>new HashSet<string>());
        var rows=Read(c,tx,@"SELECT TRIM(F.RDB$RELATION_NAME) AS CHILD, TRIM(P.RDB$RELATION_NAME) AS PARENT
            FROM RDB$RELATION_CONSTRAINTS F JOIN RDB$REF_CONSTRAINTS R ON R.RDB$CONSTRAINT_NAME=F.RDB$CONSTRAINT_NAME
            JOIN RDB$RELATION_CONSTRAINTS P ON P.RDB$CONSTRAINT_NAME=R.RDB$CONST_NAME_UQ
            WHERE F.RDB$CONSTRAINT_TYPE='FOREIGN KEY'",null);
        foreach(DataRow row in rows.Rows){string child=S(row,"CHILD"),parent=S(row,"PARENT");if(child!=parent&&deps.ContainsKey(child)&&deps.ContainsKey(parent))deps[child].Add(parent);}
        var ordered=new List<string>();
        while(deps.Count>0){var ready=deps.Where(p=>p.Value.Count==0).Select(p=>p.Key).ToList();
            if(ready.Count==0)throw new InvalidOperationException("Há dependências circulares entre as tabelas selecionadas. Separe a importação.");
            foreach(string n in ready){ordered.Add(n);deps.Remove(n);foreach(var set in deps.Values)set.Remove(n);}
        }
        return ordered;
    }
    static List<string> TableGenerators(DbConnection c,DbTransaction tx,string table) {
        var rows=Read(c,tx,@"SELECT DISTINCT TRIM(D.RDB$DEPENDED_ON_NAME) AS N
            FROM RDB$TRIGGERS T
            JOIN RDB$DEPENDENCIES D ON D.RDB$DEPENDENT_NAME=T.RDB$TRIGGER_NAME AND D.RDB$DEPENDENT_TYPE=2
            JOIN RDB$GENERATORS G ON G.RDB$GENERATOR_NAME=D.RDB$DEPENDED_ON_NAME
            WHERE T.RDB$RELATION_NAME=@name AND D.RDB$DEPENDED_ON_TYPE=14
            AND COALESCE(G.RDB$SYSTEM_FLAG,0)=0 ORDER BY N",table);
        return rows.Rows.Cast<DataRow>().Select(r=>S(r,"N")).ToList();
    }
    static HashSet<string> GeneratorNames(DbConnection c,DbTransaction tx) {
        var rows=Read(c,tx,"SELECT TRIM(RDB$GENERATOR_NAME) AS N FROM RDB$GENERATORS WHERE COALESCE(RDB$SYSTEM_FLAG,0)=0",null);
        return new HashSet<string>(rows.Rows.Cast<DataRow>().Select(r=>S(r,"N")),StringComparer.Ordinal);
    }
    internal static int GeneratorIncrement(long desired,long current) {
        return desired<=current?0:(int)Math.Min((decimal)Int32.MaxValue,(decimal)desired-current);
    }
    static long GeneratorValue(DbConnection c,DbTransaction tx,string name) {
        using(var cmd=Command(c,tx,"SELECT GEN_ID("+Quote(name)+", 0) FROM RDB$DATABASE"))
            return Convert.ToInt64(cmd.ExecuteScalar(),System.Globalization.CultureInfo.InvariantCulture);
    }
    static void SyncGenerators(DbConnection src,DbTransaction st,DbConnection dst,
        Dictionary<string,List<string>> mappings,List<ImportResult> results,CancellationToken token,Action<string> progress) {
        var successful=results.Where(r=>r.Status=="Concluída").ToList();
        var names=successful.SelectMany(r=>mappings[r.Table]).Distinct(StringComparer.Ordinal).ToList();
        foreach(string name in names) {
            var affected=successful.Where(r=>mappings[r.Table].Contains(name)).ToList();
            if(token.IsCancellationRequested){foreach(var r in affected)r.Warnings.Add("Generator "+name+": sincronização cancelada.");continue;}
            try {
                progress("Sincronizando generator "+name);
                long desired=GeneratorValue(src,st,name);
                using(var tx=dst.BeginTransaction(IsolationLevel.ReadCommitted)) {
                    if(!GeneratorNames(dst,tx).Contains(name)) {
                        using(var create=Command(dst,tx,"CREATE GENERATOR "+Quote(name)))create.ExecuteNonQuery();
                    }
                    tx.Commit();
                }
                // GEN_ID increments are atomic and are not rolled back by Firebird.
                // Never use SET GENERATOR here because another attachment may be advancing it.
                long initial=0,actual=0;
                using(var tx=dst.BeginTransaction(IsolationLevel.ReadCommitted)) {
                    initial=actual=GeneratorValue(dst,tx,name);
                    for(int step=0;actual<desired;step++) {
                        if(step>=1000)throw new InvalidOperationException("Diferença muito grande; sincronize manualmente.");
                        token.ThrowIfCancellationRequested();
                        int delta=GeneratorIncrement(desired,actual);
                        long previous=actual;
                        using(var increment=Command(dst,tx,"SELECT GEN_ID("+Quote(name)+", "+delta.ToString(System.Globalization.CultureInfo.InvariantCulture)+") FROM RDB$DATABASE"))
                            actual=Convert.ToInt64(increment.ExecuteScalar(),System.Globalization.CultureInfo.InvariantCulture);
                        if(actual<=previous)throw new InvalidOperationException("Contador fora do intervalo esperado. Confira o generator.");
                    }
                    tx.Commit();
                }
                foreach(var r in affected)r.Warnings.Add("Generator "+name+" · origem "+desired+", destino "+initial+" → "+actual+".");
            } catch(Exception ex) {
                foreach(var r in affected)r.Warnings.Add("Generator "+name+" · sincronização não confirmada. Confira o contador no destino: "+ex.Message);
            }
        }
    }
    public static List<ImportResult> Run(string source,string sourcePassword,string destination,string destPassword,List<string> names,bool update,bool validate,CancellationToken token,Action<string> progress,Action<int,int> advance,bool replace=false,bool importGenerators=false) {
        if(String.Equals(MainForm.FirebirdConnectionTarget(source),MainForm.FirebirdConnectionTarget(destination),StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Origem e destino devem ser bancos diferentes.");
        var results=new List<ImportResult>();
        using(var src=Connect(source,sourcePassword))
        using(var dst=Connect(destination,destPassword))
        using(var st=src.BeginTransaction(IsolationLevel.Serializable))
        using(var dt=dst.BeginTransaction(IsolationLevel.ReadCommitted)) {
            var plans=new Dictionary<string,ImportTable>();
            foreach(string name in names) {
                token.ThrowIfCancellationRequested();progress("Validando "+name);
                var a=Describe(src,st,name);var b=Describe(dst,dt,name);plans.Add(name,Compatible(a,b));
            }
            using(var a=Command(src,st,"SELECT MON$DATABASE_NAME FROM MON$DATABASE"))
            using(var b=Command(dst,dt,"SELECT MON$DATABASE_NAME FROM MON$DATABASE")) {
                if(String.Equals(Convert.ToString(a.ExecuteScalar()).Trim(),Convert.ToString(b.ExecuteScalar()).Trim(),StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Origem e destino identificam o mesmo arquivo de banco. Se estiverem em servidores diferentes, use arquivos com nomes completos distintos.");
            }
            var ordered=Order(dst,dt,names);
            var generators=new Dictionary<string,List<string>>();
            if(importGenerators)foreach(string name in ordered) {
                token.ThrowIfCancellationRequested();
                generators[name]=TableGenerators(src,st,name);
                if(generators[name].Count==0)plans[name].Warnings.Add("Nenhum generator diretamente associado aos triggers da origem.");
                else plans[name].Warnings.Add("Generators da origem: "+String.Join(", ",generators[name].ToArray())+".");
            }
            if(replace) {
                foreach(string name in ordered) {
                    token.ThrowIfCancellationRequested();
                    using(var count=Command(src,st,"SELECT COUNT(*) FROM "+Quote(name))) {
                        if(Convert.ToInt64(count.ExecuteScalar())==0)
                            throw new InvalidOperationException("A origem está vazia em "+name+". A exclusão foi bloqueada para evitar apagar o destino sem reposição.");
                    }
                    string projection=String.Join(",",plans[name].Columns.Select(f=>Quote(f.Name)).ToArray());
                    using(var check=Command(src,st,"SELECT "+projection+" FROM "+Quote(name)+" WHERE 1=0"))
                    using(var reader=check.ExecuteReader()) {}
                }
            }
            dt.Rollback();
            if(validate){foreach(string name in ordered)results.Add(new ImportResult{Table=name,Status=plans[name].Columns.Count==0?"Estrutura inválida":"Validação concluída",Warnings=plans[name].Warnings});st.Rollback();return results;}
            if(replace) {
                results=ReplaceAll(src,st,dst,ordered,plans,token,progress,advance);
                if(importGenerators)SyncGenerators(src,st,dst,generators,results,token,progress);
                try{st.Rollback();}catch{}return results;
            }
            int completed=0;
            foreach(string name in ordered) {
                if(token.IsCancellationRequested)break;
                advance(completed,ordered.Count);
                var result=new ImportResult{Table=name,Warnings=plans[name].Warnings};results.Add(result);
                try {
                    using(var tx=dst.BeginTransaction(IsolationLevel.ReadCommitted)) {
                        bool commitStarted=false;
                        try {
                            ImportTable plan=plans[name];var fields=plan.Columns.Select(f=>f.Name).ToList();
                            var nonkeys=fields.Where(f=>!plan.Keys.Contains(f)).ToList();
                            string table=Quote(name);
                            string where=String.Join(" AND ",plan.Keys.Select((k,i)=>Quote(k)+"=@k"+i).ToArray());
                            string select="SELECT "+String.Join(",",fields.Select(Quote).ToArray())+" FROM "+table;
                            string insert="INSERT INTO "+table+" ("+String.Join(",",fields.Select(Quote).ToArray())+") VALUES ("+String.Join(",",fields.Select((f,i)=>"@v"+i).ToArray())+")";
                            using(var read=Command(src,st,select))
                            using(var exists=Command(dst,tx,"SELECT 1 FROM "+table+" WHERE "+where))
                            using(var add=Command(dst,tx,insert))
                            using(var change=Command(dst,tx,nonkeys.Count==0?"SELECT 1 FROM RDB$DATABASE":"UPDATE "+table+" SET "+String.Join(",",nonkeys.Select((f,i)=>Quote(f)+"=@u"+i).ToArray())+" WHERE "+where))
                            using(var reader=read.ExecuteReader()) {
                                long count=0;
                                while(reader.Read()) {
                                    token.ThrowIfCancellationRequested();object[] values=new object[fields.Count];reader.GetValues(values);
                                    exists.Parameters.Clear();change.Parameters.Clear();add.Parameters.Clear();
                                    for(int i=0;i<plan.Keys.Count;i++){object value=values[fields.IndexOf(plan.Keys[i])];Parameter(exists,"@k"+i,value);if(nonkeys.Count>0)Parameter(change,"@k"+i,value);}
                                    if(exists.ExecuteScalar()!=null) {
                                        if(update&&nonkeys.Count>0){for(int i=0;i<nonkeys.Count;i++)Parameter(change,"@u"+i,values[fields.IndexOf(nonkeys[i])]);change.ExecuteNonQuery();result.Updated++;}
                                        else result.Skipped++;
                                    } else {
                                        for(int i=0;i<fields.Count;i++)Parameter(add,"@v"+i,values[i]);
                                        add.ExecuteNonQuery();result.Inserted++;
                                    }
                                    count++;if(count%100==0)progress(name+" · "+count.ToString("N0")+" registros processados");
                                }
                            }
                            token.ThrowIfCancellationRequested();commitStarted=true;tx.Commit();result.Status="Concluída";
                        } catch(Exception ex) {
                            try{tx.Rollback();}catch(Exception rollbackError){
                                throw new ImportUncertainException("Não foi possível confirmar a reversão: "+rollbackError.Message,ex);
                            }
                            if(commitStarted)throw new ImportUncertainException("Falha ao confirmar a transação: "+ex.Message,ex);
                            throw;
                        }
                    }
                } catch(ImportUncertainException ex) {
                    result.Inserted=0;result.Updated=0;result.Skipped=0;
                    result.Status="Estado indeterminado. Confira o destino antes de repetir: "+ex.Message;break;
                } catch(OperationCanceledException){result.Inserted=0;result.Updated=0;result.Skipped=0;result.Status="Cancelada, tabela revertida";break;}
                catch(Exception ex){result.Inserted=0;result.Updated=0;result.Skipped=0;result.Status="Falha, tabela revertida: "+ex.Message;}
                progress(name+" · "+result.Status);
                advance(++completed,ordered.Count);
            }
            if(importGenerators)SyncGenerators(src,st,dst,generators,results,token,progress);
            try{st.Rollback();}catch{}
        }
        return results;
    }
    static List<ImportResult> ReplaceAll(DbConnection src,DbTransaction st,DbConnection dst,List<string> ordered,
        Dictionary<string,ImportTable> plans,CancellationToken token,Action<string> progress,Action<int,int> advance) {
        var results=ordered.Select(n=>new ImportResult{Table=n,Warnings=plans[n].Warnings}).ToList();
        bool commitStarted=false;
        using(var tx=dst.BeginTransaction(IsolationLevel.ReadCommitted)) {
            try {
                foreach(string name in ordered.AsEnumerable().Reverse()) {
                    token.ThrowIfCancellationRequested();progress("Deletando registros de "+name);
                    using(var del=Command(dst,tx,"DELETE FROM "+Quote(name)))del.ExecuteNonQuery();
                }
                int completed=0;
                foreach(string name in ordered) {
                    token.ThrowIfCancellationRequested();progress("Importando "+name);
                    var fields=plans[name].Columns.Select(f=>f.Name).ToList();
                    string names=String.Join(",",fields.Select(Quote).ToArray());
                    string values=String.Join(",",fields.Select((f,i)=>"@v"+i).ToArray());
                    using(var read=Command(src,st,"SELECT "+names+" FROM "+Quote(name)))
                    using(var add=Command(dst,tx,"INSERT INTO "+Quote(name)+" ("+names+") VALUES ("+values+")"))
                    using(var reader=read.ExecuteReader()) {
                        long count=0;
                        while(reader.Read()) {
                            token.ThrowIfCancellationRequested();var row=new object[fields.Count];reader.GetValues(row);
                            add.Parameters.Clear();for(int i=0;i<row.Length;i++)Parameter(add,"@v"+i,row[i]);
                            add.ExecuteNonQuery();count++;
                            if(count%100==0)progress(name+" · "+count.ToString("N0")+" registros importados");
                        }
                        if(count==0)throw new InvalidOperationException("Nenhum registro lido de "+name+".");
                        results[completed].Inserted=count;
                    }
                    advance(++completed,ordered.Count);
                }
                token.ThrowIfCancellationRequested();commitStarted=true;tx.Commit();
                foreach(var r in results)r.Status="Concluída";
            } catch(Exception ex) {
                try{tx.Rollback();}catch(Exception rollbackError){
                    throw new ImportUncertainException("Estado do destino indeterminado. Confira as tabelas antes de repetir. Falha na reversão: "+rollbackError.Message,ex);
                }
                if(commitStarted)throw new ImportUncertainException("Falha na confirmação. Confira o destino antes de repetir: "+ex.Message,ex);
                if(ex is OperationCanceledException)throw;
                throw new InvalidOperationException("Operação revertida para todas as tabelas selecionadas: "+ex.Message,ex);
            }
        }
        return results;
    }
}

internal sealed class DataImportForm : Form {
    readonly TextBox source=new TextBox(),destination=new TextBox();
    readonly string databasePassword;
    readonly CheckedListBox tables=new CheckedListBox();
    readonly TextBox search=new TextBox();
    readonly Label selectionCount=new Label();
    readonly List<string> available=new List<string>();
    readonly HashSet<string> selected=new HashSet<string>(StringComparer.Ordinal);
    bool filtering;
    readonly ComboBox duplicates=new ComboBox();
    readonly CheckBox deleteBeforeImport=new CheckBox();
    readonly CheckBox importGenerators=new CheckBox();
    readonly Label modeHint=new Label();
    readonly Button load=new Button(),validate=new Button(),start=new Button(),cancel=new Button(),all=new Button(),none=new Button();
    readonly Label status=new Label();
    readonly ProgressBar progress=new ProgressBar();
    readonly TextBox log=new TextBox();
    readonly TableLayoutPanel inputs=new TableLayoutPanel();
    CancellationTokenSource cancellation;
    bool busy,loaded;
    public DataImportForm(string current,string password) {
        Text="Importação de Dados";Icon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        MinimumSize=new Size(640,480);MaximizeBox=true;MinimizeBox=true;StartPosition=FormStartPosition.CenterParent;
        Rectangle screen=Screen.FromPoint(Cursor.Position).WorkingArea;
        Size=new Size(Math.Min(1200,Math.Max(640,screen.Width-48)),Math.Min(820,Math.Max(480,screen.Height-64)));
        var root=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(16),ColumnCount=1,RowCount=6};
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent,72));root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));root.RowStyles.Add(new RowStyle(SizeType.Percent,28));Controls.Add(root);
        var heading=new Label{Text="Importação de Dados",Font=new Font("Segoe UI",18,FontStyle.Bold),AutoSize=true,ForeColor=Color.FromArgb(35,65,89),Padding=new Padding(0,0,0,6)};
        root.Controls.Add(heading,0,0);
        inputs.Dock=DockStyle.Fill;inputs.ColumnCount=4;inputs.RowCount=3;inputs.AutoSize=true;
        inputs.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));inputs.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        inputs.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));inputs.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        root.Controls.Add(inputs,0,1);
        databasePassword=password;source.Text=current;
        AddInput(0,"Banco de origem",source,true);
        AddInput(1,"Banco de destino",destination,true);
        inputs.Controls.Add(new Label{Text="Os dois bancos usam a senha da tela principal.",AutoSize=true,ForeColor=Color.DimGray,Margin=new Padding(3,5,3,5)},1,2);
        var selection=new GroupBox{Text="Tabelas da origem",Dock=DockStyle.Fill,Padding=new Padding(10)};
        var listLayout=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=2};
        listLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));listLayout.RowStyles.Add(new RowStyle(SizeType.Percent,100));selection.Controls.Add(listLayout);
        var actions=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoSize=true};
        load.Text="Carregar tabelas";all.Text="Marcar visíveis";none.Text="Desmarcar visíveis";
        foreach(var b in new[]{load,all,none}){b.AutoSize=true;actions.Controls.Add(b);}
        actions.Controls.Add(new Label{Text="Pesquisar",AutoSize=true,Margin=new Padding(12,8,3,3)});
        search.Width=190;actions.Controls.Add(search);
        selectionCount.AutoSize=true;selectionCount.Margin=new Padding(8,8,3,3);actions.Controls.Add(selectionCount);
        listLayout.Controls.Add(actions,0,0);tables.Dock=DockStyle.Fill;tables.CheckOnClick=true;
        tables.MultiColumn=true;tables.ColumnWidth=220;tables.IntegralHeight=false;
        tables.ClientSizeChanged+=(s,e)=>FitTableColumns();
        listLayout.Controls.Add(tables,0,1);root.Controls.Add(selection,0,2);
        var options=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,WrapContents=true};
        options.Controls.Add(new Label{Text="Registros existentes",AutoSize=true,Margin=new Padding(3,8,6,3)});
        duplicates.DropDownStyle=ComboBoxStyle.DropDownList;duplicates.Width=180;duplicates.Items.AddRange(new object[]{"Ignorar (padrão)","Atualizar pela chave primária"});duplicates.SelectedIndex=0;
        options.Controls.Add(duplicates);
        deleteBeforeImport.Text="Deletar registros do destino antes de importar";
        deleteBeforeImport.AutoSize=true;deleteBeforeImport.ForeColor=Color.DarkRed;
        deleteBeforeImport.Margin=new Padding(8,7,3,3);options.Controls.Add(deleteBeforeImport);
        importGenerators.Text="Importar generators das tabelas";
        importGenerators.AutoSize=true;importGenerators.Margin=new Padding(8,7,3,3);options.Controls.Add(importGenerators);
        importGenerators.CheckedChanged+=(s,e)=>UpdateModeHint();
        deleteBeforeImport.CheckedChanged+=(s,e)=>{duplicates.Enabled=!deleteBeforeImport.Checked;UpdateModeHint();};
        duplicates.SelectedIndexChanged+=(s,e)=>UpdateModeHint();
        validate.Text="Validar estrutura";start.Text="Iniciar importação";cancel.Text="Cancelar";
        foreach(var b in new[]{validate,start,cancel}){b.AutoSize=true;options.Controls.Add(b);}root.Controls.Add(options,0,3);
        var state=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,AutoSize=true};
        status.Text="Selecione os bancos e carregue as tabelas.";status.AutoSize=true;progress.Dock=DockStyle.Fill;progress.Height=14;
        modeHint.AutoSize=true;modeHint.Dock=DockStyle.Fill;modeHint.Margin=new Padding(3,3,3,5);
        state.Controls.Add(modeHint,0,0);state.Controls.Add(status,0,1);state.Controls.Add(progress,0,2);root.Controls.Add(state,0,4);
        UpdateModeHint();
        log.Dock=DockStyle.Fill;log.Multiline=true;log.ReadOnly=true;log.ScrollBars=ScrollBars.Vertical;log.Font=new Font("Consolas",9);root.Controls.Add(log,0,5);
        foreach(var t in new[]{source,destination})t.TextChanged+=(s,e)=>{loaded=false;available.Clear();selected.Clear();RenderTables();RefreshState();};
        load.Click+=async (s,e)=>await LoadTables();
        search.TextChanged+=(s,e)=>RenderTables();
        all.Click+=(s,e)=>{foreach(string n in tables.Items)selected.Add(n);RenderTables();RefreshState();};
        none.Click+=(s,e)=>{foreach(string n in tables.Items)selected.Remove(n);RenderTables();RefreshState();};
        tables.ItemCheck+=(s,e)=>{
            if(filtering)return;
            string n=(string)tables.Items[e.Index];
            if(e.NewValue==CheckState.Checked)selected.Add(n);else selected.Remove(n);
            if(IsHandleCreated)BeginInvoke((Action)RefreshState);
        };
        validate.Click+=async (s,e)=>await Execute(true);
        start.Click+=async (s,e)=>await Execute(false);
        cancel.Click+=(s,e)=>{if(cancellation!=null){cancellation.Cancel();status.Text="Cancelando após a operação em andamento...";}};
        FormClosing+=(s,e)=>{if(busy){e.Cancel=true;if(cancellation!=null)cancellation.Cancel();status.Text="Aguardando encerramento da operação...";}};
        RefreshState();
        Shown+=(s,e)=>FitTableColumns();
    }
    void FitTableColumns() {
        int width=tables.ClientSize.Width-20;
        if(width<=0)return;
        int columns=Math.Max(1,width/220);
        int columnWidth=Math.Max(100,width/columns);
        if(tables.ColumnWidth!=columnWidth)tables.ColumnWidth=columnWidth;
    }
    void UpdateModeHint() {
        modeHint.ForeColor=deleteBeforeImport.Checked?Color.DarkRed:Color.DimGray;
        modeHint.Text=(deleteBeforeImport.Checked
            ?"Exclui os registros das tabelas selecionadas no destino e importa os da origem."
            :duplicates.SelectedIndex==1
                ?"Insere registros novos e atualiza os existentes pela chave primária."
                :"Insere apenas registros novos. Os existentes permanecem intactos.")+
            (importGenerators.Checked?" Generators associados serão sincronizados após a importação, sem reduzir o destino.":"");
    }
    void AddInput(int row,string label,TextBox box,bool browse) {
        inputs.Controls.Add(new Label{Text=label,AutoSize=true,Margin=new Padding(3,7,8,3)},0,row);
        box.Dock=DockStyle.Fill;inputs.Controls.Add(box,1,row);
        if(browse){var button=new Button{Text="Procurar...",AutoSize=true};button.Click+=(s,e)=>{
            using(var dialog=new OpenFileDialog{Filter="Bancos Firebird (*.fdb;*.gdb)|*.fdb;*.gdb|Todos os arquivos (*.*)|*.*",CheckFileExists=true,Title="Selecionar banco"})if(dialog.ShowDialog(this)==DialogResult.OK)box.Text=dialog.FileName;
        };inputs.Controls.Add(button,2,row);}
    }
    void RefreshState() {
        if(IsDisposed)return;
        inputs.Enabled=!busy;tables.Enabled=!busy;duplicates.Enabled=!busy&&!deleteBeforeImport.Checked;deleteBeforeImport.Enabled=!busy;importGenerators.Enabled=!busy;
        load.Enabled=!busy&&!String.IsNullOrEmpty(databasePassword)&&source.Text.Trim().Length>0&&destination.Text.Trim().Length>0;
        all.Enabled=none.Enabled=!busy&&loaded;
        search.Enabled=!busy&&loaded;selectionCount.Text=selected.Count+" selecionada(s) de "+available.Count;
        validate.Enabled=start.Enabled=!busy&&loaded&&selected.Count>0;
        cancel.Enabled=busy&&cancellation!=null;
        progress.Style=busy?ProgressBarStyle.Marquee:ProgressBarStyle.Continuous;
        if(!busy){progress.Maximum=100;progress.Value=0;}
    }
    void RenderTables() {
        filtering=true;tables.BeginUpdate();
        try {
            tables.Items.Clear();string term=search.Text.Trim();
            foreach(string n in available)
                if(term.Length==0||n.IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0)
                    tables.Items.Add(n,selected.Contains(n));
        } finally {tables.EndUpdate();filtering=false;}
        selectionCount.Text=selected.Count+" selecionada(s) de "+available.Count;
    }
    async Task LoadTables() {
        if(String.Equals(MainForm.FirebirdConnectionTarget(source.Text),MainForm.FirebirdConnectionTarget(destination.Text),StringComparison.OrdinalIgnoreCase)){
            MessageBox.Show(this,"Escolha bancos diferentes.","Importação de Dados");return;
        }
        string path=source.Text.Trim(),pw=databasePassword;
        busy=true;status.Text="Consultando tabelas da origem...";RefreshState();
        try {
            var names=await Task.Run(()=>DataImportEngine.ListTables(path,pw));
            available.Clear();available.AddRange(names);selected.Clear();search.Clear();RenderTables();
            loaded=true;status.Text=names.Count+" tabela(s) disponível(is).";
        } catch(Exception ex){loaded=false;status.Text="Falha ao listar tabelas.";log.Text=ex.Message;}
        finally{busy=false;RefreshState();}
    }
    async Task Execute(bool validation) {
        var names=available.Where(n=>selected.Contains(n)).ToList();if(names.Count==0)return;
        string src=source.Text.Trim(),dst=destination.Text.Trim(),sp=databasePassword,dp=databasePassword;
        if(String.IsNullOrEmpty(databasePassword)){MessageBox.Show(this,"Informe a senha na tela principal antes de abrir a importação.","Importação de Dados");return;}
        bool replace=deleteBeforeImport.Checked;
        bool syncGenerators=importGenerators.Checked;
        bool update=!replace&&duplicates.SelectedIndex==1;
        if(!validation&&MessageBox.Show(this,"Importar "+names.Count+" tabela(s) para o destino?"+Environment.NewLine+
            (replace?"ATENÇÃO: todos os registros das tabelas selecionadas no destino serão deletados e substituídos pelos da origem. A operação será revertida em caso de falha.":
            update?"Registros existentes serão atualizados pela chave primária.":"Registros existentes serão ignorados.")+
            Environment.NewLine+"Somente campos correspondentes e compatíveis serão importados."+
            (replace?" Faça um backup antes de continuar.":" Cada tabela concluída será confirmada separadamente.")+
            (syncGenerators?" Os generators associados serão criados se ausentes ou avançados após a importação.":""),"Confirmar importação",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
        busy=true;cancellation=new CancellationTokenSource();var token=cancellation.Token;log.Clear();status.Text=validation?"Validando estruturas...":"Importando...";RefreshState();
        Action<string> report=message=>{try{if(!IsDisposed&&IsHandleCreated)BeginInvoke((Action)delegate{if(!IsDisposed)status.Text=message;});}catch(InvalidOperationException){}};
        Action<int,int> advance=(done,total)=>{try{if(!IsDisposed&&IsHandleCreated)BeginInvoke((Action)delegate{
            if(!IsDisposed){progress.Style=ProgressBarStyle.Continuous;progress.Maximum=Math.Max(1,total);progress.Value=Math.Min(done,progress.Maximum);}
        });}catch(InvalidOperationException){}};
        try {
            var results=await Task.Run(()=>DataImportEngine.Run(src,sp,dst,dp,names,update,validation,token,report,advance,replace,syncGenerators));
            var summary=new System.Text.StringBuilder();
            foreach(var r in results) {
                summary.AppendLine(r.Table+" · "+r.Status+(validation?"":" | Inseridos: "+r.Inserted+" | Atualizados: "+r.Updated+" | Ignorados: "+r.Skipped));
                foreach(string warning in r.Warnings)summary.AppendLine("  "+warning);
            }
            summary.AppendLine().AppendLine("Tabelas processadas: "+results.Count)
                .AppendLine("Inseridos: "+results.Sum(r=>r.Inserted)+" | Atualizados: "+results.Sum(r=>r.Updated)+" | Ignorados: "+results.Sum(r=>r.Skipped));
            log.Text=summary.ToString();status.Text=token.IsCancellationRequested?"Operação cancelada. Confira o resumo.":validation?"Validação concluída. Confira os campos ignorados no resumo.":"Importação encerrada. Confira o resumo.";
        } catch(OperationCanceledException){status.Text="Operação cancelada.";log.Text+="A transação em andamento foi revertida. Confira o destino antes de repetir.";}
        catch(Exception ex){status.Text="Operação interrompida.";log.Text=ex.Message;}
        finally{cancellation.Dispose();cancellation=null;busy=false;RefreshState();}
    }
}
