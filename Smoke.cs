using System;
using System.Windows.Forms;
class Smoke {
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
 using(var img=new System.Drawing.Bitmap(editor.Width,editor.Height)){
 editor.DrawToBitmap(img,new System.Drawing.Rectangle(0,0,img.Width,img.Height));
 if(Environment.GetEnvironmentVariable("FLICK_TEST_RENDER")=="1")img.Save("bin/Studio.png");
 }
 }
 Console.WriteLine("Tray and form lifecycle OK");
 }
}


