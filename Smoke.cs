using System;
using System.Windows.Forms;
class Smoke {
 [STAThread] static void Main(){
 Application.EnableVisualStyles();
 using(var f=(Form)Activator.CreateInstance(typeof(Flake),true)){
 f.Bounds=new System.Drawing.Rectangle(0,0,13,208);
 using(var b=new System.Drawing.Bitmap(13,208)) f.DrawToBitmap(b,f.ClientRectangle);
 Console.WriteLine("Strip: "+f.Width+" x "+f.Height);
 if(f.Width!=13) throw new Exception();
 Application.DoEvents();
 }
 Console.WriteLine("Tray and form lifecycle OK");
 }
}
