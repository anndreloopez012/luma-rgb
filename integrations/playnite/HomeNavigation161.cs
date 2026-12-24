using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Keys=System.Windows.Input.Key;
using Shape=System.Windows.Shapes;

// The home grid, search and sections share GameCenter's single input layer.
// Opening a section saves one return point. Back never schedules another startup.
public sealed partial class LumaCollections {
    internal sealed partial class GameCenter {
        // Spatial order is identical for mouse, D-pad and keyboard.
        static readonly string[] links161={"Menú","Inicio","Biblioteca","Buscar","Jugador","Ajustes rápidos"};
        static readonly string[] icons161={"\uE700","\uE80F","\uE8F1","\uE721","","\uE9E9"};
        static readonly int[] x154={77,602,771,984,1388,1524};
        static readonly int[] widths161={178,161,205,164,116,320};
        static readonly string[] fallbackNames154={"Mi consola","Amigos","Tienda","Música","Interfaz clásica","Menú de Playnite"};
        static readonly string[] fallbackRoutes154={"Console","Friends","Store","Music","Classic","Native"};
        static readonly string[] fallbackIcons154={"\uE7FC","\uE716","\uE719","\uE8D6","\uE8A9","\uE713"};
        TextBlock clock154;
        int fallback154=-1;
        int nav161=-1;
        bool resume161;
        int player161,savedRow161;
        string savedGame161,savedResult161;
        List<Game70> catalog161=new List<Game70>(),all161;
        string query161="";
        int index161,letter161;
        bool InCatalog161{get{return scene160==SalonPage160.Catalog||scene160==SalonPage160.Search;}}
        Game70 Selected161{get{return catalog161.Count==0?null:catalog161[index161];}}
        void Remember161(){
            player161=Team120.active;
            savedRow161=Active160==null?-1:rows160[row160].key;
            savedGame161=Active160==null?null:Active160.id;
            savedResult161=InCatalog161&&Selected161!=null?Selected161.id:null;
            resume161=true;
        }
        bool Resume161(){
            if(!resume161)return false;
            resume161=false;
            bool same=Team120.active==player161;
            returnRow160=same?savedRow161:-1;returnGame160=same?savedGame161:null;
            selected90=null;fromLibrary90=false;initialGame90=null;fromSmart145=false;
            if(!same)query161="";
            if(classic155&&(!same||savedResult161==null)){Close();return true;}
            StartSalon160(direct160,false,classic155);
            if(same&&savedResult161!=null)Catalog161(false,savedResult161);
            return true;
        }
        void Details161(Game70 row){
            if(row==null||inGuest160)return;
            Remember161();
            // A catalog match need not belong to any configured home row.
            returnRow160=Math.Max(0,savedRow161);returnGame160=savedGame161;
            OpenShelf90(row);
        }
        void Section161(int page,bool profile=false){
            var current=Active160;
            var target=current==null?null:Find90(current);
            Remember161();
            game=target;store=StoreFor(game,region);
            Load(page);
            if(profile&&displayed70!=null)Profiles120(Team120.active);
        }
        void Menu161(){
            // Delegate to Playnite's own button so it owns all menu actions,
            // including settings, power and exit. No global keystrokes.
            var button=FindElement(host,"PART_ButtonMainMenu") as ButtonBase;
            if(button==null||!button.IsEnabled||button.Command!=null&&!button.Command.CanExecute(button.CommandParameter)){
                if(salon160==null){Close();return;}
                message160="El menú de Playnite no está disponible todavía.";Draw160(false);return;
            }
            Close();
            button.Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle,new Action(delegate{
                try{
                    var window=Window.GetWindow(button);
                    if(window==null||!window.IsActive||!window.IsEnabled||!button.IsVisible||!button.IsEnabled||
                       owner.center!=null||!owner.running||owner.launchGame!=Guid.Empty)return;
                    if(button.Command==null)button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                    else if(button.Command.CanExecute(button.CommandParameter))button.Command.Execute(button.CommandParameter);
                }catch(Exception ex){if(owner.logger!=null)owner.logger.Warn("Luma · menú "+ex.GetType().Name);}
            }));
        }
        void OpenLink161(int at){
            if(inGuest160||closed||salon160==null||scene160!=SalonPage160.Browse)return;
            nav161=-1;
            if(InGame154&&at!=0&&at!=1&&at!=3&&at!=4){
                message160="Termina la partida para cambiar los ajustes del jugador.";Draw160(false);return;
            }
            switch(at){
                case 0:query161="";Catalog161(false,null);break;
                case 1:query161="";Catalog161(true,null);break;
                case 2:Section161(10);break;
                case 3:Section161(1);break;
                case 4:Section161(2);break;
                case 5:Section161(5);break;
                case 6:Menu161();break;
                case 7:Section161(10,true);break;
            }
        }
        void ShowPanel154(bool quick){
            nav161=-1;
            if(owner.receiver154!=null&&Signal154(Panels154+(quick?"Quick":"Menu"),true)){
                Draw160(false);return;
            }
            // Standalone Playnite installations keep essential paths locally.
            if(classic155){message160="Abre Luma en la bandeja para usar sus paneles.";Draw160(false);return;}
            if(InGame154){
                if(quick){message160="Abre Luma para ver los ajustes rápidos.";Draw160(false);}
                else Destination154("Friends");
                return;
            }
            if(quick){
                scene160=SalonPage160.Layout;edit160=0;
                message160="Abre Luma para ajustar el equipo. Aquí puedes personalizar Inicio.";
            }else fallback154=0;
            Draw160(true);
        }
        void Header154(int index){
            nav161=-1;
            switch(index){
                case 0:ShowPanel154(false);break;
                case 1:Destination154("Home");break;
                case 2:OpenLink161(0);break;
                case 3:OpenLink161(1);break;
                case 4:OpenLink161(7);break;
                case 5:ShowPanel154(true);break;
            }
        }
        bool Route161(string key){
            if(fallback154>=0){
                if(key=="Back"||key=="Menu")fallback154=-1;
                else if(key=="Enter"){Destination154(fallbackRoutes154[fallback154]);return true;}
                else if(key=="Up"||key=="Down")
                    fallback154=(fallback154+(key=="Down"?1:-1)+fallbackRoutes154.Length)%fallbackRoutes154.Length;
                else return true;
                Draw160(false);return true;
            }
            if(key=="Menu"){ShowPanel154(false);return true;}
            if(InCatalog161){CatalogInput161(key);return true;}
            if(key=="Search"){OpenLink161(1);return true;}
            if(key=="Details"){Details161(Active160);return true;}
            if(key=="Bar"||nav161<0&&key=="Up"&&row160==0){
                nav161=nav161<0?2:-1;Draw160(false);return true;
            }
            if(nav161<0)return false;
            int count=links161.Length;
            if(key=="Enter"){Header154(nav161);return true;}
            if(key=="Left"||key=="PageUp")nav161=(nav161+count-1)%count;
            else if(key=="Right"||key=="PageDown")nav161=(nav161+1)%count;
            else if(key=="Down"||key=="Back")nav161=-1;
            else if(key=="X"||key=="Y"){nav161=-1;return false;}
            else return true;
            Draw160(false);return true;
        }
        bool Keyboard161(KeyEventArgs e){
            if(scene160==SalonPage160.Search){
                if(e.Key==Keys.Back){e.Handled=true;Navigate("X",false);return true;}
                // Leave printable keys (including X, Y and Space) to TextInput.
                if(e.Key!=Keys.Enter&&e.Key!=Keys.Escape&&e.Key!=Keys.Up&&e.Key!=Keys.Down&&
                   e.Key!=Keys.Left&&e.Key!=Keys.Right&&e.Key!=Keys.Tab)return true;
            }
            string cmd=e.Key==Keys.Tab?(InCatalog161?"Search":"Bar"):e.Key==Keys.F3?"Search":
                e.Key==Keys.Apps?"Menu":e.Key==Keys.F4?"Details":null;
            if(cmd==null)return false;
            e.Handled=true;if(!e.IsRepeat)Navigate(cmd,false);return true;
        }
        void Type161(object sender,TextCompositionEventArgs e){
            if(salon160==null||scene160!=SalonPage160.Search||closed||inGuest160||fallback154>=0||owner.Paused154)return;
            if(Keyboard.Modifiers!=ModifierKeys.None&&Keyboard.Modifiers!=ModifierKeys.Shift)return;
            e.Handled=true;
            Append161(e.Text);
        }
        void Filter161(List<Game70> rows,string keep){
            if(rows!=null||all161==null){
                if(rows==null)rows=displayed70==null?new List<Game70>():owner.Rows120(displayed70.games);
                bool remote=Client110;
                all161=rows.Where(g=>remote||!g.remote110).OrderBy(g=>g.name).ThenBy(g=>g.source).ToList();
            }
            string term=query161.Trim();
            catalog161=term.Length==0?all161:all161.Where(g=>Gallery131.Match(g.name??"",term)).ToList();
            index161=keep==null?0:Math.Max(0,catalog161.FindIndex(g=>g.id==keep));
        }
        void Catalog161(bool search,string keep){
            nav161=-1;letter161=10;
            scene160=search?SalonPage160.Search:SalonPage160.Catalog;
            Filter161(null,keep);
            Draw160(true);
        }
        void Append161(string text){
            if(String.IsNullOrEmpty(text)||text.Any(c=>Char.IsControl(c)||Char.IsSurrogate(c))||query161.Length+text.Length>64)return;
            query161+=text;UpdateQuery161();
        }
        void UpdateQuery161(){
            Filter161(null,null);
            Draw160(false);
        }
        void CatalogInput161(string key){
            if(key=="Back"){
                if(classic155&&scene160==SalonPage160.Catalog){Close();return;}
                if(scene160==SalonPage160.Search)scene160=SalonPage160.Catalog;
                else{
                    scene160=SalonPage160.Browse;
                    all161=null;catalog161.Clear();query161="";index161=0;
                }
                Draw160(true);return;
            }
            if(key=="Y"||key=="Search"){
                scene160=scene160==SalonPage160.Search?SalonPage160.Catalog:SalonPage160.Search;
                Draw160(true);return;
            }
            if(scene160==SalonPage160.Search){
                const string letters=Gallery131.Letters;
                if(key=="Enter"){
                    char c=letters[letter161];
                    if(c=='✓'){CatalogInput161("Y");return;}
                    if(c!='⌫'){Append161(c.ToString());return;}
                    key="X";
                }
                if(key=="X"){
                    if(query161.Length>0){query161=query161.Substring(0,query161.Length-1);UpdateQuery161();}
                    return;
                }
                int move=key=="Up"?-10:key=="Down"?10:key=="Left"?-1:key=="Right"?1:0;
                if(move!=0){letter161=(letter161+move+letters.Length)%letters.Length;Draw160(false);}
                return;
            }
            if(key=="X"||key=="Details"){Details161(Selected161);return;}
            if(Selected161==null)return;
            if(key=="Enter"){Launch160(Selected161);return;}
            int delta=key=="Up"?-Count160:key=="Down"?Count160:key=="Left"?-1:key=="Right"?1:
                key=="PageUp"?-Count160*2:key=="PageDown"?Count160*2:0;
            if(delta==0||key=="Up"&&index161<Count160||key=="Down"&&index161/Count160==(catalog161.Count-1)/Count160)return;
            int next=Math.Max(0,Math.Min(catalog161.Count-1,index161+delta));
            if(next!=index161){index161=next;Draw160(false);}
        }
        // Reuse the local Playnite illustration if it is wide enough. Do not
        // export the path to Hub or resolve files outside the library.
        string lastArt154;
        System.Windows.Media.Imaging.BitmapSource artwork154;
        async void Feature154(Grid target,Game70 selected,int stamp){
            try{
                if(selected==null||owner.api==null||inGuest160||Simple160||Deep160)return;
                Guid id;
                if(!Guid.TryParse(selected.id,out id))return;
                var record=owner.api.Database.Games.Get(id);
                if(!Same90(selected,record)||String.IsNullOrWhiteSpace(record.BackgroundImage))return;
                string path=record.BackgroundImage;
                bool cached=lastArt154==path;
                if(!cached){
                    // Holding a direction should never queue decodes for a row
                    // of games that the player has already scrolled past.
                    await System.Threading.Tasks.Task.Delay(185);
                    if(closed||paint160!=stamp)return;
                    await reads160.WaitAsync();
                    try{
                        if(closed||paint160!=stamp)return;
                        var image=await System.Threading.Tasks.Task.Run(()=>DecodeArtwork154(files70,path,1216));
                        if(closed||paint160!=stamp)return;
                        lastArt154=path;
                        artwork154=image!=null&&image.PixelWidth>=650&&image.PixelWidth>1.3*image.PixelHeight?image:null;
                    }finally{reads160.Release();}
                }
                if(artwork154!=null&&stamp==paint160&&!closed)FeatureLayer154(target,artwork154,!cached);
            }catch{} // Keep the local scene when artwork is missing or unsupported.
        }
        static void FeatureLayer154(Grid target,ImageSource source,bool fade){
            var art=new Image{Source=source,Stretch=Stretch.UniformToFill,Opacity=.94,IsHitTestVisible=false,
                OpacityMask=new LinearGradientBrush(Colors.Transparent,Colors.Black,new Point(0,.15),new Point(.50,.15))};
            target.Children.Add(art);
            target.Children.Add(new Border{Background=new LinearGradientBrush(Colors.Transparent,ColorOf("#E909131F"),
                new Point(.54,.5),new Point(.93,.5)),IsHitTestVisible=false});
            if(fade&&SystemParameters.ClientAreaAnimation)
                target.BeginAnimation(UIElement.OpacityProperty,new System.Windows.Media.Animation.DoubleAnimation(
                    0,1,TimeSpan.FromMilliseconds(270)){FillBehavior=System.Windows.Media.Animation.FillBehavior.Stop});
        }
        void Bar161(Grid root){
            Place160(root,new Border{Background=B("#55547B92")},288,46,2,43);
            clock154=Caption160(root,DateTime.Now.ToString("HH:mm"),30,White,1208,34,148,68);
            clock154.TextAlignment=TextAlignment.Right;
            for(int i=0;i<links161.Length;i++){
                int at=i;
                bool focus=nav161==i,profile=i==4,edge=i==0||i==5;
                string title=profile?"J"+(Team120.active+1):links161[i];
                string glyph=profile?Symbol120[Profile160.avatar]:icons161[i];
                var line=Row();line.HorizontalAlignment=HorizontalAlignment.Center;
                line.Children.Add(Icon(glyph,26,focus?Ink:profile?Tint120[Profile160.avatar]:Mint));
                var label=T(title,26,focus?Ink:i==1?Mint:White,true);
                label.Margin=new Thickness(profile?10:14,0,0,0);line.Children.Add(label);
                var baseFill=B(edge?"#DA142536":profile?"#CF182B42":"#01000000");
                var box=Box(line,focus?Blend(Mint,Blue):baseFill,edge||profile?34:20,0,0);
                box.BorderThickness=new Thickness(2);box.BorderBrush=B(focus?White:edge||profile?"#625A8BA6":"#00000000");
                Place160(root,box,x154[i],34,widths161[i],68);
                System.Windows.Automation.AutomationProperties.SetName(box,profile?"Perfiles · "+PlayerName120:title);
                box.ToolTip=profile?PlayerName120:i==0?"Menú de Luma · Back":i==3?"Buscar en todos tus juegos · LS":
                    i==5?"Ajustes rápidos · Home":title;
                if(!focus){
                    box.MouseEnter+=delegate{box.Background=B("#D02A4861");};
                    box.MouseLeave+=delegate{box.Background=baseFill;};
                }
                Click(box,()=>{nav161=at;SalonInput160("Enter");});
            }
            Place160(root,new Border{Background=Blend(Mint,Blue),CornerRadius=new CornerRadius(3)},635,111,95,5);
        }
        void Standalone154(Grid root){
            var veil=Place160(root,new Border{Background=B("#A3030912")},0,0,1920,1080);
            Click(veil,()=>SalonInput160("Back"));
            Place160(root,new Border{Background=Deep160?B("#000000"):Blend("#101F32","#060D17",80),
                BorderBrush=B("#365585A0"),BorderThickness=new Thickness(0,0,2,0)},0,0,595,1080);
            Caption160(root,"L U M A",25,Mint,74,58,360,55);
            Caption160(root,"Menú",54,White,74,115,420,88);
            for(int i=0;i<fallbackNames154.Length;i++){
                int at=i;
                bool focus=fallback154==i;
                var line=Row();
                line.Children.Add(Icon(fallbackIcons154[i],31,focus?Ink:Mint));
                var caption=T(fallbackNames154[i],30,focus?Ink:White,true);
                caption.Margin=new Thickness(28,0,0,0);line.Children.Add(caption);
                var item=Box(line,focus?Blend(Mint,Blue):B("#301C374D"),22,31,0);
                Place160(root,item,56,247+i*100,484,87);
                Click(item,()=>{fallback154=at;SalonInput160("Enter");});
            }
            Button160(root,cancelKey+"    Volver a los juegos",()=>SalonInput160("Back"),56,943,484,75);
        }
        void Footer161(Grid root){
            Place160(root,new Border{Background=B("#294D7894")},77,984,1766,2);
            if(message160!=""){Caption160(root,message160,26,Gold,77,1000,1767,54);return;}
            if(inGuest160){
                Caption160(root,"↑ ↓    Fila       ← →    Juego       LB / RB    Página",26,Soft,77,1000,1200,54);
                Button160(root,"Y    Dejar invitados",()=>SalonInput160("Y"),1540,998,304,60);
                return;
            }
            string help=nav161>=0?"← →    Acceso       "+acceptKey+"    Abrir       ↓    Juegos":
                "↑    Accesos        LB / RB    Página        LS    Buscar";
            Caption160(root,help,26,nav161>=0?Mint:Soft,77,997,935,62);
            if(InGame154){
                Caption160(root,"Partida en curso",26,Mint,1090,997,350,60);
                Button160(root,ResumeGame154?"X    Volver al juego":"X    Estado en Playnite",()=>SalonInput160("X"),1444,997,400,60);
                return;
            }
            Button160(root,"X    Personalizar",()=>SalonInput160("X"),1042,997,270,60);
            Button160(root,"Y    Invitados",()=>SalonInput160("Y"),1328,997,228,60);
            Button160(root,cancelKey+(nav161>=0?"    Juegos":direct160?"    Menú":"    Actividad"),()=>SalonInput160("Back"),1572,997,272,60);
        }
        void CatalogPage161(Grid root){
            bool typing=scene160==SalonPage160.Search;
            string query=query161.Trim().Length==0?"Todos los juegos":"«"+query161+"»";
            string count=Number70(catalog161.Count,"juego","juegos");
            Place160(root,new Border{Background=B("#294D7894")},77,984,1766,2);
            if(typing){
                Caption160(root,"Buscar en la biblioteca",44,White,77,135,1300,68);
                var field=Box(T(query161.Length==0?"Escribe un título…":query161,34,query161.Length==0?Soft:White,true),B("#EB0C192A"),17,22,0);
                field.BorderThickness=new Thickness(2);field.BorderBrush=B(Mint);
                Place160(root,field,77,219,1286,79);
                Button160(root,"Y    Ver resultados",()=>SalonInput160("Y"),1390,219,454,79);
                for(int i=0;i<Gallery131.Letters.Length;i++){
                    int at=i;
                    string label=Gallery131.Letters[i]==' '?"Espacio":Gallery131.Letters[i].ToString();
                    Button160(root,label,()=>{letter161=at;SalonInput160("Enter");},77+i%10*177.9,324+i/10*77,166,65,letter161==i);
                }
                Caption160(root,displayed70==null?"Sincronizando…":catalog161.Count==0?"Sin coincidencias":count,28,Mint,77,641,1756,53);
                Cards161(root,catalog161,0,-1,704,Mint,i=>{index161=i;CatalogInput161("Y");});
            }else{
                if(Selected161!=null)GameHeader161(root,Selected161,Mint,false);
                else{
                    Caption160(root,displayed70==null?"Sincronizando tu biblioteca…":"Sin resultados",58,White,77,197,1750,100);
                    Button160(root,"Y    Buscar un título",()=>SalonInput160("Y"),77,436,390,76,true);
                }
                Caption160(root,query,29,Mint,77,349,1420,54);
                Caption160(root,count,26,Soft,1510,349,334,54).TextAlignment=TextAlignment.Right;
                int page=index161/(2*Count160)*(2*Count160);
                Action<int> pick=i=>{if(i==index161)SalonInput160("Enter");else{index161=i;Draw160(false);}};
                for(int n=0;n<2;n++)Cards161(root,catalog161,page+n*Count160,index161,424+n*279,Mint,pick);
                string position=catalog161.Count==0?"":(index161+1)+"    /    "+catalog161.Count;
                Caption160(root,position,26,Mint,1500,1000,344,54).TextAlignment=TextAlignment.Right;
            }
            string hint=typing?acceptKey+"    Escribir       X    Borrar       Y    Ver resultados       "+cancelKey+"    Cerrar teclado":
                "LB / RB    Página       X    Ficha       Y    Buscar       "+cancelKey+"    Volver";
            Caption160(root,message160!=""?message160:hint,26,message160!=""?Gold:Soft,77,1000,1400,54);
        }
        static void Fallback161(Grid parent,string title){
            // A quiet orbital horizon behind titles lacking cover art.
            int seed=0;
            foreach(char ch in title??"")seed=(seed*31+ch)%197;
            double diameter=168+seed%87;
            var glow=new RadialGradientBrush(Colors.White,Colors.Transparent);
            Place160(parent,new Shape.Ellipse{Fill=glow,Opacity=.22},seed%123-52,88,171,122);
            var sphere=new Shape.Ellipse{Fill=Blend("#45111933","#CE0A122A",90),Stroke=B("#62C0ECFF"),StrokeThickness=1.7};
            Place160(parent,sphere,seed%120-66,140+seed%27,diameter,diameter);
            for(int i=0;i<4;i++)Place160(parent,new Shape.Ellipse{Fill=B("#B2E0F5FF")},15+(seed+i*53)%157,11+(seed*i)%32,2+i%2,2+i%2);
        }
    }
}
