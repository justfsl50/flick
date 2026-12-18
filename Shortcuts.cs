using System.Collections.Generic;

static class Shortcuts {
    public static IEnumerable<string[]> For(Profile p){
        string list="Find|Ctrl+F;Copy|Ctrl+C;Paste|Ctrl+V;Select all|Ctrl+A;Undo|Ctrl+Z";
        if(p.UsesBrowser)list="New tab|Ctrl+T;Reopen tab|Ctrl+Shift+T;Address bar|Ctrl+L;Search tabs|Ctrl+Shift+A;Reload|Ctrl+R;Downloads|Ctrl+J;Bookmark|Ctrl+D;"+list;
        else if(Profile.Editor(p.App))list="Command palette|Ctrl+Shift+P;Go to file|Ctrl+P;Search project|Ctrl+Shift+F;Toggle sidebar|Ctrl+B;Save|Ctrl+S;"+list;
        else if(p.App=="WindowsTerminal")list="New tab|Ctrl+Shift+T;Split pane|Ctrl+Shift+D;Commands|Ctrl+Shift+P;Find|Ctrl+Shift+F";
        else if(p.App=="explorer")list="New folder|Ctrl+Shift+N;Rename|F2;Go up|Alt+Up;Address bar|Ctrl+L;New tab|Ctrl+T;"+list;
        else if(p.App=="Taskmgr")list="Refresh|F5;Find|Ctrl+F";
        else if(p.App=="SystemSettings")list="Back|Alt+Left;Find|Ctrl+F";
        else if(p.App=="Spotify")list="Search|Ctrl+L;Next track|Ctrl+Right;Previous track|Ctrl+Left";
        foreach(var pair in list.Split(';'))yield return pair.Split('|');
    }
}
