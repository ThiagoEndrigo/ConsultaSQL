using System;
using System.Windows.Forms;
internal static class GridPasteEditingTests {
    [STAThread] static int Main() {
        using(var form=new Form())
        using(var grid=new ResultDataGridView()) {
            form.ShowInTaskbar=false;form.StartPosition=FormStartPosition.Manual;form.Left=-2000;form.Top=-2000;
            grid.Dock=DockStyle.Fill;grid.AllowUserToAddRows=false;
            grid.Columns.Add("TEST","TEST");grid.Rows.Add("origem");grid.Rows.Add("destino");
            form.Controls.Add(grid);form.Show();Application.DoEvents();
            grid.Tag=new QueryResultState{Editing=true};grid.EditMode=DataGridViewEditMode.EditOnEnter;
            grid.CurrentCell=grid.Rows[0].Cells[0];grid.Focus();Application.DoEvents();
            grid.CurrentCell=grid.Rows[1].Cells[0];Application.DoEvents();
            var editor=grid.EditingControl as TextBoxBase;
            if(!grid.IsCurrentCellInEditMode||editor==null||editor.SelectedText!="destino"){Console.Error.WriteLine("Editor não foi ativado na célula de destino.");return 1;}
            grid.PasteTextIntoCurrentCell("Texto colado");
            if(editor.Text!="Texto colado"){Console.Error.WriteLine("Colagem falhou.");return 1;}
            grid.EndEdit();
            if(Convert.ToString(grid.Rows[1].Cells[0].Value)!="Texto colado"||Convert.ToString(grid.Rows[0].Cells[0].Value)!="origem"){Console.Error.WriteLine("Valor não confirmado.");return 1;}
            ((QueryResultState)grid.Tag).Editing=false;grid.EditMode=DataGridViewEditMode.EditOnKeystrokeOrF2;grid.EndEdit();form.Close();
            Console.WriteLine("Troca de célula, seleção e colagem verificadas.");return 0;
        }
    }
}
