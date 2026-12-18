using System;
using System.Reflection;
using System.Windows.Forms;
internal static class ClipboardPasteTests {
    [STAThread] static int Main() {
        string text;
        if(!ClipboardCopyHelper.TryGetText(out text)||text.Length==0){Console.Error.WriteLine("Área de transferência sem texto disponível para teste.");return 2;}
        using(var editor=new SqlEditorBox()) {
            editor.Text="antes depois";editor.Select(6,5);
            var method=typeof(SqlEditorBox).GetMethod("ProcessCmdKey",BindingFlags.Instance|BindingFlags.NonPublic);
            bool handled=(bool)method.Invoke(editor,new object[]{Message.Create(IntPtr.Zero,0,IntPtr.Zero,IntPtr.Zero),Keys.Control|Keys.V});
            if(!handled||editor.Text!="antes "+text+"s"){Console.Error.WriteLine("Falha ao colar no editor.");return 1;}
        }
        using(var grid=new ResultDataGridView()) {
            int blocked=0;grid.PasteUnavailable+=(s,e)=>blocked++;
            var method=typeof(ResultDataGridView).GetMethod("ProcessCmdKey",BindingFlags.Instance|BindingFlags.NonPublic);
            method.Invoke(grid,new object[]{Message.Create(IntPtr.Zero,0,IntPtr.Zero,IntPtr.Zero),Keys.Control|Keys.V});
            if(blocked!=1){Console.Error.WriteLine("Falha na proteção de edição.");return 1;}
        }
        Console.WriteLine("Colagem no editor e proteção da grade verificadas.");return 0;
    }
}
