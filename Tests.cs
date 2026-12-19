using System;
using System.Drawing;
class Tests
{
    static int checks;
    static void Check(Command expected, Command actual)
    {
        checks++;
        if (actual != expected) throw new Exception("Check " + checks + " got " + actual);
    }
    static void Main()
    {
        var g = new Gestures(350);
        Point p = Point.Empty;
        Check(Command.None, g.Tap(p,0,5));
        Check(Command.None, g.Expire(351));
        g.Tap(p,500,5);
        g.Tap(p,650,5);
        Check(Command.None, g.Expire(980));
        Check(Command.Open, g.Expire(1001));
        Check(Command.None, g.Expire(1010));
        g.Tap(p,1100,5);
        g.Tap(p,1200,5);
        Check(Command.Close, g.Tap(p,1300,5));
        Check(Command.None, g.Expire(1800));
        g.Tap(p,2000,5);
        g.Tap(new Point(0,25),2100,5);
        Check(Command.None, g.Expire(2600));
        g.Tap(p,2700,5);
        g.Tap(p,2800,5);
        g.Reset();
        Check(Command.None, g.Expire(3500));
        Check(Command.None, g.Scroll(60));
        Check(Command.Previous, g.Scroll(60));
        Check(Command.Next, g.Scroll(-120));
        Check(Command.None, Gestures.Drag(4,49,50));
        Check(Command.None, Gestures.Drag(61,70,50));
        Check(Command.Open, Gestures.Drag(0,-50,50));
        Check(Command.Close, Gestures.Drag(0,50,50));
        Check(Command.Back, Gestures.Drag(-60,0,50));
        Check(Command.Forward, Gestures.Drag(60,0,50));
        var chord = new Chord();
        Check(Command.Back,chord.Finish(-80,0,56));
        chord.Tap(0,390);
        Check(Command.None,chord.Finish(0,0,56));
        chord.Tap(100,390);
        Check(Command.Open,chord.Finish(0,0,56));
        chord.Tap(200,390);
        Check(Command.Close,chord.Finish(0,0,56));
        Check(Command.None,chord.Finish(0,70,56));
        chord.Tap(250,390);
        Check(Command.None,chord.Finish(0,0,56));
        chord = new Chord();
        chord.Tap(0,390); chord.Tap(500,390); chord.Tap(600,390);
        Check(Command.None,chord.Finish(0,0,56));
        chord = new Chord();
        Check(Command.Next,chord.Scroll(-120));
        Check(Command.Previous,chord.Scroll(120));
        Check(Command.None,chord.Finish(0,90,56));
        for(int i=0;i<8;i++){
            double angle=i*Math.PI/4;
            int dx=(int)Math.Round(90*Math.Cos(angle)), dy=(int)Math.Round(90*Math.Sin(angle));
            Check(Gestures.Compass[i],new Chord().Finish(dx,dy,56));
            Check(Command.None,Gestures.Direction(dx/3,dy/3,56));
            Check(Command.None,Gestures.Direction((int)(100*Math.Cos(angle+.3927)),(int)(100*Math.Sin(angle+.3927)),56));
        }
        var settings=new Settings();
        foreach(var cls in new[]{"Progman","WorkerW","Shell_TrayWnd","Shell_SecondaryTrayWnd"}){
            if(settings.Resolve("explorer",cls).App!="@shell")throw new Exception("Missing shell "+cls);
        }
        if(settings.Resolve("Taskmgr","TaskManagerWindow")==null || settings.Resolve("SystemSettings","Window")==null)throw new Exception("System profile");
        foreach(var profileItem in settings.Profiles)foreach(var item in Shortcuts.For(profileItem))Profile.KeysFor(item[1]);
        settings.Find("@shell").Enabled=false;
        if(settings.Resolve("explorer","WorkerW")!=null)throw new Exception("Disabled shell");
        settings.Find("@shell").Enabled=true;
        foreach(string browser in new[]{"chrome","msedge","firefox","Opera","vivaldi","zen","brave"}){
            if(!settings.Resolve(browser,"Window").UsesBrowser)throw new Exception(browser);
        }
        settings.Profiles[1].Enabled=false;var legacy=new Settings();
        Array.Resize(ref legacy.Profiles,3);
        legacy.Profiles[0].Map[1]="Ctrl+P";legacy.Upgrade();
        if(legacy.Profiles.Length!=new Settings().Profiles.Length || legacy.Profiles[0].Map[1]!="Ctrl+P")throw new Exception("Migration");
        if(settings.Resolve("example","Window").Map[3]!="" || settings.Resolve("example","#32770")!=null ||
           settings.Resolve("KeePassXC","Window")!=null || settings.Resolve("Code","Window")!=null)throw new Exception("Exclusion");
        var extra=Profile.Defaults("Example");extra.Enabled=false;
        Array.Resize(ref legacy.Profiles,7);legacy.Profiles[6]=extra;
        if(legacy.Resolve("EXAMPLE","Window")!=null)throw new Exception("Fallback override");
        chord=new Chord();chord.Tap(50,350);Check(Command.Next,chord.Scroll(-120));
        if(!chord.WindowMode)throw new Exception();
        Check(Command.None,chord.Finish(0,100,56));
        foreach(bool prefer in new[]{false,true}){
            for(int taps=0;taps<3;taps++){
                var input=new Chord(prefer);
                for(int n=0;n<taps;n++)input.Tap(n*100,350);
                Check(Command.None,input.Scroll(60));
                bool locked=input.WindowMode;
                input.Tap(320,350);
                if(input.WindowMode!=locked || (taps<2 && locked!=(prefer==(taps==0))))throw new Exception("Wheel route changed");
                Check(taps<2?Command.Previous:Command.None,input.Scroll(60));
                Check(taps<2?Command.Next:Command.None,input.Scroll(-120));
                Check(Command.None,input.Finish(0,120,56));
            }
        }
        if(settings.Resolve("explorer","CabinetWClass")==null || settings.Resolve("SystemSettings","ApplicationFrameWindow")==null ||
           !Settings.AllowFullWindow("SystemSettings","Window",false) || !Settings.AllowFullWindow("explorer","CabinetWClass",false))throw new Exception("Shell routing");
        legacy.Find("@all").Map[6]="Prev window";legacy.Upgrade();
        if(legacy.Find("@all").Map[6]!="")throw new Exception("Conflicting legacy binding");
        var old=new Settings();
        old.Find("@all").Enabled=false;
        old.Find("@shell").Map[3]="Ctrl+W";
        old.Find("Code").Map[2]="Duplicate URL";
        Array.Resize(ref old.Profiles,9);
        old.Upgrade();old.Upgrade();
        if(old.Resolve("Cursor","Window")!=null || old.Find("@shell").Map[3]!="" ||
           old.Find("Code").Map[2]!="" || old.Profiles.Length!=new Settings().Profiles.Length)
            throw new Exception("Unsafe migration");
        if(!Settings.AllowFullWindow("WindowsTerminal","Window",false) ||
            old.Resolve("Flick","Window")!=null || old.Resolve("unknown","Window")!=null)
            throw new Exception("App routing");
        var chat=settings.Resolve("CHATGPT","Window");
        if(chat.Map[1]!="Ctrl+N" || chat.Map[3]!="" || chat.Map[6]!="Ctrl+Shift+Tab" || chat.Label(Command.Open)!="New chat")throw new Exception("Chat shortcuts");
        foreach(string app in new[]{"@all","@shell","Taskmgr","SystemSettings","Spotify"}){
            var map=settings.Find(app).Map;
            if(map[1]!="" || map[3]!="" || map[4]!="" || map[5]!="")throw new Exception("Cardinal defaults for "+app);
        }
        foreach(string app in new[]{"notepad","WINWORD","EXCEL","POWERPNT"}){
            var map=settings.Find(app).Map;
            if(map[1]!="Ctrl+N" || map[3]!="" || map[4]!="" || map[5]!="" || map[9]!="Ctrl+F")throw new Exception("Document defaults for "+app);
        }
        var sample=Profile.Defaults("unlisted");
        Shortcuts.Learn(sample,"&Find...\tCtrl+F");Shortcuts.Learn(sample,"Delete\tCtrl+S");
        if(sample.Map[9]!="Ctrl+F" || sample.Map[3]!="")throw new Exception("Menu whitelist");
        Shortcuts.Learn(sample,"Close window\tCtrl+W");
        Shortcuts.Learn(sample,"Close tab\tAlt+F4");
        Shortcuts.Learn(sample,"New tab\tCtrl+T{ENTER}");
        Shortcuts.Learn(sample,"Undo\tCtrl+Z");
        Shortcuts.Learn(sample,"Redo\tCtrl+Y");
        var opaque=Shortcuts.Complete(sample);
        if(opaque.Map[3]!="" || opaque.Map[1]!="" || opaque.Map[4]!="" || opaque.Map[5]!="" || opaque.Map[8]!="" ||
           opaque.Map[9]!="Ctrl+F" || opaque.Map[10]!="")throw new Exception("Unsafe overlay");
        Shortcuts.Learn(sample,"New tab\tControl + Shift + T");
        Shortcuts.Learn(sample,"Close tab\tCtrl+W");
        Shortcuts.Learn(sample,"Next tab\tCtrl+PgDn");
        Shortcuts.Learn(sample,"New\tCtrl+N");
        if(sample.Map[1]!="Ctrl+Shift+T" || sample.Map[3]!="Ctrl+W" || sample.Map[7]!="Ctrl+PageDown")throw new Exception("Automatic tab commands");
        foreach(var binding in Shortcuts.Complete(sample).Map)Profile.KeysFor(binding);
        var remap=Profile.Defaults("Custom");
        Shortcuts.Learn(remap,"New file\tCtrl+Shift+K");
        if(Shortcuts.Complete(remap).Label(Command.Open)!="New file" || remap.Map[1]!="Ctrl+Shift+K")throw new Exception("Custom shortcut");
        var migration=new Settings();
        var prior="|Task view|Left desktop|Desktop|Volume down|Volume up|||Right desktop|Mute|Screenshot";
        migration.Find("@all").Map=prior.Split('|');
        migration.Find("ChatGPT").Map=prior.Split('|');
        migration.Find("Notion").Map[1]="Ctrl+Shift+N";
        const string oldSystem="|Task view|Left desktop|Desktop|Volume down|Volume up|||Right desktop|Pocket|Clipboard history";
        migration.Find("@shell").Map=oldSystem.Split('|');
        migration.Find("Taskmgr").Map=oldSystem.Split('|');
        migration.Find("Taskmgr").Map[1]="";
        migration.Find("Spotify").Map="|Volume up|Ctrl+R|Volume down|Prev track|Next track|Ctrl+Shift+Left|Ctrl+Shift+Right|Ctrl+S|Play/pause|Mute".Split('|');
        migration.Find("EXCEL").Map="|Ctrl+N|Ctrl+O|Ctrl+S|Ctrl+Z|Ctrl+Y|||Ctrl+C|Ctrl+F|Ctrl+A".Split('|');
        migration.Find("EXCEL").Enabled=false;
        migration.Find("Codex").Map="|Ctrl+N|Ctrl+Shift+T|Ctrl+W|Ctrl+[|Ctrl+]|Ctrl+Shift+Tab|Ctrl+Tab|Ctrl+Shift+P|Ctrl+F|Ctrl+B".Split('|');
        migration.Upgrade();migration.Upgrade();
        if(migration.Resolve("ChatGPT","Window").Map[1]!="Ctrl+N" || migration.Resolve("other","Window").Map[4]!="" ||
           migration.Find("Notion").Map[1]!="Ctrl+Shift+N" || migration.Find("Taskmgr").Map[4]!="Volume down" ||
           migration.Find("Taskmgr").Map[1]!="" || migration.Find("EXCEL").Enabled)
            throw new Exception("Legacy fallback or user override");
        foreach(string app in new[]{"@shell","Spotify","EXCEL","Codex"})
            if(String.Join("|",migration.Find(app).Map)!=String.Join("|",Profile.Defaults(app).Map))throw new Exception("Default migration for "+app);
        var priorSettings=new Settings();
        priorSettings.Find("Code").Map="|Ctrl+N|Ctrl+Shift+T|Ctrl+W|Alt+Left|Alt+Right|Ctrl+PageUp|Ctrl+PageDown||Ctrl+P|F11".Split('|');
        priorSettings.Find("Cursor").Map[8]="Ctrl+K";
        priorSettings.Find("@all").Enabled=false;
        priorSettings.Profiles=Array.FindAll(priorSettings.Profiles,entry=>entry.App!="Obsidian");
        priorSettings.Upgrade();priorSettings.Upgrade();
        if(priorSettings.Find("Code").Map[8]!="Ctrl+Shift+P" || priorSettings.Find("Cursor").Map[8]!="Ctrl+K" ||
           priorSettings.Find("Obsidian").Enabled || priorSettings.Profiles.Length!=settings.Profiles.Length)
            throw new Exception("Preset upgrade or user override");
        var serializer=new System.Xml.Serialization.XmlSerializer(typeof(Settings));
        settings.GuideSeen=true;settings.Display=Mode.Floating;settings.Edge=3;settings.Offset=900;
        settings.Profiles[1].Enabled=true;settings.Profiles[1].Map[1]="Ctrl+Shift+P";
        using(var stream=new System.IO.MemoryStream()){
            serializer.Serialize(stream,settings);stream.Position=0;
            var restored=(Settings)serializer.Deserialize(stream);
            if(!restored.GuideSeen || restored.Profiles.Length!=settings.Profiles.Length || !restored.Profiles[1].Enabled || restored.Edge!=3 ||
                restored.Display!=Mode.Floating || restored.Offset!=900 || Profile.KeysFor(restored.Profiles[1].Map[1])!="^+p")throw new Exception("roundtrip");
        }
        foreach(var profile in settings.Profiles){
            if(profile.Map.Length!=Profile.Labels.Length)throw new Exception("profile "+profile.App);
            for(int i=1;i<profile.Map.Length;i++){
                string keys=Profile.KeysFor(profile.Map[i]);
                if(profile.App=="brave" && keys!=WindowsKeys.Shortcut((Command)i))throw new Exception("mapping "+i);
            }
        }
        foreach(string raw in new[]{"A","Ctrl+Ctrl+A","Ctrl+","Ctrl+{F4}","Ctrl+F100","F0","Alt+Tab+Shift"}){
            try{Profile.KeysFor(raw);throw new Exception("invalid "+raw);}catch(FormatException){}
        }
        foreach (Command c in Enum.GetValues(typeof(Command)))
            if (c != Command.None && WindowsKeys.Shortcut(c) == null) throw new Exception(c.ToString());
        Console.WriteLine("Passed " + checks + " gesture checks and all key mappings.");
    }
}
