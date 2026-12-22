using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyTitle("Consulta SQL Firebird")]
[assembly: System.Reflection.AssemblyProduct("Consulta SQL Firebird")]
[assembly: System.Reflection.AssemblyVersion("0.2.89.0")]
[assembly: System.Reflection.AssemblyFileVersion("0.2.89.0")]
[assembly: System.Reflection.AssemblyInformationalVersion("v0.2.89")]

internal static class GeneratedFileUX {
    public static void AskOpenFolder(IWin32Window owner,string filePath,string title) {
        if(String.IsNullOrWhiteSpace(filePath))return;
        string fullPath=Path.GetFullPath(filePath),folder=Path.GetDirectoryName(fullPath);
        if(String.IsNullOrWhiteSpace(folder)||!Directory.Exists(folder))return;
        DialogResult answer=MessageBox.Show(owner,"Arquivo gerado com sucesso:\r\n"+fullPath+"\r\n\r\nDeseja abrir a pasta onde ele foi salvo?",title??"Arquivo gerado",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2);
        if(answer!=DialogResult.Yes)return;
        try{Process.Start(new ProcessStartInfo{FileName="explorer.exe",Arguments="\""+folder+"\"",UseShellExecute=true});}
        catch(Exception ex){MessageBox.Show(owner,"O arquivo foi salvo, mas não foi possível abrir a pasta.\r\n\r\n"+folder+"\r\n\r\n"+ex.Message,"Não foi possível abrir a pasta",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
    }
}

internal static class FirebirdOutputText {
    public static readonly Encoding Encoding = System.Text.Encoding.GetEncoding(65001, EncoderFallback.ReplacementFallback, new Windows1252DecoderFallback());
}
internal static class NumericDisplay {
    public static bool TryFormatWholeDecimal(object value,out string formatted) {
        formatted=null;if(value==null||value==DBNull.Value)return false;
        string text=Convert.ToString(value).Trim();
        if(!Regex.IsMatch(text,@"^[+-]?(?:0|[1-9][0-9]*)[.,]0+$"))return false;
        decimal number;if(!Decimal.TryParse(text.Replace(',', '.'),System.Globalization.NumberStyles.AllowLeadingSign|System.Globalization.NumberStyles.AllowDecimalPoint,System.Globalization.CultureInfo.InvariantCulture,out number))return false;
        formatted=Format(number);return true;
    }
    public static string Format(decimal value) {
        decimal rounded=Decimal.Round(value,2,MidpointRounding.ToEven);
        return rounded.ToString(rounded==Decimal.Truncate(rounded)?"N0":"N2",System.Globalization.CultureInfo.CurrentCulture);
    }
}
internal sealed class Windows1252DecoderFallback : DecoderFallback {
    public override int MaxCharCount { get { return 8; } }
    public override DecoderFallbackBuffer CreateFallbackBuffer() { return new Windows1252DecoderFallbackBuffer(); }
}
internal sealed class Windows1252DecoderFallbackBuffer : DecoderFallbackBuffer {
    static readonly System.Text.Encoding Windows1252 = System.Text.Encoding.GetEncoding(1252);
    string pending = "";
    int position;
    public override bool Fallback(byte[] bytesUnknown, int index) {
        if (Remaining > 0) throw new ArgumentException("O buffer de fallback ainda contém caracteres.");
        pending = Windows1252.GetString(bytesUnknown);
        position = 0;
        return pending.Length > 0;
    }
    public override char GetNextChar() { if (position >= pending.Length) return '\0'; return pending[position++]; }
    public override bool MovePrevious() { if (position <= 0) return false; position--; return true; }
    public override int Remaining { get { return pending.Length - position; } }
    public override void Reset() { pending = ""; position = 0; base.Reset(); }
}

// Whole-document assignments reset RichTextBox formatting.
internal sealed class SqlEditorBox : RichTextBox {
    public Action BeforeTextSet;
    public event EventHandler PasteFailed;
    protected override bool ProcessCmdKey(ref Message msg,Keys keyData) {
        if(keyData==(Keys.Control|Keys.V) && !ReadOnly) {
            string text;
            if(!ClipboardCopyHelper.TryGetText(out text)) {
                EventHandler handler=PasteFailed;if(handler!=null)handler(this,EventArgs.Empty);
            } else if(text.Length>0)SelectedText=text;
            return true;
        }
        return base.ProcessCmdKey(ref msg,keyData);
    }
    public override string Text {
        get { return base.Text; }
        set { if(BeforeTextSet!=null)BeforeTextSet(); base.Text=value; }
    }
}

internal sealed class SqlCompletionSuggestion {
    public string DisplayText { get; private set; }
    public string InsertText { get; private set; }
    public SqlCompletionSuggestion(string displayText,string insertText) { DisplayText=displayText??"";InsertText=insertText??DisplayText; }
    public override string ToString() { return DisplayText; }
}
internal sealed class SuggestionPopupForm : Form {
    public SuggestionPopupForm(ListBox list) { FormBorderStyle=FormBorderStyle.FixedToolWindow;ShowInTaskbar=false;StartPosition=FormStartPosition.Manual;TopMost=true;ClientSize=new Size(260,150);Controls.Add(list);list.Dock=DockStyle.Fill; }
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams { get { CreateParams cp=base.CreateParams;cp.ExStyle|=0x08000000;return cp; } }
}
internal static class Program {
    public static string VersionDisplay {
        get {
            var attribute=(System.Reflection.AssemblyInformationalVersionAttribute)System.Attribute.GetCustomAttribute(typeof(Program).Assembly,typeof(System.Reflection.AssemblyInformationalVersionAttribute));
            if(attribute!=null&&!String.IsNullOrWhiteSpace(attribute.InformationalVersion))return attribute.InformationalVersion;
            Version version=typeof(Program).Assembly.GetName().Version;
            return version==null?"v0.0.0":"v"+version.ToString();
        }
    }
    [STAThread] static void Main(string[] args) {
        Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
        string backup=null,database=null;
        if(args!=null)foreach(string arg in args){if(String.IsNullOrWhiteSpace(arg))continue;string extension=Path.GetExtension(arg);if(String.Equals(extension,".fbk",StringComparison.OrdinalIgnoreCase))backup=arg;else if(String.Equals(extension,".fdb",StringComparison.OrdinalIgnoreCase))database=arg;}
        MainForm form=new MainForm(backup,database);
        form.Shown += delegate { CleanupPreviousExecutable(); };
        Application.Run(form);
    }
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
    static extern bool MoveFileEx(string existingFileName,string newFileName,int flags);
    static void CleanupPreviousExecutable() {
        Task.Run(delegate {
            string previous=Process.GetCurrentProcess().MainModule.FileName+".previous";
            for(int attempt=0;attempt<120;attempt++) {
                try {
                    if(!File.Exists(previous))return;
                    FileAttributes attributes=File.GetAttributes(previous);
                    if((attributes&FileAttributes.ReadOnly)!=0)File.SetAttributes(previous,attributes&~FileAttributes.ReadOnly);
                    File.Delete(previous);
                    if(!File.Exists(previous))return;
                } catch {}
                System.Threading.Thread.Sleep(1000);
            }
            try { if(File.Exists(previous))MoveFileEx(previous,null,4); } catch {}
        });
    }
}

internal sealed class BackupPasswordForm : Form {
    public string Password { get { return passwordBox.Text; } }
    readonly TextBox passwordBox;
    public BackupPasswordForm(string backupFile) {
        Text="Senha do banco";Icon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);StartPosition=FormStartPosition.CenterParent;FormBorderStyle=FormBorderStyle.FixedDialog;MinimizeBox=false;MaximizeBox=false;ShowInTaskbar=false;ClientSize=new Size(430,145);
        var label=new Label{Text="Informe a senha do SYSDBA para restaurar:\r\n"+Path.GetFileName(backupFile),AutoSize=false,Location=new Point(14,14),Size=new Size(400,42)};Controls.Add(label);
        passwordBox=new TextBox{Location=new Point(14,60),Size=new Size(400,24),UseSystemPasswordChar=true};Controls.Add(passwordBox);
        var cancel=new Button{Text="Cancelar",DialogResult=DialogResult.Cancel,Location=new Point(248,101),Size=new Size(80,28)};Controls.Add(cancel);
        var ok=new Button{Text="Continuar",DialogResult=DialogResult.OK,Location=new Point(334,101),Size=new Size(80,28)};Controls.Add(ok);AcceptButton=ok;CancelButton=cancel;
    }
}

internal sealed class FieldSchemaInfo { public int Type,Scale,SubType; public string CharacterSet=""; }
internal sealed class GridColumnChoice { public DataGridViewColumn Column; public override string ToString() { string header=String.IsNullOrWhiteSpace(Column.HeaderText)?Column.Name:Column.HeaderText;return String.Equals(header,Column.Name,StringComparison.OrdinalIgnoreCase)?header:header+" ("+Column.Name+")"; } } internal sealed class SavedCellHighlight { public Dictionary<string,object> IdentityValues=new Dictionary<string,object>(StringComparer.OrdinalIgnoreCase); public HashSet<string> ChangedFields=new HashSet<string>(StringComparer.OrdinalIgnoreCase); }internal sealed class QueryResultState { public string Sql="",TableName="",DbKeyColumn=""; public DataTable Table; public DataGridView Grid; public TextBox MetadataText; public TabPage MetadataPage; public Label MetadataHint; public bool DisplayMetadataLoading=false; public List<string> PrimaryKey=new List<string>(); public List<string> ReadOnlyColumns=new List<string>(); public Dictionary<string,int> FieldTypes=new Dictionary<string,int>(StringComparer.OrdinalIgnoreCase); public Dictionary<string,int> FieldScales=new Dictionary<string,int>(StringComparer.OrdinalIgnoreCase); public Dictionary<string,int> FieldSubTypes=new Dictionary<string,int>(StringComparer.OrdinalIgnoreCase); public Dictionary<string,string> FieldCharacterSets=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase); public bool CanEdit=false, Editing=false, MetadataLoaded=false, UseOriginalValuesAsIdentity=false, UseDbKeyIdentity=false, Duplicating=false, QuickFilterPending=false; public DataRow DuplicateSourceRow; public Dictionary<DataRow,HashSet<string>> SavedChangedCells=new Dictionary<DataRow,HashSet<string>>(); public int SearchHighlightColumn=-1; public string QuickFilterText="",QuickFilterColumn=""; public TextBox QuickFilterInput; public ComboBox QuickFilterColumnInput; public Label QuickFilterCount; public System.Windows.Forms.Timer QuickFilterTimer; public Panel QuickFilterBar; public TableLayoutPanel QuickFilterLayout; }
internal sealed class ResultDataGridView : DataGridView, IMessageFilter {
    public Action<bool,bool> NavigateHomeEnd;
    bool HandleHomeEnd(Keys keyData) {
        Keys key=keyData&Keys.KeyCode;
        if((key!=Keys.Home&&key!=Keys.End)||IsCurrentCellInEditMode||NavigateHomeEnd==null)return false;
        NavigateHomeEnd(key==Keys.End,(keyData&Keys.Control)==Keys.Control);
        return true;
    }
    bool HandleCopyShortcut(Keys keyData) {
        if(IsCurrentCellInEditMode || (keyData!=(Keys.Control|Keys.C) && keyData!=(Keys.Control|Keys.Insert)))return false;
        try {
            bool copied;
            if(SelectedCells.Count>1) {
                DataObject content=GetClipboardContent();
                if(content==null)return true;
                copied=ClipboardCopyHelper.TrySetData(content);
            } else {
                if(CurrentCell==null || CurrentCell.Value==null || CurrentCell.Value==DBNull.Value)return true;
                copied=ClipboardCopyHelper.TrySetText(Convert.ToString(CurrentCell.Value));
            }
            if(!copied)ReportCopyFailure();
            else { EventHandler handler=CopySucceeded;if(handler!=null)handler(this,EventArgs.Empty); }
        } catch(ExternalException) { ReportCopyFailure(); }
          catch(InvalidOperationException) { ReportCopyFailure(); }
        return true;
    }
    public event EventHandler CopySucceeded;
    public event EventHandler CopyFailed;
    public event EventHandler PasteUnavailable;
    public event EventHandler PasteFailed;
    public ResultDataGridView() { Application.AddMessageFilter(this); }
    protected override void OnCellEnter(DataGridViewCellEventArgs e) {
        base.OnCellEnter(e);
        QueueCellEditor(e.RowIndex,e.ColumnIndex);
    }
    protected override void OnCellClick(DataGridViewCellEventArgs e) {
        base.OnCellClick(e);
        QueueCellEditor(e.RowIndex,e.ColumnIndex);
    }
    void QueueCellEditor(int row,int column) {
        QueryResultState state=Tag as QueryResultState;
        if(state==null || !state.Editing || !IsHandleCreated || row<0 || column<0)return;
        BeginInvoke((Action)delegate {
            if(IsDisposed || !state.Editing || ReadOnly || CurrentCell==null ||
               CurrentCell.RowIndex!=row || CurrentCell.ColumnIndex!=column || CurrentCell.ReadOnly)return;
            if(!IsCurrentCellInEditMode && !BeginEdit(true))return;
            TextBoxBase editor=EditingControl as TextBoxBase;
            if(editor!=null && !editor.ReadOnly)editor.SelectAll();
        });
    }
    protected override void Dispose(bool disposing) {
        if(disposing)Application.RemoveMessageFilter(this);
        base.Dispose(disposing);
    }
    void ReportPasteFailure() {
        EventHandler handler=PasteFailed;if(handler!=null)handler(this,EventArgs.Empty);
    }
    public bool PasteIntoCurrentCell() {
        QueryResultState state=Tag as QueryResultState;
        if(state==null || !state.Editing || ReadOnly || CurrentCell==null || CurrentCell.ReadOnly) {
            EventHandler unavailable=PasteUnavailable;if(unavailable!=null)unavailable(this,EventArgs.Empty);
            return true;
        }
        string text;
        if(!ClipboardCopyHelper.TryGetText(out text)){ReportPasteFailure();return true;}
        return PasteTextIntoCurrentCell(text);
    }
    public bool PasteTextIntoCurrentCell(string text) {
        QueryResultState state=Tag as QueryResultState;
        if(state==null || !state.Editing || ReadOnly || CurrentCell==null || CurrentCell.ReadOnly) {
            EventHandler unavailable=PasteUnavailable;if(unavailable!=null)unavailable(this,EventArgs.Empty);
            return true;
        }
        if(String.IsNullOrEmpty(text)){ReportPasteFailure();return true;}
        if(!IsCurrentCellInEditMode && !BeginEdit(true)){ReportPasteFailure();return true;}
        TextBoxBase editor=EditingControl as TextBoxBase;
        if(editor==null || editor.ReadOnly){ReportPasteFailure();return true;}
        editor.SelectedText=text;
        return true;
    }
    public bool PreFilterMessage(ref Message message) {
        if(message.Msg!=0x0100 || (Keys)(int)message.WParam!=Keys.V || Control.ModifierKeys!=Keys.Control)return false;
        Control target=Control.FromHandle(message.HWnd);
        Control parent=target;
        while(parent!=null && parent!=this)parent=parent.Parent;
        if(parent!=this)return false;
        TextBoxBase textEditor=target as TextBoxBase;
        if(textEditor!=null) {
            if(textEditor.ReadOnly)return true;
            string text;
            if(!ClipboardCopyHelper.TryGetText(out text) || text.Length==0)ReportPasteFailure();
            else textEditor.SelectedText=text;
            return true;
        }
        return PasteIntoCurrentCell();
    }
    bool HandlePasteShortcut(Keys keyData) {
        if(keyData!=(Keys.Control|Keys.V))return false;
        return PasteIntoCurrentCell();
    }    void ReportCopyFailure() { EventHandler handler=CopyFailed;if(handler!=null)handler(this,EventArgs.Empty); }
    protected override bool ProcessCmdKey(ref Message msg,Keys keyData) {
        if(HandlePasteShortcut(keyData)||HandleCopyShortcut(keyData)||HandleHomeEnd(keyData))return true;
        try { return base.ProcessCmdKey(ref msg,keyData); }
        catch(ExternalException) {
            ReportCopyFailure();return true;
        }
    }
    protected override bool ProcessDialogKey(Keys keyData) {
        if(HandlePasteShortcut(keyData)||HandleCopyShortcut(keyData)||HandleHomeEnd(keyData))return true;
        try { return base.ProcessDialogKey(keyData); }
        catch(ExternalException) {
            ReportCopyFailure();return true;
        }
    }
}
internal sealed class ResultGridDivider : Panel {
    public TableLayoutPanel UpperCard,LowerCard;
    bool dragging=false,hovered=false;int startY,upperStart,lowerStart;
    public ResultGridDivider() { Cursor=Cursors.HSplit;BackColor=Color.FromArgb(192,198,204);SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);AccessibleRole=AccessibleRole.SplitButton; }
    protected override void OnPaint(PaintEventArgs e) { base.OnPaint(e);Color line=hovered||dragging?Color.FromArgb(45,115,180):Color.FromArgb(120,130,140);using(var pen=new Pen(line,hovered||dragging?2:1)){int x=Width/2;for(int offset=-9;offset<=9;offset+=6)e.Graphics.DrawLine(pen,x+offset,Height/2-1,x+offset+3,Height/2-1);e.Graphics.DrawLine(pen,4,0,Width-5,0);e.Graphics.DrawLine(pen,4,Height-1,Width-5,Height-1);} }
    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e);hovered=true;Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e);if(!dragging){hovered=false;Invalidate();} }
    protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e);if(e.Button!=MouseButtons.Left||UpperCard==null||LowerCard==null)return;Point screen=PointToScreen(e.Location);startY=screen.Y;upperStart=UpperCard.Height;lowerStart=LowerCard.Height;dragging=true;Capture=true;Invalidate(); }
    protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e);if(!dragging||!Capture)return;Point screen=PointToScreen(e.Location);int delta=screen.Y-startY;delta=Math.Max(120-upperStart,Math.Min(lowerStart-120,delta));UpperCard.Height=upperStart+delta;LowerCard.Height=lowerStart-delta; }
    protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e);if(e.Button==MouseButtons.Left){dragging=false;Capture=false;Invalidate();} }
    protected override void OnMouseDoubleClick(MouseEventArgs e) { base.OnMouseDoubleClick(e);if(e.Button!=MouseButtons.Left||UpperCard==null||LowerCard==null)return;int total=UpperCard.Height+LowerCard.Height;int upper=Math.Max(120,Math.Min(total-120,total/2));UpperCard.Height=upper;LowerCard.Height=total-upper; }
}internal sealed class BlobViewerForm : Form {
    readonly byte[] rawBytes; readonly string suggestedExtension;
    public BlobViewerForm(string title,string description,string content,byte[] bytes,bool isText,string extension,Image previewImage) {
        rawBytes=bytes??new byte[0];suggestedExtension=String.IsNullOrWhiteSpace(extension)?(isText?"txt":"bin"):extension;Text=title;Icon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);StartPosition=FormStartPosition.CenterParent;Width=850;Height=620;MinimumSize=new Size(560,360);
        var root=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(10),ColumnCount=1,RowCount=3};root.RowStyles.Add(new RowStyle(SizeType.AutoSize));root.RowStyles.Add(new RowStyle(SizeType.Percent,100));root.RowStyles.Add(new RowStyle(SizeType.AutoSize));Controls.Add(root);
        var info=new Label{Text=description,AutoSize=true,MaximumSize=new Size(800,0),Padding=new Padding(0,0,0,8)};root.Controls.Add(info,0,0);
        var preview=new Panel{Dock=DockStyle.Fill,BackColor=Color.FromArgb(248,249,250)};var text=new TextBox{Dock=DockStyle.Fill,Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Both,WordWrap=false,MaxLength=Int32.MaxValue,Font=new Font("Consolas",9),BackColor=Color.FromArgb(248,249,250),Text=content??""};preview.Controls.Add(text);
        PictureBox picture=null;if(previewImage!=null){picture=new PictureBox{Dock=DockStyle.Fill,SizeMode=PictureBoxSizeMode.Zoom,BackColor=Color.FromArgb(248,249,250),Image=previewImage};preview.Controls.Add(picture);text.Visible=false;}root.Controls.Add(preview,0,1);
        var buttons=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,FlowDirection=FlowDirection.RightToLeft,Padding=new Padding(0,8,0,0)};var close=new Button{Text="Fechar",DialogResult=DialogResult.OK,AutoSize=true};var save=new Button{Text="Salvar conteúdo...",AutoSize=true};save.Click+=(s,e)=>{using(var dialog=new SaveFileDialog{Title="Salvar conteúdo do BLOB",FileName="conteudo_"+DateTime.Now.ToString("yyyyMMdd_HHmmss",System.Globalization.CultureInfo.InvariantCulture)+"."+suggestedExtension,Filter="Todos os arquivos (*.*)|*.*",AddExtension=false})if(dialog.ShowDialog(this)==DialogResult.OK)try{File.WriteAllBytes(dialog.FileName,rawBytes);MessageBox.Show(this,"Conteúdo salvo em:\r\n"+dialog.FileName,"BLOB salvo",MessageBoxButtons.OK,MessageBoxIcon.Information);GeneratedFileUX.AskOpenFolder(this,dialog.FileName,"Conteúdo salvo");}catch(Exception ex){MessageBox.Show(this,"Não foi possível salvar o conteúdo.\r\n\r\n"+ex.Message,"Falha ao salvar BLOB",MessageBoxButtons.OK,MessageBoxIcon.Error);}};
        var copy=new Button{Text="Copiar texto",AutoSize=true,Enabled=isText};copy.Click+=(s,e)=>{try{Clipboard.SetText(text.Text);MessageBox.Show(this,"Conteúdo copiado.","Copiado",MessageBoxButtons.OK,MessageBoxIcon.Information);}catch(Exception ex){MessageBox.Show(this,"Não foi possível copiar o conteúdo.\r\n\r\n"+ex.Message,"Falha ao copiar",MessageBoxButtons.OK,MessageBoxIcon.Warning);}};
        bool showingHex=false;var hex=new Button{Text="Ver bytes (hex)",AutoSize=true};hex.Click+=(s,e)=>{if(picture!=null)picture.Visible=showingHex;text.Visible=!showingHex;if(showingHex){text.Text=content??"";hex.Text="Ver bytes (hex)";}else{var formatted=new StringBuilder(rawBytes.Length*3);for(int i=0;i<rawBytes.Length;i++){if(i>0)formatted.Append(i%16==0?Environment.NewLine:" ");formatted.Append(rawBytes[i].ToString("X2"));}text.Text=formatted.ToString();hex.Text="Ver conteúdo";}showingHex=!showingHex;copy.Enabled=isText&&!showingHex;};buttons.Controls.Add(close);buttons.Controls.Add(save);buttons.Controls.Add(copy);buttons.Controls.Add(hex);root.Controls.Add(buttons,0,2);AcceptButton=close;CancelButton=close;
        FormClosed+=(s,e)=>{if(previewImage!=null)previewImage.Dispose();};
    }
}

internal sealed class GbakProgressForm : Form {
    readonly Label message;
    readonly TextBox details;
    readonly object reportLock=new object();
    readonly Queue<string> pendingReports=new Queue<string>();
    bool reportScheduled=false;
    public GbakProgressForm(string title,string initialMessage) {
        Text=title;Icon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);StartPosition=FormStartPosition.CenterParent;FormBorderStyle=FormBorderStyle.FixedDialog;ControlBox=false;ShowInTaskbar=false;ClientSize=new Size(520,190);MinimumSize=new Size(520,190);MaximumSize=new Size(520,190);
        var root=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(14),ColumnCount=1,RowCount=3};root.RowStyles.Add(new RowStyle(SizeType.AutoSize));root.RowStyles.Add(new RowStyle(SizeType.Absolute,28));root.RowStyles.Add(new RowStyle(SizeType.Percent,100));Controls.Add(root);
        message=new Label{Text=initialMessage,AutoSize=true,MaximumSize=new Size(480,0),Margin=new Padding(0,0,0,10)};root.Controls.Add(message,0,0);
        var progress=new ProgressBar{Dock=DockStyle.Fill,Style=ProgressBarStyle.Marquee,MarqueeAnimationSpeed=25,Margin=new Padding(0,0,0,10)};root.Controls.Add(progress,0,1);
        details=new TextBox{Dock=DockStyle.Fill,Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,WordWrap=true,BackColor=Color.FromArgb(243,244,246),Font=new Font("Consolas",8.5f)};details.Text="Aguardando o Firebird iniciar a operação...";root.Controls.Add(details,0,2);
    }
    public void Report(string line) {
        if(String.IsNullOrWhiteSpace(line)||IsDisposed)return;
        if(!InvokeRequired){ApplyReports(new string[]{line});return;}
        bool schedule=false;lock(reportLock){pendingReports.Enqueue(line.Trim());while(pendingReports.Count>25)pendingReports.Dequeue();if(!reportScheduled){reportScheduled=true;schedule=true;}}
        if(schedule)try{BeginInvoke(new Action(FlushReports));}catch(ObjectDisposedException){lock(reportLock)reportScheduled=false;}catch(InvalidOperationException){lock(reportLock)reportScheduled=false;}
    }
    void FlushReports() {
        string[] lines;lock(reportLock){lines=pendingReports.ToArray();pendingReports.Clear();reportScheduled=false;}ApplyReports(lines);
    }
    void ApplyReports(string[] lines) {
        try { if(IsDisposed||lines==null||lines.Length==0)return;string latest=lines[lines.Length-1];message.Text="Firebird: "+latest;foreach(string line in lines)details.AppendText(line+Environment.NewLine);if(details.TextLength>12000){details.Text=details.Text.Substring(details.TextLength-9000);details.SelectionStart=details.TextLength;details.ScrollToCaret();} }
        catch(ObjectDisposedException){} catch(InvalidOperationException){}
    }
}

internal static class ClipboardCopyHelper {
    public static bool TryGetText(out string text) {
        text="";
        for(int attempt=0;attempt<5;attempt++) {
            try { text=Clipboard.GetText(TextDataFormat.UnicodeText);return true; }
            catch(ExternalException) { }
            catch(InvalidOperationException) { }
            if(attempt<4)Thread.Sleep(60);
        }
        return false;
    }
    public static bool TrySetText(string text) {
        return TrySetData(text??"");
    }
    public static bool TrySetData(object data) {
        try{Clipboard.SetDataObject(data,true,8,100);return true;}
        catch(ExternalException){return false;}
        catch(InvalidOperationException){return false;}
    }
}
internal sealed class SelectionCopyTextBox : TextBox {
    public event EventHandler CopyFailed;
    protected override bool ProcessCmdKey(ref Message msg,Keys keyData) { if(keyData==(Keys.Control|Keys.C)){if(SelectionLength>0&&!ClipboardCopyHelper.TrySetText(SelectedText)){EventHandler handler=CopyFailed;if(handler!=null)handler(this,EventArgs.Empty);}return true;}return base.ProcessCmdKey(ref msg,keyData); }
}internal sealed class MonitorQueryState { public string Name,Sql; public DataTable Previous; public List<string> KeyColumns=new List<string>(); public bool MetadataLoaded=false; public MonitorQueryState(string name,string sql){Name=name;Sql=sql;} }
internal sealed class MonitorFieldChange { public string Key,Field,Before,After; public MonitorFieldChange(string key,string field,string before,string after){Key=key;Field=field;Before=before;After=after;} }
internal sealed class MonitorNewRecord { public string Key,Summary,Details; public MonitorNewRecord(string key,string summary,string details){Key=key;Summary=summary;Details=details;} }

internal sealed class DatabaseTableSnapshot {
    public string Name;
    public List<string> Keys=new List<string>();
    public DataTable Data;
    public string Fingerprint;
    public string Schema;
    public List<string> Fields=new List<string>();
}
internal static class WholeDatabaseReader {
    internal static bool IsConnectionReadFailure(Exception error) {
        for(Exception current=error;current!=null;current=current.InnerException)
            if(current is IOException||current.Message.IndexOf("Error reading data from the connection",StringComparison.OrdinalIgnoreCase)>=0)return true;
        return false;
    }
    static DataTable ReadIsqlQuery(string sql,string exe,string database,string password,CancellationToken token) {
        token.ThrowIfCancellationRequested();string diagnostic;
        DataTable data=MainForm.RunSelectIsql(sql,exe,database,password,null,token,true,out diagnostic);
        token.ThrowIfCancellationRequested();
        if(!String.IsNullOrWhiteSpace(diagnostic))throw new InvalidOperationException(diagnostic);
        return data;
    }
    public static List<DatabaseTableSnapshot> ReadIsql(string exe,string database,string password,CancellationToken token,Action<string> progress=null) {
        var tables=new List<DatabaseTableSnapshot>();
        var byName=new Dictionary<string,DatabaseTableSnapshot>(StringComparer.Ordinal);
        DataTable names=ReadIsqlQuery("SELECT TRIM(RDB$RELATION_NAME) AS TNAME FROM RDB$RELATIONS WHERE COALESCE(RDB$SYSTEM_FLAG,0)=0 AND RDB$VIEW_BLR IS NULL ORDER BY RDB$RELATION_NAME",exe,database,password,token);
        foreach(DataRow row in names.Rows){var table=new DatabaseTableSnapshot{Name=Convert.ToString(row["TNAME"]).Trim()};tables.Add(table);byName.Add(table.Name,table);}
        DataTable fields=ReadIsqlQuery("SELECT TRIM(RF.RDB$RELATION_NAME) AS TNAME, TRIM(RF.RDB$FIELD_NAME) AS FNAME, TRIM(RF.RDB$FIELD_SOURCE) AS FSOURCE FROM RDB$RELATION_FIELDS RF JOIN RDB$FIELDS F ON F.RDB$FIELD_NAME=RF.RDB$FIELD_SOURCE WHERE F.RDB$FIELD_TYPE<>261 ORDER BY RF.RDB$RELATION_NAME,RF.RDB$FIELD_POSITION",exe,database,password,token);
        foreach(DataRow row in fields.Rows){DatabaseTableSnapshot table;if(byName.TryGetValue(Convert.ToString(row["TNAME"]).Trim(),out table)){string field=Convert.ToString(row["FNAME"]).Trim();table.Fields.Add(field);table.Schema+=field+":"+Convert.ToString(row["FSOURCE"]).Trim()+"|";}}
        DataTable keys=ReadIsqlQuery("SELECT TRIM(C.RDB$RELATION_NAME) AS TNAME, TRIM(S.RDB$FIELD_NAME) AS FNAME FROM RDB$RELATION_CONSTRAINTS C JOIN RDB$INDEX_SEGMENTS S ON S.RDB$INDEX_NAME=C.RDB$INDEX_NAME WHERE C.RDB$CONSTRAINT_TYPE='PRIMARY KEY' ORDER BY C.RDB$RELATION_NAME,S.RDB$FIELD_POSITION",exe,database,password,token);
        foreach(DataRow row in keys.Rows){DatabaseTableSnapshot table;if(byName.TryGetValue(Convert.ToString(row["TNAME"]).Trim(),out table))table.Keys.Add(Convert.ToString(row["FNAME"]).Trim());}
        foreach(var table in tables) {
            token.ThrowIfCancellationRequested();table.Data=new DataTable();
            foreach(string field in table.Fields)table.Data.Columns.Add(field,typeof(string));
        }
        const int batchSize=40;
        for(int start=0;start<tables.Count;start+=batchSize) {
            token.ThrowIfCancellationRequested();int end=Math.Min(start+batchSize,tables.Count);
            if(progress!=null)progress("isql · lote "+(start/batchSize+1).ToString()+"/"+((tables.Count+batchSize-1)/batchSize).ToString());
            var script=new StringBuilder();
            for(int index=start;index<end;index++) {
                var table=tables[index];if(table.Fields.Count==0)continue;
                script.Append("SELECT CAST(").Append(index.ToString()).Append(" AS VARCHAR(12)) AS CS_TABLE");
                for(int i=0;i<table.Fields.Count;i++)script.Append(",\n\"").Append(table.Fields[i].Replace("\"","\"\"")).Append("\" AS CSF").Append(i.ToString("D4"));
                script.Append("\nFROM \"").Append(table.Name.Replace("\"","\"\"")).AppendLine("\";");
            }
            if(script.Length==0)continue;
            string diagnostic;
            MainForm.RunSelectIsql(script.ToString(),exe,database,password,delegate(DataTable unused,List<Dictionary<string,string>> rows) {
                foreach(var source in rows) {
                    token.ThrowIfCancellationRequested();
                    int index;if(!source.ContainsKey("CS_TABLE")||!Int32.TryParse(source["CS_TABLE"].Trim(),out index)||index<start||index>=end)throw new InvalidOperationException("Resposta inesperada do isql no lote.");
                    var table=tables[index];DataRow target=table.Data.NewRow();
                    for(int i=0;i<table.Fields.Count;i++){string value=source["CSF"+i.ToString("D4")];target[i]=String.Equals(value.Trim(),"<null>",StringComparison.OrdinalIgnoreCase)?(object)DBNull.Value:value;}
                    table.Data.Rows.Add(target);
                }
                return true;
            },token,true,out diagnostic);
            token.ThrowIfCancellationRequested();
            if(!String.IsNullOrWhiteSpace(diagnostic))throw new InvalidOperationException("Falha no lote de tabelas "+(start+1).ToString()+" a "+end.ToString()+"."+Environment.NewLine+diagnostic);
        }
        return tables;
    }
    static CancellationTokenRegistration RegisterCommandCancellation(System.Data.Common.DbCommand command,CancellationToken token) {
        return token.Register(delegate {
            ThreadPool.QueueUserWorkItem(delegate { try { command.Cancel(); } catch {} });
        });
    }
    static string Fingerprint(System.Data.Common.DbConnection connection,System.Data.Common.DbTransaction transaction,DatabaseTableSnapshot table,CancellationToken token) {
        string keys=String.Join(", ",table.Keys.ConvertAll(delegate(string k){return "\""+k.Replace("\"","\"\"")+"\"";}).ToArray());
        using(var command=connection.CreateCommand()) {
            command.Transaction=transaction;
            command.CommandText="SELECT "+keys+", RDB$RECORD_VERSION FROM \""+table.Name.Replace("\"","\"\"")+"\" ORDER BY "+keys;
            using(var cancellation=RegisterCommandCancellation(command,token))
            using(var hash=System.Security.Cryptography.SHA256.Create())
            using(var stream=new System.Security.Cryptography.CryptoStream(Stream.Null,hash,System.Security.Cryptography.CryptoStreamMode.Write))
            using(var writer=new BinaryWriter(stream)) {
                writer.Write(keys);writer.Write(table.Schema??"");
                using(var reader=command.ExecuteReader())while(reader.Read()) {
                    token.ThrowIfCancellationRequested();
                    for(int i=0;i<reader.FieldCount;i++)writer.Write(reader.IsDBNull(i)?"":FormatValue(reader.GetValue(i)));
                }
                writer.Flush();stream.FlushFinalBlock();return Convert.ToBase64String(hash.Hash);
            }
        }
    }
    public static List<DatabaseTableSnapshot> Read(string database,string password,CancellationToken token,Dictionary<string,string> previous,Action<string> progress=null) {
        token.ThrowIfCancellationRequested();
        string dll=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"FirebirdSql.Data.FirebirdClient.dll");
        if(!File.Exists(dll))throw new InvalidOperationException("A biblioteca FirebirdSql.Data.FirebirdClient.dll deve estar na pasta do ConsultaSQL.");
        var assembly=System.Reflection.Assembly.LoadFrom(dll);
        Type type=assembly.GetType("FirebirdSql.Data.FirebirdClient.FbConnection",true);
        var settings=new System.Data.Common.DbConnectionStringBuilder();
        settings["Database"]=database;settings["User"]="SYSDBA";settings["Password"]=password;settings["Charset"]="UTF8";
        using(var connection=(System.Data.Common.DbConnection)Activator.CreateInstance(type)) {
            connection.ConnectionString=settings.ConnectionString;connection.Open();token.ThrowIfCancellationRequested();
            using(var transaction=connection.BeginTransaction()) {
                var tables=new List<DatabaseTableSnapshot>();
                using(var command=connection.CreateCommand()) {
                    command.Transaction=transaction;
                    command.CommandText="SELECT TRIM(RDB$RELATION_NAME) FROM RDB$RELATIONS WHERE COALESCE(RDB$SYSTEM_FLAG,0)=0 AND RDB$VIEW_BLR IS NULL ORDER BY RDB$RELATION_NAME";
                    using(var cancellation=RegisterCommandCancellation(command,token))
                    using(var reader=command.ExecuteReader())while(reader.Read()){token.ThrowIfCancellationRequested();tables.Add(new DatabaseTableSnapshot{Name=reader.GetString(0).Trim()});}
                }
                var byName=new Dictionary<string,DatabaseTableSnapshot>(StringComparer.Ordinal);
                foreach(var table in tables)byName.Add(table.Name,table);
                using(var command=connection.CreateCommand()) {
                    command.Transaction=transaction;
                    command.CommandText="SELECT TRIM(RF.RDB$RELATION_NAME), TRIM(RF.RDB$FIELD_NAME), TRIM(RF.RDB$FIELD_SOURCE), F.RDB$FIELD_TYPE FROM RDB$RELATION_FIELDS RF JOIN RDB$FIELDS F ON F.RDB$FIELD_NAME=RF.RDB$FIELD_SOURCE ORDER BY RF.RDB$RELATION_NAME,RF.RDB$FIELD_POSITION";
                    using(var cancellation=RegisterCommandCancellation(command,token))
                    using(var reader=command.ExecuteReader())while(reader.Read()) {
                        token.ThrowIfCancellationRequested();DatabaseTableSnapshot table;
                        if(byName.TryGetValue(reader.GetString(0).Trim(),out table)&&Convert.ToInt32(reader.GetValue(3))!=261) {
                            string field=reader.GetString(1).Trim();table.Fields.Add(field);
                            table.Schema+=field+":"+reader.GetString(2).Trim()+"|";
                        }
                    }
                }
                using(var command=connection.CreateCommand()) {
                    command.Transaction=transaction;
                    command.CommandText="SELECT TRIM(C.RDB$RELATION_NAME), TRIM(S.RDB$FIELD_NAME) FROM RDB$RELATION_CONSTRAINTS C JOIN RDB$INDEX_SEGMENTS S ON S.RDB$INDEX_NAME=C.RDB$INDEX_NAME WHERE C.RDB$CONSTRAINT_TYPE='PRIMARY KEY' ORDER BY C.RDB$RELATION_NAME,S.RDB$FIELD_POSITION";
                    using(var cancellation=RegisterCommandCancellation(command,token))
                    using(var reader=command.ExecuteReader())while(reader.Read()){token.ThrowIfCancellationRequested();DatabaseTableSnapshot table;if(byName.TryGetValue(reader.GetString(0).Trim(),out table))table.Keys.Add(reader.GetString(1).Trim());}
                }
                bool versionSupported=true;
                int index=0;
                foreach(var table in tables) {
                    if(progress!=null)progress("Driver · "+(++index).ToString()+"/"+tables.Count.ToString()+" · "+table.Name);
                    token.ThrowIfCancellationRequested();
                    try {
                        if(table.Fields.Count==0){table.Data=new DataTable();continue;}
                        string oldFingerprint;bool known=previous.TryGetValue(table.Name,out oldFingerprint);
                        if(versionSupported&&table.Keys.Count>0&&(!known||oldFingerprint!=null)) {
                            try {table.Fingerprint=Fingerprint(connection,transaction,table,token);}
                            catch(System.Data.Common.DbException ex) {
                                token.ThrowIfCancellationRequested();
                                if(ex.Message.IndexOf("RDB$RECORD_VERSION",StringComparison.OrdinalIgnoreCase)<0)throw;
                                versionSupported=false;
                            }
                            if(table.Fingerprint!=null&&known&&table.Fingerprint==oldFingerprint)continue;
                        }
                        using(var command=connection.CreateCommand()) {
                            command.Transaction=transaction;
                            string fields=String.Join(", ",table.Fields.ConvertAll(delegate(string field){return "\""+field.Replace("\"","\"\"")+"\"";}).ToArray());
                            command.CommandText="SELECT "+fields+" FROM \""+table.Name.Replace("\"","\"\"")+"\"";
                            using(var cancellation=RegisterCommandCancellation(command,token))
                            using(var reader=command.ExecuteReader()) {
                                var data=new DataTable();
                                for(int i=0;i<reader.FieldCount;i++)data.Columns.Add(reader.GetName(i),typeof(string));
                                while(reader.Read()) {
                                    token.ThrowIfCancellationRequested();
                                    DataRow row=data.NewRow();
                                    for(int i=0;i<reader.FieldCount;i++)if(!reader.IsDBNull(i))row[i]=FormatValue(reader.GetValue(i));
                                    data.Rows.Add(row);
                                }
                                table.Data=data;
                            }
                        }
                    } catch(Exception ex){token.ThrowIfCancellationRequested();throw new InvalidOperationException("Falha ao ler a tabela "+table.Name+". Nenhuma comparação deste ciclo foi aplicada.",ex);}
                }
                token.ThrowIfCancellationRequested();transaction.Commit();return tables;
            }
        }
    }
    internal static string FormatValue(object value) {
        byte[] bytes=value as byte[];
        if(bytes!=null){using(var hash=System.Security.Cryptography.SHA256.Create())return "[BLOB/binário SHA-256: "+BitConverter.ToString(hash.ComputeHash(bytes)).Replace("-","")+"]";}
        if(value is DateTime)return ((DateTime)value).ToString("O",System.Globalization.CultureInfo.InvariantCulture);
        return Convert.ToString(value,System.Globalization.CultureInfo.InvariantCulture);
    }
}

internal sealed class TraceDisplayEvent {
    public string Time,Action,Table,Sql,Raw,Fields="";
    public List<string> FieldNames=new List<string>();
    public static string UpdateFields(string sql) {
        return String.Join(", ",UpdateFieldNames(sql).ToArray());
    }
    public static List<string> UpdateFieldNames(string sql) {
        var fields=new List<string>();
        if(String.IsNullOrWhiteSpace(sql))return fields;
        int set=-1,begin=-1,depth=0;char quote='\0';var parts=new List<string>();
        for(int i=0;i<sql.Length;i++) {
            char c=sql[i];
            if(quote!='\0'){if(c==quote){if(i+1<sql.Length&&sql[i+1]==quote)i++;else quote='\0';}continue;}
            if(c=='\''||c=='"'){quote=c;continue;}
            if(c=='('){depth++;continue;}if(c==')'){depth=Math.Max(0,depth-1);continue;}
            if(depth!=0)continue;
            bool boundary=i==0||!(Char.IsLetterOrDigit(sql[i-1])||sql[i-1]=='_'||sql[i-1]=='$');
            if(set<0&&boundary&&WordAt(sql,i,"SET")){set=i;begin=i+3;i+=2;continue;}
            if(set>=0&&boundary&&(WordAt(sql,i,"WHERE")||WordAt(sql,i,"RETURNING"))){parts.Add(sql.Substring(begin,i-begin));begin=-1;break;}
            if(set>=0&&c==','){parts.Add(sql.Substring(begin,i-begin));begin=i+1;}
        }
        if(set<0)return fields;
        if(begin>=0)parts.Add(sql.Substring(begin));
        foreach(string part in parts) {
            Match m=Regex.Match(part,@"^\s*(?:(?:""(?:""""|[^""])+""|[A-Z_][A-Z0-9_$]*)\s*\.\s*)?(?<field>""(?:""""|[^""])+""|[A-Z_][A-Z0-9_$]*)\s*=",RegexOptions.IgnoreCase);
            if(m.Success)fields.Add(m.Groups["field"].Value.Trim('"').Replace("\"\"","\""));
        }
        return fields;
    }
    static bool WordAt(string text,int index,string word) {
        int end=index+word.Length;
        return end<=text.Length&&String.Compare(text,index,word,0,word.Length,StringComparison.OrdinalIgnoreCase)==0&&(end==text.Length||!(Char.IsLetterOrDigit(text[end])||text[end]=='_'||text[end]=='$'));
    }
    static List<string> InsertFields(string remainder,int offset) {
        var fields=new List<string>();
        Match list=Regex.Match(remainder.Substring(offset),@"^\s*\((?<fields>[^)]*)\)");
        if(!list.Success)return fields;
        foreach(Match field in Regex.Matches(list.Groups["fields"].Value, @"""(?:""""|[^""])+""|[A-Z_][A-Z0-9_$]*",RegexOptions.IgnoreCase))
            fields.Add(field.Value.Trim('"').Replace("\"\"","\""));
        return fields;
    }
    public string FieldSummary() {
        if(FieldNames.Count==0)return "—";
        if(FieldNames.Count<=2)return String.Join(", ",FieldNames.ToArray());
        return FieldNames[0]+", "+FieldNames[1]+" (+"+(FieldNames.Count-2).ToString()+")";
    }
    public static bool IsHeader(string line) {return Regex.IsMatch(line??"",@"^\d{4}-\d{2}-\d{2}[ T]\d{2}:\d{2}:\d{2}");}
    public static TraceDisplayEvent Parse(string raw) {
        Match sql=Regex.Match(raw,@"(?im)^\s*(?<sql>(?<action>INSERT\s+INTO|UPDATE|DELETE\s+FROM|MERGE\s+INTO|EXECUTE\s+PROCEDURE)\s+(?<table>""(?:""""|[^""])+""|[A-Z_][A-Z0-9_$]*))");
        string first=(raw??"").Split('\n')[0].Trim();
        string time=first.Length>=19?first.Substring(11,8):"";
        if(!sql.Success&&raw.IndexOf("EXECUTE_PROCEDURE_FINISH",StringComparison.OrdinalIgnoreCase)>=0) {
            Match procedure=Regex.Match(raw,@"(?im)^\s*Procedure\s+([^:\r\n]+):");
            if(procedure.Success)return new TraceDisplayEvent{Time=time,Action="Procedure",Table=procedure.Groups[1].Value.Trim(),Sql=procedure.Value.Trim(),Raw=raw};
        }
        if(!sql.Success&&raw.IndexOf("EXECUTE_TRIGGER_FINISH",StringComparison.OrdinalIgnoreCase)>=0) {
            Match trigger=Regex.Match(raw,@"(?im)^\s*(?<trigger>[^\s]+)\s+FOR\s+(?<table>[^\s]+)");
            if(trigger.Success)return new TraceDisplayEvent{Time=time,Action="Trigger",Table=trigger.Groups["table"].Value,Sql=trigger.Groups["trigger"].Value,Raw=raw};
        }
        if(!sql.Success)return new TraceDisplayEvent{Time=time,Action="Evento",Table="",Sql="",Raw=raw};
        string remainder=raw.Substring(sql.Groups["sql"].Index);
        string preview=remainder.Split('\n')[0].Trim();
        string action=sql.Groups["action"].Value.ToUpperInvariant();
        var names=action=="UPDATE"?UpdateFieldNames(remainder):action=="INSERT INTO"?InsertFields(raw,sql.Groups["sql"].Index+sql.Groups["sql"].Length):new List<string>();
        return new TraceDisplayEvent{Time=first.Length>=19?first.Substring(11,8):"",Action=action,Table=sql.Groups["table"].Value.Trim('"'),Sql=preview,Raw=raw,FieldNames=names,Fields=String.Join(", ",names.ToArray())};
    }
}
internal sealed class DatabaseTraceForm : Form {
    readonly string executable,database,password,service;
    readonly TextBox output;
    readonly DataGridView grid;
    readonly TextBox search;
    readonly CheckBox writesOnly,pauseView;
    readonly Label countLabel;
    readonly List<TraceDisplayEvent> events=new List<TraceDisplayEvent>();
    readonly List<TraceDisplayEvent> newDisplayEvents=new List<TraceDisplayEvent>();
    TraceDisplayEvent displayedItem;
    bool updatingGrid;
    readonly StringBuilder currentEvent=new StringBuilder();
    DateTime lastLineAt;
    int receivedEvents;
    readonly Label status;
    readonly Button start,stop,save,clear;
    readonly CheckBox routines;
    readonly System.Windows.Forms.Timer refresh;
    readonly object gate=new object();
    readonly Queue<string> pending=new Queue<string>();
    Process trace;
    StreamWriter log;
    string folder,logPath,configPath,passwordPath;
    int sessionId;
    bool stopping;
    bool probeStarted;
    volatile bool probeSeen;
    DateTime probeTime;
    string probeMessage="";
    public DatabaseTraceForm(string executable,string database,string password) {
        this.executable=executable;this.database=database;this.password=password;
        string target=MainForm.FirebirdConnectionTarget(database);
        int colon=target.IndexOf(':');service=(colon>0?target.Substring(0,colon):"localhost")+":service_mgr";
        Text="Rastrear operações do banco";Width=1100;Height=700;MinimumSize=new Size(780,480);StartPosition=FormStartPosition.CenterParent;
        Icon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        var layout=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=5,Padding=new Padding(14)};
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));Controls.Add(layout);
        var buttons=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,WrapContents=true};
        if(Icon!=null) {
            var logo=new PictureBox{Image=Icon.ToBitmap(),Size=new Size(32,32),SizeMode=PictureBoxSizeMode.Zoom,Margin=new Padding(0,1,12,1),AccessibleName="ConsultaSQL"};
            buttons.Controls.Add(logo);FormClosed+=(s,e)=>{if(logo.Image!=null){logo.Image.Dispose();logo.Image=null;}};
        }
        start=new Button{Text="▶ Iniciar rastreamento",AutoSize=true,Height=34,BackColor=Color.FromArgb(33,105,153),ForeColor=Color.White,FlatStyle=FlatStyle.Flat};stop=new Button{Text="■ Parar",AutoSize=true,Height=34,Enabled=false};save=new Button{Text="Salvar log...",AutoSize=true,Height=34,Enabled=false};
        clear=new Button{Text="Limpar logs",AutoSize=true,Height=34,Enabled=false};
        var copySelection=new Button{Text="Copiar seleção",AutoSize=true,Height=34};
        var copyEvent=new Button{Text="Copiar evento",AutoSize=true,Height=34};
        buttons.Controls.Add(start);buttons.Controls.Add(stop);buttons.Controls.Add(save);buttons.Controls.Add(clear);buttons.Controls.Add(copySelection);buttons.Controls.Add(copyEvent);
        routines=new CheckBox{Text="Incluir procedures e triggers",AutoSize=true,Checked=false,Margin=new Padding(12,8,3,3)};buttons.Controls.Add(routines);layout.Controls.Add(buttons,0,0);
        layout.Controls.Add(new Label{AutoSize=true,MaximumSize=new Size(950,0),Text="Inicie a captura, altere a configuração no sistema e selecione uma gravação para ver o SQL e os parâmetros disponíveis.",Padding=new Padding(0,7,0,8),ForeColor=Color.DimGray},0,1);
        var filters=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,WrapContents=true};
        writesOnly=new CheckBox{Text="Mostrar alterações SQL",Checked=true,AutoSize=true,Margin=new Padding(3,6,12,3)};filters.Controls.Add(writesOnly);
        pauseView=new CheckBox{Text="Pausar lista",AutoSize=true,Margin=new Padding(3,6,12,3)};filters.Controls.Add(pauseView);
        filters.Controls.Add(new Label{Text="Buscar",AutoSize=true,Margin=new Padding(3,7,5,3)});
        search=new TextBox{Width=220};filters.Controls.Add(search);
        countLabel=new Label{Text="0 eventos",AutoSize=true,Margin=new Padding(12,7,3,3),ForeColor=Color.DimGray};filters.Controls.Add(countLabel);layout.Controls.Add(filters,0,2);
        var split=new SplitContainer{Size=new Size(900,400),Dock=DockStyle.Fill,Orientation=Orientation.Horizontal,SplitterDistance=220,Panel1MinSize=80,Panel2MinSize=80,SplitterWidth=6};
        grid=new DataGridView{Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,RowHeadersVisible=false,SelectionMode=DataGridViewSelectionMode.FullRowSelect,MultiSelect=true,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,BackgroundColor=Color.White,AlternatingRowsDefaultCellStyle=new DataGridViewCellStyle{BackColor=Color.FromArgb(241,245,248)}};
        grid.Columns.Add("Hora","Hora");grid.Columns.Add("Acao","Operação");grid.Columns.Add("Tabela","Tabela / procedure");
        grid.Columns.Add("Campos","Campos");
        grid.Columns.Add(new DataGridViewButtonColumn{Name="Detalhes",HeaderText="",UseColumnTextForButtonValue=false,FlatStyle=FlatStyle.Flat});
        grid.Columns[0].FillWeight=14;grid.Columns[1].FillWeight=18;grid.Columns[2].FillWeight=28;grid.Columns[3].FillWeight=55;grid.Columns[4].FillWeight=16;grid.Columns[4].MinimumWidth=85;
        grid.CellContentClick+=(s,e)=>{if(e.RowIndex>=0&&e.ColumnIndex==4){var item=grid.Rows[e.RowIndex].Tag as TraceDisplayEvent;if(item!=null&&item.FieldNames.Count>0)ShowFields(item);}};
        var menu=new ContextMenuStrip();
        menu.Items.Add("Copiar seleção",null,(s,e)=>CopyTraceSelection(false));
        menu.Items.Add("Copiar evento completo",null,(s,e)=>CopyTraceSelection(true));
        menu.Items.Add("Selecionar todos",null,(s,e)=>grid.SelectAll());
        grid.ContextMenuStrip=menu;
        grid.CellMouseDown+=(s,e)=>{if(e.Button==MouseButtons.Right&&e.RowIndex>=0){if(!grid.Rows[e.RowIndex].Selected){grid.ClearSelection();grid.CurrentCell=grid.Rows[e.RowIndex].Cells[0];grid.Rows[e.RowIndex].Selected=true;}}};
        grid.KeyDown+=(s,e)=>{
            if(e.Control&&e.KeyCode==Keys.C){CopyTraceSelection(false);e.Handled=true;e.SuppressKeyPress=true;}
            if(e.Control&&e.KeyCode==Keys.A){grid.SelectAll();e.Handled=true;e.SuppressKeyPress=true;}
        };
        copySelection.Click+=(s,e)=>CopyTraceSelection(false);copyEvent.Click+=(s,e)=>CopyTraceSelection(true);
        split.Panel1.Controls.Add(grid);
        output=new TextBox{Dock=DockStyle.Fill,Multiline=true,ReadOnly=true,WordWrap=true,ScrollBars=ScrollBars.Vertical,Font=new Font("Consolas",9),Text="Selecione um evento para ver os detalhes."};
        var detailPanel=new Panel{Dock=DockStyle.Fill};detailPanel.Controls.Add(output);detailPanel.Controls.Add(new Label{Text="Detalhes do evento",Dock=DockStyle.Top,Height=22,Font=new Font("Segoe UI",9,FontStyle.Bold)});split.Panel2.Controls.Add(detailPanel);layout.Controls.Add(split,0,3);
        Shown+=(s,e)=>{if(split.Height>200)split.SplitterDistance=(int)(split.Height*0.58);};
        grid.SelectionChanged+=(s,e)=>{if(!updatingGrid)DisplayCurrentEvent();};
        writesOnly.CheckedChanged+=(s,e)=>RebuildGrid();search.TextChanged+=(s,e)=>RebuildGrid();pauseView.CheckedChanged+=(s,e)=>{if(!pauseView.Checked)RebuildGrid();};
        status=new Label{Text="Pronto para iniciar o rastreamento.",AutoSize=true,Padding=new Padding(0,6,0,0)};layout.Controls.Add(status,0,4);
        start.Click+=(s,e)=>StartTrace();stop.Click+=async (s,e)=>await StopTrace();save.Click+=(s,e)=>SaveLog();clear.Click+=(s,e)=>ClearLogs();
        refresh=new System.Windows.Forms.Timer{Interval=250};refresh.Tick+=(s,e)=>FlushDisplay();refresh.Start();
        FormClosing+=async (s,e)=>{
            if(stopping){e.Cancel=true;return;}
            if(trace!=null&&!trace.HasExited&&!stopping){e.Cancel=true;await StopTrace();if(!IsDisposed)Close();}
            else {refresh.Stop();Cleanup();}
        };
    }
    static string Arg(string value) {return "\""+value.Replace("\"","\\\"")+"\"";}
    internal static string DatabasePattern(string name) {
        var pattern=new StringBuilder(@"%[\\/]");
        foreach(char c in name) {
            if(c>='A'&&c<='Z'||c>='a'&&c<='z')pattern.Append('[').Append(Char.ToUpperInvariant(c)).Append(Char.ToLowerInvariant(c)).Append(']');
            else if(c=='_')pattern.Append("[_]");
            else if(c=='-' )pattern.Append("[-]");
            else if(Char.IsLetterOrDigit(c)||c=='.')pattern.Append(c);
            else throw new InvalidOperationException("O nome do arquivo contém caracteres não suportados pelo filtro de trace.");
        }
        return pattern.ToString();
    }
    internal static string WriteFilter() {
        var words=new List<string>();
        foreach(string word in new string[]{"UPDATE","INSERT","DELETE","MERGE","CSQL_TRACE_TEST"}) {
            var pattern=new StringBuilder();
            foreach(char c in word) {
                if(Char.IsLetter(c))pattern.Append('[').Append(Char.ToUpperInvariant(c)).Append(Char.ToLowerInvariant(c)).Append(']');
                else pattern.Append(c);
            }
            words.Add(pattern.ToString());
        }
        return "(%)("+String.Join("|",words.ToArray())+")(%)";
    }
    string ConnectionArgs() {return " -service "+Arg(service)+" -user SYSDBA -fetch_password "+Arg(passwordPath);}
    void StartTrace() {
        try {
            if(!File.Exists(executable))throw new FileNotFoundException("Localize o fbtracemgr.exe do Firebird.");
            string name=Path.GetFileName(database.Substring(database.LastIndexOf(':')+1));
            if(String.IsNullOrWhiteSpace(name)||name.IndexOfAny(new char[]{'\r','\n','"','<','>'})>=0)throw new InvalidOperationException("Nome de banco inválido para a configuração de trace.");
            Cleanup();folder=Path.Combine(Path.GetTempPath(),"ConsultaSQL-Trace-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(folder);
            configPath=Path.Combine(folder,"trace.conf");passwordPath=Path.Combine(folder,"password.tmp");logPath=Path.Combine(folder,"capture.log");
            File.WriteAllText(passwordPath,password,Encoding.Default);
            string sectionName=DatabasePattern(name);
            string config="<database>\n enabled false\n</database>\n<database "+sectionName+">\n enabled true\n log_statement_finish true\n log_statement_start false\n log_transactions false\n log_procedure_finish "+(routines.Checked?"true":"false")+"\n log_trigger_finish "+(routines.Checked?"true":"false")+"\n time_threshold 0\n max_sql_length 8192\n max_arg_length 512\n max_arg_count 100\n</database>\n";
            if(!routines.Checked)config=config.Replace(" log_statement_start false"," include_filter "+WriteFilter()+"\n log_statement_start false");
            File.WriteAllText(configPath,config,new UTF8Encoding(false));
            log=new StreamWriter(logPath,false,new UTF8Encoding(true));log.AutoFlush=true;events.Clear();newDisplayEvents.Clear();currentEvent.Clear();grid.Rows.Clear();displayedItem=null;receivedEvents=0;countLabel.Text="0 eventos";output.Text="Selecione um evento para ver os detalhes.";sessionId=0;stopping=false;probeStarted=false;probeSeen=false;probeMessage="";
            var psi=new ProcessStartInfo{FileName=executable,Arguments="-start -name "+Arg("ConsultaSQL-"+Guid.NewGuid().ToString("N"))+" -config "+Arg(configPath)+ConnectionArgs(),WorkingDirectory=Path.GetDirectoryName(executable),UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=FirebirdOutputText.Encoding,StandardErrorEncoding=FirebirdOutputText.Encoding};
            psi.EnvironmentVariables.Remove("ISC_USER");psi.EnvironmentVariables.Remove("ISC_PASSWORD");
            trace=new Process{StartInfo=psi,EnableRaisingEvents=true};
            trace.OutputDataReceived+=(s,e)=>Receive(e.Data);trace.ErrorDataReceived+=(s,e)=>Receive(e.Data);
            trace.Exited+=(s,e)=>{try{if(!IsDisposed)BeginInvoke((Action)TraceEnded);}catch(InvalidOperationException){}};
            if(!trace.Start())throw new InvalidOperationException("Não foi possível iniciar o fbtracemgr.");
            trace.BeginOutputReadLine();trace.BeginErrorReadLine();start.Enabled=false;stop.Enabled=true;save.Enabled=false;clear.Enabled=true;routines.Enabled=false;status.Text="Iniciando sessão de trace...";
        } catch(Exception ex){Cleanup();status.Text=ex.Message;MessageBox.Show(this,ex.Message,"Falha ao iniciar captura",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
    }
    void Receive(string line) {
        if(line==null)return;
        lock(gate) {
            if(line.IndexOf("CSQL_TRACE_TEST",StringComparison.OrdinalIgnoreCase)>=0)probeSeen=true;
            Match id=Regex.Match(line,@"(?:trace\s+session\s+id|session\s+id)\s*[:=]?\s*(\d+)",RegexOptions.IgnoreCase);
            if(id.Success)Int32.TryParse(id.Groups[1].Value,out sessionId);
            if(log!=null)log.WriteLine(line);
            pending.Enqueue(line);while(pending.Count>20000)pending.Dequeue();
        }
    }
    void FlushDisplay() {
        if(sessionId>0&&!stopping&&!probeStarted&&trace!=null&&!trace.HasExited) {
            probeStarted=true;probeTime=DateTime.Now;
            string isql=Path.Combine(Path.GetDirectoryName(executable),"isql.exe");
            if(File.Exists(isql)) {
                Task.Run(delegate {
                    try {string diagnostic;MainForm.RunSelectIsql("SELECT 1 AS CSQL_TRACE_TEST FROM RDB$DATABASE",isql,database,password,out diagnostic);
                        if(!String.IsNullOrWhiteSpace(diagnostic))lock(gate)probeMessage="Falha no teste de conexão: "+diagnostic;
                    } catch(Exception ex){lock(gate)probeMessage="Falha no teste de conexão: "+ex.Message;}
                });
            } else probeMessage="isql.exe não encontrado para testar a captura.";
        }
        var lines=new List<string>();lock(gate){while(pending.Count>0)lines.Add(pending.Dequeue());}
        bool changed=false;
        foreach(string line in lines) {
            if(TraceDisplayEvent.IsHeader(line)) {
                if(currentEvent.Length>0){AddDisplayEvent();changed=true;}
                currentEvent.AppendLine(line);
            } else if(currentEvent.Length>0)currentEvent.AppendLine(line);
            lastLineAt=DateTime.Now;
        }
        if(currentEvent.Length>0&&DateTime.Now.Subtract(lastLineAt).TotalSeconds>=1){AddDisplayEvent();changed=true;}
        if(changed)RefreshNewRows();
        if(sessionId>0&&!stopping&&trace!=null&&!trace.HasExited) {
            string diagnostic;lock(gate)diagnostic=probeMessage;
            if(probeSeen)status.Text="Captura verificada · "+receivedEvents.ToString("N0")+" eventos recebidos";
            else if(!String.IsNullOrEmpty(diagnostic))status.Text=diagnostic;
            else if(probeStarted&&DateTime.Now.Subtract(probeTime).TotalSeconds>12)status.Text="Sessão ativa, porém o teste não apareceu no Trace. Verifique o servidor e o filtro do banco.";
            else status.Text="Verificando captura no banco selecionado...";
        }
    }
    void AddDisplayEvent() {
        var item=TraceDisplayEvent.Parse(currentEvent.ToString());events.Add(item);newDisplayEvents.Add(item);receivedEvents++;currentEvent.Clear();
        if(events.Count>2000)events.RemoveRange(0,events.Count-2000);
    }
    bool MatchesFilter(TraceDisplayEvent item) {
        if(writesOnly.Checked&&item.Action!="UPDATE"&&item.Action!="INSERT INTO"&&item.Action!="DELETE FROM"&&item.Action!="MERGE INTO")return false;
        string term=search.Text.Trim();return term.Length==0||item.Raw.IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0;
    }
    void DisplayCurrentEvent() {
        var item=grid.CurrentRow==null?null:grid.CurrentRow.Tag as TraceDisplayEvent;
        if(item==null||Object.ReferenceEquals(item,displayedItem))return;
        displayedItem=item;output.Text=(String.IsNullOrEmpty(item.Fields)?"":"Campos"+Environment.NewLine+item.Fields+Environment.NewLine+Environment.NewLine)+item.Raw;
    }
    void RefreshNewRows() {
        if(pauseView.Checked){newDisplayEvents.Clear();return;}
        var selected=new HashSet<TraceDisplayEvent>();
        foreach(DataGridViewRow row in grid.SelectedRows)if(row.Tag is TraceDisplayEvent)selected.Add((TraceDisplayEvent)row.Tag);
        var current=grid.CurrentRow==null?null:grid.CurrentRow.Tag as TraceDisplayEvent;
        updatingGrid=true;grid.SuspendLayout();
        try {
            foreach(var item in newDisplayEvents) {
                if(!MatchesFilter(item))continue;
                grid.Rows.Insert(0,item.Time,item.Action,item.Table,item.FieldSummary(),item.FieldNames.Count==0?"":"Ver tudo");
                grid.Rows[0].Tag=item;if(item.FieldNames.Count==0)grid.Rows[0].Cells[4]=new DataGridViewTextBoxCell();
                if(grid.Rows.Count>500)grid.Rows.RemoveAt(grid.Rows.Count-1);
            }
            if(current!=null||selected.Count>0) {
                grid.ClearSelection();
                if(grid.CurrentRow==null||!Object.ReferenceEquals(grid.CurrentRow.Tag,current))
                    foreach(DataGridViewRow row in grid.Rows)if(row.Tag is TraceDisplayEvent&&Object.ReferenceEquals(row.Tag,current)){grid.CurrentCell=row.Cells[0];break;}
                grid.ClearSelection();
                foreach(DataGridViewRow row in grid.Rows)if(row.Tag is TraceDisplayEvent&&selected.Contains((TraceDisplayEvent)row.Tag))row.Selected=true;
            }
            countLabel.Text=grid.Rows.Count.ToString("N0")+" visíveis · "+events.Count.ToString("N0")+" recentes";
        } finally {newDisplayEvents.Clear();grid.ResumeLayout();updatingGrid=false;DisplayCurrentEvent();}
    }
    void CopyTraceSelection(bool fullEvent) {
        var rows=new List<DataGridViewRow>();
        foreach(DataGridViewRow row in grid.SelectedRows)if(row.Tag is TraceDisplayEvent)rows.Add(row);
        if(rows.Count==0&&grid.CurrentRow!=null&&grid.CurrentRow.Tag is TraceDisplayEvent)rows.Add(grid.CurrentRow);
        rows.Sort((a,b)=>a.Index.CompareTo(b.Index));
        if(rows.Count==0){status.Text="Selecione um evento para copiar.";return;}
        var text=new StringBuilder();
        foreach(var row in rows) {
            var item=(TraceDisplayEvent)row.Tag;
            if(fullEvent){text.AppendLine(item.Raw);text.AppendLine();}
            else text.AppendLine(item.Time+"\t"+item.Action+"\t"+item.Table+"\t"+item.Fields);
        }
        status.Text=ClipboardCopyHelper.TrySetText(text.ToString().TrimEnd())?"Seleção copiada.":"Não foi possível copiar. Tente novamente.";
    }
    void RebuildGrid() {
        if(grid==null)return;
        TraceDisplayEvent selected=grid.CurrentRow==null?null:grid.CurrentRow.Tag as TraceDisplayEvent;
        updatingGrid=true;grid.SuspendLayout();
        try {
            grid.Rows.Clear();
            for(int i=events.Count-1;i>=0;i--) {
                TraceDisplayEvent item=events[i];
                if(!MatchesFilter(item))continue;
                if(grid.Rows.Count>=500)break;
                int row=grid.Rows.Add(item.Time,item.Action,item.Table,item.FieldSummary(),item.FieldNames.Count==0?"":"Ver tudo");grid.Rows[row].Tag=item;
                if(item.FieldNames.Count==0)grid.Rows[row].Cells[4]=new DataGridViewTextBoxCell();
                if(item==selected)grid.CurrentCell=grid.Rows[row].Cells[0];
            }
            countLabel.Text=grid.Rows.Count.ToString("N0")+" visíveis · "+events.Count.ToString("N0")+" recentes";
        } finally {grid.ResumeLayout();updatingGrid=false;DisplayCurrentEvent();}
    }
    async Task StopTrace() {
        if(stopping)return;stopping=true;stop.Enabled=false;status.Text="Encerrando captura...";
        int id;lock(gate)id=sessionId;
        string error=await Task.Run(delegate {
            try {
                if(trace==null||trace.HasExited)return "";
                if(id>0) {
                    var psi=new ProcessStartInfo{FileName=executable,Arguments="-stop -id "+id.ToString()+ConnectionArgs(),UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};
                    using(var p=Process.Start(psi)){Task<string> a=p.StandardOutput.ReadToEndAsync(),b=p.StandardError.ReadToEndAsync();if(!p.WaitForExit(15000)){p.Kill();return "Tempo excedido ao encerrar a sessão de trace.";}if(p.ExitCode!=0)return b.Result+" "+a.Result;}
                }
                return "";
            } catch(Exception ex){return ex.Message;}
        });
        if(trace!=null&&!trace.HasExited){try{if(!trace.WaitForExit(2000))trace.Kill();}catch{}}
        stopping=false;TraceEnded();if(!String.IsNullOrWhiteSpace(error))status.Text=error;
    }
    void TraceEnded() {
        FlushDisplay();if(currentEvent.Length>0){AddDisplayEvent();RefreshNewRows();}start.Enabled=true;stop.Enabled=false;save.Enabled=File.Exists(logPath??"");routines.Enabled=true;
        if(!stopping)status.Text="Captura encerrada. Consulte o log para verificar mensagens do Firebird.";
    }
    void SaveLog() {
        using(var dialog=new SaveFileDialog{Filter="Log (*.log)|*.log|Texto (*.txt)|*.txt",FileName="Gravacoes_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".log"}) {
            if(dialog.ShowDialog(this)!=DialogResult.OK)return;
            try{lock(gate){if(log!=null)log.Flush();File.Copy(logPath,dialog.FileName,true);}status.Text="Log salvo.";}catch(Exception ex){MessageBox.Show(this,ex.Message,"Falha ao salvar");}
        }
    }
    void ShowFields(TraceDisplayEvent item) {
        using(var form=new Form{Text="Campos · "+item.Table,Width=590,Height=530,MinimumSize=new Size(420,320),StartPosition=FormStartPosition.CenterParent,Icon=Icon}) {
            var layout=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=4,Padding=new Padding(12)};
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));form.Controls.Add(layout);
            layout.Controls.Add(new Label{Text=item.Action+" · "+item.Table+" · "+item.FieldNames.Count.ToString()+" campo(s)\nDigite abaixo para buscar um campo.",AutoSize=true,Font=new Font("Segoe UI",11,FontStyle.Bold),Padding=new Padding(0,0,0,8)},0,0);
            var filter=new TextBox{Dock=DockStyle.Fill,Margin=new Padding(0,0,0,8)};layout.Controls.Add(filter,0,1);
            var list=new DataGridView{Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,RowHeadersVisible=false,MultiSelect=true,SelectionMode=DataGridViewSelectionMode.FullRowSelect,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill};
            list.Columns.Add("Order","Nº");list.Columns.Add("Field","Campo");list.Columns[0].FillWeight=15;list.Columns[1].FillWeight=85;layout.Controls.Add(list,0,2);
            var footer=new FlowLayoutPanel{AutoSize=true,Dock=DockStyle.Fill,WrapContents=true,Padding=new Padding(0,8,0,0)};
            var copy=new Button{Text="Copiar selecionados",AutoSize=true};var all=new Button{Text="Copiar todos",AutoSize=true};var close=new Button{Text="Fechar",AutoSize=true,DialogResult=DialogResult.Cancel};
            footer.Controls.Add(copy);footer.Controls.Add(all);footer.Controls.Add(close);layout.Controls.Add(footer,0,3);form.CancelButton=close;
            Action reload=delegate {
                list.Rows.Clear();string term=filter.Text.Trim();
                for(int i=0;i<item.FieldNames.Count;i++)if(term.Length==0||item.FieldNames[i].IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0)list.Rows.Add(i+1,item.FieldNames[i]);
            };
            Action<bool> copyFields=delegate(bool every) {
                var values=new List<string>();
                if(every)values.AddRange(item.FieldNames);
                else foreach(DataGridViewRow row in list.Rows)if(row.Selected)values.Add(Convert.ToString(row.Cells[1].Value));
                if(values.Count>0&&!ClipboardCopyHelper.TrySetText(String.Join(Environment.NewLine,values.ToArray())))MessageBox.Show(form,"Não foi possível copiar. Tente novamente.","Área de transferência",MessageBoxButtons.OK,MessageBoxIcon.Warning);
            };
            filter.TextChanged+=(s,e)=>reload();copy.Click+=(s,e)=>copyFields(false);all.Click+=(s,e)=>copyFields(true);
            list.KeyDown+=(s,e)=>{if(e.Control&&e.KeyCode==Keys.C){copyFields(false);e.Handled=true;e.SuppressKeyPress=true;}};
            filter.AccessibleName="Buscar campo";
            reload();form.ShowDialog(this);
        }
    }
    void ClearLogs() {
        if(MessageBox.Show(this,"Apagar os logs e eventos desta captura? O conteúdo não salvo será perdido.","Limpar logs",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
        try {
            lock(gate) {
                if(log!=null){log.Flush();log.BaseStream.SetLength(0);log.BaseStream.Position=0;}
                pending.Clear();
            }
            currentEvent.Clear();events.Clear();newDisplayEvents.Clear();grid.Rows.Clear();displayedItem=null;receivedEvents=0;
            countLabel.Text="0 eventos";output.Text="Selecione um evento para ver os detalhes.";
            if(trace==null||trace.HasExited){save.Enabled=false;clear.Enabled=false;}
            status.Text="Logs limpos.";
        } catch(Exception ex){MessageBox.Show(this,ex.Message,"Falha ao limpar logs",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
    }
    void Cleanup() {
        if(trace!=null){try{if(!trace.HasExited)trace.Kill();}catch{}trace.Dispose();trace=null;}
        lock(gate){if(log!=null){log.Dispose();log=null;}pending.Clear();}
        if(folder!=null){try{Directory.Delete(folder,true);}catch{}folder=null;}
    }
}

internal sealed class DatabaseMonitorForm : Form {
    string exe;
    readonly string database,password;
    readonly List<MonitorQueryState> queries=new List<MonitorQueryState>();
    readonly NumericUpDown interval;
    readonly Button startButton,clearButton;
    readonly Label stateLabel,changedRecordsLabel;
    readonly DataGridView eventsGrid;
    readonly System.Windows.Forms.Timer timer;
    string lastTechnicalDetails="";int changedRecordsCount=0;
    string lastProgress="",lastWarning="";
    DateTime? lastCompleted;
    long lastProgressTicks;
    void ReportProgress(string message) {
        long now=DateTime.UtcNow.Ticks;
        if(now-Interlocked.Read(ref lastProgressTicks)<TimeSpan.TicksPerSecond)return;
        Interlocked.Exchange(ref lastProgressTicks,now);
        try {if(!IsDisposed&&IsHandleCreated)BeginInvoke((Action)delegate{if(monitoring&&!IsDisposed){lastProgress=message;stateLabel.Text="Lendo · "+message;stateLabel.ForeColor=Color.DarkOrange;}});} catch(InvalidOperationException){}
    }
    bool wholeDatabase;
    readonly CheckBox wholeDatabaseCheck;
    readonly Func<string> resolveIsql;
    readonly string queryError;
    readonly Dictionary<string,MonitorQueryState> databaseStates=new Dictionary<string,MonitorQueryState>(StringComparer.Ordinal);
    readonly Dictionary<string,string> fingerprints=new Dictionary<string,string>(StringComparer.Ordinal);
    CancellationTokenSource monitorCancellation;
    bool useIsqlFallback;
    bool polling=false,monitoring=false;
    public DatabaseMonitorForm(string executable,string databasePath,string dbPassword,List<Tuple<string,string>> sqlQueries,bool allTables=false,Func<string> findIsql=null,string validationError=null) {
        wholeDatabase=allTables;resolveIsql=findIsql;queryError=validationError;
        exe=executable;database=databasePath;password=dbPassword;foreach(Tuple<string,string> item in sqlQueries)queries.Add(new MonitorQueryState(item.Item1,item.Item2));
        Text="Monitoramento do banco";Icon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);Width=1120;Height=610;MinimumSize=new Size(820,450);StartPosition=FormStartPosition.CenterParent;
        var root=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=5,Padding=new Padding(10)};root.RowStyles.Add(new RowStyle(SizeType.AutoSize));root.RowStyles.Add(new RowStyle(SizeType.Absolute,92));root.RowStyles.Add(new RowStyle(SizeType.AutoSize));root.RowStyles.Add(new RowStyle(SizeType.Percent,100));root.RowStyles.Add(new RowStyle(SizeType.AutoSize));Controls.Add(root);
        var top=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,WrapContents=false};top.Controls.Add(new Label{Text="Reexecutar a cada",AutoSize=true,Margin=new Padding(3,8,5,3)});interval=new NumericUpDown{Minimum=1,Maximum=3600,Value=1,Width=70,Margin=new Padding(0,3,5,3)};top.Controls.Add(interval);top.Controls.Add(new Label{Text="segundo(s)",AutoSize=true,Margin=new Padding(0,8,12,3)});startButton=new Button{Text="Iniciar monitoramento",AutoSize=true,Height=27,Margin=new Padding(2)};startButton.Click+=(s,e)=>ToggleMonitoring();top.Controls.Add(startButton);clearButton=new Button{Text="Limpar histórico",AutoSize=true,Height=27,Margin=new Padding(6,2,2,2)};clearButton.Click+=(s,e)=>{eventsGrid.Rows.Clear();changedRecordsCount=0;UpdateChangedRecordsCount(0);};top.Controls.Add(clearButton);var logButton=new Button{Text="Criar log",AutoSize=true,Height=27,Margin=new Padding(6,2,2,2)};logButton.Click+=(s,e)=>CreateMonitorLog();top.Controls.Add(logButton);var detailButton=new Button{Text="Detalhes",AutoSize=true,Height=27,Margin=new Padding(6,2,2,2)};detailButton.Click+=(s,e)=>ShowMonitorDetails();top.Controls.Add(detailButton);root.Controls.Add(top,0,0);
        string sqlText=String.Join(Environment.NewLine+Environment.NewLine,sqlQueries.ConvertAll(delegate(Tuple<string,string> q){return q.Item2;}).ToArray());
        var previewPanel=new Panel{Dock=DockStyle.Fill};
        wholeDatabaseCheck=new CheckBox{Text="Monitorar todo o banco",AutoSize=true,Dock=DockStyle.Top,Checked=allTables};
        var sqlPreview=new TextBox{Dock=DockStyle.Fill,Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,WordWrap=true,Font=new Font("Consolas",9)};
        Action updatePreview=delegate {
            wholeDatabase=wholeDatabaseCheck.Checked;
            sqlPreview.Text=wholeDatabase?"Todas as tabelas de usuário serão verificadas a cada ciclo. Campos BLOB são ignorados. Aguarde a referência inicial e altere a configuração no sistema. Bancos grandes podem consumir bastante memória e gerar carga no servidor. Tabelas sem chave primária são comparadas por registros completos.":(String.IsNullOrWhiteSpace(queryError)?sqlText:queryError);
        };
        previewPanel.Controls.Add(sqlPreview);previewPanel.Controls.Add(wholeDatabaseCheck);root.Controls.Add(previewPanel,0,1);
        wholeDatabaseCheck.CheckedChanged+=(s,e)=>updatePreview();updatePreview();
        var note=new Label{Text="Novos registros mostram um resumo dos campos. Dê duplo clique no evento para ver todos os campos e valores. Os valores alterados aparecem destacados.",AutoSize=true,MaximumSize=new Size(1050,0),ForeColor=Color.DimGray,Padding=new Padding(0,6,0,7)};root.Controls.Add(note,0,2);
        eventsGrid=new DataGridView{Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.None,AutoSizeRowsMode=DataGridViewAutoSizeRowsMode.DisplayedCells,ScrollBars=ScrollBars.Both,DefaultCellStyle=new DataGridViewCellStyle{WrapMode=DataGridViewTriState.True,BackColor=Color.FromArgb(236,238,240),ForeColor=Color.FromArgb(35,41,48)},SelectionMode=DataGridViewSelectionMode.FullRowSelect,RowHeadersVisible=false,BackgroundColor=Color.FromArgb(226,229,232),GridColor=Color.FromArgb(201,206,211),AlternatingRowsDefaultCellStyle=new DataGridViewCellStyle{BackColor=Color.FromArgb(220,224,228)}};
        eventsGrid.Columns.Add("Hora","Data e hora");eventsGrid.Columns.Add("Consulta","Consulta/tabela");eventsGrid.Columns.Add("Tipo","Alteração");eventsGrid.Columns.Add("Chave","Registro");eventsGrid.Columns.Add("Campo","Campo alterado");eventsGrid.Columns.Add("Antes","Valor anterior");eventsGrid.Columns.Add("Depois","Valor novo");eventsGrid.Columns.Add("Resumo","Resumo do registro");
        eventsGrid.Columns[0].Width=150;eventsGrid.Columns[1].Width=190;eventsGrid.Columns[2].Width=150;eventsGrid.Columns[3].Width=220;eventsGrid.Columns[4].Width=170;eventsGrid.Columns[5].Width=220;eventsGrid.Columns[6].Width=220;eventsGrid.Columns[7].Width=350;
        eventsGrid.Columns[4].DefaultCellStyle.Font=new Font(eventsGrid.Font,FontStyle.Bold);eventsGrid.Columns[5].DefaultCellStyle.BackColor=Color.FromArgb(255,238,238);eventsGrid.Columns[5].DefaultCellStyle.ForeColor=Color.DarkRed;eventsGrid.Columns[6].DefaultCellStyle.BackColor=Color.FromArgb(232,248,236);eventsGrid.Columns[6].DefaultCellStyle.ForeColor=Color.DarkGreen;eventsGrid.Columns[7].DefaultCellStyle.ForeColor=Color.FromArgb(45,68,84);eventsGrid.CellDoubleClick+=(s,e)=>{if(e.RowIndex>=0&&e.RowIndex<eventsGrid.Rows.Count){DataGridViewRow row=eventsGrid.Rows[e.RowIndex];string details=Convert.ToString(row.Tag);if(!String.IsNullOrWhiteSpace(details))ShowNewRecordDetails(Convert.ToString(row.Cells[1].Value),Convert.ToString(row.Cells[3].Value),details);}};root.Controls.Add(eventsGrid,0,3);
        var footer=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1,Margin=Padding.Empty};footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));stateLabel=new Label{Dock=DockStyle.Fill,AutoSize=false,Padding=new Padding(2,8,2,2),ForeColor=Color.DimGray,Text="Monitoramento parado. O intervalo inicial é de 1 segundo."};changedRecordsLabel=new Label{Dock=DockStyle.Right,AutoSize=true,Padding=new Padding(10,8,2,2),ForeColor=Color.FromArgb(45,68,84),Text="Registros alterados: 0",TextAlign=ContentAlignment.MiddleRight};changedRecordsLabel.AutoSize=true;changedRecordsLabel.Anchor=AnchorStyles.Right|AnchorStyles.Top;changedRecordsLabel.Margin=new Padding(4,0,2,0);changedRecordsLabel.TextAlign=ContentAlignment.MiddleRight;footer.Controls.Add(stateLabel,0,0);footer.Controls.Add(changedRecordsLabel,1,0);root.Controls.Add(footer,0,4);
        timer=new System.Windows.Forms.Timer();timer.Tick+=(s,e)=>Poll();FormClosing+=(s,e)=>{timer.Stop();monitoring=false;if(monitorCancellation!=null){monitorCancellation.Cancel();if(!polling){monitorCancellation.Dispose();monitorCancellation=null;}}};
    }
    void ToggleMonitoring() {
        if(monitoring){StopMonitoring("Monitoramento pausado.");return;}
        if(!wholeDatabase) {
            if(!String.IsNullOrWhiteSpace(queryError)||queries.Count==0){MessageBox.Show(this,queryError??"Digite ao menos uma consulta SELECT no editor SQL ou marque Monitorar todo o banco.","Consulta necessária",MessageBoxButtons.OK,MessageBoxIcon.Information);return;}
            if(String.IsNullOrEmpty(exe)&&resolveIsql!=null)exe=resolveIsql();
            if(String.IsNullOrEmpty(exe))return;
        }
        monitorCancellation=new CancellationTokenSource();useIsqlFallback=false;lastTechnicalDetails="";lastWarning="";lastProgress="";lastCompleted=null;Interlocked.Exchange(ref lastProgressTicks,0);
        monitoring=true;wholeDatabaseCheck.Enabled=false;databaseStates.Clear();fingerprints.Clear();foreach(MonitorQueryState query in queries)query.Previous=null;interval.Enabled=false;startButton.Text="Parar monitoramento";stateLabel.Text="Executando as consultas para registrar os valores iniciais...";stateLabel.ForeColor=Color.DarkOrange;timer.Interval=(int)interval.Value*1000;timer.Start();Poll();
    }
    void StopMonitoring(string message) {
        monitoring=false;timer.Stop();
        if(monitorCancellation!=null){monitorCancellation.Cancel();if(!polling){monitorCancellation.Dispose();monitorCancellation=null;}}
        interval.Enabled=!polling;startButton.Text="Iniciar monitoramento";startButton.Enabled=!polling;wholeDatabaseCheck.Enabled=!polling;
        if(!IsDisposed){stateLabel.Text=polling&&message=="Monitoramento pausado."?"Interrompendo a leitura em andamento...":message;stateLabel.ForeColor=Color.DimGray;}
    }
    async void Poll() {
        if(!monitoring||polling||IsDisposed)return;polling=true;timer.Stop();CancellationToken token=monitorCancellation.Token;
        try {
            if(wholeDatabase) {
                var previous=new Dictionary<string,string>(fingerprints,StringComparer.Ordinal);
                List<DatabaseTableSnapshot> snapshots=null;
                if(useIsqlFallback)snapshots=await Task.Run(delegate{return WholeDatabaseReader.ReadIsql(exe,database,password,token,ReportProgress);});
                else {
                    try {snapshots=await Task.Run(delegate{return WholeDatabaseReader.Read(database,password,token,previous,ReportProgress);});}
                    catch(Exception ex) {
                        token.ThrowIfCancellationRequested();
                        if(!WholeDatabaseReader.IsConnectionReadFailure(ex))throw;
                        lastWarning=ex.ToString();
                        if(String.IsNullOrEmpty(exe)||!File.Exists(exe))exe=resolveIsql==null?null:resolveIsql();
                        if(String.IsNullOrEmpty(exe))throw new InvalidOperationException("Falha de leitura pelo driver Firebird. Localize o isql.exe para usar a conexão alternativa.",ex);
                        useIsqlFallback=true;
                    }
                    if(useIsqlFallback) {
                        stateLabel.Text="Falha no driver. Tentando leitura pelo isql (pode ser mais lento)...";
                        snapshots=await Task.Run(delegate{return WholeDatabaseReader.ReadIsql(exe,database,password,token,ReportProgress);});
                        token.ThrowIfCancellationRequested();
                        databaseStates.Clear();fingerprints.Clear();
                        AddEvent(DateTime.Now,"Monitoramento","Conexão alternativa","","","","Referência reiniciada pelo isql após falha de leitura do driver.");
                    }
                }
                if(IsDisposed||!monitoring||token.IsCancellationRequested)return;
                ApplyDatabaseSnapshots(snapshots);lastCompleted=DateTime.Now;return;
            }
            var result=await Task.Run(delegate{var output=new List<Tuple<DataTable,string>>();foreach(MonitorQueryState query in queries){token.ThrowIfCancellationRequested();string diagnostic="";if(!query.MetadataLoaded){query.MetadataLoaded=true;if(!query.Name.StartsWith("Consulta ",StringComparison.OrdinalIgnoreCase)){string relation=query.Name.Replace("'","''");string keySql="SELECT TRIM(S.RDB$FIELD_NAME) AS FIELD_NAME FROM RDB$RELATION_CONSTRAINTS C JOIN RDB$INDEX_SEGMENTS S ON S.RDB$INDEX_NAME=C.RDB$INDEX_NAME WHERE C.RDB$RELATION_NAME='"+relation+"' AND C.RDB$CONSTRAINT_TYPE='PRIMARY KEY' ORDER BY S.RDB$FIELD_POSITION;";DataTable keyTable=MainForm.RunSelectIsql(keySql,exe,database,password,null,token,out diagnostic);if(String.IsNullOrWhiteSpace(diagnostic)&&keyTable.Columns.Contains("FIELD_NAME"))foreach(DataRow keyRow in keyTable.Rows){string key=Convert.ToString(keyRow["FIELD_NAME"]).Trim();if(key.Length>0)query.KeyColumns.Add(key);}diagnostic="";}}DataTable table=MainForm.RunSelectIsql(query.Sql,exe,database,password,null,token,out diagnostic);output.Add(Tuple.Create(table,diagnostic));if(!String.IsNullOrWhiteSpace(diagnostic))break;}return output;});
            if(IsDisposed||!monitoring||token.IsCancellationRequested)return;
            for(int i=0;i<result.Count;i++)if(!String.IsNullOrWhiteSpace(result[i].Item2))throw new Exception("Consulta "+queries[i].Name+":"+Environment.NewLine+result[i].Item2);
            if(result.Count!=queries.Count)throw new Exception("Uma das consultas não retornou resultado.");
            int added=0,removed=0,modified=0,affectedRecords=0;DateTime now=DateTime.Now;
            for(int q=0;q<queries.Count;q++){
                MonitorQueryState query=queries[q];DataTable current=result[q].Item1;
                if(query.Previous==null){query.Previous=current.Copy();continue;}
                bool previousWasEmptyWithoutColumns=query.Previous.Rows.Count==0&&query.Previous.Columns.Count==0;
                if(!SameSchema(query.Previous,current)&&!previousWasEmptyWithoutColumns){AddEvent(now,query.Name,"Estrutura alterada","","","","As colunas da consulta mudaram; a nova estrutura virou a referência.");query.Previous=current.Copy();continue;}
                List<string> gone;List<MonitorNewRecord> arrived;List<MonitorFieldChange> changed;CompareRows(query.Previous,current,query.KeyColumns,out gone,out arrived,out changed);bool usableKeys=query.KeyColumns!=null&&query.KeyColumns.Count>0;foreach(string keyName in (query.KeyColumns??new List<string>())){bool found=false;foreach(DataColumn column in current.Columns)if(String.Equals(column.ColumnName,keyName,StringComparison.OrdinalIgnoreCase)){found=true;break;}if(!found){usableKeys=false;break;}}if(usableKeys){var updatedRows=new HashSet<string>(StringComparer.Ordinal);foreach(MonitorFieldChange fieldChange in changed)updatedRows.Add(fieldChange.Key);affectedRecords+=updatedRows.Count+gone.Count+arrived.Count;}else affectedRecords+=Math.Max(gone.Count,arrived.Count);
                foreach(string key in gone){AddEvent(now,query.Name,"Registro removido",key,"","","");removed++;}
                foreach(MonitorNewRecord record in arrived){AddEvent(now,query.Name,"Novo registro",record.Key,"","","",record.Summary,record.Details);added++;}
                foreach(MonitorFieldChange change in changed){AddEvent(now,query.Name,"Campo alterado",change.Key,change.Field,change.Before,change.After);modified++;}                query.Previous=current.Copy();
            }
            changedRecordsCount+=affectedRecords;UpdateChangedRecordsCount(affectedRecords);stateLabel.Text=(added+removed+modified>0?(Quantity(modified,"campo alterado","campos alterados")+", "+Quantity(added,"registro novo","registros novos")+" e "+Quantity(removed,"registro removido","registros removidos")+". "):"Nenhuma mudança encontrada. ")+Quantity(queries.Count,"consulta verificada","consultas verificadas")+" a cada "+Quantity((int)interval.Value,"segundo","segundos")+".";stateLabel.ForeColor=added+removed+modified>0?Color.DarkBlue:Color.DarkGreen;        } catch(Exception ex){if(!IsDisposed&&!token.IsCancellationRequested){lastTechnicalDetails=ex.ToString();AddEvent(DateTime.Now,"Monitoramento","Falha na consulta","","","",ex.Message);StopMonitoring("O monitoramento foi pausado por um erro. Abra Detalhes para ver a mensagem e corrigir o SQL ou a conexão.");}}
        finally {
            polling=false;
            if(monitoring&&!IsDisposed)timer.Start();
            if(!monitoring){
                if(monitorCancellation!=null){monitorCancellation.Dispose();monitorCancellation=null;}
                if(!IsDisposed){startButton.Enabled=true;wholeDatabaseCheck.Enabled=true;interval.Enabled=true;if(stateLabel.Text=="Interrompendo a leitura em andamento...")stateLabel.Text="Monitoramento interrompido.";}
            }
        }
    }
    void ApplyDatabaseSnapshots(List<DatabaseTableSnapshot> snapshots) {
        DateTime now=DateTime.Now;int fields=0,added=0,removed=0,records=0;bool initial=databaseStates.Count==0;
        var present=new HashSet<string>(StringComparer.Ordinal);
        foreach(var snapshot in snapshots) {
            present.Add(snapshot.Name);MonitorQueryState state;
            fingerprints[snapshot.Name]=snapshot.Fingerprint;
            if(snapshot.Data==null)continue;
            if(!databaseStates.TryGetValue(snapshot.Name,out state)) {
                if(!initial)AddEvent(now,snapshot.Name,"Tabela encontrada","","","","Referência inicial criada para esta tabela.");
                state=new MonitorQueryState(snapshot.Name,"");databaseStates.Add(snapshot.Name,state);
            }
            if(state.Previous!=null) {
                bool sameKeys=String.Join("\u001f",state.KeyColumns.ToArray())==String.Join("\u001f",snapshot.Keys.ToArray());
                if(!SameSchema(state.Previous,snapshot.Data)||!sameKeys)AddEvent(now,snapshot.Name,"Estrutura alterada","","","","Nova referência criada.");
                else {
                    List<string> gone;List<MonitorNewRecord> arrived;List<MonitorFieldChange> changed;
                    CompareRows(state.Previous,snapshot.Data,snapshot.Keys,out gone,out arrived,out changed);
                    var updated=new HashSet<string>(StringComparer.Ordinal);
                    foreach(string key in gone){AddEvent(now,snapshot.Name,"Registro removido",key,"","","");removed++;}
                    foreach(var record in arrived){AddEvent(now,snapshot.Name,"Novo registro",record.Key,"","","",record.Summary,record.Details);added++;}
                    foreach(var change in changed){AddEvent(now,snapshot.Name,"Campo alterado",change.Key,change.Field,change.Before,change.After);updated.Add(change.Key);fields++;}
                    records+=gone.Count+arrived.Count+updated.Count;
                }
            }
            state.KeyColumns=snapshot.Keys;state.Previous=snapshot.Data;
        }
        foreach(string name in new List<string>(databaseStates.Keys))if(!present.Contains(name)){databaseStates.Remove(name);fingerprints.Remove(name);AddEvent(now,name,"Tabela removida","","","","");}
        changedRecordsCount+=records;UpdateChangedRecordsCount(records);
        stateLabel.Text=(initial?"Referência criada. ":"")+Quantity(snapshots.Count,"tabela verificada","tabelas verificadas")+" em "+now.ToString("HH:mm:ss")+" | "+Quantity(fields,"campo alterado","campos alterados")+", "+Quantity(added,"registro novo","registros novos")+", "+Quantity(removed,"registro removido","registros removidos")+".";
        stateLabel.ForeColor=fields+added+removed>0?Color.DarkBlue:Color.DarkGreen;
    }
    static bool SameSchema(DataTable a,DataTable b) { if(a.Columns.Count!=b.Columns.Count)return false;for(int i=0;i<a.Columns.Count;i++)if(!String.Equals(a.Columns[i].ColumnName,b.Columns[i].ColumnName,StringComparison.OrdinalIgnoreCase))return false;return true; }
    static string Quantity(int value,string singular,string plural) { return value.ToString("N0")+" "+(value==1?singular:plural); }
    static void CompareRows(DataTable previous,DataTable current,List<string> keyColumns,out List<string> removed,out List<MonitorNewRecord> added,out List<MonitorFieldChange> changed) {
        removed=new List<string>();added=new List<MonitorNewRecord>();changed=new List<MonitorFieldChange>();var indexes=new List<int>();
        if(keyColumns==null||keyColumns.Count==0){CompareRowsWithoutKeys(previous,current,removed,added);return;}
        foreach(string key in keyColumns){int index=-1;for(int c=0;c<previous.Columns.Count;c++)if(String.Equals(previous.Columns[c].ColumnName,key,StringComparison.OrdinalIgnoreCase)){index=c;break;}if(index<0){CompareRowsWithoutKeys(previous,current,removed,added);return;}indexes.Add(index);}
        var currentByKey=new Dictionary<string,Queue<int>>(StringComparer.Ordinal);for(int i=0;i<current.Rows.Count;i++){string key=PrimaryKeyToken(current.Rows[i],indexes,keyColumns);if(!currentByKey.ContainsKey(key))currentByKey[key]=new Queue<int>();currentByKey[key].Enqueue(i);}
        var matched=new bool[current.Rows.Count];
        foreach(DataRow oldRow in previous.Rows){string key=PrimaryKeyToken(oldRow,indexes,keyColumns);if(!currentByKey.ContainsKey(key)||currentByKey[key].Count==0){removed.Add(FormatPrimaryKey(oldRow,indexes,keyColumns));continue;}int newIndex=currentByKey[key].Dequeue();matched[newIndex]=true;changed.AddRange(GetFieldChanges(oldRow,current.Rows[newIndex],FormatPrimaryKey(oldRow,indexes,keyColumns)));}
        for(int i=0;i<current.Rows.Count;i++)if(!matched[i])added.Add(CreateNewRecord(current.Rows[i],FormatPrimaryKey(current.Rows[i],indexes,keyColumns)));
    }
    static void CompareRowsWithoutKeys(DataTable previous,DataTable current,List<string> removed,List<MonitorNewRecord> added) { var currentCounts=RowCounts(current);foreach(DataRow row in previous.Rows){string key=RowKey(row);int count=currentCounts.ContainsKey(key)?currentCounts[key]:0;if(count>0)currentCounts[key]=count-1;else removed.Add("Chave primária ausente no SELECT");}var oldCounts=RowCounts(previous);foreach(DataRow row in current.Rows){string key=RowKey(row);int count=oldCounts.ContainsKey(key)?oldCounts[key]:0;if(count>0)oldCounts[key]=count-1;else added.Add(CreateNewRecord(row,"Chave primária ausente no SELECT"));} }
    static MonitorNewRecord CreateNewRecord(DataRow row,string key) { var detail=new StringBuilder();var summary=new StringBuilder();int included=0;foreach(DataColumn column in row.Table.Columns){string value=row.IsNull(column)?"<NULL>":FormatMonitorValue(column.ColumnName,Convert.ToString(row[column]));detail.Append(column.ColumnName).Append(" = ").AppendLine(value);if(included<4){if(summary.Length>0)summary.Append(" | ");string shortValue=value.Length>72?value.Substring(0,69)+"...":value;summary.Append(column.ColumnName).Append('=').Append(shortValue);included++;}}if(row.Table.Columns.Count>included)summary.Append(" | +").Append((row.Table.Columns.Count-included).ToString()).Append(" campo(s); duplo clique para ver tudo");return new MonitorNewRecord(key,summary.ToString(),detail.ToString()); }
    static List<MonitorFieldChange> GetFieldChanges(DataRow before,DataRow after,string key) { var changes=new List<MonitorFieldChange>();for(int i=0;i<before.Table.Columns.Count;i++){object oldValue=before[i],newValue=after[i];string oldText=oldValue==DBNull.Value?"<NULL>":Convert.ToString(oldValue),newText=newValue==DBNull.Value?"<NULL>":Convert.ToString(newValue);if(String.Equals(oldText,newText,StringComparison.Ordinal))continue;string field=before.Table.Columns[i].ColumnName;changes.Add(new MonitorFieldChange(key,field,FormatMonitorValue(field,oldText),FormatMonitorValue(field,newText)));}return changes; }
    static string FormatMonitorValue(string field,string value) {
        if(String.IsNullOrWhiteSpace(value)||value=="<NULL>")return value;
        string name=Regex.Replace(field??"","[^A-Za-z0-9]","").ToUpperInvariant();
        bool monetary=(name.StartsWith("VAL",StringComparison.Ordinal)&&!name.StartsWith("VALID",StringComparison.Ordinal))||name.StartsWith("VLR",StringComparison.Ordinal)||name.Contains("VALOR")||name.Contains("PAGO")||name.Contains("PAGAMENTO")||name.Contains("PRECO")||name.Contains("CUSTO")||name.Contains("TOTAL")||name.Contains("DESCONTO")||name.Contains("TROCO")||name.Contains("SALDO")||name.Contains("FRETE")||name.Contains("TARIFA")||name.Contains("LIQUIDO")||name.Contains("BRUTO");
        if(!monetary)return value;
        string number=value.Trim();int comma=number.LastIndexOf(',');int dot=number.LastIndexOf('.');
        if(comma>=0&&dot>=0){if(comma>dot)number=number.Replace(".","").Replace(',', '.');else number=number.Replace(",","");}
        else if(comma>=0)number=number.Replace(',', '.');
        decimal parsed;if(!Decimal.TryParse(number,System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out parsed))return value;
        return NumericDisplay.Format(parsed);
    }
    static string PrimaryKeyToken(DataRow row,List<int> indexes,List<string> names) { var key=new StringBuilder();for(int i=0;i<indexes.Count;i++){object item=row[indexes[i]];string value=item==null||item==DBNull.Value?null:Convert.ToString(item);key.Append(names[i].Length).Append(':').Append(names[i]).Append('|');if(value==null)key.Append("-1:");else key.Append(value.Length).Append(':').Append(value);key.Append('|');}return key.ToString(); }
    static string FormatPrimaryKey(DataRow row,List<int> indexes,List<string> names) { var text=new StringBuilder();for(int i=0;i<indexes.Count;i++){if(i>0)text.Append(", ");text.Append(names[i]).Append('=').Append(Convert.ToString(row[indexes[i]]));}return text.ToString(); }    static Dictionary<string,int> RowCounts(DataTable table) { var counts=new Dictionary<string,int>(StringComparer.Ordinal);foreach(DataRow row in table.Rows){string key=RowKey(row);if(!counts.ContainsKey(key))counts[key]=0;counts[key]++;}return counts; }
    static string RowKey(DataRow row) { var key=new StringBuilder();foreach(DataColumn column in row.Table.Columns){string name=column.ColumnName,value=row.IsNull(column)?null:Convert.ToString(row[column]);key.Append(name.Length).Append(':').Append(name).Append('|');if(value==null)key.Append("-1:");else key.Append(value.Length).Append(':').Append(value);key.Append('|');}return key.ToString(); }
    static string FormatRow(DataRow row) { var text=new StringBuilder();for(int i=0;i<row.Table.Columns.Count;i++){if(i>0)text.Append(Environment.NewLine);string value=row.IsNull(i)?"<NULL>":Convert.ToString(row[i]);text.Append(row.Table.Columns[i].ColumnName).Append(" = ").Append(value??"");}return text.ToString(); }
    void AddEvent(DateTime time,string query,string difference,string key,string field,string before,string after,string summary="",string details="") { if(IsDisposed)return;eventsGrid.Rows.Insert(0,time.ToString("dd.MM.yyyy HH:mm:ss"),query,difference,key,field,before,after,summary);eventsGrid.Rows[0].Tag=details;if(eventsGrid.Rows.Count>3000)eventsGrid.Rows.RemoveAt(eventsGrid.Rows.Count-1); }
    void UpdateChangedRecordsCount(int currentScan) { if(changedRecordsLabel==null||IsDisposed)return;changedRecordsLabel.Text="Registros alterados: "+changedRecordsCount.ToString("N0")+(currentScan>0?"  (nesta verificação: "+currentScan.ToString("N0")+")":""); }
    void ShowNewRecordDetails(string query,string key,string details) { using(var form=new Form{Text="Detalhes do novo registro",Width=760,Height=560,MinimumSize=new Size(600,400),StartPosition=FormStartPosition.CenterParent}){var root=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(12),ColumnCount=1,RowCount=3};root.RowStyles.Add(new RowStyle(SizeType.AutoSize));root.RowStyles.Add(new RowStyle(SizeType.Percent,100));root.RowStyles.Add(new RowStyle(SizeType.AutoSize));form.Controls.Add(root);root.Controls.Add(new Label{Text="Consulta/tabela: "+query+Environment.NewLine+"Registro: "+key,AutoSize=true,MaximumSize=new Size(700,0),Padding=new Padding(0,0,0,10)},0,0);var values=new TextBox{Dock=DockStyle.Fill,Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Both,WordWrap=false,Font=new Font("Consolas",10),Text=details};root.Controls.Add(values,0,1);var buttons=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.RightToLeft,AutoSize=true};var close=new Button{Text="Fechar",DialogResult=DialogResult.OK,AutoSize=true};var copy=new Button{Text="Copiar campos",AutoSize=true};copy.Click+=(s,e)=>{Clipboard.SetText(details??"");};buttons.Controls.Add(close);buttons.Controls.Add(copy);root.Controls.Add(buttons,0,2);form.AcceptButton=close;form.ShowDialog(this);} }
    void CreateMonitorLog() {
        using(var dialog=new SaveFileDialog{Title="Criar log do monitoramento",Filter="Relatório HTML (*.html)|*.html|Log de texto (*.txt)|*.txt",FilterIndex=1,DefaultExt="html",AddExtension=true,FileName="Monitoramento_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".html",OverwritePrompt=true}) {
            if(dialog.ShowDialog(this)!=DialogResult.OK)return;
            try {
                bool html=dialog.FilterIndex==1;var report=new StringBuilder();int entered=0,exited=0,modified=0,failures=0;
                foreach(DataGridViewRow row in eventsGrid.Rows){string type=Convert.ToString(row.Cells[2].Value);if(type.IndexOf("Novo registro",StringComparison.OrdinalIgnoreCase)>=0)entered++;else if(type.IndexOf("Registro removido",StringComparison.OrdinalIgnoreCase)>=0)exited++;else if(type.IndexOf("Campo alterado",StringComparison.OrdinalIgnoreCase)>=0)modified++;else if(type.IndexOf("Falha",StringComparison.OrdinalIgnoreCase)>=0)failures++;}
                string generated=DateTime.Now.ToString("dd.MM.yyyy HH:mm:ss"),state=monitoring?"Em execução":"Parado";
                if(html){
                    report.AppendLine("<!DOCTYPE html><html lang=\"pt-BR\"><head><meta charset=\"utf-8\"><title>Log das alterações</title>");
                    report.AppendLine("<style>body{font:14px Segoe UI,Arial,sans-serif;color:#243447;margin:28px}h1{color:#174a70}.summary{display:flex;gap:12px;flex-wrap:wrap;margin:18px 0}.card{background:#f1f5f9;border-left:4px solid #3979a8;padding:12px 16px;min-width:130px}table{width:100%;border-collapse:collapse;margin-top:14px;table-layout:fixed}th{background:#e8eef4;text-align:left}td,th{border:1px solid #d5dde5;padding:8px;vertical-align:top;overflow-wrap:anywhere;word-break:break-word}td:nth-child(5){background:#fff5cf;font-weight:bold}td:nth-child(6){background:#ffeded;color:#9b1c1c}td:nth-child(7){background:#e8f8ec;color:#146b31;font-weight:bold}tr:nth-child(even){filter:brightness(.99)}</style></head><body>");
                    report.AppendLine("<h1>Alterações detectadas</h1><p>Gerado em "+System.Net.WebUtility.HtmlEncode(generated)+" | Banco: "+System.Net.WebUtility.HtmlEncode(database)+" | Intervalo: "+interval.Value.ToString()+" segundo(s) | Status: "+state+"</p>");
                    report.AppendLine("<div class=\"summary\"><div class=\"card\"><b>Campos alterados</b><br>"+modified.ToString("N0")+"</div><div class=\"card\"><b>Registros novos</b><br>"+entered.ToString("N0")+"</div><div class=\"card\"><b>Registros removidos</b><br>"+exited.ToString("N0")+"</div><div class=\"card\"><b>Falhas</b><br>"+failures.ToString("N0")+"</div></div>");
                    report.AppendLine("<table><thead><tr><th>Data e hora</th><th>Consulta/tabela</th><th>Tipo</th><th>Chave do registro</th><th>Campo alterado</th><th>Valor anterior</th><th>Valor novo</th><th>Resumo do registro</th><th>Todos os campos</th></tr></thead><tbody>");
                    foreach(DataGridViewRow row in eventsGrid.Rows){report.Append("<tr>");for(int c=0;c<8;c++)report.Append("<td>").Append(System.Net.WebUtility.HtmlEncode(Convert.ToString(row.Cells[c].Value))).Append("</td>");string fullDetails=Convert.ToString(row.Tag);report.Append("<td>");if(!String.IsNullOrWhiteSpace(fullDetails))report.Append("<details><summary>Ver todos os campos</summary><pre>").Append(System.Net.WebUtility.HtmlEncode(fullDetails)).Append("</pre></details>");report.AppendLine("</td></tr>");}
                    if(eventsGrid.Rows.Count==0)report.AppendLine("<tr><td colspan=\"9\">Nenhuma alteração foi detectada no período.</td></tr>");report.AppendLine("</tbody></table></body></html>");
                } else {
                    report.AppendLine("ALTERAÇÕES DETECTADAS");report.AppendLine("Gerado em: "+generated);report.AppendLine("Banco: "+database);report.AppendLine("Status: "+state);report.AppendLine("Intervalo: "+interval.Value.ToString()+" segundo(s)");report.AppendLine("Campos alterados: "+modified.ToString("N0")+" | Registros novos: "+entered.ToString("N0")+" | Registros removidos: "+exited.ToString("N0")+" | Falhas: "+failures.ToString("N0"));report.AppendLine();
                    if(eventsGrid.Rows.Count==0)report.AppendLine("Nenhuma alteração foi detectada no período.");foreach(DataGridViewRow row in eventsGrid.Rows){report.AppendLine("["+Convert.ToString(row.Cells[0].Value)+"] "+Convert.ToString(row.Cells[2].Value)+" | "+Convert.ToString(row.Cells[1].Value)+" | Chave: "+Convert.ToString(row.Cells[3].Value));if(!String.IsNullOrWhiteSpace(Convert.ToString(row.Cells[4].Value)))report.AppendLine("  Campo: "+Convert.ToString(row.Cells[4].Value)+" | Anterior: "+Convert.ToString(row.Cells[5].Value)+" | Novo: "+Convert.ToString(row.Cells[6].Value));if(!String.IsNullOrWhiteSpace(Convert.ToString(row.Cells[7].Value)))report.AppendLine("  Resumo: "+Convert.ToString(row.Cells[7].Value));string fullDetails=Convert.ToString(row.Tag);if(!String.IsNullOrWhiteSpace(fullDetails)){report.AppendLine("  Dados completos do novo registro:");foreach(string line in fullDetails.Replace("\r","").Split('\n'))if(line.Length>0)report.AppendLine("    "+line);}}
                }
                File.WriteAllText(dialog.FileName,report.ToString(),new UTF8Encoding(true));MessageBox.Show(this,"O relatório do monitoramento foi salvo em:"+Environment.NewLine+dialog.FileName,"Relatório salvo",MessageBoxButtons.OK,MessageBoxIcon.Information);GeneratedFileUX.AskOpenFolder(this,dialog.FileName,"Relatório salvo");
            } catch(Exception ex){MessageBox.Show(this,"Não foi possível salvar o relatório. Confira se a pasta permite gravação e tente novamente."+Environment.NewLine+Environment.NewLine+ex.Message,"Não foi possível criar o relatório",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
        }
    }
    void ShowMonitorDetails() {
        var details=new StringBuilder();
        details.AppendLine("Estado: "+(monitoring?"Em execução":"Parado"));
        details.AppendLine("Modo: "+(wholeDatabase?"Todo o banco":"Consultas SQL"));
        if(wholeDatabase)details.AppendLine("Conexão: "+(useIsqlFallback?"isql":"Driver Firebird"));
        details.AppendLine("Situação: "+stateLabel.Text);
        if(!String.IsNullOrEmpty(lastProgress))details.AppendLine("Última etapa informada: "+lastProgress);
        details.AppendLine("Último ciclo concluído: "+(lastCompleted.HasValue?lastCompleted.Value.ToString("dd/MM/yyyy HH:mm:ss"):"Ainda não concluído"));
        if(wholeDatabase)details.AppendLine("Tabelas na referência: "+databaseStates.Count.ToString());
        if(!String.IsNullOrWhiteSpace(lastWarning)){details.AppendLine();details.AppendLine("Falha anterior com conexão alternativa:");details.AppendLine(lastWarning);}
        if(!String.IsNullOrWhiteSpace(lastTechnicalDetails)){details.AppendLine();details.AppendLine("Última falha:");details.AppendLine(lastTechnicalDetails);}
        else details.AppendLine("Nenhuma falha fatal registrada.");
        using(var form=new Form{Text="Detalhes do monitoramento",Width=800,Height=420,StartPosition=FormStartPosition.CenterParent}){
            var box=new TextBox{Dock=DockStyle.Fill,Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Both,WordWrap=false,Font=new Font("Consolas",9),Text=details.ToString()};
            form.Controls.Add(box);form.ShowDialog(this);
        }
    }
}
internal sealed class DatabaseObjectsForm : Form {
    readonly Func<int,string,string> loadDetails;
    readonly Func<int,string,string,string> saveObject;
    readonly Action<string> debugProcedure;
    readonly List<string>[] allNames=new List<string>[3];
    readonly ListBox[] lists=new ListBox[3];
    readonly TextBox[] searches=new TextBox[3];
    readonly TextBox[] details=new TextBox[3];
    readonly Button[] editButtons=new Button[3];
    readonly Button[] saveButtons=new Button[3];
    readonly Button[] cancelButtons=new Button[3];
    readonly string[] currentNames=new string[3];
    readonly string[] originalDefinitions=new string[3];
    bool[] loading=new bool[3];
    public DatabaseObjectsForm(List<string> views,List<string> procedures,List<string> generators,Func<int,string,string> detailLoader,Func<int,string,string,string> saveHandler,Action<string> debugHandler) {
        loadDetails=detailLoader;saveObject=saveHandler;debugProcedure=debugHandler;allNames[0]=views;allNames[1]=procedures;allNames[2]=generators;
        Text="Objetos do banco de dados";Icon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);Width=1000;Height=680;MinimumSize=new Size(760,500);StartPosition=FormStartPosition.CenterParent;
        var tabs=new TabControl{Dock=DockStyle.Fill};Controls.Add(tabs);
        AddObjectTab(tabs,"Views",0);AddObjectTab(tabs,"Procedures",1);AddObjectTab(tabs,"Generators",2);
    }
    void AddObjectTab(TabControl tabs,string title,int objectType) {
        var page=new TabPage(title);tabs.TabPages.Add(page);
        var split=new SplitContainer{Dock=DockStyle.Fill,Orientation=Orientation.Vertical,FixedPanel=FixedPanel.Panel1};split.Size=new Size(950,600);split.SplitterDistance=280;page.Controls.Add(split);
        var left=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=2,Padding=new Padding(5)};left.RowStyles.Add(new RowStyle(SizeType.AutoSize));left.RowStyles.Add(new RowStyle(SizeType.Percent,100));split.Panel1.Controls.Add(left);
        var searchPanel=new TableLayoutPanel{Dock=DockStyle.Top,ColumnCount=1,RowCount=2,AutoSize=true};searchPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));searchPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));searchPanel.Controls.Add(new Label{Text="Pesquisar pelo nome:",AutoSize=true,Padding=new Padding(2,2,2,4)},0,0);searches[objectType]=new TextBox{Dock=DockStyle.Fill,Margin=new Padding(2,0,2,6)};searchPanel.Controls.Add(searches[objectType],0,1);left.Controls.Add(searchPanel,0,0);
        lists[objectType]=new ListBox{Dock=DockStyle.Fill,HorizontalScrollbar=true,IntegralHeight=false};left.Controls.Add(lists[objectType],0,1);
        var right=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=3,Padding=new Padding(6)};right.RowStyles.Add(new RowStyle(SizeType.AutoSize));right.RowStyles.Add(new RowStyle(SizeType.Percent,100));right.RowStyles.Add(new RowStyle(SizeType.AutoSize));split.Panel2.Controls.Add(right);
        string hint=objectType==2?"Valor atual do generator (edite o número para alterar):":"Definição SQL (use Editar para alterar):";right.Controls.Add(new Label{Text=hint,AutoSize=true,Padding=new Padding(2,3,2,6)},0,0);
        details[objectType]=new TextBox{Dock=DockStyle.Fill,Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Both,WordWrap=false,Font=new Font("Consolas",9),Text="Selecione um objeto para visualizar."};right.Controls.Add(details[objectType],0,1);
        var buttons=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,FlowDirection=FlowDirection.RightToLeft,WrapContents=false};cancelButtons[objectType]=new Button{Text="Cancelar",AutoSize=true,Enabled=false,Margin=new Padding(4)};saveButtons[objectType]=new Button{Text="Salvar alterações",AutoSize=true,Enabled=false,Margin=new Padding(4)};editButtons[objectType]=new Button{Text="Editar",AutoSize=true,Enabled=false,Margin=new Padding(4)};buttons.Controls.Add(cancelButtons[objectType]);buttons.Controls.Add(saveButtons[objectType]);buttons.Controls.Add(editButtons[objectType]);if(objectType==1){var debug=new Button{Text="Testar procedure",AutoSize=true,Margin=new Padding(4)};debug.Click+=(s,e)=>{if(!String.IsNullOrEmpty(currentNames[objectType])&&debugProcedure!=null)debugProcedure(currentNames[objectType]);};buttons.Controls.Add(debug);}right.Controls.Add(buttons,0,2);
        searches[objectType].TextChanged+=(s,e)=>FilterObjects(objectType);
        lists[objectType].SelectedIndexChanged+=(s,e)=>LoadSelectedObject(objectType);
        details[objectType].TextChanged+=(s,e)=>{if(loading[objectType])return;saveButtons[objectType].Enabled=!details[objectType].ReadOnly&&!String.Equals(details[objectType].Text,originalDefinitions[objectType],StringComparison.Ordinal);};
        editButtons[objectType].Click+=(s,e)=>BeginEdit(objectType);cancelButtons[objectType].Click+=(s,e)=>CancelEdit(objectType);saveButtons[objectType].Click+=(s,e)=>SaveEdit(objectType);
        FilterObjects(objectType);
    }
    void FilterObjects(int objectType) {
        if(lists[objectType]==null)return;string filter=searches[objectType].Text.Trim(),selected=currentNames[objectType];loading[objectType]=true;lists[objectType].BeginUpdate();lists[objectType].Items.Clear();
        foreach(string name in allNames[objectType])if(filter.Length==0||name.IndexOf(filter,StringComparison.OrdinalIgnoreCase)>=0)lists[objectType].Items.Add(name);
        int selectedIndex=-1;if(!String.IsNullOrEmpty(selected))for(int i=0;i<lists[objectType].Items.Count;i++)if(String.Equals(Convert.ToString(lists[objectType].Items[i]),selected,StringComparison.OrdinalIgnoreCase)){selectedIndex=i;break;}
        if(selectedIndex>=0)lists[objectType].SelectedIndex=selectedIndex;else if(lists[objectType].Items.Count>0)lists[objectType].SelectedIndex=0;
        lists[objectType].EndUpdate();loading[objectType]=false;if(selectedIndex<0)LoadSelectedObject(objectType);
    }
    void LoadSelectedObject(int objectType) {
        if(loading[objectType])return;currentNames[objectType]=lists[objectType].SelectedItem==null?null:Convert.ToString(lists[objectType].SelectedItem);
        details[objectType].ReadOnly=true;editButtons[objectType].Enabled=!String.IsNullOrEmpty(currentNames[objectType]);saveButtons[objectType].Enabled=false;cancelButtons[objectType].Enabled=false;
        if(String.IsNullOrEmpty(currentNames[objectType])){originalDefinitions[objectType]="";details[objectType].Text="Nenhum objeto encontrado para esta pesquisa.";return;}
        try{string value=loadDetails(objectType,currentNames[objectType]);originalDefinitions[objectType]=value??"";details[objectType].Text=originalDefinitions[objectType];}
        catch(Exception ex){originalDefinitions[objectType]="";details[objectType].Text="Não foi possível carregar este objeto. Confira a conexão e tente selecioná-lo novamente."+Environment.NewLine+Environment.NewLine+ex.Message;}
    }
    void BeginEdit(int objectType) {
        if(String.IsNullOrEmpty(currentNames[objectType]))return;details[objectType].ReadOnly=false;editButtons[objectType].Enabled=false;cancelButtons[objectType].Enabled=true;saveButtons[objectType].Enabled=false;details[objectType].Focus();details[objectType].SelectAll();
    }
    void CancelEdit(int objectType) { details[objectType].ReadOnly=true;details[objectType].Text=originalDefinitions[objectType];editButtons[objectType].Enabled=!String.IsNullOrEmpty(currentNames[objectType]);saveButtons[objectType].Enabled=false;cancelButtons[objectType].Enabled=false; }
    void SaveEdit(int objectType) {
        if(String.Equals(originalDefinitions[objectType],details[objectType].Text,StringComparison.Ordinal))return;
        string kind=objectType==0?"view":objectType==1?"procedure":"generator";
        if(MessageBox.Show(this,"Salvar as alterações em "+kind+" '"+currentNames[objectType]+"'?\r\n\r\nA definição atual será substituída no banco de dados.","Confirmar alteração",MessageBoxButtons.YesNo,MessageBoxIcon.Warning)!=DialogResult.Yes)return;
        string error=saveObject(objectType,currentNames[objectType],details[objectType].Text);
        if(!String.IsNullOrEmpty(error)){MessageBox.Show(this,"Não foi possível salvar a definição. Revise o SQL e confira os detalhes abaixo."+Environment.NewLine+Environment.NewLine+error,"Não foi possível salvar",MessageBoxButtons.OK,MessageBoxIcon.Warning);return;}
        MessageBox.Show(this,"A definição foi salva no banco de dados.","Alteração salva",MessageBoxButtons.OK,MessageBoxIcon.Information);LoadSelectedObject(objectType);
    }
}
internal sealed class SavedSqlEntry {
    public string Database { get; set; }
    public string Name { get; set; }
    public string Description { get; set; }
    public string Sql { get; set; }
    public string UpdatedAt { get; set; }
}internal sealed class MainForm : Form {
    const string DbKeyLocatorColumn="CS_INTERNAL_ROW_LOCATOR_8F2A6C";
    TextBox dbBox, passBox, outputBox; SqlEditorBox sqlBox; System.Windows.Forms.Timer sqlAssistTimer,sqlSyntaxTimer; Label sqlVariableStatus; List<string> recentDatabases=new List<string>();
    SplitContainer mainSqlSplit; DataGridView grid; List<string> tableNames=new List<string>(); Dictionary<string,List<string>> tableFields=new Dictionary<string,List<string>>(StringComparer.OrdinalIgnoreCase); Panel tableSuggestionPopup; ListBox tableSuggestionList; bool applyingTableSuggestion=false; string lastSearch=""; static readonly string[] sqlCompletionItems=new string[]{"SELECT","DISTINCT","ALL","FROM","WHERE","AND","OR","NOT","IN","EXISTS","BETWEEN","LIKE","IS","NULL","AS","ON","JOIN","INNER","LEFT","RIGHT","FULL","OUTER","CROSS","GROUP","BY","HAVING","ORDER","ASC","DESC","FIRST","SKIP","ROWS","OFFSET","FETCH","UNION","UNION ALL","CASE","WHEN","THEN","ELSE","END","WITH","RECURSIVE","INSERT","INTO","VALUES","UPDATE","SET","DELETE","MERGE","RETURNING","CREATE","ALTER","DROP","TABLE","VIEW","INDEX","TRIGGER","PROCEDURE","EXECUTE","COMMIT","ROLLBACK","SAVEPOINT","GRANT","REVOKE","PRIMARY","KEY","FOREIGN","REFERENCES","UNIQUE","CHECK","DEFAULT","CONSTRAINT","CAST","COALESCE","NULLIF","IIF","COUNT","SUM","AVG","MIN","MAX","UPPER","LOWER","SUBSTRING","TRIM","CHAR_LENGTH","CURRENT_DATE","CURRENT_TIME","CURRENT_TIMESTAMP","CURRENT_USER","GEN_ID","LIST","EXTRACT","DATEADD","DATEDIFF","CONTAINING","STARTING","SIMILAR","PLAN","EXECUTE BLOCK","DECLARE","SUSPEND","COLLATE","CONTAINING","POSITION","ABS","ROUND","FLOOR","CEILING","POWER","MOD","REPLACE","LPAD","RPAD","ASCII_CHAR","ASCII_VAL"};
    Label status, connectionIndicator; ToolTip tips; TabControl resultTabs, dataTabs; Panel resultHost; FlowLayoutPanel stackedResults; bool stackedResultsVisible=false,stackedHeightsInitialized=false; Button optionsButton, batchExportButton, editButton, duplicateButton, deleteButton, saveButton, cancelButton, connectButton, cancelExecutionButton; CancellationTokenSource queryCancellation; Panel scriptProgressFooter; Label scriptProgressLabel; ProgressBar scriptProgressBar; int scriptProgressCommandCount; bool autoConnectFromPasswordFile=false,connectionValidated=false,passwordManuallyEdited=false,connectionUsesManuallyEnteredPassword=false, queryRunning=false; const int LargeResultWarningThreshold=10000, HighImpactDmlThreshold=1000; List<string> primaryKey=new List<string>(); List<string> readOnlyColumns=new List<string>(); string editableTable="", lastSelectSql=""; bool editMode=false; QueryResultState activeState; List<QueryResultState> queryStates=new List<QueryResultState>();
    const int DmlPreflightStatementLimit=100;
    DataTable resultTable = new DataTable(); TextBox cellTextSelection; DataGridView cellTextSelectionGrid; TextBox inlineCellEditor; DataGridView inlineCellEditorGrid; DataGridViewCell inlineCellEditorCell; Dictionary<string,Dictionary<string,FieldSchemaInfo>> displayFieldSchemaCache=new Dictionary<string,Dictionary<string,FieldSchemaInfo>>(StringComparer.OrdinalIgnoreCase); readonly List<string> sessionSqlHistory=new List<string>(); readonly List<string> sessionSqlDatabases=new List<string>(); int sqlHistoryPosition=-1; string sqlHistoryDraft=null;
    string firebirdBin = @"C:\Program Files\Firebird\Firebird_2_5\bin"; string lastDmlPreflightSummary="";

    public MainForm(string startupBackupFile=null,string startupDatabaseFile=null) {
        Text="Consulta SQL Firebird - "+Program.VersionDisplay;Icon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);BackColor=Color.FromArgb(226,229,232);Width=1180;Height=820;MinimumSize=new Size(900,600);StartPosition=FormStartPosition.CenterScreen;tips=new ToolTip{AutoPopDelay=12000,InitialDelay=500,ReshowDelay=200,ShowAlways=true};
        var outer=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=3,Padding=new Padding(2),BackColor=Color.FromArgb(226,229,232)};outer.RowStyles.Add(new RowStyle(SizeType.AutoSize));outer.RowStyles.Add(new RowStyle(SizeType.Percent,100));outer.RowStyles.Add(new RowStyle(SizeType.Absolute,20));Controls.Add(outer);
        var menu=new MenuStrip{BackColor=Color.FromArgb(226,229,232),ForeColor=Color.FromArgb(35,41,48)};var fileMenu=new ToolStripMenuItem("Arquivo");var openItem=new ToolStripMenuItem("Abrir script SQL...");openItem.ShortcutKeys=Keys.Control|Keys.O;openItem.Click+=(s,e)=>OpenSqlScript();fileMenu.DropDownItems.Add(openItem);var saveItem=new ToolStripMenuItem("Salvar script SQL...");saveItem.ShortcutKeys=Keys.Control|Keys.S;saveItem.Click+=(s,e)=>SaveSqlScript();fileMenu.DropDownItems.Add(saveItem);var runFileItem=new ToolStripMenuItem("Executar arquivo SQL ou TXT...");runFileItem.Click+=(s,e)=>RunSqlFile();fileMenu.DropDownItems.Add(runFileItem);fileMenu.DropDownItems.Add(new ToolStripSeparator());var exitItem=new ToolStripMenuItem("Sair");exitItem.Click+=(s,e)=>Close();fileMenu.DropDownItems.Add(exitItem);menu.Items.Add(fileMenu);
        var dbMenu=new ToolStripMenuItem("Banco");var connectItem=new ToolStripMenuItem("Conectar / testar conexão");connectItem.Click+=(s,e)=>ToggleConnection();dbMenu.DropDownItems.Add(connectItem);var chooseItem=new ToolStripMenuItem("Selecionar arquivo do banco...");chooseItem.Click+=(s,e)=>ChooseDatabase();dbMenu.DropDownItems.Add(chooseItem);var recentItem=new ToolStripMenuItem("Bancos usados recentemente");recentItem.Click+=(s,e)=>ShowRecentDatabases();dbMenu.DropDownItems.Add(recentItem);dbMenu.DropDownItems.Add(new ToolStripSeparator());var pathsItem=new ToolStripMenuItem("Configurar Paths");pathsItem.Click+=(s,e)=>ConfigureCompanyPaths();dbMenu.DropDownItems.Add(pathsItem);dbMenu.DropDownItems.Add(new ToolStripSeparator());var tableItem=new ToolStripMenuItem("Listar tabelas");tableItem.Click+=(s,e)=>ShowTableList();dbMenu.DropDownItems.Add(tableItem);var searchObjectsItem=new ToolStripMenuItem("Pesquisar tabelas e campos...");searchObjectsItem.Click+=(s,e)=>ShowDatabaseNameSearch();dbMenu.DropDownItems.Add(searchObjectsItem);var objectsItem=new ToolStripMenuItem("Views, procedures e generators...");objectsItem.Click+=(s,e)=>ShowDatabaseObjects();dbMenu.DropDownItems.Add(objectsItem);var infoItem=new ToolStripMenuItem("Informações do banco");infoItem.Click+=(s,e)=>ShowDatabaseInfo();dbMenu.DropDownItems.Add(infoItem);var monitorItem=new ToolStripMenuItem("Monitoramento do banco");var traceMonitorItem=new ToolStripMenuItem("Rastrear operações do banco (Trace)...");traceMonitorItem.Click+=(s,e)=>OpenDatabaseMonitor();monitorItem.DropDownItems.Add(traceMonitorItem);var sqlMonitorItem=new ToolStripMenuItem("Monitorar consultas SQL...");sqlMonitorItem.Click+=(s,e)=>OpenQueryDatabaseMonitor();monitorItem.DropDownItems.Add(sqlMonitorItem);dbMenu.DropDownItems.Add(monitorItem);dbMenu.DropDownItems.Add(new ToolStripSeparator());dbMenu.DropDownItems.Add(new ToolStripSeparator());var backupItem=new ToolStripMenuItem("Fazer backup...");backupItem.Click+=(s,e)=>BackupDatabase();dbMenu.DropDownItems.Add(backupItem);var restoreItem=new ToolStripMenuItem("Restaurar backup...");restoreItem.Click+=(s,e)=>RestoreDatabase();dbMenu.DropDownItems.Add(restoreItem);menu.Items.Add(dbMenu);
        var queryMenu=new ToolStripMenuItem("Consulta");var runItem=new ToolStripMenuItem("Executar SQL (F9)");runItem.Click+=(s,e)=>RunSql();queryMenu.DropDownItems.Add(runItem);var clearItem=new ToolStripMenuItem("Limpar editor");clearItem.Click+=(s,e)=>sqlBox.Clear();queryMenu.DropDownItems.Add(clearItem);queryMenu.DropDownItems.Add(new ToolStripSeparator());var generatorItem=new ToolStripMenuItem("Montar INSERT / UPDATE...");generatorItem.Click+=(s,e)=>GenerateSql();queryMenu.DropDownItems.Add(generatorItem);var exportAllResultsItem=new ToolStripMenuItem("Exportar INSERT / UPDATE de todos os resultados");var exportAllInsertItem=new ToolStripMenuItem("Gerar INSERT...");exportAllInsertItem.Click+=(s,e)=>GenerateAllQueriesBatchSql(true);var exportAllUpdateItem=new ToolStripMenuItem("Gerar UPDATE...");exportAllUpdateItem.Click+=(s,e)=>GenerateAllQueriesBatchSql(false);exportAllResultsItem.DropDownItems.Add(exportAllInsertItem);exportAllResultsItem.DropDownItems.Add(exportAllUpdateItem);queryMenu.DropDownOpening+=(s,e)=>exportAllResultsItem.Enabled=queryStates!=null&&queryStates.Count>1;queryMenu.DropDownItems.Add(new ToolStripSeparator());queryMenu.DropDownItems.Add(exportAllResultsItem);var historyItem=new ToolStripMenuItem("Histórico SQL desta sessão...");historyItem.Click+=(s,e)=>ShowSqlHistory();queryMenu.DropDownItems.Add(historyItem);var savedQueriesItem=new ToolStripMenuItem("Consultas salvas deste banco...");savedQueriesItem.Click+=(s,e)=>ShowSavedSqlQueries();queryMenu.DropDownItems.Add(savedQueriesItem);var saveCurrentQueryItem=new ToolStripMenuItem("Salvar SQL atual com nome...");saveCurrentQueryItem.Click+=(s,e)=>SaveCurrentSqlAsSaved();queryMenu.DropDownItems.Add(saveCurrentQueryItem);var findItem=new ToolStripMenuItem("Localizar (F3)...");findItem.Click+=(s,e)=>FindNext(true);queryMenu.DropDownItems.Add(findItem);var formatItem=new ToolStripMenuItem("Formatar SQL");formatItem.Click+=(s,e)=>FormatSql(false);queryMenu.DropDownItems.Add(formatItem);menu.Items.Add(queryMenu);
        var helpMenu=new ToolStripMenuItem("Ajuda");var shortcutsItem=new ToolStripMenuItem("Atalhos e opções");shortcutsItem.Click+=(s,e)=>ShowShortcuts();helpMenu.DropDownItems.Add(shortcutsItem);helpMenu.DropDownItems.Add(new ToolStripSeparator());var aboutItem=new ToolStripMenuItem("Sobre o Consulta SQL");aboutItem.Click+=(s,e)=>ShowAbout();helpMenu.DropDownItems.Add(aboutItem);menu.Items.Add(helpMenu);outer.Controls.Add(menu,0,0);
        var work=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=2,Padding=new Padding(4),BackColor=Color.FromArgb(226,229,232)};work.RowStyles.Add(new RowStyle(SizeType.AutoSize));work.RowStyles.Add(new RowStyle(SizeType.Percent,100));outer.Controls.Add(work,0,1);
        var signature=new Label{Text="by Thiago Endrigo",Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleRight,ForeColor=Color.FromArgb(135,142,149),Font=new Font("Segoe UI",8),Padding=new Padding(0,0,8,1),Margin=Padding.Empty};outer.Controls.Add(signature,0,2);
        var conn=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,WrapContents=true,AutoScroll=false,Padding=new Padding(4,4,4,7),BackColor=Color.FromArgb(226,229,232)};conn.Controls.Add(new Label{Text="Banco",AutoSize=true,Margin=new Padding(3,8,4,3)});dbBox=new TextBox{Width=430,Margin=new Padding(0,3,3,3),BackColor=Color.FromArgb(239,241,243),ForeColor=Color.FromArgb(35,41,48)};conn.Controls.Add(dbBox);AttachDatabaseHistory();var browse=new Button{Text="…",Width=32,Height=24,Margin=new Padding(0,3,10,3)};browse.Click+=(s,e)=>ChooseDatabase();conn.Controls.Add(browse);conn.Controls.Add(new Label{Text="Usuário",AutoSize=true,Margin=new Padding(3,8,3,3)});var userBox=new TextBox{Text="SYSDBA",ReadOnly=true,Width=78,Margin=new Padding(0,3,8,3),BackColor=Color.FromArgb(239,241,243),ForeColor=Color.FromArgb(35,41,48)};conn.Controls.Add(userBox);conn.Controls.Add(new Label{Text="Senha",AutoSize=true,Margin=new Padding(3,8,3,3)});passBox=new TextBox{UseSystemPasswordChar=true,Width=115,Margin=new Padding(0,3,8,3),BackColor=Color.FromArgb(239,241,243),ForeColor=Color.FromArgb(35,41,48)};conn.Controls.Add(passBox);connectionIndicator=new Label{Text="●",AutoSize=true,TextAlign=ContentAlignment.MiddleCenter,Padding=new Padding(6,3,6,3),Margin=new Padding(2,3,4,3),BorderStyle=BorderStyle.FixedSingle,ForeColor=Color.DarkRed,BackColor=Color.MistyRose};conn.Controls.Add(connectionIndicator);connectButton=new Button{Text="Conectar",AutoSize=true,Height=26,Margin=new Padding(2,2,6,2)};connectButton.Click+=(s,e)=>ToggleConnection();conn.Controls.Add(connectButton);var run=new Button{Text="Executar (F9)",AutoSize=true,Height=26,Margin=new Padding(2)};run.Click+=(s,e)=>RunSql();conn.Controls.Add(run);cancelExecutionButton=new Button{Text="Interromper",AutoSize=true,Height=26,Enabled=false,Margin=new Padding(2)};cancelExecutionButton.Click+=(s,e)=>CancelRunningQuery();conn.Controls.Add(cancelExecutionButton);var help=new Button{Text="Ajuda",Width=48,Height=26,Margin=new Padding(3,2,2,2)};help.Click+=(s,e)=>ShowShortcuts();conn.Controls.Add(help);work.Controls.Add(conn,0,0);mainSqlSplit=new SplitContainer{Dock=DockStyle.Fill,Orientation=Orientation.Horizontal,BackColor=Color.FromArgb(170,178,187),Panel1MinSize=0,Panel2MinSize=0,SplitterWidth=6,SplitterIncrement=1,BorderStyle=BorderStyle.FixedSingle,Cursor=Cursors.HSplit};work.Controls.Add(mainSqlSplit,0,1);Shown+=(s,e)=>{int available=Math.Max(1,mainSqlSplit.Height-mainSqlSplit.SplitterWidth);int editorMinimum=Math.Min(140,available/3);int resultsMinimum=Math.Min(120,Math.Max(1,available-editorMinimum));mainSqlSplit.Panel1MinSize=editorMinimum;mainSqlSplit.Panel2MinSize=resultsMinimum;mainSqlSplit.SplitterDistance=Math.Max(editorMinimum,Math.Min((int)(available*0.42),available-resultsMinimum));};tips.SetToolTip(mainSqlSplit,"Arraste a barra cinza para aumentar ou diminuir o editor SQL.");var editorPane=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=3,BackColor=Color.FromArgb(226,229,232)};editorPane.RowStyles.Add(new RowStyle(SizeType.Percent,100));editorPane.RowStyles.Add(new RowStyle(SizeType.AutoSize));editorPane.RowStyles.Add(new RowStyle(SizeType.AutoSize));mainSqlSplit.Panel1.Controls.Add(editorPane);var resultPane=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=3,BackColor=Color.FromArgb(226,229,232)};resultPane.RowStyles.Add(new RowStyle(SizeType.AutoSize));resultPane.RowStyles.Add(new RowStyle(SizeType.Percent,100));resultPane.RowStyles.Add(new RowStyle(SizeType.AutoSize));mainSqlSplit.Panel2.Controls.Add(resultPane);
        sqlBox=new SqlEditorBox{Multiline=true,AcceptsTab=true,WordWrap=false,DetectUrls=false,ScrollBars=RichTextBoxScrollBars.Both,BorderStyle=BorderStyle.FixedSingle,Font=new Font("Consolas",11),Dock=DockStyle.Fill,Text="SELECT * FROM RDB$DATABASE;",BackColor=Color.FromArgb(45,45,45),ForeColor=Color.White};sqlBox.PasteFailed+=(s,e)=>ReportClipboardFailure();editorPane.Controls.Add(sqlBox,0,0);sqlVariableStatus=new Label{Text="",Visible=false,AutoSize=true,MaximumSize=new Size(1100,0),AutoEllipsis=true,ForeColor=Color.DarkGreen,BackColor=Color.FromArgb(226,229,232),Margin=new Padding(5,2,3,4)};editorPane.Controls.Add(sqlVariableStatus,0,1);var editorResizeHint=new Label{Text="Arraste o divisor horizontal ou use Ctrl+Alt+Seta para cima/baixo para ajustar o editor.",AutoSize=true,ForeColor=Color.FromArgb(90,98,106),Font=new Font("Segoe UI",8),Padding=new Padding(6,2,3,4)};editorPane.Controls.Add(editorResizeHint,0,2);tableSuggestionList=new ListBox{IntegralHeight=true,Font=sqlBox.Font,TabStop=false,DisplayMember="DisplayText"};tableSuggestionList.Click+=(s,e)=>ApplySelectedTableSuggestion();tableSuggestionPopup=new Panel{Size=new Size(260,140),BorderStyle=BorderStyle.FixedSingle,BackColor=Color.FromArgb(236,238,240),Visible=false};tableSuggestionPopup.Controls.Add(tableSuggestionList);tableSuggestionList.Dock=DockStyle.Fill;Controls.Add(tableSuggestionPopup);sqlAssistTimer=new System.Windows.Forms.Timer{Interval=250};sqlAssistTimer.Tick+=(s,e)=>{sqlAssistTimer.Stop();RefreshSqlEditorAssist();};sqlSyntaxTimer=new System.Windows.Forms.Timer{Interval=350};sqlSyntaxTimer.Tick+=(s,e)=>{sqlSyntaxTimer.Stop();HighlightSqlSyntax();};((SqlEditorBox)sqlBox).BeforeTextSet=ResetSqlHighlight;
        sqlBox.TextChanged+=(s,e)=>{if(applyingSqlHighlight)return;QueueSqlEditorAssist();QueueSqlSyntaxHighlight();};UpdateVariableDiagnostics();QueueSqlSyntaxHighlight();sqlBox.KeyDown+=SqlBoxSuggestionKeyDown;sqlBox.KeyDown+=EditorKeyDown;AttachSqlEditorContextMenu();
        var resultHeader=new TableLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,MinimumSize=new Size(0,38),ColumnCount=3,RowCount=1,Padding=new Padding(3),BackColor=Color.FromArgb(226,229,232)};
        resultHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));resultHeader.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));resultHeader.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));resultHeader.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        status=new Label{Text="Para começar, selecione o banco, informe a senha e clique em Conectar.",Dock=DockStyle.Fill,ForeColor=Color.DimGray,TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true,Margin=new Padding(3,4,3,4)};resultHeader.Controls.Add(status,0,0);
        var details=new LinkLabel{Text="Detalhes",AutoSize=true,Anchor=AnchorStyles.Right,Margin=new Padding(6,5,8,3)};details.Click+=(s,e)=>ShowExecutionDetails();resultHeader.Controls.Add(details,1,0);
        var resultActions=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,WrapContents=false,FlowDirection=FlowDirection.LeftToRight,Padding=new Padding(0),Margin=new Padding(0),BackColor=Color.FromArgb(226,229,232)};
        optionsButton=new Button{Text="Opções ▾",AutoSize=true,Height=28,Visible=false,Margin=new Padding(2)};optionsButton.Click+=(s,e)=>{if(activeState!=null&&activeState.Grid!=null&&activeState.Grid.ContextMenuStrip!=null)activeState.Grid.ContextMenuStrip.Show(optionsButton,new Point(0,optionsButton.Height));};resultActions.Controls.Add(optionsButton);
        var batchExportMenu=new ContextMenuStrip();var batchInsertItem=new ToolStripMenuItem("Gerar INSERT de todos os SELECTs...");batchInsertItem.Click+=(s,e)=>GenerateAllQueriesBatchSql(true);var batchUpdateItem=new ToolStripMenuItem("Gerar UPDATE de todos os SELECTs...");batchUpdateItem.Click+=(s,e)=>GenerateAllQueriesBatchSql(false);batchExportMenu.Items.Add(batchInsertItem);batchExportMenu.Items.Add(batchUpdateItem);batchExportButton=new Button{Text="Exportar todos ▾",AutoSize=true,Height=28,Visible=false,Margin=new Padding(2)};batchExportButton.Click+=(s,e)=>{if(!queryRunning&&queryStates!=null&&queryStates.Count>1)batchExportMenu.Show(batchExportButton,new Point(0,batchExportButton.Height));};tips.SetToolTip(batchExportButton,"Gerar um único arquivo INSERT ou UPDATE com todas as consultas executadas juntas.");resultActions.Controls.Add(batchExportButton);
        editButton=new Button{Text="Editar grade",AutoSize=true,Height=28,Visible=false,Margin=new Padding(2)};editButton.Click+=(s,e)=>StartEditing();resultActions.Controls.Add(editButton);
        duplicateButton=new Button{Text="Duplicar",AutoSize=true,Height=28,Visible=false,Margin=new Padding(2)};duplicateButton.Click+=(s,e)=>DuplicateSelectedRecord();resultActions.Controls.Add(duplicateButton);
        deleteButton=new Button{Text="Deletar",AutoSize=true,Height=28,Visible=false,Margin=new Padding(2)};deleteButton.Click+=(s,e)=>DeleteSelectedRecord();resultActions.Controls.Add(deleteButton);
        saveButton=new Button{Text="Salvar",AutoSize=true,Height=28,Enabled=false,Visible=false,Margin=new Padding(2)};saveButton.Click+=(s,e)=>SaveEdits();resultActions.Controls.Add(saveButton);
        cancelButton=new Button{Text="Cancelar",AutoSize=true,Height=28,Enabled=false,Visible=false,Margin=new Padding(2)};cancelButton.Click+=(s,e)=>CancelEdits();resultActions.Controls.Add(cancelButton);
        resultHeader.Controls.Add(resultActions,2,0);resultHeader.SizeChanged+=(s,e)=>{details.Visible=resultHeader.ClientSize.Width>=520;};resultPane.Controls.Add(resultHeader,0,0);
        resultHost=new Panel{Dock=DockStyle.Fill,BackColor=Color.FromArgb(226,229,232)};dataTabs=new TabControl{Dock=DockStyle.Fill};var emptyPage=new TabPage("Resultado"){BackColor=Color.FromArgb(226,229,232)};emptyPage.Controls.Add(new Label{Text="Execute uma consulta para ver os registros.",Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleCenter,ForeColor=Color.Gray});dataTabs.TabPages.Add(emptyPage);dataTabs.Selecting+=(s,e)=>{if(activeState!=null&&activeState.Editing&&!Object.ReferenceEquals(e.TabPage.Tag,activeState)){e.Cancel=true;status.Text="Salve ou cancele as alterações antes de trocar de resultado.";status.ForeColor=Color.DarkOrange;}};dataTabs.SelectedIndexChanged+=(s,e)=>ActivateSelectedResult();stackedResults=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoScroll=true,Visible=false,Padding=new Padding(2),BackColor=Color.FromArgb(226,229,232)};stackedResults.ClientSizeChanged+=(s,e)=>LayoutStackedResults();resultHost.Controls.Add(dataTabs);resultHost.Controls.Add(stackedResults);resultPane.Controls.Add(resultHost,0,1);scriptProgressFooter=new Panel{Dock=DockStyle.Fill,Height=22,Visible=false,BackColor=Color.FromArgb(226,229,232)};var progressLayout=new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false,FlowDirection=FlowDirection.LeftToRight,Padding=new Padding(4,1,4,1),BackColor=Color.FromArgb(226,229,232)};scriptProgressLabel=new Label{Text="Executando script...",AutoSize=true,ForeColor=Color.DimGray,Font=new Font(Font.FontFamily,8.25f),Margin=new Padding(2,2,5,0)};scriptProgressBar=new ProgressBar{Width=150,Height=10,Style=ProgressBarStyle.Marquee,MarqueeAnimationSpeed=22,Margin=new Padding(2,3,0,0)};progressLayout.Controls.Add(scriptProgressLabel);progressLayout.Controls.Add(scriptProgressBar);scriptProgressFooter.Controls.Add(progressLayout);resultPane.Controls.Add(scriptProgressFooter,0,2);
        resultTabs=new TabControl();var dataPage=new TabPage("Dados");resultTabs.TabPages.Add(dataPage);var logPage=new TabPage("Detalhes da execução");outputBox=new TextBox{Dock=DockStyle.Fill,Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Both,WordWrap=false,Font=new Font("Consolas",9),BackColor=Color.FromArgb(239,241,243),ForeColor=Color.FromArgb(35,41,48)};logPage.Controls.Add(outputBox);resultTabs.TabPages.Add(logPage);resultTabs.TabPages.Add(new TabPage("Exportar"));
        dbBox.TextChanged+=(s,e)=>{passwordManuallyEdited=false;connectionUsesManuallyEnteredPassword=false;SetConnectionIndicator("●",Color.DarkGoldenrod,Color.LemonChiffon);};passBox.KeyDown+=(s,e)=>{if(e.KeyCode!=Keys.Tab&&e.KeyCode!=Keys.ShiftKey)passwordManuallyEdited=true;};passBox.TextChanged+=(s,e)=>SetConnectionIndicator("●",Color.DarkGoldenrod,Color.LemonChiffon);tips.SetToolTip(dbBox,"Caminho do banco Firebird. Clique com o botão direito para ver bancos salvos; duplo clique abre a pasta.");tips.SetToolTip(passBox,"Senha de acesso do usuário SYSDBA.");tips.SetToolTip(connectionIndicator,"Status da conexão: vermelho desconectado, verde conectado.");tips.SetToolTip(run,"Executa o texto selecionado; sem seleção, executa o script inteiro. Atalho F9.");tips.SetToolTip(cancelExecutionButton,"Interrompe a consulta ou script SQL em andamento.");tips.SetToolTip(details,"Abre a mensagem técnica da última execução.");tips.SetToolTip(sqlBox,"Digite SQL. Após FROM/JOIN são sugeridas tabelas; ao escrever campos são sugeridas colunas das tabelas informadas. Use Ctrl+Espaço para abrir sugestões.");tips.SetToolTip(browse,"Procurar banco");KeyPreview=true;KeyDown+=MainFormKeyDown;FormClosing+=(s,e)=>{if(sqlAssistTimer!=null){sqlAssistTimer.Stop();sqlAssistTimer.Dispose();sqlAssistTimer=null;}if(sqlSyntaxTimer!=null){sqlSyntaxTimer.Stop();sqlSyntaxTimer.Dispose();sqlSyntaxTimer=null;}SaveLastSession();};LoadLastSession();autoConnectFromPasswordFile=LoadPasswordFromFile();if(!String.IsNullOrWhiteSpace(startupDatabaseFile)){lastUsedDatabase=startupDatabaseFile;dbBox.Text=startupDatabaseFile;SetConnectionIndicator("● Desconectado",Color.DarkRed,Color.MistyRose);status.Text="Banco selecionado ao abrir o arquivo. Informe a senha do SYSDBA e clique em Conectar.";status.ForeColor=Color.DimGray;}if(!String.IsNullOrWhiteSpace(startupBackupFile))Shown+=(s,e)=>BeginInvoke((Action)delegate{HandleStartupBackup(startupBackupFile);if(!IsDisposed)CheckForUpdates();});else Shown+=(s,e)=>{CheckForUpdates();if(autoConnectFromPasswordFile&&!String.IsNullOrWhiteSpace(dbBox.Text.Trim()))BeginInvoke((Action)delegate{Connect();});};
    }
    string PasswordFilePath() { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"consultasqlpass.ini"); }
    bool LoadPasswordFromFile() { string file=PasswordFilePath();if(!File.Exists(file))return false;try{Dictionary<string,object> root=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(File.ReadAllText(file));object section;Dictionary<string,object> settings=root!=null&&root.TryGetValue("consultasql",out section)?section as Dictionary<string,object>:null;object value;if(settings==null||!settings.TryGetValue("pass",out value)||value==null){passBox.Clear();SetConnectionIndicator("● Desconectado",Color.DarkRed,Color.MistyRose);status.Text="O arquivo consultasqlpass.ini não contém um valor válido em consultasql.pass. Corrija o arquivo antes de conectar.";status.ForeColor=Color.DarkOrange;return false;}string password=Convert.ToString(value);if(String.IsNullOrEmpty(password)){passBox.Clear();SetConnectionIndicator("● Desconectado",Color.DarkRed,Color.MistyRose);status.Text="O campo consultasql.pass está vazio. Informe uma senha válida no arquivo antes de conectar.";status.ForeColor=Color.DarkOrange;return false;}passBox.Text=password;SetConnectionIndicator("● Desconectado",Color.DarkRed,Color.MistyRose);return true;}catch{passBox.Clear();SetConnectionIndicator("● Desconectado",Color.DarkRed,Color.MistyRose);status.Text="Não foi possível ler consultasqlpass.ini. Confira se o arquivo contém JSON válido.";status.ForeColor=Color.DarkOrange;return false;} }
    bool updateCheckStarted=false;
    async void CheckForUpdates() {
        if(updateCheckStarted||IsDisposed)return;updateCheckStarted=true;UpdateCandidate update=null;
        try { update=await Task.Run(delegate{return ConsultaSQLUpdater.CheckForUpdate();}); }
        catch(Exception ex) { ConsultaSQLUpdater.LastDiagnostic="Não foi possível verificar a atualização. Detalhe: "+ex.GetType().Name+": "+ex.Message; }
        if(IsDisposed)return;
        if(update==null)return;
        status.Text="Nova versão "+update.Tag+" encontrada. Atualizando e reiniciando o programa...";status.ForeColor=Color.DarkGreen;if(tips!=null)tips.SetToolTip(status,"O executável será baixado e o programa será reiniciado.");
        await Task.Delay(1500);if(IsDisposed)return;
        try { string[] command=Environment.GetCommandLineArgs();string[] restartArgs=new string[Math.Max(0,command.Length-1)];if(command.Length>1)Array.Copy(command,1,restartArgs,0,command.Length-1);ConsultaSQLUpdater.Start(update,Process.GetCurrentProcess().Id,restartArgs);SaveLastSession();Application.Exit(); }
        catch(Exception ex) { ShowExecutionError("A atualização foi encontrada, mas não foi possível reiniciar o programa.",ex.ToString(),"Feche o programa e tente novamente. Se ele estiver em uma pasta protegida, instale-o em uma pasta com permissão de gravação."); }
    }    string DatabaseListFile() { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"ConsultaSQL","bancos.txt"); }
    string LastSessionFile() { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"ConsultaSQL","ultima-sessao.json"); }
    string lastUsedDatabase="", lastExecutedSql="";
    void LoadLastSession() {
        try { string file=LastSessionFile();if(File.Exists(file)){var values=new JavaScriptSerializer().Deserialize<Dictionary<string,string>>(File.ReadAllText(file));if(values!=null){if(values.ContainsKey("database"))lastUsedDatabase=values["database"]??"";if(values.ContainsKey("sql"))lastExecutedSql=values["sql"]??"";}} }
        catch { lastUsedDatabase="";lastExecutedSql=""; }
        if(String.IsNullOrWhiteSpace(lastUsedDatabase)){LoadRecentDatabases();if(recentDatabases.Count>0)lastUsedDatabase=recentDatabases[0];}
        if(!String.IsNullOrWhiteSpace(lastUsedDatabase))dbBox.Text=lastUsedDatabase;
        if(!String.IsNullOrWhiteSpace(lastExecutedSql))sqlBox.Text=lastExecutedSql;
        SetConnectionIndicator("● Desconectado",Color.DarkRed,Color.MistyRose);
        status.Text=String.IsNullOrWhiteSpace(lastUsedDatabase)?"Para começar, selecione o arquivo do banco, informe a senha e clique em Conectar.":"Último banco selecionado. Informe a senha e clique em Conectar para continuar.";status.ForeColor=Color.DimGray;
    }
    void SaveLastSession() {
        try { if(String.IsNullOrWhiteSpace(lastUsedDatabase)&&String.IsNullOrWhiteSpace(lastExecutedSql))return;string file=LastSessionFile();Directory.CreateDirectory(Path.GetDirectoryName(file));var values=new Dictionary<string,string>();values["database"]=lastUsedDatabase??"";values["sql"]=lastExecutedSql??"";File.WriteAllText(file,new JavaScriptSerializer{MaxJsonLength=Int32.MaxValue}.Serialize(values),new UTF8Encoding(false)); }
        catch { }
    }    void LoadRecentDatabases() { recentDatabases.Clear();string f=DatabaseListFile();if(!File.Exists(f))return;foreach(string line in File.ReadAllLines(f))if(!String.IsNullOrWhiteSpace(line)&&!recentDatabases.Exists(delegate(string x){return String.Equals(x,line,StringComparison.OrdinalIgnoreCase);}))recentDatabases.Add(line); }
    void SaveRecentDatabase() { string path=dbBox.Text.Trim();if(path.Length==0)return;LoadRecentDatabases();recentDatabases.RemoveAll(delegate(string x){return String.Equals(x,path,StringComparison.OrdinalIgnoreCase);});recentDatabases.Insert(0,path);if(recentDatabases.Count>20)recentDatabases.RemoveRange(20,recentDatabases.Count-20);string f=DatabaseListFile();Directory.CreateDirectory(Path.GetDirectoryName(f));File.WriteAllLines(f,recentDatabases.ToArray()); }
    void AttachDatabaseHistory() { LoadRecentDatabases();var menu=new ContextMenuStrip();menu.Opening+=(s,e)=>{menu.Items.Clear();menu.Items.Add(new ToolStripMenuItem("Bancos usados recentemente"){Enabled=false});menu.Items.Add(new ToolStripSeparator());LoadRecentDatabases();if(recentDatabases.Count==0)menu.Items.Add(new ToolStripMenuItem("Nenhum banco salvo"){Enabled=false});foreach(string path in recentDatabases){var item=new ToolStripMenuItem(path);item.Click+=(a,b)=>dbBox.Text=path;menu.Items.Add(item);}menu.Items.Add(new ToolStripSeparator());var add=new ToolStripMenuItem("Salvar caminho atual na lista");add.Click+=(a,b)=>SaveRecentDatabase();menu.Items.Add(add);};dbBox.ContextMenuStrip=menu;dbBox.DoubleClick+=(s,e)=>{if(File.Exists(dbBox.Text.Trim()))Process.Start("explorer.exe","/select,\""+dbBox.Text.Trim()+"\"");}; }
    void ShowRecentDatabases() { LoadRecentDatabases();if(recentDatabases.Count==0){ChooseDatabase();return;}using(var f=new Form{Text="Selecionar banco recente",Width=600,Height=400,StartPosition=FormStartPosition.CenterParent}){var list=new ListBox{Dock=DockStyle.Fill,HorizontalScrollbar=true};foreach(string path in recentDatabases)list.Items.Add(path);var choose=new Button{Text="Selecionar banco",Dock=DockStyle.Bottom,Height=34};choose.Click+=(s,e)=>{if(list.SelectedItem!=null){dbBox.Text=Convert.ToString(list.SelectedItem);f.Close();}};list.DoubleClick+=(s,e)=>choose.PerformClick();f.Controls.Add(list);f.Controls.Add(choose);f.ShowDialog(this);} }
    void GenerateUpdateForSelectedRow(DataGridView g) { QueryResultState state=g==null?null:g.Tag as QueryResultState;if(g==null||g.CurrentRow==null||state==null||state.TableName.Length==0)return;if(!state.MetadataLoaded)LoadEditMetadata(state);if(state.PrimaryKey.Count==0){MessageBox.Show(this,"Para gerar um UPDATE seguro, o resultado precisa vir de uma tabela com chave primária ou índice único detectável.","Não é possível gerar UPDATE",MessageBoxButtons.OK,MessageBoxIcon.Information);return;}try{var columns=new List<DataGridViewColumn>();foreach(DataGridViewColumn c in g.Columns)if(IsScriptColumn(state,c))columns.Add(c);var rows=new List<DataGridViewRow>{g.CurrentRow};Dictionary<string,string> blobs=PrepareBlobExpressions(rows,columns,state);var sets=new List<string>();foreach(DataGridViewColumn c in columns)if(!state.PrimaryKey.Exists(delegate(string k){return String.Equals(k,c.Name,StringComparison.OrdinalIgnoreCase);})&&!IsCompanyScopeField(c.Name))sets.Add(SqlIdentifier(c.Name)+" = "+SqlScriptValue(g.CurrentRow.Cells[c.Index].Value,state,c.Name,blobs));var where=new List<string>();foreach(string k in state.PrimaryKey){object v=g.CurrentRow.Cells[k].Value;where.Add(SqlIdentifier(k)+(v==null||v==DBNull.Value?" IS NULL":" = "+SqlLiteralForColumn(v,state,k)));}AppendCompanyScopeConditions(where,g,g.CurrentRow,state);sqlBox.Text="UPDATE "+SqlIdentifier(state.TableName)+" SET "+String.Join(", ",sets.ToArray())+" WHERE "+String.Join(" AND ",where.ToArray())+";";sqlBox.Focus();}catch(Exception ex){MessageBox.Show(this,"Não foi possível gerar o UPDATE.\r\n\r\n"+ex.Message,"Falha ao gerar UPDATE",MessageBoxButtons.OK,MessageBoxIcon.Warning);} }
    bool IsCompanyScopeField(string name) { return String.Equals(name,"CODEMP",StringComparison.OrdinalIgnoreCase)||String.Equals(name,"EMPCOD",StringComparison.OrdinalIgnoreCase); }
    void AppendCompanyScopeConditions(List<string> where,DataGridView grid,DataGridViewRow row,QueryResultState state) {
        foreach(string field in new string[]{"CODEMP","EMPCOD"}){
            if(state.PrimaryKey.Exists(delegate(string key){return String.Equals(key,field,StringComparison.OrdinalIgnoreCase);}))continue;
            int index=-1;for(int i=0;i<grid.Columns.Count;i++)if(String.Equals(grid.Columns[i].Name,field,StringComparison.OrdinalIgnoreCase)){index=i;break;}
            if(index<0)continue;object value=row.Cells[index].Value;
            where.Add(SqlIdentifier(grid.Columns[index].Name)+(IsSqlNullValue(value)?" IS NULL":" = "+SqlLiteralForColumn(value,state,grid.Columns[index].Name)));
        }
    }    string AskText(string title,string prompt,string initial) {
        using(var f=new Form { Text=title, Width=440, Height=145, StartPosition=FormStartPosition.CenterParent, FormBorderStyle=FormBorderStyle.FixedDialog, MinimizeBox=false, MaximizeBox=false, ShowInTaskbar=false }) { var label=new Label { Text=prompt, AutoSize=true, Left=12, Top=12 };var box=new TextBox { Left=12, Top=38, Width=400, Text=initial??"" };var ok=new Button { Text="OK", DialogResult=DialogResult.OK, Left=250, Top=72, Width=75 };var cancel=new Button { Text="Cancelar", DialogResult=DialogResult.Cancel, Left=337, Top=72, Width=75 };f.Controls.AddRange(new Control[]{label,box,ok,cancel});f.AcceptButton=ok;f.CancelButton=cancel;return f.ShowDialog(this)==DialogResult.OK?box.Text:null; }
    }
    void ShowTableList() {
        if(!connectionValidated||tableNames.Count==0){MessageBox.Show(this,"Conecte-se ao banco para carregar e pesquisar as tabelas.","Lista de tabelas",MessageBoxButtons.OK,MessageBoxIcon.Information);return;}
        using(var f=new Form{Text="Pesquisar tabelas",Width=480,Height=570,MinimumSize=new Size(380,420),StartPosition=FormStartPosition.CenterParent}){
            var layout=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=4,Padding=new Padding(12)};layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));f.Controls.Add(layout);
            var searchPanel=new TableLayoutPanel{Dock=DockStyle.Top,ColumnCount=1,RowCount=2,AutoSize=true,Margin=new Padding(0,0,0,8)};searchPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));searchPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));searchPanel.Controls.Add(new Label{Text="Pesquisar tabela pelo nome",AutoSize=true,ForeColor=Color.FromArgb(55,63,71),Margin=new Padding(0,0,0,4)},0,0);var searchBox=new TextBox{Dock=DockStyle.Top,Margin=new Padding(0,0,0,4)};searchPanel.Controls.Add(searchBox,0,1);layout.Controls.Add(searchPanel,0,0);
            var list=new ListBox{Dock=DockStyle.Fill,IntegralHeight=false,Font=new Font("Segoe UI",10),HorizontalScrollbar=true};layout.Controls.Add(list,0,1);var countLabel=new Label{AutoSize=true,ForeColor=Color.DimGray,Margin=new Padding(0,6,0,4)};layout.Controls.Add(countLabel,0,2);
            var footer=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=2,AutoSize=true};var hint=new Label{Text="Duplo clique ou Enter consulta a tabela. Use Inserir no SQL para apenas adicionar o nome ao editor.",AutoSize=true,MaximumSize=new Size(440,0),ForeColor=Color.DimGray,Margin=new Padding(0,0,0,8)};footer.Controls.Add(hint,0,0);var buttons=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,FlowDirection=FlowDirection.RightToLeft,WrapContents=true};var close=new Button{Text="Fechar",DialogResult=DialogResult.Cancel,AutoSize=true,Margin=new Padding(4)};var insert=new Button{Text="Inserir no SQL",AutoSize=true,Margin=new Padding(4)};var query=new Button{Text="Consultar tabela",AutoSize=true,Margin=new Padding(4)};buttons.Controls.Add(close);buttons.Controls.Add(insert);buttons.Controls.Add(query);footer.Controls.Add(buttons,0,1);layout.Controls.Add(footer,0,3);f.CancelButton=close;f.AcceptButton=query;
            Action refresh=delegate{string filter=searchBox.Text.Trim(),selected=list.SelectedItem==null?"":Convert.ToString(list.SelectedItem);list.BeginUpdate();list.Items.Clear();foreach(string name in tableNames)if(filter.Length==0||name.IndexOf(filter,StringComparison.OrdinalIgnoreCase)>=0)list.Items.Add(name);list.EndUpdate();if(list.Items.Count>0){int previous=list.Items.IndexOf(selected);list.SelectedIndex=previous>=0?previous:0;}countLabel.Text=list.Items.Count.ToString("N0")+" de "+tableNames.Count.ToString("N0")+" tabela(s)"+(filter.Length>0?" encontradas":"");query.Enabled=list.Items.Count>0;insert.Enabled=list.Items.Count>0;};
            Func<string> selectedTable=delegate{return list.SelectedItem==null?"":Convert.ToString(list.SelectedItem);};
            Action consult=delegate{string name=selectedTable();if(name.Length==0)return;sqlBox.Text="SELECT * FROM "+SqlIdentifier(name)+";";f.Close();sqlBox.Focus();BeginInvoke((Action)delegate{RunSql();});};
            query.Click+=(s,e)=>consult();insert.Click+=(s,e)=>{string name=selectedTable();if(name.Length==0)return;sqlBox.SelectedText=SqlIdentifier(name);f.Close();sqlBox.Focus();};
            searchBox.TextChanged+=(s,e)=>refresh();searchBox.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;consult();}else if(e.KeyCode==Keys.Down&&list.Items.Count>0){list.Focus();list.SelectedIndex=Math.Max(0,list.SelectedIndex);}};
            list.DoubleClick+=(s,e)=>consult();list.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;consult();}else if(e.KeyCode==Keys.Escape){f.Close();}};refresh();f.Shown+=(s,e)=>{searchBox.Focus();searchBox.SelectAll();};f.ShowDialog(this);
        }
    }
    void ShowDatabaseNameSearch() {
        if(!Ready())return;
        using(var f=new Form{Text="Pesquisar tabelas e campos",Width=760,Height=520,MinimumSize=new Size(620,380),StartPosition=FormStartPosition.CenterParent}){
            var layout=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=3,Padding=new Padding(10)};layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));f.Controls.Add(layout);
            var top=new TableLayoutPanel{Dock=DockStyle.Top,ColumnCount=3,RowCount=2,AutoSize=true};top.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));top.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));top.Controls.Add(new Label{Text="Nome da tabela ou campo",AutoSize=true,Anchor=AnchorStyles.Left,Margin=new Padding(3,8,8,3)},0,0);var searchBox=new TextBox{Dock=DockStyle.Fill,Margin=new Padding(2,3,8,3)};top.Controls.Add(searchBox,1,0);var searchButton=new Button{Text="Pesquisar",AutoSize=true,Margin=new Padding(2)};top.Controls.Add(searchButton,2,0);var hint=new Label{Text="Digite parte do nome. A busca encontra tabelas, views e informa em qual tabela cada campo aparece.",AutoSize=true,ForeColor=Color.DimGray,Margin=new Padding(3,5,3,8)};top.Controls.Add(hint,0,1);top.SetColumnSpan(hint,3);layout.Controls.Add(top,0,0);
            var results=new DataGridView{Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,AutoGenerateColumns=true,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,SelectionMode=DataGridViewSelectionMode.CellSelect,MultiSelect=false,ClipboardCopyMode=DataGridViewClipboardCopyMode.EnableWithoutHeaderText,BackgroundColor=Color.FromArgb(236,238,240),GridColor=Color.FromArgb(201,206,211),EnableHeadersVisualStyles=false,ColumnHeadersDefaultCellStyle=new DataGridViewCellStyle{BackColor=Color.FromArgb(207,211,215),ForeColor=Color.FromArgb(35,41,48)},AlternatingRowsDefaultCellStyle=new DataGridViewCellStyle{BackColor=Color.FromArgb(220,224,228)}};results.KeyDown+=(s,e)=>{if(e.Control&&e.KeyCode==Keys.C&&results.CurrentCell!=null){object value=results.CurrentCell.Value;if(value!=null&&value!=DBNull.Value){string copied=Convert.ToString(value);try{Clipboard.SetText(copied);hint.Text=(String.Equals(results.Columns[results.CurrentCell.ColumnIndex].Name,"TABELA",StringComparison.OrdinalIgnoreCase)?"Tabela copiada: ":String.Equals(results.Columns[results.CurrentCell.ColumnIndex].Name,"CAMPO",StringComparison.OrdinalIgnoreCase)?"Campo copiado: ":"Texto copiado: ")+copied;}catch{}}e.Handled=true;e.SuppressKeyPress=true;}};layout.Controls.Add(results,0,1);
            var bottom=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,FlowDirection=FlowDirection.RightToLeft,Padding=new Padding(0,8,0,0)};var close=new Button{Text="Fechar",DialogResult=DialogResult.Cancel,AutoSize=true};var insert=new Button{Text="Inserir referência no SQL",AutoSize=true,Enabled=false};var copy=new Button{Text="Copiar referência",AutoSize=true,Enabled=false};bottom.Controls.Add(close);bottom.Controls.Add(insert);bottom.Controls.Add(copy);layout.Controls.Add(bottom,0,2);f.CancelButton=close;
            Func<string> selectedReference=delegate{if(results.CurrentRow==null||!results.Columns.Contains("TABELA"))return "";string relation=Convert.ToString(results.CurrentRow.Cells["TABELA"].Value);string field=results.Columns.Contains("CAMPO")?Convert.ToString(results.CurrentRow.Cells["CAMPO"].Value):"";return SqlIdentifier(relation)+(String.IsNullOrWhiteSpace(field)?"":"."+SqlIdentifier(field));};results.SelectionChanged+=(s,e)=>{bool selected=results.CurrentRow!=null;insert.Enabled=selected;copy.Enabled=selected;};insert.Click+=(s,e)=>{string reference=selectedReference();if(reference.Length==0)return;sqlBox.SelectedText=reference;sqlBox.Focus();};copy.Click+=(s,e)=>{string reference=selectedReference();if(reference.Length>0)try{Clipboard.SetText(reference);hint.Text="Referência copiada: "+reference;}catch{}};results.CellDoubleClick+=(s,e)=>{if(e.RowIndex<0||e.ColumnIndex<0)return;results.CurrentCell=results.Rows[e.RowIndex].Cells[e.ColumnIndex];ShowCellTextSelection(results);hint.Text="Texto da célula selecionado. Use Ctrl+C para copiar ou Esc para fechar a seleção.";};searchButton.Click+=(s,e)=>SearchDatabaseNames(searchBox,results,hint,searchButton);searchBox.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;SearchDatabaseNames(searchBox,results,hint,searchButton);}};f.Shown+=(s,e)=>searchBox.Focus();f.ShowDialog(this);
        }
    }
    async void SearchDatabaseNames(TextBox searchBox,DataGridView results,Label hint,Button searchButton) {
        if(searchBox==null||results==null||hint==null||searchButton==null)return;string term=searchBox.Text.Trim();if(term.Length==0){hint.Text="Digite parte do nome da tabela ou do campo para pesquisar.";searchBox.Focus();return;}string escaped=term.Replace("'","''");string sql="SELECT CAST(CASE WHEN R.RDB$VIEW_BLR IS NULL THEN 'Tabela' ELSE 'View' END AS VARCHAR(10)) AS TIPO, TRIM(R.RDB$RELATION_NAME) AS TABELA, CAST('' AS VARCHAR(63)) AS CAMPO FROM RDB$RELATIONS R WHERE COALESCE(R.RDB$SYSTEM_FLAG,0)=0 AND R.RDB$RELATION_NAME CONTAINING '"+escaped+"' UNION ALL SELECT CAST('Campo' AS VARCHAR(10)) AS TIPO, TRIM(R.RDB$RELATION_NAME) AS TABELA, TRIM(RF.RDB$FIELD_NAME) AS CAMPO FROM RDB$RELATIONS R JOIN RDB$RELATION_FIELDS RF ON RF.RDB$RELATION_NAME=R.RDB$RELATION_NAME WHERE COALESCE(R.RDB$SYSTEM_FLAG,0)=0 AND RF.RDB$FIELD_NAME CONTAINING '"+escaped+"' ORDER BY 2, 1, 3;";string executable=IsqlPath();if(executable==null){hint.Text="Não foi localizado o isql.exe do Firebird.";return;}string database=dbBox.Text.Trim(),password=passBox.Text;searchButton.Enabled=false;hint.Text="Pesquisando no catálogo do banco...";
        try{Tuple<DataTable,string> found=await Task.Run(delegate{string diagnostic;DataTable data=RunSelectIsql(sql,executable,database,password,out diagnostic);return Tuple.Create(data,diagnostic);});if(results.IsDisposed)return;if(HasSqlError(found.Item2)){hint.Text="A pesquisa não foi concluída. Consulte Detalhes da execução para ver a mensagem do Firebird.";outputBox.Text=found.Item2;return;}results.DataSource=found.Item1;if(results.Columns.Contains("TIPO")){results.Columns["TIPO"].HeaderText="Tipo";results.Columns["TIPO"].FillWeight=22;}if(results.Columns.Contains("TABELA")){results.Columns["TABELA"].HeaderText="Tabela / view";results.Columns["TABELA"].FillWeight=40;}if(results.Columns.Contains("CAMPO")){results.Columns["CAMPO"].HeaderText="Campo";results.Columns["CAMPO"].FillWeight=38;}hint.Text=found.Item1.Rows.Count==0?"Nenhuma tabela ou campo corresponde a esse nome.":Quantity(found.Item1.Rows.Count,"resultado encontrado","resultados encontrados")+". Selecione uma linha para copiar ou inserir a referência no SQL.";}catch(Exception ex){if(!results.IsDisposed)hint.Text="Não foi possível pesquisar no banco: "+ex.Message;}finally{if(!searchButton.IsDisposed)searchButton.Enabled=true;}
    }
    List<string> ReadObjectNames(string sql) {
        string raw=RunIsql(sql);if(HasSqlError(raw))throw new Exception(raw);var names=new List<string>();
        foreach(var row in ParseListRows(raw))if(row.ContainsKey("OBJECT_NAME")){string name=row["OBJECT_NAME"].Trim();if(name.Length>0)names.Add(name);}
        return names;
    }
    void ShowDatabaseObjects() {
        if(!Ready())return;
        try {
            List<string> views=ReadObjectNames("SELECT TRIM(RDB$RELATION_NAME) AS OBJECT_NAME FROM RDB$RELATIONS WHERE RDB$VIEW_SOURCE IS NOT NULL AND COALESCE(RDB$SYSTEM_FLAG,0)=0 ORDER BY RDB$RELATION_NAME;");
            List<string> procedures=ReadObjectNames("SELECT TRIM(RDB$PROCEDURE_NAME) AS OBJECT_NAME FROM RDB$PROCEDURES WHERE COALESCE(RDB$SYSTEM_FLAG,0)=0 ORDER BY RDB$PROCEDURE_NAME;");
            List<string> generators=ReadObjectNames("SELECT TRIM(RDB$GENERATOR_NAME) AS OBJECT_NAME FROM RDB$GENERATORS WHERE COALESCE(RDB$SYSTEM_FLAG,0)=0 ORDER BY RDB$GENERATOR_NAME;");
            using(var form=new DatabaseObjectsForm(views,procedures,generators,LoadDatabaseObjectDetails,SaveDatabaseObject,DebugProcedure))form.ShowDialog(this);
        } catch(Exception ex){ShowExecutionError("Não foi possível listar os objetos do banco",ex.ToString(),"Confira o acesso ao banco e tente novamente.");}
    }
    string LoadDatabaseObjectDetails(int objectType,string name) {
        if(objectType==2){string raw=RunIsql("SELECT GEN_ID("+SqlIdentifier(name)+", 0) AS VALOR_ATUAL FROM RDB$DATABASE;");if(HasSqlError(raw))throw new Exception(raw);foreach(var row in ParseListRows(raw))if(row.ContainsKey("VALOR_ATUAL"))return row["VALOR_ATUAL"].Trim();throw new Exception("O Firebird não retornou o valor atual do generator."+Environment.NewLine+raw);}
        string command=objectType==0?"SHOW VIEW ":"SHOW PROCEDURE ";string definition=RunIsql(command+SqlIdentifier(name)+";");if(HasSqlError(definition))throw new Exception(definition);return definition.Trim();
    }
    sealed class ProcedureParameterInfo {
        public string Name;
        public int Type;
        public int FieldType;
        public int FieldSubType;
        public int FieldScale;
        public string TypeName { get { return FirebirdTypeName(FieldType,FieldSubType,FieldScale); } }
    }
    static string FirebirdTypeName(int type,int subType,int scale) {
        switch(type){case 7:return "SMALLINT";case 8:return "INTEGER";case 9:return "QUAD";case 10:return "FLOAT";case 11:return "D_FLOAT";case 12:return "DATE";case 13:return "TIME";case 14:return "CHAR";case 16:return subType==1?"NUMERIC (scale "+Math.Abs(scale)+")":subType==2?"DECIMAL (scale "+Math.Abs(scale)+")":"BIGINT";case 23:return "BOOLEAN";case 27:return "DOUBLE";case 35:return "TIMESTAMP";case 37:return "VARCHAR";case 261:return "BLOB";default:return "Firebird type "+type.ToString();}
    }
    string ProcedureParameterLiteral(string value,ProcedureParameterInfo parameter) {
        if(String.IsNullOrWhiteSpace(value))return "NULL";
        string trimmed=value.Trim();
        if(parameter.FieldType==14||parameter.FieldType==37||parameter.FieldType==261||parameter.FieldType==12||parameter.FieldType==13||parameter.FieldType==35)return "'"+trimmed.Replace("'","''")+"'";
        if(parameter.FieldType==23){if(String.Equals(trimmed,"TRUE",StringComparison.OrdinalIgnoreCase)||trimmed=="1")return "TRUE";if(String.Equals(trimmed,"FALSE",StringComparison.OrdinalIgnoreCase)||trimmed=="0")return "FALSE";throw new FormatException("O parâmetro "+parameter.Name+" aceita TRUE ou FALSE.");}
        if(parameter.FieldType==7||parameter.FieldType==8||parameter.FieldType==9||parameter.FieldType==10||parameter.FieldType==11||parameter.FieldType==16||parameter.FieldType==27){decimal number;if(!Decimal.TryParse(trimmed.Replace(',','.'),System.Globalization.NumberStyles.Number,System.Globalization.CultureInfo.InvariantCulture,out number))throw new FormatException("Informe um número válido para o parâmetro "+parameter.Name+".");return number.ToString(System.Globalization.CultureInfo.InvariantCulture);}
        return "'"+trimmed.Replace("'","''")+"'";
    }
    async void DebugProcedure(string name) {
        if(!Ready())return;
        string escaped=name.Replace("'","''");string parameterSql="SELECT TRIM(P.RDB$PARAMETER_NAME) AS PARAMETER_NAME, P.RDB$PARAMETER_TYPE AS PARAMETER_TYPE, COALESCE(F.RDB$FIELD_TYPE,0) AS FIELD_TYPE, COALESCE(F.RDB$FIELD_SUB_TYPE,0) AS FIELD_SUB_TYPE, COALESCE(F.RDB$FIELD_SCALE,0) AS FIELD_SCALE FROM RDB$PROCEDURE_PARAMETERS P LEFT JOIN RDB$FIELDS F ON F.RDB$FIELD_NAME=P.RDB$FIELD_SOURCE WHERE P.RDB$PROCEDURE_NAME='"+escaped+"' ORDER BY P.RDB$PARAMETER_TYPE, P.RDB$PARAMETER_NUMBER;";
        DataTable metadata;string metadataDiagnostic="";string executable=IsqlPath();if(String.IsNullOrWhiteSpace(executable)){MessageBox.Show(this,"Não localizei o isql.exe do Firebird. Confira a instalação e tente novamente.","Depuração de procedure",MessageBoxButtons.OK,MessageBoxIcon.Warning);return;}
        try{metadata=await Task.Run(delegate{return RunSelectIsql(parameterSql,executable,dbBox.Text.Trim(),passBox.Text,out metadataDiagnostic);});}catch(Exception ex){ShowExecutionError("Não foi possível ler os parâmetros da procedure",ex.ToString(),"Confira a conexão e tente novamente.");return;}
        if(HasSqlError(metadataDiagnostic)){ShowExecutionError("Não foi possível ler os parâmetros da procedure",metadataDiagnostic,"Confira a conexão e a definição da procedure.");return;}
        var inputs=new List<ProcedureParameterInfo>();if(metadata.Columns.Contains("PARAMETER_NAME"))foreach(DataRow row in metadata.Rows){int direction=0,type=0,subtype=0,scale=0;Int32.TryParse(Convert.ToString(row["PARAMETER_TYPE"]),out direction);if(direction!=0)continue;Int32.TryParse(Convert.ToString(row["FIELD_TYPE"]),out type);Int32.TryParse(Convert.ToString(row["FIELD_SUB_TYPE"]),out subtype);Int32.TryParse(Convert.ToString(row["FIELD_SCALE"]),out scale);inputs.Add(new ProcedureParameterInfo{Name=Convert.ToString(row["PARAMETER_NAME"]).Trim(),Type=direction,FieldType=type,FieldSubType=subtype,FieldScale=scale});}
        string definition;try{definition=LoadDatabaseObjectDetails(1,name);}catch(Exception ex){ShowExecutionError("Não foi possível carregar a definição da procedure",ex.ToString(),"Confira a conexão e tente novamente.");return;}bool selectable=Regex.IsMatch(definition??"",@"\bSUSPEND\b",RegexOptions.IgnoreCase);
        using(var form=new Form{Text="Testar procedure: "+name,Width=1000,Height=760,MinimumSize=new Size(820,620),StartPosition=FormStartPosition.CenterParent,Icon=Icon,BackColor=Color.FromArgb(242,244,246)}){
            var root=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=3,Padding=new Padding(10),BackColor=Color.FromArgb(242,244,246)};root.RowStyles.Add(new RowStyle(SizeType.AutoSize));root.RowStyles.Add(new RowStyle(SizeType.Percent,100));root.RowStyles.Add(new RowStyle(SizeType.AutoSize));form.Controls.Add(root);
            var heading=new TableLayoutPanel{Dock=DockStyle.Top,ColumnCount=1,RowCount=2,AutoSize=true,Padding=new Padding(4,2,4,8)};heading.RowStyles.Add(new RowStyle(SizeType.AutoSize));heading.RowStyles.Add(new RowStyle(SizeType.AutoSize));heading.Controls.Add(new Label{Text="Teste de procedure",AutoSize=true,Font=new Font("Segoe UI",13,FontStyle.Bold),ForeColor=Color.FromArgb(35,55,75),Margin=new Padding(0,0,0,3)},0,0);heading.Controls.Add(new Label{Text="Procedure: "+name+"    |    Tipo: "+(selectable?"retorna linhas":"executável"),AutoSize=true,ForeColor=Color.FromArgb(80,91,102),Margin=new Padding(0)},0,1);root.Controls.Add(heading,0,0);
            var split=new SplitContainer{Dock=DockStyle.Fill,Orientation=Orientation.Horizontal,FixedPanel=FixedPanel.Panel1,BackColor=Color.FromArgb(242,244,246),Panel1MinSize=0,Panel2MinSize=0};root.Controls.Add(split,0,1);form.Shown+=(s,e)=>{int panelOneMinimum=220,panelTwoMinimum=180;int available=Math.Max(panelOneMinimum+panelTwoMinimum,split.Height-split.SplitterWidth);split.Panel1MinSize=panelOneMinimum;split.Panel2MinSize=panelTwoMinimum;split.SplitterDistance=Math.Max(panelOneMinimum,Math.Min(340,available-panelTwoMinimum));};
            var top=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=4,Padding=new Padding(0,2,0,6)};top.RowStyles.Add(new RowStyle(SizeType.AutoSize));top.RowStyles.Add(new RowStyle(SizeType.Percent,58));top.RowStyles.Add(new RowStyle(SizeType.AutoSize));top.RowStyles.Add(new RowStyle(SizeType.Percent,42));split.Panel1.Controls.Add(top);
            var paramTitle=new Label{Text=inputs.Count==0?"Parâmetros de entrada: nenhum":"Parâmetros de entrada",AutoSize=true,Font=new Font("Segoe UI",9,FontStyle.Bold),ForeColor=Color.FromArgb(45,58,70),Padding=new Padding(2,2,2,5)};top.Controls.Add(paramTitle,0,0);
            var gridParams=new DataGridView{Dock=DockStyle.Fill,AllowUserToAddRows=false,AllowUserToDeleteRows=false,AutoGenerateColumns=false,RowHeadersVisible=false,BackgroundColor=Color.White,GridColor=Color.FromArgb(213,218,223),EnableHeadersVisualStyles=false,ColumnHeadersHeight=30,RowTemplate={Height=30},ColumnHeadersDefaultCellStyle=new DataGridViewCellStyle{BackColor=Color.FromArgb(224,229,234),ForeColor=Color.FromArgb(35,41,48),Font=new Font("Segoe UI",9,FontStyle.Bold)},AlternatingRowsDefaultCellStyle=new DataGridViewCellStyle{BackColor=Color.FromArgb(247,248,249)},DefaultCellStyle=new DataGridViewCellStyle{Font=new Font("Segoe UI",9),SelectionBackColor=Color.FromArgb(205,226,243),SelectionForeColor=Color.FromArgb(25,45,60)},AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,SelectionMode=DataGridViewSelectionMode.CellSelect};gridParams.Columns.Add(new DataGridViewTextBoxColumn{Name="PARAM",HeaderText="Parâmetro",ReadOnly=true,FillWeight=34});gridParams.Columns.Add(new DataGridViewTextBoxColumn{Name="TYPE",HeaderText="Tipo",ReadOnly=true,FillWeight=24});gridParams.Columns.Add(new DataGridViewTextBoxColumn{Name="VALUE",HeaderText="Valor",FillWeight=42});foreach(ProcedureParameterInfo item in inputs)gridParams.Rows.Add(item.Name,item.TypeName,"");top.Controls.Add(gridParams,0,1);
            var paramNote=new Label{Text=inputs.Count==0?"A procedure não declara parâmetros de entrada.":"Preencha os valores. Campo vazio será enviado como NULL.",AutoSize=true,ForeColor=Color.FromArgb(92,101,110),Padding=new Padding(2,5,2,5)};top.Controls.Add(paramNote,0,2);
            var sqlGroup=new GroupBox{Text="SQL preparado",Dock=DockStyle.Fill,Font=new Font("Segoe UI",9,FontStyle.Bold),ForeColor=Color.FromArgb(45,58,70),Padding=new Padding(8)};var preview=new TextBox{Dock=DockStyle.Fill,Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Both,WordWrap=false,Font=new Font("Consolas",9),BackColor=Color.White,ForeColor=Color.FromArgb(35,41,48),BorderStyle=BorderStyle.FixedSingle};sqlGroup.Controls.Add(preview);top.Controls.Add(sqlGroup,0,3);
            var resultTabs=new TabControl{Dock=DockStyle.Fill};var dataPage=new TabPage("Linhas retornadas");var detailsPage=new TabPage("Detalhes da execução");var results=new DataGridView{Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,AutoGenerateColumns=true,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.DisplayedCells,BackgroundColor=Color.White,GridColor=Color.FromArgb(213,218,223),EnableHeadersVisualStyles=false,ColumnHeadersDefaultCellStyle=new DataGridViewCellStyle{BackColor=Color.FromArgb(224,229,234),ForeColor=Color.FromArgb(35,41,48)}};var details=new TextBox{Dock=DockStyle.Fill,Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Both,WordWrap=false,Font=new Font("Consolas",9),BackColor=Color.White,Text="Execute a procedure para ver o retorno do Firebird e os detalhes técnicos."};dataPage.Controls.Add(results);detailsPage.Controls.Add(details);resultTabs.TabPages.Add(dataPage);resultTabs.TabPages.Add(detailsPage);split.Panel2.Controls.Add(resultTabs);
            var footer=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1,Padding=new Padding(2,9,2,0),AutoSize=true};footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));var busy=new Label{Text="Pronto para executar.",AutoSize=true,Anchor=AnchorStyles.Left,ForeColor=Color.FromArgb(80,91,102),Padding=new Padding(2,8,2,2)};footer.Controls.Add(busy,0,0);var buttons=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,FlowDirection=FlowDirection.RightToLeft,WrapContents=false};var close=new Button{Text="Fechar",DialogResult=DialogResult.Cancel,Width=96,Height=34,Margin=new Padding(5,0,0,0)};var run=new Button{Text="Executar",Width=150,Height=34,Margin=new Padding(5,0,0,0),BackColor=Color.FromArgb(36,105,153),ForeColor=Color.White,FlatStyle=FlatStyle.Flat,UseVisualStyleBackColor=false};run.FlatAppearance.BorderSize=0;buttons.Controls.Add(close);buttons.Controls.Add(run);footer.Controls.Add(buttons,1,0);root.Controls.Add(footer,0,2);form.CancelButton=close;form.AcceptButton=run;
            Func<string> buildSql=delegate{var args=new List<string>();for(int i=0;i<inputs.Count;i++)args.Add(ProcedureParameterLiteral(Convert.ToString(gridParams.Rows[i].Cells["VALUE"].Value),inputs[i]));string call=SqlIdentifier(name)+(args.Count>0?" ("+String.Join(", ",args.ToArray())+")":"");return selectable?"SELECT * FROM "+call+";":"EXECUTE PROCEDURE "+call+";";};
            Action refreshPreview=delegate{try{preview.Text=buildSql();preview.ForeColor=Color.FromArgb(35,41,48);}catch(Exception ex){preview.Text=ex.Message;preview.ForeColor=Color.DarkRed;}};gridParams.CellValueChanged+=(s,e)=>refreshPreview();gridParams.CellEndEdit+=(s,e)=>refreshPreview();refreshPreview();
            run.Click+=async (s,e)=>{try{gridParams.EndEdit();string call=buildSql();preview.Text=call;if(MessageBox.Show(form,"Executar esta procedure no banco atual?\r\n\r\nA rotina pode gravar, alterar ou excluir dados.","Confirmar execução",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;run.Enabled=false;busy.Text="Executando no banco...";busy.ForeColor=Color.DarkOrange;details.Text="SQL enviado:\r\n"+call+"\r\n\r\nAguardando resposta do Firebird...";resultTabs.SelectedTab=detailsPage;string database=dbBox.Text.Trim(),password=passBox.Text;Tuple<DataTable,string> outcome=await Task.Run(delegate{if(selectable){string diagnostic;DataTable data=RunSelectIsql(call,executable,database,password,out diagnostic);return Tuple.Create(data,diagnostic);}return Tuple.Create(new DataTable(),RunIsql(call,database,password));});results.DataSource=outcome.Item1;details.Text="SQL enviado:\r\n"+call+"\r\n\r\nResposta do Firebird:\r\n"+(outcome.Item2??"");if(HasSqlError(outcome.Item2)){busy.Text="A execução terminou com erro. Veja os detalhes.";busy.ForeColor=Color.DarkRed;resultTabs.SelectedTab=detailsPage;}else if(selectable){busy.Text="Concluído: "+outcome.Item1.Rows.Count.ToString("N0")+" registro(s) retornados.";busy.ForeColor=Color.DarkGreen;resultTabs.SelectedTab=dataPage;}else{busy.Text="Procedure executada. Consulte os detalhes do retorno.";busy.ForeColor=Color.DarkGreen;resultTabs.SelectedTab=detailsPage;}}catch(Exception ex){details.Text="Não foi possível preparar ou executar a procedure.\r\n\r\n"+ex;busy.Text="Falha na execução.";busy.ForeColor=Color.DarkRed;resultTabs.SelectedTab=detailsPage;}finally{run.Enabled=true;}};
            form.ShowDialog(this);
        }
    }
    string SaveDatabaseObject(int objectType,string name,string editedText) {
        string sql;
        if(objectType==2){long value;if(!Int64.TryParse((editedText??"").Trim(),out value))return "Informe um valor inteiro válido para o generator.";sql="SET GENERATOR "+SqlIdentifier(name)+" TO "+value.ToString(System.Globalization.CultureInfo.InvariantCulture)+";";}
        else {
            sql=Regex.Replace(editedText??"",@"^\s*CREATE\s+(VIEW|PROCEDURE)\b","CREATE OR ALTER $1",RegexOptions.IgnoreCase);
            string expected=objectType==0?"VIEW":"PROCEDURE";Match declared=Regex.Match(sql,@"^\s*CREATE\s+(?:OR\s+ALTER\s+)?"+expected+@"\s+(?:""(?<quoted>(?:""""|[^""])+)""|(?<plain>[A-Za-z][A-Za-z0-9_$]*))",RegexOptions.IgnoreCase);
            if(!declared.Success)return "A definição precisa começar com CREATE VIEW/PROCEDURE ou CREATE OR ALTER VIEW/PROCEDURE.";
            string declaredName=declared.Groups["quoted"].Success?declared.Groups["quoted"].Value.Replace("\"\"","\""):declared.Groups["plain"].Value;
            if(!String.Equals(declaredName,name,StringComparison.OrdinalIgnoreCase))return "A definição deve continuar sendo do objeto selecionado: "+name+".";
            if(!sql.TrimEnd().EndsWith(";",StringComparison.Ordinal))sql=sql.TrimEnd()+";";
        }
        displayFieldSchemaCache.Clear();string output=RunIsql(sql);if(HasSqlError(output))return output;return null;
    }    void ShowAbout() { MessageBox.Show(this,"Consulta SQL Firebird\r\nVersão "+Program.VersionDisplay+"\r\n\r\nDesenvolvido por Thiago Endrigo.\r\nendrigo.araujosa@gmail.com\r\n\r\nAplicativo para consultar e analisar dados em bancos Firebird, executar scripts SQL e facilitar a manutenção de registros.","Sobre o aplicativo",MessageBoxButtons.OK,MessageBoxIcon.Information); }
    void ShowShortcuts() { MessageBox.Show(this,"ATALHOS DO EDITOR SQL\r\nF1 — Listar tabelas\r\nF3 — Localizar\r\nF4 / F8 — Próxima ocorrência\r\nF5 — Alternar maiúsculas e minúsculas\r\nF6 — Editar a grade\r\nF9 ou Ctrl+Enter — Executar SQL\r\nCtrl+Alt+F — Formatar SQL\r\nCtrl+Alt+L — Formatar seleção\r\nCtrl+Alt+R — Substituir texto\r\nCtrl+D — Duplicar linha\r\nCtrl+Z — SQL anterior do histórico da sessão\r\nCtrl+Shift+Z — SQL seguinte no histórico\r\nCtrl+Setas — Mover linha\r\n\r\nNO EDITOR SQL\r\nBotão direito — Executar SQL ou abrir e executar um arquivo\r\n\r\nNA GRADE\r\nF11 — Pesquisar resultados (todos os campos ou por campo)\r\nEnter — Confirmar valor editado\r\nBotão direito — Copiar, gerar INSERT/UPDATE e filtrar\r\n\r\nUse Consulta > Histórico SQL desta sessão para localizar e reutilizar comandos executados.\r\nUse Arquivo para abrir, salvar ou executar scripts SQL/TXT.","Atalhos e ajuda",MessageBoxButtons.OK,MessageBoxIcon.Information); }
    void ShowDatabaseInfo() { if(!Ready())return;try{string raw=RunIsql("SELECT CURRENT_USER AS USUARIO, CURRENT_TIMESTAMP AS DATA_HORA FROM RDB$DATABASE;");if(HasSqlError(raw)){ShowExecutionError("Não foi possível consultar o banco",raw,"Confira o caminho, a senha e a conexão com o banco.");return;}string size=File.Exists(dbBox.Text)?(new FileInfo(dbBox.Text).Length/1024/1024).ToString()+" MB":"Não disponível";MessageBox.Show(this,"Arquivo do banco: "+dbBox.Text+"\r\nUsuário conectado: SYSDBA\r\nTamanho do arquivo: "+size+"\r\n\r\n"+raw,"Informações do banco",MessageBoxButtons.OK,MessageBoxIcon.Information);}catch(Exception ex){ShowExecutionError("Não foi possível consultar o banco",ex.ToString(),"Confira o caminho, a senha e a conexão com o banco.");} }
    void AttachSqlEditorContextMenu() {
        var menu=new ContextMenuStrip();var undo=new ToolStripMenuItem("Desfazer");undo.Click+=(s,e)=>{if(sqlBox.CanUndo)sqlBox.Undo();};menu.Items.Add(undo);menu.Items.Add(new ToolStripSeparator());
        var cut=new ToolStripMenuItem("Recortar");cut.Click+=(s,e)=>sqlBox.Cut();menu.Items.Add(cut);var copy=new ToolStripMenuItem("Copiar");copy.Click+=(s,e)=>sqlBox.Copy();menu.Items.Add(copy);var paste=new ToolStripMenuItem("Colar");paste.Click+=(s,e)=>sqlBox.Paste();menu.Items.Add(paste);var selectAll=new ToolStripMenuItem("Selecionar tudo");selectAll.Click+=(s,e)=>sqlBox.SelectAll();menu.Items.Add(selectAll);menu.Items.Add(new ToolStripSeparator());var listTables=new ToolStripMenuItem("Pesquisar / listar tabelas...");listTables.ShortcutKeyDisplayString="F1";listTables.Click+=(s,e)=>ShowTableList();menu.Items.Add(listTables);menu.Items.Add(new ToolStripSeparator());
        var runEditor=new ToolStripMenuItem("Executar SQL do editor (F9)");runEditor.Click+=(s,e)=>RunSql();menu.Items.Add(runEditor);var runFile=new ToolStripMenuItem("Executar arquivo SQL ou TXT...");runFile.Click+=(s,e)=>RunSqlFile();menu.Items.Add(runFile);menu.Items.Add(new ToolStripSeparator());var history=new ToolStripMenuItem("Histórico SQL desta sessão...");history.Click+=(s,e)=>ShowSqlHistory();menu.Items.Add(history);var saved=new ToolStripMenuItem("Consultas salvas deste banco...");saved.Click+=(s,e)=>ShowSavedSqlQueries();menu.Items.Add(saved);var saveCurrent=new ToolStripMenuItem("Salvar SQL atual com nome...");saveCurrent.Click+=(s,e)=>SaveCurrentSqlAsSaved();menu.Items.Add(saveCurrent);menu.Items.Add(new ToolStripSeparator());var editorLarger=new ToolStripMenuItem("Aumentar área do editor SQL");editorLarger.ShortcutKeyDisplayString="Ctrl+Alt+Seta para cima";editorLarger.Click+=(s,e)=>ResizeSqlEditor(-60);menu.Items.Add(editorLarger);var editorSmaller=new ToolStripMenuItem("Diminuir área do editor SQL");editorSmaller.ShortcutKeyDisplayString="Ctrl+Alt+Seta para baixo";editorSmaller.Click+=(s,e)=>ResizeSqlEditor(60);menu.Items.Add(editorSmaller);
        menu.Opening+=(s,e)=>{undo.Enabled=sqlBox.CanUndo;cut.Enabled=sqlBox.SelectionLength>0;copy.Enabled=sqlBox.SelectionLength>0;paste.Enabled=Clipboard.ContainsText();};sqlBox.ContextMenuStrip=menu;
    }
    static void WriteIsqlInput(Process process,string text) {
        byte[] bytes=new UTF8Encoding(false).GetBytes((text??"")+Environment.NewLine);Stream input=process.StandardInput.BaseStream;input.Write(bytes,0,bytes.Length);input.Flush();
    }
    static void CloseIsqlInput(Process process) { process.StandardInput.BaseStream.Close(); }
    string ReadSqlTextFile(string path) {
        byte[] bytes=File.ReadAllBytes(path);
        if(bytes.Length>=3&&bytes[0]==0xEF&&bytes[1]==0xBB&&bytes[2]==0xBF)return new UTF8Encoding(true,true).GetString(bytes,3,bytes.Length-3);
        if(bytes.Length>=2&&bytes[0]==0xFF&&bytes[1]==0xFE)return Encoding.Unicode.GetString(bytes,2,bytes.Length-2);
        if(bytes.Length>=2&&bytes[0]==0xFE&&bytes[1]==0xFF)return Encoding.BigEndianUnicode.GetString(bytes,2,bytes.Length-2);
        try{return new UTF8Encoding(false,true).GetString(bytes);}catch(DecoderFallbackException){return Encoding.GetEncoding(1252).GetString(bytes);}
    }    void OpenSqlScript() { using(var d=new OpenFileDialog{Title="Abrir um script no editor",Filter="Scripts SQL ou texto (*.sql;*.txt)|*.sql;*.txt|Todos os arquivos (*.*)|*.*",CheckFileExists=true})if(d.ShowDialog(this)==DialogResult.OK){try{sqlBox.Text=ReadSqlTextFile(d.FileName);status.Text="Script carregado no editor. Pressione Executar (F9) para rodá-lo.";status.ForeColor=Color.DarkGreen;sqlBox.Focus();}catch(Exception ex){MessageBox.Show(this,"Não consegui abrir o arquivo. Confira se ele ainda existe e se você tem permissão para lê-lo."+Environment.NewLine+Environment.NewLine+ex.Message,"Não foi possível abrir o script",MessageBoxButtons.OK,MessageBoxIcon.Error);}} }
    bool ConfirmScriptRun(string file,out bool errorsOnlyAtEnd) {
        errorsOnlyAtEnd=true;
        using(var form=new Form{Text="Executar script",Width=600,Height=205,StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,ShowInTaskbar=false}) {
            var layout=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=3,Padding=new Padding(12)};layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));form.Controls.Add(layout);
            var description=new Label{Text="Arquivo selecionado:\r\n"+file+"\r\n\r\nO script será executado no banco informado na tela principal.",Dock=DockStyle.Fill,AutoEllipsis=true};layout.Controls.Add(description,0,0);
            var onlyAtEnd=new CheckBox{Text="Ao final, exibir somente os comandos com erro (tentar os demais)",Checked=true,AutoSize=true,Margin=new Padding(3,8,3,8)};layout.Controls.Add(onlyAtEnd,0,1);
            var buttons=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.RightToLeft,AutoSize=true};var run=new Button{Text="Executar",DialogResult=DialogResult.OK,AutoSize=true};var cancel=new Button{Text="Cancelar",DialogResult=DialogResult.Cancel,AutoSize=true};buttons.Controls.Add(run);buttons.Controls.Add(cancel);layout.Controls.Add(buttons,0,2);form.AcceptButton=run;form.CancelButton=cancel;
            if(form.ShowDialog(this)!=DialogResult.OK)return false;errorsOnlyAtEnd=onlyAtEnd.Checked;return true;
        }
    }
    async void RunSqlFile() {
        if(queryRunning)return;
        if(!Ready()||!ConfirmPendingEdits())return;
        string file;
        using(var dialog=new OpenFileDialog{Title="Selecione o script para executar",Filter="Arquivos SQL ou texto (*.sql;*.txt)|*.sql;*.txt|Todos os arquivos (*.*)|*.*",CheckFileExists=true}){if(dialog.ShowDialog(this)!=DialogResult.OK)return;file=dialog.FileName;}
        bool errorsOnlyAtEnd;if(!ConfirmScriptRun(file,out errorsOnlyAtEnd))return;
        string executable=IsqlPath();if(executable==null)return;
        string script;try{script=ReadSqlTextFile(file);}catch(Exception ex){MessageBox.Show(this,"Não foi possível ler o arquivo selecionado.\r\n\r\n"+ex.Message,"Falha ao abrir script",MessageBoxButtons.OK,MessageBoxIcon.Error);return;}
        if(String.IsNullOrWhiteSpace(script)){MessageBox.Show(this,"O arquivo está vazio. Escolha um arquivo .sql ou .txt que contenha comandos SQL.","Arquivo sem comandos",MessageBoxButtons.OK,MessageBoxIcon.Information);return;}
        if(!connectionValidated){if(MessageBox.Show(this,"Você ainda não validou a conexão nesta sessão. Deseja executar o arquivo no banco e com a senha informados?","Conexão não validada",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;}
        string executableScript=RemoveFullLineSqlComments(script);string variableError;if(!PrepareSqlVariables(executableScript,out executableScript,out variableError)){MessageBox.Show(this,variableError,"Revise as variáveis SQL",MessageBoxButtons.OK,MessageBoxIcon.Warning);return;}if(String.IsNullOrWhiteSpace(executableScript)){MessageBox.Show(this,"O arquivo contém somente comentários e linhas vazias. Inclua um comando SQL e tente novamente.","Nenhum comando encontrado",MessageBoxButtons.OK,MessageBoxIcon.Information);return;}if(!await ConfirmDmlImpact(SplitStatements(executableScript)))return;List<string> scriptStatements=SplitStatements(executableScript);bool canCountScriptProgress=!Regex.IsMatch(executableScript,@"(?im)^\s*(?:SET\s+TERM\b|EXECUTE\s+BLOCK\b|CREATE\s+(?:OR\s+ALTER\s+)?(?:PROCEDURE|TRIGGER)\b)");int progressCount=canCountScriptProgress?Math.Max(1,scriptStatements.Count):1;
        displayFieldSchemaCache.Clear();AddSqlHistory(executableScript);queryRunning=true;Stopwatch scriptClock=Stopwatch.StartNew();BeginCancelableQuery();CancellationToken cancellationToken=queryCancellation.Token;BeginScriptProgress(progressCount,canCountScriptProgress);lastUsedDatabase=dbBox.Text.Trim();lastExecutedSql=executableScript;SaveLastSession();SaveRecentDatabase();status.Text="Executando arquivo SQL...";status.ForeColor=Color.DarkOrange;outputBox.Text="Arquivo: "+file+Environment.NewLine+"Banco: "+dbBox.Text.Trim()+Environment.NewLine+"\r\nExecução em andamento...";resultTabs.SelectedIndex=1;
        try {
            string database=dbBox.Text.Trim(),password=passBox.Text;
            List<string> statements=scriptStatements;bool allSelects=statements.Count>0;foreach(string statement in statements)if(!IsSelectStatement(statement)){allSelects=false;break;}
            if(allSelects){
                ClearResultPages();var executed=await Task.Run(delegate{var results=new List<Tuple<DataTable,string>>();for(int statementIndex=0;statementIndex<statements.Count;statementIndex++){string statement=statements[statementIndex];ReportScriptProgress(statementIndex+1);string diagnostic;string fetchSql=AddDbKeyLocator(statement);DataTable table=RunSelectIsql(fetchSql,executable,database,password,null,cancellationToken,out diagnostic);results.Add(Tuple.Create(table,diagnostic));if(HasSqlError(diagnostic))break;}return results;});
                if(cancellationToken.IsCancellationRequested){ClearResultPages();outputBox.Text="Consulta do arquivo interrompida pelo usuário. O resultado parcial foi descartado.";resultTabs.SelectedIndex=1;status.Text="Execução interrompida.";status.ForeColor=Color.DarkGoldenrod;return;}var selectLog=new StringBuilder();selectLog.AppendLine("Arquivo: "+file);selectLog.AppendLine("Banco: "+database);selectLog.AppendLine();
                for(int i=0;i<executed.Count;i++){if(HasSqlError(executed[i].Item2)){outputBox.Text=selectLog.ToString()+executed[i].Item2;SetConnectionIndicator("● Conectado",Color.DarkGreen,Color.Honeydew);EndScriptProgress();ShowExecutionError("Erro ao executar consulta do arquivo",executed[i].Item2,"Revise o comando e tente novamente.");return;}AddResultPage(statements[i],executed[i].Item1,i+1);await LoadDisplayFieldScales(queryStates[queryStates.Count-1],executable,database,password);selectLog.AppendLine("Consulta "+(i+1).ToString()+": "+queryStates[queryStates.Count-1].Table.Rows.Count.ToString("N0")+" registro(s).");}
                EndScriptProgress();selectLog.AppendLine("Duração: "+FormatExecutionDuration(scriptClock.Elapsed));outputBox.Text=selectLog.ToString();if(statements.Count>1)ShowStackedResults();else ActivateSelectedResult();SetConnectionIndicator("● Conectado",Color.DarkGreen,Color.Honeydew);int total=0;foreach(QueryResultState state in queryStates)total+=state.Table.Rows.Count;status.Text=statements.Count>1?Quantity(statements.Count,"consulta concluída","consultas concluídas")+"; "+Quantity(total,"registro carregado","registros carregados")+".":"Consulta concluída: "+Quantity(total,"registro","registros")+".";status.Text+=" Tempo: "+FormatExecutionDuration(scriptClock.Elapsed)+".";status.ForeColor=total>0?Color.DarkGreen:Color.DarkGoldenrod;resultTabs.SelectedIndex=0;return;
            }
            string output=await Task.Run(delegate{return RunScriptFileProcess(executable,database,password,executableScript,errorsOnlyAtEnd,cancellationToken,scriptStatements);});if(cancellationToken.IsCancellationRequested){outputBox.Text="Arquivo: "+file+Environment.NewLine+"Banco: "+database+Environment.NewLine+Environment.NewLine+output;resultTabs.SelectedIndex=1;status.Text="Script interrompido. Comandos confirmados antes da interrupção podem ter sido gravados.";status.ForeColor=Color.DarkGoldenrod;EndScriptProgress();MessageBox.Show(this,status.Text,"Execução interrompida",MessageBoxButtons.OK,MessageBoxIcon.Warning);return;}
            int errorCount=0;string errorsOnlyReport=BuildScriptErrorsOnlyOutput(output,scriptStatements,out errorCount);bool failed=HasSqlError(output)||errorCount>0;int reportedErrors=failed?Math.Max(1,errorCount):0;int successfulCommands=Math.Max(0,scriptStatements.Count-reportedErrors);string affectedSummary=DmlAffectedSummary(executableScript,output);string executionSummary="RESUMO DA EXECUÇÃO\r\nComandos no arquivo: "+scriptStatements.Count.ToString("N0")+"\r\nComandos concluídos sem erro: "+successfulCommands.ToString("N0")+"\r\nComandos com erro: "+reportedErrors.ToString("N0")+(affectedSummary.Length>0?"\r\nRegistros afetados: "+affectedSummary:"")+"\r\nTempo: "+FormatExecutionDuration(scriptClock.Elapsed)+Environment.NewLine+Environment.NewLine;string detailOutput=errorsOnlyAtEnd?errorsOnlyReport:output;outputBox.Text="Arquivo: "+file+Environment.NewLine+"Banco: "+database+Environment.NewLine+Environment.NewLine+executionSummary+(errorsOnlyAtEnd?"":(lastDmlPreflightSummary.Length>0?lastDmlPreflightSummary+Environment.NewLine+Environment.NewLine:""))+detailOutput+(errorsOnlyAtEnd?"":(affectedSummary.Length>0?Environment.NewLine+Environment.NewLine+"RESUMO DE REGISTROS AFETADOS\r\n"+affectedSummary:""));
            EndScriptProgress();
            if(failed){int errors=reportedErrors;SetConnectionIndicator("● Conectado",Color.DarkGreen,Color.Honeydew);status.Text=successfulCommands.ToString("N0")+" comandos concluídos sem erro; "+Quantity(errors,"comando com erro","comandos com erro")+" de "+scriptStatements.Count.ToString("N0")+" no total. Abra Detalhes para revisar.";status.ForeColor=Color.DarkRed;resultTabs.SelectedIndex=1;MessageBox.Show(this,"Execução finalizada.\r\n\r\nComandos concluídos sem erro: "+successfulCommands.ToString("N0")+"\r\nComandos com erro: "+errors.ToString("N0")+"\r\nTotal de comandos: "+scriptStatements.Count.ToString("N0")+"\r\n\r\n"+(affectedSummary.Length>0?"Registros afetados: "+affectedSummary+"\r\n\r\n":"")+(errorsOnlyAtEnd?"Os demais comandos também foram tentados. Abra Detalhes da execução para ver somente os comandos que falharam e as mensagens do Firebird.":"Abra Detalhes da execução para ler as mensagens do Firebird."),"Script executado com erros",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
            else{SetConnectionIndicator("● Conectado",Color.DarkGreen,Color.Honeydew);status.Text="Script concluído: "+Path.GetFileName(file)+" — "+successfulCommands.ToString("N0")+" comandos sem erro"+(affectedSummary.Length>0?"; "+affectedSummary:"")+" | Tempo: "+FormatExecutionDuration(scriptClock.Elapsed);status.ForeColor=Color.DarkGreen;resultTabs.SelectedIndex=1;MessageBox.Show(this,"Execução concluída sem erros.\r\n\r\nComandos concluídos sem erro: "+successfulCommands.ToString("N0")+"\r\nComandos com erro: 0\r\nTotal de comandos: "+scriptStatements.Count.ToString("N0")+(affectedSummary.Length>0?"\r\nRegistros afetados: "+affectedSummary:"")+"\r\nTempo: "+FormatExecutionDuration(scriptClock.Elapsed)+"\r\n\r\nArquivo: "+file,"Script concluído",MessageBoxButtons.OK,MessageBoxIcon.Information);}
        } catch(Exception ex){if(queryCancellation!=null&&queryCancellation.IsCancellationRequested){outputBox.Text="Arquivo: "+file+Environment.NewLine+ex.ToString()+Environment.NewLine+"\r\nExecução interrompida. Comandos já confirmados podem ter sido gravados.";status.Text="Script interrompido. Confira os detalhes e o banco antes de repetir.";status.ForeColor=Color.DarkGoldenrod;resultTabs.SelectedIndex=1;}else{outputBox.Text="Arquivo: "+file+Environment.NewLine+ex.ToString();SetConnectionIndicator("● Sem conexão",Color.DarkRed,Color.MistyRose);EndScriptProgress();ShowExecutionError("Não foi possível executar o arquivo",ex.ToString(),"Confira o arquivo e os dados do banco.");}}
        finally{EndScriptProgress();EndCancelableQuery();}
    }
    string RemoveFullLineSqlComments(string source) { var result=new StringBuilder();string[] lines=(source??"").Replace("\r\n","\n").Replace('\r','\n').Split('\n');foreach(string line in lines)if(!line.TrimStart().StartsWith("--",StringComparison.Ordinal))result.AppendLine(line);return result.ToString(); }
    string RunScriptFileProcess(string executable,string database,string password,string source,bool errorsOnlyAtEnd,CancellationToken cancellationToken,List<string> progressStatements) {
        string cleaned=RemoveFullLineSqlComments(source);var script=new StringBuilder(cleaned);
        var psi=new ProcessStartInfo{FileName=executable,Arguments="-q -ch UTF8",WorkingDirectory=Path.GetDirectoryName(executable),UseShellExecute=false,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true,CreateNoWindow=true,StandardOutputEncoding=FirebirdOutputText.Encoding,StandardErrorEncoding=FirebirdOutputText.Encoding};ClearInheritedFirebirdCredentials(psi);
        var output=new StringBuilder();var outputLock=new object();int nextProgressStatement=0;List<string> progressStarts=new List<string>();if(progressStatements!=null)foreach(string item in progressStatements){string clean=StripLeadingSqlComments(item).Trim();string[] parts=clean.Replace("\r\n","\n").Replace('\r','\n').Split('\n');string first="";foreach(string part in parts)if(part.Trim().Length>0){first=part.Trim();break;}progressStarts.Add(first);}using(var process=new Process{StartInfo=psi}) {
            process.OutputDataReceived+=(sender,e)=>{if(e.Data==null)return;string echoed=e.Data.Trim();echoed=Regex.Replace(echoed,@"^(?:(?:SQL|CON)>\s*)+","",RegexOptions.IgnoreCase);if(nextProgressStatement<progressStarts.Count&&progressStarts[nextProgressStatement].Length>0&&echoed.StartsWith(progressStarts[nextProgressStatement],StringComparison.OrdinalIgnoreCase)){int activeStatement=++nextProgressStatement;ReportScriptProgress(activeStatement);}lock(outputLock)output.AppendLine(e.Data);if(!errorsOnlyAtEnd&&IsSqlErrorLine(e.Data)){try{BeginInvoke((Action)delegate{if(!IsDisposed)MessageBox.Show(this,"Um erro ocorreu durante a execução do script. A execução continuará; consulte Detalhes da execução ao final.","Erro no script",MessageBoxButtons.OK,MessageBoxIcon.Warning);});}catch{}}};
            process.ErrorDataReceived+=(sender,e)=>{if(e.Data!=null)lock(outputLock)output.AppendLine(e.Data);};
            if(!process.Start())throw new Exception("Não foi possível iniciar o isql.exe.");CancellationTokenRegistration cancellationRegistration=cancellationToken.Register(delegate{try{if(!process.HasExited)process.Kill();}catch{}});process.BeginOutputReadLine();process.BeginErrorReadLine();
            WriteIsqlInput(process,"CONNECT '"+FirebirdConnectionTarget(database).Replace("'","''")+"' USER 'SYSDBA' PASSWORD '"+password.Replace("'","''")+"';");WriteIsqlInput(process,"SET BAIL OFF;");WriteIsqlInput(process,"SET COUNT ON;");WriteIsqlInput(process,"SET ECHO ON;");WriteIsqlInput(process,script.ToString());if(script.Length==0||script[script.Length-1]!='\n')WriteIsqlInput(process,"");WriteIsqlInput(process,"COMMIT;");WriteIsqlInput(process,"QUIT;");CloseIsqlInput(process);process.WaitForExit();cancellationRegistration.Dispose();
            lock(outputLock)return output.ToString()+(cancellationToken.IsCancellationRequested?Environment.NewLine+"EXECUÇÃO INTERROMPIDA PELO USUÁRIO. Comandos já confirmados anteriormente podem ter sido gravados.":"");
        }
    }
    string BuildScriptErrorsOnlyOutput(string output,List<string> statements,out int errorCount) {
        errorCount=0;var starts=new List<string>();if(statements!=null)foreach(string statement in statements){string clean=StripLeadingSqlComments(statement).Trim();string first="";foreach(string line in clean.Replace("\r\n","\n").Replace('\r','\n').Split('\n'))if(line.Trim().Length>0){first=line.Trim();break;}starts.Add(first);}
        var failures=new List<Tuple<int,List<string>>>();int currentStatement=-1,nextStatement=0;List<string> currentDetails=null;string[] lines=(output??"").Replace("\r\n","\n").Replace('\r','\n').Split('\n');
        foreach(string line in lines){string echoed=Regex.Replace(line.Trim(),@"^(?:(?:SQL|CON)>\s*)+","",RegexOptions.IgnoreCase);bool newStatement=false;if(nextStatement<starts.Count&&starts[nextStatement].Length>0&&echoed.StartsWith(starts[nextStatement],StringComparison.OrdinalIgnoreCase)){currentStatement=nextStatement++;currentDetails=null;newStatement=true;}
            bool errorLine=IsSqlErrorLine(line);
            if(errorLine){if(currentDetails==null){currentDetails=new List<string>();failures.Add(Tuple.Create(currentStatement,currentDetails));}currentDetails.Add(line);}else if(currentDetails!=null&&!newStatement)currentDetails.Add(line);
        }
        errorCount=failures.Count;if(errorCount==0)return "Nenhum erro foi encontrado nos "+(statements==null?0:statements.Count).ToString("N0")+" comandos executados.";
        var report=new StringBuilder();report.AppendLine("COMANDOS COM ERRO: "+errorCount.ToString("N0"));report.AppendLine("Os demais comandos foram tentados.");report.AppendLine();
        for(int i=0;i<failures.Count;i++){int index=failures[i].Item1;report.AppendLine("ERRO "+(i+1).ToString("N0")+(index>=0?" — comando "+(index+1).ToString("N0"):" — comando não identificado"));if(index>=0&&statements!=null&&index<statements.Count)report.AppendLine(statements[index].Trim());report.AppendLine("Retorno do Firebird:");foreach(string detail in failures[i].Item2)if(!String.IsNullOrWhiteSpace(detail))report.AppendLine(detail);report.AppendLine();}
        return report.ToString();
    }
    void SaveSqlScript() { using(var d=new SaveFileDialog{Title="Salvar script do editor",Filter="Script SQL (*.sql)|*.sql|Texto (*.txt)|*.txt",DefaultExt="sql",AddExtension=true,FileName="consulta.sql"})if(d.ShowDialog(this)==DialogResult.OK){try{File.WriteAllText(d.FileName,sqlBox.Text,new UTF8Encoding(true));status.Text="Script salvo em: "+d.FileName;status.ForeColor=Color.DarkGreen;GeneratedFileUX.AskOpenFolder(this,d.FileName,"Script SQL salvo");}catch(Exception ex){MessageBox.Show(this,"Não consegui salvar o arquivo. Confira o caminho e se você tem permissão para gravar nesta pasta."+Environment.NewLine+Environment.NewLine+ex.Message,"Não foi possível salvar o script",MessageBoxButtons.OK,MessageBoxIcon.Error);}} }
    void ResizeSqlEditor(int delta) { if(mainSqlSplit==null||mainSqlSplit.IsDisposed)return;int minimum=mainSqlSplit.Panel1MinSize,maximum=mainSqlSplit.Height-mainSqlSplit.SplitterWidth-mainSqlSplit.Panel2MinSize;if(maximum<minimum)return;mainSqlSplit.SplitterDistance=Math.Max(minimum,Math.Min(maximum,mainSqlSplit.SplitterDistance+delta)); }
    void MainFormKeyDown(object sender,KeyEventArgs e) {
        if((e.KeyCode==Keys.Home||e.KeyCode==Keys.End)&&activeState!=null&&activeState.Grid!=null&&activeState.Grid.ContainsFocus&&!(inlineCellEditor!=null&&inlineCellEditor.Focused)&&!(cellTextSelection!=null&&cellTextSelection.Focused)&&!activeState.Grid.IsCurrentCellInEditMode){
            NavigateGridHomeEnd(activeState.Grid,e.KeyCode==Keys.End,e.Control);
            e.Handled=true;e.SuppressKeyPress=true;return;
        }
        if(e.KeyCode==Keys.F1){ShowTableList();e.Handled=true;}else if(e.KeyCode==Keys.F3){if(dbBox.Focused)ShowRecentDatabases();else FindNext(true);e.Handled=true;}else if(e.KeyCode==Keys.F4||e.KeyCode==Keys.F8){FindNext(false);e.Handled=true;}else if(e.KeyCode==Keys.F5){ToggleSqlCase();e.Handled=true;}else if(e.KeyCode==Keys.F6){if(editButton.Enabled)StartEditing();e.Handled=true;}else if(e.KeyCode==Keys.F9||e.Control&&e.KeyCode==Keys.Enter){RunSql();e.Handled=true;}else if(e.KeyCode==Keys.F11){ToggleQuickGridFilter(activeState);e.Handled=true;}
    }
    void EditorKeyDown(object sender,KeyEventArgs e) { if(e.Control&&e.Alt&&e.KeyCode==Keys.Up){ResizeSqlEditor(-60);e.Handled=true;e.SuppressKeyPress=true;}else if(e.Control&&e.Alt&&e.KeyCode==Keys.Down){ResizeSqlEditor(60);e.Handled=true;e.SuppressKeyPress=true;}else if(e.Control&&e.KeyCode==Keys.Z&&sessionSqlHistory.Count>0){NavigateSqlHistory(e.Shift?1:-1);e.Handled=true;e.SuppressKeyPress=true;}else if(e.Control&&e.Alt&&e.KeyCode==Keys.F){FormatSql(false);e.Handled=true;e.SuppressKeyPress=true;}else if(e.Control&&e.Alt&&e.KeyCode==Keys.L){FormatSql(true);e.Handled=true;e.SuppressKeyPress=true;}else if(e.Control&&e.Alt&&e.KeyCode==Keys.R){ReplaceSqlText();e.Handled=true;e.SuppressKeyPress=true;}else if(e.Control&&e.KeyCode==Keys.D){DuplicateSqlLine();e.Handled=true;e.SuppressKeyPress=true;}else if(e.Control&&(e.KeyCode==Keys.Up||e.KeyCode==Keys.Down)){MoveSqlLine(e.KeyCode==Keys.Up?-1:1);e.Handled=true;e.SuppressKeyPress=true;} }
    void AddSqlHistory(string sql) {
        string database=SavedSqlDatabaseKey();if(String.IsNullOrWhiteSpace(database))database="(sem banco)";
        foreach(string statement in SplitStatements(sql)){
            string item=statement.Trim();if(item.Length==0)continue;
            if(sessionSqlHistory.Count>0&&String.Equals(sessionSqlHistory[sessionSqlHistory.Count-1],item,StringComparison.Ordinal)&&String.Equals(sessionSqlDatabases[sessionSqlDatabases.Count-1],database,StringComparison.OrdinalIgnoreCase))continue;
            sessionSqlHistory.Add(item);sessionSqlDatabases.Add(database);
            if(sessionSqlHistory.Count>500){sessionSqlHistory.RemoveAt(0);sessionSqlDatabases.RemoveAt(0);}
        }
        sqlHistoryPosition=sessionSqlHistory.Count;sqlHistoryDraft=null;
    }    void NavigateSqlHistory(int direction) {
        if(sessionSqlHistory.Count==0){status.Text="Ainda não há SQL executado nesta sessão para recuperar.";status.ForeColor=Color.DimGray;return;}
        if(sqlHistoryPosition<0){sqlHistoryPosition=sessionSqlHistory.Count;sqlHistoryDraft=sqlBox.Text;}
        if(direction<0)sqlHistoryPosition=Math.Max(0,sqlHistoryPosition-1);else sqlHistoryPosition=Math.Min(sessionSqlHistory.Count,sqlHistoryPosition+1);
        string recalled=sqlHistoryPosition==sessionSqlHistory.Count?(sqlHistoryDraft??""):sessionSqlHistory[sqlHistoryPosition];sqlBox.Text=recalled;sqlBox.SelectionStart=sqlBox.TextLength;sqlBox.SelectionLength=0;sqlBox.Focus();status.Text=sqlHistoryPosition==sessionSqlHistory.Count?"Texto atual restaurado após navegar pelo histórico.":"SQL recuperado do histórico da sessão ("+(sqlHistoryPosition+1).ToString()+" de "+sessionSqlHistory.Count.ToString()+").";status.ForeColor=Color.DimGray;
    }
    void LoadSqlHistoryEntry(int index) { if(index<0||index>=sessionSqlHistory.Count)return;sqlBox.Text=sessionSqlHistory[index];sqlBox.SelectionStart=sqlBox.TextLength;sqlBox.SelectionLength=0;sqlHistoryPosition=sessionSqlHistory.Count;sqlHistoryDraft=null;sqlBox.Focus(); }
    void ShowSqlHistory() {
        if(sessionSqlHistory.Count==0){MessageBox.Show(this,"Nenhum comando foi executado nesta sessão ainda. Execute um SQL para começar a preencher o histórico.","Histórico SQL vazio",MessageBoxButtons.OK,MessageBoxIcon.Information);return;}
        using(var form=new Form{Text="Histórico SQL da sessão",Width=1080,Height=650,MinimumSize=new Size(800,520),StartPosition=FormStartPosition.CenterParent}){
            var root=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=4,Padding=new Padding(12)};
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,43));root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,57));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));root.RowStyles.Add(new RowStyle(SizeType.AutoSize));root.RowStyles.Add(new RowStyle(SizeType.Percent,100));root.RowStyles.Add(new RowStyle(SizeType.AutoSize));form.Controls.Add(root);
            var filters=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,WrapContents=true,Padding=new Padding(0,0,0,8),Margin=Padding.Empty};
            filters.Controls.Add(new Label{Text="Banco:",AutoSize=true,Margin=new Padding(2,8,5,2)});
            var databaseFilter=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=340,Margin=new Padding(0,3,14,3)};databaseFilter.Items.Add("Todos os bancos");
            var databases=new List<string>();foreach(string database in sessionSqlDatabases)if(!databases.Exists(delegate(string item){return String.Equals(item,database,StringComparison.OrdinalIgnoreCase);}))databases.Add(database);
            databases.Sort(StringComparer.OrdinalIgnoreCase);foreach(string database in databases)databaseFilter.Items.Add(database);filters.Controls.Add(databaseFilter);
            filters.Controls.Add(new Label{Text="Localizar SQL:",AutoSize=true,Margin=new Padding(2,8,5,2)});
            var search=new TextBox{Width=245,Margin=new Padding(0,3,2,3)};filters.Controls.Add(search);root.Controls.Add(filters,0,0);root.SetColumnSpan(filters,2);
            var listTitle=new Label{Text="Comandos executados (mais recentes primeiro)",AutoSize=true,ForeColor=Color.FromArgb(45,55,65),Font=new Font(SystemFonts.MessageBoxFont,FontStyle.Bold),Margin=new Padding(2,2,4,6)};
            var previewTitle=new Label{Text="SQL completo selecionado",AutoSize=true,ForeColor=Color.FromArgb(45,55,65),Font=new Font(SystemFonts.MessageBoxFont,FontStyle.Bold),Margin=new Padding(10,2,4,6)};
            root.Controls.Add(listTitle,0,1);root.Controls.Add(previewTitle,1,1);
            var historyList=new ListBox{Dock=DockStyle.Fill,IntegralHeight=false,HorizontalScrollbar=true,Font=new Font("Consolas",9),Margin=new Padding(0,0,8,0)};
            var previewLayout=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=2,Margin=Padding.Empty};previewLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));previewLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));previewLayout.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            var previewDatabase=new Label{Text="Selecione um comando para ver o banco e o SQL.",Dock=DockStyle.Fill,AutoSize=true,ForeColor=Color.DimGray,Padding=new Padding(5,4,5,7)};
            var preview=new TextBox{Dock=DockStyle.Fill,Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Both,WordWrap=false,Font=new Font("Consolas",10),BackColor=Color.FromArgb(239,241,243),Margin=Padding.Empty};
            previewLayout.Controls.Add(previewDatabase,0,0);previewLayout.Controls.Add(preview,0,1);
            var visibleIndexes=new List<int>();var resultCount=new Label{Text="",AutoSize=true,ForeColor=Color.DimGray,Margin=new Padding(2,8,12,2)};var load=new Button{Text="Carregar no editor",AutoSize=true,Enabled=false};var copy=new Button{Text="Copiar SQL",AutoSize=true,Enabled=false};
            Action updateSelection=delegate{int item=historyList.SelectedIndex;bool selected=item>=0&&item<visibleIndexes.Count;load.Enabled=selected;copy.Enabled=selected;if(selected){int index=visibleIndexes[item];previewDatabase.Text="Banco: "+sessionSqlDatabases[index];preview.Text=sessionSqlHistory[index];}else{previewDatabase.Text="Selecione um comando para ver o banco e o SQL.";preview.Text=historyList.Items.Count==0?"Nenhum comando corresponde aos filtros atuais.":"";}};
            Action refresh=delegate{
                string selectedDatabase=Convert.ToString(databaseFilter.SelectedItem),term=search.Text.Trim();visibleIndexes.Clear();historyList.BeginUpdate();historyList.Items.Clear();
                for(int i=sessionSqlHistory.Count-1;i>=0;i--){
                    string db=sessionSqlDatabases[i],statement=sessionSqlHistory[i];
                    if(selectedDatabase!="Todos os bancos"&&!String.Equals(selectedDatabase,db,StringComparison.OrdinalIgnoreCase))continue;
                    if(term.Length>0&&statement.IndexOf(term,StringComparison.CurrentCultureIgnoreCase)<0&&db.IndexOf(term,StringComparison.CurrentCultureIgnoreCase)<0)continue;
                    string oneLine=Regex.Replace(statement,@"\s+"," ").Trim();if(oneLine.Length>180)oneLine=oneLine.Substring(0,177)+"...";
                    visibleIndexes.Add(i);historyList.Items.Add(oneLine);
                }
                historyList.EndUpdate();resultCount.Text=visibleIndexes.Count.ToString("N0")+" comando(s)";
                if(historyList.Items.Count>0)historyList.SelectedIndex=0;else updateSelection();
            };
            historyList.SelectedIndexChanged+=(s,e)=>updateSelection();databaseFilter.SelectedIndexChanged+=(s,e)=>refresh();search.TextChanged+=(s,e)=>refresh();
            historyList.DoubleClick+=(s,e)=>{int item=historyList.SelectedIndex;if(item>=0&&item<visibleIndexes.Count){LoadSqlHistoryEntry(visibleIndexes[item]);form.DialogResult=DialogResult.OK;form.Close();}};
            root.Controls.Add(historyList,0,2);root.Controls.Add(previewLayout,1,2);
            var countAndHelp=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,WrapContents=true,Margin=new Padding(0,8,0,0),Padding=Padding.Empty};countAndHelp.Controls.Add(resultCount);countAndHelp.Controls.Add(new Label{Text="Dê duplo clique ou use Carregar no editor para reutilizar o SQL.",AutoSize=true,ForeColor=Color.DimGray,Margin=new Padding(2,8,2,2)});root.Controls.Add(countAndHelp,0,3);
            var buttons=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,FlowDirection=FlowDirection.RightToLeft,WrapContents=true,Margin=new Padding(0,6,0,0)};
            var close=new Button{Text="Fechar",DialogResult=DialogResult.Cancel,AutoSize=true};
            load.Click+=(s,e)=>{int item=historyList.SelectedIndex;if(item<0||item>=visibleIndexes.Count)return;LoadSqlHistoryEntry(visibleIndexes[item]);form.DialogResult=DialogResult.OK;form.Close();};
            copy.Click+=(s,e)=>{int item=historyList.SelectedIndex;if(item<0||item>=visibleIndexes.Count)return;Clipboard.SetText(sessionSqlHistory[visibleIndexes[item]]);};
            buttons.Controls.Add(close);buttons.Controls.Add(load);buttons.Controls.Add(copy);root.Controls.Add(buttons,1,3);form.AcceptButton=load;form.CancelButton=close;
            string currentDatabase=SavedSqlDatabaseKey();int currentIndex=databases.FindIndex(delegate(string item){return String.Equals(item,currentDatabase,StringComparison.OrdinalIgnoreCase);});
            databaseFilter.SelectedIndex=currentIndex>=0?currentIndex+1:0;refresh();form.ShowDialog(this);
        }
    }    string MaskSqlStringsAndComments(string text) {
        text=text??"";char[] masked=text.ToCharArray();foreach(Match match in Regex.Matches(text,@"'(?:''|[^'])*'|""(?:""""|[^""])*""|--[^\r\n]*|/\*[\s\S]*?\*/"))for(int i=match.Index;i<match.Index+match.Length;i++)if(masked[i]!='\r'&&masked[i]!='\n')masked[i]=' ';return new string(masked);
    }
    void AnalyzeSqlVariables(out Dictionary<string,string> definitions,out HashSet<string> references,out HashSet<string> emptyValues) {
        string text=sqlBox==null?"":sqlBox.Text,masked=MaskSqlStringsAndComments(text);definitions=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);references=new HashSet<string>(StringComparer.OrdinalIgnoreCase);emptyValues=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        string[] lines=text.Replace("\r\n","\n").Replace('\r','\n').Split('\n');string[] maskedLines=masked.Replace("\r\n","\n").Replace('\r','\n').Split('\n');
        for(int i=0;i<lines.Length&&i<maskedLines.Length;i++){string raw=lines[i],safe=maskedLines[i];Match prefix=Regex.Match(safe,@"^\s*:(?<name>[A-Za-z_][A-Za-z0-9_$]*)\s*=");if(prefix.Success){Match assignment=Regex.Match(raw,@"^\s*:(?<name>[A-Za-z_][A-Za-z0-9_$]*)\s*=\s*(?<value>.*?)\s*;?\s*$");string name=prefix.Groups["name"].Value,value=assignment.Success?assignment.Groups["value"].Value.Trim():"";if(value.Length==0||value==";")emptyValues.Add(name);else definitions[name]=value;}
        }
        foreach(Match reference in Regex.Matches(masked,@"(?<!:):(?<name>[A-Za-z_][A-Za-z0-9_$]*)"))references.Add(reference.Groups["name"].Value);
    }
    void UpdateVariableDiagnostics() {
        if(sqlVariableStatus==null||sqlBox==null)return;
        string currentSql=sqlBox.Text;
        if(currentSql.IndexOf(':')<0){if(sqlVariableStatus.Visible)sqlVariableStatus.Visible=false;return;}
        Dictionary<string,string> definitions;HashSet<string> references,emptyValues;AnalyzeSqlVariables(out definitions,out references,out emptyValues);
        if(definitions.Count==0&&references.Count==0&&emptyValues.Count==0){sqlVariableStatus.Visible=false;return;}
        string message="";Color foreground=Color.DarkGreen,background=Color.FromArgb(226,229,232);
        if(emptyValues.Count>0){string name="";foreach(string item in emptyValues){name=item;break;}message="A variável :"+name+" está sem valor. Exemplo: :"+name+"='21'.";foreground=Color.DarkRed;background=Color.MistyRose;}
        else {var missing=new List<string>();foreach(string name in references)if(!definitions.ContainsKey(name))missing.Add(name);
            if(missing.Count>0&&definitions.Count==1){string only="";foreach(string name in definitions.Keys){only=name;break;}message="A consulta usa :"+missing[0]+", mas foi declarada :"+only+". Será aplicado o único valor definido; confira se os nomes estão corretos.";foreground=Color.DarkGoldenrod;background=Color.LemonChiffon;}
            else if(missing.Count>0){message="Variável sem valor definido: :"+missing[0]+". Defina-a antes da consulta, por exemplo :"+missing[0]+"='21'.";foreground=Color.DarkRed;background=Color.MistyRose;}
            else if(definitions.Count>0){var parts=new List<string>();foreach(var item in definitions){parts.Add(":"+item.Key+" = "+item.Value);if(parts.Count>=3)break;}message="Variáveis SQL: "+String.Join("; ",parts.ToArray())+". Os valores serão substituídos antes da execução.";}
        }
        sqlVariableStatus.Text=message;sqlVariableStatus.ForeColor=foreground;sqlVariableStatus.BackColor=background;sqlVariableStatus.Visible=message.Length>0;if(tips!=null)tips.SetToolTip(sqlVariableStatus,message);
    }    string SavedSqlStoreFile() { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"ConsultaSQL","consultas-salvas.json"); }
    string SavedSqlDatabaseKey() { string path=(dbBox==null?"":dbBox.Text).Trim();if(path.Length==0)return "";try{return Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar);}catch{return path;} }
    List<SavedSqlEntry> ReadSavedSqlEntries() {
        string file=SavedSqlStoreFile();if(!File.Exists(file))return new List<SavedSqlEntry>();
        try { var entries=new JavaScriptSerializer{MaxJsonLength=Int32.MaxValue}.Deserialize<List<SavedSqlEntry>>(File.ReadAllText(file));return entries??new List<SavedSqlEntry>(); }
        catch(Exception ex){MessageBox.Show(this,"Não foi possível abrir a biblioteca de consultas salvas. O arquivo pode estar danificado.\r\n\r\n"+ex.Message,"Biblioteca indisponível",MessageBoxButtons.OK,MessageBoxIcon.Warning);return new List<SavedSqlEntry>();}
    }
    bool WriteSavedSqlEntries(List<SavedSqlEntry> entries) {
        string file=SavedSqlStoreFile(),temp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
        try { Directory.CreateDirectory(Path.GetDirectoryName(file));string json=new JavaScriptSerializer{MaxJsonLength=Int32.MaxValue}.Serialize(entries??new List<SavedSqlEntry>());File.WriteAllText(temp,json,new UTF8Encoding(false));if(File.Exists(file)){try{File.Replace(temp,file,null);}catch{File.Copy(temp,file,true);File.Delete(temp);}}else File.Move(temp,file);return true; }
        catch(Exception ex){try{if(File.Exists(temp))File.Delete(temp);}catch{}MessageBox.Show(this,"Não foi possível salvar a biblioteca. Confira o espaço disponível e as permissões da pasta do usuário.\r\n\r\n"+ex.Message,"Falha ao salvar consultas",MessageBoxButtons.OK,MessageBoxIcon.Error);return false;}
    }
    void SaveCurrentSqlAsSaved() {
        string database=SavedSqlDatabaseKey(),sql=sqlBox==null?"":sqlBox.Text;if(database.Length==0){MessageBox.Show(this,"Informe o caminho do banco no campo Banco para organizar a consulta por banco.","Banco não informado",MessageBoxButtons.OK,MessageBoxIcon.Information);dbBox.Focus();return;}
        if(String.IsNullOrWhiteSpace(sql)){MessageBox.Show(this,"Digite ou carregue uma consulta no editor antes de salvá-la.","SQL vazio",MessageBoxButtons.OK,MessageBoxIcon.Information);sqlBox.Focus();return;}
        string name=AskText("Salvar consulta","Nome da consulta:","");if(name==null)return;name=name.Trim();if(name.Length==0){MessageBox.Show(this,"Informe um nome para identificar esta consulta.","Nome obrigatório",MessageBoxButtons.OK,MessageBoxIcon.Information);return;}
        string description=AskText("Descrição da consulta","Descrição (opcional):","");if(description==null)return;
        List<SavedSqlEntry> entries=ReadSavedSqlEntries();SavedSqlEntry existing=entries.Find(delegate(SavedSqlEntry item){return String.Equals(item.Database,database,StringComparison.OrdinalIgnoreCase)&&String.Equals(item.Name,name,StringComparison.OrdinalIgnoreCase);});
        if(existing!=null){if(MessageBox.Show(this,"Já existe uma consulta chamada '"+name+"' para este banco. Deseja substituir o SQL e a descrição salvos?","Consulta já existe",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;existing.Sql=sql;existing.Description=description.Trim();existing.UpdatedAt=DateTime.Now.ToString("o",System.Globalization.CultureInfo.InvariantCulture);}
        else entries.Add(new SavedSqlEntry{Database=database,Name=name,Description=description.Trim(),Sql=sql,UpdatedAt=DateTime.Now.ToString("o",System.Globalization.CultureInfo.InvariantCulture)});
        if(WriteSavedSqlEntries(entries)){status.Text="Consulta '"+name+"' salva para este banco.";status.ForeColor=Color.DarkGreen;}
    }
    void ShowSavedSqlQueries() {
        string database=SavedSqlDatabaseKey();if(database.Length==0){MessageBox.Show(this,"Informe o caminho do banco no campo Banco para abrir as consultas salvas daquele banco.","Banco não informado",MessageBoxButtons.OK,MessageBoxIcon.Information);dbBox.Focus();return;}
        List<SavedSqlEntry> all=ReadSavedSqlEntries();var entries=all.FindAll(delegate(SavedSqlEntry item){return String.Equals(item.Database,database,StringComparison.OrdinalIgnoreCase)&&!String.IsNullOrWhiteSpace(item.Name);});entries.Sort(delegate(SavedSqlEntry a,SavedSqlEntry b){return String.Compare(b.UpdatedAt,a.UpdatedAt,StringComparison.OrdinalIgnoreCase);});
        using(var form=new Form{Text="Consultas salvas — "+Path.GetFileName(database),Width=960,Height=620,MinimumSize=new Size(720,460),StartPosition=FormStartPosition.CenterParent}){
            var root=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=3,Padding=new Padding(10)};root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,42));root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,58));root.RowStyles.Add(new RowStyle(SizeType.AutoSize));root.RowStyles.Add(new RowStyle(SizeType.Percent,100));root.RowStyles.Add(new RowStyle(SizeType.AutoSize));form.Controls.Add(root);
            var pathLabel=new Label{Text="Banco: "+database,AutoSize=true,AutoEllipsis=true,MaximumSize=new Size(900,36),Margin=new Padding(3,3,3,8)};root.Controls.Add(pathLabel,0,0);root.SetColumnSpan(pathLabel,2);
            var list=new ListBox{Dock=DockStyle.Fill,IntegralHeight=false,HorizontalScrollbar=true,Font=new Font("Segoe UI",9)};var preview=new TextBox{Dock=DockStyle.Fill,Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Both,WordWrap=false,Font=new Font("Consolas",10),BackColor=Color.FromArgb(239,241,243)};root.Controls.Add(list,0,1);root.Controls.Add(preview,1,1);
            Action refresh=delegate{list.Items.Clear();foreach(SavedSqlEntry item in entries)list.Items.Add(item.Name+(String.IsNullOrWhiteSpace(item.Description)?"":" — "+item.Description));if(entries.Count==0)preview.Text="Ainda não há consultas salvas para este banco.\r\n\r\nUse 'Salvar SQL atual...' para guardar a consulta do editor.";};
            Func<SavedSqlEntry> selected=delegate{int index=list.SelectedIndex;return index>=0&&index<entries.Count?entries[index]:null;};
            Action showPreview=delegate{SavedSqlEntry item=selected();if(item==null){if(entries.Count>0)preview.Clear();return;}preview.Text="Nome: "+item.Name+Environment.NewLine+"Descrição: "+(item.Description??"")+Environment.NewLine+"Banco: "+item.Database+Environment.NewLine+"Atualizada: "+item.UpdatedAt+Environment.NewLine+Environment.NewLine+"SQL:"+Environment.NewLine+(item.Sql??"");};
            refresh();list.SelectedIndexChanged+=(s,e)=>showPreview();
            var buttons=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,FlowDirection=FlowDirection.RightToLeft,WrapContents=true,Padding=new Padding(0,8,0,0)};var close=new Button{Text="Fechar",DialogResult=DialogResult.Cancel,AutoSize=true};var load=new Button{Text="Carregar no editor",AutoSize=true,Enabled=false};var update=new Button{Text="Atualizar SQL selecionada",AutoSize=true,Enabled=false};var remove=new Button{Text="Excluir",AutoSize=true,Enabled=false};var save=new Button{Text="Salvar SQL atual...",AutoSize=true};buttons.Controls.Add(close);buttons.Controls.Add(load);buttons.Controls.Add(update);buttons.Controls.Add(remove);buttons.Controls.Add(save);root.Controls.Add(buttons,0,2);root.SetColumnSpan(buttons,2);form.AcceptButton=load;form.CancelButton=close;
            list.SelectedIndexChanged+=(s,e)=>{bool has=selected()!=null;load.Enabled=has;update.Enabled=has;remove.Enabled=has;};
            Action loadSelected=delegate{SavedSqlEntry item=selected();if(item==null)return;if(!String.Equals(sqlBox.Text,item.Sql,StringComparison.Ordinal)&&!String.IsNullOrWhiteSpace(sqlBox.Text)&&MessageBox.Show(this,"Carregar '"+item.Name+"' vai substituir o conteúdo atual do editor. Deseja continuar?","Substituir SQL do editor",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;sqlBox.Text=item.Sql??"";sqlBox.SelectionStart=sqlBox.TextLength;sqlBox.SelectionLength=0;sqlBox.Focus();status.Text="Consulta '"+item.Name+"' carregada no editor.";status.ForeColor=Color.DarkGreen;form.Close();};
            load.Click+=(s,e)=>loadSelected();list.DoubleClick+=(s,e)=>loadSelected();
            update.Click+=(s,e)=>{SavedSqlEntry item=selected();if(item==null)return;if(String.IsNullOrWhiteSpace(sqlBox.Text)){MessageBox.Show(this,"O editor está vazio. Digite ou carregue o SQL que substituirá a consulta salva.","SQL vazio",MessageBoxButtons.OK,MessageBoxIcon.Information);return;}if(MessageBox.Show(this,"Substituir o SQL salvo de '"+item.Name+"' pelo conteúdo atual do editor?","Atualizar consulta salva",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;item.Sql=sqlBox.Text;item.UpdatedAt=DateTime.Now.ToString("o",System.Globalization.CultureInfo.InvariantCulture);if(WriteSavedSqlEntries(all)){status.Text="SQL da consulta '"+item.Name+"' atualizado.";status.ForeColor=Color.DarkGreen;showPreview();}};
            remove.Click+=(s,e)=>{SavedSqlEntry item=selected();if(item==null)return;if(MessageBox.Show(this,"Excluir permanentemente a consulta salva '"+item.Name+"'?","Excluir consulta salva",MessageBoxButtons.YesNo,MessageBoxIcon.Warning)!=DialogResult.Yes)return;all.Remove(item);entries.Remove(item);if(WriteSavedSqlEntries(all)){refresh();status.Text="Consulta salva excluída.";status.ForeColor=Color.DarkGreen;}};
            save.Click+=(s,e)=>{SaveCurrentSqlAsSaved();all=ReadSavedSqlEntries();entries=all.FindAll(delegate(SavedSqlEntry item){return String.Equals(item.Database,database,StringComparison.OrdinalIgnoreCase)&&!String.IsNullOrWhiteSpace(item.Name);});entries.Sort(delegate(SavedSqlEntry a,SavedSqlEntry b){return String.Compare(b.UpdatedAt,a.UpdatedAt,StringComparison.OrdinalIgnoreCase);});refresh();};
            if(entries.Count>0)list.SelectedIndex=0;form.ShowDialog(this);
        }
    }    void GridKeyDown(object sender,KeyEventArgs e) {
        DataGridView g=sender as DataGridView;
        if(g!=null&&(e.KeyCode==Keys.Home||e.KeyCode==Keys.End)){NavigateGridHomeEnd(g,e.KeyCode==Keys.End,e.Control);e.Handled=true;e.SuppressKeyPress=true;return;}
        if(e.KeyCode==Keys.Enter&&activeState!=null&&activeState.Editing){SaveEdits();e.Handled=true;e.SuppressKeyPress=true;}
    }
    void NavigateGridHomeEnd(DataGridView g,bool toEnd,bool wholeGrid) {
        if(g==null||g.Rows.Count==0||g.Columns.Count==0)return;
        int rowIndex=g.CurrentCell==null?0:g.CurrentCell.RowIndex;
        if(wholeGrid)rowIndex=toEnd?g.Rows.Count-1:0;
        if(rowIndex<0||rowIndex>=g.Rows.Count)return;
        List<DataGridViewColumn> dataColumns=new List<DataGridViewColumn>();
        foreach(DataGridViewColumn column in g.Columns){
            if(!column.Visible||String.Equals(column.Name,"CS_SELECT_ROW",StringComparison.OrdinalIgnoreCase)||column.Name.StartsWith("CS_BLOB_OPEN_",StringComparison.OrdinalIgnoreCase)||column.Name.StartsWith("CS_INTERNAL_",StringComparison.OrdinalIgnoreCase))continue;
            dataColumns.Add(column);
        }
        if(dataColumns.Count==0)return;
        dataColumns.Sort(delegate(DataGridViewColumn a,DataGridViewColumn b){return a.DisplayIndex.CompareTo(b.DisplayIndex);});
        DataGridViewColumn target=null;
        if(wholeGrid&&g.CurrentCell!=null){
            foreach(DataGridViewColumn column in dataColumns)if(column.Index==g.CurrentCell.ColumnIndex){target=column;break;}
        }
        if(target==null)target=toEnd?dataColumns[dataColumns.Count-1]:dataColumns[0];
        try{
            g.CurrentCell=g.Rows[rowIndex].Cells[target.Index];
            if(!target.Frozen){
                List<DataGridViewColumn> scrolling=new List<DataGridViewColumn>();
                foreach(DataGridViewColumn column in g.Columns)if(column.Visible&&!column.Frozen)scrolling.Add(column);
                scrolling.Sort(delegate(DataGridViewColumn a,DataGridViewColumn b){return a.DisplayIndex.CompareTo(b.DisplayIndex);});
                int targetPosition=scrolling.FindIndex(delegate(DataGridViewColumn column){return column.Index==target.Index;});
                if(targetPosition>=0&&scrolling.Count>0){
                    int visibleCount=Math.Max(1,g.DisplayedColumnCount(false));
                    int firstPosition=Math.Max(0,targetPosition-visibleCount+1);
                    firstPosition=Math.Min(firstPosition,Math.Max(0,scrolling.Count-visibleCount));
                    g.FirstDisplayedScrollingColumnIndex=scrolling[firstPosition].Index;
                }
            }
            g.Focus();
        }catch(Exception ex){status.Text="Não foi possível navegar até a célula solicitada. Detalhe: "+ex.Message;status.ForeColor=Color.DarkRed;}
    }    void CenterGridCell(DataGridView g,int row,int column) {
        if(g==null||row<0||column<0||row>=g.Rows.Count||column>=g.Columns.Count)return;
        try {
            int visibleRows=Math.Max(1,g.DisplayedRowCount(false));
            int firstRow=Math.Max(0,row-visibleRows/2);
            firstRow=Math.Min(firstRow,Math.Max(0,g.Rows.Count-visibleRows));
            if(!g.Rows[firstRow].Frozen)g.FirstDisplayedScrollingRowIndex=firstRow;
        } catch {}
        try {
            List<DataGridViewColumn> scrollable=new List<DataGridViewColumn>();
            for(int i=0;i<g.Columns.Count;i++)if(g.Columns[i].Visible&&!g.Columns[i].Frozen)scrollable.Add(g.Columns[i]);
            int target=scrollable.FindIndex(delegate(DataGridViewColumn item){return item.Index==column;});
            if(target<0||scrollable.Count==0)return;
            int visibleColumns=Math.Max(1,g.DisplayedColumnCount(false));
            int first=Math.Max(0,target-visibleColumns/2);
            first=Math.Min(first,Math.Max(0,scrollable.Count-visibleColumns));
            g.FirstDisplayedScrollingColumnIndex=scrollable[first].Index;
        } catch {}
    }
    void HighlightSearchColumn(DataGridView g,int column) {
        foreach(QueryResultState state in queryStates)if(state.Grid!=null){state.SearchHighlightColumn=-1;state.Grid.Invalidate();}
        QueryResultState current=g==null?null:g.Tag as QueryResultState;
        if(current!=null&&column>=0&&column<g.Columns.Count){current.SearchHighlightColumn=column;g.Invalidate();}
    }
    void FindNext(bool ask) {
        bool searchGrid=activeState!=null&&activeState.Grid!=null&&(activeState.Grid.ContainsFocus||!sqlBox.ContainsFocus);
        if(ask){string term=AskText("Localizar","Texto para localizar:",lastSearch);if(term==null||term.Length==0)return;lastSearch=term;}
        if(String.IsNullOrEmpty(lastSearch)){status.Text="Pressione F3 e digite o texto que deseja localizar.";return;}
        if(!searchGrid){int start=sqlBox.SelectionStart+sqlBox.SelectionLength;int found=sqlBox.Text.IndexOf(lastSearch,start,StringComparison.OrdinalIgnoreCase);if(found<0)found=sqlBox.Text.IndexOf(lastSearch,0,StringComparison.OrdinalIgnoreCase);if(found>=0){sqlBox.Select(found,lastSearch.Length);sqlBox.Focus();status.Text="Texto encontrado no editor SQL.";status.ForeColor=Color.DarkGreen;}else{status.Text="Texto não encontrado no editor SQL.";status.ForeColor=Color.DarkGoldenrod;}return;}
        DataGridView g=activeState.Grid;HighlightSearchColumn(g,-1);int columns=g.Columns.Count;if(columns==0){status.Text="Não há colunas para pesquisar.";status.ForeColor=Color.DarkGoldenrod;return;}DataView view=activeState.Table.DefaultView;int rowCount=Math.Min(view.Count,g.Rows.Count);if(rowCount==0){status.Text="A grade não contém registros para pesquisar.";status.ForeColor=Color.DarkGoldenrod;return;}
        int currentColumn=g.CurrentCell==null?-1:g.CurrentCell.ColumnIndex;for(int step=0;step<columns;step++){int c=currentColumn<0?step:(currentColumn+step+1)%columns;if(c==currentColumn)continue;if(g.Columns[c].Visible&&g.Columns[c].HeaderText.IndexOf(lastSearch,StringComparison.OrdinalIgnoreCase)>=0){int row=g.CurrentCell==null?0:Math.Min(g.CurrentCell.RowIndex,rowCount-1);g.CurrentCell=g.Rows[row].Cells[c];g.ClearSelection();g.Rows[row].Cells[c].Selected=true;HighlightSearchColumn(g,c);CenterGridCell(g,row,c);CloseCellTextSelection();g.Focus();status.Text="Campo encontrado: "+g.Columns[c].HeaderText+". F4 localiza o próximo campo.";status.ForeColor=Color.DarkGreen;return;}}
        int total=rowCount*columns;int startIndex=g.CurrentCell==null?0:g.CurrentCell.RowIndex*columns+g.CurrentCell.ColumnIndex+1;
        for(int i=0;i<total;i++){int flat=(startIndex+i)%total;int r=flat/columns,c=flat%columns;DataGridViewColumn column=g.Columns[c];if(!column.Visible||String.IsNullOrWhiteSpace(column.DataPropertyName))continue;object value=g.Rows[r].Cells[c].Value;if(value!=null&&value!=DBNull.Value&&Convert.ToString(value).IndexOf(lastSearch,StringComparison.OrdinalIgnoreCase)>=0){g.CurrentCell=g.Rows[r].Cells[c];g.ClearSelection();g.Rows[r].Cells[c].Selected=true;HighlightSearchColumn(g,c);CenterGridCell(g,r,c);CloseCellTextSelection();g.Focus();status.Text="Texto encontrado na grade: linha "+(r+1).ToString()+", campo "+g.Columns[c].HeaderText+".";status.ForeColor=Color.DarkGreen;return;}}
        status.Text="Não encontrei '"+lastSearch+"' nesta grade. Pressione F3 para pesquisar outro texto.";status.ForeColor=Color.DarkGoldenrod;
    }    void ToggleSqlCase() { int start=sqlBox.SelectionStart,length=sqlBox.SelectionLength;if(length==0){int line=sqlBox.GetLineFromCharIndex(start),lineStart=sqlBox.GetFirstCharIndexFromLine(line);string[] lines=sqlBox.Lines;if(lineStart<0||line>=lines.Length)return;start=lineStart;length=lines[line].Length;}string t=sqlBox.Text.Substring(start,length);sqlBox.Select(start,length);sqlBox.SelectedText=t==t.ToUpperInvariant()?t.ToLowerInvariant():t.ToUpperInvariant();sqlBox.Focus(); }
    void FormatSql(bool selected) { int start=selected?sqlBox.SelectionStart:0,length=selected?sqlBox.SelectionLength:sqlBox.Text.Length;if(length==0)return;string t=sqlBox.Text.Substring(start,length);t=Regex.Replace(t,@"\s+(SELECT|FROM|WHERE|GROUP\s+BY|ORDER\s+BY|HAVING|JOIN|LEFT\s+JOIN|RIGHT\s+JOIN|INNER\s+JOIN|UNION|UPDATE|SET|VALUES|INSERT\s+INTO|DELETE\s+FROM)\b",Environment.NewLine+"$1",RegexOptions.IgnoreCase);t=Regex.Replace(t,@"\b(SELECT|FROM|WHERE|GROUP\s+BY|ORDER\s+BY|HAVING|JOIN|LEFT\s+JOIN|RIGHT\s+JOIN|INNER\s+JOIN|UNION|UPDATE|SET|VALUES|INSERT\s+INTO|DELETE\s+FROM)\b",delegate(Match m){return m.Value.ToUpperInvariant();},RegexOptions.IgnoreCase);sqlBox.Select(start,length);sqlBox.SelectedText=t;sqlBox.Focus(); }
    void ReplaceSqlText() { string find=AskText("Substituir","Texto a localizar:","");if(String.IsNullOrEmpty(find))return;string replacement=AskText("Substituir","Substituir por:","");if(replacement==null)return;int i=sqlBox.Text.IndexOf(find,sqlBox.SelectionStart,StringComparison.OrdinalIgnoreCase);if(i<0)i=sqlBox.Text.IndexOf(find,StringComparison.OrdinalIgnoreCase);if(i<0){status.Text="Não encontrei '"+find+"' no editor SQL.";status.ForeColor=Color.DarkGoldenrod;return;}sqlBox.Select(i,find.Length);sqlBox.SelectedText=replacement;sqlBox.Focus();status.Text="Texto substituído no editor SQL.";status.ForeColor=Color.DarkGreen; }
    void DuplicateSqlLine() { int line=sqlBox.GetLineFromCharIndex(sqlBox.SelectionStart),start=sqlBox.GetFirstCharIndexFromLine(line);string[] lines=sqlBox.Lines;if(start<0||line>=lines.Length)return;string value=lines[line];sqlBox.Select(start,value.Length);sqlBox.SelectedText=value+Environment.NewLine+value; }
    void MoveSqlLine(int direction) { int line=sqlBox.GetLineFromCharIndex(sqlBox.SelectionStart);string[] lines=sqlBox.Lines;int other=line+direction;if(other<0||other>=lines.Length)return;string value=lines[line];lines[line]=lines[other];lines[other]=value;sqlBox.Lines=lines;sqlBox.SelectionStart=sqlBox.GetFirstCharIndexFromLine(other); }
    void ApplyGlobalFilter(DataGridView g) { if(g==null||!(g.DataSource is DataTable))return;string term=AskText("Filtro global","Mostrar linhas que contenham:","");if(term==null)return;QueryResultState state=g.Tag as QueryResultState;if(state!=null&&state.QuickFilterInput!=null){state.QuickFilterInput.Text=term;ApplyQuickGridFilter(state,state.QuickFilterInput,state.QuickFilterCount);return;}DataTable t=(DataTable)g.DataSource;t.DefaultView.RowFilter=BuildGridFilterExpression(t,term); }
    void CopySelectedGridRow(DataGridView g) { if(g.CurrentRow==null)return;var values=new List<string>();foreach(DataGridViewCell c in g.CurrentRow.Cells)if(c.Visible&&!String.Equals(c.OwningColumn.Name,"CS_SELECT_ROW",StringComparison.OrdinalIgnoreCase))values.Add(Convert.ToString(c.Value));Clipboard.SetText(String.Join("\t",values.ToArray())); }
    static bool IsScriptColumn(QueryResultState state,DataGridViewColumn column) { if(column==null||!column.Visible||String.Equals(column.Name,DbKeyLocatorColumn,StringComparison.OrdinalIgnoreCase)||column.Name.StartsWith("CS_INTERNAL_",StringComparison.OrdinalIgnoreCase)||column.Name.StartsWith("CS_BLOB_OPEN_",StringComparison.OrdinalIgnoreCase)||String.Equals(column.Name,"CS_SELECT_ROW",StringComparison.OrdinalIgnoreCase)||!Regex.IsMatch(column.Name,@"^[A-Za-z][A-Za-z0-9_$]*$"))return false;if(state!=null&&state.FieldTypes.Count>0&&!state.FieldTypes.ContainsKey(column.Name))return false;return true; }
    List<string> GetBlobIds(IEnumerable<DataGridViewRow> rows,List<DataGridViewColumn> columns,QueryResultState state) { var ids=new List<string>();var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);foreach(DataGridViewRow row in rows){if(row==null||row.IsNewRow)continue;foreach(DataGridViewColumn column in columns){int type;if(!state.FieldTypes.TryGetValue(column.Name,out type)||type!=261)continue;object value=row.Cells[column.Index].Value;if(value==null||value==DBNull.Value||String.Equals(Convert.ToString(value).Trim(),"<null>",StringComparison.OrdinalIgnoreCase))continue;string id=Convert.ToString(value).Trim();if(!Regex.IsMatch(id,@"^[0-9A-Fa-f]+:[0-9A-Fa-f]+$"))throw new InvalidOperationException("O Firebird não forneceu o identificador do BLOB no campo "+column.Name+". Execute novamente a consulta e tente gerar o script.");if(seen.Add(id))ids.Add(id);}}return ids; }
    Dictionary<string,byte[]> DumpBlobValues(IEnumerable<string> blobIds,string exe,string database,string password) { var files=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);var values=new Dictionary<string,byte[]>(StringComparer.OrdinalIgnoreCase);foreach(string id in blobIds){if(!files.ContainsKey(id))files[id]=Path.Combine(Path.GetTempPath(),"CSQL_"+Guid.NewGuid().ToString("N")+".blob");}if(files.Count==0)return values;if(String.IsNullOrWhiteSpace(exe)||!File.Exists(exe))throw new InvalidOperationException("Não foi localizado o isql.exe necessário para ler os campos BLOB.");try{var psi=new ProcessStartInfo{FileName=exe,Arguments="-q -ch UTF8",WorkingDirectory=Path.GetDirectoryName(exe),UseShellExecute=false,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true,CreateNoWindow=true,StandardOutputEncoding=FirebirdOutputText.Encoding,StandardErrorEncoding=FirebirdOutputText.Encoding};ClearInheritedFirebirdCredentials(psi);using(var p=new Process{StartInfo=psi}){if(!p.Start())throw new InvalidOperationException("Não foi possível iniciar o isql.exe para ler os BLOBs.");Task<string> stdout=p.StandardOutput.ReadToEndAsync(),stderr=p.StandardError.ReadToEndAsync();string db=FirebirdConnectionTarget(database).Replace("'","''"),pw=(password??"").Replace("'","''");WriteIsqlInput(p,"CONNECT '"+db+"' USER 'SYSDBA' PASSWORD '"+pw+"';");WriteIsqlInput(p,"SET BLOB;");foreach(var pair in files)WriteIsqlInput(p,"BLOBDUMP "+pair.Key+" \""+pair.Value.Replace("\"","\"\"")+"\";");WriteIsqlInput(p,"QUIT;");CloseIsqlInput(p);p.WaitForExit();string output=stdout.Result+Environment.NewLine+stderr.Result;foreach(var pair in files){if(!File.Exists(pair.Value))throw new InvalidOperationException("Não foi possível ler o conteúdo completo do BLOB "+pair.Key+".\r\n\r\n"+output.Trim());values[pair.Key]=File.ReadAllBytes(pair.Value);}}return values;}finally{foreach(string file in files.Values)try{if(File.Exists(file))File.Delete(file);}catch{}} }
    Encoding GetBlobEncoding(QueryResultState state,string column) { string charset="";if(state!=null)state.FieldCharacterSets.TryGetValue(column??"",out charset);string name=(charset??"").Replace("_","").Replace("-","").ToUpperInvariant();try{if(name=="UTF8")return new UTF8Encoding(false,true);if(name=="WIN1252"||name=="WINDOWS1252")return Encoding.GetEncoding(1252);if(name=="ISO88591")return Encoding.GetEncoding(28591);if(name=="DOS437")return Encoding.GetEncoding(437);if(name=="DOS850")return Encoding.GetEncoding(850);if(name=="ASCII")return Encoding.ASCII;if(name=="OCTETS")return Encoding.Default;if(name.Length>0&&name!="NONE")return Encoding.GetEncoding(charset);}catch{}return Encoding.Default; }
    string BuildBlobSqlExpression(byte[] bytes,QueryResultState state,string column) { int subtype=0;if(state!=null)state.FieldSubTypes.TryGetValue(column??"",out subtype);if(subtype==1){string text=GetBlobEncoding(state,column).GetString(bytes);return BuildTextBlobSqlExpression(text,"TEXT CHARACTER SET UTF8");}if(subtype!=0)throw new InvalidOperationException("O subtipo "+subtype.ToString()+" do campo BLOB "+column+" não pode ser exportado como SQL com segurança. Exporte o conteúdo bruto pelo visualizador do BLOB.");if(bytes.Length==0)return "CAST(X'' AS BLOB SUB_TYPE BINARY)";var binary=new List<string>();for(int offset=0;offset<bytes.Length;offset+=8000){int count=Math.Min(8000,bytes.Length-offset);var hex=new StringBuilder(count*2);for(int i=0;i<count;i++)hex.Append(bytes[offset+i].ToString("X2"));binary.Add("CAST(X'"+hex.ToString()+"' AS BLOB SUB_TYPE BINARY)");}return String.Join(" || ",binary.ToArray()); }
    string BuildTextBlobSqlExpression(string text,string subtype) { if(String.IsNullOrEmpty(text))return "CAST(_UTF8 '' AS BLOB SUB_TYPE "+subtype+")";var parts=new List<string>();for(int offset=0;offset<text.Length;){int count=Math.Min(2000,text.Length-offset);if(offset+count<text.Length&&count>0&&Char.IsHighSurrogate(text[offset+count-1])&&Char.IsLowSurrogate(text[offset+count]))count--;string chunk=text.Substring(offset,count);parts.Add("CAST(_UTF8 '"+chunk.Replace("'","''")+"' AS BLOB SUB_TYPE "+subtype+")");offset+=count;}return String.Join(" || ",parts.ToArray()); }
    Dictionary<string,string> PrepareBlobExpressions(IEnumerable<DataGridViewRow> rows,List<DataGridViewColumn> columns,QueryResultState state) { var ids=GetBlobIds(rows,columns,state);if(ids.Count==0)return new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);string exe=IsqlPath();if(String.IsNullOrWhiteSpace(exe))throw new InvalidOperationException("Geração cancelada: não foi localizado o isql.exe para ler os BLOBs.");Dictionary<string,byte[]> data=DumpBlobValues(ids,exe,dbBox.Text,passBox.Text);var expressions=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);foreach(string id in ids){byte[] bytes;if(!data.TryGetValue(id,out bytes))throw new InvalidOperationException("O conteúdo do BLOB "+id+" não foi carregado.");string field="";foreach(DataGridViewColumn column in columns){int type;if(state.FieldTypes.TryGetValue(column.Name,out type)&&type==261){foreach(DataGridViewRow row in rows){if(row==null||row.IsNewRow)continue;if(String.Equals(Convert.ToString(row.Cells[column.Index].Value).Trim(),id,StringComparison.OrdinalIgnoreCase)){field=column.Name;break;}}if(field.Length>0)break;}}expressions[id]=BuildBlobSqlExpression(bytes,state,field);}return expressions; }
    string SqlScriptValue(object value,QueryResultState state,string column,Dictionary<string,string> blobExpressions) { int type;if(value!=null&&value!=DBNull.Value&&state!=null&&state.FieldTypes.TryGetValue(column??"",out type)&&type==261&&!String.Equals(Convert.ToString(value).Trim(),"<null>",StringComparison.OrdinalIgnoreCase)){string expression;if(blobExpressions==null||!blobExpressions.TryGetValue(Convert.ToString(value).Trim(),out expression))throw new InvalidOperationException("Não encontrei o conteúdo BLOB de "+column+" para incluir no script.");return expression;}return SqlLiteralForColumn(value,state,column); }
    void GenerateInsertForSelectedRow(DataGridView g) { QueryResultState state=g==null?null:g.Tag as QueryResultState;if(g==null||g.CurrentRow==null||state==null||state.TableName.Length==0)return;if(!state.MetadataLoaded)LoadEditMetadata(state);var cols=new List<string>();var values=new List<DataGridViewColumn>();foreach(DataGridViewColumn c in g.Columns)if(IsScriptColumn(state,c)){cols.Add(SqlIdentifier(c.Name));values.Add(c);}if(cols.Count==0){MessageBox.Show(this,"Não encontrei campos válidos da tabela para gerar o INSERT.","INSERT indisponível",MessageBoxButtons.OK,MessageBoxIcon.Information);return;}try{var rows=new List<DataGridViewRow>{g.CurrentRow};Dictionary<string,string> blobs=PrepareBlobExpressions(rows,values,state);var vals=new List<string>();foreach(DataGridViewColumn c in values)vals.Add(SqlScriptValue(g.CurrentRow.Cells[c.Index].Value,state,c.Name,blobs));sqlBox.Text="INSERT INTO "+SqlIdentifier(state.TableName)+" ("+String.Join(", ",cols.ToArray())+")\r\nVALUES ("+String.Join(", ",vals.ToArray())+");";sqlBox.Focus();}catch(Exception ex){MessageBox.Show(this,"Não foi possível gerar o INSERT.\r\n\r\n"+ex.Message,"Falha ao gerar INSERT",MessageBoxButtons.OK,MessageBoxIcon.Warning);} }
    List<DataGridViewRow> GetAllResultRows(DataGridView g) { var rows=new List<DataGridViewRow>();if(g!=null)foreach(DataGridViewRow row in g.Rows)if(!row.IsNewRow)rows.Add(row);return rows; }
    List<DataGridViewRow> GetMarkedRows(DataGridView g) { var rows=new List<DataGridViewRow>();if(g==null||!g.Columns.Contains("CS_SELECT_ROW")||!g.Columns["CS_SELECT_ROW"].Visible)return rows;if(g.IsCurrentCellDirty)g.CommitEdit(DataGridViewDataErrorContexts.Commit);foreach(DataGridViewRow row in g.Rows){if(row.IsNewRow)continue;object value=row.Cells["CS_SELECT_ROW"].Value;bool marked=value!=null&&value!=DBNull.Value&&(value is bool?(bool)value:String.Equals(Convert.ToString(value),"true",StringComparison.OrdinalIgnoreCase)||String.Equals(Convert.ToString(value),"1",StringComparison.OrdinalIgnoreCase));if(marked)rows.Add(row);}return rows; }
    void ShowColumnVisibilityDialog(DataGridView target) {
        if(target==null||target.IsDisposed)return;
        var choices=new List<GridColumnChoice>();var checkedState=new Dictionary<DataGridViewColumn,bool>();
        foreach(DataGridViewColumn column in target.Columns){if(column.Name.StartsWith("CS_INTERNAL_",StringComparison.OrdinalIgnoreCase)||column.Name.StartsWith("CS_BLOB_OPEN_",StringComparison.OrdinalIgnoreCase)||String.Equals(column.Name,"CS_SELECT_ROW",StringComparison.OrdinalIgnoreCase))continue;choices.Add(new GridColumnChoice{Column=column});checkedState[column]=column.Visible;}
        using(var form=new Form{Text="Colunas visíveis",Width=500,Height=590,MinimumSize=new Size(400,430),StartPosition=FormStartPosition.CenterParent,Icon=this.Icon}){
            var root=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=4,Padding=new Padding(12)};root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));root.RowStyles.Add(new RowStyle(SizeType.AutoSize));root.RowStyles.Add(new RowStyle(SizeType.AutoSize));root.RowStyles.Add(new RowStyle(SizeType.Percent,100));root.RowStyles.Add(new RowStyle(SizeType.AutoSize));form.Controls.Add(root);
            var heading=new Label{Text="Pesquise os campos e marque os que quer exibir.",AutoSize=true,ForeColor=Color.FromArgb(45,55,65),Margin=new Padding(2,2,2,8)};root.Controls.Add(heading,0,0);
            var searchPanel=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1,Margin=new Padding(0,0,0,6)};searchPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));searchPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));searchPanel.Controls.Add(new Label{Text="Localizar campo:",AutoSize=true,Anchor=AnchorStyles.Left,Margin=new Padding(2,5,8,3)},0,0);var search=new TextBox{Dock=DockStyle.Fill,Margin=new Padding(0,2,0,3)};searchPanel.Controls.Add(search,1,0);root.Controls.Add(searchPanel,0,1);
            var checkList=new CheckedListBox{Dock=DockStyle.Fill,CheckOnClick=true,IntegralHeight=false,HorizontalScrollbar=true,Font=new Font(SystemFonts.MessageBoxFont.FontFamily,9),Margin=new Padding(0,0,0,6)};root.Controls.Add(checkList,0,2);
            var footer=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=2,Margin=Padding.Empty};footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));footer.RowStyles.Add(new RowStyle(SizeType.AutoSize));footer.RowStyles.Add(new RowStyle(SizeType.AutoSize));var count=new Label{AutoSize=true,ForeColor=Color.DimGray,Margin=new Padding(2,5,4,8)};footer.Controls.Add(count,0,0);var bulk=new FlowLayoutPanel{AutoSize=true,WrapContents=false,FlowDirection=FlowDirection.LeftToRight,Margin=Padding.Empty};var showMatches=new Button{Text="Marcar encontrados",AutoSize=true};var hideMatches=new Button{Text="Desmarcar encontrados",AutoSize=true};bulk.Controls.Add(showMatches);bulk.Controls.Add(hideMatches);footer.Controls.Add(bulk,1,0);
            var buttons=new FlowLayoutPanel{AutoSize=true,WrapContents=false,FlowDirection=FlowDirection.RightToLeft,Margin=new Padding(0,6,0,0)};var cancel=new Button{Text="Cancelar",AutoSize=true,DialogResult=DialogResult.Cancel};var apply=new Button{Text="Aplicar",AutoSize=true};buttons.Controls.Add(cancel);buttons.Controls.Add(apply);footer.Controls.Add(buttons,0,1);footer.SetColumnSpan(buttons,2);root.Controls.Add(footer,0,3);
            bool rebuilding=false;Func<GridColumnChoice,bool> matches=delegate(GridColumnChoice choice){string term=search.Text.Trim();return term.Length==0||choice.Column.Name.IndexOf(term,StringComparison.CurrentCultureIgnoreCase)>=0||choice.Column.HeaderText.IndexOf(term,StringComparison.CurrentCultureIgnoreCase)>=0;};
            Action refresh=delegate{rebuilding=true;checkList.BeginUpdate();checkList.Items.Clear();string term=search.Text.Trim();foreach(GridColumnChoice choice in choices){if(term.Length>0&&choice.Column.Name.IndexOf(term,StringComparison.CurrentCultureIgnoreCase)<0&&choice.Column.HeaderText.IndexOf(term,StringComparison.CurrentCultureIgnoreCase)<0)continue;int item=checkList.Items.Add(choice);checkList.SetItemChecked(item,checkedState[choice.Column]);}checkList.EndUpdate();rebuilding=false;count.Text=checkList.Items.Count.ToString("N0")+" de "+choices.Count.ToString("N0")+" campo(s)";};
            var debounce=new System.Windows.Forms.Timer{Interval=180};debounce.Tick+=(sender,args)=>{debounce.Stop();refresh();};search.TextChanged+=(sender,args)=>{debounce.Stop();debounce.Start();};checkList.ItemCheck+=(sender,args)=>{if(rebuilding||args.Index<0||args.Index>=checkList.Items.Count)return;GridColumnChoice choice=checkList.Items[args.Index] as GridColumnChoice;if(choice!=null)checkedState[choice.Column]=args.NewValue==CheckState.Checked;};
            Action<bool> setMatches=delegate(bool visible){foreach(GridColumnChoice choice in choices)if(matches(choice))checkedState[choice.Column]=visible;refresh();};showMatches.Click+=(sender,args)=>setMatches(true);hideMatches.Click+=(sender,args)=>setMatches(false);
            apply.Click+=(sender,args)=>{int visibleCount=0;foreach(GridColumnChoice choice in choices)if(checkedState[choice.Column])visibleCount++;if(visibleCount==0){MessageBox.Show(form,"Mantenha pelo menos uma coluna visível.","Nenhuma coluna selecionada",MessageBoxButtons.OK,MessageBoxIcon.Information);return;}foreach(GridColumnChoice choice in choices)choice.Column.Visible=checkedState[choice.Column];form.DialogResult=DialogResult.OK;form.Close();};
            form.AcceptButton=apply;form.CancelButton=cancel;refresh();form.ShowDialog(this);debounce.Stop();debounce.Dispose();
        }
    }    void ToggleRowSelection(DataGridView g,ToolStripMenuItem item) { if(g==null||!g.Columns.Contains("CS_SELECT_ROW"))return;DataGridViewColumn selection=g.Columns["CS_SELECT_ROW"];selection.Visible=!selection.Visible;item.Checked=selection.Visible;item.Text=selection.Visible?"Ocultar seleção de linhas":"Ativar seleção de linhas";QueryResultState state=g.Tag as QueryResultState;if(selection.Visible){g.ReadOnly=false;selection.ReadOnly=false;if(state==null||!state.Editing)foreach(DataGridViewColumn column in g.Columns)if(!String.Equals(column.Name,"CS_SELECT_ROW",StringComparison.OrdinalIgnoreCase))column.ReadOnly=true;}else if(state==null||!state.Editing)g.ReadOnly=true; }
    void GenerateBatchSql(DataGridView g,bool insert,bool selectedOnly=false) {
        QueryResultState state=g==null?null:g.Tag as QueryResultState;if(state==null||String.IsNullOrWhiteSpace(state.TableName)){MessageBox.Show(this,"Não foi possível identificar a tabela deste resultado.","Gerar script",MessageBoxButtons.OK,MessageBoxIcon.Information);return;}
        if(inlineCellEditor!=null&&Object.ReferenceEquals(inlineCellEditorGrid,g))CloseInlineCellEditor(true);
        var chosenRows=selectedOnly?GetMarkedRows(g):GetAllResultRows(g);if(selectedOnly&&chosenRows.Count==0){MessageBox.Show(this,"Marque ao menos uma linha na coluna Selecionar antes de gerar o script.","Nenhuma linha marcada",MessageBoxButtons.OK,MessageBoxIcon.Information);return;}if(chosenRows.Count==0){MessageBox.Show(this,"O resultado está vazio. Execute uma consulta que retorne registros antes de gerar o script.","Nenhum registro no resultado",MessageBoxButtons.OK,MessageBoxIcon.Information);return;}
        var keyIndexes=new List<int>();if(!insert){if(!state.MetadataLoaded)LoadEditMetadata(state);if(state.PrimaryKey.Count==0){MessageBox.Show(this,"Não consegui localizar a chave primária nos metadados da tabela '"+state.TableName+"'. No seu caso, confirme que o banco conectado tem a chave AUTO_ definida como PRIMARY KEY e tente gerar novamente.","UPDATE indisponível",MessageBoxButtons.OK,MessageBoxIcon.Information);return;}foreach(string key in state.PrimaryKey){int idx=-1;for(int i=0;i<g.Columns.Count;i++)if(String.Equals(g.Columns[i].Name,key,StringComparison.OrdinalIgnoreCase)){idx=i;break;}if(idx<0){MessageBox.Show(this,"A coluna da chave primária '"+key+"' não está no resultado. Use SELECT * FROM "+state.TableName+" para gerar os UPDATEs.","UPDATE indisponível",MessageBoxButtons.OK,MessageBoxIcon.Information);return;}keyIndexes.Add(idx);}}
        if(!state.MetadataLoaded)LoadEditMetadata(state);string action=insert?"INSERT":"UPDATE";string safeName=Regex.Replace(state.TableName,@"[^A-Za-z0-9_-]","_");
        string exportTimestamp=DateTime.Now.ToString("yyyyMMdd_HHmmss",System.Globalization.CultureInfo.InvariantCulture);using(var dialog=new SaveFileDialog{Title="Salvar script "+action+" em lote",Filter="Script SQL (*.sql)|*.sql|Texto (*.txt)|*.txt",DefaultExt="sql",AddExtension=true,FileName=safeName+"_"+action.ToLowerInvariant()+(selectedOnly?"_selecionados_":"_todos_")+exportTimestamp+".sql"}){
            if(dialog.ShowDialog(this)!=DialogResult.OK)return;int generated=0;status.Text="Gerando script "+action+" para " + chosenRows.Count.ToString("N0")+" registros...";status.ForeColor=Color.DarkOrange;status.Refresh();
            try{using(var writer=new StreamWriter(dialog.FileName,false,new UTF8Encoding(true))){writer.WriteLine("-- Script "+action+" gerado pelo ConsultaSQL para "+chosenRows.Count.ToString()+" registro(s)"+(selectedOnly?" marcados.":"."));writer.WriteLine("-- Exportado em: "+DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss",System.Globalization.CultureInfo.InvariantCulture));writer.WriteLine("-- Revise o arquivo antes de executar.");writer.WriteLine();
                var visibleColumns=new List<DataGridViewColumn>();var cols=new List<string>();foreach(DataGridViewColumn c in g.Columns)if(IsScriptColumn(state,c)){visibleColumns.Add(c);cols.Add(SqlIdentifier(c.Name));}if(visibleColumns.Count==0)throw new InvalidOperationException("Não encontrei campos válidos da tabela para gerar o script.");var batchRows=new List<DataGridViewRow>(chosenRows);Dictionary<string,string> blobExpressions=PrepareBlobExpressions(batchRows,visibleColumns,state);
                foreach(DataGridViewRow row in batchRows){
                    if(insert){var vals=new List<string>();foreach(DataGridViewColumn c in visibleColumns){object v=row.Cells[c.Index].Value;vals.Add(SqlScriptValue(v,state,c.Name,blobExpressions));}writer.WriteLine("INSERT INTO "+SqlIdentifier(state.TableName)+" ("+String.Join(", ",cols.ToArray())+")");writer.WriteLine("VALUES ("+String.Join(", ",vals.ToArray())+");");writer.WriteLine();}
                    else{var sets=new List<string>();foreach(DataGridViewColumn c in visibleColumns){if(keyIndexes.Contains(c.Index)||IsCompanyScopeField(c.Name))continue;object v=row.Cells[c.Index].Value;sets.Add(SqlIdentifier(c.Name)+" = "+SqlScriptValue(v,state,c.Name,blobExpressions));}if(sets.Count==0)continue;var where=new List<string>();for(int i=0;i<state.PrimaryKey.Count;i++){object v=row.Cells[keyIndexes[i]].Value;where.Add(SqlIdentifier(state.PrimaryKey[i])+(v==null||v==DBNull.Value?" IS NULL":" = "+SqlLiteralForColumn(v,state,state.PrimaryKey[i])));}AppendCompanyScopeConditions(where,g,row,state);writer.WriteLine("UPDATE "+SqlIdentifier(state.TableName)+" SET "+String.Join(", ",sets.ToArray())+" WHERE "+String.Join(" AND ",where.ToArray())+";");}
                    generated++;
                }
            }status.Text="Arquivo SQL salvo com "+generated.ToString("N0")+" comando(s): "+dialog.FileName;status.ForeColor=Color.DarkGreen;MessageBox.Show(this,"Arquivo SQL criado e salvo com sucesso.\r\n\r\nTipo: "+action+"\r\nComandos gerados: "+generated.ToString("N0")+"\r\nLocal do arquivo:\r\n"+dialog.FileName+"\r\n\r\nOs comandos estão no arquivo e ainda não foram executados no banco. Os conteúdos BLOB foram incluídos no SQL.","Arquivo SQL salvo",MessageBoxButtons.OK,MessageBoxIcon.Information);GeneratedFileUX.AskOpenFolder(this,dialog.FileName,"Arquivo SQL salvo");
            }catch(Exception ex){status.Text="Falha ao gerar o script em lote.";status.ForeColor=Color.DarkRed;MessageBox.Show(this,"Não foi possível criar o arquivo SQL.\r\n\r\n"+ex.Message,"Falha ao gerar script",MessageBoxButtons.OK,MessageBoxIcon.Error);}
        }
    }
    void GenerateAllQueriesBatchSql(bool insert) {
        if(queryStates==null||queryStates.Count<2){MessageBox.Show(this,"Execute pelo menos dois SELECTs no editor para gerar um arquivo com todos os resultados.","Vários resultados necessários",MessageBoxButtons.OK,MessageBoxIcon.Information);return;}
        string action=insert?"INSERT":"UPDATE";var batches=new List<Tuple<QueryResultState,List<DataGridViewRow>,List<DataGridViewColumn>,List<int>>>();int totalRows=0,emptyResults=0;
        try{
            for(int queryIndex=0;queryIndex<queryStates.Count;queryIndex++){
                QueryResultState state=queryStates[queryIndex];DataGridView g=state==null?null:state.Grid;
                if(state==null||g==null||String.IsNullOrWhiteSpace(state.TableName))throw new InvalidOperationException("Não foi possível identificar a tabela da consulta "+(queryIndex+1).ToString()+". Use SELECT direto sobre uma tabela para gerar "+action+".");
                List<DataGridViewRow> rows=GetAllResultRows(g);if(rows.Count==0){emptyResults++;continue;}
                if(!state.MetadataLoaded)LoadEditMetadata(state);
                var columns=new List<DataGridViewColumn>();foreach(DataGridViewColumn column in g.Columns)if(IsScriptColumn(state,column))columns.Add(column);
                if(columns.Count==0)throw new InvalidOperationException("A consulta "+(queryIndex+1).ToString()+" não tem campos válidos visíveis para gerar "+action+".");
                var keyIndexes=new List<int>();
                if(!insert){
                    if(state.PrimaryKey.Count==0)throw new InvalidOperationException("A tabela "+state.TableName+" não tem chave primária nem índice único detectável. UPDATE seguro exige uma chave.");
                    foreach(string key in state.PrimaryKey){int index=-1;for(int i=0;i<g.Columns.Count;i++)if(String.Equals(g.Columns[i].Name,key,StringComparison.OrdinalIgnoreCase)){index=i;break;}if(index<0)throw new InvalidOperationException("A consulta "+(queryIndex+1).ToString()+" não trouxe a coluna de chave "+key+" da tabela "+state.TableName+". Inclua a chave primária no SELECT.");keyIndexes.Add(index);}
                }
                batches.Add(Tuple.Create(state,rows,columns,keyIndexes));totalRows+=rows.Count;
            }
            if(batches.Count==0){MessageBox.Show(this,"Todos os resultados estão vazios. Execute consultas que retornem registros antes de gerar o script.","Nenhum registro",MessageBoxButtons.OK,MessageBoxIcon.Information);return;}
            string timestamp=DateTime.Now.ToString("yyyyMMdd_HHmmss",System.Globalization.CultureInfo.InvariantCulture);using(var dialog=new SaveFileDialog{Title="Salvar "+action+" de todas as consultas",Filter="Script SQL (*.sql)|*.sql|Texto (*.txt)|*.txt",DefaultExt="sql",AddExtension=true,FileName="todas_as_consultas_"+action.ToLowerInvariant()+"_"+timestamp+".sql"}){
                if(dialog.ShowDialog(this)!=DialogResult.OK)return;int generated=0;status.Text="Gerando "+action+" para "+totalRows.ToString("N0")+" registros em "+batches.Count.ToString("N0")+" consultas...";status.ForeColor=Color.DarkOrange;status.Refresh();
                using(var writer=new StreamWriter(dialog.FileName,false,new UTF8Encoding(true))){writer.WriteLine("-- Script "+action+" gerado pelo ConsultaSQL para todos os resultados.");writer.WriteLine("-- Consultas com registros: "+batches.Count.ToString("N0")+"; registros: "+totalRows.ToString("N0")+"; consultas vazias ignoradas: "+emptyResults.ToString("N0")+".");writer.WriteLine("-- Exportado em: "+DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss",System.Globalization.CultureInfo.InvariantCulture));writer.WriteLine("-- Revise o arquivo antes de executar.");writer.WriteLine();
                    for(int batchIndex=0;batchIndex<batches.Count;batchIndex++){
                        QueryResultState state=batches[batchIndex].Item1;List<DataGridViewRow> rows=batches[batchIndex].Item2;List<DataGridViewColumn> columns=batches[batchIndex].Item3;List<int> keyIndexes=batches[batchIndex].Item4;var sqlColumns=new List<string>();foreach(DataGridViewColumn column in columns)sqlColumns.Add(SqlIdentifier(column.Name));
                        writer.WriteLine("-- Consulta "+(queryStates.IndexOf(state)+1).ToString()+"; tabela: "+state.TableName);writer.WriteLine("-- SQL: "+Regex.Replace(state.Sql??"",@"\s+"," ").Trim());
                        Dictionary<string,string> blobExpressions=PrepareBlobExpressions(rows,columns,state);
                        foreach(DataGridViewRow row in rows){
                            if(insert){var values=new List<string>();foreach(DataGridViewColumn column in columns)values.Add(SqlScriptValue(row.Cells[column.Index].Value,state,column.Name,blobExpressions));writer.WriteLine("INSERT INTO "+SqlIdentifier(state.TableName)+" ("+String.Join(", ",sqlColumns.ToArray())+")");writer.WriteLine("VALUES ("+String.Join(", ",values.ToArray())+");");}
                            else{var sets=new List<string>();foreach(DataGridViewColumn column in columns){if(keyIndexes.Contains(column.Index)||IsCompanyScopeField(column.Name))continue;sets.Add(SqlIdentifier(column.Name)+" = "+SqlScriptValue(row.Cells[column.Index].Value,state,column.Name,blobExpressions));}if(sets.Count==0)continue;var where=new List<string>();for(int i=0;i<state.PrimaryKey.Count;i++){object value=row.Cells[keyIndexes[i]].Value;where.Add(SqlIdentifier(state.PrimaryKey[i])+(value==null||value==DBNull.Value?" IS NULL":" = "+SqlLiteralForColumn(value,state,state.PrimaryKey[i])));}AppendCompanyScopeConditions(where,state.Grid,row,state);writer.WriteLine("UPDATE "+SqlIdentifier(state.TableName)+" SET "+String.Join(", ",sets.ToArray())+" WHERE "+String.Join(" AND ",where.ToArray())+";");}
                            generated++;
                        }
                        writer.WriteLine();
                    }
                }
                status.Text="Arquivo SQL salvo com "+generated.ToString("N0")+" comando(s) de "+batches.Count.ToString("N0")+" consultas: "+dialog.FileName;status.ForeColor=Color.DarkGreen;MessageBox.Show(this,"Arquivo SQL criado com sucesso.\r\n\r\nTipo: "+action+"\r\nConsultas incluídas: "+batches.Count.ToString("N0")+"\r\nComandos gerados: "+generated.ToString("N0")+(emptyResults>0?"\r\nConsultas vazias ignoradas: "+emptyResults.ToString("N0"):"")+"\r\n\r\nOs comandos não foram executados no banco. Os conteúdos BLOB foram incluídos no SQL.","Arquivo SQL salvo",MessageBoxButtons.OK,MessageBoxIcon.Information);GeneratedFileUX.AskOpenFolder(this,dialog.FileName,"Arquivo SQL salvo");
            }
        }catch(Exception ex){status.Text="Falha ao gerar "+action+" de todas as consultas.";status.ForeColor=Color.DarkRed;MessageBox.Show(this,"Não foi possível criar o arquivo SQL.\r\n\r\n"+ex.Message,"Falha ao gerar script",MessageBoxButtons.OK,MessageBoxIcon.Error);}
    }
    void AddExport(FlowLayoutPanel p,string label,string ext) { var b=new Button { Text=label, AutoSize=true, Margin=new Padding(6) }; b.Click += (s,e)=>Export(ext); p.Controls.Add(b); }
    void ChooseDatabase() { using(var d=new OpenFileDialog { Title="Selecione o banco Firebird", Filter="Bancos Firebird (*.fdb;*.gdb)|*.fdb;*.gdb|Todos os arquivos (*.*)|*.*", CheckFileExists=true }) if(d.ShowDialog(this)==DialogResult.OK) dbBox.Text=d.FileName; }
    void OpenDatabaseMonitor() {
        if(!Ready())return;
        string traceTool=Path.Combine(firebirdBin,"fbtracemgr.exe");
        if(!File.Exists(traceTool)) {
            using(var dialog=new OpenFileDialog{Title="Localize o fbtracemgr.exe do Firebird",Filter="fbtracemgr.exe|fbtracemgr.exe|Executáveis (*.exe)|*.exe",CheckFileExists=true}) {
                if(dialog.ShowDialog(this)!=DialogResult.OK)return;
                traceTool=dialog.FileName;firebirdBin=Path.GetDirectoryName(traceTool);
            }
        }
        using(var form=new DatabaseTraceForm(traceTool,dbBox.Text.Trim(),passBox.Text))form.ShowDialog(this);
    }
    void OpenQueryDatabaseMonitor() {
        if(!Ready())return;
        string monitoredSql,variableError;
        var queries=new List<Tuple<string,string>>();
        string validationError=null;
        if(!PrepareSqlVariables(sqlBox.Text,out monitoredSql,out variableError))validationError=variableError;
        else {
            List<string> statements=SplitStatements(monitoredSql);
            foreach(string statement in statements) {
                if(!IsSelectStatement(statement)) {
                    validationError="Para monitorar consultas SQL, use somente SELECT. Remova os demais comandos do editor.";
                    queries.Clear();break;
                }
                string name=GetSimpleTableName(statement);if(String.IsNullOrWhiteSpace(name))name=GetSingleTableSourceName(statement);if(String.IsNullOrWhiteSpace(name))name="Consulta "+(queries.Count+1).ToString();
                queries.Add(Tuple.Create(name,statement));
            }
        }
        bool monitorAll=false;
        using(var form=new DatabaseMonitorForm("",dbBox.Text.Trim(),passBox.Text,queries,monitorAll,IsqlPath,validationError))form.ShowDialog(this);
    }    string IsqlPath() { string p=Path.Combine(firebirdBin,"isql.exe"); if(File.Exists(p)) return p; using(var d=new OpenFileDialog { Title="Localize o isql.exe do Firebird", Filter="isql.exe|isql.exe|Executáveis (*.exe)|*.exe", CheckFileExists=true }) { if(d.ShowDialog(this)==DialogResult.OK){firebirdBin=Path.GetDirectoryName(d.FileName); return d.FileName;} } return null; }
    bool Ready() { if(String.IsNullOrWhiteSpace(dbBox.Text)){status.Text="Informe o caminho do arquivo do banco Firebird.";status.ForeColor=Color.DarkRed;dbBox.Focus();return false;} if(String.IsNullOrEmpty(passBox.Text)){status.Text="Informe a senha do usuário SYSDBA.";status.ForeColor=Color.DarkRed;passBox.Focus();return false;} return true; }
    string GbakPath() { string p=Path.Combine(firebirdBin,"gbak.exe"); if(File.Exists(p))return p; using(var d=new OpenFileDialog { Title="Localize o gbak.exe do Firebird", Filter="gbak.exe|gbak.exe|Executáveis (*.exe)|*.exe", CheckFileExists=true }) { if(d.ShowDialog(this)==DialogResult.OK){firebirdBin=Path.GetDirectoryName(d.FileName);return d.FileName;} } return null; }
    string GfixPath() { string p=Path.Combine(firebirdBin,"gfix.exe");if(File.Exists(p))return p;using(var d=new OpenFileDialog{Title="Localize o gfix.exe do Firebird",Filter="gfix.exe|gfix.exe|Executáveis (*.exe)|*.exe",CheckFileExists=true}){if(d.ShowDialog(this)==DialogResult.OK){firebirdBin=Path.GetDirectoryName(d.FileName);return d.FileName;}}return null; }
    Tuple<int,string> RunGfix(string exe,string arguments,Action<string> progress) {
        if(String.IsNullOrWhiteSpace(exe)||!File.Exists(exe))throw new Exception("Não foi possível localizar o gfix.exe do Firebird.");string passwordFile=Path.Combine(Path.GetTempPath(),"ConsultaSQL-"+Guid.NewGuid().ToString("N")+".pwd");
        try{File.WriteAllText(passwordFile,passBox.Text,Encoding.Default);var psi=new ProcessStartInfo{FileName=exe,Arguments=arguments+" -user SYSDBA -fetch_password "+QuoteArg(passwordFile),WorkingDirectory=Path.GetDirectoryName(exe),UseShellExecute=false,RedirectStandardOutput=true,RedirectStandardError=true,CreateNoWindow=true,StandardOutputEncoding=FirebirdOutputText.Encoding,StandardErrorEncoding=FirebirdOutputText.Encoding};ClearInheritedFirebirdCredentials(psi);var output=new StringBuilder();var outputLock=new object();using(var p=new Process{StartInfo=psi,EnableRaisingEvents=true}){p.OutputDataReceived+=(s,e)=>{if(e.Data!=null){lock(outputLock)output.AppendLine(e.Data);if(progress!=null)progress(e.Data);}};p.ErrorDataReceived+=(s,e)=>{if(e.Data!=null){lock(outputLock)output.AppendLine(e.Data);if(progress!=null)progress(e.Data);}};if(!p.Start())throw new Exception("Não foi possível iniciar o gfix.exe.");p.BeginOutputReadLine();p.BeginErrorReadLine();p.WaitForExit();p.WaitForExit();string result;lock(outputLock)result=output.ToString();return Tuple.Create(p.ExitCode,result);}}
        finally{try{if(File.Exists(passwordFile))File.Delete(passwordFile);}catch{}}
    }
    async void MaintainDatabase() {
        if(String.IsNullOrWhiteSpace(passBox.Text)){MessageBox.Show(this,"Informe a senha do SYSDBA para validar o banco.","Senha necessária",MessageBoxButtons.OK,MessageBoxIcon.Information);passBox.Focus();return;}
        string database=SelectMaintenanceDatabase();if(String.IsNullOrWhiteSpace(database))return;string gfix=GfixPath();if(gfix==null)return;if(MessageBox.Show(this,"Será feita uma validação completa somente leitura. Feche os sistemas conectados; a validação precisa de acesso exclusivo ao banco.\r\n\r\nBanco: "+database+"\r\n\r\nDeseja continuar?","Validar banco",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
        try{Tuple<int,string> result=await RunGfixWithProgress(gfix,"-validate -full -ignore -no_update "+QuoteArg(database),"Validando banco","Validação somente leitura; nenhum dado será alterado.");outputBox.Text="Código de saída: "+result.Item1.ToString()+Environment.NewLine+result.Item2;resultTabs.SelectedIndex=1;status.Text=result.Item1==0?"Validação gfix concluída. Confira Detalhes da execução.":"A validação encontrou problemas ou falhou. Confira Detalhes da execução.";status.ForeColor=result.Item1==0?Color.DarkGreen:Color.DarkOrange;MessageBox.Show(this,status.Text+"\r\n\r\nOs detalhes foram abertos na aba de execução.","Validação do banco",MessageBoxButtons.OK,result.Item1==0?MessageBoxIcon.Information:MessageBoxIcon.Warning);}
        catch(Exception ex){outputBox.Text=ex.ToString();status.Text="Falha ao executar a validação gfix.";status.ForeColor=Color.DarkRed;resultTabs.SelectedIndex=1;MessageBox.Show(this,"Não foi possível concluir a validação.\r\n\r\n"+ex.Message,"Falha na validação",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
    }
    string SelectMaintenanceDatabase(){string database=dbBox.Text.Trim();if(File.Exists(database))return database;using(var open=new OpenFileDialog{Title="Selecione o arquivo do banco Firebird",Filter="Bancos Firebird (*.fdb;*.gdb)|*.fdb;*.gdb|Todos os arquivos (*.*)|*.*",CheckFileExists=true,FileName=String.IsNullOrWhiteSpace(database)?"":Path.GetFileName(database),InitialDirectory=String.IsNullOrWhiteSpace(database)||!Directory.Exists(Path.GetDirectoryName(database))?"":Path.GetDirectoryName(database)}){return open.ShowDialog(this)==DialogResult.OK?open.FileName:null;}}
    async Task<Tuple<int,string>> RunGfixWithProgress(string exe,string arguments,string title,string initialMessage) {using(var dialog=new GbakProgressForm(title,initialMessage))using(var poll=new System.Windows.Forms.Timer{Interval=150}){Task<Tuple<int,string>> operation=Task.Run(delegate{return RunGfix(exe,arguments,dialog.Report);});poll.Tick+=(s,e)=>{if(operation.IsCompleted){poll.Stop();if(!dialog.IsDisposed)dialog.DialogResult=DialogResult.OK;}};poll.Start();dialog.ShowDialog(this);poll.Stop();return await operation;}}
    string QuoteArg(string value) { return "\""+value.Replace("\"","\\\"")+"\""; }
    string RunGbak(string exe,string arguments,Action<string> progress) {
        if(String.IsNullOrWhiteSpace(exe)||!File.Exists(exe))throw new Exception("Não foi possível localizar o gbak.exe do Firebird.");string passwordFile=Path.Combine(Path.GetTempPath(),"ConsultaSQL-"+Guid.NewGuid().ToString("N")+".pwd");
        try { File.WriteAllText(passwordFile,passBox.Text,Encoding.Default);var psi=new ProcessStartInfo{FileName=exe,Arguments=arguments+" -user SYSDBA -fetch_password "+QuoteArg(passwordFile),WorkingDirectory=Path.GetDirectoryName(exe),UseShellExecute=false,RedirectStandardOutput=true,RedirectStandardError=true,CreateNoWindow=true,StandardOutputEncoding=FirebirdOutputText.Encoding,StandardErrorEncoding=FirebirdOutputText.Encoding};ClearInheritedFirebirdCredentials(psi);var output=new StringBuilder();var outputLock=new object();using(var p=new Process{StartInfo=psi,EnableRaisingEvents=true}){p.OutputDataReceived+=(s,e)=>{if(e.Data!=null){lock(outputLock)output.AppendLine(e.Data);if(progress!=null)progress(e.Data);}};p.ErrorDataReceived+=(s,e)=>{if(e.Data!=null){lock(outputLock)output.AppendLine(e.Data);if(progress!=null)progress(e.Data);}};if(!p.Start())throw new Exception("Não foi possível iniciar o gbak.exe.");p.BeginOutputReadLine();p.BeginErrorReadLine();p.WaitForExit();p.WaitForExit();string result;lock(outputLock)result=output.ToString();if(p.ExitCode!=0)throw new Exception(String.IsNullOrWhiteSpace(result)?"O gbak.exe encerrou com erro (código "+p.ExitCode.ToString()+").":result);return result;}}
        finally { try { if(File.Exists(passwordFile))File.Delete(passwordFile); } catch {} }
    }
    async Task<string> RunGbakWithProgress(string exe,string arguments,string title,string initialMessage) {
        using(var dialog=new GbakProgressForm(title,initialMessage))using(var poll=new System.Windows.Forms.Timer{Interval=150}) {
            Task<string> operation=Task.Run(delegate{return RunGbak(exe,arguments,dialog.Report);});poll.Tick+=(s,e)=>{if(operation.IsCompleted){poll.Stop();if(!dialog.IsDisposed)dialog.DialogResult=DialogResult.OK;}};poll.Start();dialog.ShowDialog(this);poll.Stop();return await operation;
        }
    }
    async void BackupDatabase() {
        if(!Ready())return; string gbak=GbakPath(); if(gbak==null)return;
        string baseName=Path.GetFileNameWithoutExtension(dbBox.Text.Trim()); if(String.IsNullOrWhiteSpace(baseName))baseName="backup"; foreach(char c in Path.GetInvalidFileNameChars())baseName=baseName.Replace(c,'_');
        string suggestedBackupName=baseName+"_"+DateTime.Now.ToString("yyyyMMdd")+".fbk";
        using(var d=new SaveFileDialog { Title="Salvar backup Firebird", Filter="Backup Firebird (*.fbk)|*.fbk|Todos os arquivos (*.*)|*.*", DefaultExt="fbk", AddExtension=true, FileName=suggestedBackupName, OverwritePrompt=true }) {
            if(d.ShowDialog(this)!=DialogResult.OK)return;
            try { await RunGbakWithProgress(gbak,"-b "+QuoteArg(FirebirdConnectionTarget(dbBox.Text.Trim()))+" "+QuoteArg(d.FileName)+" -v","Fazendo backup","O Firebird está criando o backup. O tempo depende do tamanho do banco."); status.Text="Backup concluído: "+d.FileName; status.ForeColor=Color.DarkGreen; MessageBox.Show(this,"Backup concluído com sucesso.\r\n\r\nArquivo salvo em:\r\n"+d.FileName,"Backup concluído",MessageBoxButtons.OK,MessageBoxIcon.Information);GeneratedFileUX.AskOpenFolder(this,d.FileName,"Backup concluído"); }
            catch(Exception ex){outputBox.Text=ex.ToString();status.Text=FriendlyError(ex.Message,"O backup não foi concluído.");status.ForeColor=Color.DarkRed;resultTabs.SelectedIndex=1;MessageBox.Show(this,status.Text+"\r\n\r\nVeja Detalhes da execução para a mensagem completa.","Falha no backup",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
        }
    }
    async void RestoreDatabase() {
        if(String.IsNullOrEmpty(passBox.Text)){status.Text="Informe a senha do SYSDBA antes de restaurar o backup.";status.ForeColor=Color.DarkRed;passBox.Focus();return;}
        string backupFile;using(var open=new OpenFileDialog { Title="Selecione o arquivo de backup", Filter="Backup Firebird (*.fbk;*.gbk)|*.fbk;*.gbk|Todos os arquivos (*.*)|*.*", CheckFileExists=true }) { if(open.ShowDialog(this)!=DialogResult.OK)return;backupFile=open.FileName; }
        await RestoreBackupFile(backupFile);
    }
    async void HandleStartupBackup(string backupFile) {
        if(IsDisposed||String.IsNullOrWhiteSpace(backupFile))return;
        if(!File.Exists(backupFile)){MessageBox.Show(this,"O arquivo de backup não foi encontrado:\r\n\r\n"+backupFile,"Backup não encontrado",MessageBoxButtons.OK,MessageBoxIcon.Warning);return;}
        if(MessageBox.Show(this,"Você abriu este arquivo de backup:\r\n\r\n"+backupFile+"\r\n\r\nDeseja restaurá-lo agora? A restauração criará um novo arquivo de banco de dados.","Restaurar backup Firebird",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
        using(var prompt=new BackupPasswordForm(backupFile)){if(prompt.ShowDialog(this)!=DialogResult.OK)return;if(String.IsNullOrWhiteSpace(prompt.Password)){MessageBox.Show(this,"Informe a senha do usuário SYSDBA para continuar.","Senha necessária",MessageBoxButtons.OK,MessageBoxIcon.Information);return;}passBox.Text=prompt.Password;}
        await RestoreBackupFile(backupFile);
    }
    async Task RestoreBackupFile(string backupFile) {
        if(String.IsNullOrEmpty(passBox.Text)){status.Text="Informe a senha do SYSDBA antes de restaurar o backup.";status.ForeColor=Color.DarkRed;passBox.Focus();return;}
        string gbak=GbakPath();if(gbak==null)return;
        string defaultName=Path.GetFileNameWithoutExtension(backupFile)+"_restaurado_"+DateTime.Now.ToString("yyyyMMdd")+".fdb";
        using(var save=new SaveFileDialog { Title="Escolha onde criar o banco restaurado", Filter="Banco Firebird (*.fdb)|*.fdb|Todos os arquivos (*.*)|*.*", DefaultExt="fdb", AddExtension=true, FileName=defaultName, OverwritePrompt=false }) {
            if(save.ShowDialog(this)!=DialogResult.OK)return;
            if(File.Exists(save.FileName)){MessageBox.Show(this,"Já existe um arquivo neste destino. Escolha outro caminho para preservar o banco atual.","Escolha outro destino",MessageBoxButtons.OK,MessageBoxIcon.Warning);return;}
            if(MessageBox.Show(this,"O backup será restaurado em um novo arquivo.\r\n\r\nBackup: "+backupFile+"\r\nNovo banco: "+save.FileName+"\r\n\r\nDeseja continuar?","Confirmar restauração",MessageBoxButtons.OKCancel,MessageBoxIcon.Question)!=DialogResult.OK)return;
            try { await RunGbakWithProgress(gbak,"-c "+QuoteArg(backupFile)+" "+QuoteArg(FirebirdConnectionTarget(save.FileName))+" -v","Restaurando banco de dados","O Firebird está restaurando o backup no arquivo escolhido.");dbBox.Text=save.FileName;status.Text="Banco restaurado. Conecte-se ao novo arquivo para começar a usá-lo.";status.ForeColor=Color.DarkGreen;MessageBox.Show(this,"Restauração concluída.\r\n\r\nO novo banco foi criado em:\r\n"+save.FileName+"\r\n\r\nConecte-se a esse arquivo para começar a usá-lo.","Restauração concluída",MessageBoxButtons.OK,MessageBoxIcon.Information);GeneratedFileUX.AskOpenFolder(this,save.FileName,"Restauração concluída");}
            catch(Exception ex){outputBox.Text=ex.ToString();status.Text=FriendlyError(ex.Message,"A restauração não foi concluída.");status.ForeColor=Color.DarkRed;resultTabs.SelectedIndex=1;MessageBox.Show(this,status.Text+"\r\n\r\nVeja Detalhes da execução para a mensagem completa.","Falha na restauração",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
        }
    }
    static void ClearInheritedFirebirdCredentials(ProcessStartInfo psi) { if(psi==null)return;var environment=psi.EnvironmentVariables;if(environment==null)return;environment.Remove("ISC_USER");environment.Remove("ISC_PASSWORD"); }
    internal static string FirebirdConnectionTarget(string database) { string target=(database??"").Trim();if(target.Length==0)return target;if(Regex.IsMatch(target,@"^[A-Za-z]:[\\/]"))return "localhost:"+target;if(target.IndexOf(':')<0)return "localhost:"+target;return target; }
    string RunIsql(string sql) { return RunIsql(sql,dbBox.Text.Trim(),passBox.Text); }
    string RunIsql(string sql,string database,string password) { return RunIsql(sql,database,password,CancellationToken.None); }
    string RunIsql(string sql,string database,string password,CancellationToken cancellationToken) {
        string exe=IsqlPath();if(exe==null)throw new Exception("Operação cancelada: não foi localizado o isql.exe.");
        var psi=new ProcessStartInfo{FileName=exe,Arguments="-q -ch UTF8",WorkingDirectory=Path.GetDirectoryName(exe),UseShellExecute=false,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true,CreateNoWindow=true,StandardOutputEncoding=FirebirdOutputText.Encoding,StandardErrorEncoding=FirebirdOutputText.Encoding};ClearInheritedFirebirdCredentials(psi);
        var p=new Process{StartInfo=psi};if(!p.Start())throw new Exception("Não foi possível iniciar o isql.exe.");CancellationTokenRegistration cancellationRegistration=cancellationToken.Register(delegate{try{if(!p.HasExited)p.Kill();}catch{}});Task<string> stdoutRead=p.StandardOutput.ReadToEndAsync();Task<string> stderrRead=p.StandardError.ReadToEndAsync();
        string db=FirebirdConnectionTarget(database).Replace("'","''"),pw=password.Replace("'","''");WriteIsqlInput(p,"CONNECT '"+db+"' USER 'SYSDBA' PASSWORD '"+pw+"';");WriteIsqlInput(p,"SET LIST ON;");WriteIsqlInput(p,"SET COUNT ON;");WriteIsqlInput(p,"SET BAIL ON;");string script=sql.TrimEnd();if(!script.EndsWith(";",StringComparison.Ordinal))script+=Environment.NewLine+";";WriteIsqlInput(p,script);WriteIsqlInput(p,"COMMIT;");WriteIsqlInput(p,"QUIT;");CloseIsqlInput(p);p.WaitForExit();string output=stdoutRead.Result,error=stderrRead.Result;cancellationRegistration.Dispose();if(!String.IsNullOrWhiteSpace(error))output+=Environment.NewLine+error;return output;
    }
    string RunIsqlCheckedUpdates(List<string> statements) {
        string executable=IsqlPath();if(executable==null)throw new Exception("Operação cancelada: não foi localizado o isql.exe.");
        var psi=new ProcessStartInfo{FileName=executable,Arguments="-q -ch UTF8",WorkingDirectory=Path.GetDirectoryName(executable),UseShellExecute=false,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true,CreateNoWindow=true,StandardOutputEncoding=FirebirdOutputText.Encoding,StandardErrorEncoding=FirebirdOutputText.Encoding};ClearInheritedFirebirdCredentials(psi);
        var output=new StringBuilder();using(var process=new Process{StartInfo=psi}){
            if(!process.Start())throw new Exception("Não foi possível iniciar o isql.exe.");Task<string> stderrRead=process.StandardError.ReadToEndAsync();string db=FirebirdConnectionTarget(dbBox.Text).Replace("'","''"),pw=passBox.Text.Replace("'","''");
            WriteIsqlInput(process,"CONNECT '"+db+"' USER 'SYSDBA' PASSWORD '"+pw+"';");WriteIsqlInput(process,"SET BAIL OFF;");WriteIsqlInput(process,"SET COUNT ON;");;
            for(int i=0;i<statements.Count;i++){
                WriteIsqlInput(process,statements[i]);;int affected=-1;bool sqlError=false;string line;
                while((line=process.StandardOutput.ReadLine())!=null){output.AppendLine(line);if(line.IndexOf("Statement failed",StringComparison.OrdinalIgnoreCase)>=0||line.IndexOf("SQLSTATE =",StringComparison.OrdinalIgnoreCase)>=0||line.IndexOf("SQL error code",StringComparison.OrdinalIgnoreCase)>=0||line.IndexOf("ERROR:",StringComparison.OrdinalIgnoreCase)>=0){sqlError=true;break;}Match count=Regex.Match(line,@"Records affected\s*:\s*(\d+)",RegexOptions.IgnoreCase);if(count.Success){Int32.TryParse(count.Groups[1].Value,out affected);break;}}
                if(sqlError||affected<0||affected!=1){WriteIsqlInput(process,"ROLLBACK;");WriteIsqlInput(process,"QUIT;");CloseIsqlInput(process);string remaining=process.StandardOutput.ReadToEnd();if(remaining.Length>0)output.Append(remaining);process.WaitForExit();string stderr=stderrRead.Result;if(!String.IsNullOrWhiteSpace(stderr))output.AppendLine(stderr);bool firebirdRejected=sqlError||HasSqlError(output.ToString());string reason=firebirdRejected?"O Firebird rejeitou a alteração.":affected<0?"Não consegui confirmar quantos registros foram atingidos.":affected==0?"O identificador da linha não foi encontrado; nenhuma alteração foi gravada.":"Os valores identificam "+affected.ToString()+" registros. Para evitar alterar várias linhas, todas as mudanças foram canceladas.";throw new InvalidOperationException(reason+Environment.NewLine+"Comando verificado: "+statements[i]+Environment.NewLine+Environment.NewLine+output.ToString());}
            }
            WriteIsqlInput(process,"COMMIT;");WriteIsqlInput(process,"QUIT;");CloseIsqlInput(process);string rest=process.StandardOutput.ReadToEnd();if(rest.Length>0)output.Append(rest);process.WaitForExit();string errorOutput=stderrRead.Result;if(!String.IsNullOrWhiteSpace(errorOutput))output.AppendLine(errorOutput);return output.ToString();
        }
    }
    void CancelRunningQuery() { if(queryCancellation==null||queryCancellation.IsCancellationRequested)return;status.Text="Interrompendo a execução...";status.ForeColor=Color.DarkOrange;if(cancelExecutionButton!=null)cancelExecutionButton.Enabled=false;queryCancellation.Cancel(); }
    void BeginCancelableQuery() { if(queryCancellation!=null)queryCancellation.Dispose();queryCancellation=new CancellationTokenSource();if(cancelExecutionButton!=null)cancelExecutionButton.Enabled=true; }
    void EndCancelableQuery() { queryRunning=false;if(cancelExecutionButton!=null)cancelExecutionButton.Enabled=false;if(batchExportButton!=null){batchExportButton.Visible=queryStates!=null&&queryStates.Count>1;batchExportButton.Enabled=batchExportButton.Visible;}if(queryCancellation!=null){queryCancellation.Dispose();queryCancellation=null;} }
    void BeginScriptProgress(int totalCommands,bool canCountCommands) { if(scriptProgressFooter==null)return;scriptProgressCommandCount=Math.Max(1,totalCommands);bool countable=canCountCommands&&scriptProgressCommandCount>1;scriptProgressBar.Minimum=0;scriptProgressBar.Maximum=scriptProgressCommandCount;scriptProgressBar.Value=0;scriptProgressBar.Style=ProgressBarStyle.Marquee;scriptProgressBar.MarqueeAnimationSpeed=24;scriptProgressLabel.Text=countable?"Executando: 0 de "+scriptProgressCommandCount.ToString("N0")+" comandos":"Executando script SQL...";scriptProgressFooter.Visible=true;scriptProgressFooter.BringToFront(); }
    void ReportScriptProgress(int activeCommand) { if(scriptProgressFooter==null||IsDisposed)return;Action update=delegate{if(IsDisposed||scriptProgressFooter==null||!scriptProgressFooter.Visible)return;if(scriptProgressCommandCount>1)scriptProgressLabel.Text="Executando: comando "+Math.Min(activeCommand,scriptProgressCommandCount).ToString("N0")+" de "+scriptProgressCommandCount.ToString("N0");};try{if(InvokeRequired)BeginInvoke(update);else update();}catch{}}
    void EndScriptProgress() { if(scriptProgressFooter==null||IsDisposed)return;try{if(InvokeRequired)BeginInvoke((Action)delegate{if(scriptProgressFooter!=null)scriptProgressFooter.Visible=false;});else scriptProgressFooter.Visible=false;}catch{}}
    void SetConnectionIndicator(string text,Color foreground,Color background) { if(String.Equals(text,"● Conectado",StringComparison.OrdinalIgnoreCase))connectionValidated=true;else if(text.StartsWith("● Sem conexão",StringComparison.OrdinalIgnoreCase)||text.StartsWith("● Desconectado",StringComparison.OrdinalIgnoreCase))connectionValidated=false; if(connectButton!=null)connectButton.Text=connectionValidated?"Desconectar":"Conectar"; if(connectionIndicator==null)return; connectionIndicator.Text="●"; connectionIndicator.ForeColor=foreground; connectionIndicator.BackColor=background;if(tips!=null)tips.SetToolTip(connectionIndicator,text); }
    void ConfigureCompanyPaths() {
        if(!connectionValidated||!Ready()){MessageBox.Show(this,"Conecte ao banco e valide a senha do SYSDBA antes de configurar os paths.","Conexão necessária",MessageBoxButtons.OK,MessageBoxIcon.Information);return;}
        if(!connectionUsesManuallyEnteredPassword){MessageBox.Show(this,"Para configurar os paths, digite a senha do banco no campo Senha e conecte novamente.","Senha do banco necessária",MessageBoxButtons.OK,MessageBoxIcon.Information);passBox.Focus();return;}
        string database=Path.GetFullPath(dbBox.Text.Trim());if(!File.Exists(database)){MessageBox.Show(this,"O arquivo do banco selecionado não foi encontrado.","Banco não encontrado",MessageBoxButtons.OK,MessageBoxIcon.Warning);return;}string databasePassword=passBox.Text;
        string auth=RunIsql("SELECT CURRENT_USER AS CSQL_AUTH_USER, 'CSQL_AUTH_OK' AS CSQL_AUTH_MARKER FROM RDB$DATABASE WHERE CURRENT_USER = 'SYSDBA';",database,databasePassword);bool authenticated=false;if(!HasSqlError(auth))foreach(Dictionary<string,string> row in ParseListRows(auth)){string user,marker;if(row.TryGetValue("CSQL_AUTH_USER",out user)&&row.TryGetValue("CSQL_AUTH_MARKER",out marker)&&String.Equals(user.Trim(),"SYSDBA",StringComparison.OrdinalIgnoreCase)&&String.Equals(marker.Trim(),"CSQL_AUTH_OK",StringComparison.Ordinal))authenticated=true;}if(!authenticated){connectionUsesManuallyEnteredPassword=false;MessageBox.Show(this,"A senha do banco não foi validada. Nenhum path foi alterado.","Senha inválida",MessageBoxButtons.OK,MessageBoxIcon.Warning);return;}
        string databaseDirectory=Path.GetDirectoryName(database);if(String.IsNullOrWhiteSpace(databaseDirectory))return;string databasePath=databaseDirectory.TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar)+Path.DirectorySeparatorChar;
        string[] expected={"EMPRESAS.PATHENVIO_EMAIL","EMPRESAS.PATHRECEBE_EMAIL","EMPRESAS.PATH_SERVIDOR","EMPRESAS.PATH_ALIAS","CONFIG.PATHCARGA","CONFIG.PATHCARGACAIXA","CONFIG.PATHGERENCIADORIMP","CONFIG_FISCAL.PATH_CERTIFICADO_NFE","CONFIG_FISCAL.PATH_LOGOMARCA_NFE","CONFIG_FISCAL.PATHSALVARENVRESP_NFE","CONFIG_FISCAL.PATHNOTAS_NFE","CONFIG_FISCAL.PATHCANCELADAS_NFE","CONFIG_FISCAL.PATHINUTILIZADAS","CONFIG_FISCAL.PATHDPEC","CONFIG_FISCAL.PATHPDF_NFE","CONFIG_FISCAL.PATHSCHEMAS_NFE","CONFIG_FISCAL.PATHDOWNLOADARQUIVOS"};
        string metadata="SELECT TRIM(RF.RDB$RELATION_NAME) AS TABELA, TRIM(RF.RDB$FIELD_NAME) AS CAMPO FROM RDB$RELATION_FIELDS RF WHERE RF.RDB$RELATION_NAME IN ('EMPRESAS','CONFIG','CONFIG_FISCAL') ORDER BY RF.RDB$RELATION_NAME, RF.RDB$FIELD_NAME;";
        try{
            string metadataOutput=RunIsql(metadata,database,databasePassword);if(HasSqlError(metadataOutput)){ShowExecutionError("Não foi possível conferir os campos",metadataOutput,"Confira o acesso aos metadados do banco.");return;}
            var available=new HashSet<string>(StringComparer.OrdinalIgnoreCase);foreach(Dictionary<string,string> row in ParseListRows(metadataOutput)){string table,field;if(row.TryGetValue("TABELA",out table)&&row.TryGetValue("CAMPO",out field))available.Add(table.Trim()+"."+field.Trim());}
            var missing=new List<string>();foreach(string field in expected)if(!available.Contains(field))missing.Add(field);
            if(missing.Count>0){MessageBox.Show(this,"Não foi possível localizar os seguintes campos no banco:\r\n\r\n"+String.Join("\r\n",missing.ToArray())+"\r\n\r\nNenhum path foi alterado.","Campos não encontrados",MessageBoxButtons.OK,MessageBoxIcon.Warning);return;}
            string receive=@"C:\GOURMET\RECEBER\",send=@"C:\GOURMET\ENVIAR\",sales=@"C:\GOURMET\VENDAS\",spooler=@"C:\GOURMET\SPOOLER\";
            var fiscalPaths=new KeyValuePair<string,string>[] {
                new KeyValuePair<string,string>("PATH_CERTIFICADO_NFE",@"C:\GOURMET\NFCE\CERTIFICADO\"),
                new KeyValuePair<string,string>("PATH_LOGOMARCA_NFE",@"C:\GOURMET\NFCE\LOGOMARCA\"),
                new KeyValuePair<string,string>("PATHSALVARENVRESP_NFE",@"C:\GOURMET\NFCE\SALVAR\"),
                new KeyValuePair<string,string>("PATHNOTAS_NFE",@"C:\GOURMET\NFCE\NOTAS\"),
                new KeyValuePair<string,string>("PATHCANCELADAS_NFE",@"C:\GOURMET\NFCE\CANCELADAS\"),
                new KeyValuePair<string,string>("PATHINUTILIZADAS",@"C:\GOURMET\NFCE\INUTILIZADAS\"),
                new KeyValuePair<string,string>("PATHDPEC",@"C:\GOURMET\NFCE\DPEC\"),
                new KeyValuePair<string,string>("PATHPDF_NFE",@"C:\GOURMET\NFCE\PDF\"),
                new KeyValuePair<string,string>("PATHSCHEMAS_NFE",@"C:\GOURMET\NFCE\SCHEMAS\"),
                new KeyValuePair<string,string>("PATHDOWNLOADARQUIVOS",@"C:\GOURMET\NFCE\DOWNLOADS\")
            };
            var fiscalPathSummary=new StringBuilder();foreach(KeyValuePair<string,string> path in fiscalPaths)fiscalPathSummary.Append(path.Key).Append(": ").AppendLine(path.Value);
            if(MessageBox.Show(this,"Atenção: alterar estes paths pode fazer o sistema parar de funcionar nos outros micros que acessam este banco pela rede. Confirme que os demais computadores podem usar os novos diretórios.\r\n\r\nOs paths serão configurados assim:\r\n\r\nPATHRECEBE_EMAIL: "+receive+"\r\nPATHENVIO_EMAIL: "+send+"\r\nPATH_SERVIDOR e PATH_ALIAS: "+databasePath+"\r\nPATHCARGA e PATHCARGACAIXA: "+sales+"\r\nPATHGERENCIADORIMP: "+spooler+"\r\n\r\nCONFIG_FISCAL:\r\n"+fiscalPathSummary.ToString()+"\r\nDeseja continuar?","Atenção: configuração de paths",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
            var directories=new List<string>{receive,send,sales,spooler};foreach(KeyValuePair<string,string> path in fiscalPaths)directories.Add(path.Value);foreach(string path in directories)Directory.CreateDirectory(path);
            Func<string,string> literal=delegate(string value){return "'"+value.Replace("'","''")+"'";};
            string sql="SET BAIL ON;\r\nUPDATE EMPRESAS SET PATHENVIO_EMAIL="+literal(send)+", PATHRECEBE_EMAIL="+literal(receive)+", PATH_SERVIDOR="+literal(databasePath)+", PATH_ALIAS="+literal(databasePath)+";\r\nUPDATE CONFIG SET PATHCARGA="+literal(sales)+", PATHCARGACAIXA="+literal(sales)+", PATHGERENCIADORIMP="+literal(spooler)+";\r\nUPDATE CONFIG_FISCAL SET PATH_CERTIFICADO_NFE="+literal(fiscalPaths[0].Value)+", PATH_LOGOMARCA_NFE="+literal(fiscalPaths[1].Value)+", PATHSALVARENVRESP_NFE="+literal(fiscalPaths[2].Value)+", PATHNOTAS_NFE="+literal(fiscalPaths[3].Value)+", PATHCANCELADAS_NFE="+literal(fiscalPaths[4].Value)+", PATHINUTILIZADAS="+literal(fiscalPaths[5].Value)+", PATHDPEC="+literal(fiscalPaths[6].Value)+", PATHPDF_NFE="+literal(fiscalPaths[7].Value)+", PATHSCHEMAS_NFE="+literal(fiscalPaths[8].Value)+", PATHDOWNLOADARQUIVOS="+literal(fiscalPaths[9].Value)+";\r\nCOMMIT;";
            string output=RunIsql(sql,database,databasePassword);outputBox.Text=output;if(HasSqlError(output)){ShowExecutionError("Não foi possível configurar os paths",output,"Confira se as tabelas permitem atualizar esses campos.");return;}status.Text="Paths configurados nas tabelas EMPRESAS, CONFIG e CONFIG_FISCAL.";status.ForeColor=Color.DarkGreen;MessageBox.Show(this,"Paths configurados com sucesso nas tabelas EMPRESAS, CONFIG e CONFIG_FISCAL. Os diretórios locais foram criados quando necessário.","Paths configurados",MessageBoxButtons.OK,MessageBoxIcon.Information);
        }catch(Exception ex){ShowExecutionError("Não foi possível configurar os paths",ex.ToString(),"Confira a conexão, o acesso às pastas e os campos das tabelas EMPRESAS, CONFIG e CONFIG_FISCAL.");}
    }
    void ToggleConnection() { if(connectionValidated){if(File.Exists(PasswordFilePath())){string currentPassword=passBox.Text;if(!LoadPasswordFromFile())return;if(!String.Equals(currentPassword,passBox.Text,StringComparison.Ordinal)){connectionValidated=false;Connect();return;}}DisconnectDatabase();}else Connect(); }
    void DisconnectDatabase() { displayFieldSchemaCache.Clear();connectionValidated=false;connectionUsesManuallyEnteredPassword=false;if(connectButton!=null)connectButton.Text="Conectar";tableNames.Clear();if(tableSuggestionPopup!=null)tableSuggestionPopup.Visible=false;SetConnectionIndicator("● Desconectado",Color.DarkRed,Color.MistyRose);if(status!=null){status.Text="Banco desconectado. Informe a senha e clique em Conectar para continuar.";status.ForeColor=Color.DimGray;} }
    bool IsSqlErrorLine(string line) { string value=Regex.Replace((line??"").Trim(),@"^(?:(?:SQL|CON)>\s*)+","",RegexOptions.IgnoreCase);return Regex.IsMatch(value,@"^(?:Statement failed(?:,|\s|$)|ERROR:\s|Unable to complete network request\b|Your user name and password are not defined\b|Invalid user name or password\b|Use CONNECT or CREATE DATABASE\b)",RegexOptions.IgnoreCase); }
    bool HasSqlError(string text) { if(String.IsNullOrEmpty(text))return false;foreach(string line in text.Replace("\r\n","\n").Replace('\r','\n').Split('\n'))if(IsSqlErrorLine(line))return true;return false; }
    string Quantity(int value,string singular,string plural) { return value.ToString("N0")+" "+(value==1?singular:plural); }
    string StripLeadingSqlComments(string sql) {
        string value=sql??"";int index=0;bool changed=true;
        while(changed){changed=false;while(index<value.Length&&Char.IsWhiteSpace(value[index]))index++;if(index+1<value.Length&&value[index]=='-'&&value[index+1]=='-'){int end=value.IndexOfAny(new char[]{'\r','\n'},index+2);index=end<0?value.Length:end;changed=true;}else if(index+1<value.Length&&value[index]=='/'&&value[index+1]=='*'){int end=value.IndexOf("*/",index+2,StringComparison.Ordinal);if(end>=0){index=end+2;changed=true;}}}
        return value.Substring(index);
    }
    int FindTopLevelSqlKeyword(string sql,string keyword) {
        bool single=false,dbl=false,lineComment=false,blockComment=false;int depth=0;
        for(int i=0;i<sql.Length;i++){char c=sql[i],next=i+1<sql.Length?sql[i+1]:'\0';if(lineComment){if(c=='\r'||c=='\n')lineComment=false;continue;}if(blockComment){if(c=='*'&&next=='/'){blockComment=false;i++;}continue;}if(single){if(c=='\''&&next=='\''){i++;continue;}if(c=='\'')single=false;continue;}if(dbl){if(c=='"'&&next=='"'){i++;continue;}if(c=='"')dbl=false;continue;}if(c=='-'&&next=='-'){lineComment=true;i++;continue;}if(c=='/'&&next=='*'){blockComment=true;i++;continue;}if(c=='\''){single=true;continue;}if(c=='"'){dbl=true;continue;}if(c=='('){depth++;continue;}if(c==')'){if(depth>0)depth--;continue;}if(depth==0&&i+keyword.Length<=sql.Length&&String.Compare(sql,i,keyword,0,keyword.Length,StringComparison.OrdinalIgnoreCase)==0){bool before=i==0||!Char.IsLetterOrDigit(sql[i-1])&&sql[i-1]!='_';int after=i+keyword.Length;bool afterOk=after==sql.Length||!Char.IsLetterOrDigit(sql[after])&&sql[after]!='_';if(before&&afterOk)return i;}}
        return -1;
    }
    bool TryBuildDmlCountQuery(string statement,out string type,out string tableName,out string countSql) {
        type="";tableName="";countSql="";string sql=StripLeadingSqlComments(statement).Trim().TrimEnd(';').Trim();const string identifier=@"(?:""(?:""""|[^""])+""|[A-Za-z_][A-Za-z0-9_$]*)(?:\s*\.\s*(?:""(?:""""|[^""])+""|[A-Za-z_][A-Za-z0-9_$]*))?";
        Match command=Regex.Match(sql,@"^(UPDATE|DELETE)\b",RegexOptions.IgnoreCase);if(!command.Success)return false;type=command.Groups[1].Value.ToUpperInvariant();string remainder=sql.Substring(command.Length).TrimStart();Match target=Regex.Match(remainder,@"^(?<table>"+identifier+@")(?<tail>[\s\S]*)$",RegexOptions.IgnoreCase);if(!target.Success)return false;tableName=Regex.Replace(target.Groups["table"].Value,@"\s*\.\s*",".");string tail=target.Groups["tail"].Value,fromAlias="",body="";
        if(type=="UPDATE"){Match set=Regex.Match(tail,@"^\s*(?:(?:AS\s+)?(?<alias>[A-Za-z_][A-Za-z0-9_$]*)\s+)?SET\b(?<body>[\s\S]*)$",RegexOptions.IgnoreCase);if(!set.Success)return false;if(set.Groups["alias"].Success)fromAlias=" "+set.Groups["alias"].Value;body=set.Groups["body"].Value;}
        else {string deleteRemainder=tail.TrimStart();if(deleteRemainder.StartsWith("WHERE",StringComparison.OrdinalIgnoreCase)){body=deleteRemainder;}else{Match deleteTail=Regex.Match(tail,@"^\s*(?:(?:AS\s+)?(?<alias>[A-Za-z_][A-Za-z0-9_$]*)\s+)?(?<body>[\s\S]*)$",RegexOptions.IgnoreCase);if(!deleteTail.Success)return false;if(deleteTail.Groups["alias"].Success)fromAlias=" "+deleteTail.Groups["alias"].Value;body=deleteTail.Groups["body"].Value;}}
        int where=FindTopLevelSqlKeyword(body,"WHERE");string predicate="";if(where>=0){predicate=body.Substring(where+5).Trim();int returning=FindTopLevelSqlKeyword(predicate,"RETURNING");if(returning>=0)predicate=predicate.Substring(0,returning).Trim();if(predicate.Length==0)return false;}
        countSql="SELECT COUNT(*) AS CS_AFFECTED FROM "+tableName+fromAlias+(predicate.Length>0?" WHERE "+predicate:"")+";";return true;
    }
    async Task<bool> ConfirmDmlImpact(List<string> statements) {
        var targets=new List<Tuple<string,string,string>>();foreach(string statement in statements){string type,table,countSql;if(TryBuildDmlCountQuery(statement,out type,out table,out countSql))targets.Add(Tuple.Create(type,table,countSql));else if(Regex.IsMatch(StripLeadingSqlComments(statement),@"^\s*(UPDATE|DELETE)\b",RegexOptions.IgnoreCase))targets.Add(Tuple.Create("UPDATE/DELETE", "comando não reconhecido", ""));}
        if(targets.Count==0){lastDmlPreflightSummary="";return true;}
        if(targets.Count>DmlPreflightStatementLimit){int updates=0,deletes=0;foreach(var target in targets){if(target.Item1=="UPDATE")updates++;else if(target.Item1=="DELETE")deletes++;}var kinds=new List<string>();if(updates>0)kinds.Add(Quantity(updates,"comando UPDATE","comandos UPDATE"));if(deletes>0)kinds.Add(Quantity(deletes,"comando DELETE","comandos DELETE"));string targetSummary=String.Join(" e ",kinds.ToArray());lastDmlPreflightSummary="PRÉVIA DE UPDATE/DELETE"+Environment.NewLine+"A contagem individual foi ignorada para evitar abrir um processo de consulta para cada um dos "+Quantity(targets.Count,"comando","comandos")+"."+Environment.NewLine+"O arquivo contém "+targetSummary+". A quantidade real de registros afetados será mostrada ao final.";status.Text="Script grande: aguardando confirmação para iniciar.";status.ForeColor=Color.DarkOrange;DialogResult largeScriptAnswer=MessageBox.Show(this,"Este arquivo contém "+targetSummary+". Fazer uma contagem antes da execução abriria uma consulta para cada comando e pode demorar muito.\r\n\r\nNenhum UPDATE foi enviado ainda. Se continuar, a execução começa agora; erros e registros afetados serão resumidos ao final.\r\n\r\nDeseja continuar?","Confirmar execução de script grande",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2);if(largeScriptAnswer!=DialogResult.Yes){status.Text="Execução cancelada antes de enviar comandos ao banco.";status.ForeColor=Color.DarkGoldenrod;return false;}return true;}
        string database=dbBox.Text.Trim(),password=passBox.Text;queryRunning=true;status.Text="Estimando os registros que serão alterados...";status.ForeColor=Color.DarkOrange;
        List<Tuple<string,string,int,bool>> estimates;
        try { estimates=await Task.Run(delegate{var list=new List<Tuple<string,string,int,bool>>();foreach(var target in targets){if(String.IsNullOrEmpty(target.Item3)){list.Add(Tuple.Create(target.Item1,target.Item2,-1,false));continue;}try{string output=RunIsql(target.Item3,database,password);Match count=Regex.Match(output,@"(?im)^\s*CS_AFFECTED\s+([0-9]+)\s*$");int value;if(!HasSqlError(output)&&count.Success&&Int32.TryParse(count.Groups[1].Value,out value))list.Add(Tuple.Create(target.Item1,target.Item2,value,true));else list.Add(Tuple.Create(target.Item1,target.Item2,-1,false));}catch{list.Add(Tuple.Create(target.Item1,target.Item2,-1,false));}}return list;}); }
        finally {queryRunning=false;}
        var details=new StringBuilder();bool high=false;foreach(var estimate in estimates){if(details.Length>0)details.AppendLine();if(estimate.Item4){details.Append(estimate.Item1).Append(" ").Append(estimate.Item2).Append(": aproximadamente ").Append(Quantity(estimate.Item3,"registro","registros"));if(estimate.Item3>=HighImpactDmlThreshold)high=true;}else{details.Append(estimate.Item1).Append(" ").Append(estimate.Item2).Append(": não foi possível estimar");high=true;}}
        lastDmlPreflightSummary="PRÉVIA DE UPDATE/DELETE (estimativa antes da execução)"+Environment.NewLine+details.ToString()+Environment.NewLine+"A contagem pode mudar se outro usuário alterar o banco antes da execução.";
        if(high){string prompt="O comando pode alterar muitos registros ou não foi possível calcular a quantidade com segurança.\r\n\r\n"+details.ToString()+"\r\n\r\nDeseja executar mesmo assim?";if(MessageBox.Show(this,prompt,"Confirme a alteração no banco",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes){status.Text="Execução cancelada. Nenhuma alteração foi enviada ao banco.";status.ForeColor=Color.DarkGoldenrod;return false;}}
        return true;
    }    string DmlAffectedSummary(string sql,string output) { var updates=new List<int>();var deletes=new List<int>();var dmlTypes=new List<string>();foreach(string statement in SplitStatements(sql)){Match command=Regex.Match(Regex.Replace(statement,@"(?s)/\*.*?\*/|--[^\r\n]*"," ").TrimStart(),@"(?i)^(UPDATE|DELETE|INSERT)\b");if(command.Success)dmlTypes.Add(command.Groups[1].Value.ToUpperInvariant());}if(dmlTypes.Count==0)return "";var counts=new List<int>();foreach(Match match in Regex.Matches(output??"",@"Records affected\s*:\s*(\d+)",RegexOptions.IgnoreCase)){int count;if(Int32.TryParse(match.Groups[1].Value,out count))counts.Add(count);}if(counts.Count>=dmlTypes.Count){int offset=counts.Count-dmlTypes.Count;for(int i=0;i<dmlTypes.Count;i++){int affected=counts[offset+i];if(dmlTypes[i]=="UPDATE")updates.Add(affected);else if(dmlTypes[i]=="DELETE")deletes.Add(affected);}}else if(dmlTypes.Count==1&&counts.Count>0){if(dmlTypes[0]=="UPDATE")updates.Add(counts[counts.Count-1]);else if(dmlTypes[0]=="DELETE")deletes.Add(counts[counts.Count-1]);}else return "UPDATE/DELETE: não foi possível confirmar a contagem; consulte os detalhes da execução.";var parts=new List<string>();if(updates.Count>0){int total=0;foreach(int count in updates)total+=count;parts.Add("UPDATE: "+Quantity(total,"registro afetado","registros afetados"));}if(deletes.Count>0){int total=0;foreach(int count in deletes)total+=count;parts.Add("DELETE: "+Quantity(total,"registro afetado","registros afetados"));}return String.Join("; ",parts.ToArray()); }
    string FriendlyError(string detail,string fallback) {
        string e=detail??"";
        if(e.IndexOf("identificador da linha não foi encontrado",StringComparison.OrdinalIgnoreCase)>=0)return "O Firebird não localizou a linha desta edição. Nenhuma alteração foi gravada; atualize a consulta e tente novamente.";
        if(e.IndexOf("O registro não corresponde mais aos valores originais",StringComparison.OrdinalIgnoreCase)>=0||e.IndexOf("Records affected: 0",StringComparison.OrdinalIgnoreCase)>=0)return "Nenhuma alteração foi gravada porque a linha mudou desde a consulta. Atualize os dados e tente editar novamente.";
        if(e.IndexOf("Os valores identificam ",StringComparison.OrdinalIgnoreCase)>=0)return "Não foi possível salvar com segurança porque os valores correspondem a mais de uma linha. A atualização foi cancelada.";
        if(e.IndexOf("password",StringComparison.OrdinalIgnoreCase)>=0 || e.IndexOf("user name",StringComparison.OrdinalIgnoreCase)>=0 || e.IndexOf("authentication",StringComparison.OrdinalIgnoreCase)>=0)return "Não foi possível entrar. Confira a senha do SYSDBA.";
        if(e.IndexOf("unavailable database",StringComparison.OrdinalIgnoreCase)>=0 || e.IndexOf("I/O error",StringComparison.OrdinalIgnoreCase)>=0 || e.IndexOf("CreateFile",StringComparison.OrdinalIgnoreCase)>=0)return "Não foi possível abrir o banco. Confira o caminho, se o arquivo existe e se você tem acesso a ele.";
        if(e.IndexOf("Table unknown",StringComparison.OrdinalIgnoreCase)>=0)return "A tabela não foi encontrada neste banco. Confira o nome e o banco selecionado.";
        if(e.IndexOf("Column unknown",StringComparison.OrdinalIgnoreCase)>=0)return "Uma coluna da consulta não foi encontrada. Confira os nomes dos campos.";
        if(e.IndexOf("Token unknown",StringComparison.OrdinalIgnoreCase)>=0 || e.IndexOf("SQL error code = -104",StringComparison.OrdinalIgnoreCase)>=0)return "O Firebird não reconheceu parte do SQL. Revise a consulta e tente novamente.";
        if(e.IndexOf("violation of PRIMARY or UNIQUE KEY constraint",StringComparison.OrdinalIgnoreCase)>=0)return "Este registro já existe. Confira a chave primária ou os campos que precisam ter valores únicos.";
        if(e.IndexOf("FOREIGN KEY",StringComparison.OrdinalIgnoreCase)>=0)return "Esta alteração depende de outro registro. Confira se o registro relacionado existe antes de tentar novamente.";
        if(e.IndexOf("arithmetic exception",StringComparison.OrdinalIgnoreCase)>=0 || e.IndexOf("numeric overflow",StringComparison.OrdinalIgnoreCase)>=0)return "Um valor excede o formato permitido pelo campo. Confira o número e a quantidade de casas decimais.";
        if(e.IndexOf("read-only",StringComparison.OrdinalIgnoreCase)>=0 || e.IndexOf("read only",StringComparison.OrdinalIgnoreCase)>=0)return "O banco ou o campo está somente para leitura. Confira as permissões e o modo de acesso.";
        if(e.IndexOf("Statement failed",StringComparison.OrdinalIgnoreCase)>=0)return "O Firebird recusou o comando. Clique em Detalhes para ver a mensagem completa.";
        return fallback;
    }
    void ShowExecutionDetails() { using(var f=new Form{Text="Detalhes da execução",Width=850,Height=520,StartPosition=FormStartPosition.CenterParent}){var box=new TextBox{Dock=DockStyle.Fill,Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Both,WordWrap=false,Font=new Font("Consolas",9),Text=outputBox==null?"":outputBox.Text};f.Controls.Add(box);f.ShowDialog(this);} }
    void ShowExecutionError(string title,string detail,string fallback) {
        string message=FriendlyError(detail,fallback); status.Text=message; status.ForeColor=Color.DarkRed; resultTabs.SelectedIndex=1;
        if(!String.IsNullOrWhiteSpace(detail))outputBox.Text=detail;
        MessageBox.Show(this,message+Environment.NewLine+Environment.NewLine+"Clique em Detalhes para consultar a mensagem técnica do Firebird.",title,MessageBoxButtons.OK,MessageBoxIcon.Warning);
    }
    void Connect() {
        if(File.Exists(PasswordFilePath())&&!passwordManuallyEdited&&!LoadPasswordFromFile())return;if(!Ready())return; SetConnectionIndicator("● Verificando...",Color.DarkGoldenrod,Color.LemonChiffon); status.Text="Verificando acesso ao banco...";status.ForeColor=Color.DarkOrange;
        try { string s=RunIsql("SELECT CURRENT_USER AS CSQL_AUTH_USER, 'CSQL_AUTH_OK' AS CSQL_AUTH_MARKER FROM RDB$DATABASE WHERE CURRENT_USER = 'SYSDBA';"); outputBox.Text=s;bool authenticated=false;if(!HasSqlError(s))foreach(Dictionary<string,string> row in ParseListRows(s)){string user,marker;if(row.TryGetValue("CSQL_AUTH_USER",out user)&&row.TryGetValue("CSQL_AUTH_MARKER",out marker)&&String.Equals(user.Trim(),"SYSDBA",StringComparison.OrdinalIgnoreCase)&&String.Equals(marker.Trim(),"CSQL_AUTH_OK",StringComparison.Ordinal))authenticated=true;}
            if(!authenticated){SetConnectionIndicator("● Sem conexão",Color.DarkRed,Color.MistyRose);ShowExecutionError("Não foi possível conectar",s,"O Firebird não confirmou o acesso como SYSDBA. Confira a senha e o banco selecionado.");return;}
            SetConnectionIndicator("● Conectado",Color.DarkGreen,Color.Honeydew);connectionUsesManuallyEnteredPassword=passwordManuallyEdited; lastUsedDatabase=dbBox.Text.Trim();SaveLastSession();SaveRecentDatabase(); LoadTableNames(); status.Text=tableNames.Count>0?"Conectado. Sugestões de tabelas e campos disponíveis no editor; use as setas e Enter/Tab para completar.":"Conectado. Digite ou abra um script SQL para começar."; status.ForeColor=Color.DarkGreen; resultTabs.SelectedIndex=0;
        } catch(Exception ex){SetConnectionIndicator("● Sem conexão",Color.DarkRed,Color.MistyRose);ShowExecutionError("Não foi possível conectar",ex.ToString(),"Não foi possível iniciar a conexão com o Firebird.");}
    }
    void LoadTableNames() {
        displayFieldSchemaCache.Clear();tableNames.Clear();tableFields.Clear();
        string raw=RunIsql("SELECT TRIM(RF.RDB$RELATION_NAME) AS TABLE_NAME, TRIM(RF.RDB$FIELD_NAME) AS FIELD_NAME FROM RDB$RELATION_FIELDS RF JOIN RDB$RELATIONS R ON R.RDB$RELATION_NAME=RF.RDB$RELATION_NAME WHERE COALESCE(R.RDB$SYSTEM_FLAG,0)=0 ORDER BY RF.RDB$RELATION_NAME, RF.RDB$FIELD_POSITION;");
        if(HasSqlError(raw))return;
        foreach(Dictionary<string,string> row in ParseListRows(raw)){string name,field;if(!row.TryGetValue("TABLE_NAME",out name)||!row.TryGetValue("FIELD_NAME",out field))continue;name=name.Trim();field=field.Trim();if(name.Length==0||field.Length==0)continue;if(!tableFields.ContainsKey(name)){tableFields[name]=new List<string>();tableNames.Add(name);}if(!tableFields[name].Exists(delegate(string existing){return String.Equals(existing,field,StringComparison.OrdinalIgnoreCase);}))tableFields[name].Add(field);}
    }
    List<KeyValuePair<string,string>> GetReferencedTables(string statement) {
        var aliases=new List<KeyValuePair<string,string>>();var ignored=new HashSet<string>(new string[]{"AS","WHERE","ON","SET","VALUES","GROUP","ORDER","HAVING","ROWS","FIRST","SKIP","FETCH","PLAN","WITH","FOR","LEFT","RIGHT","INNER","OUTER","FULL","CROSS","JOIN","UNION","RETURNING"},StringComparer.OrdinalIgnoreCase);
        MatchCollection matches=Regex.Matches(statement??"", "(?i)\\b(?:FROM|JOIN|UPDATE|INTO)\\s+(?<table>\"(?:\"\"|[^\"])+\"|[A-Za-z][A-Za-z0-9_$]*)(?:\\s+(?:AS\\s+)?(?<alias>[A-Za-z][A-Za-z0-9_$]*))?");
        foreach(Match match in matches){string table=match.Groups["table"].Value.Trim();if(table.StartsWith("\"",StringComparison.Ordinal)&&table.EndsWith("\"",StringComparison.Ordinal))table=table.Substring(1,table.Length-2).Replace("\"\"","\"");if(!tableFields.ContainsKey(table))continue;string alias=match.Groups["alias"].Success?match.Groups["alias"].Value:table;if(ignored.Contains(alias))alias=table;aliases.Add(new KeyValuePair<string,string>(alias,table));}
        return aliases;
    }
    void UpdateTableSuggestions(bool force=false) {
        if(applyingTableSuggestion||tableSuggestionPopup==null||sqlBox==null)return;
        string previouslySelected="";
        SqlCompletionSuggestion selectedItem=tableSuggestionList.SelectedItem as SqlCompletionSuggestion;
        if(selectedItem!=null)previouslySelected=selectedItem.DisplayText;
        int caret=sqlBox.SelectionStart,contextStart=Math.Max(0,caret-4096);
        string before=sqlBox.Text.Substring(contextStart,caret-contextStart);
        int previousStatement=before.LastIndexOf(';');
        if(previousStatement>=0)before=before.Substring(previousStatement+1);
        Match tableContext=Regex.Match(before,@"(?is)\b(?:FROM|JOIN|UPDATE|INTO)\s+([A-Za-z0-9_$]*)$");
        Match qualified=Regex.Match(before,@"(?i)(?<qual>[A-Za-z][A-Za-z0-9_$]*)\.(?<prefix>[A-Za-z0-9_$]*)$");
        Match token=Regex.Match(before,@"[A-Za-z_][A-Za-z0-9_$]*$");
        string prefix=tableContext.Success?tableContext.Groups[1].Value:qualified.Success?qualified.Groups["prefix"].Value:token.Success?token.Value:"";
        if(prefix.Length<2&&!force){tableSuggestionPopup.Hide();return;}
        var candidates=new List<SqlCompletionSuggestion>();
        var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        Action<string,string> offer=delegate(string display,string insertion){
            if(candidates.Count<80&&display.StartsWith(prefix,StringComparison.OrdinalIgnoreCase)&&seen.Add(display))
                candidates.Add(new SqlCompletionSuggestion(display,insertion));
        };
        if(tableContext.Success){
            foreach(string name in tableNames){offer(name,name);if(candidates.Count==80)break;}
        } else {
            string fullSql=sqlBox.Text;
            int statementStart=fullSql.LastIndexOf(';',Math.Max(0,caret-1))+1,statementEnd=fullSql.IndexOf(';',caret);
            if(statementEnd<0)statementEnd=fullSql.Length;
            string statement=fullSql.Substring(statementStart,Math.Max(0,statementEnd-statementStart));
            var refs=GetReferencedTables(statement);
            if(qualified.Success){
                string qualifier=qualified.Groups["qual"].Value;var matched=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach(KeyValuePair<string,string> relation in refs)
                    if(String.Equals(relation.Key,qualifier,StringComparison.OrdinalIgnoreCase)||String.Equals(relation.Value,qualifier,StringComparison.OrdinalIgnoreCase))matched.Add(relation.Value);
                foreach(string table in matched){List<string> fields;if(tableFields.TryGetValue(table,out fields))
                    foreach(string field in fields){offer(field,field);if(candidates.Count==80)break;}
                    if(candidates.Count==80)break;
                }
            } else {
                if(refs.Count==0)foreach(string keyword in sqlCompletionItems){offer(keyword,keyword);if(candidates.Count==80)break;}
                var distinctTables=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach(KeyValuePair<string,string> relation in refs)distinctTables.Add(relation.Value);
                bool qualify=distinctTables.Count>1;
                foreach(KeyValuePair<string,string> relation in refs){
                    List<string> fields;if(!tableFields.TryGetValue(relation.Value,out fields))continue;
                    foreach(string field in fields){
                        if(!field.StartsWith(prefix,StringComparison.OrdinalIgnoreCase))continue;
                        string qualifier=relation.Key;
                        offer(qualify?field+"  ["+qualifier+"]":field,qualify?qualifier+"."+field:field);
                        if(candidates.Count==80)break;
                    }
                    if(candidates.Count==80)break;
                }
            }
        }
        tableSuggestionList.BeginUpdate();
        try {
            tableSuggestionList.Items.Clear();
            foreach(SqlCompletionSuggestion item in candidates)tableSuggestionList.Items.Add(item);
        } finally { tableSuggestionList.EndUpdate(); }
        if(tableSuggestionList.Items.Count==0){tableSuggestionPopup.Hide();return;}
        int selectedIndex=0;
        if(!force&&previouslySelected.Length>0){
            for(int i=0;i<tableSuggestionList.Items.Count;i++){
                SqlCompletionSuggestion item=tableSuggestionList.Items[i] as SqlCompletionSuggestion;
                if(item!=null&&String.Equals(item.DisplayText,previouslySelected,StringComparison.OrdinalIgnoreCase)){selectedIndex=i;break;}
            }
        }
        tableSuggestionList.SelectedIndex=selectedIndex;
        Point caretPoint=sqlBox.PointToScreen(sqlBox.GetPositionFromCharIndex(caret));
        Point popupPoint=new Point(caretPoint.X,caretPoint.Y+sqlBox.Font.Height+2);
        tableSuggestionPopup.Location=PointToClient(popupPoint);tableSuggestionPopup.Height=180;
        if(!tableSuggestionPopup.Visible)tableSuggestionPopup.Show();tableSuggestionPopup.BringToFront();
    }
    void SqlBoxSuggestionKeyDown(object sender,KeyEventArgs e) {
        if(e.Control&&e.KeyCode==Keys.Space){UpdateTableSuggestions(true);e.Handled=true;e.SuppressKeyPress=true;return;}
        if(!tableSuggestionPopup.Visible)return;
        if(e.KeyCode==Keys.Tab||e.KeyCode==Keys.Enter){ApplySelectedTableSuggestion();e.Handled=true;e.SuppressKeyPress=true;}
        else if(e.KeyCode==Keys.Down){if(tableSuggestionList.SelectedIndex<tableSuggestionList.Items.Count-1)tableSuggestionList.SelectedIndex++;e.Handled=true;e.SuppressKeyPress=true;}
        else if(e.KeyCode==Keys.Up){if(tableSuggestionList.SelectedIndex>0)tableSuggestionList.SelectedIndex--;e.Handled=true;e.SuppressKeyPress=true;}
        else if(e.KeyCode==Keys.Escape){tableSuggestionPopup.Hide();e.Handled=true;e.SuppressKeyPress=true;}
        else if(e.KeyCode==Keys.Left||e.KeyCode==Keys.Right){tableSuggestionPopup.Hide();}
    }
    void ApplySelectedTableSuggestion() {
        SqlCompletionSuggestion suggestion=tableSuggestionList.SelectedItem as SqlCompletionSuggestion;if(suggestion==null)return;int caret=sqlBox.SelectionStart;int contextStart=Math.Max(0,caret-4096);string before=sqlBox.Text.Substring(contextStart,caret-contextStart);int previousStatement=before.LastIndexOf(';');if(previousStatement>=0)before=before.Substring(previousStatement+1);Match tableContext=Regex.Match(before,@"(?is)\b(?:FROM|JOIN|UPDATE|INTO)\s+([A-Za-z0-9_$]*)$");Match token=Regex.Match(before,@"[A-Za-z0-9_$]*$");if(!token.Success){tableSuggestionPopup.Hide();return;}
        string value=suggestion.InsertText;int start=caret-token.Length;applyingTableSuggestion=true;try{sqlBox.Select(start,token.Length);sqlBox.SelectedText=value;sqlBox.SelectionStart=start+value.Length;}finally{applyingTableSuggestion=false;}tableSuggestionPopup.Hide();sqlBox.Focus();sqlBox.SelectionStart=start+value.Length;
    }
    void QueueSqlEditorAssist() { if(sqlAssistTimer==null)return;sqlAssistTimer.Stop();sqlAssistTimer.Start(); }
    [DllImport("user32.dll",EntryPoint="SendMessageW",ExactSpelling=true)] static extern IntPtr SendEditorMessage(IntPtr handle,int message,IntPtr wParam,IntPtr lParam);
    [DllImport("user32.dll")] static extern bool HideCaret(IntPtr handle);
    [DllImport("user32.dll")] static extern bool ShowCaret(IntPtr handle);
    Color SqlTokenColor(Match token) {
        string value=token.Value;
        if(value.StartsWith("--",StringComparison.Ordinal)||value.StartsWith("/*",StringComparison.Ordinal))return Color.FromArgb(145,155,165);
        if(value.StartsWith("\"",StringComparison.Ordinal))return Color.FromArgb(220,190,245);
        if(value.StartsWith("'",StringComparison.Ordinal))return Color.FromArgb(165,220,170);
        if(value.StartsWith(":",StringComparison.Ordinal))return Color.FromArgb(255,210,115);
        if(value.Length>0&&Char.IsDigit(value[0]))return Color.FromArgb(220,190,145);
        return Color.FromArgb(125,190,245);
    }
    void QueueSqlSyntaxHighlight() { if(sqlSyntaxTimer==null)return;sqlSyntaxTimer.Stop();sqlSyntaxTimer.Start(); }
    string highlightedSql;
    List<Match> highlightedTokens;
    bool applyingSqlHighlight;
    void ResetSqlHighlight() { highlightedSql=null;highlightedTokens=null; }
        static readonly string SqlSyntaxPattern=@"--[^\r\n]*|/\*[\s\S]*?\*/|'(?:''|[^'])*'|""(?:""""|[^""])*""|:[A-Za-z_][A-Za-z0-9_$]*|\b(?:SELECT|DISTINCT|FROM|WHERE|AND|OR|NOT|IN|EXISTS|BETWEEN|LIKE|IS|NULL|AS|ON|JOIN|INNER|LEFT|RIGHT|FULL|OUTER|CROSS|GROUP|BY|HAVING|ORDER|ASC|DESC|FIRST|SKIP|ROWS|OFFSET|UNION|CASE|WHEN|THEN|ELSE|END|WITH|RECURSIVE|INSERT|INTO|VALUES|UPDATE|SET|DELETE|MERGE|RETURNING|CREATE|ALTER|DROP|TABLE|VIEW|INDEX|TRIGGER|PROCEDURE|EXECUTE|COMMIT|ROLLBACK|PRIMARY|KEY|FOREIGN|REFERENCES|UNIQUE|CHECK|DEFAULT|CONSTRAINT|CAST|COALESCE|NULLIF|COUNT|SUM|AVG|MIN|MAX|UPPER|LOWER|SUBSTRING|TRIM|CURRENT_DATE|CURRENT_TIME|CURRENT_TIMESTAMP|CURRENT_USER|GEN_ID|EXTRACT|DATEADD|DATEDIFF|CONTAINING|STARTING|SIMILAR|PLAN|DECLARE|SUSPEND|COLLATE)\b|\b\d+(?:[.,]\d+)?\b";
    static bool SameSyntaxToken(Match a,Match b,int offset) {
        return a.Index+offset==b.Index && a.Length==b.Length &&
            String.Equals(a.Value,b.Value,StringComparison.Ordinal);
    }
    internal static void GetSqlHighlightRange(string previousText,List<Match> previousTokens,
        string text,List<Match> tokens,out int start,out int end) {
        start=0;end=text.Length;
        if(previousText!=null&&previousTokens!=null&&!String.Equals(previousText,text,StringComparison.Ordinal)){
            int prefix=0,limit=Math.Min(previousText.Length,text.Length);
            while(prefix<limit&&previousText[prefix]==text[prefix])prefix++;
            int suffix=0;
            while(suffix<limit-prefix&&previousText[previousText.Length-1-suffix]==text[text.Length-1-suffix])suffix++;
            int left=0;
            while(left<previousTokens.Count&&left<tokens.Count){
                Match a=previousTokens[left],b=tokens[left];
                if(a.Index+a.Length>prefix||!SameSyntaxToken(a,b,0))break;
                start=b.Index+b.Length;left++;
            }
            // Compare tokens as well as text so multiline lexical changes extend
            // the recoloring range as far as necessary.
            int oldIndex=previousTokens.Count-1,newIndex=tokens.Count-1;
            int shift=text.Length-previousText.Length;
            while(oldIndex>=left&&newIndex>=left){
                Match a=previousTokens[oldIndex],b=tokens[newIndex];
                if(b.Index<text.Length-suffix||!SameSyntaxToken(a,b,shift))break;
                end=b.Index;oldIndex--;newIndex--;
            }
            start=Math.Min(start,prefix);
            end=Math.Max(end,text.Length-suffix);
        }
    }
    void HighlightSqlSyntax() {
        if(sqlBox==null||sqlBox.IsDisposed||IsDisposed)return;
        if(sqlBox.TextLength==0){ResetSqlHighlight();return;}
        if(sqlBox.TextLength>40000||sqlBox.Lines.Length>100){ResetSqlHighlight();return;}
        int selectionStart=sqlBox.SelectionStart,selectionLength=sqlBox.SelectionLength;
        if(selectionLength>0){ResetSqlHighlight();return;}
        string text=sqlBox.Text;
        var tokens=new List<Match>();
        foreach(Match match in Regex.Matches(text,SqlSyntaxPattern,RegexOptions.IgnoreCase))tokens.Add(match);
        int start,end;
        GetSqlHighlightRange(highlightedSql,highlightedTokens,text,tokens,out start,out end);
        int firstVisible=0;
        try{firstVisible=SendEditorMessage(sqlBox.Handle,0x00CE,IntPtr.Zero,IntPtr.Zero).ToInt32();}catch{}
        IntPtr editorHandle=sqlBox.Handle;bool caretHidden=false,redrawDisabled=false;
        applyingSqlHighlight=true;
        sqlBox.SuspendLayout();
        try {
            if(sqlBox.Focused)caretHidden=HideCaret(editorHandle);
            SendEditorMessage(editorHandle,0x000B,IntPtr.Zero,IntPtr.Zero);redrawDisabled=true;
            if(end>start){
                sqlBox.Select(start,end-start);sqlBox.SelectionColor=Color.FromArgb(230,232,235);
                foreach(Match token in tokens){
                    if(token.Index>=end)break;
                    if(token.Index+token.Length<=start)continue;
                    int from=Math.Max(start,token.Index),to=Math.Min(end,token.Index+token.Length);
                    sqlBox.Select(from,to-from);sqlBox.SelectionColor=SqlTokenColor(token);
                }
            }
            selectionStart=Math.Max(0,Math.Min(selectionStart,sqlBox.TextLength));
            sqlBox.Select(selectionStart,0);
            Color caretColor=Color.FromArgb(230,232,235);
            foreach(Match token in tokens)if(selectionStart>=token.Index&&selectionStart<=token.Index+token.Length){caretColor=SqlTokenColor(token);break;}
            sqlBox.SelectionColor=caretColor;
            highlightedSql=text;highlightedTokens=tokens;
        } catch { ResetSqlHighlight();throw; }
        finally {
            sqlBox.ResumeLayout();
            if(redrawDisabled){SendEditorMessage(editorHandle,0x000B,new IntPtr(1),IntPtr.Zero);sqlBox.Invalidate();}
            if(caretHidden&&sqlBox.Focused)ShowCaret(editorHandle);
            applyingSqlHighlight=false;
        }
        try{int now=SendEditorMessage(editorHandle,0x00CE,IntPtr.Zero,IntPtr.Zero).ToInt32();
            int delta=firstVisible-now;if(delta!=0)SendEditorMessage(editorHandle,0x00B6,IntPtr.Zero,new IntPtr(delta));}catch{}
    }
    void RefreshSqlEditorAssist() { if(sqlBox==null||sqlBox.IsDisposed||IsDisposed)return;if(sqlBox.TextLength>40000||sqlBox.Lines.Length>100){if(sqlVariableStatus!=null){sqlVariableStatus.Text="Script extenso: validação visual de variáveis pausada para manter o editor responsivo. A execução e a substituição continuam disponíveis.";sqlVariableStatus.ForeColor=Color.DimGray;sqlVariableStatus.BackColor=Color.FromArgb(226,229,232);sqlVariableStatus.Visible=true;}UpdateTableSuggestions();return;}UpdateVariableDiagnostics();UpdateTableSuggestions(); }
    bool IsSelectStatement(string sql) { return Regex.IsMatch(sql??"",@"^\s*(SELECT|WITH)\b",RegexOptions.IgnoreCase); }
    List<string> SplitStatements(string sql) {
        sql=RemoveFullLineSqlComments(sql);var result=new List<string>(); if(String.IsNullOrWhiteSpace(sql))return result; int start=0; bool single=false,dbl=false,line=false,block=false;
        for(int i=0;i<sql.Length;i++) { char c=sql[i], n=i+1<sql.Length?sql[i+1]:'\0';
            if(line){if(c=='\n')line=false;continue;} if(block){if(c=='*'&&n=='/'){block=false;i++;}continue;}
            if(single){if(c=='\''&&n=='\''){i++;continue;}if(c=='\'')single=false;continue;}
            if(dbl){if(c=='"'&&n=='"'){i++;continue;}if(c=='"')dbl=false;continue;}
            if(c=='-'&&n=='-'){line=true;i++;continue;} if(c=='/'&&n=='*'){block=true;i++;continue;} if(c=='\''){single=true;continue;} if(c=='"'){dbl=true;continue;}
            if(c==';'){string part=sql.Substring(start,i-start+1).Trim();if(part.Length>0)result.Add(part);start=i+1;}
        }
        string tail=sql.Substring(start).Trim();if(tail.Length>0)result.Add(tail);return result;
    }
    bool PrepareSqlVariables(string source,out string expandedSql,out string error) {
        expandedSql=source??"";error="";var variables=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);var remaining=new StringBuilder();
        string[] lines=(source??"").Replace("\r\n","\n").Replace('\r','\n').Split('\n');
        foreach(string line in lines) {
            Match declaration=Regex.Match(line,@"^\s*:(?<name>[A-Za-z_][A-Za-z0-9_$]*)\s*=\s*(?<value>.+?)\s*;?\s*$");
            if(!declaration.Success){remaining.AppendLine(line);continue;}
            string name=declaration.Groups["name"].Value,value=declaration.Groups["value"].Value.Trim();
            if(value.EndsWith(";",StringComparison.Ordinal))value=value.Substring(0,value.Length-1).TrimEnd();
            bool valid=Regex.IsMatch(value,@"^'(?:''|[^'])*'$",RegexOptions.Singleline)||Regex.IsMatch(value,@"^[+-]?(?:\d+(?:[\.,]\d*)?|[\.,]\d+)$")||Regex.IsMatch(value,@"^(NULL|CURRENT_DATE|CURRENT_TIME|CURRENT_TIMESTAMP)$",RegexOptions.IgnoreCase)||Regex.IsMatch(value,@"^(DATE|TIME|TIMESTAMP)\s+'(?:''|[^'])*'$",RegexOptions.IgnoreCase|RegexOptions.Singleline);
            if(!valid){error="O valor da variável :"+name+" não parece um literal SQL válido. Use texto entre aspas simples, número, NULL ou DATE/TIME/TIMESTAMP entre aspas.";return false;}
            if(Regex.IsMatch(value,@"^[+-]?(?:\d+(?:[\.,]\d*)?|[\.,]\d+)$"))value=value.Replace(',','.');
            if(variables.ContainsKey(name)){error="A variável :"+name+" foi definida mais de uma vez. Mantenha somente uma atribuição.";return false;}
            variables[name]=value;
        }
        if(variables.Count==0)return true;
        var output=new StringBuilder();bool single=false,dbl=false,lineComment=false,blockComment=false;
        for(int i=0;i<remaining.Length;i++) {
            char c=remaining[i],next=i+1<remaining.Length?remaining[i+1]:'\0';
            if(lineComment){output.Append(c);if(c=='\n')lineComment=false;continue;}
            if(blockComment){output.Append(c);if(c=='*'&&next=='/'){output.Append(next);i++;blockComment=false;}continue;}
            if(single){output.Append(c);if(c=='\''&&next=='\''){output.Append(next);i++;continue;}if(c=='\'')single=false;continue;}
            if(dbl){output.Append(c);if(c=='"'&&next=='"'){output.Append(next);i++;continue;}if(c=='"')dbl=false;continue;}
            if(c=='-'&&next=='-'){output.Append(c).Append(next);i++;lineComment=true;continue;}
            if(c=='/'&&next=='*'){output.Append(c).Append(next);i++;blockComment=true;continue;}
            if(c=='\''){single=true;output.Append(c);continue;}if(c=='"'){dbl=true;output.Append(c);continue;}
            if(c==':'&&(i==0||remaining[i-1]!=':')&&i+1<remaining.Length&&(Char.IsLetter(remaining[i+1])||remaining[i+1]=='_')) {
                int end=i+2;while(end<remaining.Length&&(Char.IsLetterOrDigit(remaining[end])||remaining[end]=='_'||remaining[end]=='$'))end++;
                string name=remaining.ToString(i+1,end-i-1),literal;
                if(!variables.TryGetValue(name,out literal)){if(variables.Count==1){foreach(var only in variables){literal=only.Value;break;}}else{error="A variável :"+name+" foi usada, mas não foi definida antes da consulta. Exemplo: :"+name+"='21'";return false;}}
                output.Append(literal);i=end-1;continue;
            }
            output.Append(c);
        }
        expandedSql=output.ToString();return true;
    }    static string UniqueIsqlColumnName(Dictionary<string,string> row,string key) {
        string candidate=key;int suffix=2;while(row.ContainsKey(candidate))candidate=key+"_"+(suffix++).ToString(System.Globalization.CultureInfo.InvariantCulture);return candidate;
    }
    List<Dictionary<string,string>> ParseListRows(string raw) {
        var rows=new List<Dictionary<string,string>>();var current=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        bool separator=false;string first="";
        foreach(string original in (raw??"").Replace("\r","").Split('\n')) {
            if(String.IsNullOrWhiteSpace(original)){separator=true;continue;}
            string key,val;if(!TryParseIsqlFieldLine(original,out key,out val))continue;
            if(separator&&current.Count>0&&String.Equals(key,first,StringComparison.OrdinalIgnoreCase)){rows.Add(current);current=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);first="";}if(current.Count==0)first=key;separator=false;current[UniqueIsqlColumnName(current,key)]=NormalizeFirebirdDate(val??"");
        }
        if(current.Count>0)rows.Add(current);return rows;
    }
        DataTable BuildResultTable(string raw) { using(var reader=new StringReader(raw??""))return BuildResultTable(reader); }
    DataTable BuildResultTable(TextReader reader) {
        var table=new DataTable();var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);var current=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);string firstFieldName="";table.BeginLoadData();
        Action flush=delegate(){if(current.Count==0)return;foreach(string key in current.Keys)if(names.Add(key))table.Columns.Add(key,typeof(string));DataRow row=table.NewRow();foreach(var pair in current)row[pair.Key]=pair.Value??"";table.Rows.Add(row);current=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);firstFieldName="";};
        // LIST ON separates records with blank lines; duplicate column labels can occur within a record.
        bool separator=false;string line;while((line=reader.ReadLine())!=null){if(String.IsNullOrWhiteSpace(line)){separator=true;continue;}string key,val;if(!TryParseIsqlFieldLine(line,out key,out val))continue;if(separator&&current.Count>0&&String.Equals(key,firstFieldName,StringComparison.OrdinalIgnoreCase))flush();if(current.Count==0)firstFieldName=key;separator=false;current[UniqueIsqlColumnName(current,key)]=NormalizeFirebirdDate(val??"");}
        flush();table.EndLoadData();table.AcceptChanges();return table;
    }
    static void RemoveRowsWithoutVisibleValues(DataTable table) {
        if(table==null||!table.Columns.Contains(DbKeyLocatorColumn))return;
        for(int rowIndex=table.Rows.Count-1;rowIndex>=0;rowIndex--){DataRow row=table.Rows[rowIndex];bool hasVisibleValue=false;foreach(DataColumn column in table.Columns){if(String.Equals(column.ColumnName,DbKeyLocatorColumn,StringComparison.OrdinalIgnoreCase)||column.ColumnName.StartsWith("CS_INTERNAL_DB_KEY",StringComparison.OrdinalIgnoreCase))continue;if(row.IsNull(column))continue;string value=Convert.ToString(row[column]);if(!String.IsNullOrWhiteSpace(value)&&!String.Equals(value.Trim(),"<null>",StringComparison.OrdinalIgnoreCase)){hasVisibleValue=true;break;}}if(!hasVisibleValue)table.Rows.RemoveAt(rowIndex);}
    }
    static bool IsIsqlFieldName(string key) { return !String.IsNullOrWhiteSpace(key)&&key.Length<=128&&(Regex.IsMatch(key,@"^[A-Za-z][A-Za-z0-9_$]*$")||Regex.IsMatch(key,@"^""(?:""""|[^""])+""$")); }
    static bool TryParseIsqlFieldLine(string line,out string key,out string value) { key=null;value=null;if(String.IsNullOrWhiteSpace(line))return false;int equals=line.IndexOf(" = ",StringComparison.Ordinal);if(equals>0){key=line.Substring(0,equals).Trim();value=line.Substring(equals+3).Trim();}else{Match pair=Regex.Match(line,@"^\s*(?<key>""(?:""""|[^""])+""|[A-Za-z][A-Za-z0-9_$]*)(?<separator>[ \t]+)(?<value>.*)$");if(!pair.Success)return false;key=pair.Groups["key"].Value.Trim();value=pair.Groups["value"].Value.Trim();if(pair.Groups["separator"].Length==1&&key.Trim('"').Length!=31)return false;}return IsIsqlFieldName(key); }
    internal static DataTable RunSelectIsql(string sql,string exe,string database,string password,out string diagnostic) { return RunSelectIsql(sql,exe,database,password,null,out diagnostic); }
    internal static DataTable RunSelectIsql(string sql,string exe,string database,string password,Func<DataTable,List<Dictionary<string,string>>,bool> onBatch,out string diagnostic) { return RunSelectIsql(sql,exe,database,password,onBatch,CancellationToken.None,out diagnostic); }
    internal static DataTable RunSelectIsql(string sql,string exe,string database,string password,Func<DataTable,List<Dictionary<string,string>>,bool> onBatch,CancellationToken cancellationToken,out string diagnostic) {
        return RunSelectIsql(sql,exe,database,password,onBatch,cancellationToken,false,out diagnostic);
    }
    internal static DataTable RunSelectIsql(string sql,string exe,string database,string password,Func<DataTable,List<Dictionary<string,string>>,bool> onBatch,CancellationToken cancellationToken,bool identifierDialect,out string diagnostic) {

        var psi=new ProcessStartInfo{FileName=exe,Arguments="-q -ch UTF8",WorkingDirectory=Path.GetDirectoryName(exe),UseShellExecute=false,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true,CreateNoWindow=true,StandardOutputEncoding=FirebirdOutputText.Encoding,StandardErrorEncoding=FirebirdOutputText.Encoding};ClearInheritedFirebirdCredentials(psi);
        using(var p=new Process{StartInfo=psi}){if(!p.Start())throw new Exception("Não foi possível iniciar o isql.exe.");CancellationTokenRegistration cancellationRegistration=cancellationToken.Register(delegate{try{if(!p.HasExited)p.Kill();}catch{}});Task<string> stderrRead=p.StandardError.ReadToEndAsync();Action writeInputs=delegate{string db=FirebirdConnectionTarget(database).Replace("'","''"),pw=password.Replace("'","''");WriteIsqlInput(p,"CONNECT '"+db+"' USER 'SYSDBA' PASSWORD '"+pw+"';");if(identifierDialect)WriteIsqlInput(p,"SET SQL DIALECT 3;");WriteIsqlInput(p,"SET BLOB;");WriteIsqlInput(p,"SET LIST ON;");WriteIsqlInput(p,"SET BAIL ON;");string script=sql.TrimEnd();if(!script.EndsWith(";",StringComparison.Ordinal))script+=";";WriteIsqlInput(p,script);WriteIsqlInput(p,"COMMIT;");WriteIsqlInput(p,"QUIT;");CloseIsqlInput(p);};Task inputWrite=null;if(onBatch!=null)inputWrite=Task.Run(writeInputs);else writeInputs();
            var errors=new StringBuilder();bool captureError=false,cancelledByUser=false;var filtered=new StringReader("");var table=new DataTable();var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);var current=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);string firstFieldName="";bool streaming=onBatch!=null;if(!streaming)table.BeginLoadData();var pendingRows=new List<Dictionary<string,string>>();Action flush=delegate(){if(current.Count==0)return;if(!streaming)foreach(string key in current.Keys)if(names.Add(key))table.Columns.Add(key,typeof(string));if(streaming){pendingRows.Add(new Dictionary<string,string>(current,StringComparer.OrdinalIgnoreCase));if(pendingRows.Count>=2000){List<Dictionary<string,string>> ready=pendingRows;pendingRows=new List<Dictionary<string,string>>();if(!onBatch(table,ready)){cancelledByUser=true;try{p.Kill();}catch{}}}}else{DataRow row=table.NewRow();foreach(var pair in current)row[pair.Key]=pair.Value??"";table.Rows.Add(row);}current=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);firstFieldName="";};
            // BLOB output can contain blank lines and explanatory text. Only
            // accept LIST ON's FIELD = VALUE form and split rows on repeated fields.
            bool separator=false;string line;while(!cancelledByUser&&(line=p.StandardOutput.ReadLine())!=null){if(captureError){errors.AppendLine(line);continue;}if(line.IndexOf("Statement failed",StringComparison.OrdinalIgnoreCase)>=0||line.IndexOf("SQLSTATE =",StringComparison.OrdinalIgnoreCase)>=0||line.IndexOf("SQL error code",StringComparison.OrdinalIgnoreCase)>=0||line.IndexOf("ERROR:",StringComparison.OrdinalIgnoreCase)>=0){captureError=true;errors.AppendLine(line);continue;}if(String.IsNullOrWhiteSpace(line)){separator=true;continue;}string key,val;if(!TryParseIsqlFieldLine(line,out key,out val))continue;if(separator&&current.Count>0&&String.Equals(key,firstFieldName,StringComparison.OrdinalIgnoreCase))flush();if(current.Count==0)firstFieldName=key;separator=false;current[UniqueIsqlColumnName(current,key)]=NormalizeFirebirdDate(val??"");}
            if(cancellationToken.IsCancellationRequested)cancelledByUser=true;if(!cancelledByUser){flush();if(streaming&&pendingRows.Count>0&&!onBatch(table,pendingRows)){cancelledByUser=true;try{p.Kill();}catch{}}}p.WaitForExit();if(inputWrite!=null){try{inputWrite.Wait();}catch(AggregateException ex){if(!cancellationToken.IsCancellationRequested)errors.AppendLine(ex.GetBaseException().Message);}}if(!streaming){table.EndLoadData();RemoveRowsWithoutVisibleValues(table);table.AcceptChanges();}string stderr=stderrRead.Result;if(!String.IsNullOrWhiteSpace(stderr))errors.AppendLine(stderr.Trim());if(!cancelledByUser&&p.ExitCode!=0&&errors.Length==0)errors.AppendLine("Statement failed (isql exit code "+p.ExitCode.ToString()+")");diagnostic=cancelledByUser?"CANCELLED_BY_USER":errors.ToString();cancellationRegistration.Dispose();return table;
        }
    }    static string NormalizeFirebirdDate(string value) { if(String.IsNullOrWhiteSpace(value)||!Regex.IsMatch(value,@"^\d{1,2}-[A-Za-z]{3}-\d{4}$"))return value;DateTime parsed;if(DateTime.TryParseExact(value,new string[]{"d-MMM-yyyy","dd-MMM-yyyy"},System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.None,out parsed))return parsed.ToString("dd.MM.yyyy",System.Globalization.CultureInfo.InvariantCulture);return value; }
    string GetSimpleTableName(string sql) {
        string text=sql??"";
        Match m=Regex.Match(text,@"^\s*SELECT\s+(?<projection>[\s\S]*?)\s+FROM\s+(?<quoted>""(?:""""|[^""])+""|(?<plain>[A-Za-z][A-Za-z0-9_$]*))(?<source>[\s\S]*?)\s+WHERE\b",RegexOptions.IgnoreCase);
        if(m.Success){
            string projection=m.Groups["projection"].Value.Trim();string source=m.Groups["source"].Value.Trim();
            Match alias=Regex.Match(source,@"^(?:(?:AS\s+)?(?<alias>[A-Za-z][A-Za-z0-9_$]*)\s*)?$",RegexOptions.IgnoreCase);
            if(alias.Success&&Regex.IsMatch(projection,@"^(?:\*|"+Regex.Escape(alias.Groups["alias"].Value)+@"\.\*)$",RegexOptions.IgnoreCase))
                return m.Groups["quoted"].Success?m.Groups["quoted"].Value:m.Groups["plain"].Value.ToUpperInvariant();
        }
        if(Regex.IsMatch(text,@"\b(JOIN|UNION|GROUP\s+BY|HAVING|DISTINCT)\b",RegexOptions.IgnoreCase))return "";
        Match simple=Regex.Match(text,@"^\s*SELECT\s+(?<projection>[\s\S]*?)\s+FROM\s+(?<quoted>""(?:""""|[^""])+""|(?<plain>[A-Za-z][A-Za-z0-9_$]*))(?<tail>[\s\S]*)$",RegexOptions.IgnoreCase);
        if(!simple.Success)return "";string p=simple.Groups["projection"].Value.Trim();
        if(p!="*"&&!Regex.IsMatch(p,@"^(?:""(?:""""|[^""])+""|[A-Za-z][A-Za-z0-9_$]*)(?:\s*,\s*(?:""(?:""""|[^""])+""|[A-Za-z][A-Za-z0-9_$]*))*$"))return "";
        string tail=simple.Groups["tail"].Value;if(!Regex.IsMatch(tail,@"^\s*(?:(?:AS\s+)?[A-Za-z][A-Za-z0-9_$]*\s+)?(?:WHERE\b|ORDER\s+BY\b|ROWS\b|FIRST\b|SKIP\b|FETCH\b|PLAN\b|WITH\s+LOCK\b|FOR\s+UPDATE\b|;|$)[\s\S]*$",RegexOptions.IgnoreCase))return "";
        return simple.Groups["quoted"].Success?simple.Groups["quoted"].Value:simple.Groups["plain"].Value.ToUpperInvariant();
    }    string AddDbKeyLocator(string sql) {
        if(GetSimpleTableName(sql).Length==0)return sql??"";
        string text=sql??"";
        Match aliased=Regex.Match(text,@"^\s*SELECT\s+(?<alias>[A-Za-z][A-Za-z0-9_$]*)\.\*\s+FROM\s+(?<table>""[^""]+""|[A-Za-z][A-Za-z0-9_$]*)(?:\s+(?:AS\s+)?(?<sourceAlias>[A-Za-z][A-Za-z0-9_$]*))?\s+WHERE\b",RegexOptions.IgnoreCase);
        if(aliased.Success&&String.Equals(aliased.Groups["alias"].Value,aliased.Groups["sourceAlias"].Value,StringComparison.OrdinalIgnoreCase)){
            int star=text.IndexOf('*',aliased.Index,aliased.Length);if(star>=0)return text.Substring(0,star+1)+", RDB$DB_KEY AS "+DbKeyLocatorColumn+text.Substring(star+1);
        }
        Match match=Regex.Match(text,@"^\s*SELECT\s+\*\s+FROM\s+(?<table>""[^""]+""|[A-Za-z][A-Za-z0-9_$]*)(?=\s*(?:WHERE\b|ORDER\b|GROUP\b|HAVING\b|ROWS\b|FIRST\b|SKIP\b|FETCH\b|PLAN\b|WITH\b|FOR\b|;|$))",RegexOptions.IgnoreCase);
        if(!match.Success)return text;int position=text.IndexOf('*',match.Index,match.Length);if(position<0)return text;string relation=match.Groups["table"].Value;return text.Substring(0,position)+relation+".*, RDB$DB_KEY AS "+DbKeyLocatorColumn+text.Substring(position+1);
    }    string GetSingleTableSourceName(string sql) {
        string text=sql??"";if(Regex.IsMatch(text,@"\b(JOIN|UNION)\b",RegexOptions.IgnoreCase))return "";
        Match m=Regex.Match(text,@"\bFROM\s+(?:""(?<quoted>[^""]+)""|(?<plain>[A-Za-z][A-Za-z0-9_$]*))(?=\s|;|$)",RegexOptions.IgnoreCase);
        if(!m.Success)return "";return m.Groups["quoted"].Success?m.Groups["quoted"].Value:m.Groups["plain"].Value.ToUpperInvariant();
    }
    string SqlTextLiteral(string value) { if(value==null||String.Equals(value,"<null>",StringComparison.OrdinalIgnoreCase))return "NULL";return "'"+value.Replace("'","''")+"'"; }
    bool IsNumericFieldType(int type) { return type==7||type==8||type==9||type==10||type==11||type==16||type==24||type==25||type==26||type==27; }
    string NormalizeSqlNumber(string value,string columnName) {
        string number=(value??"").Trim().Replace(" ","").Replace("\u00A0","");if(number.Length==0)throw new FormatException("O campo "+columnName+" exige um número. Informe um valor, por exemplo 65,90 ou 65.90.");
        int comma=number.LastIndexOf(','),dot=number.LastIndexOf('.');char decimalSeparator=comma>dot?',':'.';
        if(comma>=0&&dot>=0){char grouping=decimalSeparator==','?'.':',';number=number.Replace(grouping.ToString(),"");number=number.Replace(decimalSeparator,'.');}
        else if(comma>=0){int last=comma;number=number.Substring(0,last).Replace(",","")+"."+number.Substring(last+1).Replace(",","");}
        else if(dot>=0&&number.IndexOf('.')!=dot){int last=dot;number=number.Substring(0,last).Replace(".","")+"."+number.Substring(last+1).Replace(".","");}
        decimal parsed;if(!decimal.TryParse(number,System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out parsed))throw new FormatException("O valor informado no campo "+columnName+" não é um número válido. Use, por exemplo, 65,90 ou 65.90.");
        return number;
    }
    string TrimSqlNumericZeros(string value) { string number=(value??"").Trim();int exponent=number.IndexOfAny(new char[]{'e','E'});string suffix=exponent>=0?number.Substring(exponent):"";string mantissa=exponent>=0?number.Substring(0,exponent):number;int dot=mantissa.IndexOf('.');if(dot>=0){mantissa=mantissa.TrimEnd('0');if(mantissa.EndsWith(".",StringComparison.Ordinal))mantissa=mantissa.Substring(0,mantissa.Length-1);}if(mantissa=="-0"||mantissa=="+0"||mantissa.Length==0)mantissa="0";return mantissa+suffix; }
    static bool TryFormatAggregateDecimal(object value,QueryResultState state,out string formatted) {
        formatted=null;if(value==null||value==DBNull.Value||state==null||state.Table==null||state.Table.Columns.Count!=1)return false;
        if(!Regex.IsMatch(state.Sql??@"",@"^\s*SELECT\s+(?:SUM|AVG)\s*\(",RegexOptions.IgnoreCase))return false;
        decimal number;if(!decimal.TryParse(Convert.ToString(value),System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out number))return false;
        formatted=NumericDisplay.Format(number);return true;
    }
    string FormatExportValue(object value,QueryResultState state,string columnName) {
        if(value==null||value==DBNull.Value)return "";string text=Convert.ToString(value);if(String.IsNullOrWhiteSpace(text)||String.Equals(text.Trim(),"<null>",StringComparison.OrdinalIgnoreCase))return text;
        string whole;if(NumericDisplay.TryFormatWholeDecimal(value,out whole))return whole;
        string aggregate;if(TryFormatAggregateDecimal(value,state,out aggregate))return aggregate;
        int type,scale;if(state==null||!state.FieldTypes.TryGetValue(columnName??"",out type)||!IsNumericFieldType(type)||!state.FieldScales.TryGetValue(columnName??"",out scale))return text;
        try{string normalized=NormalizeSqlNumber(text,columnName);decimal parsed;if(decimal.TryParse(normalized,System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out parsed))return NumericDisplay.Format(parsed);}catch{}
        return text;
    }
    bool IsSqlNullValue(object value) { return value==null||value==DBNull.Value||String.Equals(Convert.ToString(value).Trim(),"<null>",StringComparison.OrdinalIgnoreCase); }
    string SqlLiteralForColumn(object value,QueryResultState state,string columnName) {
        if(value==null||value==DBNull.Value)return "NULL";string text=Convert.ToString(value);if(String.Equals(text,"<null>",StringComparison.OrdinalIgnoreCase))return "NULL";int type;
        if(state!=null&&state.FieldTypes.TryGetValue(columnName??"",out type)&&IsNumericFieldType(type))return TrimSqlNumericZeros(NormalizeSqlNumber(text,columnName));
        return SqlTextLiteral(text);
    }
    string SqlIdentifier(string value) { if(Regex.IsMatch(value??"",@"^[A-Za-z][A-Za-z0-9_$]*$"))return value;return "\""+value.Replace("\"","\"\"")+"\""; }
    string FirebirdMetadataType(int type,int subType,int precision,int scale,int characterLength,int segmentLength) {
        if(type==261)return "BLOB SUB_TYPE "+subType.ToString()+(segmentLength>0?" SEGMENT SIZE "+segmentLength.ToString():"");
        if((type==7||type==8||type==16)&&(subType==1||subType==2)){
            string numericType=subType==1?"NUMERIC":"DECIMAL";
            if(precision>0)return numericType+"("+precision.ToString()+(scale<0?","+Math.Abs(scale).ToString():"")+")";
            return numericType;
        }
        string name;
        switch(type){case 7:name="SMALLINT";break;case 8:name="INTEGER";break;case 9:name="QUAD";break;case 10:name="FLOAT";break;case 11:name="D_FLOAT";break;case 12:name="DATE";break;case 13:name="TIME";break;case 14:name="CHAR";break;case 16:name="BIGINT";break;case 23:name="BOOLEAN";break;case 24:name="DECFLOAT(16)";break;case 25:name="TIME WITH TIME ZONE";break;case 26:name="TIMESTAMP WITH TIME ZONE";break;case 27:name="DOUBLE PRECISION";break;case 35:name="TIMESTAMP";break;case 37:name="VARCHAR";break;case 40:name="CSTRING";break;default:name="TIPO "+type.ToString();break;}
        if((type==14||type==37||type==40)&&characterLength>0)return name+"("+characterLength.ToString()+")";
        return name;
    }
    static string DdlValue(DataRow row,string column) { if(row==null||row.IsNull(column))return "";string value=Convert.ToString(row[column]).Trim();return String.Equals(value,"<null>",StringComparison.OrdinalIgnoreCase)?"":value; }
    DataTable ReadDdlMetadata(string sql,string executable,string database,string password) {
        string diagnostic="";DataTable result=RunSelectIsql(sql,executable,database,password,out diagnostic);
        if(HasSqlError(diagnostic))throw new InvalidOperationException(diagnostic);
        return result;
    }
    string TriggerDdlEvent(int type) {
        switch(type){case 1:return "BEFORE INSERT";case 2:return "AFTER INSERT";case 3:return "BEFORE UPDATE";case 4:return "AFTER UPDATE";case 5:return "BEFORE DELETE";case 6:return "AFTER DELETE";case 17:return "BEFORE INSERT OR UPDATE";case 18:return "AFTER INSERT OR UPDATE";case 25:return "BEFORE INSERT OR DELETE";case 26:return "AFTER INSERT OR DELETE";case 27:return "BEFORE UPDATE OR DELETE";case 28:return "AFTER UPDATE OR DELETE";case 113:return "BEFORE INSERT OR UPDATE OR DELETE";case 114:return "AFTER INSERT OR UPDATE OR DELETE";default:return "";}
    }
    List<string> BuildKeyConstraintDdl(DataTable rows) {
        var output=new List<string>();string currentName="",currentType="";var fields=new List<string>();
        Action flush=delegate{if(fields.Count>0)output.Add("CONSTRAINT "+SqlIdentifier(currentName)+" "+currentType+" ("+String.Join(", ",fields.ToArray())+")");fields.Clear();};
        foreach(DataRow row in rows.Rows){string name=DdlValue(row,"CONSTRAINT_NAME"),type=DdlValue(row,"CONSTRAINT_TYPE"),field=DdlValue(row,"FIELD_NAME");if(name.Length==0||field.Length==0)continue;if(currentName.Length>0&&!String.Equals(currentName,name,StringComparison.OrdinalIgnoreCase))flush();if(fields.Count==0){currentName=name;currentType=type;}fields.Add(SqlIdentifier(field));}flush();return output;
    }
    List<string> BuildForeignKeyDdl(DataTable rows) {
        var output=new List<string>();string currentName="",parentTable="",updateRule="",deleteRule="";var sourceFields=new List<string>();var targetFields=new List<string>();
        Action flush=delegate{if(sourceFields.Count==0)return;var clause=new StringBuilder("CONSTRAINT ").Append(SqlIdentifier(currentName)).Append(" FOREIGN KEY (").Append(String.Join(", ",sourceFields.ToArray())).Append(") REFERENCES ").Append(SqlIdentifier(parentTable)).Append(" (").Append(String.Join(", ",targetFields.ToArray())).Append(")");if(updateRule.Length>0&&updateRule!="RESTRICT")clause.Append(" ON UPDATE ").Append(updateRule);if(deleteRule.Length>0&&deleteRule!="RESTRICT")clause.Append(" ON DELETE ").Append(deleteRule);output.Add(clause.ToString());sourceFields.Clear();targetFields.Clear();};
        foreach(DataRow row in rows.Rows){string name=DdlValue(row,"CONSTRAINT_NAME");if(name.Length==0)continue;if(currentName.Length>0&&!String.Equals(currentName,name,StringComparison.OrdinalIgnoreCase))flush();if(sourceFields.Count==0){currentName=name;parentTable=DdlValue(row,"PARENT_TABLE");updateRule=DdlValue(row,"UPDATE_RULE");deleteRule=DdlValue(row,"DELETE_RULE");}sourceFields.Add(SqlIdentifier(DdlValue(row,"FIELD_NAME")));targetFields.Add(SqlIdentifier(DdlValue(row,"PARENT_FIELD")));}flush();return output;
    }
    string BuildTableDdl(string relation,string executable,string database,string password) {
        relation=(relation??"").Trim();
        if(relation.Length>=2&&relation[0]=='"'&&relation[relation.Length-1]=='"')
            relation=relation.Substring(1,relation.Length-2).Replace("\"\"", "\"");
        string safeRelation=relation.Replace("'","''");
        string relationSql="SELECT TRIM(R.RDB$RELATION_NAME) AS RELATION_NAME, TRIM(R.RDB$OWNER_NAME) AS OWNER_NAME, TRIM(R.RDB$DESCRIPTION) AS TABLE_DESCRIPTION FROM RDB$RELATIONS R WHERE R.RDB$RELATION_NAME='"+safeRelation+"' OR UPPER(R.RDB$RELATION_NAME)=UPPER('"+safeRelation+"') ORDER BY CASE WHEN R.RDB$RELATION_NAME='"+safeRelation+"' THEN 0 ELSE 1 END;";
        DataTable ownerRows=ReadDdlMetadata(relationSql,executable,database,password);
        if(ownerRows.Rows.Count==0)throw new InvalidOperationException("A tabela "+relation+" não foi encontrada no catálogo do Firebird.");
        relation=DdlValue(ownerRows.Rows[0],"RELATION_NAME");safeRelation=relation.Replace("'","''");string quotedRelation=SqlIdentifier(relation);
        string owner=DdlValue(ownerRows.Rows[0],"OWNER_NAME"),tableDescription=DdlValue(ownerRows.Rows[0],"TABLE_DESCRIPTION");
        string fieldSql="SELECT RF.RDB$FIELD_POSITION AS FIELD_POSITION, TRIM(RF.RDB$FIELD_NAME) AS FIELD_NAME, F.RDB$FIELD_TYPE AS FIELD_TYPE, COALESCE(F.RDB$FIELD_SUB_TYPE,0) AS FIELD_SUB_TYPE, COALESCE(F.RDB$FIELD_LENGTH,0) AS FIELD_LENGTH, COALESCE(F.RDB$FIELD_SCALE,0) AS FIELD_SCALE, COALESCE(F.RDB$FIELD_PRECISION,0) AS FIELD_PRECISION, COALESCE(F.RDB$CHARACTER_LENGTH,0) AS CHAR_LEN, COALESCE(F.RDB$SEGMENT_LENGTH,0) AS SEGMENT_LENGTH, COALESCE(RF.RDB$NULL_FLAG,F.RDB$NULL_FLAG,0) AS NOT_NULL, TRIM(RF.RDB$DEFAULT_SOURCE) AS COLUMN_DEFAULT, TRIM(F.RDB$DEFAULT_SOURCE) AS DOMAIN_DEFAULT, TRIM(F.RDB$COMPUTED_SOURCE) AS COMPUTED_SOURCE, TRIM(RF.RDB$DESCRIPTION) AS COLUMN_DESCRIPTION, TRIM(CS.RDB$CHARACTER_SET_NAME) AS CHARSET_NAME FROM RDB$RELATION_FIELDS RF JOIN RDB$FIELDS F ON F.RDB$FIELD_NAME=RF.RDB$FIELD_SOURCE LEFT JOIN RDB$CHARACTER_SETS CS ON CS.RDB$CHARACTER_SET_ID=F.RDB$CHARACTER_SET_ID WHERE RF.RDB$RELATION_NAME='"+safeRelation+"' ORDER BY RF.RDB$FIELD_POSITION;";
        DataTable fieldRows=ReadDdlMetadata(fieldSql,executable,database,password);if(fieldRows.Rows.Count==0)throw new InvalidOperationException("O Firebird não retornou campos para a tabela "+relation+".");
        string keySql="SELECT TRIM(C.RDB$CONSTRAINT_NAME) AS CONSTRAINT_NAME, TRIM(C.RDB$CONSTRAINT_TYPE) AS CONSTRAINT_TYPE, TRIM(S.RDB$FIELD_NAME) AS FIELD_NAME, S.RDB$FIELD_POSITION AS FIELD_POSITION FROM RDB$RELATION_CONSTRAINTS C JOIN RDB$INDEX_SEGMENTS S ON S.RDB$INDEX_NAME=C.RDB$INDEX_NAME WHERE C.RDB$RELATION_NAME='"+safeRelation+"' AND C.RDB$CONSTRAINT_TYPE IN ('PRIMARY KEY','UNIQUE') ORDER BY C.RDB$CONSTRAINT_NAME,S.RDB$FIELD_POSITION;";
        DataTable keyRows=ReadDdlMetadata(keySql,executable,database,password);
        string foreignSql="SELECT TRIM(C.RDB$CONSTRAINT_NAME) AS CONSTRAINT_NAME, TRIM(S.RDB$FIELD_NAME) AS FIELD_NAME, TRIM(U.RDB$RELATION_NAME) AS PARENT_TABLE, TRIM(US.RDB$FIELD_NAME) AS PARENT_FIELD, TRIM(RC.RDB$UPDATE_RULE) AS UPDATE_RULE, TRIM(RC.RDB$DELETE_RULE) AS DELETE_RULE, S.RDB$FIELD_POSITION AS FIELD_POSITION FROM RDB$RELATION_CONSTRAINTS C JOIN RDB$REF_CONSTRAINTS RC ON RC.RDB$CONSTRAINT_NAME=C.RDB$CONSTRAINT_NAME JOIN RDB$RELATION_CONSTRAINTS U ON U.RDB$CONSTRAINT_NAME=RC.RDB$CONST_NAME_UQ JOIN RDB$INDEX_SEGMENTS S ON S.RDB$INDEX_NAME=C.RDB$INDEX_NAME JOIN RDB$INDEX_SEGMENTS US ON US.RDB$INDEX_NAME=U.RDB$INDEX_NAME AND US.RDB$FIELD_POSITION=S.RDB$FIELD_POSITION WHERE C.RDB$RELATION_NAME='"+safeRelation+"' AND C.RDB$CONSTRAINT_TYPE='FOREIGN KEY' ORDER BY C.RDB$CONSTRAINT_NAME,S.RDB$FIELD_POSITION;";
        DataTable foreignRows=ReadDdlMetadata(foreignSql,executable,database,password);
        string checkSql="SELECT TRIM(C.RDB$CONSTRAINT_NAME) AS CONSTRAINT_NAME, TRIM(T.RDB$TRIGGER_SOURCE) AS CHECK_SOURCE FROM RDB$RELATION_CONSTRAINTS C JOIN RDB$CHECK_CONSTRAINTS CC ON CC.RDB$CONSTRAINT_NAME=C.RDB$CONSTRAINT_NAME JOIN RDB$TRIGGERS T ON T.RDB$TRIGGER_NAME=CC.RDB$TRIGGER_NAME WHERE C.RDB$RELATION_NAME='"+safeRelation+"' AND C.RDB$CONSTRAINT_TYPE='CHECK' ORDER BY C.RDB$CONSTRAINT_NAME;";
        DataTable checkRows=ReadDdlMetadata(checkSql,executable,database,password);
        string indexSql="SELECT TRIM(I.RDB$INDEX_NAME) AS INDEX_NAME, COALESCE(I.RDB$UNIQUE_FLAG,0) AS UNIQUE_FLAG, COALESCE(I.RDB$INDEX_INACTIVE,0) AS INACTIVE_FLAG, COALESCE(I.RDB$INDEX_TYPE,0) AS INDEX_TYPE, TRIM(S.RDB$FIELD_NAME) AS FIELD_NAME, S.RDB$FIELD_POSITION AS FIELD_POSITION, TRIM(I.RDB$EXPRESSION_SOURCE) AS EXPRESSION_SOURCE FROM RDB$INDICES I LEFT JOIN RDB$INDEX_SEGMENTS S ON S.RDB$INDEX_NAME=I.RDB$INDEX_NAME LEFT JOIN RDB$RELATION_CONSTRAINTS C ON C.RDB$INDEX_NAME=I.RDB$INDEX_NAME WHERE I.RDB$RELATION_NAME='"+safeRelation+"' AND COALESCE(I.RDB$SYSTEM_FLAG,0)=0 AND C.RDB$CONSTRAINT_NAME IS NULL ORDER BY I.RDB$INDEX_NAME,S.RDB$FIELD_POSITION;";
        DataTable indexRows=ReadDdlMetadata(indexSql,executable,database,password);
        string triggerSql="SELECT TRIM(RDB$TRIGGER_NAME) AS TRIGGER_NAME, RDB$TRIGGER_TYPE AS TRIGGER_TYPE, COALESCE(RDB$TRIGGER_SEQUENCE,0) AS TRIGGER_SEQUENCE, COALESCE(RDB$TRIGGER_INACTIVE,0) AS TRIGGER_INACTIVE, TRIM(RDB$TRIGGER_SOURCE) AS TRIGGER_SOURCE FROM RDB$TRIGGERS WHERE RDB$RELATION_NAME='"+safeRelation+"' AND COALESCE(RDB$SYSTEM_FLAG,0)=0 ORDER BY RDB$TRIGGER_SEQUENCE,RDB$TRIGGER_NAME;";
        DataTable triggerRows=ReadDdlMetadata(triggerSql,executable,database,password);
        var columnNames=new List<string>();var columnDefinitions=new List<string>();var definitions=new List<string>();var comments=new List<string>();
        foreach(DataRow row in fieldRows.Rows){
            string field=DdlValue(row,"FIELD_NAME"),defaultSource=DdlValue(row,"COLUMN_DEFAULT");if(defaultSource.Length==0)defaultSource=DdlValue(row,"DOMAIN_DEFAULT");
            int type=0,subType=0,precision=0,scale=0,charLength=0,segmentLength=0,fieldLength=0,notNull=0;int.TryParse(DdlValue(row,"FIELD_TYPE"),out type);int.TryParse(DdlValue(row,"FIELD_SUB_TYPE"),out subType);int.TryParse(DdlValue(row,"FIELD_PRECISION"),out precision);int.TryParse(DdlValue(row,"FIELD_SCALE"),out scale);int.TryParse(DdlValue(row,"CHAR_LEN"),out charLength);int.TryParse(DdlValue(row,"SEGMENT_LENGTH"),out segmentLength);int.TryParse(DdlValue(row,"FIELD_LENGTH"),out fieldLength);int.TryParse(DdlValue(row,"NOT_NULL"),out notNull);
            string charset=DdlValue(row,"CHARSET_NAME"),computed=DdlValue(row,"COMPUTED_SOURCE");
            var definition=new StringBuilder();
            if(computed.Length>0)definition.Append("COMPUTED BY (").Append(computed).Append(")");
            else definition.Append(FirebirdMetadataType(type,subType,precision,scale,charLength,segmentLength));
            if(charset.Length>0&&!String.Equals(charset,"NONE",StringComparison.OrdinalIgnoreCase)&&((type==14)||(type==37)||(type==40)||(type==261&&subType==1)))definition.Append(" CHARACTER SET ").Append(SqlIdentifier(charset));
            if(computed.Length==0&&defaultSource.Length>0)definition.Append(" ").Append(defaultSource);
            if(computed.Length==0&&notNull!=0)definition.Append(" NOT NULL");
            columnNames.Add(SqlIdentifier(field));columnDefinitions.Add(definition.ToString());
            string description=DdlValue(row,"COLUMN_DESCRIPTION");if(description.Length>0)comments.Add("COMMENT ON COLUMN "+quotedRelation+"."+SqlIdentifier(field)+" IS '"+description.Replace("'","''")+"';");
        }
        definitions.AddRange(BuildKeyConstraintDdl(keyRows));definitions.AddRange(BuildForeignKeyDdl(foreignRows));
        foreach(DataRow row in checkRows.Rows){string name=DdlValue(row,"CONSTRAINT_NAME"),source=DdlValue(row,"CHECK_SOURCE");if(name.Length==0||source.Length==0)continue;Match match=Regex.Match(source,@"^\s*CHECK\s*\((?<expression>[\s\S]*)\)\s*;?\s*$",RegexOptions.IgnoreCase);if(match.Success)definitions.Add("CONSTRAINT "+SqlIdentifier(name)+" CHECK ("+match.Groups["expression"].Value.Trim()+")");else comments.Add("-- CHECK constraint "+name+": "+Regex.Replace(source,@"\s+"," ").Trim());}
        var ddl=new StringBuilder();ddl.Append("/* Table: ").Append(relation).Append(", Owner: ").Append(owner).AppendLine(" */").AppendLine();
        ddl.Append("CREATE TABLE ").Append(quotedRelation).AppendLine().AppendLine("(");
        int columnNameWidth=0;foreach(string columnName in columnNames)columnNameWidth=Math.Max(columnNameWidth,columnName.Length);
        for(int i=0;i<columnNames.Count;i++)definitions.Insert(i,"  "+columnNames[i].PadRight(columnNameWidth)+"  "+columnDefinitions[i]);
        for(int i=0;i<definitions.Count;i++)ddl.Append(definitions[i]).AppendLine(i<definitions.Count-1?",":"");
        ddl.AppendLine(");").AppendLine();
        if(tableDescription.Length>0)ddl.Append("COMMENT ON TABLE ").Append(quotedRelation).Append(" IS '").Append(tableDescription.Replace("'","''")).AppendLine("';");
        foreach(string comment in comments)ddl.AppendLine(comment);
        if(tableDescription.Length>0||comments.Count>0)ddl.AppendLine();
        var indexOrder=new List<string>();var indexFields=new Dictionary<string,List<string>>(StringComparer.OrdinalIgnoreCase);var indexExpressions=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);var indexUnique=new Dictionary<string,bool>(StringComparer.OrdinalIgnoreCase);var indexInactive=new Dictionary<string,bool>(StringComparer.OrdinalIgnoreCase);var indexDescending=new Dictionary<string,bool>(StringComparer.OrdinalIgnoreCase);
        foreach(DataRow row in indexRows.Rows){string name=DdlValue(row,"INDEX_NAME");if(name.Length==0)continue;if(!indexFields.ContainsKey(name)){indexOrder.Add(name);indexFields[name]=new List<string>();int flag=0;int.TryParse(DdlValue(row,"UNIQUE_FLAG"),out flag);indexUnique[name]=flag!=0;int.TryParse(DdlValue(row,"INACTIVE_FLAG"),out flag);indexInactive[name]=flag!=0;int.TryParse(DdlValue(row,"INDEX_TYPE"),out flag);indexDescending[name]=flag!=0;}string expression=DdlValue(row,"EXPRESSION_SOURCE");if(expression.Length>0)indexExpressions[name]=expression;string field=DdlValue(row,"FIELD_NAME");if(field.Length>0&&!indexFields[name].Contains(SqlIdentifier(field)))indexFields[name].Add(SqlIdentifier(field));}
        if(indexOrder.Count>0){ddl.Append("/* Index definitions for ").Append(relation).AppendLine(" */");foreach(string name in indexOrder){string columns;string expression;if(indexExpressions.TryGetValue(name,out expression)&&expression.Length>0)columns="("+expression+")";else if(indexFields[name].Count>0)columns="("+String.Join(", ",indexFields[name].ToArray())+")";else{ddl.AppendLine("-- Index "+name+" could not be reconstructed from the stored metadata.");continue;}ddl.Append("CREATE ");if(indexUnique[name])ddl.Append("UNIQUE ");if(indexDescending[name])ddl.Append("DESCENDING ");ddl.Append("INDEX ").Append(SqlIdentifier(name)).Append(" ON ").Append(quotedRelation).Append(" ").Append(columns);if(indexInactive[name])ddl.Append(" INACTIVE");ddl.AppendLine(";");}ddl.AppendLine();}
        if(triggerRows.Rows.Count>0){ddl.AppendLine("SET TERM ^ ;");foreach(DataRow row in triggerRows.Rows){string name=DdlValue(row,"TRIGGER_NAME"),source=DdlValue(row,"TRIGGER_SOURCE");int type=0,sequence=0,inactive=0;int.TryParse(DdlValue(row,"TRIGGER_TYPE"),out type);int.TryParse(DdlValue(row,"TRIGGER_SEQUENCE"),out sequence);int.TryParse(DdlValue(row,"TRIGGER_INACTIVE"),out inactive);string eventText=TriggerDdlEvent(type);if(eventText.Length==0){ddl.Append("-- Trigger ").Append(name).Append(" omitted: unsupported event type ").Append(type.ToString()).AppendLine(".");continue;}ddl.Append("CREATE TRIGGER ").Append(SqlIdentifier(name)).Append(" FOR ").Append(quotedRelation).Append(" ").Append(inactive==0?"ACTIVE":"INACTIVE").Append(" ").Append(eventText).Append(" POSITION ").Append(sequence.ToString()).AppendLine();ddl.AppendLine(source.Trim());ddl.AppendLine("^");}ddl.AppendLine("SET TERM ;^").AppendLine();}
        ddl.AppendLine("COMMIT WORK;");
        return ddl.ToString();
    }
    async void LoadResultMetadata(QueryResultState state) {
        if(state==null||state.MetadataText==null||state.MetadataHint==null)return;
        if(String.IsNullOrWhiteSpace(state.TableName)){state.MetadataText.Clear();state.MetadataHint.Text="Este resultado não corresponde diretamente a uma tabela.";return;}
        if(state.DisplayMetadataLoading)return;
        string executable=IsqlPath(),database=dbBox.Text.Trim(),password=passBox.Text;
        if(String.IsNullOrWhiteSpace(executable)){state.MetadataHint.Text="Não foi localizado o isql.exe.";return;}
        state.DisplayMetadataLoading=true;state.MetadataText.Clear();state.MetadataHint.Text="Gerando DDL de "+state.TableName+"...";
        try{string ddl=await Task.Run(delegate{return BuildTableDdl(state.TableName,executable,database,password);});if(IsDisposed)return;state.MetadataText.Text=ddl;state.MetadataHint.Text="DDL da tabela "+state.TableName+" — campos, restrições, índices e triggers.";}
        catch(Exception ex){if(!IsDisposed)state.MetadataHint.Text="Não foi possível gerar o DDL: "+ex.Message;}
        finally{state.DisplayMetadataLoading=false;}
    }
    async Task LoadDisplayFieldScales(QueryResultState state,string executable,string database,string password) {
        if(state==null||state.Grid==null)return;string relation=GetExportTableName(state.Sql);if(String.IsNullOrWhiteSpace(relation))return;Dictionary<string,FieldSchemaInfo> schema;
        string cacheKey=database+"\0"+relation;
        if(!displayFieldSchemaCache.TryGetValue(cacheKey,out schema)){
            string safeRelation=relation.Replace("'","''");string query="SELECT TRIM(RF.RDB$FIELD_NAME) AS FIELD_NAME, F.RDB$FIELD_TYPE AS FIELD_TYPE, F.RDB$FIELD_SCALE AS FIELD_SCALE, F.RDB$FIELD_SUB_TYPE AS FIELD_SUB_TYPE, TRIM(CS.RDB$CHARACTER_SET_NAME) AS CHARSET_NAME FROM RDB$RELATION_FIELDS RF JOIN RDB$FIELDS F ON F.RDB$FIELD_NAME=RF.RDB$FIELD_SOURCE LEFT JOIN RDB$CHARACTER_SETS CS ON CS.RDB$CHARACTER_SET_ID=F.RDB$CHARACTER_SET_ID WHERE RF.RDB$RELATION_NAME='"+safeRelation+"' ORDER BY RF.RDB$FIELD_POSITION;";
            Tuple<DataTable,string> metadata=await Task.Run(delegate{string diagnostic;DataTable data=RunSelectIsql(query,executable,database,password,out diagnostic);return Tuple.Create(data,diagnostic);});if(HasSqlError(metadata.Item2))return;schema=new Dictionary<string,FieldSchemaInfo>(StringComparer.OrdinalIgnoreCase);
            foreach(DataRow row in metadata.Item1.Rows){string name=Convert.ToString(row["FIELD_NAME"]).Trim();if(name.Length==0)continue;var info=new FieldSchemaInfo();int.TryParse(Convert.ToString(row["FIELD_TYPE"]),out info.Type);int.TryParse(Convert.ToString(row["FIELD_SCALE"]),out info.Scale);int.TryParse(Convert.ToString(row["FIELD_SUB_TYPE"]),out info.SubType);info.CharacterSet=Convert.ToString(row["CHARSET_NAME"]).Trim();schema[name]=info;}
            displayFieldSchemaCache[cacheKey]=schema;
        }
        foreach(DataGridViewColumn column in state.Grid.Columns){FieldSchemaInfo info;if(!schema.TryGetValue(column.Name,out info))continue;state.FieldTypes[column.Name]=info.Type;state.FieldSubTypes[column.Name]=info.SubType;state.FieldCharacterSets[column.Name]=info.CharacterSet;if(IsNumericFieldType(info.Type)&&(info.Scale<0||info.Type==10||info.Type==11||info.Type==25||info.Type==26||info.Type==27))state.FieldScales[column.Name]=info.Scale;}
        AddBlobViewButtons(state);state.Grid.Refresh();
    }
    void AddBlobViewButtons(QueryResultState state) {
        if(state==null||state.Grid==null)return;var fields=new List<DataGridViewColumn>();foreach(DataGridViewColumn c in state.Grid.Columns){int type;if(state.FieldTypes.TryGetValue(c.Name,out type)&&type==261&&!c.Name.StartsWith("CS_INTERNAL_",StringComparison.OrdinalIgnoreCase)&&!c.Name.StartsWith("CS_BLOB_OPEN_",StringComparison.OrdinalIgnoreCase))fields.Add(c);}
        foreach(DataGridViewColumn field in fields){string buttonName="CS_BLOB_OPEN_"+field.Name;if(state.Grid.Columns.Contains(buttonName))continue;var button=new DataGridViewButtonColumn{Name=buttonName,HeaderText="",Width=52,MinimumWidth=52,ReadOnly=true,Resizable=DataGridViewTriState.False,SortMode=DataGridViewColumnSortMode.NotSortable,Text="Ver",UseColumnTextForButtonValue=true,Tag=field.Name,FlatStyle=FlatStyle.Standard};button.DefaultCellStyle.Alignment=DataGridViewContentAlignment.MiddleCenter;state.Grid.Columns.Insert(field.Index+1,button);}
    }
    bool TryDecodeReadableBlob(byte[] bytes,out string text) {
        text="";if(bytes==null||bytes.Length==0)return true;Encoding[] candidates=new Encoding[]{new UTF8Encoding(false,true),Encoding.GetEncoding(1252)};
        foreach(Encoding encoding in candidates){try{string decoded=encoding.GetString(bytes);int readable=0,visible=0;foreach(char ch in decoded){if(!Char.IsControl(ch)||ch=='\r'||ch=='\n'||ch=='\t')readable++;if(!Char.IsWhiteSpace(ch))visible++;}if(visible>0&&readable>=decoded.Length*0.96){text=decoded;return true;}}catch(DecoderFallbackException){}}
        return false;
    }
    bool BlobHasSignature(byte[] bytes,params byte[] signature) {if(bytes==null||signature==null||bytes.Length<signature.Length)return false;for(int i=0;i<signature.Length;i++)if(bytes[i]!=signature[i])return false;return true;}
    void DescribeBlob(byte[] bytes,out string kind,out string extension,out bool image) {
        kind="Arquivo binário";extension="bin";image=false;if(bytes==null)return;
        if(BlobHasSignature(bytes,0x89,0x50,0x4E,0x47,0x0D,0x0A,0x1A,0x0A)){kind="Imagem PNG";extension="png";image=true;return;}
        if(BlobHasSignature(bytes,0xFF,0xD8,0xFF)){kind="Imagem JPEG";extension="jpg";image=true;return;}
        if(bytes.Length>=6&&(Encoding.ASCII.GetString(bytes,0,6)=="GIF87a"||Encoding.ASCII.GetString(bytes,0,6)=="GIF89a")){kind="Imagem GIF";extension="gif";image=true;return;}
        if(BlobHasSignature(bytes,0x42,0x4D)){kind="Imagem BMP";extension="bmp";image=true;return;}
        if(bytes.Length>=12&&Encoding.ASCII.GetString(bytes,0,4)=="RIFF"&&Encoding.ASCII.GetString(bytes,8,4)=="WEBP"){kind="Imagem WebP";extension="webp";return;}
        if(bytes.Length>=4&&Encoding.ASCII.GetString(bytes,0,4)=="%PDF"){kind="Documento PDF";extension="pdf";return;}
        if(bytes.Length>=4&&bytes[0]==0x50&&bytes[1]==0x4B){kind="Arquivo ZIP ou documento Office";extension="zip";return;}
        if(bytes.Length>=5&&Encoding.ASCII.GetString(bytes,0,5)=="{\\rtf"){kind="Documento RTF";extension="rtf";return;}
        if(bytes.Length>=12&&Encoding.ASCII.GetString(bytes,0,4)=="RIFF"&&Encoding.ASCII.GetString(bytes,8,4)=="WAVE"){kind="Áudio WAV";extension="wav";return;}
        if(bytes.Length>=3&&Encoding.ASCII.GetString(bytes,0,3)=="ID3"){kind="Áudio MP3";extension="mp3";return;}
        if(bytes.Length>=2&&bytes[0]==0xFF&&(bytes[1]&0xE0)==0xE0){kind="Áudio MP3";extension="mp3";}
    }
    string FormatBlobSize(int bytes) {if(bytes<1024)return bytes.ToString("N0")+" bytes";if(bytes<1024*1024)return (bytes/1024.0).ToString("N1")+" KB";return (bytes/(1024.0*1024.0)).ToString("N1")+" MB";}
    async void ShowBlobContent(QueryResultState state,int rowIndex,string field) {
        if(state==null||rowIndex<0||rowIndex>=state.Grid.Rows.Count||String.IsNullOrWhiteSpace(field))return;object raw=state.Grid.Rows[rowIndex].Cells[field].Value;if(raw==null||raw==DBNull.Value||String.Equals(Convert.ToString(raw).Trim(),"<null>",StringComparison.OrdinalIgnoreCase)){MessageBox.Show(this,"Este campo BLOB está vazio (NULL) neste registro.","BLOB sem conteúdo",MessageBoxButtons.OK,MessageBoxIcon.Information);return;}string id=Convert.ToString(raw).Trim();if(!Regex.IsMatch(id,@"^[0-9A-Fa-f]+:[0-9A-Fa-f]+$")){MessageBox.Show(this,"Não consegui identificar o BLOB desta célula. Atualize a consulta e tente novamente.","BLOB indisponível",MessageBoxButtons.OK,MessageBoxIcon.Warning);return;}string exe=IsqlPath();if(String.IsNullOrWhiteSpace(exe))return;string database=dbBox.Text,password=passBox.Text;Cursor previous=Cursor;Cursor=Cursors.WaitCursor;status.Text="Carregando o conteúdo completo do campo "+field+"...";status.ForeColor=Color.DarkOrange;
        try{Dictionary<string,byte[]> values=await Task.Run(delegate{return DumpBlobValues(new string[]{id},exe,database,password);});byte[] bytes=values[id];int subtype=0;state.FieldSubTypes.TryGetValue(field,out subtype);bool isText=subtype==1;string content="",kind="",extension="bin";bool isImage=false;Image previewImage=null;
            if(isText){try{content=GetBlobEncoding(state,field).GetString(bytes);}catch{content=Encoding.Default.GetString(bytes);}kind="Texto";extension="txt";}
            else{DescribeBlob(bytes,out kind,out extension,out isImage);string decoded="";if(isImage){content="Prévia da imagem. Use ‘Salvar conteúdo...’ para abrir ou compartilhar o arquivo.";try{using(var stream=new MemoryStream(bytes))using(var source=Image.FromStream(stream))previewImage=new Bitmap(source);}catch{isImage=false;content="O conteúdo foi identificado como "+kind+", mas não foi possível gerar a prévia. Salve o arquivo para abri-lo.";}}
                if(!isImage&&!TryDecodeReadableBlob(bytes,out decoded)){content=kind+" sem prévia disponível. Salve o conteúdo para abrir no aplicativo adequado.";}
                else if(!isImage){content=decoded;kind="Texto detectado automaticamente";extension="txt";isText=true;}
            }
            string description="Tipo: "+kind+" | Tamanho: "+FormatBlobSize(bytes.Length)+" ("+bytes.Length.ToString("N0")+" bytes)";if(!isText&&!isImage)description+=" | Salve para abrir no aplicativo adequado.";
            using(var viewer=new BlobViewerForm(state.TableName+"."+field,description,content,bytes,isText,extension,previewImage))viewer.ShowDialog(this);status.Text="Conteúdo do campo "+field+" exibido.";status.ForeColor=Color.DarkGreen;}
        catch(Exception ex){status.Text="Não foi possível ler o campo BLOB.";status.ForeColor=Color.DarkRed;MessageBox.Show(this,"Não foi possível abrir o conteúdo do BLOB.\r\n\r\n"+ex.Message,"Falha ao abrir BLOB",MessageBoxButtons.OK,MessageBoxIcon.Warning);}finally{Cursor=previous;}
    }
    void LoadEditMetadata(QueryResultState state) {
        state.MetadataLoaded=true;state.PrimaryKey.Clear();state.ReadOnlyColumns.Clear();state.CanEdit=false;state.UseOriginalValuesAsIdentity=false;state.UseDbKeyIdentity=false;state.DbKeyColumn="";if(state.Table.Columns.Contains(DbKeyLocatorColumn)){state.DbKeyColumn=DbKeyLocatorColumn;state.UseDbKeyIdentity=true;state.ReadOnlyColumns.Add(DbKeyLocatorColumn);}state.TableName=GetSimpleTableName(state.Sql);if(state.TableName.Length==0||state.Table.Columns.Count==0)return;
        string relation=state.TableName.Replace("'","''");
        string fieldsSql="SELECT TRIM(RF.RDB$FIELD_NAME) AS FIELD_NAME, F.RDB$FIELD_TYPE AS FIELD_TYPE, F.RDB$FIELD_SUB_TYPE AS FIELD_SUB_TYPE, TRIM(CS.RDB$CHARACTER_SET_NAME) AS CHARSET_NAME FROM RDB$RELATION_FIELDS RF JOIN RDB$FIELDS F ON F.RDB$FIELD_NAME = RF.RDB$FIELD_SOURCE LEFT JOIN RDB$CHARACTER_SETS CS ON CS.RDB$CHARACTER_SET_ID=F.RDB$CHARACTER_SET_ID WHERE RF.RDB$RELATION_NAME = '"+relation+"' ORDER BY RF.RDB$FIELD_POSITION;";
        string fieldOutput=RunIsql(fieldsSql);
        if(!HasSqlError(fieldOutput))foreach(var row in ParseListRows(fieldOutput)){if(!row.ContainsKey("FIELD_NAME"))continue;string name=row["FIELD_NAME"].Trim();int type=0,subType=0;int.TryParse(row.ContainsKey("FIELD_TYPE")?row["FIELD_TYPE"]:"0",out type);int.TryParse(row.ContainsKey("FIELD_SUB_TYPE")?row["FIELD_SUB_TYPE"]:"0",out subType);state.FieldTypes[name]=type;state.FieldSubTypes[name]=subType;state.FieldCharacterSets[name]=row.ContainsKey("CHARSET_NAME")?row["CHARSET_NAME"].Trim():"";if(type==261)state.ReadOnlyColumns.Add(name);}
        string keySql="SELECT TRIM(S.RDB$FIELD_NAME) AS FIELD_NAME FROM RDB$RELATION_CONSTRAINTS C JOIN RDB$INDEX_SEGMENTS S ON S.RDB$INDEX_NAME = C.RDB$INDEX_NAME WHERE C.RDB$RELATION_NAME = '"+relation+"' AND C.RDB$CONSTRAINT_TYPE = 'PRIMARY KEY' ORDER BY S.RDB$FIELD_POSITION;";
        string keyOutput=RunIsql(keySql);var primary=new List<string>();if(!HasSqlError(keyOutput))foreach(var row in ParseListRows(keyOutput))if(row.ContainsKey("FIELD_NAME"))primary.Add(row["FIELD_NAME"].Trim());
        bool primaryAvailable=primary.Count>0;foreach(string key in primary)if(!state.Table.Columns.Contains(key)){primaryAvailable=false;break;}if(primaryAvailable)state.PrimaryKey.AddRange(primary);
        if(state.PrimaryKey.Count==0){
            string uniqueSql="SELECT TRIM(I.RDB$INDEX_NAME) AS INDEX_NAME, TRIM(S.RDB$FIELD_NAME) AS FIELD_NAME FROM RDB$INDICES I JOIN RDB$INDEX_SEGMENTS S ON S.RDB$INDEX_NAME=I.RDB$INDEX_NAME WHERE I.RDB$RELATION_NAME='"+relation+"' AND I.RDB$UNIQUE_FLAG=1 ORDER BY I.RDB$INDEX_NAME,S.RDB$FIELD_POSITION;";
            string uniqueOutput=RunIsql(uniqueSql);var keysByIndex=new Dictionary<string,List<string>>(StringComparer.OrdinalIgnoreCase);var indexOrder=new List<string>();
            if(!HasSqlError(uniqueOutput))foreach(var row in ParseListRows(uniqueOutput)){if(!row.ContainsKey("INDEX_NAME")||!row.ContainsKey("FIELD_NAME"))continue;string indexName=row["INDEX_NAME"].Trim(),fieldName=row["FIELD_NAME"].Trim();if(indexName.Length==0||fieldName.Length==0)continue;if(!keysByIndex.ContainsKey(indexName)){keysByIndex[indexName]=new List<string>();indexOrder.Add(indexName);}keysByIndex[indexName].Add(fieldName);}
            foreach(string indexName in indexOrder){List<string> candidate=keysByIndex[indexName];bool available=candidate.Count>0;foreach(string key in candidate)if(!state.Table.Columns.Contains(key)){available=false;break;}if(available){state.PrimaryKey.AddRange(candidate);break;}}
        }
        if(state.PrimaryKey.Count==0)TryLoadPrimaryKeyFromTableDefinition(state);
        // Prefer the Firebird row locator for direct table results. It avoids
        // comparing values formatted by isql and prevents a stale/rounded key
        // value from making an otherwise valid UPDATE affect zero rows.
        if(AttachDbKeyColumn(state)){state.CanEdit=true;return;}
        state.UseDbKeyIdentity=false;state.DbKeyColumn="";
        if(state.PrimaryKey.Count==0){state.UseOriginalValuesAsIdentity=true;state.CanEdit=true;return;}state.CanEdit=true;
    }
    bool TryLoadPrimaryKeyFromTableDefinition(QueryResultState state) {
        if(state==null||String.IsNullOrWhiteSpace(state.TableName)||state.Table==null)return false;
        string definition=RunIsql("SHOW TABLE "+SqlIdentifier(state.TableName)+";");if(HasSqlError(definition))return false;
        Match match=Regex.Match(definition,@"\bPRIMARY\s+KEY\s*\((?<fields>[^)]*)\)",RegexOptions.IgnoreCase);if(!match.Success)return false;
        var fields=new List<string>();foreach(string item in match.Groups["fields"].Value.Split(',')){string field=item.Trim();if(field.Length>=2&&field[0]=='"'&&field[field.Length-1]=='"')field=field.Substring(1,field.Length-2).Replace("\"\"","\"");if(field.Length==0||!state.Table.Columns.Contains(field))return false;fields.Add(field);}
        if(fields.Count==0)return false;state.PrimaryKey.AddRange(fields);return true;
    }
    bool AttachDbKeyColumn(QueryResultState state) {
        if(state==null||String.IsNullOrWhiteSpace(state.TableName)||state.Table.Rows.Count==0)return false;
        if(state.Table.Columns.Contains(DbKeyLocatorColumn)){foreach(DataRow row in state.Table.Rows){string value=Convert.ToString(row[DbKeyLocatorColumn]).Trim();if(!Regex.IsMatch(value,@"^[0-9A-Fa-f]{16}$"))return false;}state.DbKeyColumn=DbKeyLocatorColumn;state.UseDbKeyIdentity=true;state.UseOriginalValuesAsIdentity=false;if(!state.ReadOnlyColumns.Contains(DbKeyLocatorColumn))state.ReadOnlyColumns.Add(DbKeyLocatorColumn);if(state.Grid.Columns.Contains(DbKeyLocatorColumn))state.Grid.Columns[DbKeyLocatorColumn].Visible=false;return true;}
        string column="CS_INTERNAL_DB_KEY";while(state.Table.Columns.Contains(column))column+="_";
        string keyedSql=Regex.Replace(state.Sql??"",@"^\s*SELECT\s+\*", "SELECT *, RDB$DB_KEY AS "+column,RegexOptions.IgnoreCase);if(String.Equals(keyedSql,state.Sql,StringComparison.Ordinal))return false;
        string raw=RunIsql(keyedSql);if(HasSqlError(raw))return false;DataTable keyed=BuildResultTable(raw);if(!keyed.Columns.Contains(column)||keyed.Rows.Count!=state.Table.Rows.Count)return false;
        foreach(DataColumn original in state.Table.Columns)if(!keyed.Columns.Contains(original.ColumnName))return false;
        for(int i=0;i<keyed.Rows.Count;i++){DataRow oldRow=state.Table.Rows[i],newRow=keyed.Rows[i];foreach(DataColumn original in state.Table.Columns){object oldValue=oldRow[original.ColumnName],newValue=newRow[original.ColumnName];bool oldNull=oldValue==null||oldValue==DBNull.Value,newNull=newValue==null||newValue==DBNull.Value;if(oldNull!=newNull||(!oldNull&&!String.Equals(Convert.ToString(oldValue),Convert.ToString(newValue),StringComparison.Ordinal)))return false;}string token=Convert.ToString(newRow[column]).Trim();if(!Regex.IsMatch(token,@"^[0-9A-Fa-f]{16}$"))return false;}
        state.Table=keyed;state.DbKeyColumn=column;state.UseDbKeyIdentity=true;state.UseOriginalValuesAsIdentity=false;state.ReadOnlyColumns.Add(column);state.Grid.DataSource=keyed;if(state.Grid.Columns.Contains(column))state.Grid.Columns[column].Visible=false;if(Object.ReferenceEquals(activeState,state))resultTable=keyed;return true;
    }
            void CloseCellTextSelection() {
        TextBox editor=cellTextSelection;DataGridView owner=cellTextSelectionGrid;cellTextSelection=null;cellTextSelectionGrid=null;if(editor!=null){if(owner!=null&&!owner.IsDisposed)owner.Controls.Remove(editor);editor.Dispose();}
    }
    void CloseInlineCellEditor(bool commit) {
        TextBox editor=inlineCellEditor;DataGridView owner=inlineCellEditorGrid;DataGridViewCell cell=inlineCellEditorCell;
        inlineCellEditor=null;inlineCellEditorGrid=null;inlineCellEditorCell=null;
        if(editor==null)return;
        if(commit&&cell!=null&&owner!=null&&!owner.IsDisposed&&!cell.ReadOnly){cell.Value=editor.Text;}
        if(owner!=null&&!owner.IsDisposed)owner.Controls.Remove(editor);editor.Dispose();
    }
    void BeginGridCellEdit(DataGridView owner,DataGridViewCell cell) {
        if(owner==null||cell==null||owner.IsDisposed||cell.RowIndex<0||cell.ColumnIndex<0)return;
        QueryResultState state=owner.Tag as QueryResultState;if(state==null||!state.Editing)return;
        string fieldName=cell.OwningColumn==null?"":cell.OwningColumn.Name;bool metadataReadOnly=state.ReadOnlyColumns.Exists(delegate(string x){return String.Equals(x,fieldName,StringComparison.OrdinalIgnoreCase);});
        if(metadataReadOnly){string field=cell.OwningColumn==null?fieldName:cell.OwningColumn.HeaderText;status.Text="O campo '"+field+"' é somente leitura.";status.ForeColor=Color.DarkOrange;return;}
        owner.ReadOnly=false;owner.Columns[cell.ColumnIndex].ReadOnly=false;owner.Rows[cell.RowIndex].ReadOnly=false;cell.ReadOnly=false;
        owner.CurrentCell=cell;owner.Focus();if(!owner.BeginEdit(true)){status.Text="Não consegui abrir esta célula para edição. Tente clicar duas vezes nela.";status.ForeColor=Color.DarkOrange;}else{status.Text="Digite o novo valor e pressione Enter. Para gravar no banco, clique em Salvar.";status.ForeColor=Color.DarkOrange;}
    }    void BeginInlineCellEdit(DataGridView owner,DataGridViewCell cell) {
        if(owner==null||cell==null||cell.RowIndex<0||cell.ColumnIndex<0)return;
        QueryResultState state=owner.Tag as QueryResultState;
        if(owner.ReadOnly&&state!=null&&state.Editing)owner.ReadOnly=false;
        if(cell.ReadOnly&&state!=null&&state.Editing&&cell.ColumnIndex<owner.Columns.Count){string columnName=owner.Columns[cell.ColumnIndex].Name;bool metadataReadOnly=state.ReadOnlyColumns.Exists(delegate(string x){return String.Equals(x,columnName,StringComparison.OrdinalIgnoreCase);});if(!metadataReadOnly)owner.Columns[cell.ColumnIndex].ReadOnly=false;}
        if(owner.ReadOnly||cell.ReadOnly){string field=cell.OwningColumn==null?"":cell.OwningColumn.HeaderText;status.Text=String.IsNullOrEmpty(field)?"Esta célula não pode ser editada.":"O campo '"+field+"' é somente leitura.";status.ForeColor=Color.DarkOrange;return;}
        if(inlineCellEditor!=null&&Object.ReferenceEquals(inlineCellEditorCell,cell)){inlineCellEditor.Focus();inlineCellEditor.SelectAll();return;}
        CloseInlineCellEditor(true);CloseCellTextSelection();owner.CurrentCell=cell;
        Rectangle bounds=owner.GetCellDisplayRectangle(cell.ColumnIndex,cell.RowIndex,true);if(bounds.Width<8||bounds.Height<8){status.Text="Esta célula está fora da área visível. Role a grade até ela e tente novamente.";status.ForeColor=Color.DarkOrange;return;}
        DataGridViewCellStyle style=cell.InheritedStyle;object value=cell.Value;string text=value==null||value==DBNull.Value?"":Convert.ToString(value);
        var editor=new TextBox{BorderStyle=BorderStyle.FixedSingle,Multiline=false,ReadOnly=false,ShortcutsEnabled=true,Font=style.Font??owner.Font,BackColor=Color.FromArgb(239,241,243),ForeColor=style.ForeColor,Text=text,Bounds=new Rectangle(bounds.X+1,bounds.Y+1,Math.Max(1,bounds.Width-2),Math.Max(1,bounds.Height-2))};
        inlineCellEditor=editor;inlineCellEditorGrid=owner;inlineCellEditorCell=cell;
        editor.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Enter){CloseInlineCellEditor(true);owner.Focus();e.Handled=true;e.SuppressKeyPress=true;}else if(e.KeyCode==Keys.Escape){CloseInlineCellEditor(false);owner.Focus();e.Handled=true;e.SuppressKeyPress=true;}else if(e.KeyCode==Keys.Tab){CloseInlineCellEditor(true);owner.Focus();e.Handled=true;e.SuppressKeyPress=true;}};
        editor.LostFocus+=(s,e)=>{if(!IsDisposed&&IsHandleCreated)BeginInvoke((Action)delegate{if(Object.ReferenceEquals(inlineCellEditor,editor)&&!editor.Focused)CloseInlineCellEditor(true);});};
        owner.Controls.Add(editor);editor.BringToFront();editor.Focus();editor.SelectAll();status.Text="Digite o novo valor e pressione Enter. Para gravar no banco, clique em Salvar.";status.ForeColor=Color.DarkOrange;
    }
    void ShowCellTextSelection(DataGridView source) {
        if(source==null||source.CurrentCell==null)return;CloseCellTextSelection();DataGridViewCell cell=source.CurrentCell;Rectangle bounds=source.GetCellDisplayRectangle(cell.ColumnIndex,cell.RowIndex,true);if(bounds.Width<4||bounds.Height<4)return;object value=cell.Value;string text=value==null||value==DBNull.Value?"":Convert.ToString(value);DataGridViewCellStyle style=cell.InheritedStyle;
        var editor=new TextBox{BorderStyle=BorderStyle.None,Multiline=false,ReadOnly=true,ShortcutsEnabled=true,ScrollBars=ScrollBars.None,Font=style.Font??source.Font,BackColor=style.BackColor,ForeColor=style.ForeColor,Text=text,TextAlign=style.Alignment==DataGridViewContentAlignment.MiddleRight||style.Alignment==DataGridViewContentAlignment.TopRight||style.Alignment==DataGridViewContentAlignment.BottomRight?HorizontalAlignment.Right:(style.Alignment==DataGridViewContentAlignment.MiddleCenter||style.Alignment==DataGridViewContentAlignment.TopCenter||style.Alignment==DataGridViewContentAlignment.BottomCenter?HorizontalAlignment.Center:HorizontalAlignment.Left),Bounds=new Rectangle(bounds.X+2,bounds.Y+2,Math.Max(1,bounds.Width-4),Math.Max(1,bounds.Height-4))};cellTextSelection=editor;cellTextSelectionGrid=source;editor.KeyDown+=(s,e)=>{if(e.Control&&e.KeyCode==Keys.C){if(!ClipboardCopyHelper.TrySetText(editor.SelectedText))ReportClipboardFailure();e.Handled=true;e.SuppressKeyPress=true;}else if(e.KeyCode==Keys.Escape){CloseCellTextSelection();e.Handled=true;e.SuppressKeyPress=true;}};editor.LostFocus+=(s,e)=>{if(!IsDisposed&&IsHandleCreated)BeginInvoke((Action)delegate{if(Object.ReferenceEquals(cellTextSelection,editor)&&!editor.Focused)CloseCellTextSelection();});};source.Controls.Add(editor);editor.BringToFront();editor.Focus();editor.SelectAll();
    }
    void ReportClipboardFailure() { status.Text="O Windows está usando a área de transferência. Tente Ctrl+C novamente.";status.ForeColor=Color.DarkGoldenrod; }
    void ShowColumnHeaderTextSelection(DataGridView source,int columnIndex) {
        if(source==null||source.IsDisposed||columnIndex<0||columnIndex>=source.Columns.Count)return;CloseCellTextSelection();Rectangle bounds=source.GetCellDisplayRectangle(columnIndex,-1,true);if(bounds.Width<8||bounds.Height<8)return;DataGridViewCellStyle style=source.ColumnHeadersDefaultCellStyle;string text=source.Columns[columnIndex].HeaderText;
        var editor=new SelectionCopyTextBox{BorderStyle=BorderStyle.None,Multiline=false,ReadOnly=true,ShortcutsEnabled=true,ScrollBars=ScrollBars.None,Font=style.Font??source.Font,BackColor=style.BackColor.IsEmpty?SystemColors.Control:style.BackColor,ForeColor=style.ForeColor.IsEmpty?SystemColors.ControlText:style.ForeColor,Text=text,TextAlign=HorizontalAlignment.Left,Bounds=new Rectangle(bounds.X+3,bounds.Y+2,Math.Max(1,bounds.Width-6),Math.Max(1,bounds.Height-4))};cellTextSelection=editor;cellTextSelectionGrid=source;editor.CopyFailed+=(s,e)=>ReportClipboardFailure();editor.KeyDown+=(s,e)=>{if(e.Control&&e.KeyCode==Keys.C){if(!ClipboardCopyHelper.TrySetText(editor.SelectedText))ReportClipboardFailure();e.Handled=true;e.SuppressKeyPress=true;}else if(e.KeyCode==Keys.Escape){CloseCellTextSelection();e.Handled=true;e.SuppressKeyPress=true;}};editor.LostFocus+=(s,e)=>{if(!IsDisposed&&IsHandleCreated)BeginInvoke((Action)delegate{if(Object.ReferenceEquals(cellTextSelection,editor)&&!editor.Focused)CloseCellTextSelection();});};source.Controls.Add(editor);editor.BringToFront();editor.Focus();editor.SelectAll();status.Text="Nome do campo selecionado. Pressione Ctrl+C para copiar ou Esc para fechar.";status.ForeColor=Color.DarkGreen;
    }
    void FitGridColumnHeader(DataGridView grid,DataGridViewColumn column) { if(grid==null||column==null||!column.Visible||column.Name.StartsWith("CS_INTERNAL_",StringComparison.OrdinalIgnoreCase)||column.Name.StartsWith("CS_BLOB_OPEN_",StringComparison.OrdinalIgnoreCase))return;string header=String.IsNullOrEmpty(column.HeaderText)?column.Name:column.HeaderText;Font font=grid.ColumnHeadersDefaultCellStyle.Font??grid.Font;Size measured=TextRenderer.MeasureText(header,font);int width=Math.Min(190,Math.Max(96,measured.Width+24));column.MinimumWidth=Math.Max(column.MinimumWidth,72);column.Width=Math.Max(column.Width,width);column.ToolTipText=header; }
    void FitGridColumnHeaders(DataGridView grid) { if(grid==null||grid.IsDisposed)return;int visibleColumns=0;foreach(DataGridViewColumn column in grid.Columns){if(column.Name.StartsWith("CS_INTERNAL_",StringComparison.OrdinalIgnoreCase)){column.Visible=false;continue;}if(column.Visible&&!column.Name.StartsWith("CS_BLOB_OPEN_",StringComparison.OrdinalIgnoreCase))visibleColumns++;FitGridColumnHeader(grid,column);}if(visibleColumns>0&&visibleColumns<=12){grid.ColumnHeadersDefaultCellStyle.WrapMode=DataGridViewTriState.True;grid.ColumnHeadersHeightSizeMode=DataGridViewColumnHeadersHeightSizeMode.AutoSize;grid.AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill;} }
    DataGridView CreateGrid(DataTable table) { var result=new ResultDataGridView { Dock=DockStyle.Fill, DataSource=table, BackgroundColor=Color.FromArgb(226,229,232), GridColor=Color.FromArgb(201,206,211), CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal, DefaultCellStyle=new DataGridViewCellStyle{BackColor=Color.FromArgb(236,238,240),ForeColor=Color.FromArgb(35,41,48),SelectionBackColor=Color.FromArgb(198,222,245),SelectionForeColor=Color.FromArgb(25,35,45)}, AlternatingRowsDefaultCellStyle=new DataGridViewCellStyle{BackColor=Color.FromArgb(220,224,228),ForeColor=Color.FromArgb(35,41,48),SelectionBackColor=Color.FromArgb(198,222,245),SelectionForeColor=Color.FromArgb(25,35,45)}, ColumnHeadersDefaultCellStyle=new DataGridViewCellStyle{BackColor=Color.FromArgb(207,211,215),ForeColor=Color.FromArgb(35,41,48),SelectionBackColor=Color.FromArgb(198,222,245),SelectionForeColor=Color.FromArgb(25,35,45)}, EnableHeadersVisualStyles=false, ReadOnly=true, AllowUserToAddRows=false, AllowUserToDeleteRows=false, AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.None, AutoSizeRowsMode=DataGridViewAutoSizeRowsMode.None, RowHeadersVisible=false, ColumnHeadersHeightSizeMode=DataGridViewColumnHeadersHeightSizeMode.DisableResizing, SelectionMode=DataGridViewSelectionMode.CellSelect, EditMode=DataGridViewEditMode.EditOnKeystrokeOrF2, MultiSelect=true, ClipboardCopyMode=DataGridViewClipboardCopyMode.EnableWithoutHeaderText };result.CopyFailed+=(s,e)=>ReportClipboardFailure();result.PasteFailed+=(s,e)=>{status.Text="Não foi possível colar. Verifique se a área de transferência contém texto e tente novamente.";status.ForeColor=Color.DarkOrange;};result.PasteUnavailable+=(s,e)=>{status.Text="Ative Editar grade para colar em uma célula editável.";status.ForeColor=Color.DarkOrange;};result.CopySucceeded+=(s,e)=>{status.Text="Conteúdo copiado.";status.ForeColor=Color.DarkGreen;};result.NavigateHomeEnd=delegate(bool toEnd,bool wholeGrid){NavigateGridHomeEnd(result,toEnd,wholeGrid);};result.PreviewKeyDown+=delegate(object sender,PreviewKeyDownEventArgs e){if(e.KeyCode==Keys.Home||e.KeyCode==Keys.End)e.IsInputKey=true;};var rowSelectColumn=new DataGridViewCheckBoxColumn{Name="CS_SELECT_ROW",HeaderText="Selecionar",Width=72,MinimumWidth=72,Visible=false,ReadOnly=false,ThreeState=false,TrueValue=true,FalseValue=false,IndeterminateValue=false,ValueType=typeof(bool),DefaultCellStyle=new DataGridViewCellStyle{NullValue=false},SortMode=DataGridViewColumnSortMode.NotSortable,ToolTipText="Marque as linhas que deseja exportar ou usar nos scripts em lote."};result.Columns.Add(rowSelectColumn);result.NavigateHomeEnd=(toEnd,wholeGrid)=>NavigateGridHomeEnd(result,toEnd,wholeGrid); result.ColumnAdded+=(sender,e)=>{if(e.Column.Name.StartsWith("CS_INTERNAL_",StringComparison.OrdinalIgnoreCase))e.Column.Visible=false;else FitGridColumnHeader(result,e.Column);};result.DataBindingComplete+=(sender,e)=>FitGridColumnHeaders((DataGridView)sender); foreach(DataGridViewColumn column in result.Columns){if(column.Name.StartsWith("CS_INTERNAL_",StringComparison.OrdinalIgnoreCase)){column.Visible=false;continue;}FitGridColumnHeader(result,column);} result.CellFormatting+=(sender,e)=>{if(e.RowIndex<0||e.ColumnIndex<0)return;DataGridView g=(DataGridView)sender;QueryResultState state=g.Tag as QueryResultState;string aggregate;if(TryFormatAggregateDecimal(e.Value,state,out aggregate)){e.Value=aggregate;e.FormattingApplied=true;return;}if(state!=null){string field=g.Columns[e.ColumnIndex].Name;int type;if(state.FieldTypes.TryGetValue(field,out type)&&type==261){e.Value=e.Value==null||e.Value==DBNull.Value||String.Equals(Convert.ToString(e.Value).Trim(),"<null>",StringComparison.OrdinalIgnoreCase)?"<null>":"[BLOB]";e.FormattingApplied=true;e.CellStyle.ForeColor=Color.DarkSlateBlue;return;}int scale;if(state.FieldScales.TryGetValue(field,out scale)&&e.Value!=null&&e.Value!=DBNull.Value){try{string normalized=NormalizeSqlNumber(Convert.ToString(e.Value),field);decimal numeric;if(decimal.TryParse(normalized,System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out numeric)){e.Value=NumericDisplay.Format(numeric);e.FormattingApplied=true;}}catch{}}DataRowView savedView=g.Rows[e.RowIndex].DataBoundItem as DataRowView;HashSet<string> savedFields;if(savedView!=null&&state.SavedChangedCells.TryGetValue(savedView.Row,out savedFields)&&savedFields.Contains(field)){e.CellStyle.BackColor=Color.FromArgb(255,244,170);e.CellStyle.SelectionBackColor=Color.FromArgb(255,225,110);}else if(e.ColumnIndex==state.SearchHighlightColumn)e.CellStyle.BackColor=Color.FromArgb(255,247,218);}}; result.CellFormatting+=(sender,e)=>{if(e.RowIndex<0||e.ColumnIndex!=0)return;DataGridView g=(DataGridView)sender;object first=e.Value;bool blank=first==null||first==DBNull.Value||String.IsNullOrWhiteSpace(Convert.ToString(first))||String.Equals(Convert.ToString(first).Trim(),"<null>",StringComparison.OrdinalIgnoreCase);if(!blank)return;bool hasOtherData=false;foreach(DataGridViewColumn column in g.Columns){if(column.Index==0||!column.Visible)continue;object value=g.Rows[e.RowIndex].Cells[column.Index].Value;if(value==null||value==DBNull.Value)continue;string text=Convert.ToString(value);if(!String.IsNullOrWhiteSpace(text)&&!String.Equals(text.Trim(),"<null>",StringComparison.OrdinalIgnoreCase)){hasOtherData=true;break;}}DataGridViewCell marker=g.Rows[e.RowIndex].Cells[0];marker.ToolTipText="Este registro tem dados em outras colunas. Use a barra horizontal para visualizá-los.";if(hasOtherData){e.Value="…";e.FormattingApplied=true;e.CellStyle.ForeColor=Color.DarkGoldenrod;}};result.CellFormatting+=(sender,e)=>{if(e.RowIndex<0||e.ColumnIndex<0)return;DataGridView g=(DataGridView)sender;QueryResultState state=g.Tag as QueryResultState;if(state==null||!state.Duplicating||!state.Editing)return;DataGridViewRow row=g.Rows[e.RowIndex];DataRowView view=row.DataBoundItem as DataRowView;if(view==null||view.Row.RowState!=DataRowState.Added)return;DataGridViewColumn column=g.Columns[e.ColumnIndex];if(!column.Visible||String.Equals(column.Name,"CS_SELECT_ROW",StringComparison.OrdinalIgnoreCase)||column.Name.StartsWith("CS_INTERNAL_",StringComparison.OrdinalIgnoreCase)||column.Name.StartsWith("CS_BLOB_OPEN_",StringComparison.OrdinalIgnoreCase))return;object value=e.Value;bool empty=value==null||value==DBNull.Value||String.IsNullOrWhiteSpace(Convert.ToString(value))||String.Equals(Convert.ToString(value).Trim(),"<null>",StringComparison.OrdinalIgnoreCase);if(empty){e.CellStyle.BackColor=Color.FromArgb(255,248,190);e.CellStyle.SelectionBackColor=Color.FromArgb(255,231,130);e.CellStyle.ForeColor=Color.FromArgb(78,67,35);}};result.CellDoubleClick += delegate(object sender,DataGridViewCellEventArgs e) { var g=(DataGridView)sender; if(e.RowIndex<0||e.ColumnIndex<0)return;QueryResultState state=g.Tag as QueryResultState;DataGridViewCell cell=g.Rows[e.RowIndex].Cells[e.ColumnIndex];if(String.Equals(g.Columns[e.ColumnIndex].Name,"CS_SELECT_ROW",StringComparison.OrdinalIgnoreCase))return;if(state!=null&&state.Editing){g.BeginInvoke((Action)delegate{if(!g.IsDisposed&&state.Editing&&cell.DataGridView==g)BeginGridCellEdit(g,cell);});return;}g.CurrentCell=cell;ShowCellTextSelection(g); }; result.ColumnHeaderMouseDoubleClick+=(sender,e)=>ShowColumnHeaderTextSelection((DataGridView)sender,e.ColumnIndex);int contextColumn=-1;result.MouseDown+=(s,e)=>{if(e.Button==MouseButtons.Right){DataGridView.HitTestInfo hit=result.HitTest(e.X,e.Y);contextColumn=hit.Type==DataGridViewHitTestType.ColumnHeader?hit.ColumnIndex:-1;}QueryResultState state=result.Tag as QueryResultState;if(state!=null)ActivateResult(state);}; result.EditingControlShowing+=(sender,e)=>{var g=(DataGridView)sender;QueryResultState state=g.Tag as QueryResultState;TextBox editor=e.Control as TextBox;if(state!=null&&state.Editing&&editor!=null)editor.SelectAll();}; result.CellMouseDown+=(s,e)=>{if(e.Button==MouseButtons.Right&&e.RowIndex>=0&&e.ColumnIndex>=0)result.CurrentCell=result.Rows[e.RowIndex].Cells[e.ColumnIndex];};result.KeyDown+=delegate(object sender,KeyEventArgs e){if(cellTextSelection!=null&&cellTextSelection.Focused)return;if(e.Control&&e.KeyCode==Keys.C&&result.CurrentCell!=null&&result.CurrentCell.Value!=null){if(!ClipboardCopyHelper.TrySetText(Convert.ToString(result.CurrentCell.Value)))ReportClipboardFailure();e.Handled=true;e.SuppressKeyPress=true;}else GridKeyDown(sender,e);}; var menu=new ContextMenuStrip();var editGridItem=new ToolStripMenuItem("Editar grade");editGridItem.Click+=(s,e)=>{QueryResultState state=result.Tag as QueryResultState;if(state!=null){ActivateResult(state);StartEditing();}};menu.Items.Add(editGridItem);var saveGridItem=new ToolStripMenuItem("Salvar alterações");saveGridItem.Click+=(s,e)=>{QueryResultState state=result.Tag as QueryResultState;if(state!=null){ActivateResult(state);SaveEdits();}};menu.Items.Add(saveGridItem);var cancelGridItem=new ToolStripMenuItem("Cancelar edição");cancelGridItem.Click+=(s,e)=>{QueryResultState state=result.Tag as QueryResultState;if(state!=null){ActivateResult(state);CancelEdits();}};menu.Items.Add(cancelGridItem);var rowSelectionItem=new ToolStripMenuItem("Ativar seleção de linhas");rowSelectionItem.Click+=(s,e)=>ToggleRowSelection(result,rowSelectionItem);menu.Items.Add(rowSelectionItem);var columnVisibilityItem=new ToolStripMenuItem("Colunas visíveis...");columnVisibilityItem.Click+=(columnSender,columnArgs)=>ShowColumnVisibilityDialog(result);menu.Items.Add(columnVisibilityItem);var fitVisibleItem=new ToolStripMenuItem("Ajustar largura ao conteúdo visível");fitVisibleItem.Click+=(s,e)=>{result.AutoResizeColumns(DataGridViewAutoSizeColumnsMode.DisplayedCells);FitGridColumnHeaders(result);};menu.Items.Add(fitVisibleItem);var quickFilterItem=new ToolStripMenuItem("Filtro rápido (F11)");menu.Opening+=(s,e)=>{QueryResultState state=result.Tag as QueryResultState;editGridItem.Enabled=state!=null&&state.TableName.Length>0&&!state.Editing;saveGridItem.Enabled=state!=null&&state.Editing;cancelGridItem.Enabled=state!=null&&state.Editing;rowSelectionItem.Checked=result.Columns.Contains("CS_SELECT_ROW")&&result.Columns["CS_SELECT_ROW"].Visible;rowSelectionItem.Text=rowSelectionItem.Checked?"Ocultar seleção de linhas":"Ativar seleção de linhas";quickFilterItem.Text=state!=null&&state.QuickFilterBar!=null&&state.QuickFilterBar.Visible?"Recolher filtro rápido":"Abrir filtro rápido (F11)";};menu.Items.Add(new ToolStripSeparator());var copyCell=new ToolStripMenuItem("Copiar valor da célula");copyCell.Click+=(s,e)=>{if(result.CurrentCell!=null&&result.CurrentCell.Value!=null)Clipboard.SetText(Convert.ToString(result.CurrentCell.Value));};menu.Items.Add(copyCell);var copyField=new ToolStripMenuItem("Copiar nome do campo");copyField.Click+=(s,e)=>{int index=contextColumn>=0?contextColumn:(result.CurrentCell==null?-1:result.CurrentCell.ColumnIndex);if(index>=0&&index<result.Columns.Count){Clipboard.SetText(result.Columns[index].HeaderText);status.Text="Nome do campo copiado: "+result.Columns[index].HeaderText;status.ForeColor=Color.DarkGreen;}};menu.Items.Add(copyField);var selectField=new ToolStripMenuItem("Selecionar nome do campo");selectField.Click+=(s,e)=>{int index=contextColumn>=0?contextColumn:(result.CurrentCell==null? -1:result.CurrentCell.ColumnIndex);ShowColumnHeaderTextSelection(result,index);};menu.Items.Add(selectField);var selectCell=new ToolStripMenuItem("Selecionar conteúdo na célula");selectCell.Click+=(s,e)=>ShowCellTextSelection(result);menu.Items.Add(selectCell);var copy=new ToolStripMenuItem("Copiar registro");copy.Click+=(s,e)=>CopySelectedGridRow(result);menu.Items.Add(copy);var generateInsertMenu=new ToolStripMenuItem("Gerar INSERT");var insertCurrent=new ToolStripMenuItem("Deste registro");insertCurrent.Click+=(s,e)=>GenerateInsertForSelectedRow(result);generateInsertMenu.DropDownItems.Add(insertCurrent);var insertAll=new ToolStripMenuItem("De todos os registros...");insertAll.Click+=(s,e)=>GenerateBatchSql(result,true);generateInsertMenu.DropDownItems.Add(insertAll);var insertMarked=new ToolStripMenuItem("Das linhas marcadas...");insertMarked.Click+=(s,e)=>GenerateBatchSql(result,true,true);generateInsertMenu.DropDownItems.Add(insertMarked);menu.Items.Add(generateInsertMenu);var generateUpdateMenu=new ToolStripMenuItem("Gerar UPDATE");var updateCurrent=new ToolStripMenuItem("Deste registro");updateCurrent.Click+=(s,e)=>GenerateUpdateForSelectedRow(result);generateUpdateMenu.DropDownItems.Add(updateCurrent);var updateAll=new ToolStripMenuItem("De todos os registros...");updateAll.Click+=(s,e)=>GenerateBatchSql(result,false);generateUpdateMenu.DropDownItems.Add(updateAll);var updateMarked=new ToolStripMenuItem("Das linhas marcadas...");updateMarked.Click+=(s,e)=>GenerateBatchSql(result,false,true);generateUpdateMenu.DropDownItems.Add(updateMarked);menu.Items.Add(generateUpdateMenu);quickFilterItem.Click+=(s,e)=>ToggleQuickGridFilter(result.Tag as QueryResultState);menu.Items.Add(quickFilterItem);var filter=new ToolStripMenuItem("Filtro global...");filter.Click+=(s,e)=>ApplyGlobalFilter(result);menu.Items.Add(filter);var export=new ToolStripMenuItem("Exportar esta tabela");foreach(string format in new string[]{"csv","html","json","txt"}){string ext=format;var item=new ToolStripMenuItem(ext.ToUpperInvariant());item.Click+=(s,e)=>ExportGrid(result,ext);export.DropDownItems.Add(item);}menu.Items.Add(export);var exportMarked=new ToolStripMenuItem("Exportar linhas marcadas");foreach(string format in new string[]{"csv","html","json","txt"}){string ext=format;var item=new ToolStripMenuItem(ext.ToUpperInvariant());item.Click+=(s,e)=>ExportGrid(result,ext,true);exportMarked.DropDownItems.Add(item);}menu.Items.Add(exportMarked);var clearFilter=new ToolStripMenuItem("Remover filtro");clearFilter.Click+=(s,e)=>{QueryResultState state=result.Tag as QueryResultState;if(state!=null&&state.QuickFilterInput!=null)ClearAndHideQuickGridFilter(state);else if(result.DataSource is DataTable)((DataTable)result.DataSource).DefaultView.RowFilter="";};menu.Items.Add(clearFilter);result.CellContentClick+=(s,e)=>{if(e.RowIndex<0||e.ColumnIndex<0)return;DataGridViewColumn column=result.Columns[e.ColumnIndex];if(!column.Name.StartsWith("CS_BLOB_OPEN_",StringComparison.OrdinalIgnoreCase))return;QueryResultState state=result.Tag as QueryResultState;if(state==null)return;string field=Convert.ToString(column.Tag);ShowBlobContent(state,e.RowIndex,field);};result.DataError+=(sender,e)=>{DataGridView g=(DataGridView)sender;string columnName=e.ColumnIndex>=0&&e.ColumnIndex<g.Columns.Count?g.Columns[e.ColumnIndex].Name:"";e.ThrowException=false;if(String.Equals(columnName,"CS_SELECT_ROW",StringComparison.OrdinalIgnoreCase)){if(e.RowIndex>=0&&e.RowIndex<g.Rows.Count)g.Rows[e.RowIndex].Cells[e.ColumnIndex].Value=false;return;}string column=e.ColumnIndex>=0&&e.ColumnIndex<g.Columns.Count?g.Columns[e.ColumnIndex].HeaderText:"desconhecido";status.Text="Não foi possível exibir o valor da coluna "+column+". Detalhe: "+(e.Exception==null?"formato inválido":e.Exception.Message);status.ForeColor=Color.DarkRed;};result.CellFormatting+=(sender,e)=>{if(e.RowIndex<0||e.ColumnIndex<0)return;DataGridView grid=(DataGridView)sender;string whole;if(NumericDisplay.TryFormatWholeDecimal(grid.Rows[e.RowIndex].Cells[e.ColumnIndex].Value,out whole)){e.Value=whole;e.FormattingApplied=true;}};result.ContextMenuStrip=menu; return result; }
    string GetExportTableName(string sql) {
        string text=Regex.Replace(sql??"",@"--[^\r\n]*|/\*[\s\S]*?\*/"," ");Match match=Regex.Match(text,@"(?is)\bFROM\s+(?:""(?<quoted>(?:""""|[^""])*)""|(?<plain>[A-Za-z][A-Za-z0-9_$]*))");
        if(!match.Success)return "";if(match.Groups["quoted"].Success)return match.Groups["quoted"].Value;return match.Groups["plain"].Value.ToUpperInvariant();
    }
    Dictionary<string,byte[]> LoadBlobExportBytes(DataGridView target,List<DataGridViewColumn> columns,QueryResultState state,IEnumerable<DataGridViewRow> sourceRows=null) {
        var empty=new Dictionary<string,byte[]>(StringComparer.OrdinalIgnoreCase);if(state==null||state.FieldTypes.Count==0)return empty;var rows=sourceRows==null?GetAllResultRows(target):new List<DataGridViewRow>(sourceRows);List<string> ids=GetBlobIds(rows,columns,state);if(ids.Count==0)return empty;string exe=IsqlPath();if(String.IsNullOrWhiteSpace(exe))throw new InvalidOperationException("Não localizei o isql.exe para incluir o conteúdo dos campos BLOB. Verifique a instalação do Firebird e tente exportar novamente.");return DumpBlobValues(ids,exe,dbBox.Text,passBox.Text);
    }
    string ReadBlobExportText(byte[] bytes,QueryResultState state,string field) {
        int subtype=0;if(state!=null)state.FieldSubTypes.TryGetValue(field??"",out subtype);if(subtype==1){try{return GetBlobEncoding(state,field).GetString(bytes);}catch{return Encoding.Default.GetString(bytes);}}string decoded;if(TryDecodeReadableBlob(bytes,out decoded))return decoded;return null;
    }
    string BlobHtmlCell(object cellValue,DataGridViewColumn column,QueryResultState state,Dictionary<string,byte[]> blobs) {
        string id=cellValue==null||cellValue==DBNull.Value?"":Convert.ToString(cellValue).Trim();byte[] bytes;if(!Regex.IsMatch(id,@"^[0-9A-Fa-f]+:[0-9A-Fa-f]+$")||blobs==null||!blobs.TryGetValue(id,out bytes))return System.Net.WebUtility.HtmlEncode(cellValue==null||cellValue==DBNull.Value?"":Convert.ToString(cellValue));
        string text=ReadBlobExportText(bytes,state,column.Name);string size=FormatBlobSize(bytes.Length);if(text!=null){string label=Regex.IsMatch(text,@"^\s*(<\?xml\b|<[A-Za-z_])")?"Ver conteúdo XML / texto":"Ver conteúdo textual";return "<details class=\"blob-text\"><summary>"+label+" ("+System.Net.WebUtility.HtmlEncode(size)+")</summary><pre>"+System.Net.WebUtility.HtmlEncode(text)+"</pre></details>";}
        string kind,extension;bool image;DescribeBlob(bytes,out kind,out extension,out image);string safeKind=System.Net.WebUtility.HtmlEncode(kind);string safeSize=System.Net.WebUtility.HtmlEncode(size);string mime=extension=="png"?"image/png":extension=="jpg"?"image/jpeg":extension=="gif"?"image/gif":extension=="bmp"?"image/bmp":"";
        if(image&&mime.Length>0)return "<details class=\"blob-image\"><summary>Ver prévia: "+safeKind+" ("+safeSize+")</summary><img alt=\""+safeKind+"\" src=\"data:"+mime+";base64,"+Convert.ToBase64String(bytes)+"\"></details>";
        return "<span class=\"blob-binary\">"+safeKind+" · "+safeSize+" — conteúdo binário</span>";
    }
    bool IsUrlColumn(string name) {string field=(name??"").Trim();return String.Equals(field,"URL",StringComparison.OrdinalIgnoreCase)||field.EndsWith("_URL",StringComparison.OrdinalIgnoreCase)||field.EndsWith("URL",StringComparison.OrdinalIgnoreCase);}
    string CompactHtmlCell(string value,string columnName=null) {
        string text=value??"";bool url=IsUrlColumn(columnName)||Regex.IsMatch(text,@"^https?://",RegexOptions.IgnoreCase);int limit=32;if(text.Length<=limit)return "<div class=\"cell-value\" title=\""+System.Net.WebUtility.HtmlEncode(text)+"\">"+System.Net.WebUtility.HtmlEncode(text)+"</div>";
        string preview=System.Net.WebUtility.HtmlEncode(text.Substring(0,limit-1))+"…";return "<div class=\"cell-preview\"><span class=\"cell-preview-text\" title=\""+System.Net.WebUtility.HtmlEncode(text)+"\">"+preview+"</span><details class=\"long-value"+(url?" url-value":"")+"\"><summary>Ver</summary><div class=\"long-value-content\">"+System.Net.WebUtility.HtmlEncode(text)+"</div></details></div>";
    }
    string ApplyCompactExportStyles(string document) {
        string styles="<style>.table-wrap{overflow:auto;max-height:78vh}table{border-collapse:collapse;width:max-content;min-width:100%;table-layout:auto;font-size:13px}th,td{min-width:72px;max-width:260px;vertical-align:top;overflow-wrap:anywhere}.cell-value{display:block;max-width:260px;max-height:42px;overflow:hidden;white-space:nowrap;text-overflow:ellipsis}.cell-preview{display:flex;flex-wrap:wrap;align-items:flex-start;gap:5px;max-width:260px}.cell-preview-text{display:block;max-width:205px;overflow:hidden;white-space:nowrap;text-overflow:ellipsis}.long-value summary{cursor:pointer;white-space:nowrap;color:#175d8c;font-weight:600;border:1px solid #cbd5df;border-radius:3px;padding:1px 5px;background:#f5f7f9}.long-value[open]{flex-basis:100%}.long-value-content{white-space:pre-wrap;overflow-wrap:anywhere;width:min(520px,70vw);max-height:340px;overflow:auto;background:#f5f7f9;border:1px solid #d8e0e8;border-radius:4px;padding:8px;font:12px Consolas,monospace}</style>";string html=document??"";Match urlHeader=Regex.Match(html,@"<th[^>]*>\s*URL\s*</th>",RegexOptions.IgnoreCase);if(urlHeader.Success){int index=Regex.Matches(html.Substring(0,urlHeader.Index),@"<th\b",RegexOptions.IgnoreCase).Count+1;styles=styles.Replace("</style>","th:nth-child("+index.ToString()+"),td:nth-child("+index.ToString()+"){min-width:180px;max-width:260px}</style>");}
        return html.Replace("</head>",styles+"</head>");
    }
    void AskOpenExportedFile(string path) {
        GeneratedFileUX.AskOpenFolder(this,path,"Exportação concluída");
    }
    void ExportGrid(DataGridView target,string ext,bool selectedOnly=false) {
        if(target==null||target.Columns.Count==0){MessageBox.Show(this,"Esta tabela não tem colunas para exportar.","Nada para exportar",MessageBoxButtons.OK,MessageBoxIcon.Information);return;}
        QueryResultState state=target.Tag as QueryResultState;List<DataGridViewRow> exportRows=selectedOnly?GetMarkedRows(target):GetAllResultRows(target);if(selectedOnly&&exportRows.Count==0){MessageBox.Show(this,"Marque ao menos uma linha na coluna Selecionar antes de exportar.","Nenhuma linha marcada",MessageBoxButtons.OK,MessageBoxIcon.Information);return;}string sqlUsed=state==null?"":state.Sql;string sqlSingleLine=Regex.Replace(sqlUsed??"",@"\s+"," ").Trim();string tableName=state==null?"":state.TableName;if(String.IsNullOrWhiteSpace(tableName)&&state!=null)tableName=GetExportTableName(state.Sql);if(String.IsNullOrWhiteSpace(tableName))tableName="resultado";foreach(char c in Path.GetInvalidFileNameChars())tableName=tableName.Replace(c,'_');
        string filter=ext=="json"?"Arquivo JSON (*.json)|*.json":ext=="html"?"Página HTML (*.html)|*.html":ext=="txt"?"Arquivo de texto (*.txt)|*.txt":"Arquivo CSV (*.csv)|*.csv";
        string exportTimestamp=DateTime.Now.ToString("yyyyMMdd_HHmmss",System.Globalization.CultureInfo.InvariantCulture);using(var dialog=new SaveFileDialog{Title="Exportar tabela para "+ext.ToUpperInvariant(),Filter=filter,DefaultExt=ext,AddExtension=true,FileName=tableName+(selectedOnly?"_selecionados_":"_")+exportTimestamp+"."+ext}){
            if(dialog.ShowDialog(this)!=DialogResult.OK)return;
            try{
                string content;var visibleColumns=new List<DataGridViewColumn>();foreach(DataGridViewColumn column in target.Columns)if(column.Visible&&!column.Name.StartsWith("CS_BLOB_OPEN_",StringComparison.OrdinalIgnoreCase)&&!column.Name.StartsWith("CS_INTERNAL_",StringComparison.OrdinalIgnoreCase)&&!String.Equals(column.Name,"CS_SELECT_ROW",StringComparison.OrdinalIgnoreCase))visibleColumns.Add(column);Dictionary<string,byte[]> blobBytes=ext=="html"?LoadBlobExportBytes(target,visibleColumns,state,exportRows):new Dictionary<string,byte[]>(StringComparer.OrdinalIgnoreCase);
                if(ext=="txt"){
                    var text=new StringBuilder();text.Append("Tabela: ").AppendLine(tableName);text.Append("SQL utilizado: ").AppendLine(sqlSingleLine);text.AppendLine();
                    for(int c=0;c<visibleColumns.Count;c++){if(c>0)text.Append('\t');text.Append(TabTextValue(visibleColumns[c].HeaderText));}text.AppendLine();
                    foreach(DataGridViewRow row in exportRows){for(int c=0;c<visibleColumns.Count;c++){if(c>0)text.Append('\t');object value=row.Cells[visibleColumns[c].Index].Value;text.Append(TabTextValue(FormatExportValue(value,state,visibleColumns[c].Name)));}text.AppendLine();}content=text.ToString();
                }else if(ext=="csv"){
                    var csv=new StringBuilder();csv.Append(CsvValue("SQL utilizado")).Append(';').Append(CsvValue(sqlSingleLine)).AppendLine();for(int c=0;c<visibleColumns.Count;c++){if(c>0)csv.Append(';');csv.Append(CsvValue(visibleColumns[c].HeaderText));}csv.AppendLine();
                    foreach(DataGridViewRow row in exportRows){for(int c=0;c<visibleColumns.Count;c++){if(c>0)csv.Append(';');object value=row.Cells[visibleColumns[c].Index].Value;csv.Append(CsvValue(FormatExportValue(value,state,visibleColumns[c].Name)));}csv.AppendLine();}content=csv.ToString();
                }else if(ext=="json"){
                    var records=new List<Dictionary<string,string>>();foreach(DataGridViewRow row in exportRows){var record=new Dictionary<string,string>();foreach(DataGridViewColumn column in visibleColumns){object value=row.Cells[column.Index].Value;record[column.HeaderText]=value==null||value==DBNull.Value?null:FormatExportValue(value,state,column.Name);}records.Add(record);}var exportData=new Dictionary<string,object>();exportData["sql"]=sqlSingleLine;exportData["dados"]=records;content=new JavaScriptSerializer{MaxJsonLength=Int32.MaxValue}.Serialize(exportData);
                }else{
                    var html=new StringBuilder("<!doctype html><html lang=\"pt-BR\"><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width,initial-scale=1\"><title>Exportação da tabela</title><style>body{font:14px Segoe UI,Arial,sans-serif;color:#243447;margin:24px;background:#fff}h1{font-size:22px;margin-bottom:8px}p{color:#526273}table{border-collapse:collapse;width:100%;font-size:13px}th,td{border:1px solid #cbd5df;padding:6px 9px;text-align:left;vertical-align:top}th{background:#e8eef4;position:sticky;top:0}tr:nth-child(even){background:#f5f7f9}td{max-width:560px;overflow-wrap:anywhere}.blob-text summary,.blob-image summary{cursor:pointer;color:#175d8c;font-weight:600}.blob-text pre{white-space:pre-wrap;overflow-wrap:anywhere;max-height:480px;overflow:auto;background:#f5f7f9;border:1px solid #d8e0e8;border-radius:4px;padding:10px;font:12px Consolas,monospace}.blob-image img{display:block;max-width:680px;max-height:480px;object-fit:contain;margin:10px 0;background:#fff;border:1px solid #d8e0e8}.blob-binary{color:#536273;font-style:italic}code{white-space:normal;overflow-wrap:anywhere;background:#f4f6f8;padding:2px 4px}</style></head><body><h1>");html.Append(System.Net.WebUtility.HtmlEncode(tableName)).Append("</h1><p><strong>SQL:</strong> <code>").Append(System.Net.WebUtility.HtmlEncode(sqlSingleLine)).Append("</code></p><h2>Resultado</h2><table><thead><tr>");
                    foreach(DataGridViewColumn column in visibleColumns)html.Append("<th>").Append(System.Net.WebUtility.HtmlEncode(column.HeaderText)).Append("</th>");html.Append("</tr></thead><tbody>");foreach(DataGridViewRow row in exportRows){html.Append("<tr>");foreach(DataGridViewColumn column in visibleColumns){DataGridViewCell cell=row.Cells[column.Index];int type;if(state!=null&&state.FieldTypes.TryGetValue(column.Name,out type)&&type==261)html.Append("<td>").Append(BlobHtmlCell(cell.Value,column,state,blobBytes)).Append("</td>");else{string value=FormatExportValue(cell.Value,state,column.Name);html.Append("<td>").Append(CompactHtmlCell(value,column.Name)).Append("</td>");}}html.Append("</tr>");}content=html.Append("</tbody></table></body></html>").ToString();
                }
                if(ext=="html")content=ApplyCompactExportStyles(content);File.WriteAllText(dialog.FileName,content,new UTF8Encoding(true));status.Text="Tabela exportada para "+ext.ToUpperInvariant()+": "+dialog.FileName;status.ForeColor=Color.DarkGreen;AskOpenExportedFile(dialog.FileName);
            }catch(Exception ex){status.Text="Não foi possível exportar esta tabela.";status.ForeColor=Color.DarkRed;MessageBox.Show(this,status.Text+"\r\n\r\n"+ex.Message,"Falha na exportação",MessageBoxButtons.OK,MessageBoxIcon.Error);}
        }
    }
    void ClearResultPages() { foreach(QueryResultState oldState in queryStates)if(oldState.QuickFilterTimer!=null){oldState.QuickFilterTimer.Stop();oldState.QuickFilterTimer.Dispose();oldState.QuickFilterTimer=null;} if(stackedResults!=null){foreach(var oldState in queryStates)if(oldState.Grid!=null&&oldState.Grid.Parent!=null)oldState.Grid.Parent.Controls.Remove(oldState.Grid);stackedResults.Controls.Clear();stackedResults.Visible=false;}stackedResultsVisible=false;stackedHeightsInitialized=false;dataTabs.Visible=true;dataTabs.TabPages.Clear();queryStates.Clear();activeState=null;grid=null;resultTable=new DataTable();editMode=false;optionsButton.Enabled=false;optionsButton.Visible=false;batchExportButton.Enabled=false;batchExportButton.Visible=false;deleteButton.Enabled=false;deleteButton.Visible=false;editButton.Enabled=false;editButton.Visible=false;duplicateButton.Enabled=false;duplicateButton.Visible=false;saveButton.Enabled=false;saveButton.Visible=false;cancelButton.Enabled=false;cancelButton.Visible=false;primaryKey=new List<string>();readOnlyColumns=new List<string>();editableTable="";var waiting=new TabPage("Aguardando consulta");waiting.Controls.Add(new Label { Text="Execute uma consulta SELECT para ver os registros aqui.",Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleCenter,ForeColor=Color.DimGray });dataTabs.TabPages.Add(waiting); }
    void AddResultPage(string sql,string raw,int number) { AddResultPage(sql,BuildResultTable(raw),number); }
    string BuildGridFilterExpression(DataTable table,string search,string selectedColumn=null) {
        if(table==null||String.IsNullOrWhiteSpace(search))return "";
        string escaped=search.Replace("'","''").Replace("[","[[]").Replace("%","[%]").Replace("*","[*]");
        var terms=new List<string>();
        foreach(DataColumn column in table.Columns){
            if(column.ColumnName.StartsWith("CS_INTERNAL_",StringComparison.OrdinalIgnoreCase))continue;
            if(!String.IsNullOrWhiteSpace(selectedColumn)&&!String.Equals(column.ColumnName,selectedColumn,StringComparison.OrdinalIgnoreCase))continue;
            string identifier="["+column.ColumnName.Replace("]","]]")+"]";
            terms.Add("CONVERT("+identifier+", 'System.String') LIKE '%"+escaped+"%'");
        }
        return String.Join(" OR ",terms.ToArray());
    }
    void ToggleQuickGridFilter(QueryResultState state) {
        if(state==null||state.QuickFilterBar==null||state.QuickFilterLayout==null)return;
        if(state.QuickFilterBar.Visible){state.QuickFilterBar.Visible=false;state.QuickFilterLayout.RowStyles[0].Height=0;state.QuickFilterLayout.PerformLayout();if(!String.IsNullOrWhiteSpace(state.QuickFilterInput.Text))status.Text="Filtro ativo: "+state.QuickFilterCount.Text+". Pressione F11 para ajustá-lo ou limpe-o pelo botão direito.";return;}
        state.QuickFilterBar.Visible=true;state.QuickFilterLayout.RowStyles[0].Height=30;state.QuickFilterLayout.PerformLayout();state.QuickFilterInput.Focus();state.QuickFilterInput.SelectAll();
    }
    void ClearAndHideQuickGridFilter(QueryResultState state) {
        if(state==null)return;
        if(state.QuickFilterTimer!=null)state.QuickFilterTimer.Stop();
        if(state.QuickFilterColumnInput!=null&&state.QuickFilterColumnInput.SelectedIndex!=0)state.QuickFilterColumnInput.SelectedIndex=0;
        if(state.QuickFilterInput!=null)state.QuickFilterInput.Clear();
        ApplyQuickGridFilter(state,state.QuickFilterInput,state.QuickFilterCount);
        if(state.QuickFilterBar!=null)state.QuickFilterBar.Visible=false;
        if(state.QuickFilterLayout!=null){state.QuickFilterLayout.RowStyles[0].Height=0;state.QuickFilterLayout.PerformLayout();}
        status.Text="Filtro rápido removido.";status.ForeColor=Color.DimGray;
    }    void ApplyQuickGridFilter(QueryResultState state,TextBox input,Label countLabel) {
        if(state==null||state.Table==null||state.Grid==null||state.Grid.IsDisposed)return;
         string term=input==null?"":input.Text;
         state.QuickFilterColumn=state.QuickFilterColumnInput!=null&&state.QuickFilterColumnInput.SelectedIndex>0?Convert.ToString(state.QuickFilterColumnInput.SelectedItem):"";try{state.Table.DefaultView.RowFilter=BuildGridFilterExpression(state.Table,term,state.QuickFilterColumn);}
         catch(Exception ex){if(countLabel!=null)countLabel.Text="Filtro inválido: "+ex.Message;return;}
         state.QuickFilterText=term;
         int shown=state.Grid.Rows.Count,total=state.Table.Rows.Count;
        if(countLabel!=null)countLabel.Text=String.IsNullOrWhiteSpace(term)?Quantity(total,"registro","registros"):shown.ToString("N0")+" de "+total.ToString("N0")+" registros";
        state.Grid.Invalidate();
    }
    TabPage CreateResultMetadataPage(QueryResultState state,int number) {
        var page=new TabPage(number.ToString()+" - Metadados"){Tag=state};
        var layout=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=2,Padding=new Padding(8)};
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));
        state.MetadataHint=new Label{Text="Selecione para gerar o DDL de "+state.TableName+".",AutoSize=true,Padding=new Padding(2,2,2,8),ForeColor=Color.DimGray};
        state.MetadataText=new TextBox{Dock=DockStyle.Fill,Multiline=true,ReadOnly=true,AcceptsReturn=true,AcceptsTab=true,ShortcutsEnabled=true,ScrollBars=ScrollBars.Both,WordWrap=false,Font=new Font("Consolas",9),BackColor=Color.FromArgb(239,241,243),ForeColor=Color.FromArgb(35,41,48)};
        layout.Controls.Add(state.MetadataHint,0,0);layout.Controls.Add(state.MetadataText,0,1);page.Controls.Add(layout);state.MetadataPage=page;return page;
    }
    void EnsureStreamedColumns(DataTable table,List<Dictionary<string,string>> batch) { if(table==null||batch==null)return;foreach(Dictionary<string,string> values in batch)foreach(string key in values.Keys)if(!table.Columns.Contains(key))table.Columns.Add(key,typeof(string)); }
    void AddResultPage(string sql,DataTable table,int number,List<Dictionary<string,string>> initialBatch=null) {
        if(initialBatch!=null)EnsureStreamedColumns(table,initialBatch);
        if(dataTabs.TabPages.Count==1&&dataTabs.TabPages[0].Tag==null)dataTabs.TabPages.Clear();
        var state=new QueryResultState { Sql=sql,Table=table,Grid=CreateGrid(table) };state.TableName=GetSimpleTableName(sql);if(table.Columns.Contains(DbKeyLocatorColumn)){state.DbKeyColumn=DbKeyLocatorColumn;state.UseDbKeyIdentity=true;state.ReadOnlyColumns.Add(DbKeyLocatorColumn);if(state.Grid.Columns.Contains(DbKeyLocatorColumn))state.Grid.Columns[DbKeyLocatorColumn].Visible=false;}state.Grid.Tag=state;state.Grid.Enter+=delegate(object sender,EventArgs e){ActivateResult(state);};
        string name=state.TableName.Length>0?state.TableName:"Consulta "+number.ToString();var page=new TabPage(number.ToString()+" - "+name){Tag=state};var resultLayout=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=2,Margin=Padding.Empty,Padding=Padding.Empty};resultLayout.RowStyles.Add(new RowStyle(SizeType.Absolute,0));resultLayout.RowStyles.Add(new RowStyle(SizeType.Percent,100));var filterBar=new Panel{Dock=DockStyle.Fill,Visible=false,BackColor=Color.FromArgb(232,235,238),Padding=new Padding(8,2,8,2)};state.QuickFilterBar=filterBar;state.QuickFilterLayout=resultLayout;var filterControls=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=6,RowCount=1,Margin=Padding.Empty,Padding=Padding.Empty};filterControls.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));filterControls.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,170));filterControls.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));filterControls.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));filterControls.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,30));filterControls.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));filterControls.RowStyles.Add(new RowStyle(SizeType.Percent,100));var fieldLabel=new Label{Text="Campo:",AutoSize=true,Anchor=AnchorStyles.Left,Margin=new Padding(0,5,5,0),ForeColor=Color.FromArgb(55,65,75)};var filterColumn=new ComboBox{Dock=DockStyle.Fill,DropDownStyle=ComboBoxStyle.DropDownList,Margin=new Padding(0,1,10,1)};filterColumn.Items.Add("Todos os campos");foreach(DataColumn column in table.Columns)if(!column.ColumnName.StartsWith("CS_INTERNAL_",StringComparison.OrdinalIgnoreCase))filterColumn.Items.Add(column.ColumnName);filterColumn.SelectedIndex=0;state.QuickFilterColumnInput=filterColumn;var searchLabel=new Label{Text="Pesquisar:",AutoSize=true,Anchor=AnchorStyles.Left,Margin=new Padding(0,5,5,0),ForeColor=Color.FromArgb(55,65,75)};var filterInput=new TextBox{Dock=DockStyle.Fill,Margin=new Padding(0,2,6,2)};var clearFilterButton=new Button{Text="×",Dock=DockStyle.Fill,Margin=new Padding(0,1,6,1)};clearFilterButton.AccessibleName="Limpar e fechar filtro";clearFilterButton.FlatStyle=FlatStyle.Flat;var filterCount=new Label{Text=Quantity(table.Rows.Count,"registro","registros"),AutoSize=true,Anchor=AnchorStyles.Left,Margin=new Padding(0,5,2,0),ForeColor=Color.DimGray};state.QuickFilterInput=filterInput;state.QuickFilterCount=filterCount;state.QuickFilterTimer=new System.Windows.Forms.Timer{Interval=250};state.QuickFilterTimer.Tick+=(sender,e)=>{state.QuickFilterTimer.Stop();ApplyQuickGridFilter(state,filterInput,filterCount);};filterInput.TextChanged+=(sender,e)=>{state.QuickFilterTimer.Stop();filterCount.Text="Filtrando…";state.QuickFilterTimer.Start();};filterColumn.SelectedIndexChanged+=(sender,e)=>{state.QuickFilterTimer.Stop();ApplyQuickGridFilter(state,filterInput,filterCount);};tips.SetToolTip(clearFilterButton,"Limpar o filtro e fechar a barra.");clearFilterButton.Click+=(sender,e)=>ClearAndHideQuickGridFilter(state);filterInput.KeyDown+=(sender,e)=>{if(e.KeyCode==Keys.Escape){ClearAndHideQuickGridFilter(state);e.Handled=true;e.SuppressKeyPress=true;}else if(e.KeyCode==Keys.Enter){state.QuickFilterTimer.Stop();ApplyQuickGridFilter(state,filterInput,filterCount);e.Handled=true;e.SuppressKeyPress=true;}};state.Grid.CellFormatting+=(sender,e)=>{if(String.IsNullOrEmpty(state.QuickFilterText)||e.RowIndex<0||e.ColumnIndex<0)return;object value=state.Grid.Rows[e.RowIndex].Cells[e.ColumnIndex].Value;string field=state.Grid.Columns[e.ColumnIndex].Name;if((String.IsNullOrWhiteSpace(state.QuickFilterColumn)||String.Equals(field,state.QuickFilterColumn,StringComparison.OrdinalIgnoreCase))&&value!=null&&value!=DBNull.Value&&Convert.ToString(value).IndexOf(state.QuickFilterText,StringComparison.CurrentCultureIgnoreCase)>=0)e.CellStyle.BackColor=Color.FromArgb(255,247,218);};filterControls.Controls.Add(fieldLabel,0,0);filterControls.Controls.Add(filterColumn,1,0);filterControls.Controls.Add(searchLabel,2,0);filterControls.Controls.Add(filterInput,3,0);filterControls.Controls.Add(clearFilterButton,4,0);filterControls.Controls.Add(filterCount,5,0);filterBar.Controls.Add(filterControls);resultLayout.Controls.Add(filterBar,0,0);resultLayout.Controls.Add(state.Grid,0,1);tips.SetToolTip(filterColumn,"Escolha Todos os campos para pesquisar qualquer célula ou selecione um campo para limitar a pesquisa a essa coluna.");tips.SetToolTip(filterInput,"Digite o valor a localizar. Enter aplica imediatamente; Esc limpa e fecha. F11 abre ou recolhe esta barra.");page.Controls.Add(resultLayout);TabPage metadataPage=CreateResultMetadataPage(state,number);dataTabs.TabPages.Add(page);dataTabs.TabPages.Add(metadataPage);queryStates.Add(state);dataTabs.SelectedTab=page;
    }
    void ActivateSelectedResult() { if(dataTabs==null||dataTabs.SelectedTab==null)return;ActivateResult(dataTabs.SelectedTab.Tag as QueryResultState); }
    bool switchingResultForEditing=false;
    void ActivateResult(QueryResultState state) {
        if(state==null)return;
        bool continueEditing=false;
        if(activeState!=null&&activeState.Editing&&!Object.ReferenceEquals(activeState,state)){
            QueryResultState previous=activeState;continueEditing=true;CloseInlineCellEditor(true);previous.Grid.EndEdit();
            if(previous.Table.GetChanges()!=null){DialogResult answer=MessageBox.Show(this,"Há alterações ainda não salvas em "+(previous.TableName.Length>0?previous.TableName:"este resultado")+".\r\n\r\nSim — salvar e abrir o outro resultado\r\nNão — descartar e abrir o outro resultado\r\nCancelar — continuar editando","Alterações pendentes",MessageBoxButtons.YesNoCancel,MessageBoxIcon.Warning);
                if(answer==DialogResult.Yes){SaveEdits();if(previous.Editing||previous.Table.GetChanges()!=null){previous.Grid.Focus();return;}}
                else if(answer==DialogResult.No)CancelEdits();else{previous.Grid.Focus();return;}
            }else{previous.Grid.ReadOnly=true;previous.Grid.EditMode=DataGridViewEditMode.EditOnKeystrokeOrF2;previous.Editing=false;editMode=false;}
        }
        activeState=state;grid=state.Grid;resultTable=state.Table;if(state.MetadataPage!=null&&dataTabs.SelectedTab==state.MetadataPage)LoadResultMetadata(state);optionsButton.Enabled=state.Grid!=null;optionsButton.Visible=state.Grid!=null;batchExportButton.Visible=queryStates!=null&&queryStates.Count>1&&!queryRunning;batchExportButton.Enabled=batchExportButton.Visible;primaryKey=state.PrimaryKey;readOnlyColumns=state.ReadOnlyColumns;editableTable=state.TableName;lastSelectSql=state.Sql;editMode=state.Editing;
        editButton.Enabled=state.TableName.Length>0&&!state.Editing;editButton.Visible=state.TableName.Length>0&&!state.Editing;duplicateButton.Text=state.Duplicating?"Salvar novo":"Duplicar";duplicateButton.Enabled=state.Duplicating||(state.TableName.Length>0&&!state.Editing&&state.Grid!=null&&state.Grid.Rows.Count>0);duplicateButton.Visible=state.Duplicating||(state.TableName.Length>0&&!state.Editing&&state.Grid!=null&&state.Grid.Rows.Count>0);deleteButton.Enabled=state.TableName.Length>0&&!state.Editing&&!state.Duplicating&&state.Grid!=null&&state.Grid.Rows.Count>0;deleteButton.Visible=deleteButton.Enabled;saveButton.Enabled=state.Editing&&!state.Duplicating;saveButton.Visible=state.Editing&&!state.Duplicating;cancelButton.Enabled=state.Editing;cancelButton.Visible=state.Editing;tips.SetToolTip(optionsButton,"Abrir as ações disponíveis para este resultado.");tips.SetToolTip(duplicateButton,state.Duplicating?"Gravar o novo registro no banco.":"Criar uma cópia da linha selecionada.");tips.SetToolTip(deleteButton,"Deletar permanentemente a linha selecionada após confirmação.");if(state.TableName.Length==0)tips.SetToolTip(editButton,"Use SELECT * FROM nome_da_tabela para habilitar a edição.");else if(!state.MetadataLoaded)tips.SetToolTip(editButton,"A edição será verificada ao clicar em Editar grade.");else if(!state.CanEdit)tips.SetToolTip(editButton,"A edição exige uma chave primária ou índice único disponível no resultado.");else if(state.UseOriginalValuesAsIdentity)tips.SetToolTip(editButton,"Sem chave única: ao salvar, o programa confere os valores originais e cancela se mais de uma linha corresponder.");else tips.SetToolTip(editButton,"Editar linhas desta tabela. Campos calculados e BLOBs ficam protegidos.");
        if(continueEditing && !state.Editing && state.TableName.Length>0 && !switchingResultForEditing && IsHandleCreated) {
            switchingResultForEditing=true;
            BeginInvoke((Action)delegate {
                try {
                    if(!IsDisposed && Object.ReferenceEquals(activeState,state) && !state.Editing)
                        StartEditing();
                } finally { switchingResultForEditing=false; }
            });
        }
    }
    string StackedResultTitle(QueryResultState state,int index) {
        string sql=Regex.Replace(state==null?"":state.Sql??"",@"\s+"," ").Trim();if(sql.Length>150)sql=sql.Substring(0,147)+"...";int rows=state==null||state.Table==null?0:state.Table.Rows.Count;return "Consulta "+index.ToString()+"   |   "+sql+"   |   "+rows.ToString("N0")+" registro(s)";
    }
    void ShowStackedResults() {
        if(stackedResults==null||queryStates.Count<2)return;stackedResults.SuspendLayout();stackedResults.Controls.Clear();int index=0;TableLayoutPanel previousCard=null;
        foreach(QueryResultState state in queryStates){
            index++;var card=new TableLayoutPanel{ColumnCount=1,RowCount=2,Margin=new Padding(2),Padding=new Padding(0),CellBorderStyle=TableLayoutPanelCellBorderStyle.Single,BackColor=Color.FromArgb(236,238,240)};card.RowStyles.Add(new RowStyle(SizeType.Absolute,24));card.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            var title=new Label{Dock=DockStyle.Fill,AutoEllipsis=true,TextAlign=ContentAlignment.MiddleLeft,Padding=new Padding(7,0,3,0),BackColor=Color.FromArgb(207,215,222),ForeColor=Color.FromArgb(35,41,48),Font=new Font(Font,FontStyle.Bold),Text=StackedResultTitle(state,index),Tag=state};title.Click+=delegate(object sender,EventArgs e){ActivateResult(state);};
            if(state.Grid.Parent!=null)state.Grid.Parent.Controls.Remove(state.Grid);state.Grid.Dock=DockStyle.Fill;card.Controls.Add(title,0,0);card.Controls.Add(state.Grid,0,1);card.Tag=state;
            if(previousCard!=null){var divider=new ResultGridDivider{Tag="SQL_RESULT_DIVIDER",UpperCard=previousCard,LowerCard=card,Height=9,Margin=new Padding(5,3,5,3)};tips.SetToolTip(divider,"Arraste para redimensionar as grades. Dê duplo clique para igualar as duas.");stackedResults.Controls.Add(divider);}stackedResults.Controls.Add(card);previousCard=card;
        }
        stackedHeightsInitialized=false;stackedResultsVisible=true;dataTabs.Visible=false;stackedResults.Visible=true;stackedResults.BringToFront();LayoutStackedResults();if(queryStates.Count>0)ActivateResult(queryStates[0]);stackedResults.ResumeLayout(true);
    }
    void LayoutStackedResults() {
        if(stackedResults==null||!stackedResultsVisible)return;
        var cards=new List<TableLayoutPanel>();foreach(Control control in stackedResults.Controls){var card=control as TableLayoutPanel;if(card!=null)cards.Add(card);}
        int count=Math.Max(1,cards.Count),dividers=Math.Max(0,count-1),dividerHeight=9,width=Math.Max(200,stackedResults.ClientSize.Width-26);
        int available=Math.Max(count*145,stackedResults.ClientSize.Height-12-(dividers*15));int oldTotal=0;foreach(TableLayoutPanel card in cards)oldTotal+=Math.Max(0,card.Height);
        if(!stackedHeightsInitialized||oldTotal<=0){int height=Math.Max(145,available/count);foreach(TableLayoutPanel card in cards)card.Height=height;stackedHeightsInitialized=true;}
        else {int assigned=0;for(int i=0;i<cards.Count;i++){int height=i==cards.Count-1?Math.Max(145,available-assigned):Math.Max(145,(int)Math.Round((double)cards[i].Height*available/oldTotal));cards[i].Height=height;assigned+=height;}}
        int queryIndex=0;foreach(Control control in stackedResults.Controls){ResultGridDivider divider=control as ResultGridDivider;if(divider!=null){divider.Width=width;divider.Height=dividerHeight;continue;}control.Width=width;var card=control as TableLayoutPanel;if(card!=null&&card.Controls.Count>0){queryIndex++;QueryResultState state=card.Tag as QueryResultState;Label title=card.Controls[0] as Label;if(state!=null&&title!=null)title.Text=StackedResultTitle(state,queryIndex);}}
    }    bool ConfirmPendingEdits() {
        if(activeState==null)return true;if(activeState.Editing){CloseInlineCellEditor(true);activeState.Grid.EndEdit();}if(activeState.Table.GetChanges()==null)return true;
        var answer=MessageBox.Show(this,"Há alterações ainda não salvas. O que deseja fazer?\r\n\r\nSim — salvar no banco\r\nNão — descartar as alterações\r\nCancelar — voltar à edição","Alterações pendentes",MessageBoxButtons.YesNoCancel,MessageBoxIcon.Warning);
        if(answer==DialogResult.Yes){SaveEdits();return activeState!=null&&activeState.Table.GetChanges()==null;}
        if(answer==DialogResult.No){CancelEdits();return true;}return false;
    }
    void StartEditing() {
        QueryResultState editingState=activeState;
        if(editingState==null||editingState.TableName.Length==0)return;
        int selectedRow=editingState.Grid.CurrentCell==null?-1:editingState.Grid.CurrentCell.RowIndex;
        string selectedColumn=editingState.Grid.CurrentCell==null?"":editingState.Grid.CurrentCell.OwningColumn.Name;
        CloseCellTextSelection();if(!editingState.MetadataLoaded)LoadEditMetadata(editingState);
        if(selectedRow>=0 && selectedRow<editingState.Grid.Rows.Count && editingState.Grid.Columns.Contains(selectedColumn)) {
            DataGridViewColumn column=editingState.Grid.Columns[selectedColumn];
            if(column.Visible)editingState.Grid.CurrentCell=editingState.Grid.Rows[selectedRow].Cells[column.Index];
        }
        ActivateResult(editingState);
        if(!Object.ReferenceEquals(activeState,editingState))return;
        if(!editingState.CanEdit){ActivateResult(editingState);string reason=editingState.PrimaryKey.Count==0?"Não encontrei uma chave primária nem um índice único disponível nesta tabela. É necessário um identificador único para atualizar somente a linha correta.":"Esta consulta não permite edição direta. Consulte uma tabela usando SELECT * FROM nome_da_tabela e tente novamente.";MessageBox.Show(this,reason,"Não é possível editar este resultado",MessageBoxButtons.OK,MessageBoxIcon.Information);status.Text=reason;status.ForeColor=Color.DarkOrange;return;}
        editingState.Editing=true;editMode=true;editingState.Grid.ReadOnly=false;editingState.Grid.EditMode=DataGridViewEditMode.EditOnEnter;bool hasEditableColumn=false;
        foreach(DataGridViewColumn c in editingState.Grid.Columns){c.ReadOnly=String.Equals(c.Name,"CS_SELECT_ROW",StringComparison.OrdinalIgnoreCase)||c.Name.StartsWith("CS_INTERNAL_",StringComparison.OrdinalIgnoreCase)||c.Name.StartsWith("CS_BLOB_OPEN_",StringComparison.OrdinalIgnoreCase)||editingState.ReadOnlyColumns.Exists(delegate(string x){return String.Equals(x,c.Name,StringComparison.OrdinalIgnoreCase);});if(!c.ReadOnly)hasEditableColumn=true;}
        if(!hasEditableColumn){editingState.Grid.ReadOnly=true;editingState.Grid.EditMode=DataGridViewEditMode.EditOnKeystrokeOrF2;editingState.Editing=false;editMode=false;MessageBox.Show(this,"Todos os campos retornados pelo Firebird são somente leitura. Confira se a tabela permite alterações e se a consulta inclui as colunas da tabela.","Campos somente leitura",MessageBoxButtons.OK,MessageBoxIcon.Information);ActivateResult(editingState);return;}
        saveButton.Enabled=true;saveButton.Visible=true;cancelButton.Enabled=true;cancelButton.Visible=true;editButton.Enabled=false;editButton.Visible=false;duplicateButton.Enabled=false;duplicateButton.Visible=false;status.Text=editingState.UseOriginalValuesAsIdentity?"Modo de edição ativo sem chave única. Ao salvar, só será gravado se os valores antigos identificarem uma linha." : "Modo de edição ativo. Edite uma célula e pressione Enter; depois escolha Salvar para gravar ou Cancelar para desfazer.";status.ForeColor=Color.DarkOrange;
        ActivateResult(editingState);
        editingState.Grid.Focus();DataGridViewCell cell=editingState.Grid.CurrentCell;if(cell==null&&editingState.Grid.Rows.Count>0&&editingState.Grid.Columns.Count>0)cell=editingState.Grid.Rows[0].Cells[0];if(cell!=null&&cell.ReadOnly){for(int r=0;r<editingState.Grid.Rows.Count&&cell.ReadOnly;r++)for(int c=0;c<editingState.Grid.Columns.Count;c++)if(!editingState.Grid.Rows[r].Cells[c].ReadOnly){cell=editingState.Grid.Rows[r].Cells[c];break;}}if(cell!=null)BeginGridCellEdit(editingState.Grid,cell);
    }    void DeleteSelectedRecord() {
        QueryResultState state=activeState;
        if(state==null||state.Grid==null||state.TableName.Length==0){MessageBox.Show(this,"Execute um SELECT direto sobre uma tabela e selecione a linha que deseja deletar.","Não é possível deletar",MessageBoxButtons.OK,MessageBoxIcon.Information);return;}
        if(state.Editing||state.Duplicating){MessageBox.Show(this,"Salve ou cancele a edição atual antes de deletar registros.","Edição em andamento",MessageBoxButtons.OK,MessageBoxIcon.Information);return;}
        if(!Ready())return;
        var selectedDataRows=new List<DataRow>();
        bool deletingMarkedRows=state.Grid.Columns.Contains("CS_SELECT_ROW")&&state.Grid.Columns["CS_SELECT_ROW"].Visible;
        List<DataGridViewRow> marked=deletingMarkedRows?GetMarkedRows(state.Grid):new List<DataGridViewRow>();
        if(marked.Count>0){
            foreach(DataGridViewRow gridRow in marked){
                DataRowView rowView=gridRow.DataBoundItem as DataRowView;
                if(rowView==null){MessageBox.Show(this,"Não consegui identificar uma das linhas marcadas. Atualize a consulta e tente novamente.","Registro indisponível",MessageBoxButtons.OK,MessageBoxIcon.Warning);return;}
                selectedDataRows.Add(rowView.Row);
            }
        }else{
            DataGridViewRow current=state.Grid.CurrentRow;
            if(current==null||current.IsNewRow){MessageBox.Show(this,deletingMarkedRows?"Marque ao menos uma linha ou selecione uma linha atual para deletar.":"Selecione uma linha da grade antes de deletar.","Nenhum registro selecionado",MessageBoxButtons.OK,MessageBoxIcon.Information);return;}
            DataRowView currentView=current.DataBoundItem as DataRowView;
            if(currentView==null){MessageBox.Show(this,"Não consegui identificar a linha atual. Atualize a consulta e tente novamente.","Registro indisponível",MessageBoxButtons.OK,MessageBoxIcon.Warning);return;}
            selectedDataRows.Add(currentView.Row);deletingMarkedRows=false;
        }
        var sourceRowIndexes=new List<int>();
        foreach(DataRow sourceRow in selectedDataRows){
            int sourceIndex=sourceRow.Table.Rows.IndexOf(sourceRow);
            if(sourceIndex<0){MessageBox.Show(this,"Uma das linhas selecionadas não está mais disponível. Atualize a consulta e tente novamente.","Registro indisponível",MessageBoxButtons.OK,MessageBoxIcon.Warning);return;}
            sourceRowIndexes.Add(sourceIndex);
        }
        if(!state.MetadataLoaded)LoadEditMetadata(state);
        bool matchByDbKey=state.UseDbKeyIdentity;
        bool matchByOriginalValues=!matchByDbKey&&state.PrimaryKey.Count==0&&state.UseOriginalValuesAsIdentity;
        if(!matchByDbKey&&!matchByOriginalValues&&state.PrimaryKey.Count==0){MessageBox.Show(this,"Não encontrei uma chave para identificar com segurança os registros selecionados. Atualize a consulta ou confira os detalhes da tabela.","Não é possível deletar",MessageBoxButtons.OK,MessageBoxIcon.Warning);return;}
        if(MessageBox.Show(this,"Deletar permanentemente "+Quantity(sourceRowIndexes.Count,"registro selecionado","registros selecionados")+" da tabela "+state.TableName+"?"+Environment.NewLine+Environment.NewLine+"Esta ação não pode ser desfeita. Se uma das linhas não puder ser identificada com segurança, nenhuma será deletada.","Confirmar exclusão",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
        var diagnostics=new StringBuilder();diagnostics.AppendLine("CONTEXTO DA TENTATIVA DE EXCLUSÃO");diagnostics.AppendLine("Data/hora: "+DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));diagnostics.AppendLine("Versão: "+Program.VersionDisplay);diagnostics.AppendLine("Banco: "+dbBox.Text.Trim());diagnostics.AppendLine("Tabela: "+state.TableName);diagnostics.AppendLine("Consulta: "+state.Sql);diagnostics.AppendLine("Quantidade solicitada: "+sourceRowIndexes.Count.ToString());diagnostics.AppendLine(deletingMarkedRows?"Linhas selecionadas por caixas de marcação.":"Linha atual da grade.");
        try{
            var statements=new List<string>();
            foreach(int rowIndex in sourceRowIndexes){
                if(rowIndex<0||rowIndex>=state.Table.Rows.Count)throw new InvalidOperationException("Uma das linhas selecionadas não está mais disponível. Atualize a consulta e tente novamente.");
                DataRow row=state.Table.Rows[rowIndex];var where=new List<string>();
                if(matchByDbKey){
                    DataColumn locator=FindColumn(row.Table,state.DbKeyColumn);
                    if(locator==null)throw new InvalidOperationException("Não encontrei o identificador interno de uma linha. Execute novamente a consulta antes de deletar.");
                    string token=Convert.ToString(row[locator]).Trim();
                    if(!Regex.IsMatch(token,@"^[0-9A-Fa-f]{16}$"))throw new InvalidOperationException("O identificador interno de uma linha está inválido. Execute novamente a consulta antes de deletar.");
                    where.Add("RDB$DB_KEY = CAST(X'"+token+"' AS CHAR(8) CHARACTER SET OCTETS)");
                }else if(matchByOriginalValues){
                    foreach(DataColumn column in row.Table.Columns){
                        if(column.ColumnName.StartsWith("CS_INTERNAL_",StringComparison.OrdinalIgnoreCase))continue;
                        int type;if(state.FieldTypes.TryGetValue(column.ColumnName,out type)&&type==261)continue;
                        object value=row[column];where.Add(SqlIdentifier(column.ColumnName)+(IsSqlNullValue(value)?" IS NULL":" = "+SqlLiteralForColumn(value,state,column.ColumnName)));
                    }
                    if(where.Count==0)throw new InvalidOperationException("Não encontrei valores que identifiquem uma das linhas. A tabela pode conter somente campos BLOB.");
                }else{
                    foreach(string key in state.PrimaryKey){
                        DataColumn keyColumn=FindColumn(row.Table,key);
                        if(keyColumn==null)throw new InvalidOperationException("A coluna identificadora '"+key+"' não está no resultado. Execute SELECT * FROM "+state.TableName+" para incluir as chaves.");
                        object value=row[keyColumn];where.Add(SqlIdentifier(key)+(IsSqlNullValue(value)?" IS NULL":" = "+SqlLiteralForColumn(value,state,key)));
                    }
                }
                statements.Add("DELETE FROM "+SqlIdentifier(state.TableName)+" WHERE "+String.Join(" AND ",where.ToArray())+";");
            }
            diagnostics.AppendLine();diagnostics.AppendLine("SQL enviado ao Firebird:");foreach(string statement in statements)diagnostics.AppendLine(statement);status.Text="Deletando "+Quantity(statements.Count,"registro selecionado","registros selecionados")+"...";status.ForeColor=Color.DarkOrange;
            string output=RunIsqlCheckedUpdates(statements);diagnostics.AppendLine();diagnostics.AppendLine("RESPOSTA DO FIREBIRD:");diagnostics.AppendLine(output);
            string refreshed=RunIsql(AddDbKeyLocator(state.Sql));
            if(HasSqlError(refreshed)){outputBox.Text=diagnostics.ToString()+Environment.NewLine+"A exclusão foi confirmada, mas não foi possível atualizar a grade."+Environment.NewLine+refreshed;ShowExecutionError("Registros deletados; falha ao atualizar a grade",outputBox.Text,"Execute novamente a consulta para carregar os dados atuais.");return;}
            state.Table=BuildResultTable(refreshed);state.Grid.DataSource=state.Table;state.MetadataLoaded=false;state.PrimaryKey.Clear();state.DbKeyColumn="";state.UseDbKeyIdentity=false;state.UseOriginalValuesAsIdentity=false;LoadEditMetadata(state);ActivateResult(state);LayoutStackedResults();outputBox.Text=diagnostics.ToString();status.Text=Quantity(statements.Count,"registro deletado","registros deletados")+" da tabela "+state.TableName+".";status.ForeColor=Color.DarkGreen;SetConnectionIndicator("● Conectado",Color.DarkGreen,Color.Honeydew);
        }catch(Exception ex){diagnostics.AppendLine();diagnostics.AppendLine("EXCEÇÃO COMPLETA:");diagnostics.AppendLine(ex.ToString());outputBox.Text=diagnostics.ToString();ShowExecutionError("Não foi possível deletar os registros",diagnostics.ToString(),"Nenhum registro é removido se o Firebird não confirmar todas as linhas. Confira os detalhes antes de tentar novamente.");}
    }    void DuplicateSelectedRecord() {
        if(activeState==null||activeState.Grid==null||activeState.Table==null)return;
        if(activeState.Duplicating){SaveEdits();return;}
        if(activeState.Editing){MessageBox.Show(this,"Salve ou cancele as alterações atuais antes de duplicar outro registro.","Edição em andamento",MessageBoxButtons.OK,MessageBoxIcon.Information);return;}
        if(String.IsNullOrWhiteSpace(activeState.TableName)){MessageBox.Show(this,"A duplicação está disponível em resultados de uma tabela. Execute uma consulta direta, como SELECT * FROM NOME_DA_TABELA.","Não é possível duplicar",MessageBoxButtons.OK,MessageBoxIcon.Information);return;}
        DataGridViewRow selected=activeState.Grid.CurrentRow;
        DataRowView selectedView=selected==null?null:selected.DataBoundItem as DataRowView;
        if(selectedView==null||selected.IsNewRow){MessageBox.Show(this,"Selecione uma linha da grade para criar a cópia.","Nenhum registro selecionado",MessageBoxButtons.OK,MessageBoxIcon.Information);return;}
        DataRow source=selectedView.Row;
        int sourceRowIndex=source.Table.Rows.IndexOf(source);
        if(!activeState.MetadataLoaded)LoadEditMetadata(activeState);
        if(!Object.ReferenceEquals(source.Table,activeState.Table)){
            DataRow refreshedSource=null;
            if(activeState.PrimaryKey.Count>0)foreach(DataRow candidate in activeState.Table.Rows){bool same=true;foreach(string key in activeState.PrimaryKey){if(!source.Table.Columns.Contains(key)||!candidate.Table.Columns.Contains(key)||!String.Equals(Convert.ToString(source[key]),Convert.ToString(candidate[key]),StringComparison.Ordinal)){same=false;break;}}if(same){refreshedSource=candidate;break;}}
            if(refreshedSource==null&&sourceRowIndex>=0&&sourceRowIndex<activeState.Table.Rows.Count)refreshedSource=activeState.Table.Rows[sourceRowIndex];
            if(refreshedSource!=null)source=refreshedSource;
        }
        DataRow copy=activeState.Table.NewRow();
        foreach(DataColumn column in activeState.Table.Columns){
            string name=column.ColumnName;
            if(name.StartsWith("CS_INTERNAL_",StringComparison.OrdinalIgnoreCase)&&!String.Equals(name,activeState.DbKeyColumn,StringComparison.OrdinalIgnoreCase))continue;
            if(source.Table.Columns.Contains(name))copy[name]=source.IsNull(name)?DBNull.Value:source[name];
        }
        foreach(string key in activeState.PrimaryKey){DataColumn keyColumn=FindColumn(activeState.Table,key);if(keyColumn!=null)copy[keyColumn]=String.Empty;}
        activeState.Table.Rows.Add(copy);
        activeState.DuplicateSourceRow=source;
        activeState.Duplicating=true;
        activeState.Editing=true;
        activeState.Grid.ReadOnly=false;
        activeState.Grid.EditMode=DataGridViewEditMode.EditOnEnter;
        foreach(DataGridViewColumn column in activeState.Grid.Columns){
            bool key=activeState.PrimaryKey.Exists(delegate(string x){return String.Equals(x,column.Name,StringComparison.OrdinalIgnoreCase);});
            column.ReadOnly=String.Equals(column.Name,"CS_SELECT_ROW",StringComparison.OrdinalIgnoreCase)||column.Name.StartsWith("CS_INTERNAL_",StringComparison.OrdinalIgnoreCase)||column.Name.StartsWith("CS_BLOB_OPEN_",StringComparison.OrdinalIgnoreCase)||(!key&&activeState.ReadOnlyColumns.Exists(delegate(string x){return String.Equals(x,column.Name,StringComparison.OrdinalIgnoreCase);}));
        }
        ActivateResult(activeState);
        DataGridViewRow copyGridRow=null;
        foreach(DataGridViewRow row in activeState.Grid.Rows){DataRowView view=row.DataBoundItem as DataRowView;if(view!=null&&Object.ReferenceEquals(view.Row,copy)){copyGridRow=row;break;}}
        if(copyGridRow==null){CancelEdits();MessageBox.Show(this,"Não consegui apresentar a cópia na grade. Nenhuma alteração foi gravada.","Falha ao preparar a cópia",MessageBoxButtons.OK,MessageBoxIcon.Warning);return;}
        activeState.Grid.CurrentCell=null;
        DataGridViewCell firstEditable=null;
        foreach(DataGridViewColumn column in activeState.Grid.Columns){if(!column.Visible||column.ReadOnly)continue;firstEditable=copyGridRow.Cells[column.Index];break;}
        if(firstEditable!=null){activeState.Grid.CurrentCell=firstEditable;BeginGridCellEdit(activeState.Grid,firstEditable);}
        else status.Text="A cópia está pronta. Não há campos editáveis; clique em Salvar novo para gravá-la.";
        status.Text="Cópia preparada na última linha. Campos vazios ficam destacados em amarelo. Ajuste os campos necessários e clique em Salvar novo. A chave primária foi limpa para evitar conflito.";
        status.ForeColor=Color.DarkOrange;
    }
    void SaveDuplicatedRecord() {
        if(activeState==null||!activeState.Duplicating||activeState.DuplicateSourceRow==null)return;
        var diagnostics=new StringBuilder();
        diagnostics.AppendLine("SALVAMENTO DE REGISTRO DUPLICADO");
        diagnostics.AppendLine("Data/hora: "+DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        diagnostics.AppendLine("Versão: "+Program.VersionDisplay);
        diagnostics.AppendLine("Banco: "+dbBox.Text.Trim());
        diagnostics.AppendLine("Tabela: "+activeState.TableName);
        diagnostics.AppendLine("Consulta de origem: "+activeState.Sql);
        try{
            CloseInlineCellEditor(true);
            activeState.Grid.EndEdit();
            DataRow copy=null;
            foreach(DataRow row in activeState.Table.Rows)if(row.RowState==DataRowState.Added){copy=row;break;}
            if(copy==null)throw new InvalidOperationException("A cópia não está mais na grade. Cancele e tente duplicar novamente.");
            DataRow source=activeState.DuplicateSourceRow;
            var columns=new List<string>();
            var expressions=new List<string>();
            foreach(DataColumn column in activeState.Table.Columns){
                string name=column.ColumnName;
                if(String.Equals(name,activeState.DbKeyColumn,StringComparison.OrdinalIgnoreCase)||name.StartsWith("CS_INTERNAL_",StringComparison.OrdinalIgnoreCase)||!Regex.IsMatch(name,@"^[A-Za-z][A-Za-z0-9_$]*$"))continue;
                if(activeState.FieldTypes.Count>0&&!activeState.FieldTypes.ContainsKey(name))continue;
                if(activeState.ReadOnlyColumns.Exists(delegate(string x){return String.Equals(x,name,StringComparison.OrdinalIgnoreCase);})&&!IsBlobColumn(activeState,name))continue;
                bool isKey=activeState.PrimaryKey.Exists(delegate(string x){return String.Equals(x,name,StringComparison.OrdinalIgnoreCase);});
                object value=copy[name];
                if(isKey&&String.IsNullOrWhiteSpace(Convert.ToString(value)))continue;
                columns.Add(SqlIdentifier(name));
                if(IsBlobColumn(activeState,name))expressions.Add("CS_SOURCE."+SqlIdentifier(name));
                else expressions.Add(SqlLiteralForColumn(value,activeState,name));
            }
            if(columns.Count==0)throw new InvalidOperationException("Não encontrei campos graváveis para inserir. Verifique se a consulta retornou as colunas da tabela.");
            var where=new List<string>();
            if(activeState.UseDbKeyIdentity&&!String.IsNullOrWhiteSpace(activeState.DbKeyColumn)&&source.Table.Columns.Contains(activeState.DbKeyColumn)){
                string token=Convert.ToString(source[activeState.DbKeyColumn]).Trim();
                if(!Regex.IsMatch(token,@"^[0-9A-Fa-f]{16}$"))throw new InvalidOperationException("O identificador interno do registro original está inválido. Atualize a consulta e tente novamente.");
                where.Add("RDB$DB_KEY = CAST(X'"+token+"' AS CHAR(8) CHARACTER SET OCTETS)");
            }else if(activeState.PrimaryKey.Count>0){
                foreach(string key in activeState.PrimaryKey){if(!source.Table.Columns.Contains(key))throw new InvalidOperationException("A chave '"+key+"' não está no resultado.");object value=source[key];where.Add("CS_SOURCE."+SqlIdentifier(key)+(IsSqlNullValue(value)?" IS NULL":" = "+SqlLiteralForColumn(value,activeState,key)));}
            }else throw new InvalidOperationException("Não encontrei uma chave única para localizar o registro original e copiar seus dados com segurança. Atualize a consulta e tente novamente.");
            string insert="INSERT INTO "+SqlIdentifier(activeState.TableName)+" ("+String.Join(", ",columns.ToArray())+") SELECT "+String.Join(", ",expressions.ToArray())+" FROM "+SqlIdentifier(activeState.TableName)+" CS_SOURCE WHERE "+String.Join(" AND ",where.ToArray())+";";
            diagnostics.AppendLine();
            diagnostics.AppendLine("SQL enviado ao Firebird:");
            diagnostics.AppendLine(insert);
            status.Text="Gravando a cópia de "+activeState.TableName+"...";
            status.ForeColor=Color.DarkOrange;
            string output=RunIsql(insert);
            diagnostics.AppendLine();
            diagnostics.AppendLine("RESPOSTA DO ISQL:");
            diagnostics.AppendLine(output);
            outputBox.Text=diagnostics.ToString();
            if(HasSqlError(output)){ShowExecutionError("Não foi possível salvar o registro duplicado",diagnostics.ToString(),"A cópia continua na grade para você corrigir os valores e tentar novamente.");return;}
            QueryResultState savedState=activeState;
            string refreshed=RunIsql(AddDbKeyLocator(savedState.Sql));
            if(HasSqlError(refreshed)){savedState.Table.RejectChanges();savedState.Duplicating=false;savedState.DuplicateSourceRow=null;savedState.Editing=false;savedState.Grid.ReadOnly=true;savedState.Grid.EditMode=DataGridViewEditMode.EditOnKeystrokeOrF2;ActivateResult(savedState);ShowExecutionError("Registro salvo, mas a grade não foi atualizada",refreshed,"Execute novamente a consulta para ver o registro duplicado.");return;}
            savedState.Table=BuildResultTable(refreshed);
            savedState.Grid.DataSource=savedState.Table;
            savedState.MetadataLoaded=false;
            savedState.PrimaryKey.Clear();
            savedState.DbKeyColumn="";
            savedState.UseDbKeyIdentity=false;
            savedState.UseOriginalValuesAsIdentity=false;
            savedState.Duplicating=false;
            savedState.DuplicateSourceRow=null;
            savedState.Editing=false;
            savedState.Grid.ReadOnly=true;
            savedState.Grid.EditMode=DataGridViewEditMode.EditOnKeystrokeOrF2;
            LoadEditMetadata(savedState);
            ActivateResult(savedState);
            LayoutStackedResults();
            status.Text="Registro duplicado e salvo em "+savedState.TableName+".";
            status.ForeColor=Color.DarkGreen;
            SetConnectionIndicator("● Conectado",Color.DarkGreen,Color.Honeydew);
        }catch(Exception ex){diagnostics.AppendLine();diagnostics.AppendLine("EXCEÇÃO COMPLETA:");diagnostics.AppendLine(ex.ToString());outputBox.Text=diagnostics.ToString();ShowExecutionError("Não foi possível salvar o registro duplicado",diagnostics.ToString(),"A cópia permanece na grade. Confira os detalhes, ajuste os campos e tente novamente.");}
    }
    bool IsBlobColumn(QueryResultState state,string name) { int type;return state!=null&&state.FieldTypes.TryGetValue(name??"",out type)&&type==261; }
    void CancelEdits() {
        if(activeState==null)return;CloseInlineCellEditor(false);activeState.Grid.CancelEdit();activeState.Table.RejectChanges();activeState.Duplicating=false;activeState.DuplicateSourceRow=null;activeState.Grid.ReadOnly=true;activeState.Grid.EditMode=DataGridViewEditMode.EditOnKeystrokeOrF2;activeState.Editing=false;editMode=false;ActivateResult(activeState);status.Text="Alterações canceladas. O banco não foi alterado.";status.ForeColor=Color.DimGray;
    }
    DataColumn FindColumn(DataTable table,string name) { if(table==null||String.IsNullOrEmpty(name))return null;foreach(DataColumn c in table.Columns)if(String.Equals(c.ColumnName.Trim(),name.Trim(),StringComparison.OrdinalIgnoreCase))return c;return null; }
    SavedCellHighlight CreateSavedCellHighlight(DataRow row,QueryResultState state,List<string> changedFields) {
        var highlight=new SavedCellHighlight();if(row==null||state==null||changedFields==null)return highlight;
        foreach(string field in changedFields)if(!String.IsNullOrWhiteSpace(field))highlight.ChangedFields.Add(field);
        DataColumn locator=FindColumn(row.Table,state.DbKeyColumn);
        if(locator!=null){string token=Convert.ToString(row[locator,DataRowVersion.Current]).Trim();if(Regex.IsMatch(token,@"^[0-9A-Fa-f]{16}$"))highlight.IdentityValues[locator.ColumnName]=token;}
        if(highlight.IdentityValues.Count==0){
            List<string> identityColumns=new List<string>();
            if(state.PrimaryKey.Count>0)identityColumns.AddRange(state.PrimaryKey);
            else foreach(DataColumn column in row.Table.Columns){if(column.ColumnName.StartsWith("CS_INTERNAL_",StringComparison.OrdinalIgnoreCase))continue;int type;if(state.FieldTypes.TryGetValue(column.ColumnName,out type)&&type==261)continue;identityColumns.Add(column.ColumnName);}
            foreach(string name in identityColumns){DataColumn column=FindColumn(row.Table,name);if(column==null)continue;object value=row[column,DataRowVersion.Current];highlight.IdentityValues[name]=value==null?DBNull.Value:value;}
        }
        return highlight;
    }
    bool SavedRowMatches(DataRow row,SavedCellHighlight highlight,QueryResultState state) {
        if(row==null||highlight==null||highlight.IdentityValues.Count==0)return false;
        foreach(KeyValuePair<string,object> pair in highlight.IdentityValues){
            DataColumn column=FindColumn(row.Table,pair.Key);if(column==null)return false;
            object expected=pair.Value,actual=row[column];bool expectedNull=expected==null||expected==DBNull.Value,actualNull=actual==null||actual==DBNull.Value;
            if(expectedNull||actualNull){if(expectedNull!=actualNull)return false;continue;}
            string left=Convert.ToString(expected).TrimEnd(),right=Convert.ToString(actual).TrimEnd();int fieldType;if(state!=null&&state.FieldTypes.TryGetValue(pair.Key,out fieldType)&&IsNumericFieldType(fieldType)){try{left=TrimSqlNumericZeros(NormalizeSqlNumber(left,pair.Key));right=TrimSqlNumericZeros(NormalizeSqlNumber(right,pair.Key));}catch{}}if(!String.Equals(left,right,StringComparison.Ordinal))return false;
        }
        return true;
    }
    void ApplySavedCellHighlights(QueryResultState state,List<SavedCellHighlight> highlights) {
        if(state==null||state.Table==null)return;state.SavedChangedCells.Clear();if(highlights!=null)foreach(SavedCellHighlight highlight in highlights){
            foreach(DataRow row in state.Table.Rows)if(SavedRowMatches(row,highlight,state)){
                HashSet<string> fields;if(!state.SavedChangedCells.TryGetValue(row,out fields)){fields=new HashSet<string>(StringComparer.OrdinalIgnoreCase);state.SavedChangedCells[row]=fields;}
                fields.UnionWith(highlight.ChangedFields);break;
            }
        }
        if(state.Grid!=null)state.Grid.Invalidate();
    }
    bool ValidateTemporalEdit(QueryResultState state,string columnName,object value,out string message) {
        message="";if(value==null||value==DBNull.Value||IsSqlNullValue(value))return true;int type;if(state==null||!state.FieldTypes.TryGetValue(columnName??"",out type)||(type!=12&&type!=13&&type!=35))return true;string text=Convert.ToString(value).Trim();bool valid=false;
        if(type==13){TimeSpan time;DateTime timeValue;valid=TimeSpan.TryParse(text,System.Globalization.CultureInfo.CurrentCulture,out time)||TimeSpan.TryParse(text,System.Globalization.CultureInfo.InvariantCulture,out time)||DateTime.TryParse(text,System.Globalization.CultureInfo.CurrentCulture,System.Globalization.DateTimeStyles.AllowWhiteSpaces,out timeValue)||DateTime.TryParse(text,System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.AllowWhiteSpaces,out timeValue);}
        else {DateTime date;valid=DateTime.TryParse(text,System.Globalization.CultureInfo.CurrentCulture,System.Globalization.DateTimeStyles.AllowWhiteSpaces,out date)||DateTime.TryParse(text,System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.AllowWhiteSpaces,out date)||DateTime.TryParseExact(text,new string[]{"d.M.yyyy","dd.MM.yyyy","yyyy-MM-dd","d/M/yyyy","dd/MM/yyyy","yyyy-MM-dd HH:mm:ss","dd.MM.yyyy HH:mm:ss","dd/MM/yyyy HH:mm:ss"},System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.AllowWhiteSpaces,out date);}
        if(!valid)message="O valor informado para o campo '"+columnName+"' não é uma data ou hora válida: ["+text+"].";return valid;
    }
    void SaveEdits() {
        if(activeState==null||!activeState.Editing)return;if(activeState.Duplicating){SaveDuplicatedRecord();return;}
        var saveDiagnostics=new StringBuilder();saveDiagnostics.AppendLine("CONTEXTO DA TENTATIVA DE SALVAMENTO");saveDiagnostics.AppendLine("Data/hora: "+DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));saveDiagnostics.AppendLine("Versão: "+Program.VersionDisplay);saveDiagnostics.AppendLine("Banco: "+dbBox.Text.Trim());saveDiagnostics.AppendLine("Tabela: "+activeState.TableName);saveDiagnostics.AppendLine("Consulta que gerou os dados: "+activeState.Sql);saveDiagnostics.AppendLine("Identificação da linha: "+(activeState.PrimaryKey.Count>0?"chave primária/índice único ("+String.Join(", ",activeState.PrimaryKey.ToArray())+")":activeState.UseDbKeyIdentity?"RDB$DB_KEY (CHAR(8) OCTETS)":"valores originais"));
        try {
            CloseInlineCellEditor(true);activeState.Grid.EndEdit();DataTable source=activeState.Table;DataTable changes=source.GetChanges(DataRowState.Modified);
            if(changes==null||changes.Rows.Count==0){status.Text="Nenhuma célula foi alterada.";status.ForeColor=Color.DimGray;return;}
            var keyColumns=new List<DataColumn>();foreach(string key in activeState.PrimaryKey){DataColumn col=FindColumn(source,key);if(col==null||FindColumn(changes,key)==null){MessageBox.Show(this,"A coluna identificadora '"+key+"' não está no resultado. Execute SELECT * FROM "+activeState.TableName+" para incluir as colunas necessárias e tente editar novamente.","Não foi possível identificar o registro",MessageBoxButtons.OK,MessageBoxIcon.Warning);status.Text="Inclua as colunas identificadoras no resultado antes de salvar. As alterações continuam pendentes na tela.";status.ForeColor=Color.DarkRed;return;}keyColumns.Add(col);}
            bool matchByDbKey=activeState.UseDbKeyIdentity&&keyColumns.Count==0;bool matchByOriginalValues=keyColumns.Count==0&&!matchByDbKey&&activeState.UseOriginalValuesAsIdentity;
            if(keyColumns.Count==0&&!matchByOriginalValues&&!matchByDbKey){MessageBox.Show(this,"Não encontrei uma chave única para identificar a linha que será atualizada. As alterações continuam apenas na tela.","Não foi possível salvar",MessageBoxButtons.OK,MessageBoxIcon.Warning);return;}
            var statements=new List<string>();var savedHighlights=new List<SavedCellHighlight>();int changedRowNumber=0;foreach(DataRow row in changes.Rows){var sets=new List<string>();var rowChanges=new List<string>();var changedFieldNames=new List<string>();foreach(DataColumn c in source.Columns){if(matchByDbKey&&String.Equals(c.ColumnName,activeState.DbKeyColumn,StringComparison.OrdinalIgnoreCase))continue;DataColumn changeCol=FindColumn(row.Table,c.ColumnName);if(changeCol==null)continue;object oldValue=row[changeCol,DataRowVersion.Original],newValue=row[changeCol,DataRowVersion.Current];if(!Object.Equals(oldValue,newValue)){string temporalError;if(!ValidateTemporalEdit(activeState,c.ColumnName,newValue,out temporalError)){saveDiagnostics.AppendLine();saveDiagnostics.AppendLine("VALIDAÇÃO DO VALOR EDITADO:");saveDiagnostics.AppendLine(temporalError);outputBox.Text=saveDiagnostics.ToString();status.Text=temporalError;status.ForeColor=Color.DarkRed;MessageBox.Show(this,temporalError+"\r\n\r\nA alteração continua na grade. Corrija o valor e salve novamente.","Confira o campo de data ou hora",MessageBoxButtons.OK,MessageBoxIcon.Warning);return;}sets.Add(SqlIdentifier(c.ColumnName)+" = "+SqlLiteralForColumn(newValue,activeState,c.ColumnName));changedFieldNames.Add(c.ColumnName);rowChanges.Add("  "+c.ColumnName+": ["+(oldValue==null||oldValue==DBNull.Value?"NULL":Convert.ToString(oldValue))+ "] -> ["+(newValue==null||newValue==DBNull.Value?"NULL":Convert.ToString(newValue))+"]");}}if(sets.Count==0)continue;changedRowNumber++;saveDiagnostics.AppendLine("Registro alterado "+changedRowNumber.ToString()+":");foreach(string change in rowChanges)saveDiagnostics.AppendLine(change);
                var where=new List<string>();if(matchByDbKey){DataColumn locator=FindColumn(row.Table,activeState.DbKeyColumn);if(locator==null)throw new InvalidOperationException("Não encontrei o identificador interno desta linha. Execute novamente a consulta antes de editar.");string token=Convert.ToString(row[locator,DataRowVersion.Original]).Trim();if(!Regex.IsMatch(token,@"^[0-9A-Fa-f]{16}$"))throw new InvalidOperationException("O identificador interno da linha está inválido. Execute novamente a consulta antes de editar.");where.Add("RDB$DB_KEY = CAST(X'"+token+"' AS CHAR(8) CHARACTER SET OCTETS)");}
                else if(matchByOriginalValues){foreach(DataColumn column in source.Columns){int type;if(activeState.FieldTypes.TryGetValue(column.ColumnName,out type)&&type==261)continue;DataColumn originalColumn=FindColumn(row.Table,column.ColumnName);if(originalColumn==null)continue;object v=row[originalColumn,DataRowVersion.Original];where.Add(SqlIdentifier(column.ColumnName)+(IsSqlNullValue(v)?" IS NULL":" = "+SqlLiteralForColumn(v,activeState,column.ColumnName)));}if(where.Count==0)throw new InvalidOperationException("Não encontrei campos que possam identificar a linha. A tabela pode conter somente campos BLOB.");}
                else foreach(DataColumn keyCol in keyColumns){DataColumn changeKey=FindColumn(row.Table,keyCol.ColumnName);if(changeKey==null)throw new InvalidOperationException("A coluna identificadora '"+keyCol.ColumnName+"' não está no conjunto de alterações.");object v=row[changeKey,DataRowVersion.Original];where.Add(SqlIdentifier(keyCol.ColumnName)+(IsSqlNullValue(v)?" IS NULL":" = "+SqlLiteralForColumn(v,activeState,keyCol.ColumnName)));}
                SavedCellHighlight savedHighlight=CreateSavedCellHighlight(row,activeState,changedFieldNames);if(savedHighlight.ChangedFields.Count>0)savedHighlights.Add(savedHighlight);statements.Add("UPDATE "+SqlIdentifier(activeState.TableName)+" SET "+String.Join(", ",sets.ToArray())+" WHERE "+String.Join(" AND ",where.ToArray())+";");
            }
            if(statements.Count==0){status.Text="Nenhuma alteração válida para salvar.";status.ForeColor=Color.DarkGoldenrod;return;}
            status.Text="Gravando "+statements.Count.ToString("N0")+" alteração(ões) no banco...";status.ForeColor=Color.DarkOrange;string updateSql=String.Join(Environment.NewLine,statements.ToArray());saveDiagnostics.AppendLine();saveDiagnostics.AppendLine("SQL enviado ao Firebird:");saveDiagnostics.AppendLine(updateSql);string output=(matchByOriginalValues||matchByDbKey||keyColumns.Count>0)?RunIsqlCheckedUpdates(statements):RunIsql(updateSql);saveDiagnostics.AppendLine();saveDiagnostics.AppendLine("RESPOSTA DO ISQL:");saveDiagnostics.AppendLine(output);outputBox.Text=saveDiagnostics.ToString();if(HasSqlError(output)){ShowExecutionError("Não foi possível salvar as alterações",outputBox.Text,"As alterações continuam pendentes na tela. Revise a mensagem do Firebird e tente novamente.");return;}
            string refreshed=RunIsql(AddDbKeyLocator(activeState.Sql));if(HasSqlError(refreshed)){ShowExecutionError("Alterações salvas, mas não foi possível atualizar a grade",refreshed,"Execute novamente a consulta para atualizar os dados.");activeState.Editing=false;activeState.Grid.ReadOnly=true;activeState.Grid.EditMode=DataGridViewEditMode.EditOnKeystrokeOrF2;return;}
            activeState.Table=BuildResultTable(refreshed);activeState.Grid.DataSource=activeState.Table;activeState.MetadataLoaded=false;activeState.PrimaryKey.Clear();activeState.DbKeyColumn="";activeState.UseDbKeyIdentity=false;activeState.UseOriginalValuesAsIdentity=false;LoadEditMetadata(activeState);ApplySavedCellHighlights(activeState,savedHighlights);activeState.Grid.ReadOnly=true;activeState.Grid.EditMode=DataGridViewEditMode.EditOnKeystrokeOrF2;activeState.Editing=false;ActivateResult(activeState);LayoutStackedResults();status.Text=Quantity(statements.Count,"registro atualizado e confirmado","registros atualizados e confirmados")+" no banco.";status.ForeColor=Color.DarkGreen;SetConnectionIndicator("● Conectado",Color.DarkGreen,Color.Honeydew);
        } catch(FormatException ex){status.Text=ex.Message;status.ForeColor=Color.DarkRed;MessageBox.Show(this,ex.Message+"\r\n\r\nA alteração continua na tela. Corrija o valor e clique em Salvar novamente.","Confira o valor numérico",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
        catch(Exception ex){saveDiagnostics.AppendLine();saveDiagnostics.AppendLine("EXCEÇÃO COMPLETA:");saveDiagnostics.AppendLine(ex.ToString());outputBox.Text=saveDiagnostics.ToString();ShowExecutionError("Não foi possível salvar",saveDiagnostics.ToString(),"Confira os detalhes da execução para ver o banco, a consulta, os valores alterados, o SQL enviado e a resposta do Firebird.");}
    }    string FormatExecutionDuration(TimeSpan elapsed) { int hours=(int)Math.Floor(elapsed.TotalHours);return hours.ToString("00")+":"+elapsed.Minutes.ToString("00")+":"+elapsed.Seconds.ToString("00")+"."+elapsed.Milliseconds.ToString("000"); }
    async void RunSql() {
        if(queryRunning)return;if(!Ready())return;string sourceSql=sqlBox.SelectionLength>0?sqlBox.SelectedText:sqlBox.Text;string sql,variableError;if(!PrepareSqlVariables(sourceSql,out sql,out variableError)){MessageBox.Show(this,variableError,"Revise as variáveis SQL",MessageBoxButtons.OK,MessageBoxIcon.Warning);return;}if(String.IsNullOrWhiteSpace(sql)){status.Text="Digite um comando SQL ou selecione um trecho do editor para executar.";status.ForeColor=Color.DarkRed;sqlBox.Focus();return;}if(!ConfirmPendingEdits())return;if(!await ConfirmDmlImpact(SplitStatements(sql)))return;
        AddSqlHistory(sql);queryRunning=true;Stopwatch executionClock=Stopwatch.StartNew();BeginCancelableQuery();CancellationToken cancellationToken=queryCancellation.Token;lastUsedDatabase=dbBox.Text.Trim();lastExecutedSql=sqlBox.Text;SaveLastSession();status.Text=sqlBox.SelectionLength>0?"Executando o trecho selecionado...":"Executando o SQL do editor...";status.ForeColor=Color.DarkOrange;SetConnectionIndicator("● Verificando...",Color.DarkGoldenrod,Color.LemonChiffon);
        try {
            ClearResultPages();var statements=SplitStatements(sql);bool allSelects=statements.Count>0;foreach(string statement in statements)if(!IsSelectStatement(statement)){allSelects=false;break;}
            if(allSelects){string executable=IsqlPath();if(executable==null){status.Text="Consulta cancelada: não foi localizado o isql.exe.";status.ForeColor=Color.DarkRed;return;}string database=dbBox.Text.Trim(),password=passBox.Text;bool[] pagesShown=new bool[statements.Count],confirmedLargeResults=new bool[statements.Count],cancelledByUser=new bool[statements.Count];var executed=await Task.Run(delegate(){var results=new List<Tuple<DataTable,string>>();for(int resultIndex=0;resultIndex<statements.Count;resultIndex++){string statement=statements[resultIndex];int pageIndex=resultIndex;string diagnostic;string fetchSql=AddDbKeyLocator(statement);Func<DataTable,List<Dictionary<string,string>>,bool> onBatch=delegate(DataTable partial,List<Dictionary<string,string>> batch){if(IsDisposed)return false;bool keepGoing=true;Invoke((Action)delegate{if(IsDisposed){keepGoing=false;return;}if(!pagesShown[pageIndex]){AddResultPage(statement,partial,pageIndex+1,batch);pagesShown[pageIndex]=true;resultTabs.SelectedIndex=0;}AppendStreamedRows(partial,batch);QueryResultState streamedState=queryStates[queryStates.Count-1];status.Text="Carregando resultado: "+streamedState.Table.Rows.Count.ToString("N0")+" registros recebidos; a grade já está disponível.";status.ForeColor=Color.DarkOrange;if(!confirmedLargeResults[pageIndex]&&streamedState.Table.Rows.Count>LargeResultWarningThreshold){DialogResult answer=MessageBox.Show(this,"Esta consulta já retornou mais de 10.000 registros e pode levar mais tempo para carregar. Para resultados grandes, refine a consulta com WHERE ou aplique filtros. Deseja continuar e exibir todos os registros?\r\n\r\nSim — continuar carregando todos os registros\r\nNão — cancelar esta consulta e as próximas consultas do SQL","Muitos registros",MessageBoxButtons.YesNo,MessageBoxIcon.Information,MessageBoxDefaultButton.Button2);confirmedLargeResults[pageIndex]=answer==DialogResult.Yes;if(!confirmedLargeResults[pageIndex]){cancelledByUser[pageIndex]=true;keepGoing=false;}}});return keepGoing;};DataTable table=RunSelectIsql(fetchSql,executable,database,password,onBatch,cancellationToken,out diagnostic);results.Add(Tuple.Create(table,diagnostic));if(HasSqlError(diagnostic)||cancelledByUser[pageIndex])break;}return results;});if(cancellationToken.IsCancellationRequested){ClearResultPages();outputBox.Text="Consulta interrompida pelo usuário. O resultado parcial foi descartado.";resultTabs.SelectedIndex=1;status.Text="Consulta interrompida. Execute novamente quando desejar.";status.ForeColor=Color.DarkGoldenrod;SetConnectionIndicator("● Conectado",Color.DarkGreen,Color.Honeydew);return;}var logs=new StringBuilder();for(int i=0;i<executed.Count;i++){if(i<cancelledByUser.Length&&cancelledByUser[i]){ClearResultPages();outputBox.Text="Consulta cancelada pelo usuário após atingir o limite de 10.000 registros. Nenhum resultado parcial foi mantido.";resultTabs.SelectedIndex=1;status.Text="Consulta cancelada. Use WHERE ou filtros para reduzir os resultados.";status.ForeColor=Color.DarkGoldenrod;SetConnectionIndicator("● Conectado",Color.DarkGreen,Color.Honeydew);return;}int number=i+1;string statement=statements[i],output=executed[i].Item2;logs.AppendLine("Consulta "+number.ToString()+" ("+(GetSimpleTableName(statement).Length>0?GetSimpleTableName(statement):"resultado")+")");if(HasSqlError(output)){outputBox.Text=logs.ToString()+Environment.NewLine+output;ShowExecutionError("Não foi possível executar a consulta",output,"Revise a consulta e tente novamente.");SetConnectionIndicator("● Sem conexão",Color.DarkRed,Color.MistyRose);return;}if(!pagesShown[i])AddResultPage(statement,executed[i].Item1,number);else executed[i].Item1.AcceptChanges();await LoadDisplayFieldScales(queryStates[queryStates.Count-1],executable,database,password);logs.AppendLine(queryStates[queryStates.Count-1].Table.Rows.Count+" registro(s) carregados.");}
                logs.AppendLine("Duração: "+FormatExecutionDuration(executionClock.Elapsed));outputBox.Text=logs.ToString();if(statements.Count>1)ShowStackedResults();else ActivateSelectedResult();SetConnectionIndicator("● Conectado",Color.DarkGreen,Color.Honeydew);int total=0;foreach(var state in queryStates)total+=state.Table.Rows.Count;status.Text=statements.Count>1?Quantity(statements.Count,"consulta concluída","consultas concluídas")+"; "+Quantity(total,"registro carregado","registros carregados")+".":(total>0?"Consulta concluída: "+Quantity(total,"registro","registros")+".":"Consulta concluída sem registros. Confira os filtros ou critérios da consulta.");if(statements.Count==1&&activeState!=null&&!activeState.CanEdit&&activeState.TableName.Length>0)status.Text+=" Clique em Editar grade para verificar se esta tabela permite alterações.";status.Text+=" Tempo: "+FormatExecutionDuration(executionClock.Elapsed)+".";status.ForeColor=total>0?Color.DarkGreen:Color.DarkGoldenrod;resultTabs.SelectedIndex=0;return;}
            displayFieldSchemaCache.Clear();string executionDatabase=dbBox.Text.Trim(),executionPassword=passBox.Text;string raw=await Task.Run(delegate{return RunIsql(sql,executionDatabase,executionPassword,cancellationToken);});if(cancellationToken.IsCancellationRequested){outputBox.Text="Execução interrompida pelo usuário. Uma alteração pode ter sido concluída imediatamente antes do cancelamento; confira o banco antes de repetir o comando.";resultTabs.SelectedIndex=1;status.Text="Execução interrompida. Confira se o comando chegou a ser aplicado.";status.ForeColor=Color.DarkGoldenrod;MessageBox.Show(this,status.Text,"Execução interrompida",MessageBoxButtons.OK,MessageBoxIcon.Warning);return;}string affectedSummary=DmlAffectedSummary(sql,raw);outputBox.Text=(lastDmlPreflightSummary.Length>0?lastDmlPreflightSummary+Environment.NewLine+Environment.NewLine:"")+raw+(affectedSummary.Length>0?Environment.NewLine+Environment.NewLine+"RESUMO DE REGISTROS AFETADOS\r\n"+affectedSummary:"");if(HasSqlError(raw)){ShowExecutionError("Não foi possível executar o SQL",raw,"Revise o SQL e tente novamente.");SetConnectionIndicator("● Sem conexão",Color.DarkRed,Color.MistyRose);return;}
            if(statements.Count==1&&IsSelectStatement(statements[0])){AddResultPage(statements[0],raw,1);ActivateSelectedResult();status.Text=resultTable.Rows.Count>0?"Consulta concluída: "+Quantity(resultTable.Rows.Count,"registro","registros")+".":"Consulta concluída sem registros. Confira os filtros ou critérios da consulta.";resultTabs.SelectedIndex=0;}
            else{status.Text=affectedSummary.Length>0?affectedSummary:"Comando concluído. Abra Detalhes da execução para ver a resposta do Firebird.";resultTabs.SelectedIndex=1;}
            status.Text+=" Tempo: "+FormatExecutionDuration(executionClock.Elapsed)+".";status.ForeColor=Color.DarkGreen;SetConnectionIndicator("● Conectado",Color.DarkGreen,Color.Honeydew);
        } catch(Exception ex){if(queryCancellation!=null&&queryCancellation.IsCancellationRequested){outputBox.Text="Execução interrompida pelo usuário.\r\n\r\n"+ex.ToString()+"\r\n\r\nConfira o banco antes de repetir um UPDATE ou DELETE.";status.Text="Execução interrompida. Confira se o comando chegou a ser aplicado.";status.ForeColor=Color.DarkGoldenrod;resultTabs.SelectedIndex=1;}else{outputBox.Text=ex.ToString();SetConnectionIndicator("● Sem conexão",Color.DarkRed,Color.MistyRose);ShowExecutionError("Não foi possível executar",ex.ToString(),"Confira os dados do banco e tente novamente.");}}
        finally{EndCancelableQuery();}
    }
     void AppendStreamedRows(DataTable table,List<Dictionary<string,string>> batch) { if(table==null||batch==null||batch.Count==0)return;foreach(Dictionary<string,string> values in batch)foreach(string key in values.Keys)if(!table.Columns.Contains(key))table.Columns.Add(key,typeof(string));table.BeginLoadData();try{foreach(Dictionary<string,string> values in batch){DataRow row=table.NewRow();foreach(var pair in values)if(table.Columns.Contains(pair.Key))row[pair.Key]=pair.Value??"";table.Rows.Add(row);}}finally{table.EndLoadData();} }
    List<DataColumn> VisibleResultColumns() { var columns=new List<DataColumn>();foreach(DataColumn c in resultTable.Columns)if(!String.Equals(c.ColumnName,DbKeyLocatorColumn,StringComparison.OrdinalIgnoreCase)&&!c.ColumnName.StartsWith("CS_INTERNAL_DB_KEY",StringComparison.OrdinalIgnoreCase))columns.Add(c);return columns; }
    void Export(string ext) { if(resultTable.Rows.Count==0 && ext!="txt"){MessageBox.Show(this,"Não há registros para exportar. Execute um SELECT e selecione o resultado desejado.","Nenhum resultado para exportar",MessageBoxButtons.OK,MessageBoxIcon.Information);return;} string filter=ext=="html"?"Página HTML (*.html)|*.html":ext=="json"?"Arquivo JSON (*.json)|*.json":ext=="csv"?"Arquivo CSV (*.csv)|*.csv":ext=="xml"?"Arquivo XML (*.xml)|*.xml":"Texto (*.txt)|*.txt";string exportTimestamp=DateTime.Now.ToString("yyyyMMdd_HHmmss",System.Globalization.CultureInfo.InvariantCulture);using(var d=new SaveFileDialog { Title="Exportar resultado da consulta",Filter=filter, FileName="resultado_"+exportTimestamp+"."+ext, AddExtension=true, DefaultExt=ext }) { if(d.ShowDialog(this)!=DialogResult.OK)return; try { string content; if(ext=="txt")content=TextResult(); else if(ext=="csv")content=CsvResult(); else if(ext=="xml")content=XmlResult(); else if(ext=="json"){var columns=VisibleResultColumns();var list=new List<Dictionary<string,string>>();foreach(DataRow row in resultTable.Rows){var item=new Dictionary<string,string>();foreach(DataColumn c in columns)item[c.ColumnName]=row[c]==DBNull.Value?null:FormatExportValue(row[c],activeState,c.ColumnName);list.Add(item);}content=new JavaScriptSerializer { MaxJsonLength=Int32.MaxValue }.Serialize(list);} else content=HtmlResult(); File.WriteAllText(d.FileName,content,new UTF8Encoding(true)); status.Text="Resultado exportado para: "+d.FileName;status.ForeColor=Color.DarkGreen;AskOpenExportedFile(d.FileName); } catch(Exception ex){status.Text="Não foi possível exportar o resultado. Confira o caminho e as permissões da pasta.";status.ForeColor=Color.DarkRed;MessageBox.Show(this,status.Text+Environment.NewLine+Environment.NewLine+ex.Message,"Falha na exportação",MessageBoxButtons.OK,MessageBoxIcon.Error);} } }
    string TextResult() { if(resultTable.Rows.Count==0)return outputBox.Text;var columns=VisibleResultColumns();var b=new StringBuilder();for(int i=0;i<columns.Count;i++){if(i>0)b.Append((char)9);b.Append(columns[i].ColumnName);}b.AppendLine();foreach(DataRow r in resultTable.Rows){for(int i=0;i<columns.Count;i++){if(i>0)b.Append((char)9);b.Append(FormatExportValue(r[columns[i]],activeState,columns[i].ColumnName));}b.AppendLine();}return b.ToString(); }
    string CsvResult() { var columns=VisibleResultColumns();var b=new StringBuilder();for(int i=0;i<columns.Count;i++){if(i>0)b.Append(';');b.Append(CsvValue(columns[i].ColumnName));}b.AppendLine();foreach(DataRow r in resultTable.Rows){for(int i=0;i<columns.Count;i++){if(i>0)b.Append(';');b.Append(CsvValue(FormatExportValue(r[columns[i]],activeState,columns[i].ColumnName)));}b.AppendLine();}return b.ToString(); }
    string TabTextValue(string value) { string text=value??"";if(text.Contains("\t")||text.Contains("\r")||text.Contains("\n")||text.Contains("\""))return "\""+text.Replace("\"","\"\"")+"\"";return text; }    string CsvValue(string value) { return "\""+(value??"").Replace("\"","\"\"")+"\""; }
    string XmlResult() { DataTable export=resultTable.Copy();for(int i=export.Columns.Count-1;i>=0;i--)if(String.Equals(export.Columns[i].ColumnName,DbKeyLocatorColumn,StringComparison.OrdinalIgnoreCase)||export.Columns[i].ColumnName.StartsWith("CS_INTERNAL_DB_KEY",StringComparison.OrdinalIgnoreCase))export.Columns.RemoveAt(i);foreach(DataRow row in export.Rows)foreach(DataColumn column in export.Columns)row[column]=FormatExportValue(row[column],activeState,column.ColumnName);using(var writer=new StringWriter()){export.WriteXml(writer,XmlWriteMode.IgnoreSchema);return writer.ToString();} }
    string HtmlResult() {
        var columns=VisibleResultColumns();List<DataGridViewColumn> gridColumns=new List<DataGridViewColumn>();if(activeState!=null&&activeState.Grid!=null)foreach(DataGridViewColumn column in activeState.Grid.Columns)if(column.Visible&&!column.Name.StartsWith("CS_BLOB_OPEN_",StringComparison.OrdinalIgnoreCase)&&!column.Name.StartsWith("CS_INTERNAL_",StringComparison.OrdinalIgnoreCase))gridColumns.Add(column);
        Dictionary<string,byte[]> blobs=gridColumns.Count>0?LoadBlobExportBytes(activeState.Grid,gridColumns,activeState):new Dictionary<string,byte[]>(StringComparer.OrdinalIgnoreCase);string tableName=activeState==null?"Resultado":(String.IsNullOrWhiteSpace(activeState.TableName)?"Resultado":activeState.TableName);string sql=activeState==null?"":Regex.Replace(activeState.Sql??"",@"\s+"," ").Trim();
        var b=new StringBuilder("<!doctype html><html lang=\"pt-BR\"><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width,initial-scale=1\"><title>Resultado SQL</title><style>body{font:14px Segoe UI,Arial,sans-serif;color:#243447;margin:20px;background:#fff}h1{font-size:22px;margin:0 0 8px}p{color:#526273;margin:6px 0 12px}.table-wrap{overflow:auto;max-height:78vh;border:1px solid #d7dfe7}table{border-collapse:collapse;width:max-content;min-width:100%;table-layout:auto;font-size:13px}th,td{border:1px solid #cbd5df;padding:5px 8px;text-align:left;vertical-align:top;max-width:260px;overflow-wrap:anywhere}th{background:#e8eef4;position:sticky;top:0;z-index:1}tr:nth-child(even){background:#f5f7f9}.cell-value{max-height:42px;overflow:auto;white-space:nowrap;text-overflow:ellipsis}.long-value summary,.blob-text summary,.blob-image summary{cursor:pointer;color:#175d8c;font-weight:600}.long-value pre,.blob-text pre{white-space:pre-wrap;overflow-wrap:anywhere;max-height:340px;overflow:auto;background:#f5f7f9;border:1px solid #d8e0e8;border-radius:4px;padding:8px;font:12px Consolas,monospace}.blob-image img{display:block;max-width:560px;max-height:360px;object-fit:contain;margin:8px 0;background:#fff;border:1px solid #d8e0e8}.blob-binary{color:#536273;font-style:italic}code{white-space:normal;overflow-wrap:anywhere;background:#f4f6f8;padding:2px 4px}</style></head><body><h1>");b.Append(System.Net.WebUtility.HtmlEncode(tableName)).Append("</h1>");if(sql.Length>0)b.Append("<p><strong>SQL:</strong> <code>").Append(System.Net.WebUtility.HtmlEncode(sql)).Append("</code></p>");b.Append("<div class=\"table-wrap\"><table><thead><tr>");foreach(DataColumn c in columns)b.Append("<th>").Append(System.Net.WebUtility.HtmlEncode(c.ColumnName)).Append("</th>");b.Append("</tr></thead><tbody>");
        foreach(DataRow row in resultTable.Rows){b.Append("<tr>");foreach(DataColumn c in columns){DataGridViewColumn gridColumn=activeState!=null&&activeState.Grid!=null&&activeState.Grid.Columns.Contains(c.ColumnName)?activeState.Grid.Columns[c.ColumnName]:null;int type;if(gridColumn!=null&&activeState.FieldTypes.TryGetValue(c.ColumnName,out type)&&type==261)b.Append("<td>").Append(BlobHtmlCell(row[c],gridColumn,activeState,blobs)).Append("</td>");else b.Append("<td>").Append(CompactHtmlCell(FormatExportValue(row[c],activeState,c.ColumnName),c.ColumnName)).Append("</td>");}b.Append("</tr>");}
        return ApplyCompactExportStyles(b.Append("</tbody></table></div></body></html>").ToString());
    }
    void GenerateSql() { using(var f=new GeneratorForm())if(f.ShowDialog(this)==DialogResult.OK){sqlBox.Text=f.Generated;}
    }
}

internal sealed class GeneratorForm : Form {
    TextBox table,where,fields; RadioButton update,insert; public string Generated="";
    public GeneratorForm(){Text="Gerar SQL UPDATE / INSERT";Width=660;Height=560;MinimumSize=new Size(550,450);StartPosition=FormStartPosition.CenterParent;
        var p=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(12),ColumnCount=2,RowCount=5};p.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,130));p.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));p.RowStyles.Add(new RowStyle(SizeType.AutoSize));p.RowStyles.Add(new RowStyle(SizeType.AutoSize));p.RowStyles.Add(new RowStyle(SizeType.AutoSize));p.RowStyles.Add(new RowStyle(SizeType.Percent,100));p.RowStyles.Add(new RowStyle(SizeType.AutoSize));Controls.Add(p);
        var radios=new FlowLayoutPanel{AutoSize=true};update=new RadioButton{Text="UPDATE",Checked=true,AutoSize=true};insert=new RadioButton{Text="INSERT",AutoSize=true};radios.Controls.Add(update);radios.Controls.Add(insert);p.Controls.Add(new Label{Text="Tipo:",AutoSize=true,Anchor=AnchorStyles.Left},0,0);p.Controls.Add(radios,1,0);
        table=new TextBox{Dock=DockStyle.Top};p.Controls.Add(new Label{Text="Tabela:",AutoSize=true,Anchor=AnchorStyles.Left},0,1);p.Controls.Add(table,1,1);
        where=new TextBox{Dock=DockStyle.Top};p.Controls.Add(new Label{Text="WHERE (UPDATE):",AutoSize=true,Anchor=AnchorStyles.Left},0,2);p.Controls.Add(where,1,2);
        fields=new TextBox{Dock=DockStyle.Fill,Multiline=true,AcceptsReturn=true,AcceptsTab=true,ScrollBars=ScrollBars.Vertical,Font=new Font("Consolas",10),Text="CAMPO = valor"};p.Controls.Add(new Label{Text="Valores SQL:\r\nUma linha por campo.\r\nTexto entre aspas simples.\r\nEx.: NOME = 'Maria'\r\nEx.: ATIVO = 1",AutoSize=true,Anchor=AnchorStyles.Top},0,3);p.Controls.Add(fields,1,3);
        var buttons=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.RightToLeft,AutoSize=true};var ok=new Button{Text="Gerar no editor",DialogResult=DialogResult.OK,AutoSize=true};ok.Click+=(s,e)=>Build();var cancel=new Button{Text="Cancelar",DialogResult=DialogResult.Cancel,AutoSize=true};buttons.Controls.Add(ok);buttons.Controls.Add(cancel);p.Controls.Add(buttons,0,4);p.SetColumnSpan(buttons,2);AcceptButton=ok;CancelButton=cancel;
        insert.CheckedChanged+=(s,e)=>{where.Enabled=!insert.Checked;};
    }
    void Build(){string t=table.Text.Trim();if(t.Length==0){MessageBox.Show(this,"Informe o nome da tabela que receberá o comando.","Tabela obrigatória",MessageBoxButtons.OK,MessageBoxIcon.Information);table.Focus();DialogResult=DialogResult.None;return;}var lines=new List<string>();foreach(string raw in fields.Text.Replace("\r","").Split('\n')){string l=raw.Trim().TrimEnd(',');if(l.Length>0&&l!="CAMPO = valor")lines.Add(l);}if(lines.Count==0){MessageBox.Show(this,"Informe ao menos um campo e seu valor. Use uma linha para cada campo.","Campos obrigatórios",MessageBoxButtons.OK,MessageBoxIcon.Information);fields.Focus();DialogResult=DialogResult.None;return;}
        if(insert.Checked){var cols=new List<string>();var vals=new List<string>();foreach(string l in lines){int i=l.IndexOf('=');if(i<1){MessageBox.Show(this,"Revise esta linha:\r\n"+l+"\r\n\r\nUse o formato CAMPO = valor.","Formato de campo inválido",MessageBoxButtons.OK,MessageBoxIcon.Warning);DialogResult=DialogResult.None;return;}cols.Add(l.Substring(0,i).Trim());vals.Add(l.Substring(i+1).Trim());}Generated="INSERT INTO "+t+" ("+String.Join(", ",cols.ToArray())+")\r\nVALUES ("+String.Join(", ",vals.ToArray())+");";}
        else{string w=where.Text.Trim();if(w.Length==0){MessageBox.Show(this,"Informe uma condição WHERE para indicar quais registros serão atualizados. Sem ela, o UPDATE poderia alterar a tabela inteira.","Condição WHERE obrigatória",MessageBoxButtons.OK,MessageBoxIcon.Warning);where.Focus();DialogResult=DialogResult.None;return;}Generated="UPDATE "+t+"\r\nSET "+String.Join(",\r\n    ",lines.ToArray())+"\r\nWHERE "+w+";";} DialogResult=DialogResult.OK;Close();
    }
}
