#if LUMA_PARITY
using System;
using System.Text;
using System.IO;
using System.Linq;

internal static partial class NativeStores160 {
    internal static void PackageChecks180(Action<bool,string> check){
        Func<string,string[]> parse=issue=>{
            using(var buffer=new MemoryStream())
            using(var w=new BinaryWriter(buffer)){
                Action<byte,string> key=(kind,name)=>{w.Write(kind);w.Write(Encoding.ASCII.GetBytes(name));w.Write((byte)0);};
                Action<string,int> number=(name,value)=>{key(2,name);w.Write(value);};
                w.Write(0x06565528);w.Write(1);
                foreach(int n in new[]{0,7,8,9,10}){
                    int id=n==10&&issue=="duplicate"?7:n;
                    w.Write(id);w.Write(new byte[32]);
                    key(0,id.ToString());number("packageid",issue=="foreign"?id+1:id);
                    number("status",n==8?2:0);number("licensetype",n==9?3:1);
                    key(0,"appids");number("0",77+n);number(issue=="hole"?"2":"1",82);
                    if(issue=="duplicate app")number("2",82);
                    w.Write((byte)8);
                    key(0,"depotids");number("0",8888);w.Write((byte)8);
                    key(0,"extended");key(0,"appids");number("0",7777);w.Write((byte)8);
                    w.Write((byte)8);w.Write((byte)8);w.Write((byte)8);
                }
                w.Write(UInt32.MaxValue);
                if(issue=="suffix")w.Write((byte)1);
                if(issue=="truncated")buffer.SetLength(buffer.Length-3);
                if(issue=="unknown"){buffer.Position=0;w.Write(0x06565529);}
                buffer.Position=0;return new SteamPackages180(buffer).Read();
            }
        };
        check(parse("").SequenceEqual(new[]{"82","84","87"}),
            "skip package zero, inactive packages, unsupported licenses, depot IDs and nested app IDs");
        foreach(string bad in new[]{"truncated","unknown","foreign","duplicate","duplicate app","suffix","hole"}){
            bool blocked=false;
            try{parse(bad);}catch(InvalidDataException){blocked=true;}catch(EndOfStreamException){blocked=true;}
            check(blocked,"Steam metadata rejected: "+bad);
        }
        var game=new Title("Steam","77","Juego");
        var picker=new SteamPicker180(new[]{game});
        var review=new Review176{option=1,previous=new[]{"18"},picker180=picker,additions=new Title[0]};
        check(!picker.Stage(review)&&!picker.Toggle(review,new Title("Steam","77","Ajeno"))&&
              picker.Toggle(review,game)&&!picker.Ready(review)&&picker.Stage(review)&&picker.Ready(review),
              "review must be created from an explicit choice");
        review.proposed=new[]{"18","77","22"};
        check(!picker.Ready(review),"no additional ID after review");
    }
}
#endif
