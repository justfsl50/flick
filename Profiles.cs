using System;
using System.IO;
using System.Windows.Forms;
using System.Xml.Serialization;
using System.Collections.Generic;

using System.Runtime.InteropServices;

public enum Mode { Dynamic, Floating, Invisible }
public enum ThemeMode { System, Dark, Light }
public sealed class Profile
{
    public string App;
    public bool Browser;
    public static readonly string[] SystemActions={"Task view","Desktop","Screenshot","Volume up","Volume down","Mute","Left desktop","Right desktop","Prev window","Next window","Prev track","Next track","Play/pause","Pocket","Clipboard history"};
    static readonly HashSet<string> SystemActionSet=new HashSet<string>(SystemActions,StringComparer.Ordinal);
    static readonly HashSet<string> BrowserSet=new HashSet<string>("brave chrome msedge firefox opera opera_gx vivaldi chromium thorium librewolf waterfox floorp zen arc dia comet helium browser duckduckgo mullvad-browser palemoon basilisk seamonkey ungoogled-chromium wavebox".Split(' '),StringComparer.OrdinalIgnoreCase);
    static readonly HashSet<string> EditorSet=new HashSet<string>(new[]{"Code","Code - Insiders","Cursor","Windsurf","VSCodium"},StringComparer.OrdinalIgnoreCase);
    static readonly HashSet<string> SpecialKeySet=new HashSet<string>("TAB ENTER LEFT RIGHT UP DOWN PGUP PGDN HOME END DELETE INSERT ESC BACKSPACE".Split(' '),StringComparer.OrdinalIgnoreCase);
    static readonly Dictionary<string,string> Titles=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase){
        {"@shell","Desktop and taskbar"},{"Taskmgr","Task Manager"},{"SystemSettings","Windows Settings"},
        {"@all","Other applications"},{"@browsers","Other browsers"},{"brave","Brave"},
        {"chrome","Google Chrome"},{"msedge","Microsoft Edge"},{"firefox","Firefox"},
        {"opera","Opera"},{"opera_gx","Opera GX"},{"vivaldi","Vivaldi"},{"zen","Zen"},{"arc","Arc"},
        {"explorer","File Explorer"},{"Code","VS Code"},{"WindowsTerminal","Windows Terminal"},
        {"WINWORD","Word"},{"EXCEL","Excel"},{"POWERPNT","PowerPoint"},{"notepad","Notepad"},
        {"notepad++","Notepad++"},{"sublime_text","Sublime Text"},{"sublime_merge","Sublime Merge"},
        {"devenv","Visual Studio"},{"idea64","IntelliJ IDEA"},{"webstorm64","WebStorm"},
        {"pycharm64","PyCharm"},{"goland64","GoLand"},{"clion64","CLion"},{"phpstorm64","PhpStorm"},
        {"rubymine64","RubyMine"},{"rustrover64","RustRover"},{"aqua64","Aqua"},{"datagrip64","DataGrip"},
        {"rider64","Rider"},{"studio64","Android Studio"},{"wezterm-gui","WezTerm"},{"dbeaver","DBeaver"},
        {"gitkraken","GitKraken"},{"GitHubDesktop","GitHub Desktop"},{"t3code","T3 Code"},
        {"dopus","Directory Opus"},{"TOTALCMD64","Total Commander"},{"slack","Slack"}
    };
    static readonly Dictionary<string,string[]> DefaultMapCache=new Dictionary<string,string[]>(StringComparer.OrdinalIgnoreCase);
    public static bool SystemAction(string key){return key!=null && SystemActionSet.Contains(key);}
    public static bool IsBrowser(string app){return app!=null && BrowserSet.Contains(app);}
    public static bool Editor(string app){return app!=null && EditorSet.Contains(app);}
    public static bool SameMap(string[] a,string[] b){
        if(ReferenceEquals(a,b))return true;
        if(a==null || b==null || a.Length!=b.Length)return false;
        for(int i=0;i<a.Length;i++)if(!String.Equals(a[i],b[i],StringComparison.Ordinal))return false;
        return true;
    }
    static string[] DefaultMapFor(string key){
        if(key==null)key="";
        string[] cached;
        lock(DefaultMapCache){
            if(DefaultMapCache.TryGetValue(key,out cached))return cached;
            cached=Defaults(key).Map;
            DefaultMapCache[key]=cached;
            return cached;
        }
    }
    public bool IsDefaultMap(){
        return SameMap(Map,DefaultMapFor(Browser?"@browsers":App));
    }
    public bool UsesBrowser {get{return Browser || App=="@browsers" || IsBrowser(App);}}
    public string Title {get{
        if(String.IsNullOrEmpty(App))return "";
        string title;
        if(Titles.TryGetValue(App,out title))return title;
        if(Char.IsLower(App[0]))return Char.ToUpperInvariant(App[0])+App.Substring(1);
        return App;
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
        string[] defMap=DefaultMapFor(Browser?"@browsers":App);
        if(SystemAction(Map[i]) || i>=defMap.Length || Map[i]!=defMap[i])return Map[i];
        if(i==10 && Editor(App)){
            if(Map[i]=="Ctrl+I")return "Agent panel";
            if(Map[i]=="Ctrl+Alt+I")return "Open chat";
            if(Map[i]=="Ctrl+L")return "Cascade";
        }
        if(Editor(App) && i==1)return "New file";
        if(Editor(App) && i==8)return "Commands";
        if(App=="Taskmgr" && i==9)return "Filter";
        if(App=="explorer"){
            if(i==2)return "New folder";
            if(i==8)return "Address bar";
            if(i==9)return "Search";
            if(i==10)return "Preview pane";
        }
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
        if(app=="explorer") return new Profile(app,true,"|Ctrl+T|Ctrl+Shift+N|Ctrl+W|Alt+Left|Alt+Right|Ctrl+Shift+Tab|Ctrl+Tab|Ctrl+L|Ctrl+F|Alt+P");
        if(app=="WindowsTerminal")return new Profile(app,true,"|Ctrl+Shift+T|||Ctrl+Shift+Tab|Ctrl+Tab|Ctrl+Shift+Tab|Ctrl+Tab|Ctrl+Shift+D|Ctrl+Shift+P|F11");
        if(app=="Spotify")return new Profile(app,true,"|||||||||Play/pause|Mute");
        if(app=="@all")return new Profile(app,true,"||Left desktop||||||Right desktop|Pocket|Clipboard history");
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
        if((k=="\\" || k=="/" || k=="," || k==".") && prefix!="")return prefix+k;
        if(k.Length==1 && "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789".Contains(k) && prefix.Length>0)
            return prefix+k.ToLowerInvariant();
        if(k=="PAGEUP") k="PGUP"; if(k=="PAGEDOWN") k="PGDN";
        if(k=="PGUP" || k=="PGDN")return prefix+"{"+k+"}";
        int f;
        if(k.StartsWith("F") && Int32.TryParse(k.Substring(1),out f) && f>=1 && f<=16 && k=="F"+f)
            return prefix+"{"+k+"}";
        if(prefix!="" && SpecialKeySet.Contains(k))
            return prefix+"{"+k+"}";
        throw new FormatException(value);
    }
}
public sealed class Settings
{
    public Mode Display=Mode.Dynamic;
    public ThemeMode Theme=ThemeMode.System;
    public bool WindowsFirst=true;
    public bool CheckUpdates=false, Welcomed=false, GuideSeen=false, ShowSetupAtLaunch=false;
    public string QuickAssignHotkey="Ctrl+Alt+F";
    public string[] ExcludedApps=new string[0];
    public const string DefaultQuickAssignHotkey="Ctrl+Alt+F";
    public static string NormalizeAppName(string app){
        if(String.IsNullOrWhiteSpace(app))return "";
        string cleaned=app.Trim();
        if(cleaned.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))
            cleaned=cleaned.Substring(0,cleaned.Length-4).Trim();
        return cleaned;
    }
    public static bool ParseHotKey(string chord,out uint modifiers,out uint vk){
        modifiers=0;vk=0;
        if(String.IsNullOrWhiteSpace(chord))return false;
        string[] parts=chord.ToUpperInvariant().Replace(" ","").Split('+');
        if(parts.Length<2)return false;
        for(int i=0;i<parts.Length-1;i++){
            string p=parts[i];
            if(p=="CTRL" || p=="CONTROL"){if((modifiers&2)!=0)return false;modifiers|=2;}
            else if(p=="ALT"){if((modifiers&1)!=0)return false;modifiers|=1;}
            else if(p=="SHIFT"){if((modifiers&4)!=0)return false;modifiers|=4;}
            else return false;
        }
        if(modifiers==0)return false;
        string k=parts[parts.Length-1];
        if(k.Length==1){
            char ch=k[0];
            if((ch>='A' && ch<='Z') || (ch>='0' && ch<='9')){vk=(uint)ch;return true;}
            return false;
        }
        int f;
        if(k.StartsWith("F") && Int32.TryParse(k.Substring(1),out f) && f>=1 && f<=16 && k=="F"+f){
            vk=(uint)(111+f);return true;
        }
        return false;
    }
    public bool IsUserExcluded(string app){
        string norm=NormalizeAppName(app);
        if(norm.Length==0 || ExcludedApps==null)return false;
        for(int i=0;i<ExcludedApps.Length;i++)
            if(String.Equals(NormalizeAppName(ExcludedApps[i]),norm,StringComparison.OrdinalIgnoreCase))return true;
        return false;
    }
    public bool IsExcluded(string app){
        return Blocked(app) || IsUserExcluded(app);
    }
    public bool AddExcluded(string app){
        string norm=NormalizeAppName(app);
        if(norm.Length==0 || norm.StartsWith("@") || Blocked(norm) || IsUserExcluded(norm))return false;
        var list=new List<string>(ExcludedApps ?? new string[0]);
        list.Add(norm);
        list.Sort(StringComparer.OrdinalIgnoreCase);
        ExcludedApps=list.ToArray();
        return true;
    }
    public bool RemoveExcluded(string app){
        string norm=NormalizeAppName(app);
        if(norm.Length==0 || ExcludedApps==null || ExcludedApps.Length==0)return false;
        var list=new List<string>(ExcludedApps.Length);
        bool removed=false;
        for(int i=0;i<ExcludedApps.Length;i++){
            if(String.Equals(NormalizeAppName(ExcludedApps[i]),norm,StringComparison.OrdinalIgnoreCase))removed=true;
            else if(!String.IsNullOrWhiteSpace(ExcludedApps[i]))list.Add(ExcludedApps[i]);
        }
        if(removed)ExcludedApps=list.ToArray();
        return removed;
    }
    public static bool ConsumeInstallerSetupFlag(){
#if FLICK_SMOKE || FLICK_STORE
        return false;
#else
        if(IsStoreBuild)return false;
        try {
            using(var key=Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Flick",true)){
                if(key==null)return false;
                object v=key.GetValue("ShowSetupOnLaunch");
                if(v==null)return false;
                key.DeleteValue("ShowSetupOnLaunch",false);
                return Convert.ToString(v)=="1";
            }
        } catch(Exception) { return false; }
#endif
    }
    public static bool WindowAction(string action){return action=="Prev window" || action=="Next window";}
    public static bool AllowFullWindow(string app,string cls,bool browser){
        return browser || Shortcuts.Known(app) || app.Equals("Taskmgr",StringComparison.OrdinalIgnoreCase) || app.Equals("explorer",StringComparison.OrdinalIgnoreCase) || app.Equals("WindowsTerminal",StringComparison.OrdinalIgnoreCase) || Profile.Editor(app) || app=="SystemSettings" || app=="ApplicationFrameHost" || cls=="ApplicationFrameWindow";
    }
    public bool Trails=true, Preview=true, Undo=true, Close=true, Wheel=true, Anywhere=true;
    public int Edge=1, Offset=500;
    public int DragThreshold=56, CompassDelayMs=300;
    public static readonly string AppVersion=ReadAppVersion();
    static string ReadAppVersion(){
        try {
            string raw=Application.ProductVersion;
            if(!String.IsNullOrEmpty(raw))return raw.Split('+')[0];
        } catch(Exception) {}
        return "1.10.0";
    }
    [DllImport("kernel32.dll", CharSet=CharSet.Unicode)]
    static extern int GetCurrentPackageFullName(ref int length, System.Text.StringBuilder fullName);
    [DllImport("kernel32.dll", CharSet=CharSet.Unicode)]
    static extern int GetCurrentPackageFamilyName(ref uint length, System.Text.StringBuilder familyName);
    const int ErrorInsufficientBuffer=122;
    public static readonly bool IsStoreBuild=DetectStoreBuild();
    static bool DetectStoreBuild(){
#if FLICK_STORE
        return true;
#else
        try {
            int length=0;
            return GetCurrentPackageFullName(ref length,null)==ErrorInsufficientBuffer;
        } catch(EntryPointNotFoundException) { return false; }
        catch(Exception) { return false; }
#endif
    }
    public static bool StartWithWindows(){
#if FLICK_SMOKE || FLICK_STORE
        return false;
#else
        if(IsStoreBuild)return false;
        try {
            using(var key=Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run",false))
                return key!=null && key.GetValue("Flick")!=null;
        } catch(Exception) { return false; }
#endif
    }
    public static void SetStartWithWindows(bool enabled){
#if !FLICK_SMOKE && !FLICK_STORE
        if(IsStoreBuild)return;
        using(var key=Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run",true)){
            if(key==null)return;
            if(enabled)key.SetValue("Flick","\""+Application.ExecutablePath+"\" --background");
            else key.DeleteValue("Flick",false);
        }
#endif
    }
    static readonly HashSet<string> BlockedSet=new HashSet<string>("flick flake keepass keepassxc bitwarden 1password lastpass nordpass dashlane protonpass credentialuibroker consent logonui lockapp mstsc msrdc windowssecurity securityhealthsystray winlogon gamebar cs2 valorant-win64-shipping fortniteclient-win64-shipping gta5 minecraft.windows".Split(' '),StringComparer.OrdinalIgnoreCase);
    static readonly HashSet<string> BuiltInAppSet=BuildBuiltInAppSet();
    static HashSet<string> BuildBuiltInAppSet(){
        var set=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach(var p in CreateProfiles())if(p!=null && !String.IsNullOrEmpty(p.App))set.Add(p.App);
        return set;
    }
    public static bool IsBuiltIn(string app){return app!=null && BuiltInAppSet.Contains(app);}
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
        return String.IsNullOrEmpty(app) || BlockedSet.Contains(app);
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
        if(IsExcluded(app) || String.IsNullOrEmpty(cls))return null;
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
            bool isLegacySystemFallback=!old.App.StartsWith("@") &&
                (current=="||Left desktop||||||Right desktop|Pocket|Clipboard history" ||
                 current=="||Left desktop||||||Screenshot|Pocket|Clipboard history" ||
                 current=="|||||||Screenshot|Pocket|Clipboard history");
            if((Profile.Editor(old.App) && current=="|Ctrl+N|Ctrl+Shift+T|Ctrl+W|Alt+Left|Alt+Right|Ctrl+PageUp|Ctrl+PageDown|Ctrl+Shift+P|Ctrl+P|F11") ||
               (Profile.Editor(old.App) && current=="|Ctrl+N|Ctrl+Shift+T|Ctrl+W|Alt+Left|Alt+Right|Ctrl+PageUp|Ctrl+PageDown||Ctrl+P|F11") ||
               (old.App=="Taskmgr" && current=="||||||||||") ||
               (old.App=="explorer" && current=="|Ctrl+T||Ctrl+W|Alt+Left|Alt+Right|Ctrl+Shift+Tab|Ctrl+Tab|||F11") ||
               (old.App=="@all" && current=="||||||||||") ||
               isLegacySystemFallback ||
               current==previous || current=="|Task view|Left desktop|Desktop|Volume down|Volume up|||Right desktop|Mute|Screenshot")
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
        // Normalize ExcludedApps cleanly (backward compatible with older XML files).
        var ex=new List<string>();
        var exSeen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if(ExcludedApps!=null){
            foreach(string raw in ExcludedApps){
                string n=NormalizeAppName(raw);
                if(n.Length>0 && !n.StartsWith("@") && !Blocked(n) && exSeen.Add(n))ex.Add(n);
            }
        }
        ex.Sort(StringComparer.OrdinalIgnoreCase);
        ExcludedApps=ex.ToArray();
        if(QuickAssignHotkey==null)QuickAssignHotkey=DefaultQuickAssignHotkey;
        else QuickAssignHotkey=QuickAssignHotkey.Trim();
    }
    public static string DataFolder { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Flick"); } }
    public static string ResolvedDataFolder(){
        string logical=DataFolder;
        if(!IsStoreBuild)return logical;
        try {
            uint len=0;
            if(GetCurrentPackageFamilyName(ref len,null)==ErrorInsufficientBuffer && len>0){
                var buf=new System.Text.StringBuilder((int)len);
                if(GetCurrentPackageFamilyName(ref len,buf)==0){
                    string family=buf.ToString();
                    if(!String.IsNullOrEmpty(family)){
                        string virt=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Packages",family,"LocalCache","Local","Flick");
                        if(Directory.Exists(virt))return virt;
                    }
                }
            }
        } catch(EntryPointNotFoundException) {}
        catch(Exception) {}
        return logical;
    }
    public static string FilePath { get { return Path.Combine(DataFolder,"settings.xml"); } }
    static string PathName { get { return FilePath; } }
    public static string CreateBackup(string path){
        if(String.IsNullOrEmpty(path) || !File.Exists(path))return null;
        string dir=Path.GetDirectoryName(path);
        if(!String.IsNullOrEmpty(dir))Directory.CreateDirectory(dir);
        long expectedLen=new FileInfo(path).Length;
        string stamp=DateTime.Now.ToString("yyyyMMdd-HHmmss-fff");
        string backup=Path.Combine(dir ?? "","settings.backup-"+stamp+".xml");
        int seq=2;
        while(File.Exists(backup)){
            backup=Path.Combine(dir ?? "","settings.backup-"+stamp+"-"+seq+".xml");
            seq++;
        }
        File.Copy(path,backup,false);
        var info=new FileInfo(backup);
        if(!info.Exists || info.Length!=expectedLen)
            throw new IOException("Backup verification failed for "+backup);
        // Keep only the 5 most recent backups so disk usage stays bounded.
        try {
            var files=new List<FileInfo>(new DirectoryInfo(dir ?? ".").GetFiles("settings.backup-*.xml"));
            files.Sort(delegate(FileInfo a,FileInfo b){return b.Name.CompareTo(a.Name);});
            for(int i=5;i<files.Count;i++){
                try{files[i].Delete();}catch(Exception){}
            }
        } catch(Exception){}
        return backup;
    }
    public static void CommitWithBackup(string path,Settings next,out string backupPath){
        if(next==null)throw new ArgumentNullException("next");
        // Back up first; any failure aborts before touching the target settings file.
        backupPath=CreateBackup(path);
        next.SaveTo(path);
    }
    public static Settings CreateDefaults(bool preserveGuideSeen){
        return new Settings{GuideSeen=preserveGuideSeen};
    }
    public static Settings LoadFrom(string path)
    {
        using(var file=File.OpenRead(path)){
            var s=(Settings)new XmlSerializer(typeof(Settings)).Deserialize(file);
            if(s.Profiles==null || s.Profiles.Length<3 || s.Edge<0 || s.Edge>3 || s.Offset<0 || s.Offset>1000) throw new InvalidDataException("Invalid settings file.");
            if(!Enum.IsDefined(typeof(ThemeMode),s.Theme)) s.Theme=ThemeMode.System;
            s.DragThreshold=Math.Max(32,Math.Min(110,s.DragThreshold<=0?56:s.DragThreshold));
            s.CompassDelayMs=Math.Max(0,Math.Min(1000,s.CompassDelayMs<0?300:s.CompassDelayMs));
            if(s.QuickAssignHotkey==null)s.QuickAssignHotkey=DefaultQuickAssignHotkey;
            s.QuickAssignHotkey=s.QuickAssignHotkey.Trim();
            if(s.QuickAssignHotkey.Length>0){
                uint m,v;
                if(!ParseHotKey(s.QuickAssignHotkey,out m,out v))
                    throw new InvalidDataException("Invalid QuickAssign shortcut: "+s.QuickAssignHotkey);
            }
            var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for(int i=0;i<s.Profiles.Length;i++){
                var p=s.Profiles[i];
                if(p==null || String.IsNullOrWhiteSpace(p.App) || !seen.Add(p.App) || p.Map==null || p.Map.Length!=Profile.Labels.Length)
                    throw new InvalidDataException("Invalid profile entry.");
                for(int slot=0;slot<p.Map.Length;slot++){
                    string v=p.Map[slot];
                    Profile.KeysFor(v);
                    if(p.App=="@shell" && !String.IsNullOrWhiteSpace(v) && !Profile.SystemAction(v))
                        throw new InvalidDataException("Invalid system action in @shell: "+v);
                    if((slot==6 || slot==7) && WindowAction(v))
                        throw new InvalidDataException("Window switching is not allowed in scroll slots.");
                    if(v=="Duplicate URL" && !p.UsesBrowser)
                        throw new InvalidDataException("Duplicate URL is only valid in browser profiles.");
                }
            }
            s.Upgrade();return s;
        }
    }
    public static Settings Load()
    {
        try { return LoadFrom(PathName); }
        catch(Exception){ return new Settings(); }
    }
    public void SaveTo(string path)
    {
        string dir=Path.GetDirectoryName(path);
        if(!String.IsNullOrEmpty(dir))Directory.CreateDirectory(dir);
        string tmp=path+".tmp";
        try{
            using(var file=File.Create(tmp)) new XmlSerializer(typeof(Settings)).Serialize(file,this);
            if(File.Exists(path)) File.Replace(tmp,path,null);
            else File.Move(tmp,path);
        }catch(Exception){
            try{if(File.Exists(tmp))File.Delete(tmp);}catch(Exception){}
            throw;
        }
    }
    public void Save()
    {
        SaveTo(PathName);
    }
}
