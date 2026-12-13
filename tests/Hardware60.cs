using System;
using System.Linq;

static class Hardware60
{
    static Motor.Accessory Device(int type,int id,int count,string name,string location=""){
        return new Motor.Accessory{Type60=type,Id=id,Count=count,Name=name,Key=name+"-"+id,
            Direct=true,Port=16842,Location60=location};
    }

    internal static void Review(Action<bool,string> check){
        using(var m=new Motor()){
            var gpu=Device(2,0,4,"Graphics");
            var gpu2=Device(2,1,1,"Graphics II");
            var cooler=Device(3,2,12,"Water Pump");
            var chassis=Device(15,3,9,"Chassis");
            var dimmB=Device(1,4,4,"DDR","bus: 0x55");
            var dimmA=Device(1,5,8,"DDR","bus: 0x53");
            var strip=Device(4,6,18,"Desk strip");
            m.Devices.AddRange(new[]{gpu,gpu2,cooler,chassis,dimmB,dimmA,strip});
            m.Configure60(false,false,new string[0]);
            check(m.leds.SequenceEqual(new[]{4,12,9,8,4,0,0}),"Perfiles por tipo y memoria ordenada");
            check(m.ids.SequenceEqual(new[]{0,2,3,5,4,-1,-1}),"Índices de SDK conservados");
            check(!gpu.Direct&&gpu.Zoned60&&gpu2.Direct&&strip.Direct,"No duplica zonas ni absorbe la tira externa");
        }
        using(var m=new Motor()){
            var linked=Device(2,0,2,"Personalizada");
            var second=Device(1,1,6,"DDR");
            var oversized=Device(3,2,513,"AIO");
            var manual=Device(15,3,4,"Case");manual.Direct=false;
            var external=Device(2,4,1,"GPU");external.Port=6742;
            m.Devices.AddRange(new[]{linked,second,oversized,manual,external});
            m.Configure60(false,true,new[]{linked.Key});
            check(m.ids.All(n=>n==-1)&&linked.Direct,"Conserva vinculación y separa servidores RGB");
        }
        using(var m=new Motor()){
            for(int k=1;k<=5;k++){
                var ram=Device(1,k,k,"RAM "+k);ram.Port=16843;m.Devices.Add(ram);
            }
            var other=Device(2,6,3,"GPU","0x5A");other.Port=16843;m.Devices.Add(other);
            m.Configure60(true,true,new string[0]);
            check(m.leds.SequenceEqual(new[]{0,0,0,1,2,3,4}),"El motor de memoria descarta GPU y limita a cuatro zonas");
        }
        using(var m=new Motor()){
            m.Devices.Add(Device(4,1,33,"NZXT Kraken X3 Series"));
            m.Devices.Add(Device(4,2,16,"NZXT Smart Device V2"));
            m.Configure60(false,false,new string[0]);
            check(m.Special60(1)&&m.Special60(2),"Perfiles NZXT conservados");
        }
        check(Luz.IsG60460(new[]{Device(6,0,1,"G604 Wireless Gaming Mouse")}),"G604 detectado");
        check(!Luz.IsG60460(new[]{Device(6,0,1,"G6041"),Device(5,1,2,"G604")}),"Alternativa HID por tipo y nombre");
        for(int device=1;device<=2;device++){
            bool continuous=true;
            for(int size=1;size<=512;size++){
                var zones=Enumerable.Range(0,size).Select(i=>Motor.Zone60(device,i,size,false)).Distinct();
                continuous&=zones.SequenceEqual(Enumerable.Range(device==1?1:6,Math.Min(size,device==1?5:2)));
            }
            check(continuous,"Segmentación de 1 a 512 LED · "+device);
        }
    }
}
