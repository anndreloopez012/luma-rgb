using System;
using System.Diagnostics;
using System.IO.MemoryMappedFiles;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;
using Keys=System.Windows.Forms.Keys;
using Frame=Luz.Pads62;
using Seat=Luz.LivePad62;

internal sealed partial class ClassicHost {
    // The preview has no Luz shell and must never create the production map.
    // Reopen it briefly to allow bridge restarts. Do not keep a dead handle
    // alive or decode the same JSON on every WPF timer tick.
    sealed class PreviewPads188 {
        readonly Func<Frame> sample;
        readonly Stopwatch clock=Stopwatch.StartNew();
        long due=-1,lastGood=-1;
        Frame current;
        internal PreviewPads188(){sample=PassiveBridge;}
        internal PreviewPads188(Func<Frame> source){sample=source;}
        internal Frame Read(){return Poll(clock.ElapsedMilliseconds);}
        internal Frame Poll(long ms){
            if(ms<due)return current;
            var next=sample();
            if(next!=null){
                current=next;lastGood=ms;
                due=ms+(next.pads.Length==0?100:24);
            }else{
                // During a write the shared timestamp is zero. Do not switch
                // to a virtual mirror for that frame or replay the last edge.
                bool recent=lastGood>=0&&ms-lastGood<115;
                if(!recent)current=null;
                due=ms+(recent?8:200);
            }
            return current;
        }
    }

    // Exercise the actual reader and WPF grid through a disposable channel.
    // No device is claimed, and no game API receives these generated inputs.
    static void CheckPreviewPads188(){
        string name=@"Local\Luma.Private188."+Guid.NewGuid().ToString("N");
        var before=checkedCases;
        long time=0;
        using(var map=MemoryMappedFile.CreateNew(name,32768))
        using(var writer=map.CreateViewAccessor(0,32768))
        using(var host=new ClassicHost(true)){
            var root=host.Canvas();host.BuildPhysicalGrid();
            var bounds=new System.Windows.Size(1280,720);
            root.Measure(bounds);root.Arrange(new System.Windows.Rect(bounds));root.UpdateLayout();
            var cards=Enumerable.Range(1,8).Select(i=>new Seat{
                id=new string('a',24),sdl=true,session81=i+100,player132=i,virtualOn=true,
                route81=i+30,mask161=0,outputStatus="ready",activeOutput="ps"}).ToArray();
            var feed=new PreviewPads188(()=>ReadChannel188(name));
            var pad=new ClassicController{Bridge=()=>feed.Poll(time)};
            var json=new JavaScriptSerializer();
            Func<Keys> sample=()=>{
                byte[] bytes=Encoding.UTF8.GetBytes(json.Serialize(new{pads=cards}));
                writer.Write(0,0L);writer.Write(8,bytes.Length);
                writer.WriteArray(12,bytes,0,bytes.Length);
                writer.Write(0,DateTime.UtcNow.Ticks);time+=40;
                return pad.Read();
            };
            Require(sample()==Keys.None&&pad.shownFrame.pads.Length==8,"preview eight separate sessions");
            var start=host.grid.Current;
            for(int i=1;i<=8;i++){
                var p=cards.Single(x=>x.player132==i);
                bool right=i%2==1;
                p.mask161=right?8:4;
                var k=sample();
                Require(k==(right?Keys.Right:Keys.Left)&&pad.LastSeat==100+i&&host.PhysicalMove(k),
                    "preview mapped seat moves exactly once "+i);
                p.mask161=0;Array.Reverse(cards);
                Require(sample()==Keys.None,"preview reordered release");
            }
            Require(host.grid.Current==start,"preview movement balanced");
            var one=cards.Single(x=>x.player132==1);
            var two=cards.Single(x=>x.player132==2);
            one.mask161=4096;
            Require(sample()==Keys.Enter&&pad.LastSeat==101,"preview accept");
            writer.Write(0,0L);time+=40;
            Require(pad.Read()==Keys.None&&pad.shownFrame!=null,"bridge write in progress");
            one.route81=81;
            Require(sample()==Keys.None&&!pad.Connected185(101),"replaced output loses pending close authority");
            Require(sample()==Keys.None,"no held input from replacement");
            one.mask161=0;sample();
            one.player132=2;two.player132=1;
            Require(sample()==Keys.None&&!pad.Connected185(101)&&!pad.Connected185(102),"player swap cancels confirmations");
            sample();two.mask161=8;one.mask161=4;
            Require(sample()==Keys.Left&&pad.LastSeat==101,"two directions select only one local action");
            one.mask161=two.mask161=0;sample();
            one.route81=two.route81;two.mask161=4096;
            Require(sample()==Keys.None&&!pad.Connected185(101)&&!pad.Connected185(102),"duplicate route cannot confirm");
            writer.Write(0,0L);time+=250;
            Require(feed.Poll(time)==null,"expired channel releases fallback");
            time+=220;cards=new[]{new Seat{session81=77,player132=1,id=new string('c',24),sdl=true}};
            Require(sample()==Keys.None,"legacy preview available");
            cards[0].menu152=128;
            Require(sample()==Keys.Right&&pad.LastSeat==77,"legacy preview navigation");
            writer.Write(8,40000);time+=250;
            Require(feed.Poll(time)==null,"oversized channel rejected");
        }
        Console.WriteLine("PASS preview WPF, private shared memory, legacy and eight synthetic sessions: "+(checkedCases-before));
    }
}
