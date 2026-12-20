using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;

// Device-free transcript. No physical mouse or simulated Windows input.
static class LogitechButtonsTests
{
    sealed class Device:ILogitechHid
    {
        public string model="G604 Wireless Gaming Mouse";
        public int writes,reads;
        public byte mode=1;
        public bool watching,failMap,custom;
        public byte[] map=Identity();
        public readonly Queue<byte[]> pending=new Queue<byte[]>();
        public readonly List<int> dpi=new List<int>();
        public static byte[] Identity(){return Enumerable.Range(1,16).Select(n=>(byte)n).ToArray();}
        public byte Feature(int id){
            switch(id){case 5:return 3;case 0x8100:return 9;case 0x8110:return 10;case 0x2201:return 12;case 0x8060:return 11;}
            return 0;
        }
        public byte[] Receive(int ms){reads++;return pending.Dequeue();}
        public void Push(int mask){pending.Enqueue(new byte[]{0x11,1,10,0,(byte)(mask>>8),(byte)mask,0});}
        public byte[] Request(byte index,byte function,params byte[] args){
            switch(index*16+function){
                case 3*16:return new byte[]{(byte)model.Length};
                case 3*16+1:return System.Text.Encoding.ASCII.GetBytes(model.Substring(args[0])).Take(16).ToArray();
                case 9*16:return new byte[]{1,3,1,5,1,16,16,0,255,10,4,0,0,0,0,0};
                case 9*16+1:writes++;mode=args[0];break;
                case 9*16+2:return new byte[]{mode};
                case 9*16+4:return new byte[]{0,1,0};
                case 9*16+5:
                    if(args[0]!=0||args[1]!=1||args[2]!=0)throw new Exception("Unexpected profile");
                    switch(args[3]){
                        case 0:return new byte[]{1,1,0,0x90,1,0x20,3,0x40,6,0x80,12,0,0,0xff,0xff,0xff};
                        case 32:return new byte[]{128,1,0,1,128,1,0,2,128,1,0,4,144,7,0,0};
                        case 48:return new byte[]{128,1,0,8,128,1,0,16,128,2,0,(byte)(custom?34:32),128,2,0,31};
                        case 64:return new byte[]{128,2,0,30,144,4,0,0,144,3,0,0,144,1,0,0};
                        case 80:return new byte[]{144,2,0,0,144,16,0,0,144,17,0,0,255,255,255,255};
                    }
                    throw new Exception("Unexpected sector");
                case 10*16:return new byte[]{13};
                case 10*16+1:writes++;watching=true;break;
                case 10*16+2:writes++;watching=false;break;
                case 10*16+3:return (byte[])map.Clone();
                case 10*16+4:
                    writes++;map=(byte[])args.Clone();
                    if(failMap){failMap=false;throw new IOException("Lost ACK");}
                    break;
                case 12*16+2:return new byte[]{0,12,128};
                case 12*16+3:writes++;dpi.Add(args[1]*256+args[2]);break;
                case 11*16+1:return new byte[]{1};
                default:throw new Exception("Unexpected HID request, possibly persistent");
            }
            return new byte[3];
        }
    }
    public static void Test(Action<bool,string> check){
        var d=new Device();
        var changes=new List<int>();
        var native=new List<int>();
        d.pending.Enqueue(new byte[]{0x11,2,10,0,0,64,0}); // other wireless endpoint
        d.pending.Enqueue(new byte[]{0x11,1,10,7,0,64,0}); // command, not event
        d.pending.Enqueue(new byte[]{0x11,1,9,0,0,64,0});  // another feature
        d.pending.Enqueue(new byte[]{0x11,1,10});
        foreach(int mask in new[]{7,0,64,64,192,384,256,0,16,0,32,0,8,0,512,0,1024,0,2048,0,4096,0})d.Push(mask);
        bool active=false;
        var session=new LogitechButtons(d,id=>id==11,(id,down)=>changes.Add(down?id:-id),on=>{
            if(!on)return;
            active=true;
            check(d.watching&&d.mode==2&&d.map.SequenceEqual(new byte[]{1,2,3,0,0,5,0,0,0,0,0,0,0,14,15,16}),
                "G604 conserva clics y Adelante, sustituye Atrás y los botones especiales");
        },(id,down)=>native.Add(down?id:-id));
        session.Run(()=>d.pending.Count==0);
        check(active&&changes.SequenceEqual(new[]{20,21,-20,22,-21,-22,11,-11,18,-18,19,-19}),
            "G604 distingue pulsación, liberación, botones simultáneos y receptor");
        check(native.SequenceEqual(new[]{12,-12,25,-25,24,-24,23,-23}),
            "G604 muestra G6, G4 y DPI sin lanzar asignaciones ni cambiar la función nativa");
        check(d.dpi.SequenceEqual(new[]{400,3200,1600,3200}),"G604 permite alternar DPI y mantener G4");
        check(!d.watching&&d.mode==1&&d.map.SequenceEqual(Device.Identity()),"G604 restaura al salir");
        foreach(var unsafeDevice in new[]{new Device{model="G915 TKL"},new Device{custom=true},new Device{mode=2}}){
            var refused=false;
            try{new LogitechButtons(unsafeDevice,i=>false,(i,b)=>{},on=>{}).Run(()=>true);}
            catch(InvalidDataException){refused=true;}
            check(refused&&unsafeDevice.writes==0,"G604 rechaza otro HID, perfil personalizado o sesión externa");
        }
        var lost=new Device{failMap=true};
        bool failed=false;
        try{new LogitechButtons(lost,i=>false,(i,b)=>{},on=>{}).Run(()=>false);}catch(IOException){failed=true;}
        check(failed&&lost.mode==1&&!lost.watching&&lost.map.SequenceEqual(Device.Identity()),"G604 restaura al perder la respuesta de escritura volátil");
        var previous=new Device{mode=2,map=LogitechButtons.Mapping(false,true)};
        new LogitechButtons(previous,i=>false,(i,b)=>{},on=>{}).Run(()=>true);
        check(previous.mode==1&&previous.map.SequenceEqual(Device.Identity()),"G604 recupera sesión interrumpida de Luma");
    }
}
