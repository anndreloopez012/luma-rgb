using System;
using Frame=Luz.Pads62;
using Pad=Luz.LivePad62;

internal sealed partial class ClassicHost {
    // Exercise the same diagnostic used by the sidebar and private observer.
    static void CheckCoop184(){
        Luz.CheckPair186(Require);
        int checks=0;
        Action<bool,string> check=(ok,text)=>{Require(ok,"cooperative diagnostic: "+text);checks++;};
        var a=new Pad{player132=2,session81=17,route81=1,outputStatus="ready",activeOutput="xbox",virtualOn=true,hidden=true,mask161=0};
        var b=new Pad{player132=8,session81=18,route81=2,outputStatus="ready",activeOutput="xbox",virtualOn=true,hidden=true,mask161=-1};
        var frame=new Frame{sample68=10*TimeSpan.TicksPerSecond,pads=new[]{a,b}};
        var proof=new CoopEvidence184();
        int channels=2;
        Action next=()=>{frame.sample68+=65*TimeSpan.TicksPerMillisecond;proof.Observe(frame,frame.sample68,2,channels);};
        Action testPair=()=>{
            a.mask161=0;b.menu152=0;next();
            a.mask161=4;next();a.mask161=0;next();
            b.menu152=128;next();b.menu152=0;next();
            b.menu152=128;a.mask161=4;next();next();next();
        };
        proof.Observe(null,frame.sample68,0,0);
        check(!proof.Complete&&proof.Hint.Contains("Luma Mando"),"no bridge");
        frame.pads=new Pad[0];channels=0;next();
        check(!proof.Complete&&proof.Hint.Contains("receptor"),"USB is not a player");
        channels=2;next();
        check(!proof.Complete&&proof.Hint.Contains("Windows"),"XInput alone is not physical evidence");
        frame.pads=new[]{a};next();
        check(!proof.Complete&&proof.Hint.Contains("segundo"),"sleeping second pad");
        frame.pads=new[]{a,b};a.mask161=4;next();
        check(proof.Solo==0,"an already held direction cannot qualify");
        a.mask161=0;next();
        a.tx=30;b.tx=25;a.mask161=4096;b.menu152=1;next();
        check(proof.Solo==0,"ignore drift and face buttons");
        a.tx=b.tx=89;next();next();next();
        a.tx=0;next();
        check(proof.Solo==0&&!proof.Together,"mirror and staggered release");
        b.tx=0;next();a.tx=-80;next();
        check(proof.Solo==2&&proof.Hint.Contains("Centra"),"J2 alone");
        a.tx=0;next();
        check(proof.Hint.Contains("J8"),"missing seat");
        frame.pads=new[]{b,a};b.ty=80;next();b.ty=0;next();
        check(proof.Solo==130&&!proof.Complete,"J8 survives frame reorder");
        a.mask161=4;b.menu152=128;next();
        proof.Observe(frame,frame.sample68+400*TimeSpan.TicksPerMillisecond,2,2);
        check(!proof.Complete,"one repeated packet cannot prove overlap");
        next();check(!proof.Complete,"brief overlap insufficient");
        next();check(proof.Complete,"modern and legacy with steady overlap");
        channels=1;next();check(!proof.Complete&&proof.Hint.Contains("Faltan salidas"),"missing Xbox output");
        channels=-1;next();check(!proof.Complete&&proof.Hint.Contains("Esperando"),"unknown Xbox count");
        channels=2;next();
        check(proof.Solo==0&&!proof.Complete,"route reacquisition requires a new pair test");
        b.outputNeutral=true;next();
        check(!proof.Complete&&proof.Hint.Contains("pausa"),"neutralized output");
        b.outputNeutral=false;b.hidden=false;next();
        check(!proof.Complete&&proof.Hint.Contains("doble entrada"),"virtual source unhidden");
        b.hidden=true;b.route81=1;next();
        check(!proof.Complete&&proof.Solo==0&&proof.Hint.Contains("comparten"),"route collision");
        b.route81=2;next();check(proof.Solo==0,"recovered route requires neutral");
        testPair();check(proof.Complete,"clean second attempt");
        b.session81++;next();check(!proof.Complete&&proof.Solo==0,"replacement cannot inherit");
        testPair();b.route81++;next();check(!proof.Complete,"changed route cannot inherit");
        testPair();frame.pads=new[]{b};next();frame.pads=new[]{a,b};next();
        check(!proof.Complete&&proof.Solo==0,"disconnect invalidates all paired evidence");
        channels=0;
        a.activeOutput="ps";b.activeOutput="switch";b.virtualOn=false;b.hidden=false;
        testPair();check(proof.Complete,"non-Xbox pair needs no XInput slots");
        proof.Observe(frame,frame.sample68+2*TimeSpan.TicksPerSecond,2,0);
        check(!proof.Complete&&proof.Solo==0,"old telemetry revoked");
        b.player132=2;next();check(!proof.Complete&&proof.Hint.Contains("comparten"),"player collision");
        b.player132=8;b.session81=a.session81;next();check(!proof.Complete&&proof.Hint.Contains("comparten"),"session collision");
        b.player132=0;next();check(!proof.Complete&&proof.Hint.Contains("válido"),"invalid player");
        Console.WriteLine("PASS independent and simultaneous input, route and session changes: "+checks+" synthetic diagnostics");
    }
}
