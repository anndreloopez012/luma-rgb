using System;
using System.Linq;
using System.IO;
using System.Text;
using System.Diagnostics;

// G604 slots are physical, not Windows keyboard VKs. This model advertises
// 0x8110 (Mouse Button Filter), not the 0x1B04 protocol used by MX devices.
// No sector write functions (0x8100 functions 6..8), keyboard hook or driver.
internal sealed class LogitechButtons
{
    readonly ILogitechHid hid;
    readonly Action<int,bool> change,observeNative;
    readonly Func<int,bool> assigned;
    readonly Action<bool> ready;
    byte profile,buttons,sensor,report;
    byte[] previous;
    int[] dpi;
    int current,shift,held;
    bool shifting;
    // Zero-based physical slot -> stable Luma assignment. First three clicks
    // stay native. Wheel rotation is independent of this 13-button report.
    static readonly int[] slots={-1,-1,-1,25,11,12,20,21,22,24,23,18,19};
    internal static int Slot(int i){return i>=0&&i<slots.Length?slots[i]:-1;}
    internal static byte[] Mapping(bool back,bool forward){
        return new byte[]{1,2,3,0,(byte)(back?0:4),(byte)(forward?0:5),0,0,0,0,0,0,0,14,15,16};
    }
    internal LogitechButtons(ILogitechHid hid,Func<int,bool> assigned,Action<int,bool> change,Action<bool> ready,Action<int,bool> observeNative=null){
        this.hid=hid;this.assigned=assigned;this.change=change;this.ready=ready;
        this.observeNative=observeNative;
    }
    static void Require(bool condition){
        if(!condition)throw new InvalidDataException("Perfil incompatible");
    }
    void Inspect(){
        byte name=hid.Feature(5);
        Require(name>0);
        int size=hid.Request(name,0)[0];
        Require(size>=4&&size<=80);
        string model="";
        while(model.Length<size)model+=Encoding.ASCII.GetString(hid.Request(name,1,(byte)model.Length));
        model=model.Substring(0,size);
        Require(model=="G604 Wireless Gaming Mouse"||model=="G604");
        profile=hid.Feature(0x8100);buttons=hid.Feature(0x8110);
        sensor=hid.Feature(0x2201);report=hid.Feature(0x8060);
        Require(profile>0&&buttons>0&&sensor>0&&report>0);
        var caps=hid.Request(profile,0);
        Require(caps.Length==16&&caps[0]==1&&caps[1]==3&&caps[5]==16&&hid.Request(buttons,0)[0]==13);
        previous=hid.Request(buttons,3);
        byte mode=hid.Request(profile,2)[0];
        // A forcibly terminated instance can leave its volatile map active.
        // Recover only the exact map we recognise, never another host's map.
        if(mode==2&&previous.Length==16&&previous.SequenceEqual(Mapping(previous[4]==0,previous[5]==0))){
            hid.Request(buttons,2);
            hid.Request(buttons,4,Enumerable.Range(1,16).Select(i=>(byte)i).ToArray());
            hid.Request(profile,1,1);
            mode=hid.Request(profile,2)[0];previous=hid.Request(buttons,3);
        }
        Require(mode==1&&previous.SequenceEqual(Enumerable.Range(1,16).Select(i=>(byte)i)));
        var page=hid.Request(profile,4);
        Require(page[0]<=1&&page[1]>=1&&page[1]<=caps[3]);
        var header=hid.Request(profile,5,page[0],page[1],0,0);
        Require(header.Length==16);
        dpi=Enumerable.Range(0,5).Select(i=>(int)BitConverter.ToUInt16(header,3+2*i)).Where(n=>n!=0).ToArray();
        Require(dpi.Length>0&&dpi.All(n=>n>=100&&n<=25600)&&header[2]<dpi.Length);
        shift=dpi[header[2]];
        var actual=hid.Request(sensor,2,0);
        current=actual[1]*256+actual[2];
        Require(current>=100&&current<=25600);
        // Do not replace a custom onboard profile silently. Check only its
        // physical assignments, not macro data, names or device identifiers.
        uint[] factory={0x80010001,0x80010002,0x80010004,0x90070000,0x80010008,0x80010010,
            0x80020020,0x8002001f,0x8002001e,0x90040000,0x90030000,0x90010000,0x90020000};
        for(int slot=0;slot<factory.Length;slot+=4){
            var row=hid.Request(profile,5,page[0],page[1],0,(byte)(32+4*slot));
            Require(row.Length==16);
            for(int i=0;i<4&&slot+i<factory.Length;i++){
                int j=i*4;
                uint value=(uint)(row[j]<<24|row[j+1]<<16|row[j+2]<<8|row[j+3]);
                Require(value==factory[slot+i]);
            }
        }
    }
    void Dpi(int value){hid.Request(sensor,3,0,(byte)(value>>8),(byte)value);}
    void Handle(byte[] packet){
        if(packet==null||packet.Length<7||packet[1]!=1||packet[2]!=buttons||packet[3]!=0||
            packet[0]!=0x10&&packet[0]!=0x11)return;
        int next=(packet[4]<<8|packet[5])&0x1ff8;
        int diff=next^held;
        held=next;
        for(int i=3;i<slots.Length;i++){
            if((diff&(1<<i))==0)continue;
            bool down=(next&(1<<i))!=0;
            int id=slots[i];
            bool native=(id>=23||id==11||id==12)&&!assigned(id);
            if(id==25&&!down&&shifting){shifting=false;Dpi(current);native=true;}
            else if(native&&id>=23&&down){
                if(id==25){shifting=true;Dpi(shift);}
                else{
                    int target=id==23?dpi.Where(n=>n>current).DefaultIfEmpty(current).Min()
                        :dpi.Where(n=>n<current).DefaultIfEmpty(current).Max();
                    if(target!=current&&!shifting)Dpi(target);
                    current=target;
                }
            }
            // Watching a native button never makes it an assignment. G4
            // keeps its temporary shift and G5/G6 retain their Windows map.
            if(!native)change(id,down);
            else if(observeNative!=null)observeNative(id,down);
        }
    }
    static bool Restore(Action action){
        for(int i=0;i<2;i++)try{action();return true;}catch{}
        return false;
    }
    // All host changes are volatile. Retain native acceleration and polling,
    // and put the original map back even on a failed verification.
    internal void Run(Func<bool> stopping){
        Inspect();
        if(stopping())return;
        var oldRate=hid.Request(report,1)[0];
        int oldDpi=current;
        byte[] applied=null;
        bool events=false,mapped=false;
        try{
            hid.Request(profile,1,2);
            Require(hid.Request(profile,2)[0]==2);
            var sensorState=hid.Request(sensor,2,0);
            if(sensorState[1]*256+sensorState[2]!=current)Dpi(current);
            Require(hid.Request(report,1)[0]==oldRate);
            events=true;
            hid.Request(buttons,1);
            var verify=Stopwatch.StartNew();
            while(!stopping()){
                bool back=assigned(11),forward=assigned(12);
                if(applied==null||back!=(applied[4]==0)||forward!=(applied[5]==0)){
                    var next=Mapping(back,forward);
                    mapped=true;
                    hid.Request(buttons,4,next);
                    Require(next.SequenceEqual(hid.Request(buttons,3)));
                    if(applied==null)ready(true);
                    applied=next;
                }
                var p=hid.Receive(120);
                if(p!=null&&p.Length>=3&&p[1]==1&&(p[2]==0x40||p[2]==0x41))
                    throw new IOException("Reconexión del ratón");
                Handle(p);
                // Detect a lost radio link quickly while a virtual key is held.
                if(verify.ElapsedMilliseconds>=(held!=0?1200:60000)){
                    if(hid.Request(profile,2)[0]!=2||!applied.SequenceEqual(hid.Request(buttons,3)))
                        throw new IOException("Cambió el perfil");
                    verify.Restart();
                }
            }
        }finally{
            try{ready(false);}finally{
                if(events)Restore(()=>hid.Request(buttons,2));
                if(mapped)Restore(()=>hid.Request(buttons,4,previous));
                if(!Restore(()=>hid.Request(profile,1,1)))throw new IOException("Vuelve a conectar el ratón");
                // The active DPI can differ from the profile's startup value.
                Restore(()=>{
                    var state=hid.Request(sensor,2,0);
                    if(state[1]*256+state[2]!=oldDpi)Dpi(oldDpi);
                });
            }
        }
    }
}
