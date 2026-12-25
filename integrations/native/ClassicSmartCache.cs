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
            var dir=NativeStores160.SteamRoot();
            if(String.IsNullOrEmpty(dir))return empty;
            var shards=Path.Combine(dir,@"appcache\appinfo");
            if(NativeLibrary159.LocalFolder(shards))return ReadSmartShards(shards,appIds);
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
    // v42 layout reference: https://github.com/xPaw/SteamAppInfo#appinfovdf
    // Steam distributes app metadata using the low byte of MurmurHash3 fmix32.
    // Only open shards for known library IDs. A cache hit never adds a game.
    internal static int SmartShard(uint id){
        unchecked{
            id=(id^(id>>16))*0x85ebca6bU;
            id=(id^(id>>13))*0xc2b2ae35U;
            return (int)((id^(id>>16))&255);
        }
    }
    internal static Dictionary<string,int> ReadSmartShards(string folder,HashSet<uint> apps,Dictionary<uint,string> titles=null){
        var tags=new Dictionary<string,int>();
        var watch=Stopwatch.StartNew();
        long budget=256L<<20;
        foreach(int number in apps.Select(SmartShard).Distinct().OrderBy(i=>i)){
            if(watch.ElapsedMilliseconds>5000)break;
            string path=Path.Combine(folder,"appinfo_"+number.ToString("x2")+".vdf");
            if(!NativeLibrary159.LocalFile(path,64L<<20))continue;
            try{
                var stamp=File.GetLastWriteTimeUtc(path);
                using(var input=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete,32768)){
                    long length=input.Length;
                    budget-=length;
                    if(budget<0)break;
                    var names=titles==null?null:new Dictionary<uint,string>();
                    var rows=ReadSmartShard(input,apps,number,watch,names);
                    if(length!=input.Length||stamp!=File.GetLastWriteTimeUtc(path))continue;
                    foreach(var row in rows)tags.Add(row.Key,row.Value);
                    if(names!=null)foreach(var row in names)titles.Add(row.Key,row.Value);
                }
            }catch(IOException){}catch(UnauthorizedAccessException){}catch(InvalidDataException){}
        }
        return tags;
    }
    internal static Dictionary<string,int> ReadSmartShard(Stream input,HashSet<uint> selected,int number,Stopwatch watch,Dictionary<uint,string> titles=null){
        var result=new Dictionary<string,int>();
        if(input.Length<44||input.Length>(64L<<20)||number<0||number>255)return result;
        using(var r=new BinaryReader(input,Encoding.UTF8,true)){
            if(r.ReadUInt32()!=0x0756442A||r.ReadUInt32()!=1||r.ReadUInt32()!=number||r.ReadUInt32()!=256)return result;
            uint apps=r.ReadUInt32(),indexSize=r.ReadUInt32(),keys=r.ReadUInt32(),keySize=r.ReadUInt32(),bytes=r.ReadUInt32();
            long names=44L+indexSize,data=names+keySize;
            if(apps==0||apps>40000||indexSize<apps*80||keys==0||keys>250000||keySize>16<<20||
               keySize<keys||data+bytes!=input.Length)return result;
            var entries=new List<Tuple<uint,long,long,uint>>();
            var seen=new HashSet<uint>();
            input.Position=44;
            for(int i=0;i<apps;i++){
                if(input.Position+16>names)throw new InvalidDataException();
                uint id=r.ReadUInt32(),offset=r.ReadUInt32(),length=r.ReadUInt32(),summary=r.ReadUInt32();
                long stop=input.Position+summary;
                if(summary<64||stop>names||data+offset+length>input.Length||id==0||
                    SmartShard(id)!=number||!seen.Add(id))throw new InvalidDataException();
                if(selected.Contains(id)&&length>20&&length<=2<<20){
                    // Seek over all private fields, inspect only release type and public VDF.
                    input.Position+=16;
                    bool released=r.ReadByte()==0;
                    input.Position+=20;
                    uint kind=r.ReadUInt32();
                    if(released&&(kind==1||titles!=null&&(kind==8||kind==65536)))
                        entries.Add(Tuple.Create(id,data+offset+20,data+offset+length,kind));
                }
                input.Position=stop;
            }
            if(input.Position!=names||entries.Count==0)return result;
            var table=new string[keys];
            for(int i=0;i<keys;i++)table[i]=SmartName(r,data,1024);
            if(input.Position!=data)throw new InvalidDataException();
            foreach(var e in entries){
                if(watch.ElapsedMilliseconds>5000)throw new InvalidDataException();
                input.Position=e.Item2;
                try{
                    var record=new SmartEntry(r,table,e.Item3,e.Item1);
                    int tag=record.Read(titles,e.Item4);
                    if(tag>0)result.Add("steam_"+e.Item1.ToString(System.Globalization.CultureInfo.InvariantCulture),tag);
                }catch(InvalidDataException){}
            }
        }
        return result;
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
        static readonly UTF8Encoding StrictUtf8=new UTF8Encoding(false,true);
        string Text(){
            var buffer=new byte[1024];
            for(int i=0;i<buffer.Length&&input.BaseStream.Position<end;i++){
                var value=input.ReadByte();
                if(value==0){
                    try{return StrictUtf8.GetString(buffer,0,i);}
                    catch(DecoderFallbackException){throw new InvalidDataException();}
                }
                buffer[i]=value;
            }
            throw new InvalidDataException();
        }
        Dictionary<string,string> metadata;
        // Three independent signals. Never use a recommended title as proof
        // of ownership or copy launch commands out of the Steam app descriptor.
        bool windowsBinary;
        static bool Kind178(uint code,string type,uint app,Dictionary<string,string> fields){
            if(code==1)return String.Equals(type,"game",StringComparison.OrdinalIgnoreCase)&&
                !fields.ContainsKey("parent")&&!fields.ContainsKey("parent_appid");
            string parent;
            if(code!=8&&code!=65536||!String.Equals(type,code==8?"Demo":"Beta",StringComparison.OrdinalIgnoreCase))return false;
            if(!fields.TryGetValue("parent",out parent)&&!fields.TryGetValue("parent_appid",out parent))return false;
            return SteamId(parent)&&parent!=app.ToString(System.Globalization.CultureInfo.InvariantCulture)&&
                (!fields.ContainsKey("parent_appid")||fields["parent_appid"]==parent);
        }
        public int Read(Dictionary<uint,string> titles=null,uint releaseKind=1){
            if(titles!=null)metadata=new Dictionary<string,string>();
            if(input.BaseStream.Position>=end||input.ReadByte()!=0||Key()!="appinfo")return 0;
            Block(0,1);
            if(!matched||duplicate)return 0;
            if(metadata!=null){
                string name,kind,os;
                if(metadata.TryGetValue("name",out name)&&!String.IsNullOrWhiteSpace(name)&&
                   metadata.TryGetValue("type",out kind)&&Kind178(releaseKind,kind,app,metadata)&&
                   (metadata.TryGetValue("oslist",out os)&&!String.IsNullOrWhiteSpace(os)?
                       os.Split(',').Contains("windows"):windowsBinary))
                    titles[app]=name;
            }
            return mode;
        }
        void Block(int depth,int branch){
            if(depth>30)throw new InvalidDataException();
            var s=input.BaseStream;
            while(s.Position<end){
                int type=input.ReadByte();if(type==8)return;
                string name=Key();
                if(type==0){
                    int child=branch==1&&name=="common"?2:branch==2&&name=="category"?3:
                        branch==1&&name=="config"?4:branch==4&&name=="launch"?5:
                        branch==5&&name.Length>0&&name.Length<5&&name.All(c=>c>='0'&&c<='9')?6:0;
                    Block(depth+1,child);
                    continue;
                }
                bool detail=metadata!=null&&branch==2&&(name=="type"||name=="name"||name=="oslist"||name=="parent"||name=="parent_appid");
                bool check=branch==1&&name=="appid"||branch==3;
                string value="";
                if(type==1){
                    if(metadata!=null&&branch==6&&name=="executable"){
                        // Only a format hint for legacy records with no OS list.
                        var exe=Text();
                        if(exe.Length>4&&exe.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)&&
                           exe.IndexOfAny(new[]{':','?','"','*','|'})<0&&!exe.Any(Char.IsControl))windowsBinary=true;
                    }else if(detail)value=Text();
                    else if(check)value=SmartName(input,end,2048);
                    else{
                        // Descriptions can be long. Skip without decoding.
                        while(true){if(s.Position>=end)throw new InvalidDataException();if(input.ReadByte()==0)break;}
                    }
                }else if(type==2||type==3||type==4||type==6||type==7||type==10){
                    int n=type==7||type==10?8:4;
                    if(s.Position+n>end)throw new InvalidDataException();
                    if(type==2&&(check||detail&&(name=="parent"||name=="parent_appid")))value=input.ReadUInt32().ToString(System.Globalization.CultureInfo.InvariantCulture);
                    else s.Position+=n;
                }else throw new InvalidDataException();
                if(detail){
                    if(metadata.ContainsKey(name))duplicate=true;
                    else metadata.Add(name,value);
                }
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
