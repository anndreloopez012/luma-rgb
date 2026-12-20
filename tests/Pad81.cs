using System;

partial class Luz {
    internal static void CheckPad81(Action<bool,string> check){
        check(!new Devices62().viiper81&&OutputFor81("follow","switch","ps",false)=="switch","VIIPER disabled by default");
        check(OutputFor81("follow","switch","switch",true)=="switch","Switch uses physical hardware");
        check(OutputFor81("native","switch","ps",true)=="switch","Original mode overrides optional output");
        check(OutputFor81("follow","switch","ps",true)=="ns2pro","Optional provider for PlayStation");
        check(OutputFor81("follow","switch","xbox",true)=="ns2pro","Optional provider for Xbox");
        check(OutputFor81("follow","switch","generic",true)=="ns2pro","Optional provider for generic gamepads");
        var virtualNintendo=new LivePad62{activeOutput="ns2pro",outputStatus="ready",provider="viiper",virtualOn=true};
        check(Input65(virtualNintendo)=="Sin verificar","Unverified Nintendo route");
        virtualNintendo.hidden=true;
        check(Input65(virtualNintendo)=="Única","Confirmed Nintendo isolation");
        check(Player132(virtualNintendo,1)==2,"Los puentes anteriores conservan la numeración de la lista");
        virtualNintendo.player132=7;
        check(Player132(virtualNintendo,0)==7&&Player132(virtualNintendo,2)==7,"La selección no cambia la plaza asignada");
        check(Hint65(virtualNintendo,"steam").Contains("Steam")&&!Hint65(virtualNintendo,"ready").Contains("Steam"),
            "La excepción de Steam se muestra sin falsear la verificación de otras aplicaciones");
        var p=new LivePad62{id="private-player-a",name="private-player-name",family="switch",session81=1,
            route81=3,hasDown81=true,gyro=true,rumble=true,outputStatus="ready",provider="vigem",virtualOn=true,
            activeOutput="ps",hidden=true,downEdges81=8,sentEdges81=6,gx=23,motion81=30};
        var second=new LivePad62{id="private-player-b",session81=2,hasDown81=true,outputStatus="ready"};
        var frame=new Pads62{pads=new[]{p,second}};
        var e=new PadEvidence81(p.id);
        long now=DateTime.UtcNow.Ticks;
        e.Read(frame,0,now,true);
        check(e.armed&&!e.One&&e.peak==0&&e.physical==0,"Fresh baseline ignores earlier motion and taps");
        p.downEdges81++;p.sentEdges81++;p.motion81++;p.gx=42;p.edgeAt81=320;
        e.Read(frame,100,now,true);
        check(e.peak==42&&e.physical==1&&e.sent==1&&!e.complete,"Brief tap survives telemetry gap");
        e.Read(frame,700,now,true);
        check(e.One&&!e.Risk,"One accepted report");
        e.Reset(frame);
        p.downEdges81++;p.sentEdges81+=2;
        e.Read(frame,800,now,true);e.Read(frame,1500,now,true);
        check(e.Risk&&!e.One&&e.sent==2,"Extra virtual edge");
        e.Reset(frame);
        p.downEdges81++;p.sentEdges81++;p.edgeAt81=1600;
        second.downEdges81++;second.edgeAt81=1678;
        e.Read(frame,1600,now,true);e.Read(frame,2200,now,true);
        check(e.conflict&&e.Risk&&!e.One,"Another pad pressed in the same interval");
        e.Reset(frame);
        p.downEdges81++;p.edgeAt81=2400;
        e.Read(frame,2400,now,true);e.Read(frame,3000,now,true);
        check(e.complete&&!e.One&&e.sent==0&&!e.conflict,"Missing report is not a pass");
        p.hidden=false;e.Read(frame,3200,now,true);
        check(e.Exposed&&e.Risk&&!e.Reliable,"Unverified live output");
        p.outputNeutral=true;e.Read(frame,3300,now,true);
        check(!e.Exposed&&!e.Reliable,"Neutral transition does not infer duplicates");
        p.outputNeutral=p.virtualOn=false;p.activeOutput="switch";p.route81=0;
        e.Read(frame,3400,now,true);
        p.downEdges81++;p.edgeAt81=3500;
        e.Read(frame,3500,now,true);e.Read(frame,4200,now,true);
        check(e.One&&e.Mode=="Nintendo físico"&&e.sent==0,"Actual native Switch");
        p.family="xbox";check(e.Mode=="Xbox físico","No synthetic Nintendo identity");
        e.vibration=1;e.pulse=now;
        frame.pulseAck81=now-2;frame.pulseAccepted81=true;
        e.Read(frame,4300,now,true);
        check(e.vibration==1,"Foreign acknowledgement ignored");
        frame.pulseAck81=now;e.Read(frame,4400,now,true);
        check(e.vibration==2&&e.PulseText.Contains("sentiste"),"Acknowledgement requires human confirmation");
        frame.pads=new[]{second};e.Read(frame,4500,now,true);
        check(!e.Supported&&!e.One,"No stale pass when disconnected");
        frame.pads=new[]{p,second};e.Read(frame,4600,now,true);
        check(e.reconnects==0,"A telemetry delay does not imply reconnection");
        p.session81++;e.Read(frame,4700,now,true);
        check(e.reconnects==1&&e.physical==0&&e.peak==0&&e.vibration==0,"Reconnect resets evidence for only this physical session");
        check(!e.Report(1).Contains("private-"),"Clipboard text contains no raw name or identity");
        p.session81=0;e.Read(frame,4800,now,true);
        check(!e.Supported&&!e.One,"An old bridge cannot issue a test result");
    }
}
