using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Forms;

sealed partial class Flick
{
    // Native INPUT is a DWORD plus a pointer-aligned union sized for MOUSEINPUT.
    [StructLayout(LayoutKind.Sequential)]
    internal struct TabInput {
        public uint type;
        public KeyUnion data;
        [StructLayout(LayoutKind.Explicit)]
        public struct KeyUnion {
            [FieldOffset(0)] public ushort vk;
            [FieldOffset(4)] public uint flags;
            [FieldOffset(0)] public MouseSize padding;
        }
        [StructLayout(LayoutKind.Sequential)]
        public struct MouseSize { public int x,y; public uint data,flags,time; public UIntPtr extra; }
        public TabInput(ushort vk,uint flags){type=1;data=new KeyUnion{vk=vk,flags=flags};}
        public static TabInput MouseButton(uint flags){
            return new TabInput{type=0,data=new KeyUnion{padding=new MouseSize{flags=flags}}};
        }
    }
    [DllImport("user32.dll",SetLastError=true)]
    static extern uint SendInput(uint count,TabInput[] inputs,int size);
    static void SendKeyInput(ushort vk,uint flags){
        var input=new[]{new TabInput(vk,flags)};
        SendInput(1,input,Marshal.SizeOf(typeof(TabInput)));
    }
    static void SendMouseButton(uint flags){
        var input=new[]{TabInput.MouseButton(flags)};
        SendInput(1,input,Marshal.SizeOf(typeof(TabInput)));
    }
    internal static TabInput[] TabStep(bool next){
        ushort key=(ushort)(next?34:33);
        return new[]{new TabInput(17,0),new TabInput(key,1),new TabInput(key,3),new TabInput(17,2)};
    }
    internal static bool TrySendChord(string shortcut)
    {
        if (String.IsNullOrWhiteSpace(shortcut)) return false;
        string[] parts = shortcut.ToUpperInvariant().Replace(" ", "").Split('+');
        if (parts.Length == 0) return false;
        var mods = new List<ushort>(3);
        for (int i = 0; i < parts.Length - 1; i++) {
            ushort m = parts[i] == "CTRL" ? (ushort)17 : parts[i] == "SHIFT" ? (ushort)16 : parts[i] == "ALT" ? (ushort)18 : (ushort)0;
            if (m == 0) return false;
            mods.Add(m);
        }
        bool extended;
        ushort vk = VirtualKey(parts[parts.Length - 1], out extended);
        if (vk == 0) return false;
#if FLICK_SMOKE
        if (mods.Count == 1 && mods[0] == 17 && (vk == 33 || vk == 34)) capturedTabs.Add(vk);
        return true;
#else
        int total = mods.Count * 2 + 2;
        var inputs = new TabInput[total];
        int idx = 0;
        for (int i = 0; i < mods.Count; i++) inputs[idx++] = new TabInput(mods[i], 0);
        uint downFlag = extended ? 1u : 0u;
        uint upFlag = extended ? 3u : 2u;
        inputs[idx++] = new TabInput(vk, downFlag);
        inputs[idx++] = new TabInput(vk, upFlag);
        for (int i = mods.Count - 1; i >= 0; i--) inputs[idx++] = new TabInput(mods[i], 2);
        uint sent = SendInput((uint)total, inputs, Marshal.SizeOf(typeof(TabInput)));
        if (sent == (uint)total) return true;
        // Release any key that was pressed if Windows rejected part of the batch.
        if (sent > (uint)mods.Count && sent <= (uint)(mods.Count + 1)) SendKeyInput(vk, upFlag);
        for (int i = Math.Min(mods.Count, (int)sent) - 1; i >= 0; i--) Key((byte)mods[i], true);
        return false;
#endif
    }
    static ushort VirtualKey(string token, out bool extended)
    {
        extended = false;
        switch (token) {
            case "TAB": return 9;
            case "PAGEUP": case "PGUP": extended = true; return 33;
            case "PAGEDOWN": case "PGDN": extended = true; return 34;
            case "LEFT": extended = true; return 37;
            case "UP": extended = true; return 38;
            case "RIGHT": extended = true; return 39;
            case "DOWN": extended = true; return 40;
            case "HOME": extended = true; return 36;
            case "END": extended = true; return 35;
            case "INSERT": extended = true; return 45;
            case "DELETE": extended = true; return 46;
            case "ENTER": return 13;
            case "BACKSPACE": return 8;
            case "ESC": return 27;
            case "[": return 0xDB;
            case "]": return 0xDD;
            case "\\": return 0xDC;
            case "/": return 0xBF;
            case ",": return 0xBC;
            case ".": return 0xBE;
        }
        if (token.Length == 1) {
            char ch = token[0];
            if ((ch >= 'A' && ch <= 'Z') || (ch >= '0' && ch <= '9')) return (ushort)ch;
        }
        int f;
        if (token.StartsWith("F") && Int32.TryParse(token.Substring(1), out f) && f >= 1 && f <= 16 && token == "F" + f)
            return (ushort)(111 + f);
        return 0;
    }
    bool switching;
    int lastSwitch;
#if !FLICK_SMOKE
    bool safetyHooked;
    void OnSessionSwitch(object sender, Microsoft.Win32.SessionSwitchEventArgs e) { CancelSwitch(); }
    void OnPowerModeChanged(object sender, Microsoft.Win32.PowerModeChangedEventArgs e) {
        CancelSwitch();
        if (e.Mode == Microsoft.Win32.PowerModes.Resume) CheckTimedPause();
    }
    void OnUserPreferenceChanged(object sender, Microsoft.Win32.UserPreferenceChangedEventArgs e)
    {
        if (e.Category == Microsoft.Win32.UserPreferenceCategory.General && options.Theme == ThemeMode.System && Style.RefreshSystemTheme()) {
            if (IsHandleCreated && !IsDisposed) {
                try { BeginInvoke((Action)RefreshTheme); } catch (InvalidOperationException) { }
            }
        }
    }
#endif
    void HookSystemSafety()
    {
#if !FLICK_SMOKE
        if (safetyHooked) return;
        safetyHooked = true;
        Microsoft.Win32.SystemEvents.SessionSwitch += OnSessionSwitch;
        Microsoft.Win32.SystemEvents.PowerModeChanged += OnPowerModeChanged;
        Microsoft.Win32.SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
#endif
    }
    void UnhookSystemSafety()
    {
#if !FLICK_SMOKE
        if (!safetyHooked) return;
        safetyHooked = false;
        Microsoft.Win32.SystemEvents.SessionSwitch -= OnSessionSwitch;
        Microsoft.Win32.SystemEvents.PowerModeChanged -= OnPowerModeChanged;
        Microsoft.Win32.SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
#endif
    }
    // A consumed right-down is paired with right-up in Filter. Native polling
    // is unreliable for a press suppressed by the low-level mouse hook.
    internal static bool SwitchExpired(bool rightHold,int now,int previous){
        return !rightHold && unchecked((uint)(now-previous))>6000;
    }
    static void Key(byte code,bool up){SendKeyInput(code,up?2u:0u);}
    // Let Windows choose the MRU order and own the preview, including shell apps.
    void Cycle(int direction){
        if(!switching){
            if(ModifierKeys!=Keys.None || GetForegroundWindow()!=target)return;
            radar.Hide();preview.Clear();toast.Hide();modeCue.Hide();
            switching=true;Key(18,false);
        }
        lastSwitch=Environment.TickCount;
        bool reverse=direction<0;
        try{
            if(reverse)Key(16,false);
            Key(9,false);Key(9,true);
        }finally{if(reverse)Key(16,true);}
    }
    void EndSwitch(bool cancel){
        if(!switching)return;
        switching=false;
        try{if(cancel){Key(27,false);Key(27,true);}}
        finally{Key(18,true);}
    }
    void CancelSwitch(){EndSwitch(true);}
    void CommitSwitch(){EndSwitch(false);}
    internal static void ShowHistory(){
        Key(91,false);try{Key(86,false);Key(86,true);}finally{Key(91,true);}
    }
    void SystemGesture(string action){
        if(action=="Next window" || action=="Prev window"){
            Cycle(action=="Next window"?1:-1);
            CommitSwitch();
            return;
        }
        if(action=="Pocket"){OpenPocket();return;}
        byte[] keys;
        switch(action){
            case "Clipboard history":ShowHistory();return;
            case "Task view":keys=new byte[]{91,9};break;
            case "Desktop":keys=new byte[]{91,68};break;
            case "Screenshot":keys=new byte[]{91,16,83};break;
            case "Left desktop":keys=new byte[]{91,17,37};break;
            case "Right desktop":keys=new byte[]{91,17,39};break;
            case "Volume up":keys=new byte[]{175};break;
            case "Volume down":keys=new byte[]{174};break;
            case "Mute":keys=new byte[]{173};break;
            case "Next track":keys=new byte[]{176};break;
            case "Prev track":keys=new byte[]{177};break;
            case "Play/pause":keys=new byte[]{179};break;
            default:return;
        }
        var inputs=new TabInput[keys.Length*2];
        int idx=0;
        foreach(byte k in keys)inputs[idx++]=new TabInput(k,(uint)(k==91||k==37||k==39||k>=173?1:0));
        for(int i=keys.Length-1;i>=0;i--){byte k=keys[i];inputs[idx++]=new TabInput(k,(uint)(k==91||k==37||k==39||k>=173?3:2));}
        SendInput((uint)inputs.Length,inputs,Marshal.SizeOf(typeof(TabInput)));
    }
}
