using System;
using System.Drawing;
using System.Windows.Forms;
using System.IO;

sealed class Pocket : Form
{
    readonly Label status=new Label();
    readonly object[] slots=new object[4];
    readonly Button[] buttons=new Button[4];
    readonly Chip[] clear=new Chip[4];
    readonly Chip[] paste=new Chip[4];
    readonly Chip clean=new Chip();
    bool dragging;

    public Pocket(){
        Style.Dark(this);Text="Flick   /   Pocket";ClientSize=new Size(404,354);BackColor=Style.Paper;
        TopMost=true;FormBorderStyle=FormBorderStyle.FixedToolWindow;
        StartPosition=FormStartPosition.CenterScreen;Font=Style.Font(14,false);
        status.Bounds=new Rectangle(14,291,376,58);
        status.ForeColor=Style.Muted;
        var add=new Chip{Text="Save clipboard",Primary=true,Bounds=new Rectangle(14,10,145,36),BackColor=Style.Paper};
        var history=new Chip{Text="Win + V",Chosen=true,Bounds=new Rectangle(166,10,100,36),BackColor=Style.Paper};
        clean.Text="Clear all";clean.Bounds=new Rectangle(277,10,113,36);clean.BackColor=Style.Paper;
        add.Click+=delegate{CaptureOne();};
        history.AccessibleName="Open Windows clipboard history";
        history.Click+=delegate{Flick.ShowHistory();};
        clean.Click+=delegate{
            for(int j=0;j<4;j++)ClearSlot(j);
            status.Text="Pocket cleared. Your Windows clipboard is unchanged.";
        };
        Controls.AddRange(new Control[]{add,history,clean});
        status.Text="Drop a clip or press Ctrl+V. Click or press 1-4 to copy. Closing Pocket clears all clips.";
        Controls.Add(status);
        for(int j=0;j<4;j++){
            int i=j,top=58+j*58;
            Controls.Add(new Label{Text=(i+1).ToString(),Bounds=new Rectangle(13,top,23,50),
                ForeColor=Style.Muted,TextAlign=ContentAlignment.MiddleLeft});
            var b=buttons[i]=new Button{Bounds=new Rectangle(36,top,225,50),
                BackColor=Style.Surface,FlatStyle=FlatStyle.Flat,AllowDrop=true,Cursor=Cursors.Hand,
                BackgroundImageLayout=ImageLayout.Zoom,AutoEllipsis=true,UseMnemonic=false};
            b.FlatAppearance.BorderColor=Style.Gray;
            b.DragEnter+=delegate(object sender,DragEventArgs e){
                e.Effect=DragDropEffects.None;
                if(dragging)return;
                try{
                    if(e.Data.GetDataPresent(DataFormats.FileDrop)||e.Data.GetDataPresent(DataFormats.Bitmap)||e.Data.GetDataPresent(DataFormats.UnicodeText))
                        e.Effect=e.AllowedEffect&DragDropEffects.Copy;
                }catch(Exception){status.Text="Cannot read this item. Try copying it first.";}
            };
            b.DragDrop+=delegate(object sender,DragEventArgs e){
                e.Effect=DragDropEffects.None;
                if(dragging || (e.AllowedEffect&DragDropEffects.Copy)==0)return;
                // An occupied row is never overwritten by an accidental drop.
                if(slots[i]!=null && Array.IndexOf(slots,null)<0){Full();return;}
                int dest=slots[i]==null?i:Array.IndexOf(slots,null);
                if(TryStore(dest,e.Data))e.Effect=DragDropEffects.Copy;
            };
            Point start=Point.Empty;bool pressed=false;
            b.MouseDown+=delegate(object sender,MouseEventArgs e){start=e.Location;pressed=e.Button==MouseButtons.Left;};
            b.MouseUp+=delegate{pressed=false;};
            b.MouseMove+=delegate(object sender,MouseEventArgs e){
                if(!pressed || e.Button!=MouseButtons.Left || slots[i]==null || dragging)return;
                if(Math.Abs(e.X-start.X)+Math.Abs(e.Y-start.Y)<=8)return;
                pressed=false;dragging=true;
                try{
                    b.Capture=false;
                    b.DoDragDrop(Payload(i),DragDropEffects.Copy);
                }catch(Exception){status.Text="Could not drag this clip. Click to copy instead.";}
                finally{dragging=false;}
            };
            b.Click+=delegate{if(!dragging){if(slots[i]==null)Paste(i);else Copy(i);}};
            Controls.Add(b);
            paste[i]=new Chip{Bounds=new Rectangle(265,top+7,72,36),Text="Replace",
                AccessibleName="Replace clip "+(i+1)+" from clipboard",BackColor=Style.Paper};
            paste[i].Click+=delegate{Paste(i);};
            clear[i]=new Chip{Bounds=new Rectangle(338,top+7,54,36),Text="Clear",
                AccessibleName="Clear clip "+(i+1),BackColor=Style.Paper};
            clear[i].Click+=delegate{ClearSlot(i);status.Text="Clip "+(i+1)+" cleared.";};
            Controls.Add(paste[i]);Controls.Add(clear[i]);
            ClearSlot(i);
        }
    }
    void Copy(int i){
        if(slots[i]==null){status.Text="Clip "+(i+1)+" is empty.";return;}
        try{
            Clipboard.SetDataObject(Payload(i),true,3,30);
            status.Text="Copied clip "+(i+1)+". Paste with Ctrl+V.";
        }catch(Exception){status.Text="Could not copy. Your clip is still in Pocket.";}
    }
    void Paste(int i){
        try{Store(i,Clipboard.GetDataObject());}
        catch(Exception){status.Text="Clipboard unavailable. Try again.";}
    }
    void Full(){status.Text="Pocket is full. Clear a clip or use Replace to paste over it.";}
    void CaptureOne(){
        int i=Array.IndexOf(slots,null);
        if(i<0){Full();return;}
        Paste(i);
    }
    internal void Append(IDataObject data){
        int index=Array.IndexOf(slots,null);
        if(index<0){Full();return;}
        Store(index,data);
    }
    protected override bool ProcessCmdKey(ref Message msg,Keys key){
        if(key==(Keys.Control|Keys.V)){CaptureOne();return true;}
        if(key==Keys.Escape){Close();return true;}
        int i=(int)key-(int)Keys.D1;
        if(i>=0 && i<4){Copy(i);return true;}
        return base.ProcessCmdKey(ref msg,key);
    }
    DataObject Payload(int i){
        var d=new DataObject();var item=slots[i];
        if(item is string[])d.SetData(DataFormats.FileDrop,((string[])item).Clone());
        else if(item is Image)d.SetImage((Image)item);
        else d.SetText((string)item);
        return d;
    }
    void ClearSlot(int i){
        var b=buttons[i];b.BackgroundImage=null;b.Text="Drop here or click to paste";b.ForeColor=Style.Muted;
        b.AccessibleName="Empty clip "+(i+1)+". Paste from clipboard";
        if(slots[i] is Image)((Image)slots[i]).Dispose();
        slots[i]=null;
        clear[i].Visible=paste[i].Visible=false;
        clean.Visible=Array.Exists(slots,x=>x!=null);
    }
    internal void Store(int i,IDataObject d){TryStore(i,d);}
    bool TryStore(int i,IDataObject d){
        if(i<0 || i>=slots.Length || d==null || IsDisposed)return Fail("Nothing to paste.");
        object value=null;string label="";
        try{
            if(d.GetDataPresent(DataFormats.FileDrop)){
                var paths=d.GetData(DataFormats.FileDrop) as string[];
                if(paths==null || paths.Length==0 || Array.Exists(paths,String.IsNullOrWhiteSpace))
                    return Fail("No file paths found.");
                label=paths.Length==1?Path.GetFileName(paths[0]):paths.Length+" items";
                if(String.IsNullOrEmpty(label))label=paths[0];
                value=paths.Clone();
            }else if(d.GetDataPresent(DataFormats.Bitmap)){
                var image=d.GetData(DataFormats.Bitmap) as Image;
                if(image==null || (long)image.Width*image.Height>16000000)
                    return Fail("Choose an image up to 16 megapixels.");
                value=new Bitmap(image);
            }else if(d.GetDataPresent(DataFormats.UnicodeText)){
                string text=d.GetData(DataFormats.UnicodeText) as string;
                if(String.IsNullOrEmpty(text))return Fail("Nothing to paste.");
                if(text.Length>2000000)return Fail("Select fewer than two million characters.");
                value=text;
                label=(text.Length>50?text.Substring(0,47)+"...":text).Replace('\r',' ').Replace('\n',' ').Replace('\t',' ');
                if(String.IsNullOrWhiteSpace(label))label=text.Length+" characters";
            }else return Fail("Choose text, files or an image.");
        }catch(Exception){return Fail("Cannot read this item. Your clips are unchanged.");}
        // Commit only once the source has been validated and copied.
        ClearSlot(i);slots[i]=value;
        var b=buttons[i];b.Text=label;b.BackgroundImage=value as Image;b.ForeColor=Style.Ink;
        b.AccessibleName="Copy clip "+(i+1)+(value is Image?" image":value is string[]?" file selection":" text");
        clear[i].Visible=paste[i].Visible=clean.Visible=true;
        status.Text=value is string[]?"Saved file paths only. Keep the originals in place.":
            "Saved clip "+(i+1)+". Click to copy or drag to another app.";
        return true;
    }
    bool Fail(string message){status.Text=message;return false;}
    protected override void Dispose(bool disposing){
        if(disposing)for(int i=0;i<4;i++){
            if(buttons[i]!=null && !buttons[i].IsDisposed){buttons[i].BackgroundImage=null;buttons[i].Text="";}
            if(slots[i] is Image)((Image)slots[i]).Dispose();
            slots[i]=null;
        }
        base.Dispose(disposing);
    }
}
