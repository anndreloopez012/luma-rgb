using System;
using System.Linq;
using System.Threading;
using System.Web.Script.Serialization;

internal static class InventoryCheck66
{
    static int count;
    static void Verify(bool test,string name)
    {
        if(!test)throw new Exception(name);
        count++;
    }
    static void Events()
    {
        var q=new DeviceChanges66();
        int both=DeviceChanges66.Inventory|DeviceChanges66.Lighting;
        Verify(DeviceChanges66.Classify(0x219,0x8000,true)==both,"arrival");
        Verify(DeviceChanges66.Classify(0x219,0x8004,true)==both,"removal");
        Verify(DeviceChanges66.Classify(0x219,7,true)==1,"node-only change");
        Verify(DeviceChanges66.Classify(0x219,7,false)==both,"registration fallback");
        Verify(DeviceChanges66.Classify(0x219,0x8001,true)==0,"removal query only");
        Verify(DeviceChanges66.Classify(0x218,18,true)==both,"resume");
        Verify(DeviceChanges66.Classify(0x7e,0,true)==1,"display");
        Verify(DeviceChanges66.Classify(0xff,7,false)==0,"no rescan on raw input");
        q.Signal(0,both);q.Signal(180,1);
        Verify(q.Drain(260)==0&&q.Remaining(260)==180,"device settling");
        Verify(q.Drain(440)==both&&q.Remaining(440)==0&&q.Drain(441)==0,"combined once");
        for(int i=1000;i<2200;i+=40)q.Signal(i,1);
        Verify(q.Drain(2200)==1,"bounded latency in continuous burst");
    }
    static void Worker()
    {
        int calls=0,active=0,max=0;
        using(var entering=new AutoResetEvent(false))
        using(var release=new AutoResetEvent(false)){
            var cache=new InventoryWork66<int>(delegate{
                int n=Interlocked.Increment(ref calls);
                max=Math.Max(max,Interlocked.Increment(ref active));
                try{
                    if(n==2||n==5){entering.Set();release.WaitOne(3500);}
                    if(n==4)throw new InvalidOperationException();
                    return new[]{n};
                }finally{Interlocked.Decrement(ref active);}
            });
            cache.Refresh();
            Verify(SpinWait.SpinUntil(()=>cache.Version==1,3000)&&cache.Read().Single()==1,"prewarm");
            cache.Refresh();
            Verify(entering.WaitOne(3000),"background rescan");
            for(int i=0;i<20;i++)cache.Refresh();
            Verify(cache.Read().Single()==1&&calls==2,"stale snapshot is readable");
            release.Set();
            Verify(SpinWait.SpinUntil(()=>cache.Version==2,3000)&&cache.Read().Single()==3&&calls==3,"one retry");
            Verify(max==1,"single active collector");
            cache.Refresh();
            Verify(SpinWait.SpinUntil(()=>cache.Version==3,3000)&&cache.Read().Single()==3,"provider failure");
            cache.Refresh();
            Verify(entering.WaitOne(3000),"scan in progress");
            cache.Stop();cache.Refresh();release.Set();
            Verify(SpinWait.SpinUntil(()=>Volatile.Read(ref active)==0,3000)&&cache.Read().Single()==3&&calls==5,"disposal");
        }
    }
    static void Receivers()
    {
        Verify(Luz.GameHid66(new[]{"HID_DEVICE_UP:0001_U:0005"},null),"gamepad hardware ID");
        Verify(Luz.GameHid66(null,new[]{"hid_device_system_game"}),"gamepad compatible ID");
        Verify(!Luz.GameHid66(new[]{"HID_DEVICE_UP:0001_U:0006"},null),"keyboard is not a gamepad");
        uint product=Luz.LogitechMouse66(@"HID\VID_046D&PID_AC03&MI_00\FAKE","Mouse");
        Verify(product==0xac03&&Luz.LogitechMouse66(@"HID\VID_0001&PID_AC03\FAKE","Mouse")==0,"Logitech mouse vendor");
        var dongle=new Luz.Interface66{Container="A",Kind="USB",Product="LIGHTSPEED Receiver",Usb=true};
        var mouse=new Luz.Interface66{Container="A",Kind="Mouse",LogitechMouse=product};
        Verify(!Luz.GroupInterfaces66(new[]{dongle,mouse}).Any(x=>x.BoundMouse),"generic receiver is not a G604");
        Verify(Luz.GroupInterfaces66(new[]{dongle,mouse},product).Single().BoundMouse,"saved receiver");
        Verify(!Luz.GroupInterfaces66(new[]{dongle,mouse},0x1234).Any(x=>x.BoundMouse),"different receiver");
        Verify(!Luz.GroupInterfaces66(new[]{dongle},product).Any(x=>x.BoundMouse),"disconnected mouse");
        Verify(!Luz.GroupInterfaces66(new[]{dongle,mouse,new Luz.Interface66{Container="B",Kind="Mouse",LogitechMouse=product}},product).Any(x=>x.BoundMouse),"ambiguous receiver");
        var list=Luz.GroupInterfaces66(new[]{
            new Luz.Interface66{Container="PRIVATE-1",Kind="USB",Product="Receiver",Usb=true},
            new Luz.Interface66{Container="PRIVATE-1",Kind="Keyboard",Label="HID"},
            new Luz.Interface66{Container="PRIVATE-1",Kind="Mouse",Label="HID"},
            new Luz.Interface66{Container="PRIVATE-1",Kind="Mouse",Label="HID"},
            new Luz.Interface66{Container="PRIVATE-2",Kind="Mouse",Product="Receiver"},
            new Luz.Interface66{Container="PRIVATE-3",Kind="HIDClass",Controller=true,Label="Controller"},
            new Luz.Interface66{Container="PRIVATE-4",Kind="MEDIA",Label="Audio",Usb=true},
            new Luz.Interface66{Container="PRIVATE-5",Kind="USB",Label="Dock",Usb=true}
        }).ToArray();
        Verify(list.Length==4,"composite receiver, second mouse, gamepad and dock");
        Verify(list[0].name=="Receiver"&&list[0].detail.Contains("Teclado")&&list[0].detail.Contains("Rat"),"multiple roles");
        Verify(list[2].detail.Contains("Mando")&&list[3].group=="Otros USB","class labels");
        Verify(!new JavaScriptSerializer().Serialize(list).Contains("PRIVATE"),"no local identity in mobile JSON");
        var collapsed=Luz.Collapse54(list);
        Verify(collapsed.Length==3&&collapsed[0].detail.Contains("2"),"same model counts physical devices");
    }
    public static int Main()
    {
        try{
            Events();Worker();Receivers();
            Console.WriteLine("PASS Inventory 6.6 | "+count+" cases, USB/HID debounce, WMI cache, grouping and privacy");
            return 0;
        }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
    }
}
