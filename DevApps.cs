using System;

static class DevApps
{
    public static void Register(Action<string, string> pack)
    {
        // JetBrains family
        pack("idea64,webstorm64,clion64,goland64,phpstorm64,pycharm64,rubymine64,rustrover64,aqua64",
            "New item|Alt+Insert;Go to file|Ctrl+Shift+N;Close editor tab|Ctrl+F4;" +
            "Back|Ctrl+Alt+Left;Forward|Ctrl+Alt+Right;Previous tab|Alt+Left;Next tab|Alt+Right;" +
            "Find action|Ctrl+Shift+A;Find|Ctrl+F;Project panel|Alt+1");
        pack("datagrip64",
            ";Recent files and consoles|Ctrl+E;;;;;;Find action|Ctrl+Shift+A;;Toggle editor focus|Ctrl+Shift+F12");
        pack("rider64",
            "New file|Alt+Insert;Open solution or project|Ctrl+Shift+O;Close editor tab|Ctrl+F4;;;" +
            "Previous tab|Alt+Left;Next tab|Alt+Right;Find action|Ctrl+Shift+A;Find|Ctrl+F;Project panel|Alt+1");
        pack("studio64",
            ";Go to file|Ctrl+Shift+N;Close editor tab|Ctrl+F4;;;" +
            "Previous tab|Alt+Left;Next tab|Alt+Right;Find action|Ctrl+Shift+A;Find|Ctrl+F;Project panel|Alt+1");

        // Modern 2026 & AI code editors
        pack("Zed",
            "New file|Ctrl+N;Reopen tab|Ctrl+Shift+T;Close tab|Ctrl+W;" +
            "Back|Alt+Left;Forward|Alt+Right;Previous tab|Ctrl+PageUp;Next tab|Ctrl+PageDown;" +
            "Command palette|Ctrl+Shift+P;Quick open|Ctrl+P;Toggle dock|Ctrl+B");
        pack("Trae",
            "New file|Ctrl+N;Reopen editor|Ctrl+Shift+T;Close editor|Ctrl+W;" +
            "Back|Alt+Left;Forward|Alt+Right;Previous editor|Ctrl+PageUp;Next editor|Ctrl+PageDown;" +
            "Command palette|Ctrl+Shift+P;Quick open|Ctrl+P;Open chat|Ctrl+U");
        pack("Void,PearAI,Positron,Devin",
            "New file|Ctrl+N;Reopen editor|Ctrl+Shift+T;Close editor|Ctrl+W;" +
            "Back|Alt+Left;Forward|Alt+Right;Previous editor|Ctrl+PageUp;Next editor|Ctrl+PageDown;" +
            "Command palette|Ctrl+Shift+P;Quick open|Ctrl+P;Open chat|Ctrl+L");
        pack("T3 Code,t3code",
            "New thread|Ctrl+N;Reopen tab|Ctrl+Shift+T;Close tab|Ctrl+W;" +
            "Back|Ctrl+[;Forward|Ctrl+];Previous thread|Ctrl+Shift+Tab;Next thread|Ctrl+Tab;" +
            "Command palette|Ctrl+K;Usage|Ctrl+U;Toggle sidebar|Ctrl+B");
        pack("Lapce",
            "New file|Ctrl+N;Open file|Ctrl+O;Close tab|Ctrl+W;" +
            "Back|Alt+Left;Forward|Alt+Right;Previous tab|Ctrl+PageUp;Next tab|Ctrl+PageDown;" +
            "Command palette|Ctrl+Shift+P;Go to file|Ctrl+P;Toggle panel|Ctrl+J");
        pack("fleet",
            "New file|Ctrl+N;Go to file|Ctrl+Shift+K;Close tab|Ctrl+W;" +
            "Back|Ctrl+Alt+Left;Forward|Ctrl+Alt+Right;Previous tab|Ctrl+PageUp;Next tab|Ctrl+PageDown;" +
            "Actions|Ctrl+K;Search|Ctrl+Shift+F;Toggle left panel|Ctrl+1");
        pack("neovide",
            ";;;Back|Ctrl+O;Forward|Ctrl+I;;;Command palette|Ctrl+Shift+P;Find|Ctrl+F;Full screen|F11");

        // Classic editors & IDEs
        pack("devenv",
            "New file|Ctrl+N;Open file|Ctrl+O;Close document|Ctrl+F4;;;" +
            "Previous tab|Ctrl+PageUp;Next tab|Ctrl+PageDown;Quick Launch|Ctrl+Q;Find|Ctrl+F;Full screen|Alt+Shift+Enter");
        pack("notepad++",
            "New file|Ctrl+N;Reopen closed file|Ctrl+Shift+T;Close file|Ctrl+W;;;" +
            "Previous tab|Ctrl+PageUp;Next tab|Ctrl+PageDown;;Find|Ctrl+F;Full screen|F11");
        pack("sublime_text",
            "New file|Ctrl+N;Reopen closed tab|Ctrl+Shift+T;Close tab|Ctrl+W;;;" +
            "Previous tab|Ctrl+Shift+Tab;Next tab|Ctrl+Tab;Command palette|Ctrl+Shift+P;Find|Ctrl+F;Full screen|F11");

        // Terminals (2026 GPU & AI terminals)
        pack("wezterm-gui",
            "New window|Ctrl+Shift+N;;;Focus left pane|Ctrl+Shift+Left;Focus right pane|Ctrl+Shift+Right;" +
            "Previous tab|Ctrl+Shift+Tab;Next tab|Ctrl+Tab;Command palette|Ctrl+Shift+P;Find|Ctrl+Shift+F;Full screen|Alt+Enter");
        pack("warp",
            "New tab|Ctrl+T;Reopen tab|Ctrl+Shift+T;;Previous pane|Ctrl+Alt+Left;Next pane|Ctrl+Alt+Right;" +
            "Previous tab|Ctrl+Shift+Tab;Next tab|Ctrl+Tab;Command palette|Ctrl+Shift+P;Search|Ctrl+R;Focus input|Ctrl+Shift+L");
        pack("ghostty",
            "New tab|Ctrl+Shift+T;;;Split left|Ctrl+Alt+Left;Split right|Ctrl+Alt+Right;" +
            "Previous tab|Ctrl+Shift+Tab;Next tab|Ctrl+Tab;Command palette|Ctrl+Shift+P;Find|Ctrl+Shift+F;Full screen|F11");
        pack("alacritty",
            "New window|Ctrl+Shift+N;;;;;;;Search|Ctrl+Shift+F;Copy|Ctrl+Shift+C;Full screen|F11");
        pack("kitty",
            "New tab|Ctrl+Shift+T;;;Previous window|Ctrl+Shift+[;Next window|Ctrl+Shift+];" +
            "Previous tab|Ctrl+Shift+Left;Next tab|Ctrl+Shift+Right;Scrollback|Ctrl+Shift+H;Find|Ctrl+Shift+F;Full screen|F11");

        // API, Database, Container & Git dev tools
        pack("Postman,Bruno,Insomnia",
            "New request|Ctrl+N;Reopen tab|Ctrl+Shift+T;Close tab|Ctrl+W;;;" +
            "Previous tab|Ctrl+Shift+Tab;Next tab|Ctrl+Tab;Command palette|Ctrl+K;Find|Ctrl+F;Toggle sidebar|Ctrl+B");
        pack("dbeaver,TablePlus",
            "New script|Ctrl+N;Open file|Ctrl+O;Close tab|Ctrl+W;;;" +
            "Previous tab|Ctrl+Shift+Tab;Next tab|Ctrl+Tab;Quick search|Ctrl+K;Find|Ctrl+F;Toggle sidebar|Ctrl+B");
        pack("Docker Desktop",
            ";;;Back|Alt+Left;Forward|Alt+Right;;;Command palette|Ctrl+K;Search|Ctrl+K;Full screen|F11");
        pack("GitHubDesktop",
            "New repository|Ctrl+N;Add local repository|Ctrl+O;;Changes|Ctrl+1;History|Ctrl+2;;;" +
            "Show repositories|Ctrl+T;;Full screen|F11");
        pack("gitkraken",
            "New tab|Ctrl+T;Open repository|Ctrl+Shift+O;;;;Previous tab|Ctrl+Shift+Tab;Next tab|Ctrl+Tab;" +
            "Command palette|Ctrl+P;Find|Ctrl+F;Toggle left panel|Ctrl+J");
        pack("Fork,sublime_merge",
            "New tab|Ctrl+T;Open repository|Ctrl+O;Close tab|Ctrl+W;;;" +
            "Previous tab|Ctrl+Shift+Tab;Next tab|Ctrl+Tab;Command palette|Ctrl+P;Find|Ctrl+F;Toggle sidebar|Ctrl+B");
        pack("OpenCode",
            "New session|Ctrl+N;Reopen tab|Ctrl+Shift+T;Close tab|Ctrl+W;Back|Alt+Left;Forward|Alt+Right;" +
            "Previous tab|Ctrl+Shift+Tab;Next tab|Ctrl+Tab;Command palette|Ctrl+P;New window|Ctrl+Shift+N;Toggle sidebar|Ctrl+B");
        pack("AiderDesk,Augment,Replit,Bolt,Lovable,v0",
            "New session|Ctrl+N;Reopen tab|Ctrl+Shift+T;Close tab|Ctrl+W;Back|Alt+Left;Forward|Alt+Right;" +
            "Previous tab|Ctrl+Shift+Tab;Next tab|Ctrl+Tab;Commands|Ctrl+K;Search|Ctrl+P;Toggle sidebar|Ctrl+B");
        pack("Wave,Tabby,Hyper,Termius",
            "New tab|Ctrl+Shift+T;Reopen tab|Ctrl+Shift+K;;Back|Alt+Left;Forward|Alt+Right;" +
            "Previous tab|Ctrl+Shift+Tab;Next tab|Ctrl+Tab;Command palette|Ctrl+Shift+P;Find|Ctrl+Shift+F;Full screen|F11");
        pack("MongoDBCompass,pgAdmin4,HeidiSQL",
            "New query|Ctrl+N;Open file|Ctrl+O;Close tab|Ctrl+W;;;" +
            "Previous tab|Ctrl+Shift+Tab;Next tab|Ctrl+Tab;Command palette|Ctrl+K;Find|Ctrl+F;Toggle sidebar|Ctrl+B");
        // Modern Windows file managers (Explorer alternatives)
        pack("Files,OneCommander",
            "New tab|Ctrl+T;Reopen tab|Ctrl+Shift+T;Close tab|Ctrl+W;Back|Alt+Left;Forward|Alt+Right;" +
            "Previous tab|Ctrl+Shift+Tab;Next tab|Ctrl+Tab;Address bar|Ctrl+L;Search|Ctrl+F;Full screen|F11");
        pack("dopus",
            "New tab|Ctrl+T;Reopen tab|Ctrl+Shift+T;Close tab|Ctrl+W;Back|Alt+Left;Forward|Alt+Right;" +
            "Previous tab|Ctrl+PageUp;Next tab|Ctrl+PageDown;Copy path|Ctrl+L;Find files|Ctrl+F;Dual display|F6");
        pack("TOTALCMD64",
            "New tab|Ctrl+T;;Close tab|Ctrl+W;;;Previous tab|Ctrl+Shift+Tab;Next tab|Ctrl+Tab;;Find|Ctrl+F;View file|F3");
    }
}
