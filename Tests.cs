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
        foreach(string browser in new[]{"chrome","msedge","firefox","Opera","vivaldi","zen","brave"}){
            if(!settings.Resolve(browser,"Window").UsesBrowser)throw new Exception(browser);
        }
        settings.Profiles[1].Enabled=false;var legacy=new Settings();
        Array.Resize(ref legacy.Profiles,3);
        legacy.Profiles[0].Map[1]="Ctrl+P";legacy.Upgrade();
        if(legacy.Profiles.Length!=6 || legacy.Profiles[0].Map[1]!="Ctrl+P")throw new Exception("Migration");
        if(settings.Resolve("example","Window").Map[3]!="Desktop" || settings.Resolve("example","#32770")!=null ||
           settings.Resolve("KeePassXC","Window")!=null || settings.Resolve("Code","Window")!=null)throw new Exception("Exclusion");
        var extra=Profile.Defaults("Example");extra.Enabled=false;
        Array.Resize(ref legacy.Profiles,7);legacy.Profiles[6]=extra;
        if(legacy.Resolve("EXAMPLE","Window")!=null)throw new Exception("Fallback override");
        chord=new Chord();chord.Tap(50,350);Check(Command.Next,chord.Scroll(-120));
        if(!chord.WindowMode)throw new Exception();
        Check(Command.None,chord.Finish(0,100,56));
        var serializer=new System.Xml.Serialization.XmlSerializer(typeof(Settings));
        settings.Display=Mode.Floating;settings.Edge=3;settings.Offset=900;
        settings.Profiles[1].Enabled=true;settings.Profiles[1].Map[1]="Ctrl+Shift+P";
        using(var stream=new System.IO.MemoryStream()){
            serializer.Serialize(stream,settings);stream.Position=0;
            var restored=(Settings)serializer.Deserialize(stream);
            if(restored.Profiles.Length!=settings.Profiles.Length || !restored.Profiles[1].Enabled || restored.Edge!=3 ||
                restored.Display!=Mode.Floating || restored.Offset!=900 || Profile.KeysFor(restored.Profiles[1].Map[1])!="^+p")throw new Exception("roundtrip");
        }
        foreach(var profile in settings.Profiles){
            if(profile.Map.Length!=Profile.Labels.Length)throw new Exception("profile "+profile.App);
            for(int i=1;i<profile.Map.Length;i++){
                string keys=Profile.KeysFor(profile.Map[i]);
                if(profile.App=="brave" && keys!=Gestures.Shortcut((Command)i))throw new Exception("mapping "+i);
            }
        }
        foreach(string raw in new[]{"A","Ctrl+Ctrl+A","Ctrl+","Ctrl+{F4}","Ctrl+F100","F0","Alt+Tab+Shift"}){
            try{Profile.KeysFor(raw);throw new Exception("invalid "+raw);}catch(FormatException){}
        }
        foreach (Command c in Enum.GetValues(typeof(Command)))
            if (c != Command.None && Gestures.Shortcut(c) == null) throw new Exception(c.ToString());
        Console.WriteLine("Passed " + checks + " gesture checks and all key mappings.");
    }
}
