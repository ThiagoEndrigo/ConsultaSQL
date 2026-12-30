using System;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

internal static class DataImportTests {
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    static ImportTable Table(string signature,bool required) {
        var t=new ImportTable{Name="T"};
        t.Keys.Add("ID");
        t.Columns.Add(new ImportColumn{Name="ID",Signature="8",Required=true});
        t.Columns.Add(new ImportColumn{Name="VALUE",Signature=signature,Required=required});
        return t;
    }
    static void Reject(ImportTable a,ImportTable b) {
        try{DataImportEngine.Compatible(a,b);}catch(InvalidOperationException){return;}
        throw new Exception("Estrutura incompatível aceita");
    }
    static T Field<T>(object form,string name) {
        return (T)form.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(form);
    }
    [STAThread]
    public static void Main() {
        Check(DataImportEngine.GeneratorIncrement(100,90)==10,"Avanço do generator");
        Check(DataImportEngine.GeneratorIncrement(90,100)==0,"Nunca reduzir o generator");
        Check(DataImportEngine.GeneratorIncrement(Int64.MaxValue,Int64.MinValue)==Int32.MaxValue,"Incremento limitado");
        Check(DataImportEngine.GeneratorIncrement(-2,-5)==3,"Contadores negativos");
        if(Program.ReleaseVersionDisplay=="v0.2.94") {
            ReleaseVersion displayBridge;
            Check(ReleaseVersion.TryParse(Program.VersionDisplay,out displayBridge)&&displayBridge.HasBuild,"Versão exibida");
        }
        ReleaseVersion legacy,first,next,display;
        Check(ReleaseVersion.TryParse("v0.2.91",out legacy),"Versão anterior");
        Check(ReleaseVersion.TryParse("v0.0.1-build.1",out first),"Tag com build");
        Check(ReleaseVersion.TryParse("v0.0.1 - Build 1",out display)&&display.CompareTo(first)==0,"Versão exibida");
        Check(ReleaseVersion.TryParse("v0.0.1-build.2",out next)&&next.CompareTo(first)>0&&first.CompareTo(legacy)>0,"Ordem de atualização");
        Check(!ReleaseVersion.TryParse("v0.0.1-build.0",out next),"Build inválido");
        ReleaseVersion stamp,shown,later;
        Check(ReleaseVersion.TryParse("v0.0.1-build.20261230152039",out stamp),"Tag com horário");
        Check(ReleaseVersion.TryParse("v0.0.1 - Build 2026-12-30 15:20:39 UTC",out shown)&&shown.CompareTo(stamp)==0,"Horário exibido");
        Check(ReleaseVersion.TryParse("v0.0.1-build.20261230152040",out later)&&later.CompareTo(stamp)>0&&stamp.CompareTo(first)>0,"Ordem por horário");
        Check(!ReleaseVersion.TryParse("v0.0.1-build.20261330152039",out later),"Data inválida");
        ReleaseVersion compact,compactDisplay;
        Check(ReleaseVersion.TryParse("v0.0.1-build.20261231-1011",out compact),"Tag compacta");
        Check(ReleaseVersion.TryParse("v0.0.1 • build 20261231-1011",out compactDisplay)&&compact.CompareTo(compactDisplay)==0,"Exibição compacta");
        Check(compact.CompareTo(stamp)>0&&!ReleaseVersion.TryParse("v0.0.1-build.20261231-2511",out later),"Horário inválido");
        var exact=DataImportEngine.Compatible(Table("text",true),Table("text",false));
        Check(exact.Columns.Count==2&&exact.Warnings.Count==0,"Campos compatíveis");
        Reject(Table("text",false),Table("text",true));
        var mismatch=DataImportEngine.Compatible(Table("text",false),Table("number",false));
        Check(mismatch.Columns.Count==1&&mismatch.Warnings.Count==1,"Tipo diferente omitido");
        var extra=Table("text",false);extra.Columns.Add(new ImportColumn{Name="EXTRA",Signature="int"});
        var mapped=DataImportEngine.Compatible(Table("text",false),extra);
        Check(mapped.Columns.Count==2&&mapped.Warnings.Count==1,"Campo extra no destino");
        var sourceExtra=Table("text",false);sourceExtra.Columns.Add(new ImportColumn{Name="SOURCE_ONLY",Signature="int"});
        mapped=DataImportEngine.Compatible(sourceExtra,Table("text",false));
        Check(mapped.Columns.Count==2&&mapped.Warnings.Count==1,"Campo extra na origem");
        extra.Columns[2].Required=true;
        Reject(Table("text",false),extra);
        extra.Columns[2].HasDefault=true;
        Check(DataImportEngine.Compatible(Table("text",false),extra).Warnings.Count==1,"Default no destino");
        var missing=Table("text",false);missing.Keys.Clear();Reject(missing,Table("text",false));
        var badKey=Table("text",false);badKey.Columns[0].Signature="different";Reject(badKey,Table("text",false));
        var different=Table("text",false);different.Columns.RemoveAt(1);
        Check(DataImportEngine.Compatible(Table("text",false),different).Warnings.Count==1,"Campo ausente no destino");
        Check(DataImportEngine.Quote("A\"B")=="\"A\"\"B\"","Escape de identificador");
        Check(typeof(DataImportTests).Assembly.GetManifestResourceNames().Contains("FirebirdClient.dll"),"Driver incorporado");
        using(var form=new DataImportForm("origem","senha-de-teste")) {
            var available=Field<System.Collections.Generic.List<string>>(form,"available");
            var selected=Field<System.Collections.Generic.HashSet<string>>(form,"selected");
            var search=Field<TextBox>(form,"search");var list=Field<CheckedListBox>(form,"tables");
            available.AddRange(new[]{"CLIENTES","PRODUTOS","VENDAS"});
            form.GetType().GetMethod("RenderTables",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(form,null);
            list.SetItemChecked(0,true);search.Text="venda";
            Check(list.MultiColumn&&list.Items.Count==1&&selected.Contains("CLIENTES"),"Filtro preserva seleção");
            list.SetItemChecked(0,true);search.Clear();
            Check(list.Items.Count==3&&list.GetItemChecked(0)&&list.GetItemChecked(2)&&selected.Count==2,"Restauração das marcações");
        }
        Console.WriteLine("Testes de importação passaram.");
    }
}
