using System;

static class DevApps
{
    public static void Register(Action<string,string> pack)
    {
        pack("idea64,webstorm64,clion64,goland64,phpstorm64,pycharm64,rubymine64",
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
        pack("devenv",
            "New file|Ctrl+N;Open file|Ctrl+O;Close document|Ctrl+F4;;;" +
            "Previous tab|Ctrl+PageUp;Next tab|Ctrl+PageDown;Quick Launch|Ctrl+Q;Find|Ctrl+F;Full screen|Alt+Shift+Enter");
        pack("notepad++",
            "New file|Ctrl+N;Reopen closed file|Ctrl+Shift+T;Close file|Ctrl+W;;;" +
            "Previous tab|Ctrl+PageUp;Next tab|Ctrl+PageDown;;Find|Ctrl+F;Full screen|F11");
        pack("sublime_text",
            "New file|Ctrl+N;Reopen closed tab|Ctrl+Shift+T;Close tab|Ctrl+W;;;" +
            "Previous tab|Ctrl+Shift+Tab;Next tab|Ctrl+Tab;Command palette|Ctrl+Shift+P;Find|Ctrl+F;Full screen|F11");
        pack("GitHubDesktop",
            "New repository|Ctrl+N;Add local repository|Ctrl+O;;Changes|Ctrl+1;History|Ctrl+2;;;" +
            "Show repositories|Ctrl+T;;Full screen|F11");
        pack("gitkraken",
            "New tab|Ctrl+T;Open repository|Ctrl+Shift+O;;;;Previous tab|Ctrl+Shift+Tab;Next tab|Ctrl+Tab;" +
            "Command palette|Ctrl+P;Find|Ctrl+F;Toggle left panel|Ctrl+J");
        pack("wezterm-gui",
            "New window|Ctrl+Shift+N;;;Focus left pane|Ctrl+Shift+Left;Focus right pane|Ctrl+Shift+Right;" +
            "Previous tab|Ctrl+Shift+Tab;Next tab|Ctrl+Tab;Command palette|Ctrl+Shift+P;Find|Ctrl+Shift+F;Full screen|Alt+Enter");
    }
}
