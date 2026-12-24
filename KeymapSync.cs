using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

// Read-only importer for user-customized local JSON keymaps (VS Code family, Zed, Windows Terminal).
// Never modifies app configs and never injects unvalidated or unsafe key chords.
static class KeymapSync
{
    static readonly Dictionary<string, string> VsCodeProducts = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) {
        { "Code", "Code" },
        { "Code - Insiders", "Code - Insiders" },
        { "Cursor", "Cursor" },
        { "Windsurf", "Windsurf" },
        { "VSCodium", "VSCodium" },
        { "Kiro", "Kiro" },
        { "Trae", "Trae" },
        { "Void", "Void" },
        { "Positron", "Positron" },
        { "Antigravity IDE", "Antigravity" }
    };

    // Maps safe VS Code family command IDs to Flick Command slots (1..10).
    // Slot 3 (Down / Close) is intentionally restricted to Ctrl+W / Ctrl+F4 by safety checks.
    static readonly Dictionary<string, int> VsCodeCommands = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase) {
        { "workbench.action.files.newUntitledFile", 1 },
        { "workbench.action.reopenClosedEditor", 2 },
        { "workbench.action.closeActiveEditor", 3 },
        { "workbench.action.navigateBack", 4 },
        { "workbench.action.navigateForward", 5 },
        { "workbench.action.previousEditor", 6 },
        { "workbench.action.nextEditor", 7 },
        { "workbench.action.showCommands", 8 },
        { "workbench.action.quickOpen", 9 },
        { "workbench.action.toggleSidebarVisibility", 10 },
        { "workbench.action.chat.open", 10 },
        { "composer.startComposerPrompt", 10 },
        { "aichat.newchataction", 10 }
    };

    static readonly Dictionary<string, int> ZedActions = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase) {
        { "workspace::NewFile", 1 },
        { "pane::ReopenClosedItem", 2 },
        { "pane::CloseActiveItem", 3 },
        { "pane::GoBack", 4 },
        { "pane::GoForward", 5 },
        { "pane::ActivatePrevItem", 6 },
        { "pane::ActivateNextItem", 7 },
        { "command_palette::Toggle", 8 },
        { "file_finder::Toggle", 9 },
        { "workspace::ToggleLeftDock", 10 }
    };

    static readonly Dictionary<string, int> TerminalActions = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase) {
        { "newTab", 1 },
        { "openCommandPalette", 8 },
        { "commandPalette", 8 },
        { "find", 9 },
        { "prevTab", 6 },
        { "nextTab", 7 },
        { "toggleFullscreen", 10 }
    };

    static readonly object CacheGate = new object();
    static readonly Dictionary<string, string[]> CachedMaps = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);

    static readonly Regex JsonObjRx = new Regex(@"\{[^{}]*\}", RegexOptions.Compiled);
    static readonly Regex TermObjRx = new Regex(@"\{[^{}]*""keys""\s*:[^{}]*\}", RegexOptions.Compiled);
    static readonly Regex CmdRx = new Regex(@"""command""\s*:\s*""([^""]+)""", RegexOptions.Compiled);
    static readonly Regex ActionRx = new Regex(@"""action""\s*:\s*""([^""]+)""", RegexOptions.Compiled);
    static readonly Regex KeyRx = new Regex(@"""key""\s*:\s*""([^""]+)""", RegexOptions.Compiled);
    static readonly Regex KeysRx = new Regex(@"""keys""\s*:\s*""([^""]+)""", RegexOptions.Compiled);
    static readonly Regex ZedPairRx = new Regex(@"""([^""]+)""\s*:\s*""([a-zA-Z_]+::[a-zA-Z0-9_]+)""", RegexOptions.Compiled);

    public static void InvalidateCache()
    {
        lock (CacheGate) CachedMaps.Clear();
    }

    public static bool TryApplyCached(Profile profile)
    {
#if FLICK_SMOKE
        return false;
#else
        if (profile == null || String.IsNullOrEmpty(profile.App)) return false;
        string[] map;
        lock (CacheGate) {
            if (!CachedMaps.TryGetValue(profile.App, out map)) return false;
        }
        if (map == null || Profile.SameMap(profile.Map, map)) return false;
        Array.Copy(map, profile.Map, Math.Min(map.Length, profile.Map.Length));
        return true;
#endif
    }

    public static bool HasCached(string app)
    {
        if (String.IsNullOrEmpty(app)) return false;
        lock (CacheGate) return CachedMaps.ContainsKey(app);
    }

    public static bool Supports(string app)
    {
        if (String.IsNullOrEmpty(app)) return false;
        return VsCodeProducts.ContainsKey(app) ||
            String.Equals(app, "Zed", StringComparison.OrdinalIgnoreCase) ||
            String.Equals(app, "WindowsTerminal", StringComparison.OrdinalIgnoreCase);
    }

    public static bool ApplyForApp(Profile profile)
    {
#if FLICK_SMOKE
        return false;
#else
        if (profile == null || String.IsNullOrEmpty(profile.App)) return false;
        bool changed = false;
        try {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string product;
            if (VsCodeProducts.TryGetValue(profile.App, out product)) {
                string path = Path.Combine(appData, product, "User", "keybindings.json");
                if (File.Exists(path)) changed = ApplyVsCodeJson(profile, ReadLimited(path));
            } else if (String.Equals(profile.App, "Zed", StringComparison.OrdinalIgnoreCase)) {
                string path = Path.Combine(appData, "Zed", "keymap.json");
                if (File.Exists(path)) changed = ApplyZedJson(profile, ReadLimited(path));
            } else if (String.Equals(profile.App, "WindowsTerminal", StringComparison.OrdinalIgnoreCase)) {
                string path = FindWindowsTerminalSettings(localAppData);
                if (path != null) changed = ApplyTerminalJson(profile, ReadLimited(path));
            }
        } catch (Exception) { }
        lock (CacheGate) {
            CachedMaps[profile.App] = changed ? (string[])profile.Map.Clone() : null;
        }
        return changed;
#endif
    }

#if !FLICK_SMOKE
    static string FindWindowsTerminalSettings(string localAppData)
    {
        if (String.IsNullOrEmpty(localAppData)) return null;
        string unpackaged = Path.Combine(localAppData, "Microsoft", "Windows Terminal", "settings.json");
        if (File.Exists(unpackaged)) return unpackaged;
        string packages = Path.Combine(localAppData, "Packages");
        if (!Directory.Exists(packages)) return null;
        string[] dirs = Directory.GetDirectories(packages, "Microsoft.WindowsTerminal_*");
        for (int i = 0; i < dirs.Length; i++) {
            string candidate = Path.Combine(dirs[i], "LocalState", "settings.json");
            if (File.Exists(candidate)) return candidate;
        }
        return null;
    }

    static string ReadLimited(string path)
    {
        var info = new FileInfo(path);
        if (info.Length > 512 * 1024) return "";
        return File.ReadAllText(path, Encoding.UTF8);
    }
#endif

    // Strip JSONC // and /* */ comments while preserving string literals.
    static string StripComments(string input)
    {
        if (String.IsNullOrEmpty(input)) return "";
        var sb = new StringBuilder(input.Length);
        bool inStr = false;
        for (int i = 0; i < input.Length; i++) {
            char c = input[i];
            if (inStr) {
                sb.Append(c);
                if (c == '\\' && i + 1 < input.Length) sb.Append(input[++i]);
                else if (c == '"') inStr = false;
                continue;
            }
            if (c == '"') { inStr = true; sb.Append(c); continue; }
            if (c == '/' && i + 1 < input.Length && input[i + 1] == '/') {
                while (i < input.Length && input[i] != '\n') i++;
                sb.Append('\n');
                continue;
            }
            if (c == '/' && i + 1 < input.Length && input[i + 1] == '*') {
                i += 2;
                while (i + 1 < input.Length && !(input[i] == '*' && input[i + 1] == '/')) i++;
                i++;
                continue;
            }
            sb.Append(c);
        }
        return sb.ToString();
    }

    public static string NormalizeChord(string raw)
    {
        if (String.IsNullOrWhiteSpace(raw)) return null;
        string s = raw.Trim();
        // Skip multi-step chords like "ctrl+k ctrl+s".
        if (s.IndexOf(' ') >= 0) return null;
        string[] parts = s.Split(new[] { '+', '-' }, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 2) return null;
        bool ctrl = false, shift = false, alt = false;
        string key = null;
        for (int i = 0; i < parts.Length; i++) {
            string token = parts[i].Trim().ToLowerInvariant();
            if (token == "ctrl" || token == "control") ctrl = true;
            else if (token == "shift") shift = true;
            else if (token == "alt" || token == "opt" || token == "option") alt = true;
            else if (token == "cmd" || token == "win" || token == "meta" || token == "super") return null;
            else key = token;
        }
        if (String.IsNullOrEmpty(key) || (!ctrl && !alt && !key.StartsWith("f"))) return null;
        string normalizedKey = NormalizeKeyToken(key);
        if (normalizedKey == null) return null;
        string chord = (ctrl ? "Ctrl+" : "") + (shift ? "Shift+" : "") + (alt ? "Alt+" : "") + normalizedKey;
        try {
            return Profile.KeysFor(chord) != null ? chord : null;
        } catch (FormatException) {
            return null;
        }
    }

    static string NormalizeKeyToken(string key)
    {
        switch (key) {
            case "pgup": case "pageup": return "PageUp";
            case "pgdn": case "pagedown": return "PageDown";
            case "tab": return "Tab";
            case "left": return "Left";
            case "right": return "Right";
            case "up": return "Up";
            case "down": return "Down";
            case "home": return "Home";
            case "end": return "End";
            case "delete": case "del": return "Delete";
            case "insert": case "ins": return "Insert";
            case "esc": case "escape": return "Esc";
            case "backspace": return "Backspace";
            case "[": case "]": case "\\": case "/": case ",": case ".": return key;
        }
        if (key.Length == 1 && "abcdefghijklmnopqrstuvwxyz0123456789".IndexOf(key[0]) >= 0)
            return key.ToUpperInvariant();
        if (key.Length >= 2 && key[0] == 'f') {
            int f;
            if (Int32.TryParse(key.Substring(1), out f) && f >= 1 && f <= 16 && key == "f" + f)
                return "F" + f;
        }
        return null;
    }

    static bool AssignSafe(Profile p, int slot, string chord)
    {
        if (slot < 1 || slot > 10 || String.IsNullOrEmpty(chord)) return false;
        if (slot == 3 && chord != "Ctrl+W" && chord != "Ctrl+F4") return false;
        if (chord.EndsWith("Enter", StringComparison.OrdinalIgnoreCase)) return false;
        if (p.Map[slot] == chord) return false;
        p.Map[slot] = chord;
        return true;
    }

    public static bool ApplyVsCodeJson(Profile p, string json)
    {
        if (p == null || String.IsNullOrEmpty(json)) return false;
        string clean = StripComments(json);
        bool changed = false;
        foreach (Match obj in JsonObjRx.Matches(clean)) {
            string block = obj.Value;
            Match cmd = CmdRx.Match(block);
            Match key = KeyRx.Match(block);
            if (!cmd.Success || !key.Success) continue;
            string commandId = cmd.Groups[1].Value;
            if (commandId.StartsWith("-")) continue;
            int slot;
            if (!VsCodeCommands.TryGetValue(commandId, out slot)) continue;
            string chord = NormalizeChord(key.Groups[1].Value);
            if (AssignSafe(p, slot, chord)) changed = true;
        }
        return changed;
    }

    public static bool ApplyZedJson(Profile p, string json)
    {
        if (p == null || String.IsNullOrEmpty(json)) return false;
        string clean = StripComments(json);
        bool changed = false;
        foreach (Match pair in ZedPairRx.Matches(clean)) {
            string action = pair.Groups[2].Value;
            int slot;
            if (!ZedActions.TryGetValue(action, out slot)) continue;
            string chord = NormalizeChord(pair.Groups[1].Value);
            if (AssignSafe(p, slot, chord)) changed = true;
        }
        return changed;
    }

    public static bool ApplyTerminalJson(Profile p, string json)
    {
        if (p == null || String.IsNullOrEmpty(json)) return false;
        string clean = StripComments(json);
        bool changed = false;
        foreach (Match obj in TermObjRx.Matches(clean)) {
            string block = obj.Value;
            Match cmd = CmdRx.Match(block);
            if (!cmd.Success) cmd = ActionRx.Match(block);
            Match key = KeysRx.Match(block);
            if (!cmd.Success || !key.Success) continue;
            int slot;
            if (!TerminalActions.TryGetValue(cmd.Groups[1].Value, out slot)) continue;
            string chord = NormalizeChord(key.Groups[1].Value);
            if (AssignSafe(p, slot, chord)) changed = true;
        }
        return changed;
    }
}
