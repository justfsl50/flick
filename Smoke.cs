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
    editor.Page(3);
    Application.DoEvents();
    using(var aboutImg=new System.Drawing.Bitmap(editor.Width,editor.Height)){
        editor.DrawToBitmap(aboutImg,new System.Drawing.Rectangle(0,0,aboutImg.Width,aboutImg.Height));
        aboutImg.Save("bin/About.png");
    }
    editor.Follow("Antigravity");
    editor.Page(0,1);
    editor.Size=new System.Drawing.Size(1440,900);
    Application.DoEvents();
    using(var maxImg=new System.Drawing.Bitmap(editor.Width,editor.Height)){
        editor.DrawToBitmap(maxImg,new System.Drawing.Rectangle(0,0,maxImg.Width,maxImg.Height));
        maxImg.Save("bin/StudioMax.png");
    }
    editor.Size=new System.Drawing.Size(1056,739);
    editor.Follow("explorer");
    editor.Page(0);
 }
 if(!editor.MaximizeBox || editor.FormBorderStyle!=FormBorderStyle.Sizable)throw new Exception("Studio must be resizable and maximizable");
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
    // FileDrop, real Bitmap copy, and invalid inputs.
    var fileObj=new DataObject();fileObj.SetData(DataFormats.FileDrop,new[]{System.IO.Path.GetTempPath()+"demo.txt"});
    pocket.Store(0,fileObj);
    if(!System.Linq.Enumerable.Any(System.Linq.Enumerable.OfType<Button>(pocket.Controls),x=>x.Text=="demo.txt"))throw new Exception("Pocket FileDrop failed");
    using(var bmpClip=new System.Drawing.Bitmap(32,32)){
        var imgObj=new DataObject();imgObj.SetImage(bmpClip);
        pocket.Store(1,imgObj);
    }
    pocket.Store(2,null);
    pocket.Store(2,new DataObject());
    pocket.Store(2,new DataObject(DataFormats.UnicodeText,""));
    if(Environment.GetEnvironmentVariable("FLICK_TEST_RENDER")=="1"){
        pocket.StartPosition=FormStartPosition.Manual;pocket.Location=new System.Drawing.Point(-30000,-30000);pocket.ShowInTaskbar=false;
        pocket.Show();Application.DoEvents();
        using(var pImg=new System.Drawing.Bitmap(pocket.Width,pocket.Height)){
            pocket.DrawToBitmap(pImg,new System.Drawing.Rectangle(System.Drawing.Point.Empty,pImg.Size));
            pImg.Save("bin/Pocket.png");
        }
    }
 }
 Console.WriteLine("Pocket text, FileDrop, image and validation checks passed");
 // Settings XML SaveTo/LoadFrom roundtrip and out-of-range clamping.
 {
    string tmpXml=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"flick-smoke-"+Guid.NewGuid().ToString("N")+".xml");
    try{
        var saved=new Settings{WindowsFirst=false,Trails=false,Preview=false,Undo=false,DragThreshold=76,CompassDelayMs=120};
        saved.Find("brave").Map[1]="Ctrl+P";
        saved.SaveTo(tmpXml);
        var loaded=Settings.LoadFrom(tmpXml);
        if(loaded.WindowsFirst || loaded.Trails || loaded.Preview || loaded.Undo ||
           loaded.DragThreshold!=76 || loaded.CompassDelayMs!=120 || loaded.Find("brave").Map[1]!="Ctrl+P")
            throw new Exception("Settings XML roundtrip mismatch");
        string clampedXml=System.IO.File.ReadAllText(tmpXml).Replace("<DragThreshold>76</DragThreshold>","<DragThreshold>5</DragThreshold>").Replace("<CompassDelayMs>120</CompassDelayMs>","<CompassDelayMs>9999</CompassDelayMs>");
        System.IO.File.WriteAllText(tmpXml,clampedXml);
        var clamped=Settings.LoadFrom(tmpXml);
        if(clamped.DragThreshold!=32 || clamped.CompassDelayMs!=1000)throw new Exception("Settings clamping failed");
    }finally{if(System.IO.File.Exists(tmpXml))System.IO.File.Delete(tmpXml);}
    Console.WriteLine("Settings XML roundtrip and clamping passed");
 }
 // KeymapSync JSONC parsing, safety rules, and InstalledApps categorization.
 {
    if(KeymapSync.NormalizeChord("ctrl+shift+p")!="Ctrl+Shift+P" ||
       KeymapSync.NormalizeChord("control+pgdn")!="Ctrl+PageDown" ||
       KeymapSync.NormalizeChord("alt+left")!="Alt+Left" ||
       KeymapSync.NormalizeChord("ctrl+\\")!="Ctrl+\\" ||
       KeymapSync.NormalizeChord("ctrl+k ctrl+s")!=null ||
       KeymapSync.NormalizeChord("cmd+t")!=null ||
       KeymapSync.NormalizeChord("a")!=null)
        throw new Exception("KeymapSync.NormalizeChord failed");
    if(!KeymapSync.Supports("Code") || !KeymapSync.Supports("Cursor") || !KeymapSync.Supports("Zed") ||
       !KeymapSync.Supports("WindowsTerminal") || KeymapSync.Supports("chrome"))
        throw new Exception("KeymapSync.Supports mismatch");
    var vsc=Profile.Defaults("Code");
    string vscJson="[\n// comment with \"http://example.com\"\n/* block */\n"
        +"{ \"key\": \"ctrl+shift+j\", \"command\": \"workbench.action.files.newUntitledFile\" },\n"
        +"{ \"key\": \"ctrl+k\", \"command\": \"-workbench.action.showCommands\" },\n"
        +"{ \"key\": \"ctrl+q\", \"command\": \"workbench.action.closeActiveEditor\" },\n"
        +"{ \"key\": \"ctrl+enter\", \"command\": \"workbench.action.quickOpen\" },\n"
        +"{ \"key\": \"ctrl+alt+p\", \"command\": \"workbench.action.showCommands\" }\n]";
    if(!KeymapSync.ApplyVsCodeJson(vsc,vscJson) || vsc.Map[1]!="Ctrl+Shift+J" ||
       vsc.Map[3]!="Ctrl+W" || vsc.Map[8]!="Ctrl+Alt+P" || vsc.Map[9]!="Ctrl+P")
        throw new Exception("KeymapSync.ApplyVsCodeJson failed");
    var zed=Profile.Defaults("Zed");
    string zedJson="[{\"bindings\": {\"ctrl-shift-u\": \"workspace::NewFile\", \"ctrl-alt-right\": \"pane::ActivateNextItem\", \"ctrl-q\": \"pane::CloseActiveItem\"}}]";
    if(!KeymapSync.ApplyZedJson(zed,zedJson) || zed.Map[1]!="Ctrl+Shift+U" || zed.Map[7]!="Ctrl+Alt+Right" || zed.Map[3]!="Ctrl+W")
        throw new Exception("KeymapSync.ApplyZedJson failed");
    var wt=Profile.Defaults("WindowsTerminal");
    string wtJson="{\"actions\": [{\"action\": \"newTab\", \"keys\": \"ctrl+shift+y\"}, {\"command\": \"find\", \"keys\": \"ctrl+shift+g\"}, {\"command\": \"prevTab\", \"keys\": \"ctrl+enter\"}]}";
    if(!KeymapSync.ApplyTerminalJson(wt,wtJson) || wt.Map[1]!="Ctrl+Shift+Y" || wt.Map[9]!="Ctrl+Shift+G" || wt.Map[6]!="Ctrl+Shift+Tab")
        throw new Exception("KeymapSync.ApplyTerminalJson failed");
    KeymapSync.InvalidateCache();
    if(KeymapSync.HasCached("Code"))throw new Exception("KeymapSync.InvalidateCache failed");
    if(InstalledApps.Categorize("dia","Dia")!="Browser" ||
       InstalledApps.Categorize("Claude","Claude")!="AI / Agent" ||
       InstalledApps.Categorize("Antigravity","Antigravity")!="AI / Agent" ||
       InstalledApps.Categorize("Antigravity IDE","Antigravity IDE")!="IDE / Code" ||
       InstalledApps.Categorize("wezterm-gui","WezTerm")!="Terminal" ||
       InstalledApps.Categorize("Cursor","Cursor")!="IDE / Code" ||
       InstalledApps.Categorize("VideoEditor","Video Editor")=="IDE / Code" ||
       InstalledApps.Categorize("MyRandomApp","My Random App")!="Installed")
        throw new Exception("InstalledApps.Categorize failed");
    var legAnti=new Settings();
    legAnti.Find("Antigravity").Map="||Left desktop||||||Screenshot|Pocket|Clipboard history".Split('|');
    legAnti.Upgrade();
    if(legAnti.Find("Antigravity").Map[8]!="Ctrl+Shift+P" || legAnti.Find("Antigravity").Map[10]!="Ctrl+L")
        throw new Exception("Legacy Antigravity fallback upgrade failed");
    var aiSeed=InstalledApps.SuggestTemplate("UnknownAI","Unknown AI Chat");
    if(aiSeed.Map[3]!="" || Array.Exists(aiSeed.Map,k=>k.EndsWith("Enter",StringComparison.OrdinalIgnoreCase)) || aiSeed.Label(Command.Open)!="New chat")
        throw new Exception("InstalledApps.SuggestTemplate AI failed");
    var unkSeed=InstalledApps.SuggestTemplate("MyRandomApp","My Random App");
    if(unkSeed.Map[1]!="" || unkSeed.Map[3]!="")throw new Exception("InstalledApps.SuggestTemplate unknown failed");
    if(!Settings.IsBuiltIn("brave") || !Settings.IsBuiltIn("Code") || !Settings.IsBuiltIn("t3code") || Settings.IsBuiltIn("CustomUnknownApp123"))
        throw new Exception("Settings.IsBuiltIn failed");
    if(!Profile.SameMap(Profile.Defaults("brave").Map,Profile.Defaults("brave").Map) || Profile.SameMap(Profile.Defaults("brave").Map,Profile.Defaults("Code").Map))
        throw new Exception("Profile.SameMap failed");
    if(!Profile.Defaults("brave").IsDefaultMap())throw new Exception("Profile.IsDefaultMap failed");
    Console.WriteLine("KeymapSync, InstalledApps and Profile helper checks passed");
 }
 // Store build policy assertions (active when compiled with /define:FLICK_STORE).
#if FLICK_STORE
 {
    if(!Settings.IsStoreBuild)throw new Exception("FLICK_STORE must set Settings.IsStoreBuild");
    if(Settings.ConsumeInstallerSetupFlag())throw new Exception("Store build must return false from ConsumeInstallerSetupFlag");
    if(String.IsNullOrEmpty(Settings.ResolvedDataFolder()))throw new Exception("Store build ResolvedDataFolder returned empty");
    if(Settings.StartWithWindows())throw new Exception("Store build must not report StartWithWindows");
    Settings.SetStartWithWindows(true);
    if(Settings.StartWithWindows())throw new Exception("Store build must not write HKCU Run");
    using(var sf=(Form)Activator.CreateInstance(typeof(Flick),true)){
        var trayObj=(NotifyIcon)typeof(Flick).GetField("tray",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(sf);
        foreach(ToolStripItem item in trayObj.ContextMenuStrip.Items)
            if(item.Text!=null && item.Text.IndexOf("update",StringComparison.OrdinalIgnoreCase)>=0)
                throw new Exception("Store build tray menu must hide update check");
    }
    using(var st=new Studio(new Settings())){
        st.StartPosition=FormStartPosition.Manual;st.Location=new System.Drawing.Point(-30000,-30000);st.ShowInTaskbar=false;st.Show();st.Page(2);Application.DoEvents();
        bool sawNote=false;
        foreach(Control c in st.Controls){
            if(c is CheckBox && (c.Text.StartsWith("Check GitHub") || c.Text.StartsWith("Start with Windows")) && c.Visible)
                throw new Exception("Store build Studio must hide "+c.Text);
            if(c is Label && c.Text.StartsWith("Startup & updates are managed") && c.Visible)sawNote=true;
        }
        if(!sawNote)throw new Exception("Store build Studio must show Store startup note");
        st.Page(3);Application.DoEvents();
        bool sawStartupApps=false, sawStoreUpdates=false;
        foreach(Control c in st.Controls){
            if(c is Chip){
                if(c.Text=="Check for updates" && c.Visible)throw new Exception("Store build Studio must hide Check for updates");
                if(c.Text=="Startup Apps" && c.Visible)sawStartupApps=true;
                if(c.Text=="Microsoft Store" && c.Visible)sawStoreUpdates=true;
            }
        }
        if(!sawStartupApps || !sawStoreUpdates)throw new Exception("Store build Studio Page 3 must show Startup Apps and Microsoft Store buttons");
        if(Environment.GetEnvironmentVariable("FLICK_TEST_RENDER")=="1"){
            using(var aboutBmp=new System.Drawing.Bitmap(st.Width,st.Height)){
                st.DrawToBitmap(aboutBmp,new System.Drawing.Rectangle(0,0,aboutBmp.Width,aboutBmp.Height));
                aboutBmp.Save("bin/Store-About.png");
            }
        }
    }
    if(Environment.GetEnvironmentVariable("FLICK_TEST_RENDER")=="1"){
        try{
            Style.SetTheme(ThemeMode.Light);
            using(var stLight=new Studio(new Settings{Theme=ThemeMode.Light})){
                stLight.StartPosition=FormStartPosition.Manual;stLight.Location=new System.Drawing.Point(-30000,-30000);stLight.ShowInTaskbar=false;stLight.Show();
                stLight.Page(2);Application.DoEvents();
                using(var lightBmp=new System.Drawing.Bitmap(stLight.Width,stLight.Height)){
                    stLight.DrawToBitmap(lightBmp,new System.Drawing.Rectangle(0,0,lightBmp.Width,lightBmp.Height));
                    lightBmp.Save("bin/Store-Preferences-Light.png");
                }
            }
        }finally{
            Style.SetTheme(ThemeMode.Dark);
        }
    }
    Console.WriteLine("FLICK_STORE policy compliance checks passed");
 }
#endif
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
 radar.BeginReveal(1000,true);
 if(radar.Reveal>=0.5f || !radar.UpdateReveal(1060) || radar.Reveal<=0.5f || radar.Reveal>=1f)
     throw new Exception("Compass ease-out reveal curve regression");
 if(!radar.UpdateReveal(1120) || radar.Reveal!=1f || radar.UpdateReveal(1150))
     throw new Exception("Compass reveal did not settle cleanly");
 radar.Clear();
 if(radar.Visible || radar.Track(start) || radar.Reveal!=1f)throw new Exception("Trail remained after compass dismissal");
 }
 using(var sheet=new System.Drawing.Bitmap(900,310)){
 using(var g=System.Drawing.Graphics.FromImage(sheet)){
 g.Clear(System.Drawing.Color.FromArgb(18,18,22));
 using(var ink=new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(72,118,120,140)))
     for(int y=24;y<300;y+=22)g.FillRectangle(ink,20,y,240,7);
 g.FillRectangle(System.Drawing.Brushes.White,300,0,300,310);
 using(var lightInk=new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(198,202,214)))
     for(int y=24;y<300;y+=22)g.FillRectangle(lightInk,320,y,260,7);
 using(var grad=new System.Drawing.Drawing2D.LinearGradientBrush(new System.Drawing.Rectangle(600,0,300,310),
     System.Drawing.Color.FromArgb(38,34,58),System.Drawing.Color.FromArgb(20,19,28),45f))
     g.FillRectangle(grad,600,0,300,310);
 using(var gInk=new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(52,255,255,255)))
     for(int y=24;y<300;y+=22)g.FillRectangle(gInk,620,y,240,7);
 g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
 try{
 // Panel 1: Dark IDE + live upward violet tether behind glass pulling into "New file"
 Style.SetTheme(ThemeMode.Dark);
 using(var t1=new System.Drawing.Pen(System.Drawing.Color.FromArgb(185,139,116,255),2.8f){StartCap=System.Drawing.Drawing2D.LineCap.Round,EndCap=System.Drawing.Drawing2D.LineCap.Round})
     g.DrawLine(t1,150,140,150,70);
 using(var h1=new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(100,139,116,255)))g.FillEllipse(h1,142,62,16,16);
 g.FillEllipse(System.Drawing.Brushes.White,146,66,8,8);
 Glass.Draw(g,new System.Drawing.Point(150,140),1,Profile.Defaults("Code"),Command.Open,false);
 Glass.DrawHintPill(g,150,228,1,"VS Code  \u00B7  E assign");
 // Panel 2: Light page + live downward deep-violet tether behind glass pulling into "Close"
 Style.SetTheme(ThemeMode.Light);
 using(var t2=new System.Drawing.Pen(System.Drawing.Color.FromArgb(185,103,73,230),2.8f){StartCap=System.Drawing.Drawing2D.LineCap.Round,EndCap=System.Drawing.Drawing2D.LineCap.Round})
     g.DrawLine(t2,450,140,450,210);
 using(var h2=new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(88,103,73,230)))g.FillEllipse(h2,442,202,16,16);
 using(var b2=new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(20,20,26)))g.FillEllipse(b2,446,206,8,8);
 Glass.Draw(g,new System.Drawing.Point(450,140),1,Profile.Defaults("brave"),Command.Close,false);
 Glass.DrawHintPill(g,450,228,1,"Brave  \u00B7  E assign");
 // Panel 3: Sparse app + unassigned Left slot showing "+ Assign / press E"
 Style.SetTheme(ThemeMode.Dark);
 var sparse=new Profile("MyApp",true,"|Ctrl+T||Ctrl+W|||||||");
 Glass.Draw(g,new System.Drawing.Point(750,140),1,sparse,Command.Back,false);
 Glass.DrawHintPill(g,750,228,1,"MyApp  \u00B7  E assign");
 }finally{
 Style.SetTheme(ThemeMode.Dark);
 }
 }
 if(Environment.GetEnvironmentVariable("FLICK_TEST_RENDER")=="1")sheet.Save("bin/Compass.png");
 }
 // Quick Setup controls render & toggle test.
 using(var qs=new Guide(true,56,true,true)){
     qs.StartPosition=FormStartPosition.Manual;qs.Location=new System.Drawing.Point(-30000,-30000);
     qs.ShowInTaskbar=false;qs.Show();Application.DoEvents();
     if(!qs.ShowAtLaunch)throw new Exception("QuickSetup initial ShowAtLaunch");
     if(Environment.GetEnvironmentVariable("FLICK_TEST_RENDER")=="1"){
         using(var qsBmp=new System.Drawing.Bitmap(qs.Width,qs.Height)){
             qs.DrawToBitmap(qsBmp,new System.Drawing.Rectangle(System.Drawing.Point.Empty,qsBmp.Size));
             qsBmp.Save("bin/QuickSetup.png");
         }
     }
     var cb=System.Linq.Enumerable.Single(System.Linq.Enumerable.OfType<CheckBox>(qs.Controls));
     cb.Checked=false;
     if(qs.ShowAtLaunch)throw new Exception("QuickSetup checkbox did not clear ShowAtLaunch");
     qs.CancelButton.PerformClick();
 }
 // QuickAssign formatting, isolation, and render test.
 if(QuickAssign.FormatKeyEvent(new KeyEventArgs(Keys.Control|Keys.Shift|Keys.B))!="Ctrl+Shift+B" ||
    QuickAssign.FormatKeyEvent(new KeyEventArgs(Keys.F11))!="F11" ||
    QuickAssign.FormatKeyEvent(new KeyEventArgs(Keys.Alt|Keys.Left))!="Alt+Left" ||
    QuickAssign.FormatKeyEvent(new KeyEventArgs(Keys.E))!=null)
     throw new Exception("QuickAssign.FormatKeyEvent mismatch");
 var qaSettings=new Settings();
 string origAllUp=qaSettings.Find("@all").Map[1];
 using(var qa=new QuickAssign(qaSettings,"MyQuickApp",qaSettings.Find("@all"),Command.Open,new System.Drawing.Point(500,400),new System.Drawing.Rectangle(0,0,1280,720))){
     qa.StartPosition=FormStartPosition.Manual;qa.Location=new System.Drawing.Point(-30000,-30000);
     qa.ShowInTaskbar=false;qa.Show();Application.DoEvents();
     var kb=System.Linq.Enumerable.Single(System.Linq.Enumerable.OfType<TextBox>(qa.Controls));
     kb.Text="Ctrl+Shift+K";
     Application.DoEvents();
     if(Environment.GetEnvironmentVariable("FLICK_TEST_RENDER")=="1"){
         using(var qaBmp=new System.Drawing.Bitmap(qa.Width,qa.Height)){
             qa.DrawToBitmap(qaBmp,new System.Drawing.Rectangle(System.Drawing.Point.Empty,qaBmp.Size));
             qaBmp.Save("bin/QuickAssign.png");
         }
     }
     var saveChip=System.Linq.Enumerable.Single(System.Linq.Enumerable.Where(System.Linq.Enumerable.OfType<Chip>(qa.Controls),c=>c.Primary));
     typeof(Control).GetMethod("OnClick",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(saveChip,new object[]{EventArgs.Empty});
     if(!qa.Saved)throw new Exception("QuickAssign failed to save");
 }
 var qaCreated=qaSettings.Find("MyQuickApp");
 if(qaCreated==null || qaCreated.Map[1]!="Ctrl+Shift+K" || qaSettings.Find("@all").Map[1]!=origAllUp)
     throw new Exception("QuickAssign did not isolate custom app profile");
 // ShowSetupAtLaunch XML roundtrip check.
 var rtPath=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"flick-setup-rt-"+Guid.NewGuid().ToString("N")+".xml");
 try{
     var rt=new Settings{ShowSetupAtLaunch=true,GuideSeen=true};
     rt.SaveTo(rtPath);
     var loaded=Settings.LoadFrom(rtPath);
     if(!loaded.ShowSetupAtLaunch || !loaded.GuideSeen)throw new Exception("ShowSetupAtLaunch XML roundtrip failed");
 }finally{if(System.IO.File.Exists(rtPath))System.IO.File.Delete(rtPath);}
 // Multi-DPI Glass.Draw sanity checks (1.0x, 1.25x, 1.5x, 2.0x).
 foreach(float z in new[]{1f,1.25f,1.5f,2f})
 using(var dpiBmp=new System.Drawing.Bitmap((int)(220*z),(int)(220*z)))
 using(var g=System.Drawing.Graphics.FromImage(dpiBmp)){
     Glass.Draw(g,new System.Drawing.Point(dpiBmp.Width/2,dpiBmp.Height/2),z,Profile.Defaults("t3code"),Command.Open,false);
     Glass.Draw(g,new System.Drawing.Point(dpiBmp.Width/2,dpiBmp.Height/2),z,Profile.Defaults("brave"),Command.None,true);
 }
 // v1.10.0 regression checks: exclusions, timed pause, hotkey config, backup retention, strict validation.
 {
     var exCfg=new Settings();
     if(!exCfg.AddExcluded("blender.exe") || !exCfg.IsExcluded("BLENDER") || exCfg.Context("blender","GHOST_WindowClass")!=null)
         throw new Exception("Per-app exclusion failed");
     if(exCfg.AddExcluded("keepass") || exCfg.RemoveExcluded("keepass") || !exCfg.IsExcluded("keepass"))
         throw new Exception("Built-in safety exclusion was weakened");
     if(!exCfg.RemoveExcluded("blender") || exCfg.IsExcluded("blender"))
         throw new Exception("Removing user exclusion failed");

     uint hkM, hkVk;
     if(!Settings.ParseHotKey("Ctrl+Alt+F",out hkM,out hkVk) || hkM!=3 || hkVk!=(uint)'F')
         throw new Exception("ParseHotKey failed for Ctrl+Alt+F");
     if(!Settings.ParseHotKey("Ctrl+Shift+F12",out hkM,out hkVk) || hkM!=6 || hkVk!=123)
         throw new Exception("ParseHotKey failed for Ctrl+Shift+F12");
     foreach(string bad in new[]{"","F","Ctrl+","Ctrl+Ctrl+F","Win+F","Ctrl+Space"})
         if(Settings.ParseHotKey(bad,out hkM,out hkVk))throw new Exception("ParseHotKey accepted invalid: "+bad);

     if(Flick.FormatRemaining(TimeSpan.FromSeconds(30))!="<1m" ||
        Flick.FormatRemaining(TimeSpan.FromMinutes(15))!="15m" ||
        Flick.FormatRemaining(TimeSpan.FromMinutes(60))!="1h" ||
        Flick.FormatRemaining(TimeSpan.FromMinutes(75))!="1h 15m")
         throw new Exception("FormatRemaining formatting mismatch");

     if(Style.AppIconPaused==null)throw new Exception("AppIconPaused was null");

     Flick.TestV110();

     string tmpDir=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"flick-v110-test-"+Guid.NewGuid().ToString("N"));
     System.IO.Directory.CreateDirectory(tmpDir);
     try{
         string mainXml=System.IO.Path.Combine(tmpDir,"settings.xml");
         var cfg=new Settings{GuideSeen=true,ShowSetupAtLaunch=true,QuickAssignHotkey="Ctrl+Shift+Q"};
         cfg.AddExcluded("godot");
         cfg.SaveTo(mainXml);
         var loaded=Settings.LoadFrom(mainXml);
         if(loaded.QuickAssignHotkey!="Ctrl+Shift+Q" || !loaded.IsUserExcluded("godot"))
             throw new Exception("v1.10.0 XML roundtrip failed");

         // Rapid backups with zero sleep produce 5 unique retained backup files (no same-ms overwrite).
         for(int i=0;i<7;i++){
             string b=Settings.CreateBackup(mainXml);
             if(String.IsNullOrEmpty(b) || !System.IO.File.Exists(b))throw new Exception("CreateBackup returned missing file");
         }
         int backupCount=System.IO.Directory.GetFiles(tmpDir,"settings.backup-*.xml").Length;
         if(backupCount!=5)throw new Exception("Expected 5 retained backups, got "+backupCount);

         // Backup failure and recovery: exclusive lock on settings.xml must abort Import, Reset, and CommitWithBackup.
         string origContent=System.IO.File.ReadAllText(mainXml);
         string importSrc=System.IO.Path.Combine(tmpDir,"import-valid.xml");
         var importCfg=new Settings{GuideSeen=true,ShowSetupAtLaunch=false,QuickAssignHotkey="Ctrl+Alt+K",WindowsFirst=false};
         importCfg.AddExcluded("obs64");
         importCfg.SaveTo(importSrc);

         var liveCopy=Settings.LoadFrom(mainXml);
         using(var testStudio=new Studio(liveCopy)){
             // Lock settings.xml with FileShare.None so File.Copy inside CreateBackup fails.
             using(var lockStream=new System.IO.FileStream(mainXml,System.IO.FileMode.Open,System.IO.FileAccess.ReadWrite,System.IO.FileShare.None)){
                 string bp, err;
                 if(testStudio.ApplyImportFrom(importSrc,mainXml,out bp,out err) || String.IsNullOrEmpty(err))
                     throw new Exception("ApplyImportFrom succeeded despite locked backup source");
                 if(liveCopy.QuickAssignHotkey!="Ctrl+Shift+Q" || !liveCopy.IsUserExcluded("godot") || liveCopy.IsUserExcluded("obs64"))
                     throw new Exception("ApplyImportFrom mutated in-memory settings after backup failure");

                 if(testStudio.ApplyReset(mainXml,out bp,out err) || String.IsNullOrEmpty(err))
                     throw new Exception("ApplyReset succeeded despite locked backup source");
                 if(liveCopy.QuickAssignHotkey!="Ctrl+Shift+Q" || !liveCopy.IsUserExcluded("godot"))
                     throw new Exception("ApplyReset mutated in-memory settings after backup failure");

                 bool commitFailed=false;
                 try{Settings.CommitWithBackup(mainXml,importCfg,out bp);}catch(System.IO.IOException){commitFailed=true;}
                 if(!commitFailed)throw new Exception("CommitWithBackup succeeded despite backup failure");
             }
             if(System.IO.File.ReadAllText(mainXml)!=origContent)
                 throw new Exception("settings.xml was modified despite backup failure");

             // Recovery after lock released: CommitWithBackup and ApplyImportFrom both succeed.
             string okBackup, okErr;
             if(!testStudio.ApplyImportFrom(importSrc,mainXml,out okBackup,out okErr) || String.IsNullOrEmpty(okBackup) || !System.IO.File.Exists(okBackup))
                 throw new Exception("ApplyImportFrom recovery failed: "+okErr);
             if(liveCopy.QuickAssignHotkey!="Ctrl+Alt+K" || !liveCopy.IsUserExcluded("obs64"))
                 throw new Exception("ApplyImportFrom did not apply imported snapshot after backup succeeded");

             string commitXml=System.IO.Path.Combine(tmpDir,"commit-test.xml");
             cfg.SaveTo(commitXml);
             string commitBackup;
             Settings.CommitWithBackup(commitXml,importCfg,out commitBackup);
             if(String.IsNullOrEmpty(commitBackup) || !System.IO.File.Exists(commitBackup))
                 throw new Exception("CommitWithBackup did not create verified backup");
             var committed=Settings.LoadFrom(commitXml);
             if(committed.QuickAssignHotkey!="Ctrl+Alt+K" || !committed.IsUserExcluded("obs64"))
                 throw new Exception("CommitWithBackup did not persist new settings");

             // Save failure preservation: writing to a directory path fails without corrupting settings.xml.
             string dirTarget=System.IO.Path.Combine(tmpDir,"dir-as-file");
             System.IO.Directory.CreateDirectory(dirTarget);
             bool saveFailed=false;
             try{importCfg.SaveTo(dirTarget);}catch(Exception){saveFailed=true;}
             if(!saveFailed)throw new Exception("SaveTo unexpectedly succeeded targeting a directory");
             if(System.IO.File.Exists(dirTarget+".tmp"))throw new Exception("SaveTo leaked temp file after failure");
             if(String.IsNullOrEmpty(Settings.ResolvedDataFolder()) || (!Settings.IsStoreBuild && Settings.ResolvedDataFolder()!=Settings.DataFolder))
                 throw new Exception("ResolvedDataFolder mismatch");
             if(System.IO.File.ReadAllText(mainXml)!=origContent)
                 throw new Exception("settings.xml changed before explicit commit");
         }

         // Strict import validation rejects invalid @shell/scroll/browser/hotkey entries.
         var badShell=new Settings();
         badShell.Find("@shell").Map[1]="Ctrl+T";
         string badShellPath=System.IO.Path.Combine(tmpDir,"bad-shell.xml");
         badShell.SaveTo(badShellPath);
         bool rejected=false;try{Settings.LoadFrom(badShellPath);}catch(System.IO.InvalidDataException){rejected=true;}
         if(!rejected)throw new Exception("LoadFrom accepted non-system @shell action");

         var badScroll=new Settings();
         badScroll.Find("brave").Map[6]="Next window";
         string badScrollPath=System.IO.Path.Combine(tmpDir,"bad-scroll.xml");
         badScroll.SaveTo(badScrollPath);
         rejected=false;try{Settings.LoadFrom(badScrollPath);}catch(System.IO.InvalidDataException){rejected=true;}
         if(!rejected)throw new Exception("LoadFrom accepted window action in scroll slot");

         var badHk=new Settings{QuickAssignHotkey="InvalidOnly"};
         string badHkPath=System.IO.Path.Combine(tmpDir,"bad-hk.xml");
         badHk.SaveTo(badHkPath);
         rejected=false;try{Settings.LoadFrom(badHkPath);}catch(System.IO.InvalidDataException){rejected=true;}
         if(!rejected)throw new Exception("LoadFrom accepted invalid QuickAssignHotkey");

         // Real v1.9.2 XML compatibility: missing ExcludedApps, QuickAssignHotkey, ShowSetupAtLaunch.
         string v192Xml=System.IO.File.ReadAllText(mainXml);
         v192Xml=System.Text.RegularExpressions.Regex.Replace(v192Xml,@"<QuickAssignHotkey>.*?</QuickAssignHotkey>","");
         v192Xml=System.Text.RegularExpressions.Regex.Replace(v192Xml,@"<ShowSetupAtLaunch>.*?</ShowSetupAtLaunch>","");
         v192Xml=System.Text.RegularExpressions.Regex.Replace(v192Xml,@"<ExcludedApps>.*?</ExcludedApps>","",System.Text.RegularExpressions.RegexOptions.Singleline);
         v192Xml=v192Xml.Replace("<WindowsFirst>true</WindowsFirst>","<WindowsFirst>false</WindowsFirst>");
         v192Xml=v192Xml.Replace("<DragThreshold>56</DragThreshold>","<DragThreshold>76</DragThreshold>");
         string v192Path=System.IO.Path.Combine(tmpDir,"v192-settings.xml");
         System.IO.File.WriteAllText(v192Path,v192Xml);
         var v192Loaded=Settings.LoadFrom(v192Path);
         if(v192Loaded.QuickAssignHotkey!=Settings.DefaultQuickAssignHotkey ||
            v192Loaded.ExcludedApps==null || v192Loaded.ExcludedApps.Length!=0 ||
            v192Loaded.ShowSetupAtLaunch || !v192Loaded.GuideSeen ||
            v192Loaded.WindowsFirst || v192Loaded.DragThreshold!=76)
             throw new Exception("v1.9.2 settings compatibility failed");
     }finally{
         if(System.IO.Directory.Exists(tmpDir))System.IO.Directory.Delete(tmpDir,true);
     }

     // Repeated operational stress: gestures, profile switching, exclusions, pause/resume, Studio open/close.
     {
         var stressCfg=new Settings();
         string[] apps={"brave","code","cursor","explorer","windowsterminal","chatgpt","claude","kiro","Antigravity","obsidian","discord","spotify","notion","notepad","@shell"};
         for(int i=0;i<200;i++){
             var ch=new Chord(i%2==0);
             ch.Move(0,-80,56);
             if(ch.Finish(0,-80,56)!=Command.Open)throw new Exception("Stress gesture recognition mismatch");
             ch.Move(0,0,56);
             if(!ch.ReturnedToOrigin(0,0,56))throw new Exception("Stress cancel detection mismatch");
             string app=apps[i%apps.Length];
             if(app!="@shell"){
                 stressCfg.AddExcluded(app);
                 if(!stressCfg.IsExcluded(app))throw new Exception("Stress exclusion add failed");
                 stressCfg.RemoveExcluded(app);
                 if(stressCfg.IsExcluded(app))throw new Exception("Stress exclusion remove failed");
             }
         }
         int opened=0;
         for(int i=0;i<12;i++){
             using(var st=new Studio(new Settings())){
                 st.CreateControl();
                 st.Follow(apps[i%apps.Length]);
                 st.Page(i%4);
                 opened++;
             }
         }
         if(opened!=12)throw new Exception("Studio stress loop incomplete");
     }

     // Multi-DPI Studio layout checks (100%, 125%, 150%, 200%): verify zero out-of-bounds controls and zero overlaps.
     {
         bool doRender=Environment.GetEnvironmentVariable("FLICK_TEST_RENDER")=="1";
         foreach(float s in new[]{1.0f,1.25f,1.5f,2.0f}){
             using(var dpiStudio=new Studio(new Settings())){
                 dpiStudio.CreateControl();
                 var fakeScreen=new System.Drawing.Rectangle(0,0,(int)(1920*Math.Max(1f,s)),(int)(1080*Math.Max(1f,s)));
                 dpiStudio.ApplyUiScale(s,fakeScreen);
                 int pct=(int)Math.Round(s*100);
                 foreach(int p in new[]{0,1,2,3}){
                     dpiStudio.Page(p);
                     var vis=new System.Collections.Generic.List<Control>();
                     foreach(Control c in dpiStudio.Controls){
                         if(!c.Visible)continue;
                         if(c.Width<=0 || c.Height<=0 || c.Left<0 || c.Top<0 || c.Right>dpiStudio.ClientSize.Width+2 || c.Bottom>dpiStudio.ClientSize.Height+2)
                             throw new Exception("DPI "+pct+"% page "+p+" control out of bounds: "+c.GetType().Name+" '"+c.Text+"' "+c.Bounds+" in "+dpiStudio.ClientSize);
                         vis.Add(c);
                     }
                     for(int a=0;a<vis.Count;a++){
                         for(int b=a+1;b<vis.Count;b++){
                             if(vis[a].Bounds.IntersectsWith(vis[b].Bounds))
                                 throw new Exception("DPI "+pct+"% page "+p+" overlap: "+vis[a].GetType().Name+" '"+vis[a].Text+"' "+vis[a].Bounds+" vs "+vis[b].GetType().Name+" '"+vis[b].Text+"' "+vis[b].Bounds);
                         }
                     }
                 }
                 // Also verify cramped 1024x768 viewport never lets content overlap the sidebar.
                 dpiStudio.ApplyUiScale(s,new System.Drawing.Rectangle(0,0,1024,768));
                 dpiStudio.Page(3);
                 dpiStudio.AssertContentClearOfSidebar(pct);
                 if(doRender){
                     dpiStudio.ApplyUiScale(s,fakeScreen);
                     dpiStudio.StartPosition=FormStartPosition.Manual;
                     dpiStudio.Location=new System.Drawing.Point(0,0);
                     dpiStudio.Page(3);
                     dpiStudio.Show();
                     Application.DoEvents();
                     using(var b=new System.Drawing.Bitmap(dpiStudio.Width,dpiStudio.Height)){
                         dpiStudio.DrawToBitmap(b,new System.Drawing.Rectangle(0,0,b.Width,b.Height));
                         b.Save("bin/About-"+pct+".png");
                     }
                     if(pct==150 || pct==200){
                         dpiStudio.Page(0);
                         Application.DoEvents();
                         using(var b=new System.Drawing.Bitmap(dpiStudio.Width,dpiStudio.Height)){
                             dpiStudio.DrawToBitmap(b,new System.Drawing.Rectangle(0,0,b.Width,b.Height));
                             b.Save("bin/Studio-"+pct+".png");
                         }
                     }
                     dpiStudio.Hide();
                 }
             }
         }
     }
     Console.WriteLine("v1.10.0 exclusions, timed pause, hotkey, backup failure/recovery, v1.9.2 compat, stress, and 100-200% DPI checks passed");
 }
 // Quiet Precision theme, keyboard shortcut, and Light-mode render checks.
 {
     try{
         string themeTmp=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"flick-theme-"+Guid.NewGuid().ToString("N")+".xml");
         try{
             foreach(ThemeMode tm in new[]{ThemeMode.Light,ThemeMode.Dark,ThemeMode.System}){
                 var ts=new Settings{Theme=tm};
                 ts.SaveTo(themeTmp);
                 var tl=Settings.LoadFrom(themeTmp);
                 if(tl.Theme!=tm)throw new Exception("Settings.Theme XML roundtrip mismatch for "+tm);
             }
             var lightSaved=new Settings{Theme=ThemeMode.Light};
             lightSaved.SaveTo(themeTmp);
             string noThemeXml=System.Text.RegularExpressions.Regex.Replace(System.IO.File.ReadAllText(themeTmp),@"<Theme>.*?</Theme>","");
             System.IO.File.WriteAllText(themeTmp,noThemeXml);
             var compatLoaded=Settings.LoadFrom(themeTmp);
             if(compatLoaded.Theme!=ThemeMode.System)throw new Exception("Missing <Theme> XML did not default to ThemeMode.System");
         }finally{
             if(System.IO.File.Exists(themeTmp))System.IO.File.Delete(themeTmp);
         }

         Style.SetTheme(ThemeMode.Light);
         if(!Style.IsLight || Style.Paper.GetBrightness()<=0.85f || Style.Ink.GetBrightness()>=0.2f)
             throw new Exception("Quiet Precision Light theme luminance check failed");
         Style.SetTheme(ThemeMode.Dark);
         if(Style.IsLight || Style.Theme!=ThemeMode.Dark || Style.Paper.GetBrightness()>=0.15f || Style.Ink.GetBrightness()<=0.85f)
             throw new Exception("Quiet Precision Dark theme luminance check failed");

         using(var kbStudio=new Studio(new Settings{Theme=ThemeMode.Dark})){
             kbStudio.StartPosition=FormStartPosition.Manual;
             kbStudio.Location=new System.Drawing.Point(-30000,-30000);
             kbStudio.ShowInTaskbar=false;
             kbStudio.Show();
             Application.DoEvents();
             var cmdKey=typeof(Studio).GetMethod("ProcessCmdKey",
                 System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic,
                 null,
                 new Type[]{typeof(Message).MakeByRefType(),typeof(Keys)},
                 null);
             var pageField=typeof(Studio).GetField("page",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
             if(cmdKey==null || pageField==null)
                 throw new Exception("Studio ProcessCmdKey or page field not found");
             var msg=new Message();
             msg.HWnd=kbStudio.Handle;
             msg.Msg=0x0100;
             bool handled2=(bool)cmdKey.Invoke(kbStudio,new object[]{msg,Keys.Control|Keys.D2});
             if(!handled2 || (int)pageField.GetValue(kbStudio)!=1)
                 throw new Exception("Studio Ctrl+2 shortcut failed to select Practice page");
             bool handled1=(bool)cmdKey.Invoke(kbStudio,new object[]{msg,Keys.Control|Keys.D1});
             if(!handled1 || (int)pageField.GetValue(kbStudio)!=0)
                 throw new Exception("Studio Ctrl+1 shortcut failed to select Gestures page");
         }

         if(Environment.GetEnvironmentVariable("FLICK_TEST_RENDER")=="1"){
             Style.SetTheme(ThemeMode.Light);
             var lightCfg=new Settings{Theme=ThemeMode.Light};
             using(var ls=new Studio(lightCfg)){
                 ls.StartPosition=FormStartPosition.Manual;
                 ls.Location=new System.Drawing.Point(-30000,-30000);
                 ls.ShowInTaskbar=false;
                 ls.Show();
                 ls.Page(0);
                 Application.DoEvents();
                 using(var b=new System.Drawing.Bitmap(ls.Width,ls.Height)){
                     ls.DrawToBitmap(b,new System.Drawing.Rectangle(0,0,b.Width,b.Height));
                     b.Save("bin/Studio-Light.png");
                 }
                 ls.Page(2);
                 Application.DoEvents();
                 using(var b=new System.Drawing.Bitmap(ls.Width,ls.Height)){
                     ls.DrawToBitmap(b,new System.Drawing.Rectangle(0,0,b.Width,b.Height));
                     b.Save("bin/Preferences-Light.png");
                 }
                 ls.Page(3);
                 Application.DoEvents();
                 using(var b=new System.Drawing.Bitmap(ls.Width,ls.Height)){
                     ls.DrawToBitmap(b,new System.Drawing.Rectangle(0,0,b.Width,b.Height));
                     b.Save("bin/About-Light.png");
                 }
             }
             using(var lqa=new QuickAssign(lightCfg,"MyQuickApp",lightCfg.Find("@all"),Command.Open,new System.Drawing.Point(500,400),new System.Drawing.Rectangle(0,0,1280,720))){
                 lqa.StartPosition=FormStartPosition.Manual;
                 lqa.Location=new System.Drawing.Point(-30000,-30000);
                 lqa.ShowInTaskbar=false;
                 lqa.Show();
                 var lkb=System.Linq.Enumerable.Single(System.Linq.Enumerable.OfType<TextBox>(lqa.Controls));
                 lkb.Text="Ctrl+Shift+K";
                 Application.DoEvents();
                 using(var b=new System.Drawing.Bitmap(lqa.Width,lqa.Height)){
                     lqa.DrawToBitmap(b,new System.Drawing.Rectangle(0,0,b.Width,b.Height));
                     b.Save("bin/QuickAssign-Light.png");
                 }
             }
         }
         Console.WriteLine("Quiet Precision theme roundtrip, luminance, shortcuts and Light renders passed");
     }finally{
         Style.SetTheme(ThemeMode.Dark);
     }
 }
 Console.WriteLine("Tray, QuickSetup, QuickAssign, and form lifecycle OK");
 }
}

sealed partial class Flick {
    internal static void TestV110(){
        using(var f=(Flick)Activator.CreateInstance(typeof(Flick),true)){
            f.clock.Stop();f.tray.Visible=false;
            f.SetTimedPause(15);
            DateTime? pauseUntil=f.pausedUntilUtc;
            if(!f.pause.Checked || !pauseUntil.HasValue || f.tray.Text.Length>63 || !f.tray.Text.Contains("Paused"))
                throw new Exception("Timed pause state or tooltip failed");
            f.pausedUntilUtc=DateTime.UtcNow.AddSeconds(-5);
            f.CheckTimedPause();
            pauseUntil=f.pausedUntilUtc;
            if(f.pause.Checked || pauseUntil.HasValue)
                throw new Exception("Timed pause failed to expire on wake");
            f.ApplyQuickAssignHotkey("BadKey");
            if(String.IsNullOrEmpty(f.quickHotkeyError))throw new Exception("Expected hotkey validation error");
            f.ApplyQuickAssignHotkey("");
            if(!String.IsNullOrEmpty(f.quickHotkeyError))throw new Exception("Disabling hotkey left error");
            f.ApplyQuickAssignHotkey("Ctrl+Alt+F");
            if(!String.IsNullOrEmpty(f.quickHotkeyError))throw new Exception("Restoring default hotkey left error");

            try{
                Style.SetTheme(ThemeMode.Dark);
                var cfg=new Settings{Theme=ThemeMode.Dark};
                var exType=typeof(Studio).GetNestedType("ExcludedAppsDialog",System.Reflection.BindingFlags.NonPublic);
                var hkType=typeof(Studio).GetNestedType("HotkeyDialog",System.Reflection.BindingFlags.NonPublic);
                if(exType==null || hkType==null)throw new Exception("Studio dialog types not found");
                using(var qa=new QuickAssign(cfg,"TestApp",cfg.Find("@all"),Command.Open,new System.Drawing.Point(400,300),new System.Drawing.Rectangle(0,0,1280,720)))
                using(var gd=new Guide(true,56,false,true))
                using(var ex=(Form)Activator.CreateInstance(exType,new object[]{cfg,"TestApp"}))
                using(var hk=(Form)Activator.CreateInstance(hkType,new object[]{"Ctrl+Alt+F"})){
                    Form[] forms=new Form[]{qa,gd,ex,hk};
                    for(int i=0;i<forms.Length;i++){
                        forms[i].StartPosition=FormStartPosition.Manual;
                        forms[i].Location=new System.Drawing.Point(-30000,-30000);
                        forms[i].ShowInTaskbar=false;
                        forms[i].Show();
                    }
                    Application.DoEvents();

                    Style.SetTheme(ThemeMode.Light);
                    f.RefreshTheme();

                    var qaBox=System.Linq.Enumerable.Single(System.Linq.Enumerable.OfType<TextBox>(qa.Controls));
                    if(qa.BackColor!=Style.Paper || qaBox.BackColor!=Style.InputBg || qaBox.ForeColor!=Style.Ink)
                        throw new Exception("QuickAssign did not refresh on theme change");

                    if(gd.BackColor!=Style.Paper || gd.ForeColor!=Style.Ink)
                        throw new Exception("Guide did not refresh on theme change");
                    foreach(var lbl in System.Linq.Enumerable.OfType<Label>(gd.Controls)){
                        if(lbl.BackColor!=Style.Paper)throw new Exception("Guide label BackColor did not refresh on theme change");
                    }

                    var exBox=System.Linq.Enumerable.Single(System.Linq.Enumerable.OfType<TextBox>(ex.Controls));
                    var exList=System.Linq.Enumerable.Single(System.Linq.Enumerable.OfType<ListBox>(ex.Controls));
                    if(ex.BackColor!=Style.Paper || exBox.BackColor!=Style.InputBg || exList.BackColor!=Style.Surface)
                        throw new Exception("ExcludedAppsDialog did not refresh on theme change");

                    if(hk.BackColor!=Style.Paper || hk.ForeColor!=Style.Ink)
                        throw new Exception("HotkeyDialog did not refresh on theme change");
                    bool foundReadout=false;
                    foreach(var lbl in System.Linq.Enumerable.OfType<Label>(hk.Controls)){
                        if(lbl.BackColor==Style.InputBg && lbl.ForeColor==Style.Ink)foundReadout=true;
                    }
                    if(!foundReadout)throw new Exception("HotkeyDialog readout did not refresh on theme change");
                }
            }finally{
                Style.SetTheme(ThemeMode.Dark);
                f.RefreshTheme();
            }
        }
    }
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
                // Horizontal wheel must be swallowed rather than cancelling an active chord or switcher.
                test.chord = new Chord(true);
                if (!test.HandleMouse(HorizontalWheel, data) || test.chord == null)
                    throw new Exception("HorizontalWheel cancelled active chord");
                test.chord = null;
                test.switching = true;
                test.chord = new Chord(true);
                if (!test.HandleMouse(HorizontalWheel, data) || !test.switching)
                    throw new Exception("HorizontalWheel cancelled active switcher");
                // Left-click during Alt+Tab must commit and pass through to select the window.
                if (test.HandleMouse(LeftDown, data) || test.switching || test.chord != null)
                    throw new Exception("LeftDown during switching did not commit cleanly");
                // MiddleDown during commit-pending (switching && chord == null) must commit, not cancel.
                test.switching = true;
                test.chord = null;
                if (test.HandleMouse(MiddleDown, data) || test.switching)
                    throw new Exception("MiddleDown during commit-pending failed");
                // RightUp during switching clears chord and commits via BeginInvoke.
                test.switching = true;
                test.chord = new Chord(true);
                if (!test.HandleMouse(RightUp, data) || test.chord != null)
                    throw new Exception("RightUp during switching did not clear chord");
                Application.DoEvents();
                if (test.switching)
                    throw new Exception("RightUp during switching did not commit");
                // Disabling wheel mid-switch must cancel cleanly.
                test.switching = true;
                test.chord = new Chord(true);
                test.wheel.Checked = false;
                if (test.HandleMouse(Wheel, data) || test.switching)
                    throw new Exception("Wheel disabled during switching did not cancel");
                test.wheel.Checked = true;
                // Invalid shortcuts rejected cleanly by TrySendChord.
                if (TrySendChord("") || TrySendChord("NotAKey") || TrySendChord("Ctrl+"))
                    throw new Exception("TrySendChord accepted invalid input");
                // Validate EVERY built-in profile's scroll chords (slots 6 and 7).
                int checkedScrolls = 0;
                foreach (var prof in new Settings().Profiles) {
                    foreach (int slot in new[] { 6, 7 }) {
                        string k = prof.Map[slot];
                        if (String.IsNullOrEmpty(k) || Profile.SystemAction(k)) continue;
                        if (!TrySendChord(k))
                            throw new Exception("TrySendChord failed for " + prof.App + " slot " + slot + " (" + k + ")");
                        checkedScrolls++;
                    }
                }
                Console.WriteLine(checkedScrolls + " preset scroll chords validated via TrySendChord");
            }finally{Marshal.FreeHGlobal(data);}
        }
        using (var prev = new Preview()) {
            var area = new System.Drawing.Rectangle(0, 0, 1280, 720);
            prev.RefreshTab(GetForegroundWindow(), area, 1.25f, false);
            if (!prev.Visible) throw new Exception("Preview non-browser pill failed to show");
            prev.RefreshTab(GetForegroundWindow(), new System.Drawing.Rectangle(20, 20, 1000, 600), 1.5f, false);
            prev.Clear();
            if (prev.Visible) throw new Exception("Preview failed to clear");
        }
        using (var cue = new ModeCue()) {
            var area = new System.Drawing.Rectangle(0, 0, 800, 600);
            cue.ShowCue(new System.Drawing.Point(0, 0), area, 1f, "Windows", "Scroll to switch", false);
            if (!cue.Visible || cue.Left < area.Left || cue.Top < area.Top) throw new Exception("ModeCue edge clamp failed");
            cue.ShowCue(new System.Drawing.Point(799, 599), area, 1.25f, "No scroll binding", "Notepad", true);
            if (cue.Right > area.Right || cue.Bottom > area.Bottom) throw new Exception("ModeCue bottom-right clamp failed");
            cue.ShowCue(new System.Drawing.Point(200, 200), area, 1f, "Tabs", "Next tab", false);
            if (Environment.GetEnvironmentVariable("FLICK_TEST_RENDER") == "1") {
                using (var cImg = new System.Drawing.Bitmap(cue.Width, cue.Height)) {
                    cue.DrawToBitmap(cImg, new System.Drawing.Rectangle(System.Drawing.Point.Empty, cImg.Size));
                    cImg.Save("bin/ModeCue.png");
                }
            }
            cue.Hide();
        }
        Console.WriteLine("200 tab wheel events, multi-notch, Alt+Tab safety, Preview, all preset chords and ModeCue passed");
    }
}
