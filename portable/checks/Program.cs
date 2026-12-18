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
var plain = new Chord();
plain.Move(3,-4,56);
if(!plain.IsClick(3,-4,9) || plain.IsClick(9,0,9))throw new Exception("Right click jitter");
plain.Move(40,40,56);
plain.Move(0,0,56);
if(plain.IsClick(0,0,9) || plain.Finish(0,0,56)!=Command.None)throw new Exception("Return to center");
if(plain.Finish(0,-60,56)!=Command.Open)throw new Exception("Redirect drag");
for(int i=0;i<3;i++)plain.Tap(i*80,350);
if(plain.Finish(0,0,56)!=Command.None)throw new Exception("Drag produced a triple click");
var partial = new Chord(true);
if(partial.Scroll(80)!=Command.None || partial.IsClick(0,0,9))throw new Exception("Partial scroll context leak");
if(partial.Scroll(80)!=Command.Previous || partial.Scroll(0)!=Command.None ||
   partial.Scroll(80)!=Command.Previous)throw new Exception("High-resolution wheel remainder");
if(partial.Scroll(80)!=Command.None || partial.Scroll(-80)!=Command.None ||
   partial.Scroll(-40)!=Command.Next)throw new Exception("Wheel reversal");
Console.WriteLine("Portable gesture checks passed on "+System.Runtime.InteropServices.RuntimeInformation.OSDescription);
