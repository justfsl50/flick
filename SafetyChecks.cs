using System;

static class SafetyChecks
{
    public static void Run()
    {
        foreach(bool windowsFirst in new[]{true,false})
        foreach(bool tapped in new[]{false,true}){
            var hold=new Chord(windowsFirst);
            if(tapped)hold.Tap(5,350);
            if(hold.Scroll(60)!=Command.None)throw new Exception("Partial wheel delta");
            hold.Move(100,120,56);
            if(hold.Scroll(60)!=Command.Previous)throw new Exception("Pointer drift stopped a partial scroll");
            for(int i=0;i<20;i++){
                hold.Move(i*16,-i*32,56);
                if(hold.Scroll(i%2==0?-120:120)!=(i%2==0?Command.Next:Command.Previous)
                   || hold.WindowMode!=(windowsFirst!=tapped))throw new Exception("Lost wheel mode");
            }
            if(hold.Finish(0,100,56)!=Command.None)throw new Exception("Scroll release closed a tab");
        }
        if(Flick.SwitchExpired(true,12000,0) || !Flick.SwitchExpired(false,12000,0))
            throw new Exception("Window switch hold versus orphan timeout");
        Console.WriteLine("Held scroll, drift, reversal, pause and release checks passed");
        var click = new Chord();
        click.Move(3, 2, 56);
        if (!click.IsClick(2, 1, 9)) throw new Exception("Ordinary right click was swallowed");
        click.Move(15, 0, 56);
        if (click.IsClick(0, 0, 9)) throw new Exception("An out-and-back movement became a right click");
        click.Move(25, 0, 56);
        click.Tap(0, 350);
        click.Tap(100, 350);
        click.Tap(200, 350);
        if (click.Finish(0, 0, 56) != Command.None) throw new Exception("A moving chord closed a tab");

        var drag = new Chord();
        if(drag.ReturnedToOrigin(0,0,56))throw new Exception("Cancellation cue appeared before a drag");
        drag.Move(60, 0, 56);
        if (drag.Finish(0, 60, 56) != Command.None) throw new Exception("Button-up drift changed the command");
        drag.Move(0, 60, 56);
        if (drag.Finish(0, 60, 56) != Command.Close) throw new Exception("Intentional direction change was blocked");
        drag.Move(0, 0, 56);
        if (!drag.ReturnedToOrigin(0,0,56) || drag.Finish(0,0,56)!=Command.None)
            throw new Exception("Returning to center failed to preview cancellation");
        drag.Move(60,0,56);
        if(drag.ReturnedToOrigin(60,0,56) || drag.Finish(60,0,56)!=Command.Forward)
            throw new Exception("Moving out again failed to reselect the direction");
        if (drag.Scroll(120) != Command.None) throw new Exception("A drag became a wheel action");
    }
}
