using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Newtonsoft.Json;
using Playnite.SDK.Models;

public sealed partial class LumaCollections {
    // The mobile shelf is an account snapshot. Never modify it to switch players.
    // Only IDs, local counters and presentation choices belong to this separate file.
    internal sealed class Session120 {
        public long seconds;
        public int plays;
        public string last="";
    }
    internal sealed class Player120 {
        public int avatar;
        public bool favoritesFirst,localOnly;
        public string shelf160="01234567";
        public int hidden160;
        // Newtonsoft retains this default for pre-1.23 profiles without the field.
        // An existing saved false is the player's choice, even after an upgrade.
        public bool start160=true,summary160,oled160,lean160,large160;
        public bool taps160,quietIntro160;
        public HashSet<string> favorites=new HashSet<string>();
        public HashSet<string> finished145=new HashSet<string>(),pending145=new HashSet<string>();
        internal bool HasMarks145(){
            return finished145.Count>0||pending145.Count>0;
        }
        internal bool ValidMarks145(){
            if(finished145==null||pending145==null||finished145.Overlaps(pending145))return false;
            Guid id;
            return finished145.Concat(pending145).All(k=>Guid.TryParseExact(k,"D",out id)&&id!=Guid.Empty);
        }
        public Dictionary<string,Session120> sessions=new Dictionary<string,Session120>();
    }
    internal sealed class Roster120 {
        public int version=1,active;
        public List<Player120> players=new List<Player120>{new Player120()};
        [JsonIgnore] internal Player120 Current{get{return players[active];}}
        [JsonIgnore] readonly Dictionary<string,int> inPlay=new Dictionary<string,int>();
        internal bool Valid(){
            return version==1&&players!=null&&players.Count>0&&players.Count<=8&&active>=0&&active<players.Count&&
                players.All(p=>p!=null&&p.avatar>=0&&p.avatar<8&&p.favorites!=null&&p.sessions!=null&&
                    p.ValidMarks145()&&p.sessions.Values.All(r=>r!=null&&r.seconds>=0&&r.plays>=0));
        }
        internal bool Switch(int index){
            if(index<0||index>players.Count||index>=8)return false;
            if(index==players.Count)players.Add(new Player120{avatar=index});
            active=index;return true;
        }
        internal bool Start(string id,Game70 original,DateTime time){
            if(inPlay.ContainsKey(id))return false;
            inPlay[id]=active;
            // Playnite's database accumulates time across accounts. Fork the original
            // counters at the first local session so a guest never adds time to P1.
            if(!players[0].sessions.ContainsKey(id)){
                players[0].sessions[id]=original==null?new Session120():
                    new Session120{plays=original.plays,seconds=original.seconds,last=original.last};
            }
            Session120 s;
            if(!Current.sessions.TryGetValue(id,out s))Current.sessions[id]=s=new Session120();
            s.last=When70(time);
            if(s.plays<Int32.MaxValue)s.plays++;
            return true;
        }
        internal bool Stop(string id,ulong elapsed){
            int index;
            if(!inPlay.TryGetValue(id,out index))return false;
            inPlay.Remove(id);
            var s=players[index].sessions[id];
            s.seconds+=(long)Math.Min((ulong)(Int64.MaxValue-s.seconds),elapsed);
            return true;
        }
        internal List<Game70> Project(List<Game70> source){
            var p=Current;
            if(active==0&&p.sessions.Count==0&&!p.HasMarks145())return source;
            var rows=new List<Game70>(source.Count);
            foreach(var original in source){
                if(String.IsNullOrEmpty(original.id))continue;
                Session120 s;p.sessions.TryGetValue(original.id,out s);
                var state=active==0?original.state145:Progress145.Auto;
                if(p.finished145.Contains(original.id))state=Progress145.Finished;
                if(p.pending145.Contains(original.id))state=Progress145.Pending;
                if(active==0&&s==null&&state==original.state145){rows.Add(original);continue;}
                var row=original.Copy120();
                row.state145=state;
                if(active==0&&s==null){rows.Add(row);continue;}
                if(active!=0)row.favorite=p.favorites.Contains(row.id);
                row.seconds=s==null?0:s.seconds;row.plays=s==null?0:s.plays;row.last=s==null?"":s.last;
                rows.Add(row);
            }
            return rows;
        }
        internal static List<Game70> Continue(List<Game70> rows,Player120 player){
            return rows.Where(r=>r.installed&&!r.downloading&&(!player.localOnly||!r.remote110)&&
                (String.IsNullOrEmpty(r.emulation)||r.emulatorReady)&&!String.IsNullOrEmpty(r.last))
                .OrderByDescending(r=>player.favoritesFirst&&r.favorite).ThenByDescending(r=>r.last,StringComparer.Ordinal)
                .ThenBy(r=>r.name).Take(12).ToList();
        }
    }
    Roster120 roster120;
    volatile bool readOnly120,saveError120;
    string path120;
    Task write120;
    void StartPlayers120(){
        path120=Path.Combine(libraryDir70,"players120.json");
        roster120=new Roster120();
        try{
            if(!File.Exists(path120))return;
            var file=new FileInfo(path120);
            if((file.Attributes&FileAttributes.ReparsePoint)!=0||file.Length>16777216)throw new InvalidDataException();
            var data=JsonConvert.DeserializeObject<Roster120>(File.ReadAllText(path120),new JsonSerializerSettings{
                MaxDepth=12,TypeNameHandling=TypeNameHandling.None,ObjectCreationHandling=ObjectCreationHandling.Replace});
            if(data==null||!data.Valid())throw new InvalidDataException();
            foreach(var p in data.players)Home160.Repair(p);
            roster120=data;
        }catch(Exception ex){
            readOnly120=true;
            if(logger!=null)logger.Warn("Luma · perfiles en modo lectura "+ex.GetType().Name);
        }
    }
    // Serialize a stable snapshot while holding the roster lock. Only the writer
    // touches disk and it never overwrites a damaged file or follows a file link.
    void SavePlayers120(){
        if(readOnly120||String.IsNullOrEmpty(path120))return;
        string json=JsonConvert.SerializeObject(roster120);
        var before=write120;
        write120=Task.Run(delegate{
            if(before!=null)before.Wait();
            var temp=path120+"."+Guid.NewGuid().ToString("N")+".tmp";
            try{
                Directory.CreateDirectory(libraryDir70);
                if((File.GetAttributes(libraryDir70)&FileAttributes.ReparsePoint)!=0||Encoding.UTF8.GetByteCount(json)>16777216)
                    throw new InvalidDataException();
                File.WriteAllText(temp,json,new UTF8Encoding(false));
                if(File.Exists(path120)){
                    if((File.GetAttributes(path120)&FileAttributes.ReparsePoint)!=0)throw new InvalidDataException();
                    File.Replace(temp,path120,null);
                }else File.Move(temp,path120);
                saveError120=false;
            }catch(Exception ex){
                saveError120=true;
                if(logger!=null)logger.Warn("Luma · guardado de perfiles "+ex.GetType().Name);
            }finally{try{if(File.Exists(temp))File.Delete(temp);}catch{}}
        });
    }
    void FlushPlayers120(){
        var task=write120;
        if(task!=null)try{task.Wait(1500);}catch(AggregateException){}
    }
    void PlayPlayer120(Game g){
        var data=roster120;
        if(data==null||readOnly120||g==null||g.Hidden||g.Id==Guid.Empty)return;
        var shelf=shelf70;
        var id=g.Id.ToString("D");
        lock(data){
            // A single principal account still uses the native Playnite history.
            if(data.players.Count<2)return;
            var before=shelf==null?null:shelf.games.FirstOrDefault(r=>r.id==id);
            if(before==null)before=new Game70{plays=(int)Math.Min((ulong)Int32.MaxValue,(ulong)g.PlayCount),
                seconds=(long)Math.Min((ulong)Int64.MaxValue,g.Playtime),last=g.LastActivity.HasValue?When70(g.LastActivity.Value):""};
            if(data.Start(id,before,DateTime.UtcNow))SavePlayers120();
        }
    }
    void StopPlayer120(Game game,ulong seconds){
        var data=roster120;
        if(data==null||game==null||readOnly120)return;
        lock(data){if(data.Stop(game.Id.ToString("D"),seconds))SavePlayers120();}
    }
    List<Game70> Rows120(List<Game70> source){
        var data=roster120;
        if(data==null)return source;
        lock(data)return data.Project(source);
    }
    bool? PersonalHeart120(Game g){
        var data=roster120;
        if(data==null||g==null||data.active==0)return null;
        lock(data)return data.Current.favorites.Contains(g.Id.ToString("D"));
    }
    bool TogglePersonal120(Game g){
        var data=roster120;
        if(data==null||data.active==0)return false;
        lock(data){
            var id=g.Id.ToString("D");var hearts=data.Current.favorites;
            if(!hearts.Remove(id))hearts.Add(id);
            SavePlayers120();
        }
        if(gallery131!=null)gallery131.RefreshHearts120();
        return true;
    }

    internal sealed partial class GameCenter {
        enum Panel120 {None,Resume,Profiles,Avatar,Smart}
        Panel120 panel120;
        readonly List<Game70> continue120=new List<Game70>();
        static readonly string[] Worlds120={"Aurora","Marte","Saturno","Orión","Neptuno","Eclipse","Venus","Luna"};
        static readonly string[] Tint120={"#6DF6D8","#FF9788","#FFCA70","#C8A4FF","#79C7FF","#FF92C8","#BDEA88","#D9DEFE"};
        static readonly string[] Symbol120={"\uE753","\uE706","\uE909","\uE734","\uE774","\uE91F","\uE945","\uE708"};
        Roster120 Team120{get{return owner.roster120??(owner.roster120=new Roster120());}}
        static string Name120(int index,int avatar){return "J"+(index+1)+"   ·   "+Worlds120[avatar];}
        string PlayerName120{get{return Name120(Team120.active,Team120.Current.avatar);}}
        bool Resume120{get{return tab==10&&panel120==Panel120.Resume;}}
        void ResetPlayers120(){
            if(panel120!=Panel120.None){++posterTicket90;loadedPoster90=null;}
            panel120=Panel120.None;continue120.Clear();
        }
        bool BackPlayers120(){
            if(tab!=10||panel120==Panel120.None)return false;
            if(panel120==Panel120.Avatar){Profiles120(Team120.players.Count+(Team120.players.Count<8?1:0));return true;}
            var from=panel120;
            Load(10);Select(from==Panel120.Smart?smartAnchor145:playerLinksStart145+(from==Panel120.Profiles?1:0));return true;
        }
        void FavoriteView120(){
            selected90=null;libraryPage90=libraryIndex90=0;libraryFilter90=2;Load(14);
        }
        void PlayerLinks120(List<Game70> rows){
            ReturnItem145();
            playerLinksStart145=actions.Count;
            var p=Team120.Current;
            var playable=Roster120.Continue(rows,p);
            Item("\uE768","Continuar jugando",playable.Count>0?playable[0].name:"Consulta tus últimas partidas disponibles.",PlayerName120,()=>ResumePage120(),Mint);
            Item("\uE77B","Perfiles de jugador","Elige quién juega, tu avatar y tus preferencias.",PlayerName120,()=>Profiles120(Team120.active),Tint120[p.avatar]);
            Item("\uEB51","Mis favoritos",Team120.active==0?"Se sincronizan con Playnite.":"Solo aparecen en tu colección de Luma.",
                Number70(rows.Count(r=>r.favorite),"juego","juegos"),FavoriteView120,Gold);
            SmartLink145();
        }
        string SaveHint120(string text){
            if(owner.readOnly120)return "Archivo de perfiles ilegible. Se conserva el original sin cambios.";
            if(owner.saveError120)return "No se pudo guardar. Revisa el espacio y los permisos de Luma.";
            return text;
        }
        void ResumePage120(int focus=0){
            ResetPlayers120();panel120=Panel120.Resume;
            pageTitle.Text="Continuar jugando";
            var p=Team120.Current;
            continue120.AddRange(Roster120.Continue(owner.Rows120(displayed70.games),p));
            ClearList(PlayerName120,p.favoritesFirst?"Favoritos primero":"Más recientes");
            if(continue120.Count==0){
                Info("CONTINUAR JUGANDO","Tu próxima partida","Aquí aparecerán los juegos que abras con este perfil cuando estén listos para jugar.","\uE768");
                Item("\uE8F1","Explorar la colección","Busca tu próximo juego entre los instalados.","Explorar",()=>{libraryFilter90=libraryPage90=0;selected90=null;Load(14);},Mint);
                Item("\uE77B","Cambiar de jugador","Ver otros perfiles de esta PC.","Perfiles",()=>Profiles120(Team120.active),Blue);
            }
            foreach(var row in continue120){
                if(ReturnItem145(row))continue;
                DateTime last;
                var date=DateTime.TryParse(row.last,CultureInfo.InvariantCulture,DateTimeStyles.RoundtripKind,out last)?
                    last.ToLocalTime().ToString("dd MMM  ·  HH:mm",CultureInfo.GetCultureInfo("es")):"Fecha pendiente";
                Item(row.favorite?"\uEB51":"\uE768",row.name,date+"    ·    "+PlayTime70(row.seconds),
                    row.remote110?"Transmitir":row.total>0&&row.unlocked>=0?Progress70(row):"Jugar",()=>Play90(row),row.favorite?Gold:Mint);
            }
            Hint62=SaveHint120(acceptKey+"    Abrir juego     ·     Logros de la cuenta. La partida se elige dentro del juego.");
            Select(focus);Animate(stage);
        }
        void PreviewPlayer120(){
            if(panel120==Panel120.Smart){SmartPreview145();return;}
            if(Resume120&&cursor<continue120.Count){
                var row=continue120[cursor];
                if(row.id!=loadedPoster90){ArtCard90(row);Animate(feature);}
            }
            if(panel120==Panel120.Avatar&&cursor<Worlds120.Length)Planet120(Team120.active,cursor,true);
            else if(panel120==Panel120.Profiles){
                int index=cursor<Team120.players.Count?cursor:Team120.active;
                Planet120(index,Team120.players[index].avatar,false);
            }
        }
        // A small orbital illustration is drawn in device-independent units.
        // Each avatar has a different orbit, silhouette and colour.
        void Planet120(int index,int avatar,bool picking){
            var tint=Tint120[avatar];
            feature.Children.Clear();
            feature.Children.Add(T(picking?"VISTA PREVIA":index==Team120.active?"JUGADOR ACTIVO":"PERFIL LOCAL",24,tint,true));
            var field=new Canvas{Width=294,Height=144,HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,11,0,6)};
            var sky=new Grid{Width=288,Height=144};
            sky.Children.Add(new System.Windows.Shapes.Ellipse{Width=266,Height=144,Fill=new RadialGradientBrush((Color)ColorConverter.ConvertFromString("#41"+tint.Substring(1)),Colors.Transparent)});
            var orbit=new System.Windows.Shapes.Ellipse{Width=232,Height=52+avatar*3,Stroke=B(tint),StrokeThickness=2,Opacity=.75,
                RenderTransformOrigin=new Point(.5,.5),RenderTransform=new RotateTransform(-21+5*avatar)};
            sky.Children.Add(orbit);
            var planet=Box(Icon(Symbol120[avatar],45,White),Blend(tint,"#101B39",63+avatar*17),58,0,0);
            planet.Height=planet.Width=111;
            planet.Child.SetValue(FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Center);
            planet.Child.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);
            sky.Children.Add(planet);field.Children.Add(sky);
            var moon=Box(null,B(tint),10,0,0);moon.Height=moon.Width=14;
            Canvas.SetTop(moon,24+7*avatar);Canvas.SetLeft(moon,228);field.Children.Add(moon);
            feature.Children.Add(field);
            feature.Children.Add(T(Name120(index,avatar),40,White,true));
            Note(index==0?"Favoritos de Playnite e historial del perfil principal.":"Favoritos y tiempo de juego propios en Luma.");
            Note("Las partidas guardadas y los logros siguen vinculados al juego y a su cuenta.");
        }
        void ChangePlayer120(Action<Roster120> change,int focus){
            var team=Team120;
            if(owner.readOnly120){Hint62=SaveHint120("");return;}
            lock(team){change(team);owner.SavePlayers120();}
            owner.Display160();
            if(owner.gallery131!=null)owner.gallery131.RefreshHearts120();
            Profiles120(focus<0?team.active:focus);
        }
        void Profiles120(int focus){
            ResetPlayers120();panel120=Panel120.Profiles;
            var team=Team120;
            pageTitle.Text="Perfiles de jugador";
            ClearList("¿Quién juega?",team.players.Count+" / 8");
            for(int i=0;i<team.players.Count;i++){
                int index=i;var p=team.players[index];
                Item(Symbol120[p.avatar],Name120(index,p.avatar),index==0?"Principal   ·   Playnite":"Perfil local de esta PC",
                    index==team.active?"En uso":"Elegir",()=>ChangePlayer120(t=>t.Switch(index),index),Tint120[p.avatar]);
            }
            if(team.players.Count<8)
                Item("\uE710","Añadir jugador","Crea un perfil local y empieza a usarlo.","Crear",()=>ChangePlayer120(t=>t.Switch(t.players.Count),-1),Mint);
            Item("\uE77B","Cambiar avatar",PlayerName120,"Elegir",Avatars120,Blue);
            int position=actions.Count;
            Item("\uEB51","Priorizar favoritos","En Continuar jugando, muestra primero tus favoritos.",team.Current.favoritesFirst?"Sí":"No",
                ()=>ChangePlayer120(t=>t.Current.favoritesFirst=!t.Current.favoritesFirst,position),Gold);
            Item("\uE7F4","Solo en este equipo","Oculta las transmisiones en Continuar jugando.",team.Current.localOnly?"Sí":"No",
                ()=>ChangePlayer120(t=>t.Current.localOnly=!t.Current.localOnly,position+1),Mint);
            Hint62=SaveHint120(cancelKey+"    Volver a tu actividad     ·     Luma recuerda el último perfil activo.");
            Select(focus);Animate(stage);
        }
        void Avatars120(){
            panel120=Panel120.Avatar;
            int current=Team120.Current.avatar;
            ClearList("Elige tu avatar",PlayerName120);
            for(int i=0;i<Worlds120.Length;i++){
                int avatar=i;
                Item(Symbol120[i],Worlds120[i],"",current==i?"Actual":"Usar",
                    ()=>ChangePlayer120(t=>t.Current.avatar=avatar,-1),Tint120[i]);
            }
            Hint62=acceptKey+"    Guardar avatar     ·     "+cancelKey+"    Cancelar";
            Select(current);Animate(stage);
        }
        void FavoriteAction120(Game70 row){
            Item("\uEB51",row.favorite?"Quitar de mis favoritos":"Añadir a mis favoritos",Team120.active==0?"También en Playnite.":"Solo para "+PlayerName120+".",
                row.favorite?"Quitar":"Añadir",()=>{
                    int at=cursor;
                    var target=Find90(row);if(target==null)return;
                    owner.ToggleFavorite118(target);
                    // Native database events update the shelf asynchronously.
                    var current=row.Copy120();current.favorite=owner.PersonalHeart120(target)??target.Favorite;
                    GamePage90(current);Select(at);
                },Gold);
        }
    }
}
