using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using Game=NativeLibrary159.Entry;

// Steam's local app metadata, not titles, marketing text or number of
// controllers. Restrict the projection to common/category flags of catalog IDs.
// Unknown formats and unrelated categories (including Remote Play alone) confer
// no capabilities. Unknown titles can be classified per player in the UI.
internal static partial class NativeCommunity160 {
    internal static Dictionary<string,int> SmartTags(Game[] games){
        var appIds=new HashSet<uint>();
        foreach(var g in games)if(g.source=="Steam"&&SteamId(g.token)&&g.id=="steam_"+g.token)appIds.Add(UInt32.Parse(g.token));
        var empty=new Dictionary<string,int>();
        if(appIds.Count==0)return empty;
        try{
            uint user;var dir=SteamFolder(out user);
            if(String.IsNullOrEmpty(dir))return empty;
            var file=Path.Combine(dir,@"appcache\appinfo.vdf");
            if(!NativeLibrary159.LocalFile(file,512L<<20))return empty;
            DateTime stamp=File.GetLastWriteTimeUtc(file);
            using(var input=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete,32768)){
                long size=input.Length;
                var result=ReadSmartTags(input,appIds);
                if(size==input.Length&&stamp==File.GetLastWriteTimeUtc(file))return result;
            }
        }catch(IOException){}catch(UnauthorizedAccessException){}catch(InvalidDataException){}
        return empty;
    }
    static string SmartName(BinaryReader reader,long end,int max){
        var name=new StringBuilder();
        for(int i=0;i<=max&&reader.BaseStream.Position<end;i++){
            int c=reader.ReadByte();if(c==0)return name.ToString();
            name.Append(c<128?(char)c:'?');
        }
        throw new InvalidDataException("Invalid string");
    }
    // Cursor stays inside the current app entry. Never allocate a full app
    // record or recursively materialize untrusted binary KeyValues.
    sealed class SmartEntry {
        readonly BinaryReader input;
        readonly string[] keys;
        readonly long end;
        readonly uint app;
        bool matched,duplicate;
        int mode;
        public SmartEntry(BinaryReader r,string[] table,long stop,uint id){
            input=r;keys=table;end=stop;app=id;
        }
        string Key(){
            if(keys==null)return SmartName(input,end,512);
            if(input.BaseStream.Position+4>end)throw new InvalidDataException();
            uint k=input.ReadUInt32();if(k>=keys.Length)throw new InvalidDataException();
            return keys[k];
        }
        public int Read(){
            if(input.BaseStream.Position>=end||input.ReadByte()!=0||Key()!="appinfo")return 0;
            Block(0,1);
            return matched&&!duplicate?mode:0;
        }
        void Block(int depth,int branch){
            if(depth>30)throw new InvalidDataException();
            var s=input.BaseStream;
            while(s.Position<end){
                int type=input.ReadByte();if(type==8)return;
                string name=Key();
                if(type==0){
                    int child=branch==1&&name=="common"?2:branch==2&&name=="category"?3:0;
                    Block(depth+1,child);
                    continue;
                }
                bool check=branch==1&&name=="appid"||branch==3;
                string value="";
                if(type==1){
                    if(check)value=SmartName(input,end,2048);
                    else{
                        // Descriptions can be long. Skip without decoding.
                        while(true){if(s.Position>=end)throw new InvalidDataException();if(input.ReadByte()==0)break;}
                    }
                }else if(type==2||type==3||type==4||type==6||type==7||type==10){
                    int n=type==7||type==10?8:4;
                    if(s.Position+n>end)throw new InvalidDataException();
                    if(type==2&&check)value=input.ReadUInt32().ToString(System.Globalization.CultureInfo.InvariantCulture);
                    else s.Position+=n;
                }else throw new InvalidDataException();
                if(branch==1&&name=="appid"){
                    if(matched||value!=app.ToString(System.Globalization.CultureInfo.InvariantCulture))duplicate=true;
                    matched=true;
                }
                if(branch!=3||value!="1")continue;
                switch(name){
                    case "category_39":mode=3;break;
                    case "category_1":case "category_9":case "category_27":
                    case "category_36":case "category_37":case "category_38":
                    case "category_47":case "category_48":case "category_49":mode=Math.Max(mode,2);break;
                }
            }
            throw new InvalidDataException("Missing block terminator");
        }
    }
    internal static Dictionary<string,int> ReadSmartTags(Stream input,HashSet<uint> selected){
        var result=new Dictionary<string,int>();
        if(input.Length<16||input.Length>(512L<<20))return result;
        var time=Stopwatch.StartNew();
        using(var r=new BinaryReader(input,Encoding.UTF8,true)){
            uint version=r.ReadUInt32();r.ReadUInt32();
            if(version<0x07564427||version>0x07564429)return result;
            long end=input.Length;
            string[] table=null;
            if(version==0x07564429){
                end=r.ReadInt64();
                if(end<20||end>input.Length-4||input.Length-end>(16<<20))throw new InvalidDataException();
                input.Position=end;
                int count=r.ReadInt32();if(count<=0||count>250000)throw new InvalidDataException();
                table=new string[count];
                for(int i=0;i<count;i++)table[i]=SmartName(r,input.Length,1024);
                input.Position=16;
            }
            var seen=new HashSet<uint>();
            int header=version==0x07564427?40:60;
            for(int i=0;i<150000&&input.Position+4<=end;i++){
                if(time.ElapsedMilliseconds>5000)throw new InvalidDataException("Metadata timeout");
                uint id=r.ReadUInt32();
                if(id==0)return result;
                if(input.Position+4>end)throw new InvalidDataException();
                uint size=r.ReadUInt32();long stop=input.Position+size;
                if(size<header||stop>end)throw new InvalidDataException();
                if(selected.Contains(id)&&size<=(2<<20)){
                    string key="steam_"+id.ToString(System.Globalization.CultureInfo.InvariantCulture);
                    if(!seen.Add(id))result.Remove(key);
                    else try{
                        input.Position+=header;
                        int tag=new SmartEntry(r,table,stop,id).Read();
                        if(tag!=0)result[key]=tag;
                    }catch(InvalidDataException){ /* Unsupported data for this game only. */ }
                }
                input.Position=stop;
            }
            throw new InvalidDataException("Incomplete index");
        }
    }
}
