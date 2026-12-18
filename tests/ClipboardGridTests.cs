using System;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

internal static class ClipboardGridTests {
    [DllImport("user32.dll", SetLastError=true)] static extern bool OpenClipboard(IntPtr hwnd);
    [DllImport("user32.dll")] static extern bool CloseClipboard();
    [STAThread] static int Main() {
        using(var ready=new ManualResetEvent(false))
        using(var release=new ManualResetEvent(false)) {
            bool locked=false;
            var thread=new Thread(delegate() {
                for(int i=0;i<20&&!locked;i++){locked=OpenClipboard(IntPtr.Zero);if(!locked)Thread.Sleep(50);}
                ready.Set();
                if(locked){release.WaitOne(15000);CloseClipboard();}
            });
            thread.SetApartmentState(ApartmentState.STA);thread.Start();
            try {
                ready.WaitOne();
                if(!locked){Console.Error.WriteLine("Não foi possível bloquear a área de transferência.");return 2;}
                using(var grid=new ResultDataGridView()) {
                    grid.Columns.Add("TEST","TEST");grid.Rows.Add("teste");grid.CurrentCell=grid.Rows[0].Cells[0];grid.Rows[0].Cells[0].Selected=true;
                    int failures=0;grid.CopyFailed+=(s,e)=>failures++;
                    var method=typeof(ResultDataGridView).GetMethod("ProcessDialogKey",BindingFlags.Instance|BindingFlags.NonPublic);
                    foreach(Keys keys in new[]{Keys.Control|Keys.Insert,Keys.Control|Keys.Shift|Keys.Insert,Keys.Shift|Keys.Insert}) {
                        try { method.Invoke(grid,new object[]{keys});Console.WriteLine("Sem exceção: "+keys); }
                        catch(TargetInvocationException ex){Console.Error.WriteLine("Falha: "+keys+" "+ex.InnerException);return 1;}
                    }
                    if(failures==0){Console.Error.WriteLine("Falha de cópia não observada.");return 1;}
                    Console.WriteLine("Falhas de cópia tratadas: "+failures);return 0;
                }
            } finally {release.Set();thread.Join();}
        }
    }
}
