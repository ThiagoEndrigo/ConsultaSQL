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
        Check(TraceDisplayEvent.IsHeader("2026-12-22T10:23:48.5690 (2996:ABC) EXECUTE_STATEMENT_FINISH"),"Horário ISO do trace");
        Check(TraceDisplayEvent.IsHeader("2026-12-22 10:23:48 (2996:ABC) EXECUTE_STATEMENT_FINISH"),"Horário com espaço");
        var trace=TraceDisplayEvent.Parse("2026-12-22T10:23:48.5690 (2996:ABC) EXECUTE_STATEMENT_FINISH\nStatement 1:\n----\nUPDATE ACESSO SET ATIVO = 1\n");
        Check(trace.Action=="UPDATE"&&trace.Table=="ACESSO"&&trace.Time=="10:23:48","Gravação no trace");
        Check(trace.Fields=="ATIVO","Campo do UPDATE");
        Check(TraceDisplayEvent.UpdateFields("UPDATE T SET A = COALESCE(1, 2), \"Nome\" = 'a,b WHERE c', T.B = 3 WHERE ID = 1")=="A, Nome, B","Campos com expressões e texto");
        var compare=typeof(DatabaseMonitorForm).GetMethod("CompareRows",BindingFlags.NonPublic|BindingFlags.Static);
        object[] args={Table("N"),Table("S"),new List<string>{"ID"},null,null,null};
        compare.Invoke(null,args);
        var changes=(List<MonitorFieldChange>)args[5];
        Check(changes.Count==1&&changes[0].Field=="CONFIG"&&changes[0].Before=="N"&&changes[0].After=="S","Alteração por campo");
        Check(((List<string>)args[3]).Count==0&&((List<MonitorNewRecord>)args[4]).Count==0,"Chave preservada");
        args=new object[]{Table("N"),Table("S"),new List<string>(),null,null,null};compare.Invoke(null,args);
        Check(((List<string>)args[3]).Count==1&&((List<MonitorNewRecord>)args[4]).Count==1,"Comparação sem chave");
        Check(WholeDatabaseReader.FormatValue(new byte[]{1,2})!=WholeDatabaseReader.FormatValue(new byte[]{1,3}),"BLOB alterado");
        Check(WholeDatabaseReader.FormatValue(new byte[]{1,2})==WholeDatabaseReader.FormatValue(new byte[]{1,2}),"BLOB estável");
        Console.WriteLine("Testes do monitoramento concluídos.");
    }
}
