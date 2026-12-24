using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Collections.Generic;

static class Shortcuts {
    // Each position follows Command order. Empty positions stay unassigned.
    static readonly Dictionary<string,string[]> Packs=new Dictionary<string,string[]>(StringComparer.OrdinalIgnoreCase);
    internal static IEnumerable<string> Applications {get{return Packs.Keys;}}
    static Shortcuts(){
        DevApps.Register(Pack);
        WorkApps.Register(Pack);
        SocialApps.Register(Pack);
        Pack("Claude","New chat|Ctrl+N;;;;;Previous chat|Ctrl+Shift+Tab;Next chat|Ctrl+Tab;Commands|Ctrl+K;Search chats|Ctrl+Shift+K;Sidebar|Ctrl+B");
        Pack("Antigravity","New conversation|Ctrl+N;Search files|Ctrl+P;;Back|Ctrl+[;Forward|Ctrl+];Previous chat|Alt+Up;Next chat|Alt+Down;Commands|Ctrl+Shift+P;Search chats|Ctrl+K;Focus prompt|Ctrl+L");
        Pack("Antigravity IDE","New file|Ctrl+N;Reopen editor|Ctrl+Shift+T;;Back|Alt+Left;Forward|Alt+Right;Previous editor|Ctrl+PageUp;Next editor|Ctrl+PageDown;Commands|Ctrl+Shift+P;Quick open|Ctrl+P;Focus prompt|Ctrl+L");
        Pack("Kiro","New file|Ctrl+N;Reopen editor|Ctrl+Shift+T;;Back|Alt+Left;Forward|Alt+Right;Previous editor|Ctrl+PageUp;Next editor|Ctrl+PageDown;Commands|Ctrl+Shift+P;Quick open|Ctrl+P;Open chat|Ctrl+L");
        Pack("ChatGPT,Codex","New chat|Ctrl+N;Reopen tab|Ctrl+Shift+T;;Back|Ctrl+[;Forward|Ctrl+];Previous chat|Ctrl+Shift+Tab;Next chat|Ctrl+Tab;Commands|Ctrl+Shift+P;Find in chat|Ctrl+F;Sidebar|Ctrl+B");
        Pack("Perplexity,Gemini,Grok,DeepSeek,Copilot,Poe","New chat|Ctrl+N;;;Back|Alt+Left;Forward|Alt+Right;Previous chat|Ctrl+Shift+Tab;Next chat|Ctrl+Tab;Commands|Ctrl+K;Search chats|Ctrl+F;Sidebar|Ctrl+B");
        Pack("LM Studio,Ollama,Jan,Cherry Studio,Msty","New chat|Ctrl+N;;;Back|Alt+Left;Forward|Alt+Right;Previous chat|Ctrl+Shift+Tab;Next chat|Ctrl+Tab;Commands|Ctrl+K;Search chats|Ctrl+F;Sidebar|Ctrl+B");
        Pack("AnythingLLM","New chat|Ctrl+N;;;Back|Alt+Left;Forward|Alt+Right;Previous chat|Ctrl+Shift+Tab;Next chat|Ctrl+Tab;Model selector|Ctrl+Shift+L;Chat settings|Ctrl+Shift+C;LLM prefs|Ctrl+L");
        Pack("Notion","New page|Ctrl+N;Reopen tab|Ctrl+Shift+T;Close tab|Ctrl+W;Back|Ctrl+[;Forward|Ctrl+];Previous tab|Ctrl+Shift+Tab;Next tab|Ctrl+Tab;New tab|Ctrl+T;Search|Ctrl+P;Find|Ctrl+F");
        Pack("Logseq,Anytype,Capacities,Craft,Reflect","New page|Ctrl+N;Quick open|Ctrl+O;Close tab|Ctrl+W;Back|Alt+Left;Forward|Alt+Right;Previous tab|Ctrl+Shift+Tab;Next tab|Ctrl+Tab;Command palette|Ctrl+K;Find|Ctrl+F;Toggle sidebar|Ctrl+B");
        Pack("notepad,WINWORD,EXCEL,POWERPNT","New|Ctrl+N;Open|Ctrl+O;;;;;;Copy|Ctrl+C;Find|Ctrl+F;Select all|Ctrl+A");
        Pack("slack","New message|Ctrl+N;;;Back|Alt+Left;Forward|Alt+Right;Previous channel|Alt+Up;Next channel|Alt+Down;Jump to|Ctrl+K;Find|Ctrl+F;");
    }
    static void Pack(string apps,string spec){
        var fields=(";"+spec).Split(';');
        if(fields.Length!=11)throw new InvalidOperationException(apps);
        foreach(var field in fields){
            if(field=="")continue;
            var pair=field.Split('|');
            if(pair.Length!=2 || pair[0].Trim()=="" || Profile.KeysFor(pair[1])==null)
                throw new InvalidOperationException(apps+" invalid shortcut "+field);
        }
        foreach(string app in apps.Split(','))Packs.Add(app.Trim(),fields);
    }
    public static bool Known(string app){return app!=null && Packs.ContainsKey(app);}
    public static string PreviousPreset(string app){
        switch(app.ToUpperInvariant()){
            case "CHATGPT":case "CODEX":
                return "|Ctrl+N|Ctrl+Shift+T|Ctrl+W|Ctrl+[|Ctrl+]|Ctrl+Shift+Tab|Ctrl+Tab|Ctrl+Shift+P|Ctrl+F|Ctrl+B";
            case "NOTEPAD":case "WINWORD":case "EXCEL":case "POWERPNT":
                return "|Ctrl+N|Ctrl+O|Ctrl+S|Ctrl+Z|Ctrl+Y|||Ctrl+C|Ctrl+F|Ctrl+A";
            default:return null;
        }
    }
    public static Profile Preset(string app){
        if(!Known(app))return null;
        return new Profile(app,true,String.Join("|",Array.ConvertAll(Packs[app],v=>v==""?"":v.Split('|')[1])));
    }
    public static string Caption(string app,string key){
        if(Known(app))foreach(var item in Packs[app])
            if(item.EndsWith("|"+key,StringComparison.OrdinalIgnoreCase))return item.Split('|')[0];
        return null;
    }
    [DllImport("user32.dll")]static extern IntPtr GetMenu(IntPtr window);
    [DllImport("user32.dll")]static extern int GetMenuItemCount(IntPtr menu);
    [DllImport("user32.dll")]static extern IntPtr GetSubMenu(IntPtr menu,int index);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetMenuString(IntPtr menu,uint pos,StringBuilder text,int size,uint flags);
    [DllImport("user32.dll")]static extern uint GetMenuState(IntPtr menu,uint index,uint flags);
    // Never run raw text from an app. Both the intent and the chord must match.
    static readonly string[] rules={
        "1|new,new file,new window,new document,new message,new chat,new page,new project|Ctrl+N,Ctrl+Shift+N",
        "1|new tab,open new tab|Ctrl+T,Ctrl+Shift+T",
        "2|reopen closed tab,restore closed tab,reopen tab|Ctrl+Shift+T",
        "2|open,open file,open document|Ctrl+O",
        "3|close tab,close current tab|Ctrl+W,Ctrl+F4",
        "4|back,go back,navigate back|Alt+Left,Ctrl+[",
        "5|forward,go forward,navigate forward|Alt+Right,Ctrl+]",
        "6|previous tab,select previous tab,switch to previous tab|Ctrl+Shift+Tab,Ctrl+PageUp",
        "7|next tab,select next tab,switch to next tab|Ctrl+Tab,Ctrl+PageDown",
        "8|command palette,show all commands,commands,find action,quick actions|Ctrl+Shift+P,Ctrl+Shift+A,Ctrl+K",
        "8|split pane,split editor,split right|Ctrl+Shift+D",
        "8|copy|Ctrl+C",
        "9|find,search,find in page,find in files,find in document,quick open,go to file|Ctrl+F,Ctrl+Shift+F,Ctrl+P",
        "10|full screen,toggle full screen,fullscreen|F11",
        "10|toggle sidebar,toggle primary side bar,sidebar|Ctrl+B",
        "10|open chat,focus prompt,ai chat|Ctrl+L,Ctrl+I,Ctrl+Alt+I",
        "10|select all|Ctrl+A"
    };
    public static void Learn(Profile p,string text){
        if(String.IsNullOrEmpty(text)||text.Length>180)return;
        var pair=text.Split('\t');if(pair.Length!=2)return;
        string name=pair[0].Replace("&","").Trim().TrimEnd('.','\u2026').Trim().ToLowerInvariant();
        string key=pair[1].Replace(" ","").ToUpperInvariant().Replace("CONTROL+","CTRL+").Replace("PGUP","PAGEUP").Replace("PGDN","PAGEDOWN");
        foreach(string spec in rules){
            var fields=spec.Split('|');int i=int.Parse(fields[0]);
            bool occupied=p.Map[i]!="" && (p.App.StartsWith("@") || !Profile.SystemAction(p.Map[i]));
            if(occupied || Array.IndexOf(fields[1].Split(','),name)<0)continue;
            // Permit a modified app-specific accelerator on a small set of intents.
            // Never accept close, quit, deletion, clipboard or unmodified text keys here.
            if((i==1 || i==6 || i==7 || i==9) && key.StartsWith("CTRL+SHIFT+") &&
               key.Length==12 && "ABDEFGHIJKLMNOPRTUY".IndexOf(key[11])>=0){
                p.Map[i]="Ctrl+Shift+"+key[11];
                p.Learned[i]=p.Map[i]+"|"+Char.ToUpperInvariant(name[0])+name.Substring(1);
                return;
            }
            foreach(string allowed in fields[2].Split(','))if(allowed.ToUpperInvariant()==key){
                p.Map[i]=allowed;
                p.Learned[i]=allowed+"|"+Char.ToUpperInvariant(name[0])+name.Substring(1);return;
            }
        }
    }
    static void Visit(IntPtr menu,Profile p,int depth,ref int budget){
        if(menu==IntPtr.Zero || depth>5)return;
        var buf=new StringBuilder(192);
        for(int i=0,n=GetMenuItemCount(menu);i<n && budget>0;i++){
            budget--;
            if((GetMenuState(menu,(uint)i,0x400)&3)!=0)continue;
            var sub=GetSubMenu(menu,i);
            if(sub!=IntPtr.Zero)Visit(sub,p,depth+1,ref budget);
            else if(GetMenuString(menu,(uint)i,buf,buf.Capacity,0x400)>0)Learn(p,buf.ToString());
        }
    }
    public static Profile FromMenu(IntPtr window,string app,Profile fallback){
        var p=new Profile(app,fallback.Enabled,String.Join("|",fallback.Map));
        int budget=256;Visit(GetMenu(window),p,0,ref budget);return p;
    }
    public static Profile Complete(Profile p){
        return p.Snapshot();
    }
    public static IEnumerable<string[]> For(Profile p){
        if(Known(p.App))foreach(var item in Packs[p.App])if(item!="")yield return item.Split('|');
        string list="Find|Ctrl+F;Copy|Ctrl+C;Paste|Ctrl+V;Select all|Ctrl+A;Undo|Ctrl+Z";
        if(p.UsesBrowser)list="New tab|Ctrl+T;Reopen tab|Ctrl+Shift+T;Address bar|Ctrl+L;Search tabs|Ctrl+Shift+A;Reload|Ctrl+R;Downloads|Ctrl+J;Bookmark|Ctrl+D;"+list;
        else if(Profile.Editor(p.App))list="Command palette|Ctrl+Shift+P;Go to file|Ctrl+P;Search project|Ctrl+Shift+F;Toggle sidebar|Ctrl+B;Save|Ctrl+S;"+list;
        else if(p.App=="WindowsTerminal")list="New tab|Ctrl+Shift+T;Split pane|Ctrl+Shift+D;Commands|Ctrl+Shift+P;Find|Ctrl+Shift+F";
        else if(p.App=="explorer")list="New folder|Ctrl+Shift+N;Rename|F2;Go up|Alt+Up;Address bar|Ctrl+L;New tab|Ctrl+T;"+list;
        else if(p.App=="Taskmgr")list="Refresh|F5;Filter|Alt+F";
        else if(p.App=="SystemSettings")list="Back|Alt+Left;Find|Ctrl+F";
        else if(p.App=="Spotify")list="Search|Ctrl+L;Next track|Ctrl+Right;Previous track|Ctrl+Left";
        foreach(var pair in list.Split(';'))yield return pair.Split('|');
    }
}
