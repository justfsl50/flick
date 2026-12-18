using System;
foreach(bool windows in new[]{false,true}){
    for(int taps=0;taps<4;taps++){
        var chord=new Chord(windows);
        for(int i=0;i<taps;i++)chord.Tap(100*i,350);
        if(chord.Scroll(40)!=Command.None || chord.Scroll(80)!=(taps>1?Command.None:Command.Previous))throw new Exception("Wheel threshold");
        chord.Tap(450,350);
        if(taps<2 && chord.WindowMode!=(windows==(taps==0)))throw new Exception("Wheel route");
        if(chord.Finish(90,0,56)!=Command.None)throw new Exception("Leaked action");
        chord=new Chord(windows);
        for(int i=0;i<taps;i++)chord.Tap(100*i,350);
        if(chord.Finish(0,0,56)!=(taps==2?Command.Open:taps==3?Command.Close:Command.None))throw new Exception("Tap count");
    }
}
Console.WriteLine("Portable gesture checks passed on "+System.Runtime.InteropServices.RuntimeInformation.OSDescription);
