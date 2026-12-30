using System;
using System.ComponentModel;
using System.Data;
using System.Reflection;
using System.Windows.Forms;

internal static class MarkedRowsMenuTests {
    static void OpenMenu(ContextMenuStrip menu) {
        typeof(ToolStripDropDown).GetMethod("OnOpening",BindingFlags.Instance|BindingFlags.NonPublic)
            .Invoke(menu,new object[]{new CancelEventArgs()});
    }
    static void Check(ContextMenuStrip menu,bool expected) {
        OpenMenu(menu);
        int found=0;
        foreach(ToolStripItem item in menu.Items) {
            var parent=item as ToolStripMenuItem;
            if(parent==null)continue;
            if(parent.Text=="Exportar linhas marcadas") {
                if(parent.Available!=expected)throw new Exception("Exportação com visibilidade incorreta.");
                found++;
            }
            if(parent.Text!="Gerar INSERT"&&parent.Text!="Gerar UPDATE")continue;
            foreach(ToolStripItem child in parent.DropDownItems)
                if(child.Text=="Das linhas marcadas...") {
                    if(child.Available!=expected)throw new Exception("Script com visibilidade incorreta.");
                    found++;
                }
        }
        if(found!=3)throw new Exception("Itens esperados não encontrados.");
    }
    [STAThread] static int Main() {
        using(var form=new MainForm()) {
            var table=new DataTable();
            table.Columns.Add("VALOR",typeof(string));
            table.Rows.Add("teste");
            var create=typeof(MainForm).GetMethod("CreateGrid",BindingFlags.Instance|BindingFlags.NonPublic);
            using(var grid=(DataGridView)create.Invoke(form,new object[]{table})) {
                form.ShowInTaskbar=false;
                form.StartPosition=FormStartPosition.Manual;
                form.Location=new System.Drawing.Point(-2000,-2000);
                form.Controls.Add(grid);
                form.Show();
                Application.DoEvents();
                Check(grid.ContextMenuStrip,false);
                grid.Columns["CS_SELECT_ROW"].Visible=true;
                Check(grid.ContextMenuStrip,false);
                grid.Rows[0].Cells["CS_SELECT_ROW"].Value=true;
                Check(grid.ContextMenuStrip,true);
                grid.Rows[0].Cells["CS_SELECT_ROW"].Value=false;
                Check(grid.ContextMenuStrip,false);
                grid.Rows[0].Cells["CS_SELECT_ROW"].Value=true;
                grid.Columns["CS_SELECT_ROW"].Visible=false;
                Check(grid.ContextMenuStrip,false);
            }
        }
        Console.WriteLine("Visibilidade das opções de linhas marcadas verificada.");
        return 0;
    }
}
