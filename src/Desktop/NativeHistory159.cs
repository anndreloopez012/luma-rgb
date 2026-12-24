using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Globalization;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Title159=NativeLibrary159.Entry;

// An opt-in, local snapshot. Entries never gain launch rights, paths, commands
// or account data from the previous catalog. Matches must be one-to-one.
partial class Luz {
    internal sealed class History159 {
        public long seconds;
        public int wins,total;
        internal string Caption(){
            var pieces=new List<string>();
            if(seconds>0)pieces.Add(seconds<3600?Math.Max(1,seconds/60)+" min":(seconds/3600)+" h "+(seconds%3600/60)+" min");
            if(total>0)pieces.Add(wins+" / "+total+" logros");
            return String.Join("    ·    ",pieces);
        }
    }
    internal sealed class Import159 {
        internal readonly List<string> stars=new List<string>(),recent=new List<string>();
        internal readonly Dictionary<string,History159> stats=new Dictionary<string,History159>();
        internal readonly Dictionary<string,string> playedDate=new Dictionary<string,string>();
        internal int catalogCount;
        internal bool Any{get{return catalogCount>0||stars.Count+recent.Count+stats.Count>0;}}
        static string Match(string source,string id,string store){
            if(source=="Steam"||source=="Epic"||source=="GOG")
                return NativeLibrary159.SafeProduct(store)?source+"|"+store:"";
            Guid g;
            if(source=="Local"||source=="Xbox"||!Guid.TryParseExact(id,"D",out g)||g==Guid.Empty)return "";
            return source+"|"+g.ToString("D");
        }
        internal static Import159 From(Title159[] list,IEnumerable<ConsoleLibrary80.Entry> old){
            var map=list.GroupBy(t=>Match(t.source,t.guid,t.token)).Where(g=>g.Key!=""&&g.Count()==1)
                .ToDictionary(g=>g.Key,g=>g.First().id);
            var dates=new Dictionary<string,DateTime>();
            var result=new Import159();
            foreach(var batch in old.Where(x=>x.installed).GroupBy(x=>Match(x.source,x.id,x.storeId))){
                string id;
                if(batch.Count()!=1||!map.TryGetValue(batch.Key,out id))continue;
                var x=batch.Single();
                if(x.favorite)result.stars.Add(id);
                DateTime utc;
                if(DateTime.TryParseExact(x.last,"o",CultureInfo.InvariantCulture,DateTimeStyles.RoundtripKind,out utc)&&
                    utc.Kind==DateTimeKind.Utc&&utc.Year>=1970&&utc<DateTime.UtcNow.AddDays(1))dates[id]=utc;
                var info=new History159();
                if(x.seconds>0&&x.seconds<3155760000L)info.seconds=x.seconds;
                if(x.total>0&&x.unlocked>=0&&x.unlocked<=x.total){info.wins=x.unlocked;info.total=x.total;}
                if(info.seconds>0||info.total>0)result.stats[id]=info;
            }
            foreach(var pair in dates)result.playedDate[pair.Key]=pair.Value.ToString("o");
            result.recent.AddRange(dates.OrderByDescending(d=>d.Value).Take(256).Select(d=>d.Key));
            return result;
        }
        internal NativeOrder159 CopyTo(NativeOrder159 original){
            return new NativeOrder159{
                last160=original.last160.Concat(playedDate).GroupBy(x=>x.Key).ToDictionary(g=>g.Key,g=>g.First().Value),
                migrated=true,catalog160=true,played160=new Dictionary<string,long>(original.played160),
                recent=original.recent.Concat(recent).Distinct().Take(256).ToList(),
                favorites=original.favorites.Concat(stars).Distinct().ToList(),
                history=original.history.Concat(stats).GroupBy(x=>x.Key).ToDictionary(g=>g.Key,g=>g.First().Value)
            };
        }
    }

    sealed partial class NativeView159 {
        bool offerImport159;
        Import159 migration159;
        async void ReadImport159(){
            if(busy||!offerImport159||preview||member160!=0||invalidPrefs)return;
            busy=true;Invalidate();
            var local=app.nativeList159;
            try{
                var plan=await Task.Run(()=>{
                    var old=order.migrated?new Import159():Import159.From(local,ConsoleLibrary80.Read().items.Values);
                    old.catalogCount=NativeStores160.ImportCount(local);return old;
                });
                if(IsDisposed)return;
                if(plan.Any){migration159=plan;alert="";gesture.Reset();}
                else Say("No hay historial que coincida con tus juegos instalados.");
            }catch{if(!IsDisposed)Say("No se pudo leer el historial local.");}
            finally{if(!IsDisposed){busy=false;Invalidate();}}
        }
        async void EndImport159(bool apply){
            var plan=migration159;
            migration159=null;gesture.Reset();
            if(apply&&plan!=null){
                try{
                    if(!preview&&plan.catalogCount>0){
                        storeRevision160++;deferred160=null;expanding160=false;busy=true;Invalidate();
                        var local=app.nativeList159;
                        var remote=await Task.Run(()=>NativeStores160.Read(local,true));
                        if(IsDisposed)return;
                        busy=false;
                        if(remote.Length==0){Say("No se pudo guardar el catálogo. Vuelve a intentarlo.");return;}
                        Combine160(local,remote);AnnounceShelf160();
                    }
                    var next=plan.CopyTo(order);
                    string json=new JavaScriptSerializer().Serialize(next);
                    if(System.Text.Encoding.UTF8.GetByteCount(json)>900000)throw new InvalidDataException();
                    if(!preview)Smart115.Atomic(NativePrefs159,json);
                    order=next;AnnounceShelf160();offerImport159=false;hoverTop=-1;
                    if(group==1||group==2)Filter();
                    Say("Historial copiado. La biblioteca clásica se conserva.");
                }catch{busy=false;if(!IsDisposed)Say("No se pudo guardar la copia. Tu historial se conserva.");}
            }
            Invalidate();
        }
        void ImportBox159(Graphics g){
            hits.Clear();
            using(var b=new SolidBrush(Tone(night,215)))g.FillRectangle(b,0,0,1600,900);
            Box(g,new Rectangle(318,190,964,518),0x0f1f32,255,0x40627a,32);
            TextAt(g,"L U M A     /     BIBLIOTECA CLÁSICA",379,232,768,32,17,mint,true);
            TextAt(g,"Trae tu biblioteca a Luma",376,276,838,61,38,paper,true);
            int[] counts={migration159.stars.Count,migration159.recent.Count,migration159.stats.Count};
            for(int i=0;i<3;i++){
                int x=379+i*285;
                Box(g,new Rectangle(x,359,264,108),0x182f46,255,0x27495f,17);
                Graphic(g,new[]{0xeb52,0xe823,0xe9d2}[i],new Rectangle(x+9,365,65,95),i==0?0xff9cb2:i==1?mint:0xffcd82,28);
                TextAt(g,counts[i].ToString(),x+78,368,174,49,32,paper,true);
                TextAt(g,new[]{counts[0]==1?"Favorito":"Favoritos",counts[1]==1?"Reciente":"Recientes","Con estadísticas"}[i],x+78,416,174,33,18,soft);
            }
            TextAt(g,migration159.catalogCount>0?migration159.catalogCount+" fichas de tiendas para consultar sin Playnite. No se descargan juegos.":"Se conserva tu selección actual. Solo se añaden coincidencias verificadas.",379,490,849,37,22,paper);
            TextAt(g,"Las horas y los logros se copian una vez y quedan como historial.",379,530,849,37,21,soft);
            var back=new Rectangle(379,601,221,63);var add=new Rectangle(939,601,274,63);
            Box(g,back,0x1d334a,255,0x38546d,17);Box(g,add,mint,255,0,17);
            TextAt(g,"B    Volver",back,22,paper,true,true);
            TextAt(g,"A    Importar",add,22,night,true,true);
            hits[back]=()=>EndImport159(false);hits[add]=()=>EndImport159(true);
        }
    }
}
