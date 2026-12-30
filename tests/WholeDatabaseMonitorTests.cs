using System;
using System.Data;
using System.Collections.Generic;
using System.Reflection;

internal static class WholeDatabaseMonitorTests {
    static void Check(bool condition,string message) { if(!condition)throw new Exception(message); }
    static DataTable Table(string value) {
        var table=new DataTable();table.Columns.Add("ID",typeof(string));table.Columns.Add("CONFIG",typeof(string));
        table.Rows.Add("1",value);return table;
    }
    public static void Main() {
        var compare=typeof(DatabaseMonitorForm).GetMethod("CompareRows",BindingFlags.NonPublic|BindingFlags.Static);
        object[] args={Table("N"),Table("S"),new List<string>{"ID"},null,null,null};
        compare.Invoke(null,args);
        var changes=(List<MonitorFieldChange>)args[5];
        Check(changes.Count==1&&changes[0].Field=="CONFIG"&&changes[0].Before=="N"&&changes[0].After=="S","Alteração por campo");
        Check(((List<string>)args[3]).Count==0&&((List<MonitorNewRecord>)args[4]).Count==0,"Chave preservada");
        args=new object[]{Table("N"),Table("S"),new List<string>(),null,null,null};compare.Invoke(null,args);
        Check(((List<string>)args[3]).Count==1&&((List<MonitorNewRecord>)args[4]).Count==1,"Comparação sem chave");
        Console.WriteLine("Testes do monitoramento concluídos.");
    }
}
