using System;
using System.Windows.Forms;
class Smoke {
 static void Send(Pad pad,string method,MouseButtons button){
    typeof(Control).GetMethod(method,System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)
        .Invoke(pad,new object[]{new MouseEventArgs(button,1,120,65,120)});
 }
 [STAThread] static void Main(){
 Application.EnableVisualStyles();
 using(var f=(Form)Activator.CreateInstance(typeof(Flick),true)){
 f.Bounds=new System.Drawing.Rectangle(0,0,13,208);
 using(var b=new System.Drawing.Bitmap(13,208)) f.DrawToBitmap(b,f.ClientRectangle);
 Console.WriteLine("Strip: "+f.Width+" x "+f.Height);
 if(f.Width!=13) throw new Exception();
 Application.DoEvents();
 }
 using(var editor=new Studio(new Settings())){
 editor.StartPosition=FormStartPosition.Manual; editor.Location=new System.Drawing.Point(-30000,-30000);editor.ShowInTaskbar=false;editor.Show();Application.DoEvents();
 var picker=(ComboBox)Array.Find(System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Cast<Control>(editor.Controls)),x=>x is ComboBox);
 if(picker==null || picker.Items.Count<6)throw new Exception("Missing profiles");
 for(int i=picker.Items.Count-1;i>=0;i--){picker.SelectedIndex=i;Application.DoEvents();}
 Console.WriteLine("Checked "+picker.Items.Count+" profile views");
 using(var img=new System.Drawing.Bitmap(editor.Width,editor.Height)){
 editor.DrawToBitmap(img,new System.Drawing.Rectangle(0,0,img.Width,img.Height));
 if(Environment.GetEnvironmentVariable("FLICK_TEST_RENDER")=="1")img.Save("bin/Studio.png");
 }
 }
 using(var guide=new Guide(true)){
    guide.StartPosition=FormStartPosition.Manual;guide.Location=new System.Drawing.Point(-30000,-30000);
    guide.ShowInTaskbar=false;guide.Show();Application.DoEvents();
    using(var whole=new System.Drawing.Bitmap(guide.Width,guide.Height)){
        guide.DrawToBitmap(whole,new System.Drawing.Rectangle(System.Drawing.Point.Empty,whole.Size));
        if(Environment.GetEnvironmentVariable("FLICK_TEST_RENDER")=="1")whole.Save("bin/Guide.png");
    }
    var pad=System.Linq.Enumerable.Single(System.Linq.Enumerable.OfType<Pad>(guide.Controls));
    for(int i=0;i<4;i++){
        Send(pad,"OnMouseDown",MouseButtons.Right);
        for(int j=0;j<i;j++){
            Send(pad,"OnMouseDown",MouseButtons.Left);
            Send(pad,"OnMouseUp",MouseButtons.Left);
        }
        if(i<2)Send(pad,"OnMouseWheel",MouseButtons.None);
        Send(pad,"OnMouseUp",MouseButtons.Right);
        if(!System.Linq.Enumerable.Any(System.Linq.Enumerable.OfType<Label>(guide.Controls),l=>l.Text.StartsWith("Got it.")))throw new Exception("Guide step "+i);
        ((Button)guide.AcceptButton).PerformClick();
    }
    if(guide.Visible)throw new Exception("Guide completion failed");
    Console.WriteLine("Guide lifecycle OK");
 }
 using(var pocket=new Pocket()){
    var d=new DataObject();d.SetText("Flick sample");pocket.Store(0,d);
    if(!Array.Exists(System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Cast<Control>(pocket.Controls)),x=>x.Text=="Flick sample"))throw new Exception("Pocket");
 }
 using(var radar=new Radar()){
 radar.Bounds=new System.Drawing.Rectangle(-30000,-30000,280,280);
 radar.Profile=Profile.Defaults("brave");radar.Center=new System.Drawing.Point(140,140);radar.Zoom=1;
 radar.Ring=true;radar.Show();radar.Present();
 if(!radar.Painted)throw new Exception("No layered window");
 radar.Selection=Command.Close;radar.Present();
 if(!radar.Painted)throw new Exception("No layer update");
 radar.Hide();
 }
 using(var sheet=new System.Drawing.Bitmap(840,280)){
 using(var g=System.Drawing.Graphics.FromImage(sheet)){
 g.Clear(System.Drawing.Color.FromArgb(20,23,34));
 g.FillRectangle(System.Drawing.Brushes.White,280,0,280,280);
 for(int i=0;i<3;i++){
 var c=new[]{Command.None,Command.Open,Command.Close}[i];
 Glass.Draw(g,new System.Drawing.Point(140+i*280,140),1,Profile.Defaults("brave"),c);
 }
 }
 if(Environment.GetEnvironmentVariable("FLICK_TEST_RENDER")=="1")sheet.Save("bin/Compass.png");
 }
 Console.WriteLine("Tray and form lifecycle OK");
 }
}
