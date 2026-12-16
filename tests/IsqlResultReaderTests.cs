using System;
using System.Data;
using System.Reflection;
using System.Runtime.Serialization;
class IsqlResultReaderTests {
 static void Check(bool condition,string name){if(!condition)throw new Exception(name);Console.WriteLine("PASS "+name);}
 static int Main(){try{
  var form=(MainForm)FormatterServices.GetUninitializedObject(typeof(MainForm));
  MethodInfo read=typeof(MainForm).GetMethod("BuildResultTable",BindingFlags.Instance|BindingFlags.NonPublic,null,new Type[]{typeof(string)},null);
  Func<string,DataTable> parse=delegate(string s){return (DataTable)read.Invoke(form,new object[]{s});};
  DataTable duplicate=parse("VLR_DESCONTO  0.00\nNOTAFISCAL  6\nVLR_DESCONTO  0.00\n\n");
  Check(duplicate.Rows.Count==1&&duplicate.Columns.Count==3,"Colunas repetidas permanecem na mesma linha");
  Check(Convert.ToString(duplicate.Rows[0]["VLR_DESCONTO_2"])=="0.00","Segundo valor preservado");
  Check(parse("SUM  0.0000000000000000\n\n").Rows.Count==1,"Soma retorna uma linha");
  Check(parse("ID  1\n\nID  1\n\nID  2\n\n").Rows.Count==3,"Linhas reais repetidas preservadas");
  Check(parse("ID  1\nV  A\n\nID  2\nV  B\n\n").Rows.Count==2,"Multiplas linhas preservadas");
  var state=new QueryResultState{Sql="SELECT SUM(VLR_DESCONTO / 2) FROM MOV_NOTA_ITEM",Table=parse("SUM  1.2500000000000000\n\n")};
  MethodInfo format=typeof(MainForm).GetMethod("TryFormatAggregateDecimal",BindingFlags.Static|BindingFlags.NonPublic);
  object[] formatArgs=new object[]{"1.2500000000000000",state,null};
  Check((bool)format.Invoke(null,formatArgs)&&(string)formatArgs[2]==1.25m.ToString("N2",System.Globalization.CultureInfo.CurrentCulture),"Soma exibida com duas casas");
  System.Threading.Thread.CurrentThread.CurrentCulture=new System.Globalization.CultureInfo("pt-BR");
  Check(NumericDisplay.Format(45.00m)=="45"&&NumericDisplay.Format(0.00m)=="0","Inteiros sem casas decimais");
  Check(NumericDisplay.Format(45.10m)=="45,10"&&NumericDisplay.Format(6.38m)=="6,38","Centavos preservados");
  string whole;
  Check(NumericDisplay.TryFormatWholeDecimal("0.00",out whole)&&whole=="0","Zero recebido do isql");
  Check(NumericDisplay.TryFormatWholeDecimal("45.00",out whole)&&whole=="45","Inteiro recebido do isql");
  Check(!NumericDisplay.TryFormatWholeDecimal("6.38",out whole)&&!NumericDisplay.TryFormatWholeDecimal("08.10.2026",out whole),"Centavos e datas preservados");
  return 0;
 }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}}
}
