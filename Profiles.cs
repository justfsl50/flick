using System;
using System.IO;
using System.Windows.Forms;
using System.Xml.Serialization;
using System.Collections.Generic;

public enum Mode { Dynamic, Floating, Invisible }
public sealed class Profile
{
    public string App;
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
        if(Map[i]!=Defaults(App).Map[i])return Map[i];
        if(App=="Code" && i==1)return "New file";
        if(App=="Code" && i==9)return "Quick open";
        return Labels[i];
    }
    public static readonly string[] Labels={"","New tab","Restore","Close","Back","Forward","Previous","Next","Duplicate","History","Full screen"};
    public static Profile Defaults(string app)
    {
        if(app=="Code") return new Profile(app,false,"|Ctrl+N|Ctrl+Shift+T|Ctrl+W|Alt+Left|Alt+Right|Ctrl+PageUp|Ctrl+PageDown||Ctrl+P|F11");
        if(app=="explorer") return new Profile(app,false,"|Ctrl+T||Ctrl+W|Alt+Left|Alt+Right|Ctrl+Shift+Tab|Ctrl+Tab|||F11");
        return new Profile("brave",true,"|Ctrl+T|Ctrl+Shift+T|Ctrl+W|Alt+Left|Alt+Right|Ctrl+PageUp|Ctrl+PageDown|Duplicate URL|Ctrl+H|F11");
    }
    public static string KeysFor(string value)
    {
        if(String.IsNullOrWhiteSpace(value)) return null;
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
    public bool Trails=true, Preview=true, Undo=true, Close=true, Wheel=true, Anywhere=true;
    public int Edge=1, Offset=500;
    public Profile[] Profiles={Profile.Defaults("brave"),Profile.Defaults("Code"),Profile.Defaults("explorer")};
    static string PathName { get {return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Flick","settings.xml");} }
    public static Settings Load()
    {
        try {
            using(var file=File.OpenRead(PathName)){
                var s=(Settings)new XmlSerializer(typeof(Settings)).Deserialize(file);
                if(s.Profiles.Length!=3 || s.Edge<0 || s.Edge>3 || s.Offset<0 || s.Offset>1000) return new Settings();
                var clean=new Settings();
                for(int i=0;i<3;i++){
                    var p=s.Profiles[i];
                    if(p.App!=clean.Profiles[i].App || p.Map.Length!=Profile.Labels.Length) return clean;
                    foreach(string v in p.Map) Profile.KeysFor(v);
                }
                return s;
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


