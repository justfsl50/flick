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
    public Profile() {}
    public Profile(string app, bool enabled, string defaults)
    {
        App=app; Enabled=enabled; Map=defaults.Split('|');
    }
    public string Label(Command c)
    {
        int i=(int)c;
        if(i<=0 || i>=Map.Length || Map[i]=="") return "Off";
        if(SystemAction(Map[i]) || Map[i]!=Template().Map[i])return Map[i];
        if(Editor(App) && i==1)return "New file";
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
        if(app=="@shell"||app=="Taskmgr"||app=="SystemSettings")return new Profile(app,true,"|Task view|Left desktop|Desktop|Volume down|Volume up|||Right desktop|Pocket|Clipboard history");
        if(Editor(app)) return new Profile(app,true,"|Ctrl+N|Ctrl+Shift+T|Ctrl+W|Alt+Left|Alt+Right|Ctrl+PageUp|Ctrl+PageDown||Ctrl+P|F11");
        if(app=="explorer") return new Profile(app,true,"|Ctrl+T||Ctrl+W|Alt+Left|Alt+Right|Ctrl+Shift+Tab|Ctrl+Tab|||F11");
        if(app=="WindowsTerminal")return new Profile(app,true,"|Ctrl+Shift+T|||Ctrl+Shift+Tab|Ctrl+Tab|Ctrl+Shift+Tab|Ctrl+Tab|Ctrl+Shift+D|Ctrl+Shift+P|F11");
        if(app=="Spotify")return new Profile(app,true,"|Volume up|Ctrl+R|Volume down|Prev track|Next track|Ctrl+Shift+Left|Ctrl+Shift+Right|Ctrl+S|Play/pause|Mute");
        if(app!="@browsers" && !IsBrowser(app))return new Profile(app,true,"|Task view|Left desktop|Desktop|Volume down|Volume up|||Right desktop|Mute|Screenshot");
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
        if(k.Length==1 && "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789".Contains(k) && prefix.Length>0)
            return prefix+k.ToLowerInvariant();
        if(k=="PAGEUP") k="PGUP"; if(k=="PAGEDOWN") k="PGDN";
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
        return browser || app.Equals("Taskmgr",StringComparison.OrdinalIgnoreCase) || app.Equals("explorer",StringComparison.OrdinalIgnoreCase) || app.Equals("WindowsTerminal",StringComparison.OrdinalIgnoreCase) || Profile.Editor(app) || app=="SystemSettings" || app=="ApplicationFrameHost" || cls=="ApplicationFrameWindow";
    }
    public bool Trails=true, Preview=true, Undo=true, Close=true, Wheel=true, Anywhere=true;
    public int Edge=1, Offset=500;
    public Profile[] Profiles={Profile.Defaults("brave"),Profile.Defaults("Code"),Profile.Defaults("explorer"),Profile.Defaults("@browsers"),Profile.Defaults("@all"),Profile.Defaults("Spotify"),Profile.Defaults("@shell"),Profile.Defaults("Taskmgr"),Profile.Defaults("SystemSettings"),Profile.Defaults("Cursor"),Profile.Defaults("Windsurf"),Profile.Defaults("VSCodium"),Profile.Defaults("Code - Insiders"),Profile.Defaults("WindowsTerminal")};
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
