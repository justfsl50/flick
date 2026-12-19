using System;

// Synthetic process, window-class and accessibility-menu inputs. Native menu
// extraction is exercised separately by Smoke's WinForms fixture.
static class AppChecks
{
    public static void Run()
    {
        var settings = new Settings();
        Command up = Gestures.Direction(0, -100, 56);
        Command down = Gestures.Direction(0, 100, 56);
        Require(up == Command.Open && down == Command.Close, "vertical direction");
        int count = 0;

        foreach (string browser in new[] {
            "Brave", "Chrome", "msedge", "firefox", "opera", "opera_gx", "vivaldi",
            "chromium", "thorium", "librewolf", "waterfox", "floorp", "zen", "arc",
            "duckduckgo", "mullvad-browser", "palemoon", "basilisk", "seamonkey", "wavebox"
        })
        {
            var route = Route(settings, browser, "Window");
            Require(route.UsesBrowser, browser + " browser profile");
            Require(route.Map[(int)up] == "Ctrl+T" && route.Map[(int)down] == "Ctrl+W",
                browser + " new and close tab");
            count++;
        }

        foreach (string editor in new[] { "Code", "Code - Insiders", "Cursor", "Windsurf", "VSCodium" })
        {
            var route = Route(settings, editor, "Chrome_WidgetWin_1");
            Require(route.App == editor && !route.UsesBrowser, editor + " editor profile");
            Require(route.Map[(int)up] == "Ctrl+N" && route.Map[(int)down] == "Ctrl+W",
                editor + " new and close editor");
            count++;
        }

        foreach (string documentApp in new[] { "notepad", "WINWORD", "EXCEL", "POWERPNT" })
        {
            var route = Route(settings, documentApp, "Window");
            Require(route.App == documentApp && route.Map[(int)up] == "Ctrl+N",
                documentApp + " new document");
            Require(route.Map[(int)down] == "", documentApp + " down is unassigned");
            count++;
        }

        foreach (var item in new[] {
            new[] { "CHATGPT", "Window", "ChatGPT", "New chat" },
            new[] { "Codex", "Window", "Codex", "New chat" },
            new[] { "Notion", "Window", "Notion", "New page" },
            new[] { "slack", "Window", "slack", "New message" },
            new[] { "explorer", "CabinetWClass", "explorer", "New tab" },
            new[] { "WindowsTerminal", "CASCADIA_HOSTING_WINDOW_CLASS", "WindowsTerminal", "New tab" },
            new[] { "Spotify", "Chrome_WidgetWin_1", "Spotify" },
            new[] { "Taskmgr", "TaskManagerWindow", "Taskmgr" },
            new[] { "SystemSettings", "ApplicationFrameWindow", "SystemSettings" },
            new[] { "ApplicationFrameHost", "ApplicationFrameWindow", "@all" },
            new[] { "explorer", "ExploreWClass", "explorer" },
            new[] { "explorer", "Shell_TrayWnd", "@shell" },
            new[] { "explorer", "Shell_SecondaryTrayWnd", "@shell" },
            new[] { "explorer", "Progman", "@shell" },
            new[] { "explorer", "WorkerW", "@shell" }
        })
        {
            var route = Route(settings, item[0], item[1]);
            Require(route.App == item[2], item[0] + "/" + item[1] + " profile");
            if (item.Length == 4) Require(route.Label(up) == item[3], item[0] + " create label");
            count++;
        }
        Require(Route(settings, "Notion", "Window").Map[(int)down] == "Ctrl+W", "Notion close tab");
        Require(Route(settings, "ChatGPT", "Window").Map[(int)down] == "", "ChatGPT down is unassigned");
        Require(Route(settings, "Codex", "Window").Map[(int)down] == "", "Codex down is unassigned");

        foreach (string protectedApp in new[] {
            "Flick", "KeePassXC", "Bitwarden", "1Password", "CredentialUIBroker", "consent",
            "LogonUI", "LockApp", "mstsc", "WindowsSecurity", "GameBar", "cs2"
        })
        {
            Require(settings.Resolve(protectedApp, "Window") == null, protectedApp + " protected process");
            count++;
        }
        Require(settings.Resolve("Chrome", "#32770") == null, "browser modal dialog");
        Require(settings.Resolve("Code", "#32768") == null, "editor native menu");
        Require(settings.Resolve("explorer", "Window") == null, "unrecognized Explorer window");
        Require(settings.Resolve("Example", "Shell_TrayWnd") == null, "shell class without Explorer");

        var fallback = Route(settings, "UnlistedTabHost", "Window");
        Require(fallback.App == "@all", "unknown program fallback");
        var discovered = Profile.Defaults("UnlistedTabHost");
        Shortcuts.Learn(discovered, "Close window\tCtrl+W");
        Shortcuts.Learn(discovered, "Close tab\tAlt+F4");
        Shortcuts.Learn(discovered, "Delete\tCtrl+N");
        Require(discovered.Map[(int)up] == "" && discovered.Map[(int)down] == "", "unsafe discovery input");
        Shortcuts.Learn(discovered, "&New tab...\tControl + T");
        Shortcuts.Learn(discovered, "Close current tab\tCtrl+F4");
        Shortcuts.Learn(discovered, "&Find\u2026\tCtrl+F");
        Require(discovered.Map[(int)up] == "Ctrl+T" && discovered.Label(up) == "New tab", "learned new tab");
        Require(discovered.Map[(int)down] == "Ctrl+F4" && discovered.Label(down) == "Close current tab", "learned close tab");
        Require(discovered.Map[(int)Command.History] == "Ctrl+F", "learned find");
        Require(fallback.Map[(int)up] == "" && fallback.Map[(int)down] == "", "discovery isolation");
        count++;

        foreach(var pair in new[]{
            new[]{"Claude","Ctrl+B","Ctrl+Tab"},new[]{"Antigravity","Ctrl+L","Alt+Down"},
            new[]{"Kiro","Ctrl+L","Ctrl+PageDown"},new[]{"Antigravity IDE","Ctrl+L","Ctrl+PageDown"},
            new[]{"Cursor","Ctrl+I","Ctrl+PageDown"},new[]{"Windsurf","Ctrl+L","Ctrl+PageDown"},
            new[]{"Code","Ctrl+Alt+I","Ctrl+PageDown"},new[]{"Codex","Ctrl+B","Ctrl+Tab"},new[]{"ChatGPT","Ctrl+B","Ctrl+Tab"}}){
            var ai=Route(settings,pair[0],"Chrome_WidgetWin_1");
            Require(ai.Map[10]==pair[1] && ai.Map[7]==pair[2],pair[0]+" assistant");
            Require(!Array.Exists(ai.Map,k=>k.EndsWith("Enter",StringComparison.OrdinalIgnoreCase)),pair[0]+" submit");
            count++;
        }
        Require(settings.Resolve("WindowsTerminal","Window").Map[10]=="F11","terminal isolation");
        var migrated=new Settings();
        migrated.Find("Cursor").Map[10]="F11";
        migrated.Find("Windsurf").Map[10]="Ctrl+K";
        migrated.Upgrade();
        Require(migrated.Find("Cursor").Map[10]=="Ctrl+I" && migrated.Find("Windsurf").Map[10]=="Ctrl+K","AI upgrade");
        var names=new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var rows=new System.Collections.Generic.List<string>();
        rows.Add("# Windows gesture reference\n");
        rows.Add("Hold right and drag. For app scrolling, hold right, tap left once and scroll in Windows first mode. A dash means off. Browser sites use the browser profile. These defaults assume standard desktop keymaps.\n");
        rows.Add("| Process or group | Up | Down | Left | Right | Upper left | Upper right | Lower left | Lower right | App wheel up | App wheel down |");
        rows.Add("|---|---|---|---|---|---|---|---|---|---|---|");
        foreach(var profile in settings.Profiles){
            Require(names.Add(profile.App),"duplicate "+profile.App);
            if(profile.App=="@all" || profile.App=="brave")continue;
            string line="| "+profile.App+" |";
            foreach(int slot in new[]{1,3,4,5,2,8,9,10,6,7}){
                string key=profile.Map[slot];
                string label=profile.Label((Command)slot);
                line+=" "+(key==""?"-":label==key?key:label+" ("+key+")")+" |";
            }
            rows.Add(line);
        }
        int presets=0;
        foreach(var app in Shortcuts.Applications){
            var p=Route(settings,app.ToUpperInvariant(),"Window");
            Require(p.App==app && !p.UsesBrowser,"profile identity "+app);
            Require(settings.Resolve(app,"#32770")==null,app+" dialog");
            Require(p.Map[3]=="" || p.Map[3]=="Ctrl+W" || p.Map[3]=="Ctrl+F4",app+" unsafe down");
            for(int i=1;i<11;i++){
                if(p.Map[i]=="")continue;
                Require(Profile.KeysFor(p.Map[i])!=null && p.Label((Command)i)!="Off",app+" binding");
            }
            presets++;
        }
        if(Environment.GetEnvironmentVariable("FLICK_TEST_RENDER")=="1")
            System.IO.File.WriteAllLines("bin/shortcuts.md",rows);
        Console.WriteLine("{0} named shortcut presets checked",presets);
        settings.Find("Code").Enabled = false;
        Require(settings.Resolve("CODE", "Window") == null, "disabled editor override");
        Require(settings.Resolve("Cursor", "Window") != null, "disabled override isolation");
        Console.WriteLine("{0} synthetic application routes and protected contexts passed", count);
    }

    static Profile Route(Settings settings, string app, string windowClass)
    {
        var profile = settings.Resolve(app, windowClass);
        Require(profile != null, app + "/" + windowClass + " active profile");
        return profile;
    }

    static void Require(bool condition, string scenario)
    {
        if (!condition) throw new InvalidOperationException("Application routing regression: " + scenario);
    }
}
