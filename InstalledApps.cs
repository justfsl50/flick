using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Win32;

sealed class InstalledApp
{
    public readonly string ProcessName;
    public readonly string DisplayName;
    public readonly string Category;

    public InstalledApp(string processName, string displayName, string category)
    {
        ProcessName = processName;
        DisplayName = displayName;
        Category = category;
    }

    public override string ToString()
    {
        return DisplayName;
    }
}

static class InstalledApps
{
    static readonly string[] IgnoreNames = {
        "uninstall", "unins000", "setup", "installer", "update", "updater", "helper",
        "crashhandler", "vc_redist", "vcredist", "dotnet", "redistributable", "webview2",
        "edgeupdate", "googleupdate", "maintenance", "elevation", "repair", "node", "python"
    };

    static readonly string[] AiTokens = {
        "claude", "chatgpt", "codex", "copilot", "perplexity", "gemini", "grok", "deepseek",
        "lm studio", "ollama", "jan", "cherry studio", "msty", "anythingllm", "poe",
        "opencode", "aider", "augment", "open-webui", "ai chat", "assistant"
    };

    static readonly string[] IdeTokens = {
        "visual studio", "vscode", "vs code", "cursor", "windsurf", "kiro", "zed", "trae",
        "void", "positron", "pearai", "lapce", "fleet", "antigravity", "intellij", "webstorm",
        "pycharm", "goland", "clion", "phpstorm", "rubymine", "rustrover", "rider", "datagrip",
        "android studio", "sublime", "notepad++", "neovide", "neovim", "emacs", "helix",
        "postman", "bruno", "insomnia", "dbeaver", "tableplus", "gitkraken", "github desktop",
        "docker desktop", "mongodb", "pgadmin", "heidisql", "fork",
        "code editor", "developer", "devtools", "workbench", "sourcegraph"
    };

    static readonly string[] TermTokens = {
        "terminal", "wezterm", "ghostty", "alacritty", "kitty", "warp", "tabby",
        "hyper", "wave", "termius", "mobaxterm", "konsole", "powershell", "git bash"
    };

    public static string Categorize(string processName, string displayName)
    {
        string p = (processName ?? "").ToLowerInvariant();
        string d = (displayName ?? "").ToLowerInvariant();
        if (Profile.IsBrowser(processName)) return "Browser";
        if (p.IndexOf("antigravity ide", StringComparison.Ordinal) >= 0 || d.IndexOf("antigravity ide", StringComparison.Ordinal) >= 0) return "IDE / Code";
        if (p.IndexOf("antigravity", StringComparison.Ordinal) >= 0 || d.IndexOf("antigravity", StringComparison.Ordinal) >= 0) return "AI / Agent";
        if (ContainsAny(p, d, AiTokens)) return "AI / Agent";
        if (ContainsAny(p, d, TermTokens)) return "Terminal";
        if (ContainsAny(p, d, IdeTokens) || Profile.Editor(processName)) return "IDE / Code";
        if (Shortcuts.Known(processName)) return "Preset";
        return "Installed";
    }

    static bool ContainsAny(string a, string b, string[] tokens)
    {
        for (int i = 0; i < tokens.Length; i++) {
            string t = tokens[i];
            if (a.IndexOf(t, StringComparison.Ordinal) >= 0 || b.IndexOf(t, StringComparison.Ordinal) >= 0)
                return true;
        }
        return false;
    }

    // Returns a safe, editable starter profile for an unrecognized installed app.
    // Built-in presets always take priority; unknown general apps stay safe on @all.
    public static Profile SuggestTemplate(string processName, string displayName)
    {
        if (String.IsNullOrWhiteSpace(processName)) return Profile.Defaults("@all");
        if (Shortcuts.Known(processName)) return Shortcuts.Preset(processName);
        if (Profile.IsBrowser(processName)) {
            var b = Profile.Defaults("@browsers");
            b.App = processName;
            b.Browser = true;
            return b;
        }
        string cat = Categorize(processName, displayName);
        if (cat == "AI / Agent") {
            var ai = new Profile(processName, true, "|Ctrl+N|||Alt+Left|Alt+Right|Ctrl+Shift+Tab|Ctrl+Tab|Ctrl+K|Ctrl+F|Ctrl+B");
            ai.Learned[1] = "Ctrl+N|New chat";
            ai.Learned[8] = "Ctrl+K|Commands";
            ai.Learned[9] = "Ctrl+F|Search chats";
            ai.Learned[10] = "Ctrl+B|Sidebar";
            return ai;
        }
        if (cat == "IDE / Code") {
            var ide = new Profile(processName, true, "|Ctrl+N|Ctrl+Shift+T|Ctrl+W|Alt+Left|Alt+Right|Ctrl+PageUp|Ctrl+PageDown|Ctrl+Shift+P|Ctrl+P|Ctrl+B");
            ide.Learned[1] = "Ctrl+N|New file";
            ide.Learned[2] = "Ctrl+Shift+T|Reopen tab";
            ide.Learned[8] = "Ctrl+Shift+P|Commands";
            ide.Learned[9] = "Ctrl+P|Quick open";
            ide.Learned[10] = "Ctrl+B|Sidebar";
            return ide;
        }
        if (cat == "Terminal") {
            var term = new Profile(processName, true, "|Ctrl+Shift+T|||Ctrl+Alt+Left|Ctrl+Alt+Right|Ctrl+Shift+Tab|Ctrl+Tab|Ctrl+Shift+P|Ctrl+Shift+F|F11");
            term.Learned[1] = "Ctrl+Shift+T|New tab";
            term.Learned[8] = "Ctrl+Shift+P|Commands";
            term.Learned[9] = "Ctrl+Shift+F|Find";
            return term;
        }
        var fallback = Profile.Defaults("@all");
        fallback.App = processName;
        return fallback;
    }

    public static List<InstalledApp> Scan()
    {
        var results = new List<InstalledApp>();
#if FLICK_SMOKE
        return results;
#else
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // 1. Registered App Paths (maps exact .exe names directly to installed binaries).
        ScanAppPaths(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\App Paths", seen, results);
        ScanAppPaths(Registry.LocalMachine, @"Software\Microsoft\Windows\CurrentVersion\App Paths", seen, results);

        // 2. Uninstall entries (catches Electron, desktop AI apps, IDEs, and Scoop/winget installs).
        ScanUninstall(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Uninstall", seen, results);
        ScanUninstall(Registry.LocalMachine, @"Software\Microsoft\Windows\CurrentVersion\Uninstall", seen, results);
        ScanUninstall(Registry.LocalMachine, @"Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall", seen, results);

        results.Sort(delegate(InstalledApp a, InstalledApp b) {
            int ca = CategoryRank(a.Category);
            int cb = CategoryRank(b.Category);
            if (ca != cb) return ca.CompareTo(cb);
            return String.Compare(a.DisplayName, b.DisplayName, StringComparison.OrdinalIgnoreCase);
        });
        return results;
#endif
    }

#if !FLICK_SMOKE
    static int CategoryRank(string category)
    {
        switch (category) {
            case "AI / Agent": return 0;
            case "IDE / Code": return 1;
            case "Terminal": return 2;
            case "Browser": return 3;
            case "Preset": return 4;
            default: return 5;
        }
    }

    static bool ShouldSkip(string processName, string displayName)
    {
        if (String.IsNullOrWhiteSpace(processName) || Settings.Blocked(processName)) return true;
        string lowerProc = processName.ToLowerInvariant();
        string lowerName = (displayName ?? "").ToLowerInvariant();
        if (lowerName.Contains("uninstall") || lowerName.Contains("redistributable") || lowerName.Contains("sdk ") || lowerName.Contains("runtime"))
            return true;
        for (int i = 0; i < IgnoreNames.Length; i++) {
            if (lowerProc.IndexOf(IgnoreNames[i], StringComparison.Ordinal) >= 0) return true;
        }
        return false;
    }

    static string CleanProcess(string pathOrIcon)
    {
        if (String.IsNullOrWhiteSpace(pathOrIcon)) return null;
        string raw = pathOrIcon.Trim();
        int comma = raw.IndexOf(',');
        if (comma > 0) raw = raw.Substring(0, comma);
        raw = raw.Trim().Trim('"');
        if (!raw.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) return null;
        string name = Path.GetFileNameWithoutExtension(raw);
        return String.IsNullOrWhiteSpace(name) ? null : name;
    }

    static void Add(string processName, string displayName, HashSet<string> seen, List<InstalledApp> results)
    {
        if (ShouldSkip(processName, displayName)) return;
        if (!seen.Add(processName)) return;
        string label = String.IsNullOrWhiteSpace(displayName) ? processName : displayName.Trim();
        if (label.Length > 42) label = label.Substring(0, 39) + "...";
        results.Add(new InstalledApp(processName, label, Categorize(processName, label)));
    }

    static void ScanAppPaths(RegistryKey hive, string subKey, HashSet<string> seen, List<InstalledApp> results)
    {
        try {
            using (var root = hive.OpenSubKey(subKey, false)) {
                if (root == null) return;
                foreach (string name in root.GetSubKeyNames()) {
                    if (!name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) continue;
                    string proc = Path.GetFileNameWithoutExtension(name);
                    try {
                        using (var item = root.OpenSubKey(name, false)) {
                            if (item != null) {
                                string path = item.GetValue("") as string;
                                if (!String.IsNullOrWhiteSpace(path) && !File.Exists(path.Trim('"'))) continue;
                            }
                        }
                    } catch (Exception) { }
                    Add(proc, Profile.Defaults(proc).Title, seen, results);
                }
            }
        } catch (Exception) { }
    }

    static void ScanUninstall(RegistryKey hive, string subKey, HashSet<string> seen, List<InstalledApp> results)
    {
        try {
            using (var root = hive.OpenSubKey(subKey, false)) {
                if (root == null) return;
                foreach (string name in root.GetSubKeyNames()) {
                    try {
                        using (var item = root.OpenSubKey(name, false)) {
                            if (item == null) continue;
                            object sysComp = item.GetValue("SystemComponent");
                            if (sysComp is int && (int)sysComp == 1) continue;
                            string display = item.GetValue("DisplayName") as string;
                            if (String.IsNullOrWhiteSpace(display)) continue;
                            string proc = CleanProcess(item.GetValue("DisplayIcon") as string);
                            if (proc == null) continue;
                            Add(proc, display, seen, results);
                        }
                    } catch (Exception) { }
                }
            }
        } catch (Exception) { }
    }
#endif
}
