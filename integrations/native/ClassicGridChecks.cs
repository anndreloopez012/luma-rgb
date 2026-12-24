using System.Linq;
using System.Windows.Controls;
using Game=NativeLibrary159.Entry;
using Keys=System.Windows.Forms.Keys;

internal sealed partial class ClassicHost {
    // The gallery has its own cursor. In Gallery131 X manages favorites
    // and A opens details. Direct launch on X belongs to the shelf only.
    void VerifyClassicGrid(){
        var sample=Enumerable.Range(0,25).Select(i=>new Game("local_"+i,"Órbita "+i.ToString("D2"),"Local","","",null)).ToArray();
        int changes=0,actions=0;
        Game target=null;
        string command="";
        var gallery=new ClassicGrid(new Grid(),null,null,(game,action)=>{target=game;command=action;actions++;},null);
        gallery.SelectionChanged+=()=>changes++;
        gallery.Open(sample,0,false);
        var controller=new ClassicController();
        long tick=0;
        System.Action<int> press=bits=>{
            controller.Step(0,0,0,0,0,0,0,0,tick+=50);
            gallery.Input(controller.Step(0,bits,0,0,0,0,0,0,tick+=50));
        };
        press(8);press(16384);
        Require(actions==1&&target==sample[1]&&command=="favorite"&&changes==2,"gallery X on selected game");
        press(4096);
        Require(actions==2&&target==sample[1]&&command=="details","gallery A opens details");
        gallery.Restore();
        press(512);Require(gallery.Current==sample[24]&&gallery.VisibleEntries.Count()==1,"gallery final partial page");
        press(32768);gallery.Append("orbita 24");
        Require(gallery.Typing&&gallery.VisibleEntries.Count()==1,"gallery keyboard accent search");
        press(16384);Require(actions==2&&gallery.VisibleEntries.Count()==5,"gallery X deletes while typing");
        press(8192);Require(!gallery.Typing&&gallery.Current==sample[24],"gallery retain filtered selection");
        press(8192);Require(gallery.Current==sample[24],"gallery retain selection after clearing search");
        press(8192);Require(!gallery.Active,"gallery close");
    }
}
