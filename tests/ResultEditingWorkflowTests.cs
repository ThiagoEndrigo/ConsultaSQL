using System;
using System.Data;
using System.Reflection;
using System.Windows.Forms;
internal static class ResultEditingWorkflowTests {
    static QueryResultState CreateResult(string name,Panel panel) {
        var table=new DataTable();table.Columns.Add("VALOR",typeof(string));table.Rows.Add("origem");table.Rows.Add("destino");table.AcceptChanges();
        var grid=new ResultDataGridView{Dock=DockStyle.Fill,DataSource=table,AllowUserToAddRows=false,ReadOnly=true};
        var state=new QueryResultState{TableName=name,Table=table,Grid=grid,MetadataLoaded=true,CanEdit=true};
        grid.Tag=state;panel.Controls.Add(grid);return state;
    }
    [STAThread] static int Main() {
        using(var form=new MainForm()) {
            form.ShowInTaskbar=false;form.StartPosition=FormStartPosition.Manual;form.Left=-2000;form.Top=-2000;
            var left=new Panel{Width=300,Height=150,Left=10,Top=10};
            var right=new Panel{Width=300,Height=150,Left=320,Top=10};
            form.Controls.Add(left);form.Controls.Add(right);left.BringToFront();right.BringToFront();
            var first=CreateResult("AGENDAMENTO",left);var second=CreateResult("CONFIG_ESTACAO",right);
            form.Show();Application.DoEvents();
            var activate=typeof(MainForm).GetMethod("ActivateResult",BindingFlags.Instance|BindingFlags.NonPublic);
            var edit=typeof(MainForm).GetMethod("StartEditing",BindingFlags.Instance|BindingFlags.NonPublic);
            activate.Invoke(form,new object[]{first});edit.Invoke(form,null);Application.DoEvents();
            if(!first.Editing){Console.Error.WriteLine("Origem não entrou em edição.");return 1;}
            second.Grid.CurrentCell=second.Grid.Rows[1].Cells[0];
            activate.Invoke(form,new object[]{second});Application.DoEvents();
            if(!second.Editing||second.Grid.ReadOnly||second.Grid.CurrentCell.RowIndex!=1){Console.Error.WriteLine("Destino perdeu o modo ou a seleção.");return 1;}
            ((ResultDataGridView)second.Grid).PasteTextIntoCurrentCell("colado");
            second.Grid.EndEdit();
            if(Convert.ToString(second.Grid.Rows[1].Cells[0].Value)!="colado"){Console.Error.WriteLine("Colagem no destino falhou.");return 1;}
            first.Editing=false;second.Editing=false;first.Grid.EditMode=DataGridViewEditMode.EditOnKeystrokeOrF2;second.Grid.EditMode=DataGridViewEditMode.EditOnKeystrokeOrF2;
            first.Grid.EndEdit();second.Grid.EndEdit();form.Close();
            Console.WriteLine("Fluxo entre duas grades verificado com metadados simulados.");return 0;
        }
    }
}
