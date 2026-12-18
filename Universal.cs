using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Forms;

sealed partial class Flick
{
    delegate bool Visit(IntPtr h,IntPtr data);
    [DllImport("user32.dll")]static extern bool EnumWindows(Visit callback,IntPtr data);
    [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")]static extern bool IsWindowEnabled(IntPtr h);
    [DllImport("user32.dll")]static extern IntPtr GetWindow(IntPtr h,int index);
    [DllImport("user32.dll",EntryPoint="GetWindowLongW")]static extern int WindowStyle(IntPtr h,int index);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetWindowTextLength(IntPtr h);
    [DllImport("user32.dll")]static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")]static extern bool ShowWindowAsync(IntPtr h,int how);
    [DllImport("dwmapi.dll")]static extern int DwmGetWindowAttribute(IntPtr h,int attr,out int result,int bytes);
    [DllImport("user32.dll")]static extern void keybd_event(byte key,byte scan,uint flags,UIntPtr extra);
    readonly List<IntPtr> windows=new List<IntPtr>();
    int position;
    bool switching;
    void CancelSwitch(){
        if(switching)preview.Clear();
        switching=false;windows.Clear();
    }
    bool SelectableWindow(IntPtr h){
        int cloaked,pid;
        if(!IsWindowVisible(h)||!IsWindowEnabled(h)||GetWindow(h,4)!=IntPtr.Zero ||
           (WindowStyle(h,-20)&0x08000080)!=0 || GetWindowTextLength(h)==0 ||
           (DwmGetWindowAttribute(h,14,out cloaked,4)==0 && cloaked!=0))return false;
        GetWindowThreadProcessId(h,out pid);
        try{using(var p=System.Diagnostics.Process.GetProcessById(pid))return !Settings.Blocked(p.ProcessName);}
        catch(Exception){return false;}
    }
    void Cycle(int direction){
        if(!switching){
            preview.Clear();windows.Clear();windows.Add(target);position=0;
            EnumWindows(delegate(IntPtr h,IntPtr d){
                if(h!=target && SelectableWindow(h))windows.Add(h);
                return true;
            },IntPtr.Zero);
            switching=true;
        }
        position=(position+direction+windows.Count)%windows.Count;
        preview.Clear();
        if(options.Display!=Mode.Invisible)preview.RefreshTab(windows[position],area,scale);
    }
    void CommitSwitch(){
        if(!switching)return;
        IntPtr selected=windows[position];CancelSwitch();
        if(selected==target || GetForegroundWindow()!=target || !SelectableWindow(selected))return;
        if(IsIconic(selected))ShowWindowAsync(selected,9);
        SetForegroundWindow(selected);
    }
    void SystemGesture(string action){
        if(action=="Next window" || action=="Prev window"){
            Cycle(action=="Next window"?1:-1);
            if(chord==null)CommitSwitch();
            return;
        }
        byte[] keys;
        switch(action){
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
        foreach(byte k in keys)keybd_event(k,0,(uint)(k==91||k==37||k==39||k>=173?1:0),UIntPtr.Zero);
        for(int i=keys.Length-1;i>=0;i--){byte k=keys[i];keybd_event(k,0,(uint)(k==91||k==37||k==39||k>=173?3:2),UIntPtr.Zero);}
    }
}
