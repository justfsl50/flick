using System;
using System.Drawing;
using System.Windows.Forms;
using System.IO;
using System.Collections.Specialized;

sealed class Pocket : Form
{
    readonly Label status=new Label();
    readonly object[] slots=new object[4];
    readonly Button[] buttons=new Button[4];
    public Pocket(){
        Style.Dark(this);Text="Flick   /   Pocket";ClientSize=new Size(404,306);BackColor=Style.Paper;
        TopMost=true;FormBorderStyle=FormBorderStyle.FixedToolWindow;
        StartPosition=FormStartPosition.CenterScreen;Font=Style.Font(14,false);
        status.Bounds=new Rectangle(14,249,380,53);
        status.Text="Drop text, images or files here. Click to copy or drag out. Closing Pocket clears its contents.";
        Controls.Add(status);
        for(int j=0;j<4;j++){
            int i=j;var b=buttons[i]=new Button{Bounds=new Rectangle(14+(j%2)*191,14+(j/2)*116,184,78),
                Text="Drop here",BackColor=Style.Surface,ForeColor=Style.Ink,FlatStyle=FlatStyle.Flat,AllowDrop=true,
                AccessibleName="Pocket "+(i+1),BackgroundImageLayout=ImageLayout.Zoom,UseMnemonic=false};
            b.FlatAppearance.BorderColor=Style.Gray;
            b.DragEnter+=delegate(object sender,DragEventArgs e){
                if(e.Data.GetDataPresent(DataFormats.FileDrop)||e.Data.GetDataPresent(DataFormats.Bitmap)||e.Data.GetDataPresent(DataFormats.UnicodeText))
                    e.Effect=e.AllowedEffect&DragDropEffects.Copy;
            };
            b.DragDrop+=delegate(object sender,DragEventArgs e){Store(i,e.Data);};
            Point start=Point.Empty;bool moved=false;
            b.MouseDown+=delegate(object sender,MouseEventArgs e){start=e.Location;moved=false;};
            b.MouseMove+=delegate(object sender,MouseEventArgs e){
                if(e.Button==MouseButtons.Left && slots[i]!=null && !moved && (Math.Abs(e.X-start.X)+Math.Abs(e.Y-start.Y)>8)){
                    moved=true;b.DoDragDrop(Payload(i),DragDropEffects.Copy);
                }
            };
            b.Click+=delegate{
                if(moved||slots[i]==null)return;
                try{Clipboard.SetDataObject(Payload(i),true);status.Text="Copied pocket "+(i+1)+" to the clipboard.";}
                catch(Exception){status.Text="Clipboard busy. Try again.";}
            };
            Controls.Add(b);
            var paste=new Chip{Bounds=new Rectangle(b.Left,b.Bottom,115,33),Text="Paste here",BackColor=Style.Paper};
            paste.Click+=delegate{try{Store(i,Clipboard.GetDataObject());}catch(Exception){status.Text="Clipboard unavailable.";}};
            var clear=new Chip{Bounds=new Rectangle(b.Left+115,b.Bottom,69,33),Text="Clear",BackColor=Style.Paper};
            clear.Click+=delegate{ClearSlot(i);status.Text="Pocket cleared.";};Controls.Add(paste);Controls.Add(clear);
        }
    }
    DataObject Payload(int i){
        var d=new DataObject();var item=slots[i];
        if(item is string[])d.SetData(DataFormats.FileDrop,item);
        else if(item is Image)d.SetImage((Image)item);
        else d.SetText((string)item);
        return d;
    }
    void ClearSlot(int i){
        var b=buttons[i];b.BackgroundImage=null;b.Text="Drop here";
        if(slots[i] is Image)((Image)slots[i]).Dispose();slots[i]=null;
    }
    internal void Store(int i,IDataObject d){
        try{
            object value=null;string label="";
            if(d!=null && d.GetDataPresent(DataFormats.FileDrop)){
                var paths=(string[])d.GetData(DataFormats.FileDrop);
                label=paths.Length==1?Path.GetFileName(paths[0]):paths.Length+" files";value=paths;
            }else if(d!=null && d.GetDataPresent(DataFormats.Bitmap)){
                var image=(Image)d.GetData(DataFormats.Bitmap);
                if((long)image.Width*image.Height>16000000)throw new ArgumentException();
                value=new Bitmap(image);
            }else if(d!=null && d.GetDataPresent(DataFormats.UnicodeText)){
                string text=(string)d.GetData(DataFormats.UnicodeText);
                value=text;label=text.Length>50?text.Substring(0,47)+"...":text;
            }
            if(value==null)throw new ArgumentException();
            ClearSlot(i);slots[i]=value;buttons[i].Text=label;buttons[i].BackgroundImage=value as Image;
            status.Text="Saved in pocket "+(i+1)+". Click to copy or drag to another app.";
        }catch(Exception){status.Text="Use text, files or a bitmap up to 16 megapixels.";}
    }
    protected override void Dispose(bool disposing){
        if(disposing)for(int i=0;i<4;i++)if(slots[i] is Image){((Image)slots[i]).Dispose();slots[i]=null;}
        base.Dispose(disposing);
    }
}
