using System;
using System.Diagnostics;
using System.Threading;
using System.Windows.Automation;

// One MTA worker, one pending request. A slow provider never blocks mouse input.
static class Discovery {
    static readonly object gate=new object();
    static Action pending;
    static bool running;
    public static void Request(IntPtr h,int pid,Profile seed,Func<bool> live,Action<Profile> publish){
        lock(gate){
            pending=delegate {
                if(!live())return;
                var p=seed.Snapshot();
                var root=AutomationElement.FromHandle(h);
                if(root==null || root.Current.ProcessId!=pid)return;
                int remaining=260;
                Walk(root,p,pid,0,false,Stopwatch.StartNew(),ref remaining,live);
                if(live() && String.Join("|",p.Map)!=String.Join("|",seed.Map))publish(Shortcuts.Complete(p));
            };
            if(running)return;
            running=true;
            var t=new Thread(Work){IsBackground=true};
            t.SetApartmentState(ApartmentState.MTA);t.Start();
        }
    }
    static void Work(){
        while(true){
            Action next;
            lock(gate){
                next=pending;pending=null;
                if(next==null){running=false;return;}
            }
            try{next();}catch(Exception ex){Debug.WriteLine(ex.GetType().Name);}
        }
    }
    static void Walk(AutomationElement node,Profile p,int pid,int depth,bool toolbar,Stopwatch watch,ref int budget,Func<bool> live){
        if(depth>7 || budget<=0 || watch.ElapsedMilliseconds>550 || !live())return;
        var walker=TreeWalker.ControlViewWalker;
        for(var e=walker.GetFirstChild(node);e!=null;e=walker.GetNextSibling(e)){
            if(--budget<0 || watch.ElapsedMilliseconds>550 || !live())return;
            var c=e.Current;
            if(c.ProcessId!=pid || c.IsPassword || !c.IsEnabled)continue;
            var type=c.ControlType;
            if(type==ControlType.MenuItem || (toolbar && type==ControlType.Button)){
                string key=c.AcceleratorKey;
                if(!String.IsNullOrWhiteSpace(key))Shortcuts.Learn(p,c.Name+"\t"+key);
                else if(type==ControlType.MenuItem)Shortcuts.Learn(p,c.Name);
            }
            if(type==ControlType.MenuBar || type==ControlType.Menu || type==ControlType.MenuItem ||
               type==ControlType.ToolBar || type==ControlType.Pane || type==ControlType.Group || type==ControlType.Custom)
                Walk(e,p,pid,depth+1,toolbar || type==ControlType.ToolBar,watch,ref budget,live);
        }
    }
}
