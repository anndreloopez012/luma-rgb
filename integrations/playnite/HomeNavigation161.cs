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
        static readonly string[] links161={"Biblioteca","Buscar","Mi consola","Amigos","Tienda","Música","Menú"};
        static readonly string[] icons161={"\uE8F1","\uE721","\uE7FC","\uE716","\uE719","\uE8D6","\uE700"};
        static readonly int[] widths161={214,164,212,175,162,164,153};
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
            StartSalon160(direct160,false);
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
        bool Route161(string key){
            if(key=="Menu"){Menu161();return true;}
            if(InCatalog161){CatalogInput161(key);return true;}
            if(key=="Search"){OpenLink161(1);return true;}
            if(key=="Details"){Details161(Active160);return true;}
            if(key=="Bar"||nav161<0&&key=="Up"&&row160==0){
                nav161=nav161<0?0:-1;Draw160(false);return true;
            }
            if(nav161<0)return false;
            int count=links161.Length+1;
            if(key=="Enter"){OpenLink161(nav161);return true;}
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
            if(salon160==null||scene160!=SalonPage160.Search||closed||inGuest160)return;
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
        void Bar161(Grid root){
            Caption160(root,"I N I C I O",19,Mint,151,73,140,31).FontWeight=FontWeights.Bold;
            double x=306;
            for(int i=0;i<=links161.Length;i++){
                int at=i;
                bool focus=nav161==i,profile=i==links161.Length;
                string title=profile?"J"+(Team120.active+1):links161[i];
                string glyph=profile?Symbol120[Profile160.avatar]:icons161[i];
                var line=Row();line.HorizontalAlignment=HorizontalAlignment.Center;
                line.Children.Add(Icon(glyph,26,focus?Ink:profile?Tint120[Profile160.avatar]:Mint));
                var label=T(title,25,focus?Ink:White,true);label.Margin=new Thickness(12,0,0,0);line.Children.Add(label);
                var box=Box(line,focus?Blend(Mint,Blue):B(profile?"#CF182B42":"#28091522"),19,0,0);
                box.BorderThickness=new Thickness(2);box.BorderBrush=B(focus?White:profile?"#535BB6DD":"#00000000");
                double width=profile?1844-x:widths161[i];
                Place160(root,box,x,34,width,68);x+=width+10;
                System.Windows.Automation.AutomationProperties.SetName(box,profile?"Perfiles · "+PlayerName120:title);
                box.ToolTip=profile?PlayerName120:i==1?"Buscar en todos tus juegos":i==6?"Menú de Playnite":title;
                if(!focus){
                    box.MouseEnter+=delegate{box.Background=B("#B0244761");};
                    box.MouseLeave+=delegate{box.Background=B(profile?"#CF182B42":"#28091522");};
                }
                Click(box,()=>{nav161=at;SalonInput160("Enter");});
            }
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
                "↑    Accesos       LB / RB    Página       LS    Buscar";
            Caption160(root,help,26,nav161>=0?Mint:Soft,77,997,935,62);
            Button160(root,"X    Personalizar",()=>SalonInput160("X"),1042,997,270,60);
            Button160(root,"Y    Invitados",()=>SalonInput160("Y"),1328,997,228,60);
            Button160(root,cancelKey+(nav161>=0?"    Juegos":direct160?"    Playnite":"    Actividad"),()=>SalonInput160("Back"),1572,997,272,60);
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
                "LB / RB    Página       X    Ficha       Y    Buscar       "+cancelKey+"    Inicio";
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
