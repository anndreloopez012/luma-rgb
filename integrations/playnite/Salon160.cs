using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using Playnite.SDK.Models;
using Shape=System.Windows.Shapes;

public sealed partial class LumaCollections {
    internal sealed partial class GameCenter {
        enum SalonPage160 { Browse, Layout, EnterGuest, LeaveGuest, Report, Catalog, Search }
        Grid salon160;
        Viewbox screen160;
        SalonPage160 scene160;
        List<Home160> rows160;
        int row160,index160,edit160,pads160=-1,paint160;
        int[] positions160=new int[8];
        bool direct160,inGuest160;
        internal bool InHome160{get{return salon160!=null;}}
        internal bool GuestScreen160{get{return salon160!=null&&inGuest160;}}
        int returnRow160=-1,backdrop160=-1,returnCursor160;
        int readStream160;
        string returnGame160;
        Grid canvas160;
        readonly System.Media.SoundPlayer[] taps160=new System.Media.SoundPlayer[2];
        double gain160;
        int soundTick160;
        void ApplyCanvas160(){
            if(canvas160==null)return;
            if(backdrop160<0)backdrop160=canvas160.Children.Count;
            canvas160.Background=Deep160?B("#000000"):Blend("#0F2034","#050A11",66);
            layer.Background=B(Deep160?"#000000":"#FE070E18");
            for(int i=0;i<backdrop160;i++)canvas160.Children[i].Visibility=Simple160||Deep160?Visibility.Collapsed:Visibility.Visible;
        }
        void ReleaseAudio160(){
            for(int i=0;i<taps160.Length;i++){
                var sound=taps160[i];taps160[i]=null;
                if(sound!=null)try{sound.Dispose();}catch{}
            }
        }
        void Sound160(string key){
            try{
                if(!Profile160.taps160||closed||owner.MusicMuted||owner.launchGame!=Guid.Empty)return;
                int now=Environment.TickCount;
                if(unchecked((uint)(now-soundTick160))<94)return;
                var w=Window.GetWindow(layer);
                if(w==null||!w.IsEnabled||!w.IsActive||!layer.IsKeyboardFocusWithin)return;
                var app=Type.GetType("Playnite.PlayniteApplication, Playnite").GetProperty("Current").GetValue(null,null);
                var mixer=MusicDeck.Property(MusicDeck.Property(app,"AppSettings"),"Fullscreen");
                double gain=ChimeLevel120(mixer,owner.MusicMuted,0);
                if(gain<=0)return;
                if(gain!=gain160){ReleaseAudio160();gain160=gain;}
                int index=key=="Enter"?1:0;
                if(taps160[index]==null)taps160[index]=new System.Media.SoundPlayer(
                    new System.IO.MemoryStream(Tap160(gain,index==1),false));
                soundTick160=now;taps160[index].Play();
            }catch{ReleaseAudio160();}
        }
        string message160="";
        Result160 recap160;
        readonly Dictionary<string,BitmapSource> posters160=new Dictionary<string,BitmapSource>(StringComparer.OrdinalIgnoreCase);
        readonly SemaphoreSlim reads160=new SemaphoreSlim(3);
        Player120 Profile160{get{return Team120.Current;}}
        bool Big160{get{return inGuest160||Profile160.large160;}}
        bool Simple160{get{return SystemParameters.HighContrast||Profile160.lean160;}}
        bool Deep160{get{return SystemParameters.HighContrast||Profile160.oled160;}}
        int Count160{get{return Big160?6:8;}}
        int CountPads160(){return owner.api==null?pads160:Home160.LiveSeats();}
        Game70 Active160{
            get{return rows160==null||rows160.Count==0?null:rows160[row160].games[index160];}
        }
        static T Place160<T>(Grid parent,T child,double x,double y,double width,double height) where T:FrameworkElement{
            child.HorizontalAlignment=HorizontalAlignment.Left;child.VerticalAlignment=VerticalAlignment.Top;
            child.Width=width;child.Height=height;child.Margin=new Thickness(x,y,0,0);
            parent.Children.Add(child);return child;
        }
        static TextBlock Caption160(Grid parent,string text,int size,string color,double x,double y,double w,double h,bool bold=true){
            var line=T(text,size,color,bold);
            line.VerticalAlignment=VerticalAlignment.Center;
            Place160(parent,new Grid{Children={line}},x,y,w,h);
            return line;
        }
        static void Fit160(Grid parent,string text,int size,string color,double x,double y,double w,double h){
            var line=T(text,size,color,true);
            line.TextTrimming=TextTrimming.None;
            // Preserve readable two-line names before shrinking a long edition title.
            line.Measure(new Size(Double.PositiveInfinity,Double.PositiveInfinity));
            if(line.DesiredSize.Width>w*1.65){
                line.TextWrapping=TextWrapping.Wrap;
                line.Width=Math.Max(w*1.8,line.DesiredSize.Width*.54);
            }
            var fit=new Viewbox{StretchDirection=StretchDirection.DownOnly,Stretch=Stretch.Uniform,Child=line,
                HorizontalAlignment=HorizontalAlignment.Left};
            Place160(parent,new Grid{Children={fit}},x,y,w,h);
        }
        static void Button160(Grid parent,string text,Action action,double x,double y,double w,double h,bool active=false){
            var item=Box(T(text,25,active?Ink:White,true),active?Blend(Mint,Blue):B("#E0192C3D"),h/2,15,0);
            ((TextBlock)item.Child).HorizontalAlignment=HorizontalAlignment.Center;
            item.BorderBrush=B(active?Mint:"#514D7689");item.BorderThickness=new Thickness(1.5);
            Place160(parent,item,x,y,w,h);Click(item,action);
        }
        void StartSalon160(bool direct,bool report,bool grid=false,bool search=false){
            if(salon160!=null||closed)return;
            // Invalidate pending work owned by a nested store, friends or music page.
            ++version;
            if(pending!=null){pending.Cancel();pending.Dispose();pending=null;}
            direct160=direct;
            recap160=report?owner.result160:null;
            inGuest160=recap160!=null&&recap160.guest;
            if(inGuest160&&owner.api!=null)owner.HideBanner();
            scene160=grid?(search?SalonPage160.Search:SalonPage160.Catalog):report&&!inGuest160&&recap160!=null?SalonPage160.Report:SalonPage160.Browse;
            if(grid)letter161=10;
            row160=index160=edit160=0;message160="";
            nav161=fallback154=-1;
            if(returnRow160<0){positions160=new int[8];returnCursor160=cursor;}
            salon160=new Grid{Width=1920,Height=1080,ClipToBounds=true};
            screen160=new Viewbox{Child=salon160,Stretch=Stretch.Uniform};
            layer.Children[0].Visibility=Visibility.Collapsed;
            layer.Children.Add(screen160);
            layer.Background=B("#000000");
            timer.Start();
            pads160=CountPads160();
            Rebuild160();
            if(returnRow160>=0){
                int at=rows160.FindIndex(g=>g.key==returnRow160);
                returnRow160=-1;
                if(at>=0){
                    var row=rows160[at];
                    row160=at;
                    index160=positions160[row.key]=Math.Max(0,row.games.FindIndex(g=>g.id==returnGame160));
                }
                returnGame160=null;
            }
            Draw160(true);
        }
        void EndSalon160(){
            if(salon160==null)return;
            paint160++;
            layer.Children.Remove(screen160);
            layer.Children[0].Visibility=Visibility.Visible;
            ApplyCanvas160();
            salon160=null;screen160=null;rows160=null;recap160=null;posters160.Clear();
            clock154=null;lastArt154=null;artwork154=null;
            all161=null;catalog161.Clear();index161=0;
        }
        void Leave160(){
            if(direct160){ShowPanel154(false);return;}
            EndSalon160();Load(10);Select(returnCursor160);
        }
        void Rebuild160(){
            string id=Active160==null?null:Active160.id;
            int key=Active160==null?-1:rows160[row160].key;
            displayed70=owner.shelf70;
            var all=displayed70==null?new List<Game70>():owner.Rows120(displayed70.games);
            rows160=classic155?new List<Home160>():Home160.Groups(all,Profile160,pads160,inGuest160,Client110);
            if(InCatalog161)Filter161(all,Selected161==null?null:Selected161.id);
            row160=index160=0;
            if(rows160.Count==0)return;
            int restored=rows160.FindIndex(g=>g.key==key);
            row160=Math.Max(0,restored);
            var group=rows160[row160];
            int at=id==null?-1:group.games.FindIndex(g=>g.id==id);
            index160=at>=0?at:Math.Min(positions160[group.key],group.games.Count-1);
            positions160[group.key]=index160;
        }
        internal void RefreshSalon160(){
            if(salon160==null||closed)return;
            if(clock154!=null)clock154.Text=DateTime.Now.ToString("HH:mm");
            var n=CountPads160();
            if(!UpdatePlaying154()&&n==pads160&&displayed70==owner.shelf70&&readStream160==owner.streamRevision160&&scene160!=SalonPage160.Report)return;
            pads160=n;
            Rebuild160();Draw160(false);
        }
        void Commit160(){
            if(owner.readOnly120){message160="Perfil de solo lectura. Revisa la copia de seguridad de Luma.";return;}
            lock(Team120)owner.SavePlayers120();
            message160=owner.saveError120?"No se pudo guardar. Revisa el almacenamiento.":"Preferencias de este jugador actualizadas.";
        }
        void SwapGuest160(){
            inGuest160=!inGuest160;
            if(inGuest160&&owner.api!=null)owner.HideBanner();
            message160="";row160=index160=0;positions160=new int[8];rows160=null;
            scene160=SalonPage160.Browse;
            Rebuild160();Draw160(true);
        }
        void SalonInput160(string key){
            try{Sound160(key);ProcessSalon160(key);}
            catch(Exception ex){
                if(owner.logger!=null)owner.logger.Warn("Luma · inicio "+ex.GetType().Name);
                message160="No se pudo completar. Vuelve a intentarlo.";
                if(salon160!=null)Draw160(false);
            }
        }
        void ProcessSalon160(string key){
            if(salon160==null||closed)return;
            message160="";
            if(scene160==SalonPage160.EnterGuest||scene160==SalonPage160.LeaveGuest){
                if(key=="Enter")SwapGuest160();
                else if(key=="Back"){scene160=SalonPage160.Browse;Draw160(true);}
                return;
            }
            if(scene160==SalonPage160.Report){
                if(key=="Back"||key=="Enter"){Close();return;}
                return;
            }
            if(scene160==SalonPage160.Layout){Edit160(key);return;}
            if(!inGuest160&&Route161(key))return;
            if(InGame154&&key=="X"){ReturnGame154();return;}
            if(InGame154&&key=="Y"){message160="Termina la partida para cambiar de jugador.";Draw160(false);return;}
            if(key=="Y"||key=="Back"&&inGuest160){
                scene160=inGuest160?SalonPage160.LeaveGuest:SalonPage160.EnterGuest;
                Draw160(true);return;
            }
            if(key=="Back"){Leave160();return;}
            if(key=="X"&&!inGuest160){
                scene160=SalonPage160.Layout;edit160=0;Draw160(true);return;
            }
            if(Active160==null){
                if(key=="Enter"&&owner.api!=null){owner.Queue70();message160="Consultando la biblioteca…";Draw160(false);}
                return;
            }
            if(key=="Enter"){Launch160(Active160);return;}
            int before=row160,old=index160;
            if(key=="Up"||key=="Down"){
                row160=Math.Max(0,Math.Min(rows160.Count-1,row160+(key=="Up"?-1:1)));
                index160=Math.Min(positions160[rows160[row160].key],rows160[row160].games.Count-1);
            }else{
                int delta=key=="Left"?-1:key=="Right"?1:key=="PageUp"?-Count160:key=="PageDown"?Count160:0;
                if(delta==0)return;
                index160=Math.Max(0,Math.Min(rows160[row160].games.Count-1,index160+delta));
            }
            positions160[rows160[row160].key]=index160;
            if(before==row160&&old==index160)return;
            Draw160(before!=row160);
        }
        void Edit160(string key){
            if(key=="X"||key=="Back"){
                scene160=SalonPage160.Browse;
                Rebuild160();Draw160(true);return;
            }
            var p=Profile160;
            if(key=="Up")edit160=Math.Max(0,edit160-1);
            else if(key=="Down")edit160=Math.Min(14,edit160+1);
            else if(key=="PageUp")edit160=0;
            else if(key=="PageDown")edit160=8;
            else if(owner.readOnly120)message160="El perfil está en modo de solo lectura.";
            else if((key=="Left"||key=="Right")&&edit160<8){
                int by=key=="Left"?-1:1;
                if(Home160.Reorder(p,edit160,by)){edit160+=by;Commit160();}
            }else if(key=="Enter"){
                switch(edit160){
                    case 8:p.start160=!p.start160;break;
                    case 9:p.summary160=!p.summary160;break;
                    case 10:p.large160=!p.large160;break;
                    case 11:p.oled160=!p.oled160;ApplyCanvas160();break;
                    case 12:p.lean160=!p.lean160;ApplyCanvas160();owner.Display160();break;
                    case 13:p.taps160=!p.taps160;if(p.taps160)Sound160("Enter");else ReleaseAudio160();break;
                    case 14:p.quietIntro160=!p.quietIntro160;break;
                    default:if(!Home160.Toggle(p,p.shelf160[edit160]-'0')){
                        message160="Deja al menos una fila visible.";Draw160(false);return;
                    }break;
                }
                Commit160();
            }
            Draw160(false);
        }
        void Launch160(Game70 row){
            if(InGame154){
                if(row.id==playing154.ToString("D")&&ResumeGame154)ReturnGame154();
                else Details161(row);
                return;
            }
            if(inGuest160&&(!Home160.Ready(row)||row.remote110))return;
            var target=Find90(row);
            if(target==null){message160="La biblioteca cambió. Actualiza y vuelve a intentarlo.";Draw160(false);return;}
            if(!Home160.Ready(row)&&!inGuest160){
                Details161(row);return;
            }
            Play90(row);
            if(!closed){message160=rawHint62;Draw160(false);}
        }
        string Problem160(Game70 row,Game target){
            if(!Same90(row,target))return "El juego cambió. Vuelve a sincronizar Playnite.";
            if(target.IsRunning)return "";
            if(target.IsInstalling||target.IsUninstalling||target.IsLaunching||row.downloading)return "El juego todavía está ocupado. Espera a que termine.";
            if(!target.IsInstalled||!row.installed)return "Revisa la instalación en Playnite.";
            if(row.managed110){
                string kind=row.remote110?Module110.Stream:Module110.Emu;
                if(!Has110(kind)||!owner.modules110.Imports(kind))return "Activa el módulo de "+(row.remote110?"streaming":"emuladores")+" en Luma.";
                if(row.remote110&&!owner.Configured160())return "Vincula tu PC en Mi consola → Transmitir → Configurar Moonlight.";
            }
            if(!CanStart90(row,target))return "Revisa la acción de juego o el emulador en Playnite.";
            if(owner.backup110!=null)lock(owner.backup110)
                if(owner.backup110.Contains(target.Id))return "Se está guardando la copia portátil. Mantén la unidad conectada.";
            return "";
        }
        void Draw160(bool transition){
            var root=salon160;if(root==null||closed)return;
            readStream160=owner.streamRevision160;
            paint160++;root.Children.Clear();
            root.Background=Deep160?B("#000000"):Blend("#101C32","#040A11",68);
            if(!Deep160&&!Simple160){
                var brush=new RadialGradientBrush(ColorOf("#45209AA2"),Colors.Transparent){
                    Center=new Point(.83,.14),GradientOrigin=new Point(.83,.14),RadiusX=.51,RadiusY=.50};
                root.Children.Add(new Border{Background=brush,IsHitTestVisible=false});
                var sky=Place160(root,new Grid{ClipToBounds=true,OpacityMask=new LinearGradientBrush(Colors.Black,Colors.Transparent,
                    new Point(0,.42),new Point(0,1)),IsHitTestVisible=false},-208,0,1850,564);
                var landscape=new Image{Stretch=Stretch.UniformToFill,Opacity=.72,
                    OpacityMask=new LinearGradientBrush(Colors.Black,Colors.Transparent,new Point(.75,0),new Point(1,0))};
                landscape.SetResourceReference(Image.SourceProperty,"LumaCosmos");
                sky.Children.Add(landscape);
                if(!inGuest160&&(scene160==SalonPage160.Browse||scene160==SalonPage160.Catalog)){
                    var feature=Place160(root,new Grid{ClipToBounds=true,IsHitTestVisible=false,
                        OpacityMask=new LinearGradientBrush(Colors.Black,Colors.Transparent,new Point(0,.52),new Point(0,1))},
                        576,-143,1344,613);
                    Feature154(feature,InCatalog161?Selected161:Active160,paint160);
                    var textShade=new RadialGradientBrush(ColorOf("#BF05101C"),Colors.Transparent){
                        Center=new Point(.36,.45),GradientOrigin=new Point(.2,.45),RadiusX=.62,RadiusY=.50};
                    Place160(root,new Border{Background=textShade,IsHitTestVisible=false},0,55,1098,340);
                }
                Place160(root,new Border{Background=Blend("#D4050912","#00050912",90),IsHitTestVisible=false},0,0,1920,175);
            }
            var lines=new Shape.Path{Data=Geometry.Parse("M0,35 L15,0 26,0 11,35 Z M17,35 L32,0 43,0 28,35 Z M34,35 L49,0 60,0 45,35 Z"),
                Fill=Blend(Mint,Blue)};
            clock154=null;
            bool home=scene160==SalonPage160.Browse&&!inGuest160;
            Place160(root,lines,home?325:76,51,61,37);
            Caption160(root,"L U M A",32,White,home?402:151,39,158,60);
            if(home)Bar161(root);
            else{
                string area=inGuest160?"INVITADOS":InCatalog161?"BIBLIOTECA":"INICIO";
                Caption160(root,inGuest160?area:area+"    /    "+PlayerName120.ToUpperInvariant(),24,Mint,317,39,750,60);
                if(InCatalog161&&scene160!=SalonPage160.Search)Button160(root,"Y    Buscar",()=>SalonInput160("Y"),1420,38,220,60);
                Button160(root,cancelKey+"    Volver",()=>SalonInput160("Back"),1654,38,190,60);
            }
            Place160(root,new Border{Background=B("#294D7894")},77,114,1766,2);
            if(scene160==SalonPage160.Layout)SettingsPage160(root);
            else if(InCatalog161)CatalogPage161(root);
            else if(scene160!=SalonPage160.Browse)Dialog160(root);
            else ShelfPage160(root);
            if(fallback154>=0&&!inGuest160)Standalone154(root);
            if(transition&&!Simple160&&SystemParameters.ClientAreaAnimation)Animate(root);
        }
        string PadText160(){
            return pads160<0?"Sin lectura de mandos":pads160==0?"Sin mandos detectados":Number70(pads160,"mando detectado","mandos detectados");
        }
        void ShelfPage160(Grid root){
            var current=Active160;
            if(current==null){
                Caption160(root,displayed70==null?"Cargando tu colección…":"Sin juegos en estas filas",66,White,77,365,1700,100);
                Caption160(root,inGuest160?"Necesitas juegos locales instalados.":displayed70==null?
                    "Puedes abrir el menú mientras se sincronizan tus juegos.":"Ve a Biblioteca para ver todos tus juegos o pulsa X para elegir otras filas.",33,Soft,77,478,1660,80);
                Button160(root,acceptKey+"    Actualizar",()=>{nav161=-1;SalonInput160("Enter");},77,607,225,65,nav161<0);
            }else{
                var group=rows160[row160];
                GameHeader161(root,current,Home160.Hues[group.key],group.key==2);
                int start=Math.Min(row160,Math.Max(0,rows160.Count-2));
                for(int n=0;n<2&&start+n<rows160.Count;n++)Strip160(root,start+n,354+311*n);
            }
            Footer161(root);
        }
        void GameHeader161(Grid root,Game70 current,string tint,bool together){
                string store=Text70(current.source,64)+(current.remote110?"    /    Streaming":String.IsNullOrEmpty(current.platform)?"":"    /    "+current.platform);
                Place160(root,new Border{Background=B(tint),CornerRadius=new CornerRadius(3)},78,153,7,28);
                Caption160(root,store,25,tint,103,145,1168,42);
                Fit160(root,current.name,Big160?69:60,White,75,186,1230,90);
                string details=current.remote110?"Moonlight   ·   "+owner.SyncText160():current.downloading?"Descarga en curso":
                    !current.installed?"En la biblioteca":together?(current.couch160>1?"Hasta "+current.couch160+" jugadores locales":"Juego local   ·   Límite de jugadores sin confirmar"):
                    !String.IsNullOrEmpty(current.emulation)?current.emulation:"Instalado";
                if(!inGuest160&&current.total>0&&current.unlocked>=0)details+="     /     "+Progress70(current);
                if(!inGuest160&&current.seconds>0)details+="     /     "+PlayTime70(current.seconds);
                Caption160(root,details,Big160?31:27,Soft,77,282,1310,53);
                var devices=Row();devices.HorizontalAlignment=HorizontalAlignment.Right;
                devices.Children.Add(Icon("\uE7FC",26,pads160>0?Mint:Soft));
                var count=T(PadText160(),25,Soft,true);count.Margin=new Thickness(12,0,0,0);
                devices.Children.Add(count);
                Place160(root,new Grid{Children={devices}},1370,174,474,48);
                string action=Home160.Ready(current)?current.remote110?"Transmitir":"Jugar":"Ver ficha";
                if(InGame154)action=current.id==playing154.ToString("D")&&ResumeGame154?"Volver":"Ver ficha";
                if(!inGuest160&&Home160.Ready(current)&&action!="Ver ficha")
                    Button160(root,"RS    Ficha",()=>{nav161=-1;SalonInput160("Details");},1316,235,190,76);
                Button160(root,acceptKey+"    "+action,()=>{nav161=-1;SalonInput160("Enter");},1524,235,320,76,nav161<0);
        }
        void Strip160(Grid root,int at,double y){
            var group=rows160[at];
            bool selected=at==row160&&nav161<0;
            string tint=Home160.Hues[group.key];
            string title=inGuest160&&group.key==3?"Instalados en esta PC":Home160.Titles[group.key];
            int slot=Math.Min(positions160[group.key],group.games.Count-1);
            int page=slot/Count160*Count160;
            Caption160(root,title,Big160?34:30,selected?tint:Soft,77,y,1100,51);
            string detail=group.key==2&&pads160>1?"Primero los que admiten a "+pads160+" jugadores    ·    ":"";
            Caption160(root,detail+(slot+1)+" / "+group.games.Count,23,Soft,1190,y,650,51).TextAlignment=TextAlignment.Right;
            Cards161(root,group.games,page,selected?slot:-1,y+57,tint,i=>{
                if(nav161<0&&row160==at&&index160==i){SalonInput160("Enter");return;}
                nav161=-1;row160=at;index160=positions160[group.key]=i;message160="";Sound160("Right");Draw160(false);
            });
        }
        void Cards161(Grid root,List<Game70> games,int page,int slot,double y,string tint,Action<int> pick){
            double w=(1767.0-20*(Count160-1))/Count160;
            for(int n=0;n<Count160&&page+n<games.Count;n++){
                int i=page+n;
                bool focused=slot==i;
                var row=games[i];var frame=new Grid{ClipToBounds=true};
                var tile=Box(frame,B(Deep160?"#09111A":"#101E2E"),17,0,0);
                tile.BorderBrush=B(focused?tint:"#405D7589");tile.BorderThickness=new Thickness(focused?4:1.5);
                var edge=tile.BorderThickness.Left;
                frame.Clip=new RectangleGeometry(new Rect(0,0,w-2*edge,237-2*edge),17-edge,17-edge);
                tile.Opacity=slot>=0?1:.84;
                double x=77+n*(w+20);
                Place160(root,tile,x,y,w,237);
                string source=row.remote110?"Moonlight":Text70(row.source,50);
                string color=row.remote110?"#23406A":source=="Steam"?"#17567E":source=="Xbox"?"#196539":source=="Epic"?"#36344B":source=="GOG"?"#60348E":
                    source.IndexOf("Nintendo",StringComparison.OrdinalIgnoreCase)>=0?"#B82746":"#254058";
                var body=new Grid{Margin=new Thickness(0,29,0,0)};
                frame.Children.Add(body);
                var fallback=new Grid{Background=Blend(color,"#0D1525",69)};
                if(!Simple160&&!Deep160)Fallback161(fallback,row.name);
                var titleBox=T(row.name,23,White,true);
                titleBox.TextWrapping=TextWrapping.Wrap;titleBox.Margin=new Thickness(15,9,15,9);
                titleBox.TextAlignment=TextAlignment.Center;titleBox.MaxHeight=165;
                fallback.Children.Add(titleBox);body.Children.Add(fallback);
                if(!String.IsNullOrEmpty(row.cover))Poster160(body,fallback,row.cover,paint160);
                var ribbon=Box(T(source,17,White,true),B(color),13,8,0);
                ribbon.CornerRadius=new CornerRadius(12,12,0,0);
                ((TextBlock)ribbon.Child).TextAlignment=TextAlignment.Center;
                ribbon.VerticalAlignment=VerticalAlignment.Top;ribbon.Height=29;
                frame.Children.Add(ribbon);
                if(!Home160.Ready(row)){
                    var sign=Box(T(row.downloading?"En curso":"Revisar",17,White,true),B("#E907111D"),10,12,5);
                    sign.VerticalAlignment=VerticalAlignment.Bottom;sign.HorizontalAlignment=HorizontalAlignment.Center;
                    sign.Margin=new Thickness(0,0,0,10);frame.Children.Add(sign);
                }
                if(focused){
                    tile.RenderTransformOrigin=new Point(.5,.5);
                    if(!Simple160&&SystemParameters.ClientAreaAnimation){
                        var zoom=new ScaleTransform(1.03,1.03);tile.RenderTransform=zoom;
                        var arc=new DoubleAnimation(1,1.03,TimeSpan.FromMilliseconds(145)){
                            EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}};
                        zoom.BeginAnimation(ScaleTransform.ScaleXProperty,arc);
                        zoom.BeginAnimation(ScaleTransform.ScaleYProperty,arc);
                    }
                }
                System.Windows.Automation.AutomationProperties.SetName(tile,row.name+" · "+source);
                Click(tile,()=>pick(i));
            }
        }
        async void Poster160(Grid body,Grid fallback,string file,int stamp){
            try{
                BitmapSource bitmap;
                if(!posters160.TryGetValue(file,out bitmap)){
                    await Task.Delay(75);
                    if(closed||stamp!=paint160)return;
                    await reads160.WaitAsync();
                    try{
                        if(closed||stamp!=paint160)return;
                        if(!posters160.TryGetValue(file,out bitmap))bitmap=await Task.Run(()=>Decode90(files70,file));
                    }finally{reads160.Release();}
                    if(closed||salon160==null||bitmap==null)return;
                    if(posters160.Count>=48)posters160.Clear();
                    posters160[file]=bitmap;
                }
                if(stamp!=paint160||bitmap==null)return;
                fallback.Visibility=Visibility.Collapsed;
                if(!Simple160&&!Deep160)body.Children.Add(new Image{Source=bitmap,Stretch=Stretch.UniformToFill,Opacity=.27});
                body.Children.Add(new Image{Source=bitmap,Stretch=Stretch.Uniform});
            }catch{}
        }
        static readonly string[] options160={"Abrir al iniciar Playnite","Resumen al terminar",
            "Modo sofá","Negro OLED","Bajo consumo","Sonidos de navegación","Silenciar la intro"};
        static readonly string[] about160={"Abre Inicio Luma sobre tu biblioteca en pantalla completa.",
            "Al regresar a Playnite, revisa la duración y los logros detectados.",
            "Muestra seis portadas por fila y amplía los textos principales.",
            "Fondo negro puro en Inicio y en los paneles de la consola.",
            "Pausa la intro, los tráilers, la luz orbital y los efectos de fondo.",
            "Tonos en los menús de Luma. Respetan el silencio de Playnite.",
            "Silencia la intro de este jugador. Se respeta el ajuste general."};
        void SettingsPage160(Grid root){
            var p=Profile160;
            Caption160(root,"Tu inicio",58,White,76,123,810,84);
            Caption160(root,"Orden y visibilidad",27,Mint,78,196,840,53);
            Caption160(root,"Preferencias de este jugador",27,Blue,995,196,845,53);
            var visible=new[]{p.start160,p.summary160,p.large160,p.oled160,p.lean160,p.taps160,p.quietIntro160};
            for(int pos=0;pos<15;pos++){
                int at=pos;
                bool order=pos<8,focus=edit160==pos;
                int index=order?p.shelf160[pos]-'0':pos-8;
                bool active=order?(p.hidden160&(1<<index))==0:visible[index];
                string tint=order?Home160.Hues[index]:Blue;
                var card=new Grid();
                var box=Box(card,focus?Blend("#174054","#19243B"):B("#BE10202E"),18,0,0);
                box.BorderBrush=B(focus?Mint:"#493E647D");box.BorderThickness=new Thickness(focus?3:1);
                Place160(root,box,order?76:993,264+(order?pos:pos-8)*80,851,70);
                Caption160(card,order?(pos+1).ToString("00"):active?"●":"○",25,tint,23,5,58,52);
                Caption160(card,order?Home160.Titles[index]:options160[index],28,active?White:Soft,83,5,order?475:567,53);
                Caption160(card,order?active?"Visible":"Oculta":active?"Sí":"No",24,active?tint:Soft,order?565:700,5,109,53).TextAlignment=TextAlignment.Right;
                if(order){
                    if(at>0)Button160(card,"↑",()=>{edit160=at;SalonInput160("Left");},698,7,56,49);
                    if(at<7)Button160(card,"↓",()=>{edit160=at;SalonInput160("Right");},766,7,56,49);
                }
                Click(box,()=>{edit160=at;SalonInput160("Enter");});
            }
            Caption160(root,edit160<8?"Las filas vacías se ocultan. Usa izquierda para subir una fila y derecha para bajarla.":about160[edit160-8],26,Soft,78,915,1694,64);
            Button160(root,"X    Listo",()=>SalonInput160("X"),1634,826,209,66,true);
            Place160(root,new Border{Background=B("#294D7894")},77,984,1766,2);
            Caption160(root,message160!=""?message160:"↑ ↓    Elegir      ← →    Reordenar      LB / RB    Columna      "+acceptKey+"    Cambiar      "+cancelKey+"    Listo",
                26,Soft,78,989,1754,65);
        }
        static void Halo160(Grid host,string tint,bool lean){
            var art=Place160(host,new Grid(),1254,275,515,515);
            if(!lean)art.Children.Add(new Shape.Ellipse{Fill=new RadialGradientBrush(ColorOf("#57"+tint.Substring(1)),Colors.Transparent)});
            for(int i=0;i<3;i++){
                double width=455-i*30,height=238+i*57;
                var ring=new Shape.Ellipse{Width=width,Height=height,Stroke=B(tint),Opacity=.42+i*.14,StrokeThickness=2,
                    RenderTransformOrigin=new Point(.5,.5),RenderTransform=new RotateTransform(-35+i*40)};
                art.Children.Add(ring);
            }
            var core=new Shape.Ellipse{Width=184,Height=184,Fill=Blend(tint,"#4A6BD6",56)};
            art.Children.Add(core);
            Place160(art,new Shape.Ellipse{Fill=B(White)},377,84,21,21);
            Place160(art,new Shape.Ellipse{Fill=B(tint)},102,364,14,14);
        }
        void Dialog160(Grid root){
            bool recap=scene160==SalonPage160.Report,leaving=scene160==SalonPage160.LeaveGuest;
            var color=recap?Mint:Gold;
            if(!Simple160)Halo160(root,color,Deep160);
            Caption160(root,recap?"FIN DE LA PARTIDA":"SESIÓN TEMPORAL",29,color,77,285,1015,58);
            if(recap){
                var row=displayed70==null?null:displayed70.games.FirstOrDefault(g=>g.id==recap160.id.ToString("D"));
                Fit160(root,row==null?"Partida finalizada":Text70(row.name,90),66,White,75,363,1114,100);
                Caption160(root,PlayTime70(recap160.seconds)+"    ·    "+PlayerName120,35,Soft,78,474,1100,67);
                int awards=recap160.NewAwards(row);
                string status=awards>0?Number70(awards,"logro nuevo","logros nuevos")+"    /    "+Progress70(row):
                    awards==0?"Sin nuevos logros registrados":"Sin cambios de logros verificables";
                Caption160(root,status,32,Gold,78,560,1100,64);
                bool busy=false;
                if(owner.backup110!=null)lock(owner.backup110)busy=owner.backup110.Contains(recap160.id);
                Caption160(root,busy?"Copia portátil en curso. Mantén conectada la unidad.":
                    row!=null&&row.remote110?"Partida en la PC anfitriona.":"Los logros pueden tardar en actualizarse.",28,Soft,78,632,1120,61);
            }else{
                Caption160(root,leaving?"¿Dejar invitados?":"¿Activar invitados?",69,White,75,357,1110,100);
                var text=T(leaving?"Al volver se mostrarán tu perfil, tus favoritos y tu actividad.":
                    "Inicio ocultará el perfil, la actividad y los avisos de amigos de Luma. Se usarán tus cuentas y partidas. La actividad se registrará como siempre. Cualquiera podrá salir de esta vista y abrir la biblioteca.",32,Soft);
                text.TextWrapping=TextWrapping.Wrap;text.LineHeight=47;
                Place160(root,text,78,494,1102,234);
            }
            Button160(root,acceptKey+(recap?"    Volver a jugar":leaving?"    Volver a mi perfil":"    Activar invitados"),
                ()=>SalonInput160("Enter"),77,783,371,76,true);
            Button160(root,cancelKey+(recap?"    Cerrar":"    Cancelar"),()=>SalonInput160("Back"),468,783,283,76);
        }
    }
}
