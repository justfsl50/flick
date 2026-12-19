using System;

static class SocialApps
{
    public static void Register(Action<string,string> pack)
    {
        // The ten positions follow Command order. Empty positions stay unassigned.
        pack("Discord",
            "Create or join a server|Ctrl+Shift+N;;;Previous server|Ctrl+Alt+Left;Next server|Ctrl+Alt+Right;" +
            "Previous channel|Alt+Up;Next channel|Alt+Down;Quick switcher|Ctrl+K;Search current channel|Ctrl+F;Channel member list|Ctrl+U");
        pack("ms-teams",
            "New chat|Ctrl+N;Open conversation in new window|Ctrl+O;;Back|Alt+Left;Forward|Alt+Right;" +
            "Previous section|Ctrl+Shift+F6;Next section|Ctrl+F6;History menu|Ctrl+H;Find in chat or channel|Ctrl+F;Details pane|Alt+P");
        pack("OUTLOOK",
            "New email|Ctrl+Shift+M;Open address book|Ctrl+Shift+B;;Back|Alt+Left;Forward|Alt+Right;" +
            ";;Tell Me|Alt+Q;Search|F3;");
        pack("olk",
            "New item|Ctrl+N;Open message in new window|Shift+Enter;;Mail|Ctrl+1;Calendar|Ctrl+2;" +
            ";;;Search|Ctrl+E;Folder pane|Ctrl+Y");
        pack("thunderbird",
            "New email|Ctrl+N;Reopen closed tab|Ctrl+Shift+T;Close tab|Ctrl+F4;;;" +
            "Previous tab|Ctrl+PageUp;Next tab|Ctrl+PageDown;Context menu|Shift+F10;Search all messages|Ctrl+K;Message pane|F8");
        pack("Telegram",
            ";Open contacts|Ctrl+J;;Previous folder|Ctrl+Shift+Up;Next folder|Ctrl+Shift+Down;" +
            "Previous chat|Alt+Up;Next chat|Alt+Down;;Search selected chat|Ctrl+F;");
        pack("WhatsApp",
            "New chat|Ctrl+Alt+N;;;;;" +
            "Previous chat|Ctrl+[;Next chat|Ctrl+];Settings|Alt+S;Search current chat|Ctrl+Shift+F;Chat info|Alt+I");
        pack("Zoom",
            "New chat|Ctrl+N;;;Back in chat history|Alt+Left;Forward in chat history|Alt+Right;" +
            "Previous product tab|Ctrl+Shift+Tab;Next product tab|Ctrl+Tab;;Search|Ctrl+F;Meeting fullscreen|Alt+F");
        pack("vlc",
            ";Open file|Ctrl+O;;Seek backward|Shift+Left;Seek forward|Shift+Right;" +
            ";;Preferences|Ctrl+P;;Playlist|Ctrl+L");
    }
}
