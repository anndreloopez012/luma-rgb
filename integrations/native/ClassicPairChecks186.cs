using System;
using System.Drawing;
using System.IO;
using System.Linq;

partial class Luz {
    // UI and telemetry fixtures use no MMF, HID, physical driver or profile.
    internal static void CheckPair186(Action<bool,string> require){
        int count=0;
        Action<bool,string> check=(ok,msg)=>{require(ok,"local pair: "+msg);count++;};
        var a=new LivePad62{player132=2,session81=101,route81=71,virtualOn=true,hidden=true,
            hasDown81=true,activeOutput="xbox",outputStatus="ready"};
        var b=new LivePad62{player132=8,session81=202,route81=72,virtualOn=true,hidden=true,
            hasDown81=true,activeOutput="ps",outputStatus="ready"};
        var frame=new Pads62{sample68=TimeSpan.TicksPerSecond*10,pads=new[]{a,b}};
        int outputs=1;
        var proof=new ClassicPair186();
        Action poll=()=>{
            frame.sample68+=100*TimeSpan.TicksPerMillisecond;
            proof.Read(frame,frame.sample68,2,outputs);
        };
        Action settle=()=>{for(int i=0;i<6;i++)poll();};
        Action<LivePad62> tap=p=>{
            p.down81=true;p.downEdges81++;poll();
            p.down81=false;if(p.virtualOn&&!p.outputNeutral)p.sentEdges81++;
            settle();
        };
        Action both=()=>{a.tx=-85;b.ty=81;settle();a.tx=b.ty=0;poll();};
        Action start=()=>{proof.Restart();poll();};
        start();check(proof.Hint.Contains("J2"),"sparse seats");
        tap(a);check(proof.Step==1&&proof.Bus[0]&&proof.Hint.Contains("J8"),"accepted output after input");
        frame.pads=new[]{b,a};tap(b);check(proof.Step==2&&proof.Bus[1],"stable order after enumeration change");
        a.tx=78;b.ty=-82;poll();
        for(int i=0;i<9;i++)proof.Read(frame,frame.sample68+500000,2,1);
        check(!proof.Complete&&proof.Overlap==0,"same packet is not sustained input");
        poll();poll();
        using(var panel=new PairPanel186(null,proof))
        using(var image=new Bitmap(panel.ClientSize.Width,panel.ClientSize.Height)){
            check(OwnPad153(panel),"only a single navigation reader");
            panel.TopLevel=false;
            panel.FormBorderStyle=System.Windows.Forms.FormBorderStyle.None;
            panel.ClientSize=image.Size;
            panel.Visible=true;
            panel.PerformLayout();
            check(panel.Controls.Cast<System.Windows.Forms.Control>().Count(c=>c.Visible)==2,"only Back and Repeat for one pair");
            panel.DrawToBitmap(image,new Rectangle(Point.Empty,image.Size));
            image.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"pair186.png"),System.Drawing.Imaging.ImageFormat.Png);
            check(panel.Controls.Cast<System.Windows.Forms.Control>().All(c=>panel.ClientRectangle.Contains(c.Bounds)),"pair controls fit");
        }
        settle();check(proof.Complete&&proof.Bus.All(x=>x),"two independent taps and joint live input");
        a.tx=b.ty=0;frame.pads=new[]{a};poll();
        check(!proof.Complete&&!proof.Checked.Any(x=>x)&&proof.Hint.Contains("segundo"),"disconnect invalidates pair");
        frame.pads=new[]{a,b};b.session81++;b.down81=true;poll();
        b.down81=false;poll();check(!proof.Complete&&proof.Step==0,"reconnect cannot inherit prior result");
        tap(a);a.route81=88;poll();check(proof.Step==0&&proof.Reason.Contains("Reconexión"),"reroute starts new proof");
        a.downEdges81++;a.sentEdges81+=2;settle();poll();
        check(proof.Blocked&&proof.Hint.Contains("doble entrada"),"duplicate accepted pulse stays visible");
        start();a.downEdges81++;settle();check(proof.Blocked&&!proof.Bus[0],"physical edge alone is not a bus report");
        start();a.sentEdges81++;settle();check(proof.Blocked&&!proof.Checked[0],"bus activity cannot claim physical input");
        start();a.downEdges81++;a.sentEdges81++;b.sentEdges81++;settle();
        check(proof.Blocked&&proof.Hint.Contains("otra salida"),"possible crossed virtual channel");
        start();a.downEdges81++;b.downEdges81++;poll();check(proof.Step==0&&proof.Reason.Contains("doble"),"mirrored physical edges");
        start();b.hidden=false;poll();check(proof.Blocked&&proof.Hint.Contains("doble"),"unhidden virtual source");
        b.hidden=true;frame.hideStatus="steam";poll();check(proof.Blocked&&proof.Hint.Contains("Steam"),"store exclusion");
        frame.hideStatus="";b.route81=a.route81;poll();check(proof.Blocked&&proof.Hint.Contains("comparten"),"shared route");
        b.route81=82;outputs=0;poll();check(proof.Blocked&&proof.Hint.Contains("Windows"),"missing Windows channel");
        outputs=1;a.outputNeutral=b.outputNeutral=true;
        start();tap(a);tap(b);both();
        check(proof.Complete&&!proof.Bus.Any(x=>x),"muted overlay tests physical input only");
        b.outputNeutral=false;poll();check(proof.Step==0&&!proof.Complete,"unmuting cannot inherit evidence");
        a.virtualOn=b.virtualOn=a.hidden=b.hidden=a.outputNeutral=false;
        a.activeOutput=b.activeOutput="switch";a.hasDown81=false;outputs=0;
        start();a.ty=85;poll();a.ty=0;settle();tap(b);both();
        check(proof.Complete&&!proof.Bus.Any(x=>x),"direct signal with analog fallback distinct from emulation");
        var third=new LivePad62{player132=4,session81=250,activeOutput="switch",outputStatus="ready"};
        frame.pads=new[]{b,third,a};poll();
        check(proof.Complete&&proof.Count==3,"unrelated third player arrival");
        proof.Read(frame,frame.sample68,0,0,1);
        check(!proof.Complete&&proof.Pair[0]==third&&proof.Pair[1]==b,"explicit pair picker");
        proof.Read(frame,frame.sample68+TimeSpan.TicksPerSecond*2,0,0);
        check(proof.Blocked&&proof.Pair[0]==null,"stale telemetry");
        proof.Pause();check(!proof.Complete&&proof.Count==0,"no carryover across focus loss");
        Console.WriteLine("PASS pair UI, physical vs accepted edges, reconnect and duplicate risks: "+count+" synthetic checks");
    }
}
