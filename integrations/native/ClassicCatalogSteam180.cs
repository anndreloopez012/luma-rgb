#if LUMA_PARITY
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Globalization;
using System.Collections.Generic;

// Steam's packageinfo is a machine-wide description of packages, not a
// user's licenses. Never read licensecache or infer ownership. Only an
// explicit, per-game choice may enter the account's optional local list.
internal static partial class NativeStores160 {
    sealed class SteamPackages180 {
        readonly BinaryReader input;
        readonly HashSet<uint> products=new HashSet<uint>();
        readonly HashSet<uint> packages=new HashSet<uint>();
        int budget=350000;
        internal SteamPackages180(Stream stream){input=new BinaryReader(stream);}
        static void Need(bool condition){if(!condition)throw new InvalidDataException();}
        string Key(){
            var name=new StringBuilder();
            for(int i=0;i<=128;i++){
                byte ch=input.ReadByte();
                if(ch==0)return name.ToString();
                Need(ch>=32&&ch<127);name.Append((char)ch);
            }
            throw new InvalidDataException();
        }
        void SkipValue(byte kind){
            if(kind==1){
                for(int n=0;n<=8192;n++)if(input.ReadByte()==0)return;
            }else if(kind==2||kind==3||kind==7){
                input.BaseStream.Seek(kind==7?8:4,SeekOrigin.Current);return;
            }
            throw new InvalidDataException();
        }
        void SkipGroup(int depth){
            Need(depth<=12);
            while(true){
                byte kind=input.ReadByte();
                if(kind==8)return;
                Need(--budget>0);Key();
                if(kind==0)SkipGroup(depth+1);else SkipValue(kind);
            }
        }
        static string Number(uint id){return id.ToString(CultureInfo.InvariantCulture);}
        void Package(uint id){
            // Skip the entire opaque record header. Only the public descriptor
            // following the header is needed, including its repeated package ID.
            input.BaseStream.Seek(32,SeekOrigin.Current);
            Need(input.ReadByte()==0&&Key()==Number(id));
            var keys=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var apps=new HashSet<uint>();
            uint status=UInt32.MaxValue,license=0;
            bool identity=false,group=false;
            while(true){
                byte kind=input.ReadByte();
                if(kind==8)break;
                string k=Key();
                Need(--budget>0&&keys.Add(k));
                if(k=="packageid"){Need(kind==2&&input.ReadUInt32()==id);identity=true;}
                else if(k=="status"){Need(kind==2);status=input.ReadUInt32();}
                else if(k=="licensetype"){Need(kind==2);license=input.ReadUInt32();}
                else if(k=="appids"){
                    Need(kind==0);group=true;
                    while(true){
                        kind=input.ReadByte();
                        if(kind==8)break;
                        Need(--budget>0&&kind==2&&apps.Count<4096&&Key()==Number((uint)apps.Count));
                        uint app=input.ReadUInt32();
                        Need(app!=0&&apps.Add(app));
                    }
                }else if(kind==0)SkipGroup(1);else SkipValue(kind);
            }
            Need(identity&&group&&input.ReadByte()==8);
            // Ignore the universal package (0) and inactive descriptors.
            if(id!=0&&status==0&&license==1)products.UnionWith(apps);
            Need(products.Count<=20000);
        }
        internal string[] Read(){
            Need(input.BaseStream.Length<=(32<<20)&&input.ReadUInt32()==0x06565528&&input.ReadUInt32()==1);
            while(true){
                uint id=input.ReadUInt32();
                if(id==UInt32.MaxValue)break;
                Need(packages.Count<20000&&packages.Add(id));
                Package(id);
            }
            Need(input.BaseStream.Position==input.BaseStream.Length);
            return products.OrderBy(n=>n).Select(Number).Where(n=>KeyOf("Steam",n)!="").ToArray();
        }
    }
    static string[] SteamProducts180(){
        string root=SteamRoot();
        if(root=="")return new string[0];
        string file=Path.Combine(root,@"appcache\packageinfo.vdf");
        if(!NativeLibrary159.LocalFile(file,32<<20))return new string[0];
        DateTime stamp=File.GetLastWriteTimeUtc(file);
        using(var stream=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete,32768)){
            long size=stream.Length;
            var ids=new SteamPackages180(stream).Read();
            if(size!=stream.Length||stamp!=File.GetLastWriteTimeUtc(file))throw new IOException();
            return ids;
        }
    }
    internal sealed class SteamPicker180 {
        internal readonly Title[] candidates;
        internal readonly HashSet<string> picks=new HashSet<string>(StringComparer.Ordinal);
        internal bool staged;
        internal int at;
        readonly string source;
        internal SteamPicker180(Title[] rows,string store="Steam"){
            if(store!="Steam"&&store!="Xbox"||rows==null||rows.Length>Max176(store)||
               rows.Any(t=>t==null||t.source!=store||t.Key==""||store=="Xbox"&&!Match(t.token,"[A-Z0-9]{12}"))||
               rows.Select(t=>t.Key).Distinct().Count()!=rows.Length)throw new InvalidDataException();
            candidates=rows;source=store;
        }
        bool Valid(Review176 review){
            return review!=null&&review.picker180==this&&review.option==(source=="Steam"?1:2)&&review.previous!=null;
        }
        internal bool Toggle(Review176 review,Title item){
            if(!Valid(review)||staged||item==null||!candidates.Contains(item)||review.previous.Contains(item.token))return false;
            if(picks.Remove(item.token))return true;
            if(picks.Count+review.previous.Length>=Max176(source))return false;
            return picks.Add(item.token);
        }
        internal bool Stage(Review176 review){
            if(!Valid(review)||picks.Count==0||staged)return false;
            review.additions=candidates.Where(g=>picks.Contains(g.token)).ToArray();
            review.proposed=review.previous.Concat(review.additions.Select(g=>g.token)).ToArray();
            review.read=review.additions.Length;staged=true;
            return Ready(review);
        }
        internal bool Ready(Review176 review){
            return Valid(review)&&staged&&picks.Count!=0&&review.additions.Length==picks.Count&&
                review.additions.All(t=>t.source==source&&t.Key!=""&&(source!="Xbox"||Match(t.token,"[A-Z0-9]{12}")))&&
                review.proposed.Length<=Max176(source)&&review.proposed.Distinct().Count()==review.proposed.Length&&
                review.additions.SequenceEqual(candidates.Where(g=>picks.Contains(g.token)))&&
                review.proposed.SequenceEqual(review.previous.Concat(review.additions.Select(g=>g.token)));
        }
    }
    internal static Review176 BrowseSteam180(){
        string owner=Owner176("Steam");
        var old=Prior176("Steam",owner);
        var input=ReviewSteamProducts188();
        var installed=NativeLibrary159.StoreGames172();
        var existing=ReadCatalog160(installed,false,true,false,false)
            .Where(g=>g.source=="Steam").ToDictionary(g=>g.id,g=>new Title("Steam",g.token,g.name));
        var review=new Review176{option=1,owner=owner,previous=old};
        // A retained library only removes existing IDs from the results. It
        // cannot supply any of the candidate IDs, titles or launch targets.
        ReviewInput179(review,input,existing,WithXboxCodes(installed));
        if(Owner176("Steam")!=owner||review.additions.Length>Max176("Steam"))throw new InvalidDataException();
        return new Review176{option=1,owner=owner,previous=old,proposed=old,
            additions=new Title[0],picker180=new SteamPicker180(review.additions)};
    }
}
#endif
