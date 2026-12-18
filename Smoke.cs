using System;
using System.Windows.Forms;
class Smoke {
 static void Send(Pad pad,string method,MouseButtons button){
    typeof(Control).GetMethod(method,System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)
        .Invoke(pad,new object[]{new MouseEventArgs(button,1,120,65,120)});
 }
 [STAThread] static void Main(){
 Application.EnableVisualStyles();
 var delay=new CompassDelay();
 var start=System.Drawing.Point.Empty;
 var end=new System.Drawing.Point(100,0);
 if(delay.Ready(1,0,299,start,start,1) || !delay.Ready(1,0,300,start,start,1) ||
    delay.Ready(2,500,799,start,end,1) || delay.Ready(2,500,1098,start,end,1) ||
    !delay.Ready(2,500,1099,start,end,1) ||
    !delay.Ready(3,Int32.MaxValue-100,Int32.MinValue+199,start,start,1))
    throw new Exception("Compass delay regression");
 using(var bmp=new System.Drawing.Bitmap(320,320))
 using(var surface=System.Drawing.Graphics.FromImage(bmp)){
    int total=0;
    foreach(var profile in new Settings().Profiles){
        foreach(var command in Gestures.Compass){
            Glass.Draw(surface,new System.Drawing.Point(160,160),1,profile,command);
            total++;
        }
    }
    foreach(var action in Profile.SystemActions){
        var profile=Profile.Defaults("@shell");profile.Map[1]=action;
        Glass.Draw(surface,new System.Drawing.Point(160,160),1,profile,Command.None);
        total++;
    }
    Console.WriteLine(total+" compass renders passed");
 }
 using(var f=(Form)Activator.CreateInstance(typeof(Flick),true)){
 f.Bounds=new System.Drawing.Rectangle(0,0,13,208);
 using(var b=new System.Drawing.Bitmap(13,208)) f.DrawToBitmap(b,f.ClientRectangle);
 Console.WriteLine("Strip: "+f.Width+" x "+f.Height);
 if(f.Width!=13) throw new Exception();
 Application.DoEvents();
 if(Environment.GetEnvironmentVariable("FLICK_BENCH")=="1"){
    using(var process=System.Diagnostics.Process.GetCurrentProcess())
    using(var timer=new Timer{Interval=30000}){
        {
            var warmup=System.Diagnostics.Stopwatch.StartNew();
            while(warmup.ElapsedMilliseconds<2000){Application.DoEvents();System.Threading.Thread.Sleep(20);}
        }
        var cpu=process.TotalProcessorTime;
        var watch=System.Diagnostics.Stopwatch.StartNew();
        timer.Tick+=delegate { timer.Stop(); Application.ExitThread(); };
        timer.Start();
        Application.Run();
        watch.Stop();process.Refresh();
        Console.WriteLine("Idle sample {0:F2}s, {1:F3}% of one core, working set {2:F1} MiB",
            watch.Elapsed.TotalSeconds,100*(process.TotalProcessorTime-cpu).TotalSeconds/watch.Elapsed.TotalSeconds,
            process.WorkingSet64/1048576.0);
        return;
    }
 }
 }
 var preferences=new Settings();
 using(var editor=new Studio(preferences)){
 editor.StartPosition=FormStartPosition.Manual; editor.Location=new System.Drawing.Point(-30000,-30000);editor.ShowInTaskbar=false;editor.Show();Application.DoEvents();
 foreach(var p in new Settings().Profiles){editor.Follow(p.App);Application.DoEvents();}
 editor.Follow("chrome");editor.Follow("Cursor");editor.Follow("brave");
 if(preferences.Find("chrome")!=null)throw new Exception("Unedited app persisted");
 editor.Follow("chrome");
 var inputs=(TextBox[])typeof(Studio).GetField("boxes",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(editor);
 if(inputs[1].Text!="Ctrl+T")throw new Exception("Browser defaults");
 inputs[1].Text="Ctrl+P";
 editor.Follow("Cursor");
 if(inputs[1].Text!="Ctrl+N" || preferences.Resolve("firefox","Window").Map[1]!="Ctrl+T")throw new Exception("Shared edit");
 editor.Follow("CHROME");
 if(inputs[1].Text!="Ctrl+P")throw new Exception("Lost custom gesture");
 editor.Follow("WindowsTerminal");
 if(inputs[3].Text!="")throw new Exception("Terminal close");
 editor.Follow("brave");
 Console.WriteLine("Automatic views and isolated overrides checked");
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
    for(int i=1;i<=4;i++){var item=new DataObject();item.SetText("Item "+i);pocket.Append(item);}
    if(!System.Linq.Enumerable.Any(System.Linq.Enumerable.OfType<Button>(pocket.Controls),x=>x.Text=="Item 3"))throw new Exception("Append failed");
    if(System.Linq.Enumerable.Any(System.Linq.Enumerable.OfType<Button>(pocket.Controls),x=>x.Text=="Item 4"))throw new Exception("Lost clip");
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
