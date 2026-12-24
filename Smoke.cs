using System;
using System.Windows.Forms;
using System.Runtime.InteropServices;
class Smoke {
 static void Send(Pad pad,string method,MouseButtons button,int y=140){
    typeof(Control).GetMethod(method,System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)
        .Invoke(pad,new object[]{new MouseEventArgs(button,1,120,y,120)});
 }
 [STAThread] static void Main(){
 Application.EnableVisualStyles();
 AppChecks.Run();SafetyChecks.Run();Flick.TestHeldTabs();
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
 using(var host=new Form())
 using(var bar=new MainMenu()){
    var file=new MenuItem("&File");
    file.MenuItems.Add(new MenuItem("&New",delegate{},Shortcut.CtrlN));
    file.MenuItems.Add(new MenuItem("Delete",delegate{},Shortcut.CtrlS));
    var group=new MenuItem("Nested");
    group.MenuItems.Add(new MenuItem("Find",delegate{},Shortcut.CtrlF));
    group.MenuItems.Add(new MenuItem("Close tab",delegate{},Shortcut.CtrlW){Enabled=false});
    file.MenuItems.Add(group);
    bar.MenuItems.Add(file);host.Menu=bar;
    var detected=Shortcuts.FromMenu(host.Handle,"Example",Profile.Defaults("@all"));
    if(detected.Map[1]!="Ctrl+N" || detected.Map[3]!="" || detected.Map[9]!="Ctrl+F")throw new Exception("Native menu detection");
    Console.WriteLine("Native menu checks passed");
 }
 if(Environment.GetEnvironmentVariable("FLICK_TEST_RENDER")=="1"){
    using(var host=new Form()){
        host.StartPosition=FormStartPosition.Manual;host.Location=new System.Drawing.Point(-30000,-30000);host.ShowInTaskbar=false;
        var strip=new MenuStrip();
        strip.Items.Add(new ToolStripMenuItem("Find"){AccessibleName="Find\tCtrl+F",ShortcutKeys=Keys.Control|Keys.F});
        host.Controls.Add(strip);host.Show();Application.DoEvents();
        Profile learned=null;
        using(var done=new System.Threading.ManualResetEvent(false)){
            Discovery.Request(host.Handle,System.Diagnostics.Process.GetCurrentProcess().Id,Profile.Defaults("Fixture"),
                delegate{return true;},delegate(Profile p){learned=p;done.Set();});
            var timer=System.Diagnostics.Stopwatch.StartNew();
            while(!done.WaitOne(10) && timer.ElapsedMilliseconds<2500)Application.DoEvents();
            if(learned==null || learned.Map[9]!="Ctrl+F")throw new Exception("UIA fixture failed");
            Console.WriteLine("Accessibility menu passed");
        }
    }
 }
 var automatic=new Settings();
 Array.Resize(ref automatic.Profiles,automatic.Profiles.Length+1);
 automatic.Profiles[automatic.Profiles.Length-1]=new Profile("CustomFixture",true,"|Ctrl+N|||||||||");
 using(var resetEditor=new Studio(automatic)){
    resetEditor.Follow("CustomFixture");resetEditor.ResetProfile();resetEditor.Follow("explorer");
    if(automatic.Find("CustomFixture")!=null || automatic.Context("CustomFixture","Window").App!="@all")
        throw new Exception("Reset must resume discovery");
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
 editor.Follow("ChatGPT");
 if(inputs[1].Text!="Ctrl+N")throw new Exception("ChatGPT defaults");
 foreach(var name in new[]{"brave","ChatGPT","Cursor"}){
    editor.Follow(name);
    string expected=name=="brave"?"New tab":name=="ChatGPT"?"New chat":"New file";
    if(preferences.Resolve(name,"Window").Label(Command.Open)!=expected)throw new Exception("App intent "+name);
 }
 editor.Follow("explorer");
 for(int n=0;n<3;n++){
    editor.Page(0,n);
    int count=0;
    foreach(Control control in editor.Controls)if(control is Row && control.Visible)count++;
    if(count!=(n==2?2:4))throw new Exception("Gesture tab count");
 }
 editor.Page(1);
 foreach(Control control in editor.Controls)if(control is Row && control.Visible)throw new Exception("Leaked settings row");
 editor.Page(2);
 RadioButton windowsFirstChoice=null, appFirstChoice=null;
 CheckBox trailChoice=null;
 Label plainScrollLabel=null, tappedScrollLabel=null;
 foreach(Control control in editor.Controls){
    if(control.AccessibleName=="Scroll order")
        foreach(RadioButton button in control.Controls){
            if(button.Text=="Windows first")windowsFirstChoice=button;
            else appFirstChoice=button;
        }
    if(control is CheckBox && control.Text.StartsWith("Show gesture trail"))trailChoice=(CheckBox)control;
    if(control is Label && control.Text.StartsWith("Hold right and scroll:"))plainScrollLabel=(Label)control;
    if(control is Label && control.Text.StartsWith("Hold right, tap left"))tappedScrollLabel=(Label)control;
 }
 if(windowsFirstChoice==null || appFirstChoice==null || trailChoice==null || plainScrollLabel==null || tappedScrollLabel==null ||
    !windowsFirstChoice.Checked || appFirstChoice.Checked || !plainScrollLabel.Text.EndsWith("Switch windows") || !trailChoice.Checked)
    throw new Exception("Missing or incorrect gesture preferences");
 appFirstChoice.Checked=true;
 trailChoice.Checked=false;
 if(preferences.WindowsFirst || preferences.Trails || windowsFirstChoice.Checked || !tappedScrollLabel.Text.EndsWith("Switch windows"))
    throw new Exception("Preference controls failed to update selection and gesture mappings");
 windowsFirstChoice.Checked=true;
 trailChoice.Checked=true;
 editor.Page(0);
 foreach(Control control in inputs[1].Parent.Controls){
    var button=control as Button;
    if(button!=null && button.AccessibleName=="Edit Up shortcut")button.PerformClick();
 }
 if(!inputs[1].Visible || !inputs[1].AccessibleDescription.Contains("Delete clears"))
    throw new Exception("Shortcut editor is missing keyboard access or local instructions");
 editor.Page(0);
 Console.WriteLine("Scroll order, trail preference and shortcut editor checked");
 Console.WriteLine("Automatic views and isolated overrides checked");
 if(Environment.GetEnvironmentVariable("FLICK_TEST_RENDER")=="1"){
    for(int n=1;n<=4;n++){
        editor.Page(n<3?n:0,n<3?0:n-2);
        Application.DoEvents();
        using(var pageImage=new System.Drawing.Bitmap(editor.Width,editor.Height)){
            editor.DrawToBitmap(pageImage,new System.Drawing.Rectangle(0,0,pageImage.Width,pageImage.Height));
            pageImage.Save("bin/Page"+n+".png");
        }
    }
    editor.Page(0);
 }
 using(var img=new System.Drawing.Bitmap(editor.Width,editor.Height)){
 editor.DrawToBitmap(img,new System.Drawing.Rectangle(0,0,img.Width,img.Height));
 if(Environment.GetEnvironmentVariable("FLICK_TEST_RENDER")=="1")img.Save("bin/Studio.png");
 }
 }
 foreach(bool windowsFirst in new[]{true,false})
 using(var guide=new Guide(windowsFirst)){
    guide.StartPosition=FormStartPosition.Manual;guide.Location=new System.Drawing.Point(-30000,-30000);
    guide.ShowInTaskbar=false;guide.Show();Application.DoEvents();
    if(windowsFirst && Environment.GetEnvironmentVariable("FLICK_TEST_RENDER")=="1"){
        using(var whole=new System.Drawing.Bitmap(guide.Width,guide.Height)){
            guide.DrawToBitmap(whole,new System.Drawing.Rectangle(System.Drawing.Point.Empty,whole.Size));
            whole.Save("bin/Guide.png");
        }
    }
    var pad=System.Linq.Enumerable.Single(System.Linq.Enumerable.OfType<Pad>(guide.Controls));
    if(guide.AcceptButton!=null || guide.CancelButton==null)throw new Exception("Guide initial controls");

    // Returning to the start should cancel a recognized drag.
    Send(pad,"OnMouseDown",MouseButtons.Right);
    Send(pad,"OnMouseMove",MouseButtons.Right,65);
    Send(pad,"OnMouseMove",MouseButtons.Right);
    Send(pad,"OnMouseUp",MouseButtons.Right);
    if(guide.AcceptButton!=null)throw new Exception("Guide return to start");

    Send(pad,"OnMouseDown",MouseButtons.Right);
    Send(pad,"OnMouseMove",MouseButtons.Right,65);
    pad.Capture=false;
    Send(pad,"OnMouseUp",MouseButtons.Right,65);
    if(guide.AcceptButton!=null)throw new Exception("Guide capture cancellation");

    Send(pad,"OnMouseDown",MouseButtons.Right);
    Send(pad,"OnMouseMove",MouseButtons.Right,65);
    if(guide.AcceptButton!=null)throw new Exception("Guide completed before release");
    Send(pad,"OnMouseUp",MouseButtons.Right,65);
    if(guide.AcceptButton==null)throw new Exception("Guide upward gesture");
    if(windowsFirst && Environment.GetEnvironmentVariable("FLICK_TEST_RENDER")=="1")
        using(var doneImage=new System.Drawing.Bitmap(guide.Width,guide.Height)){
            guide.DrawToBitmap(doneImage,new System.Drawing.Rectangle(System.Drawing.Point.Empty,doneImage.Size));
            doneImage.Save("bin/Done.png");
        }
    guide.AcceptButton.PerformClick();
    if(guide.Visible)throw new Exception("Guide completion failed");
 }
 using(var guide=new Guide(true)){
    guide.StartPosition=FormStartPosition.Manual;guide.Location=new System.Drawing.Point(-30000,-30000);
    guide.ShowInTaskbar=false;guide.Show();Application.DoEvents();
    guide.CancelButton.PerformClick();
    if(guide.Visible)throw new Exception("Guide skip failed");
 }
 Console.WriteLine("Guide practice, cancellation, completion and skip OK");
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
 radar.Show();radar.Present();
 if(!radar.Painted)throw new Exception("No layered window");
 radar.Selection=Command.Close;radar.Present();
 if(!radar.Painted)throw new Exception("No layer update");
 radar.StartTrail(start,false);
 if(radar.Track(end))throw new Exception("Trail drew despite motion being disabled");
 radar.StartTrail(start,true);
 if(!radar.Track(end) || radar.Track(end))throw new Exception("Trail failed to track pointer changes");
 radar.Selection=Command.None;radar.CancelOnRelease=true;radar.Present();
 if(!radar.Painted)throw new Exception("Cancellation cue failed to render");
 radar.Clear();
 if(radar.Visible || radar.Track(start))throw new Exception("Trail remained after compass dismissal");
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

sealed partial class Flick {
    static readonly System.Collections.Generic.List<ushort> capturedTabs=new System.Collections.Generic.List<ushort>();
    internal static void TestHeldTabs(){
        var size=Marshal.SizeOf(typeof(TabInput));
        if(size!=(IntPtr.Size==8?40:28) || Marshal.OffsetOf(typeof(TabInput),"data").ToInt32()!=IntPtr.Size)
            throw new Exception("Native INPUT layout");
        foreach(bool next in new[]{true,false}){
            var b=TabStep(next);
            if(b[0].data.vk!=17 || b[1].data.vk!=(next?34:33) || b[2].data.vk!=b[1].data.vk ||
               b[1].data.flags!=1 || b[2].data.flags!=3 || b[3].data.vk!=17 || b[3].data.flags!=2)
                throw new Exception("Tab shortcut batch");
        }
        // Drive the real wheel handler without an installed hook. Out-of-window
        // coordinates simulate an overlay. Smoke stops at the native input boundary.
        using(var test=new Flick()){
            test.clock.Stop();test.tray.Visible=false;test.anywhere.Checked=true;
            test.wheel.Checked=true;test.pause.Checked=false;
            var data=Marshal.AllocHGlobal(32);
            try{
                Marshal.WriteInt32(data,0,-30000);Marshal.WriteInt32(data,4,-30000);
                foreach(bool windowsFirst in new[]{false,true}){
                    test.target=GetForegroundWindow();
                    test.checkedWindow=test.target;test.checkedPid=0;test.eligible=true;
                    test.options.Preview=false;
                    capturedTabs.Clear();
                    test.active=Profile.Defaults("brave");
                    test.chord=new Chord(windowsFirst);
                    if(windowsFirst){test.chord.Tap(1,350);test.leftHeld=true;}
                    for(int i=0;i<100;i++){
                        Marshal.WriteInt32(data,8,(i%2==0?120:-120)<<16);
                        if(!test.HandleMouse(Wheel,data) || test.chord==null || test.chord.WindowMode)
                            throw new Exception("Wheel hold dropped at "+i);
                        if(i==0 && windowsFirst)test.HandleMouse(LeftUp,data);
                        test.HandleMouse(MoveMessage,data);
                    }
                    test.HandleMouse(RightUp,data);
                    if(test.chord!=null)throw new Exception("Release did not end scroll");
                    Application.DoEvents();
                    if(capturedTabs.Count!=100)throw new Exception("Lost tab dispatches: "+capturedTabs.Count);
                    for(int j=0;j<100;j++)if(capturedTabs[j]!=(j%2==0?33:34))throw new Exception("Tab order");
                    test.target=IntPtr.Zero;
                    test.QueueAction(Command.Next,false);
                    Application.DoEvents();
                    if(capturedTabs.Count!=100)throw new Exception("Stale target accepted");
                    test.generation++;
                }
                // Multi-notch deltas and micro-bounce tolerance.
                var wheelTest = new Gestures(0);
                if (wheelTest.ScrollSteps(-240) != -2 || wheelTest.ScrollSteps(360) != 3)
                    throw new Exception("Multi-notch scroll steps failed");
                if (wheelTest.ScrollSteps(50) != 0 || wheelTest.ScrollSteps(-5) != 0 || wheelTest.ScrollSteps(70) != 1)
                    throw new Exception("Touchpad micro-bounce dropped accumulated delta");
                // Explicit left-tap mode should tolerate hand drift before scrolling.
                var tapDrift = new Chord(true);
                tapDrift.Tap(10, 350);
                tapDrift.Move(90, 0, 56);
                if (tapDrift.ScrollSteps(-120) != -1 || tapDrift.WindowMode)
                    throw new Exception("Drift after left-tap broke tab scroll");
                // Horizontal wheel must be swallowed rather than cancelling an active chord.
                test.chord = new Chord(true);
                if (!test.HandleMouse(HorizontalWheel, data) || test.chord == null)
                    throw new Exception("HorizontalWheel cancelled active chord");
                test.chord = null;
                // All non-browser tab/chat scroll shortcuts must route cleanly via TrySendChord.
                foreach (var app in new[] { "Code", "explorer", "Claude", "slack", "idea64", "t3code" }) {
                    var prof = Profile.Defaults(app);
                    if (!TrySendChord(prof.Map[6]) || !TrySendChord(prof.Map[7]))
                        throw new Exception("TrySendChord failed for " + app);
                }
            }finally{Marshal.FreeHGlobal(data);}
        }
        using (var cue = new ModeCue()) {
            cue.ShowCue(new System.Drawing.Point(200, 200), new System.Drawing.Rectangle(0, 0, 800, 600), 1f, "Tabs", "Next tab", false);
            if (!cue.Visible) throw new Exception("ModeCue failed to show");
            cue.Hide();
        }
        Console.WriteLine("200 tab wheel events, multi-notch, HorizontalWheel, non-browser chords and ModeCue passed");
    }
}
