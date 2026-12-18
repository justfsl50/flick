using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Forms;

sealed partial class Flick
{
    [DllImport("user32.dll")]static extern void keybd_event(byte key,byte scan,uint flags,UIntPtr extra);
    bool switching;
    int lastSwitch;
    static void Key(byte code,bool up){keybd_event(code,0,up?2u:0u,UIntPtr.Zero);}
    // Let Windows choose the MRU order and own the preview, including shell apps.
    void Cycle(int direction){
        if(!switching){
            if(ModifierKeys!=Keys.None || GetForegroundWindow()!=target)return;
            radar.Hide();preview.Clear();toast.Hide();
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
        foreach(byte k in keys)keybd_event(k,0,(uint)(k==91||k==37||k==39||k>=173?1:0),UIntPtr.Zero);
        for(int i=keys.Length-1;i>=0;i--){byte k=keys[i];keybd_event(k,0,(uint)(k==91||k==37||k==39||k>=173?3:2),UIntPtr.Zero);}
    }
}
