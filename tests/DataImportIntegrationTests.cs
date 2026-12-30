using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Threading;
using FirebirdSql.Data.FirebirdClient;

internal static class DataImportIntegrationTests {
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    static string Connection(string path,string password) {
        var b=new FbConnectionStringBuilder{DataSource="localhost",Database=path,UserID="SYSDBA",Password=password,Charset="UTF8",Pooling=false,ConnectionTimeout=5};
        return b.ConnectionString;
    }
    static void Sql(string cs,string sql) {
        using(var c=new FbConnection(cs)){c.Open();using(var cmd=new FbCommand(sql,c))cmd.ExecuteNonQuery();}
    }
    static object Scalar(string cs,string sql) {
        using(var c=new FbConnection(cs)){c.Open();using(var cmd=new FbCommand(sql,c))return cmd.ExecuteScalar();}
    }
    static List<ImportResult> Run(string a,string b,string password,bool update,bool validate) {
        return DataImportEngine.Run(a,password,b,password,new List<string>{"CHILD","PARENT"},update,validate,CancellationToken.None,m=>{},(n,t)=>{});
    }
    public static int Main(string[] args) {
        if(args.Contains("--probe")) {
            try{Console.WriteLine("Abrindo conexão de teste...");DataImportEngine.ListTables("localhost:ImportProbeNonexistent_"+Guid.NewGuid().ToString("N")+".fdb",Environment.GetEnvironmentVariable("FIREBIRD_TEST_PASSWORD"));return 0;}
            catch(Exception ex){Console.WriteLine(ex.GetType().Name+": "+ex.Message);return 1;}
        }
        string password=Environment.GetEnvironmentVariable("FIREBIRD_TEST_PASSWORD");
        if(String.IsNullOrEmpty(password)){Console.WriteLine("Defina FIREBIRD_TEST_PASSWORD para executar com o servidor local.");return 2;}
        string dir=Path.GetFullPath(Path.Combine(Environment.CurrentDirectory,"ImportTest-"+Guid.NewGuid().ToString("N")));
        Directory.CreateDirectory(dir);
        string a=Path.Combine(dir,"source.fdb"),b=Path.Combine(dir,"destination.fdb");
        string ca=Connection(a,password),cb=Connection(b,password);
        try {
            Console.WriteLine("Criando origem temporária...");FbConnection.CreateDatabase(ca,false);
            Console.WriteLine("Criando destino temporário...");FbConnection.CreateDatabase(cb,false);
            Console.WriteLine("Criando estruturas de teste...");
            foreach(string cs in new[]{ca,cb}) {
                Sql(cs,"CREATE TABLE PARENT (ID INTEGER NOT NULL PRIMARY KEY, NAME VARCHAR(30), AMOUNT DECIMAL(12,2), NOTE BLOB SUB_TYPE TEXT)");
                Sql(cs,"CREATE TABLE CHILD (ID INTEGER NOT NULL PRIMARY KEY, PARENT_ID INTEGER REFERENCES PARENT(ID))");
            }
            Sql(ca,"INSERT INTO PARENT VALUES (1,'origem',12.34,'texto')");
            Sql(ca,"INSERT INTO PARENT VALUES (2,'novo',NULL,NULL)");
            Sql(ca,"INSERT INTO CHILD VALUES (10,1)");
            Sql(cb,"INSERT INTO PARENT VALUES (1,'destino',1.00,NULL)");
            Console.WriteLine("Validando listagem...");Check(DataImportEngine.ListTables(a,password).Count==2,"Listagem");
            Check(Run(a,b,password,false,true).Count==2,"Validação");
            var first=Run(a,b,password,false,false);
            Check(first.All(r=>r.Status=="Concluída"),"Falha: "+String.Join(" | ",first.Select(r=>r.Status).ToArray()));
            Check(first.Sum(r=>r.Inserted)==2&&first.Sum(r=>r.Skipped)==1,"Ignorar duplicados");
            Check(Convert.ToString(Scalar(cb,"SELECT NAME FROM PARENT WHERE ID=1"))=="destino","Destino preservado");
            var second=Run(a,b,password,true,false);
            Check(second.All(r=>r.Status=="Concluída"),"Atualização falhou");
            Check(Convert.ToString(Scalar(cb,"SELECT NAME FROM PARENT WHERE ID=1"))=="origem","Atualização");
            Check(Convert.ToInt32(Scalar(cb,"SELECT COUNT(*) FROM CHILD"))==1,"Chave estrangeira");
            Sql(cb,"INSERT INTO PARENT (ID,NAME) VALUES (99,'preservar na falha')");
            Sql(cb,"CREATE EXCEPTION IMPORT_TEST_FAIL 'Falha de teste'");
            Sql(cb,"CREATE TRIGGER IMPORT_TEST_TRIGGER FOR CHILD ACTIVE BEFORE INSERT AS BEGIN EXCEPTION IMPORT_TEST_FAIL; END");
            bool rolledBack=false;
            try {
                DataImportEngine.Run(a,password,b,password,new List<string>{"CHILD","PARENT"},false,false,CancellationToken.None,m=>{},(n,t)=>{},true);
            } catch(InvalidOperationException ex){rolledBack=ex.Message.Contains("revertida");}
            Check(rolledBack&&Convert.ToInt32(Scalar(cb,"SELECT COUNT(*) FROM PARENT WHERE ID=99"))==1,"Reversão de todas as tabelas");
            Sql(cb,"DROP TRIGGER IMPORT_TEST_TRIGGER");
            var replaced=DataImportEngine.Run(a,password,b,password,new List<string>{"CHILD","PARENT"},false,false,CancellationToken.None,m=>{},(n,t)=>{},true);
            Check(replaced.All(r=>r.Status=="Concluída")&&replaced.Sum(r=>r.Inserted)==3,"Importação com exclusão");
            Check(Convert.ToInt32(Scalar(cb,"SELECT COUNT(*) FROM PARENT WHERE ID=99"))==0,"Destino substituído");
            foreach(string cs in new[]{ca,cb}) {
                Sql(cs,"CREATE GENERATOR PARENT_GEN");
                Sql(cs,"CREATE TRIGGER PARENT_GEN_TRIGGER FOR PARENT ACTIVE BEFORE INSERT AS BEGIN IF (NEW.ID IS NULL) THEN NEW.ID=GEN_ID(PARENT_GEN,1); END");
            }
            Sql(ca,"SET GENERATOR PARENT_GEN TO 100");
            var synced=DataImportEngine.Run(a,password,b,password,new List<string>{"PARENT"},false,false,CancellationToken.None,m=>{},(n,t)=>{},false,true);
            Check(synced.Single().Warnings.Any(w=>w.Contains("PARENT_GEN"))&&Convert.ToInt64(Scalar(cb,"SELECT GEN_ID(PARENT_GEN,0) FROM RDB$DATABASE"))>=100,"Sincronização do generator");
            Sql(cb,"SET GENERATOR PARENT_GEN TO 150");
            DataImportEngine.Run(a,password,b,password,new List<string>{"PARENT"},false,false,CancellationToken.None,m=>{},(n,t)=>{},false,true);
            Check(Convert.ToInt64(Scalar(cb,"SELECT GEN_ID(PARENT_GEN,0) FROM RDB$DATABASE"))==150,"Generator do destino preservado");
            Sql(cb,"ALTER TABLE CHILD ADD EXTRA INTEGER");
            var partial=Run(a,b,password,false,true);
            Check(partial.Any(r=>r.Table=="CHILD"&&r.Warnings.Any(w=>w.Contains("EXTRA"))),"Campo extra informado");
            Check(Run(a,b,password,false,false).All(r=>r.Status=="Concluída"),"Importação parcial");
            Console.WriteLine("Integração Firebird concluída.");
            return 0;
        } catch(Exception ex){Console.WriteLine(ex.ToString());return 1;}
        finally {
            foreach(string file in new[]{a,b})try{if(File.Exists(file))File.Delete(file);}catch(Exception ex){Console.WriteLine("Limpeza: "+ex.Message);}
            try{Directory.Delete(dir);}catch(Exception ex){Console.WriteLine("Limpeza: "+ex.Message);}
        }
    }
}
