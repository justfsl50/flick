using System;
using System.IO;
using System.Windows.Forms;
using System.Xml.Serialization;
using System.Collections.Generic;

public enum Mode { Dynamic, Floating, Invisible }
public sealed class Profile
{
    public string App;
    public bool Browser;
    public static readonly string[] SystemActions={"Task view","Desktop","Screenshot","Volume up","Volume down","Mute","Left desktop","Right desktop","Prev window","Next window","Prev track","Next track","Play/pause","Pocket","Clipboard history"};
    public static bool SystemAction(string key){return Array.IndexOf(SystemActions,key)>=0;}
    public static bool IsBrowser(string app){
        return Array.Exists("brave chrome msedge firefox opera opera_gx vivaldi chromium thorium librewolf waterfox floorp zen arc browser duckduckgo mullvad-browser palemoon basilisk seamonkey ungoogled-chromium wavebox".Split(' '),x=>String.Equals(x,app,StringComparison.OrdinalIgnoreCase));
    }
    public static bool Editor(string app){
        return Array.Exists(new[]{"Code","Code - Insiders","Cursor","Windsurf","VSCodium"},x=>String.Equals(app,x,StringComparison.OrdinalIgnoreCase));
    }
    public bool UsesBrowser {get{return Browser || App=="@browsers" || IsBrowser(App);}}
    public string Title {get{
        switch(App){case "@shell":return "Desktop and taskbar";case "Taskmgr":return "Task Manager";case "SystemSettings":return "Windows Settings";case "@all":return "Other applications";case "@browsers":return "Other browsers";case "brave":return "Brave";case "explorer":return "File Explorer";case "Code":return "VS Code";default:return App;}
    }}

    public bool Enabled;
    public string[] Map;
    [XmlIgnore] public string[] Learned=new string[11];
    public Profile Snapshot(){
        return new Profile(App,Enabled,String.Join("|",Map)){Browser=Browser,Learned=(string[])Learned.Clone()};
    }
    public Profile() {}
    public Profile(string app, bool enabled, string defaults)
    {
        App=app; Enabled=enabled; Map=defaults.Split('|');
    }
    public string Label(Command c)
    {
        int i=(int)c;
        if(i<=0 || i>=Map.Length || Map[i]=="") return "Off";
        if(Learned[i]!=null && Learned[i].StartsWith(Map[i]+"|",StringComparison.Ordinal))return Learned[i].Split('|')[1];
        string caption=Shortcuts.Caption(App,Map[i]);
        if(caption!=null)return caption;
        if(!UsesBrowser && !Editor(App) && App!="WindowsTerminal" && App!="explorer" && App!="Spotify"){
            switch(Map[i]){
                case "Ctrl+Shift+N":return "New";
                case "Ctrl+Shift+T":return i==1?"New tab":"Reopen tab";
                case "Ctrl+W":case "Ctrl+F4":return "Close tab";
                case "Alt+Left":case "Ctrl+[":return "Back";
                case "Alt+Right":case "Ctrl+]":return "Forward";
                case "Ctrl+PageUp":case "Ctrl+Shift+Tab":return "Previous tab";
                case "Ctrl+PageDown":case "Ctrl+Tab":return "Next tab";
                case "F11":return "Full screen";
                case "Ctrl+Shift+P":return "Commands";
                case "Ctrl+Shift+F":return "Search";
                case "Ctrl+F":return "Find";case "Ctrl+C":return "Copy";case "Ctrl+S":return "Save";
                case "Ctrl+Y":return "Redo";case "Ctrl+Z":return "Undo";case "Ctrl+N":return "New";
                case "Ctrl+T":return "New tab";case "Ctrl+O":return "Open";case "Ctrl+A":return "Select all";
            }
        }
        if(SystemAction(Map[i]) || Map[i]!=Template().Map[i])return Map[i];
        if(i==10 && Editor(App)){
            if(Map[i]=="Ctrl+I")return "Agent panel";
            if(Map[i]=="Ctrl+Alt+I")return "Open chat";
            if(Map[i]=="Ctrl+L")return "Cascade";
        }
        if(Editor(App) && i==1)return "New file";
        if(Editor(App) && i==8)return "Commands";
        if(App=="Taskmgr" && i==9)return "Filter";
        if(Editor(App) && i==9)return "Quick open";
        if(App=="WindowsTerminal"){
            if(i==4)return "Previous tab";
            if(i==5)return "Next tab";
            if(i==8)return "Split pane";
            if(i==9)return "Commands";
        }
        if(App=="Spotify")return Map[i];
        return Labels[i];
    }
    public static readonly string[] Labels={"","New tab","Restore","Close","Back","Forward","Previous","Next","Duplicate","History","Full screen"};
    public Profile Template(){return Defaults(Browser?"@browsers":App);}
    public static Profile Defaults(string app)
    {
        if(Shortcuts.Known(app))return Shortcuts.Preset(app);
        if(app=="Taskmgr")return new Profile(app,true,"|||||||||Alt+F|");
        if(app=="@shell")return new Profile(app,true,"||Left desktop||||||Right desktop|Pocket|Clipboard history");
        if(Editor(app)){
            string panel="F11";
            switch(app.ToLowerInvariant()){
                case "cursor": panel="Ctrl+I";break;
                case "code": case "code - insiders":panel="Ctrl+Alt+I";break;
                case "windsurf":panel="Ctrl+L";break;
            }
            return new Profile(app,true,"|Ctrl+N|Ctrl+Shift+T|Ctrl+W|Alt+Left|Alt+Right|Ctrl+PageUp|Ctrl+PageDown|Ctrl+Shift+P|Ctrl+P|"+panel);
        }
        if(app=="explorer") return new Profile(app,true,"|Ctrl+T||Ctrl+W|Alt+Left|Alt+Right|Ctrl+Shift+Tab|Ctrl+Tab|||F11");
        if(app=="WindowsTerminal")return new Profile(app,true,"|Ctrl+Shift+T|||Ctrl+Shift+Tab|Ctrl+Tab|Ctrl+Shift+Tab|Ctrl+Tab|Ctrl+Shift+D|Ctrl+Shift+P|F11");
        if(app=="Spotify")return new Profile(app,true,"|||||||||Play/pause|Mute");
        if(app!="@browsers" && !IsBrowser(app))return new Profile(app,true,"||||||||||");
        return new Profile(app,true,"|Ctrl+T|Ctrl+Shift+T|Ctrl+W|Alt+Left|Alt+Right|Ctrl+PageUp|Ctrl+PageDown|Duplicate URL|Ctrl+H|F11");
    }
    public static string KeysFor(string value)
    {
        if(String.IsNullOrWhiteSpace(value)) return null;
        if(SystemAction(value))return value;
        if(value=="Duplicate URL") return "%d%{ENTER}";
        var parts=value.ToUpperInvariant().Replace(" ","").Split('+');
        string prefix="";
        for(int i=0;i<parts.Length-1;i++)
        {
            string m=parts[i]=="CTRL"?"^":parts[i]=="SHIFT"?"+":parts[i]=="ALT"?"%":"";
            if(m=="" || prefix.Contains(m)) throw new FormatException(value);
            prefix+=m;
        }
        string k=parts[parts.Length-1];
        if((k=="[" || k=="]") && prefix!="")return prefix+"{"+k+"}";
        if(k.Length==1 && "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789".Contains(k) && prefix.Length>0)
            return prefix+k.ToLowerInvariant();
        if(k=="PAGEUP") k="PGUP"; if(k=="PAGEDOWN") k="PGDN";
        if(k=="PGUP" || k=="PGDN")return prefix+"{"+k+"}";
        int f;
        if(k.StartsWith("F") && Int32.TryParse(k.Substring(1),out f) && f>=1 && f<=16 && k=="F"+f)
            return prefix+"{"+k+"}";
        if(prefix!="" && Array.IndexOf("TAB ENTER LEFT RIGHT UP DOWN PGUP PGDN HOME END DELETE INSERT ESC BACKSPACE".Split(' '),k)>=0)
            return prefix+"{"+k+"}";
        throw new FormatException(value);
    }
}
public sealed class Settings
{
    public Mode Display=Mode.Dynamic;
    public bool WindowsFirst=true;
    public bool CheckUpdates=false, Welcomed=false, GuideSeen=false;
    public static bool WindowAction(string action){return action=="Prev window" || action=="Next window";}
    public static bool AllowFullWindow(string app,string cls,bool browser){
        return browser || Shortcuts.Known(app) || app.Equals("Taskmgr",StringComparison.OrdinalIgnoreCase) || app.Equals("explorer",StringComparison.OrdinalIgnoreCase) || app.Equals("WindowsTerminal",StringComparison.OrdinalIgnoreCase) || Profile.Editor(app) || app=="SystemSettings" || app=="ApplicationFrameHost" || cls=="ApplicationFrameWindow";
    }
    public bool Trails=true, Preview=true, Undo=true, Close=true, Wheel=true, Anywhere=true;
    public int Edge=1, Offset=500;
    public Profile[] Profiles=CreateProfiles();
    static Profile[] CreateProfiles(){
        var defaults=new List<Profile>();
        foreach(var id in new[]{"brave","Code","explorer","@browsers","@all","Spotify","@shell","Taskmgr","SystemSettings",
                                "Cursor","Windsurf","VSCodium","Code - Insiders","WindowsTerminal"})
            defaults.Add(Profile.Defaults(id));
        foreach(var id in Shortcuts.Applications)defaults.Add(Profile.Defaults(id));
        return defaults.ToArray();
    }
    public static bool Blocked(string app){
        return String.IsNullOrEmpty(app) || Array.Exists("flick flake keepass keepassxc bitwarden 1password lastpass nordpass dashlane protonpass credentialuibroker consent logonui lockapp mstsc msrdc windowssecurity securityhealthsystray winlogon gamebar cs2 valorant-win64-shipping fortniteclient-win64-shipping gta5 minecraft.windows".Split(' '),x=>String.Equals(x,app,StringComparison.OrdinalIgnoreCase));
    }
    public Profile Find(string app){
        return Array.Find(Profiles,p=>String.Equals(p.App,app,StringComparison.OrdinalIgnoreCase));
    }
    public static bool IsShell(string cls){
        return cls=="Shell_TrayWnd"||cls=="Shell_SecondaryTrayWnd"||cls=="Progman"||cls=="WorkerW";
    }
    public Profile Resolve(string app,string cls){
        var p=Context(app,cls);
        return p!=null && p.Enabled?p:null;
    }
    public Profile Context(string app,string cls){
        if(Blocked(app) || String.IsNullOrEmpty(cls))return null;
        if(String.Equals(app,"explorer",StringComparison.OrdinalIgnoreCase) && IsShell(cls)){
            return Find("@shell");
        }
        if(cls=="#32770" || cls=="Progman" || cls=="WorkerW" || cls.StartsWith("Shell_") || cls=="#32768")return null;
        if(app.Equals("explorer",StringComparison.OrdinalIgnoreCase) && cls!="CabinetWClass" && cls!="ExploreWClass" && cls!="ExplorerWClass")return null;
        if(app.StartsWith("@"))return null;
        if(app=="ApplicationFrameHost" && cls=="ApplicationFrameWindow")return Find("@all");
        return Find(app) ?? Find(Profile.IsBrowser(app)?"@browsers":"@all");
    }
    public void Upgrade(){
        var all=new List<Profile>(Profiles);
        foreach(var old in all){
            if(old.Browser)continue;
            string previous=Shortcuts.PreviousPreset(old.App);
            switch(old.App.ToUpperInvariant()){
                case "@SHELL":case "TASKMGR":case "SYSTEMSETTINGS":
                    previous="|Task view|Left desktop|Desktop|Volume down|Volume up|||Right desktop|Pocket|Clipboard history";
                    break;
                case "SPOTIFY":
                    previous="|Volume up|Ctrl+R|Volume down|Prev track|Next track|Ctrl+Shift+Left|Ctrl+Shift+Right|Ctrl+S|Play/pause|Mute";
                    break;
            }
            string current=String.Join("|",old.Map);
            if((Profile.Editor(old.App) && current=="|Ctrl+N|Ctrl+Shift+T|Ctrl+W|Alt+Left|Alt+Right|Ctrl+PageUp|Ctrl+PageDown|Ctrl+Shift+P|Ctrl+P|F11") ||
               (Profile.Editor(old.App) && current=="|Ctrl+N|Ctrl+Shift+T|Ctrl+W|Alt+Left|Alt+Right|Ctrl+PageUp|Ctrl+PageDown||Ctrl+P|F11") ||
               (old.App=="Taskmgr" && current=="||||||||||") || current==previous || current=="|Task view|Left desktop|Desktop|Volume down|Volume up|||Right desktop|Mute|Screenshot")
                old.Map=old.Template().Map;
        }
        foreach(var p in new Settings().Profiles){
            if(Find(p.App)!=null)continue;
            // Respect a user's disabled fallback when a formerly unknown app
            // gains built-in bindings during an upgrade.
            var fallback=Find(p.UsesBrowser?"@browsers":"@all");
            if(!p.App.StartsWith("@") && fallback!=null && !fallback.Enabled)p.Enabled=false;
            all.Add(p);
        }
        Profiles=all.ToArray();
        foreach(var p in Profiles){
            for(int i=1;i<p.Map.Length;i++){
                var key=p.Map[i];
                if(((i==6 || i==7) && WindowAction(key)) ||
                   (p.App=="@shell" && !Profile.SystemAction(key)) ||
                   (!p.UsesBrowser && key=="Duplicate URL") || String.IsNullOrWhiteSpace(key))
                    p.Map[i]="";
            }
        }
    }
    static string PathName { get {return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Flick","settings.xml");} }
    public static Settings Load()
    {
        try {
            using(var file=File.OpenRead(PathName)){
                var s=(Settings)new XmlSerializer(typeof(Settings)).Deserialize(file);
                if(s.Profiles.Length<3 || s.Edge<0 || s.Edge>3 || s.Offset<0 || s.Offset>1000) return new Settings();
                var clean=new Settings();
                var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                for(int i=0;i<s.Profiles.Length;i++){
                    var p=s.Profiles[i];
                    if(String.IsNullOrWhiteSpace(p.App) || !seen.Add(p.App) || p.Map.Length!=Profile.Labels.Length) return clean;
                    foreach(string v in p.Map) Profile.KeysFor(v);
                }
                s.Upgrade();return s;
            }
        } catch(Exception){return new Settings();}
    }
    public void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(PathName));
        using(var file=File.Create(PathName+".tmp")) new XmlSerializer(typeof(Settings)).Serialize(file,this);
        if(File.Exists(PathName)) File.Replace(PathName+".tmp",PathName,null);
        else File.Move(PathName+".tmp",PathName);
    }
}
