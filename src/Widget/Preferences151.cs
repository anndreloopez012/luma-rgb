using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Windows.Foundation;
using Windows.System;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Automation;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Input;
using Windows.UI.Xaml.Media;

namespace LumaPanel
{
    sealed partial class LightPanel
    {
        internal readonly Button FpsButton151=AudioButton("Activar contador de FPS",0);
        internal readonly Button Settings151=AudioButton("Personalizar panel y contador de FPS",1);
        internal readonly Button Reset151=AudioButton("Mostrar todo en el panel",3);
        internal readonly Button[] Placements151=new Button[4],Sizes151=new Button[3],Swatches151=new Button[6];
        internal readonly Dictionary<string,Button> PreferenceKeys151=new Dictionary<string,Button>();
        internal readonly Dictionary<string,Button> Expand151=new Dictionary<string,Button>();
        static readonly string[] corners151={"tl","tr","bl","br"};
        static readonly string[] placements151={"Arriba a la izquierda","Arriba a la derecha","Abajo a la izquierda","Abajo a la derecha"};
        static readonly int[] sizes151={16,24,32};
        static readonly string[] colors151={"69FFDB","FFFFFF","FFC96B","75CFFF","CE9CFF","FF8299"};
        static readonly string[] colorNames151={"Menta","Blanco","Ámbar","Azul","Lavanda","Coral"};
        readonly HashSet<string> hidden151=new HashSet<string>();
        readonly Dictionary<string,Grid> itemGroups151=new Dictionary<string,Grid>();
        readonly Dictionary<string,FontIcon> checks151=new Dictionary<string,FontIcon>();
        readonly StackPanel settingsBody151=new StackPanel{Margin=new Thickness(3,4,3,6)};
        readonly Grid switches151=new Grid();
        readonly Grid[] preferenceRows151=new Grid[4];
        static readonly string[] groupNames151={"stats","lights","pads","audio"};
        readonly TextBlock panelPrompt151=Text("En el panel",14);
        readonly Grid settingsTitle151=new Grid();
        readonly Border swatchCard151=new Border();
        bool compactPreferences151;
        internal double SettingsOverflow151 {get{return settingsPanel151.ScrollableHeight;}}
        readonly ScrollViewer settingsPanel151=Scroller151();
        readonly Border fpsBox151=new Border{BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(14)};
        readonly TextBlock fpsTitle151=Text("",13),fpsHelp151=Text("",12);
        readonly TextBlock preview151=Text("FPS",18);
        readonly FontIcon fpsIcon151=AudioGlyph("\uE9D9",14),settingsIcon151=AudioGlyph("\uE9E9",15);
        readonly TextBlock settingsText151=Text("Ajustes",13),fpsNote151=Text("",10);
        string preferences151,fpsState151,fpsCommand151,fpsInfo151;
        string sensor151="";
        internal string FpsNote151{get{return fpsNote151.Text;}}
        bool settingsOpen151,connected151,waiting151,failed151,fpsOn151;
        int size151=24;
        string corner151="tl",color151="69FFDB",wanted151,expanded151;
        DateTime sent151,lastState151;
        internal bool PreferencesVisible151{get{return settingsOpen151;}}
        internal bool FpsOn151{get{return fpsOn151;}}
        internal bool Hidden151(string token){return hidden151.Contains(token);}
        static bool AllowedToken151(string id){
            if(id=="lights"||id=="pads"||id=="audio"||id=="stats")return true;
            if(id.StartsWith("a-",StringComparison.Ordinal))return ValidAudioId(id.Substring(2));
            if(id.Length<2||id.Length>3)return false;
            int n;
            if(!int.TryParse(id.Substring(1),NumberStyles.None,CultureInfo.InvariantCulture,out n)||
                id.Substring(1)!=n.ToString(CultureInfo.InvariantCulture))return false;
            return id[0]=='c'&&n<10||id[0]=='p'&&n<4||id[0]=='l'&&n<3||id[0]=='r'&&n>0&&n<=11;
        }
        static bool PlainFile151(FileInfo f,int max){
            return f.Exists&&f.Length>0&&f.Length<=max&&(f.Attributes&FileAttributes.ReparsePoint)==0;
        }
        static void Write151(string file,string value){
            var info=new FileInfo(file);
            if(info.Exists&&(info.Attributes&FileAttributes.ReparsePoint)!=0)throw new IOException();
            File.WriteAllText(file,value);
        }
        void LoadVisibility151(){
            try{
                if(!PlainFile151(new FileInfo(preferences151),16384))return;
                var rows=File.ReadAllLines(preferences151);
                if(rows.Length==0||rows.Length>350||rows[0]!="151")return;
                for(int i=1;i<rows.Length;i++)if(!AllowedToken151(rows[i]))return;
                for(int i=1;i<rows.Length;i++)hidden151.Add(rows[i]);
            }catch(IOException){}catch(UnauthorizedAccessException){}
        }
        void ChangeVisibility151(string token){
            var next=new HashSet<string>(hidden151);
            if(token==null)next.Clear();
            else if(!next.Remove(token)){
                if(next.Count>=340)next.RemoveWhere(x=>x.StartsWith("a-",StringComparison.Ordinal)&&!choices.Exists(p=>x=="a-"+p.Id));
                next.Add(token);
            }
            try{
                if(next.Count>=350)throw new IOException();
                Write151(preferences151,next.Count==0?"151":"151\n"+String.Join("\n",next));
            }catch(Exception ex)when(ex is IOException||ex is UnauthorizedAccessException){
                fpsHelp151.Text="No se guardaron los cambios.";fpsHelp151.Foreground=Ink(0xffbb76);return;
            }
            hidden151.Clear();hidden151.UnionWith(next);
            // Editing visibility never changes the desktop configuration.
            ReconcileAudio151();Layout151();PaintVisibility151();
            Button b;
            if(token!=null&&PreferenceKeys151.TryGetValue(token,out b))b.Focus(FocusState.Programmatic);
        }
        void BuildSettings151(string dir){
            preferences151=Path.Combine(dir,"dashboard151.txt");
            fpsState151=Path.Combine(dir,"fps-state151.txt");
            fpsInfo151=Path.Combine(dir,"fps-info151.txt");
            fpsCommand151=Path.Combine(dir,"fps-select151.txt");
            LoadVisibility151();
            var row=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
            fpsIcon151.Margin=new Thickness(0,0,6,0);
            row.Children.Add(fpsIcon151);row.Children.Add(fpsTitle151);
            var caption=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
            caption.Children.Add(row);
            fpsNote151.HorizontalAlignment=HorizontalAlignment.Center;
            fpsNote151.IsTextScaleFactorEnabled=false;
            caption.Children.Add(fpsNote151);
            fpsBox151.Child=new Viewbox{Child=caption,StretchDirection=StretchDirection.DownOnly,Margin=new Thickness(2,1,2,1)};
            FpsButton151.Content=fpsBox151;FpsButton151.Width=110;
            FpsButton151.Click+=delegate{HeaderAction151(FpsButton151);};
            Respond67(FpsButton151,fpsBox151,1.03);
            Add(header,FpsButton151,2);
            Settings151.Margin=new Thickness(7,0,0,0);
            var customize=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center,
                HorizontalAlignment=HorizontalAlignment.Center};
            settingsIcon151.Margin=new Thickness(0,0,6,0);
            customize.Children.Add(settingsIcon151);
            customize.Children.Add(settingsText151);
            Settings151.Content=new Viewbox{Child=customize,StretchDirection=StretchDirection.DownOnly,Margin=new Thickness(4,0,4,0)};
            Settings151.Width=94;
            Settings151.Click+=delegate{HeaderAction151(Settings151);};
            FpsButton151.PreviewKeyDown+=HeaderPress151;
            Settings151.PreviewKeyDown+=HeaderPress151;
            Root.PreviewKeyUp+=(sender,e)=>{
                if(confirming151&&IsAccept151(e.Key,e.OriginalKey)){confirming151=false;e.Handled=true;}
            };
            Add(header,Settings151,3);
            settingsPanel151.Content=settingsBody151;
            settingsPanel151.Visibility=Visibility.Collapsed;
            Add(Root,settingsPanel151,0,1);
            var title=settingsTitle151;
            Col(title);Col(title,0);
            var label=Text("Personalizar",19);
            label.FontWeight=Windows.UI.Text.FontWeights.Bold;
            Add(title,label,0);
            var reset=Text("Mostrar todo",12);
            reset.HorizontalAlignment=HorizontalAlignment.Center;reset.Foreground=Ink(0xa9e7ff);
            Reset151.Content=reset;Reset151.Width=103;Reset151.Height=31;
            Reset151.Background=Glass(0x93c9ff,24);
            Reset151.Click+=delegate{ChangeVisibility151(null);};
            Add(title,Reset151,1);settingsBody151.Children.Add(title);
            BuildFpsSettings151();
            var prompt=panelPrompt151;
            prompt.Margin=new Thickness(2,12,0,5);
            settingsBody151.Children.Add(prompt);
            settingsBody151.Children.Add(switches151);
            Root.AddHandler(UIElement.KeyDownEvent,new KeyEventHandler((s,e)=>{
                if(SettingsBack151(e.Key))e.Handled=true;
            }),true);
        }
        // Game Bar may deliver the Xbox A key directly or translate it to
        // Enter/Space. Own the gesture only on these two controls, including
        // release after focus moves into the settings page.
        bool confirming151;
        static bool IsAccept151(VirtualKey key,VirtualKey original){
            return key==VirtualKey.GamepadA||original==VirtualKey.GamepadA||key==VirtualKey.Enter||key==VirtualKey.Space;
        }
        void HeaderPress151(object sender,KeyRoutedEventArgs e){
            if(HeaderKey151((Button)sender,e.Key,e.OriginalKey,e.KeyStatus.WasKeyDown))e.Handled=true;
        }
        internal bool HeaderKey151(Button button,VirtualKey key,VirtualKey original,bool held){
            if(!IsAccept151(key,original)||(button!=Settings151&&button!=FpsButton151)||!button.IsEnabled)return false;
            confirming151=true;
            if(!held)HeaderAction151(button);
            return true;
        }
        void HeaderAction151(Button button){
            if(button==Settings151)ShowSettings151(!settingsOpen151);
            else if(button==FpsButton151)SendFps151(toggle:true);
        }
        internal bool SettingsBack151(VirtualKey key){
            if(!settingsOpen151)return false;
            if(key!=VirtualKey.GoBack&&key!=VirtualKey.GamepadB&&key!=VirtualKey.Back&&key!=VirtualKey.Escape)return false;
            if(expanded151!=null){string previous=expanded151;ExpandGroup151(null);Expand151[previous].Focus(FocusState.Programmatic);}
            else ShowSettings151(false);
            return true;
        }
        void ShowSettings151(bool open){
            if(open){
                if(audioOpen)ShowAudio113(false);
                if(monitorOpen145)ShowMonitor145(false);
                settingsOpen151=true;
                RebuildVisibility151();
            }else{settingsOpen151=false;expanded151=null;}
            SetDashboard151(!open);
            settingsPanel151.Visibility=When151(open);
            StyleFps151();
            if(open){
                settingsPanel151.ChangeView(null,0,null,true);
                Reveal67(settingsCard151,1);
                settingsPanel151.UpdateLayout();
                var initial=connected151?Placements151[Math.Max(0,Array.IndexOf(corners151,corner151))]:Reset151;
                if(!initial.Focus(FocusState.Keyboard))Settings151.Focus(FocusState.Keyboard);
            }else{
                Settings151.Focus(FocusState.Programmatic);
                Reveal67(home151,-1);
            }
            if(open)SettingsRoute151();
            if(!open)Route151();
        }
        void SettingsRoute151(){
            Settings151.XYFocusLeft=connected151?FpsButton151:null;
            FpsButton151.XYFocusRight=Settings151;
            Settings151.XYFocusDown=Reset151;
            Reset151.XYFocusUp=Settings151;
            FpsButton151.XYFocusDown=Placements151[0];
            if(!PreferenceKeys151.ContainsKey("stats"))return;
            var first=PreferenceKeys151["stats"];
            Reset151.XYFocusDown=connected151?Sizes151[2]:first;
            for(int i=0;i<4;i++){
                var b=Placements151[i];
                b.XYFocusUp=i<2?FpsButton151:Placements151[i-2];
                b.XYFocusDown=i<2?Placements151[i+2]:first;
                b.XYFocusLeft=i%2==1?Placements151[i-1]:null;
                b.XYFocusRight=i%2==0?Placements151[i+1]:i==1?Sizes151[0]:Swatches151[0];
            }
            for(int i=0;i<3;i++){
                Sizes151[i].XYFocusUp=Reset151;
                Sizes151[i].XYFocusDown=Swatches151[i*2];
            }
            Sizes151[0].XYFocusLeft=Placements151[1];
            Swatches151[0].XYFocusLeft=Placements151[3];
            for(int i=0;i<6;i++){
                Swatches151[i].XYFocusUp=Sizes151[i/2];
                Swatches151[i].XYFocusDown=i<4?first:Expand151["stats"];
            }
        }
        readonly Grid settingsCard151=new Grid();
        void BuildFpsSettings151(){
            var card=swatchCard151;
            card.CornerRadius=new CornerRadius(14);card.Background=Prism(0x1a3645,0x162638,0x272241);
            card.BorderThickness=new Thickness(1);card.BorderBrush=Blend(0x30535c,0x443b69);
            card.Child=settingsCard151;
            settingsBody151.Children.Add(card);
            var stack=new StackPanel();
            settingsCard151.Children.Add(stack);
            var head=Text("Contador de FPS",14);
            head.Foreground=Ink(0x9affea);
            stack.Children.Add(head);
            fpsHelp151.TextWrapping=TextWrapping.Wrap;
            fpsHelp151.Margin=new Thickness(0,2,0,8);
            AutomationProperties.SetLiveSetting(fpsHelp151,Windows.UI.Xaml.Automation.Peers.AutomationLiveSetting.Polite);
            stack.Children.Add(fpsHelp151);
            var adjust=new Grid();
            Col(adjust,1.11);Col(adjust,1.65);
            stack.Children.Add(adjust);
            var demo=new Grid();
            Add(adjust,new Border{CornerRadius=new CornerRadius(10),Child=demo,Background=Ink(0x08111e),
                BorderThickness=new Thickness(1),BorderBrush=Glass(0x91cadb,102),Margin=new Thickness(0,1,10,0)},0);
            demo.Children.Add(Contour67(light,8,.34));
            var edges=new Grid();SetColumns151(edges,2,2);
            demo.Children.Add(edges);
            preview151.IsHitTestVisible=false;preview151.Margin=new Thickness(7,3,7,3);
            preview151.FontWeight=Windows.UI.Text.FontWeights.Bold;
            demo.Children.Add(preview151);
            for(int i=0;i<4;i++){
                int k=i;
                var b=Placements151[i]=AudioButton(placements151[i],5+i);
                b.Margin=new Thickness(2);
                var arrow=AudioGlyph("\uE70D",12);
                arrow.RenderTransformOrigin=new Point(.5,.5);
                arrow.RenderTransform=new RotateTransform{Angle=i==0?135:i==1?225:i==2?45:-45};
                b.Content=arrow;
                b.Click+=delegate{SendFps151(corner:corners151[k]);};
                Add(edges,b,i%2,i/2);
            }
            var right=new StackPanel(); Add(adjust,right,1);
            var sub=Text("Tamaño",11);sub.Foreground=Ink(0xc4d2e9);right.Children.Add(sub);
            var scale=new Grid{Height=32,Margin=new Thickness(-2,1,-2,5)};
            SetColumns151(scale,3,1);right.Children.Add(scale);
            for(int i=0;i<3;i++){
                int n=sizes151[i];
                var b=Sizes151[i]=AudioButton(n+" puntos",10+i);
                b.Margin=new Thickness(2,1,2,1);
                var text=Text(n.ToString(),13);text.HorizontalAlignment=HorizontalAlignment.Center;
                b.Content=text;
                b.Click+=delegate{SendFps151(size:n);};
                Add(scale,b,i);
            }
            var ink=Text("Color",11);ink.Foreground=Ink(0xc4d2e9);right.Children.Add(ink);
            var colors=new Grid{Height=32};
            SetColumns151(colors,6,1);right.Children.Add(colors);
            for(int i=0;i<6;i++){
                string color=colors151[i];
                var b=Swatches151[i]=AudioButton(colorNames151[i],14+i);
                var tick=AudioGlyph("\uE73E",12);tick.Foreground=Ink(0x0a1522);
                var fill=new Border{CornerRadius=new CornerRadius(10),Width=19,Height=19,Background=Ink(Convert.ToInt32(color,16)),Child=tick};
                b.Content=fill;
                b.Click+=delegate{SendFps151(color:color);};
                Add(colors,b,i);
            }
        }

        void RebuildVisibility151(){
            Visibility old=switches151.Visibility;
            switches151.Visibility=Visibility.Collapsed;
            switches151.Children.Clear();checks151.Clear();PreferenceKeys151.Clear();itemGroups151.Clear();Expand151.Clear();
            Group151("stats","Rendimiento");
            for(int i=0;i<order151.Length;i++){
                int id=order151[i];Item151("stats","r"+id,smallNames151[id],i,3);
            }
            Group151("lights","Iluminación");
            for(int k=0;k<13;k++){
                string key=k<10?"c"+k:"l"+(k-10);
                Item151("lights",key,Names[k],k,2);
            }
            Group151("pads","Mando");
            for(int k=0;k<4;k++)Item151("pads","p"+k,PadNames[k],k,2);
            Group151("audio","Audio");
            for(int k=0;k<choices.Count;k++)Item151("audio","a-"+choices[k].Id,choices[k].Name,k,2);
            if(choices.Count==0){
                var empty=Text("Abre Luma para ver las salidas disponibles.",12);
                empty.Margin=new Thickness(6,5,4,7);
                itemGroups151["audio"].Children.Add(empty);
            }
            LayoutSettings151();ExpandGroup151(expanded151);PaintVisibility151();
            switches151.Visibility=old;
            if(settingsOpen151)SettingsRoute151();
        }
        Button Toggle151(string key,string caption,bool group){
            var b=AudioButton("Mostrar "+caption,30+PreferenceKeys151.Count);
            PreferenceKeys151.Add(key,b);
            b.Margin=new Thickness(1,1,1,1);
            b.MinHeight=group?40:35;
            var grid=new Grid{Margin=new Thickness(9,2,5,2)};
            Col(grid,0);Col(grid);
            var mark=AudioGlyph("\uE73E",13);
            checks151.Add(key,mark);mark.Margin=new Thickness(0,0,7,0);
            Add(grid,mark,0);
            int swatch;
            int offset=1;
            if(key[0]=='c'&&Int32.TryParse(key.Substring(1),out swatch)&&swatch>=0&&swatch<10){
                grid.ColumnDefinitions.Insert(1,new ColumnDefinition{Width=GridLength.Auto});
                Add(grid,new Border{CornerRadius=new CornerRadius(4),Background=Lacquer67(Colors[swatch]),
                    Height=13,Width=13,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,6,0)},1);
                offset++;
            }
            var label=Text(caption,group?14:12);label.TextWrapping=TextWrapping.Wrap;Add(grid,label,offset);
            b.Content=grid;
            b.Click+=delegate{ChangeVisibility151(key);};
            return b;
        }
        void Group151(string key,string caption){
            var row=new Grid{Margin=new Thickness(0,0,0,3)};
            Col(row);Col(row,0);
            Add(row,Toggle151(key,caption,true),0);
            var b=AudioButton("Elegir elementos de "+caption,31+PreferenceKeys151.Count);
            b.Width=97;b.Margin=new Thickness(4,1,1,1);
            b.Background=Glass(0xa1b9ff,22);
            var label=Text("Elegir",12);label.HorizontalAlignment=HorizontalAlignment.Center;
            b.Content=label;
            b.Click+=delegate{ ExpandGroup151(expanded151==key?null:key);};
            Expand151.Add(key,b);Add(row,b,1);
            preferenceRows151[Array.IndexOf(groupNames151,key)]=row;
            switches151.Children.Add(row);
            var items=new Grid{Margin=new Thickness(5,0,0,8)};
            itemGroups151.Add(key,items);switches151.Children.Add(items);
        }
        void Item151(string key,string token,string caption,int i,int columns){
            var g=itemGroups151[key];
            if(i==0)SetColumns151(g,columns,0);
            if(i%columns==0)g.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
            var b=Toggle151(token,caption,false);
            Add(g,b,i%columns,i/columns);
        }
        void ExpandGroup151(string key){
            expanded151=key;
            foreach(var pair in Expand151){
                bool active=pair.Key==key;
                Disclosure151(pair.Value,active);
                itemGroups151[pair.Key].Visibility=When151(active);
                AutomationProperties.SetItemStatus(pair.Value,active?"Abierto":"Cerrado");
            }
            if(key!=null){
                var tray=itemGroups151[key];
                Reveal67(tray,1);
                tray.UpdateLayout();
                if(tray.Children.Count>0)tray.Children[0].StartBringIntoView();
            }
        }
        void PaintVisibility151(){
            foreach(var pair in PreferenceKeys151){
                var mark=checks151[pair.Key];
                bool on=!hidden151.Contains(pair.Key);
                mark.Glyph=on?"\uE73E":"\uE739";
                mark.Foreground=Ink(on?panelSecond:0x96a3ba);
                pair.Value.Background=Glass(on?panelSecond:0xb4bce7,on?31:10);
                AutomationProperties.SetItemStatus(pair.Value,on?"Visible":"Oculto");
            }
        }
        void Disclosure151(Button b,bool active){
            var label=(TextBlock)b.Content;
            label.FontFamily=new FontFamily(compactPreferences151?"Segoe MDL2 Assets":"Segoe UI");
            label.Text=compactPreferences151?(active?"\uE70E":"\uE70D"):(active?"Ocultar lista":"Elegir");
        }
        void LayoutSettings151(){
            if(Expand151.Count!=4)return;
            int columns=compactPreferences151?2:1;
            switches151.ColumnDefinitions.Clear();switches151.RowDefinitions.Clear();
            for(int i=0;i<columns;i++)Col(switches151);
            for(int j=0;j<8/columns;j++)switches151.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
            for(int i=0;i<4;i++){
                string key=groupNames151[i];
                var b=Expand151[key];
                b.Width=compactPreferences151?34:97;
                Disclosure151(b,expanded151==key);
                PreferenceKeys151[key].MinHeight=compactPreferences151?34:40;
                var row=preferenceRows151[i];
                Slot151(row,i%columns,2*(i/columns));
                row.Margin=new Thickness(0,0,compactPreferences151?3:0,3);
                Slot151(itemGroups151[key],0,2*(i/columns)+1);
                Grid.SetColumnSpan(itemGroups151[key],columns);
            }
        }
        void ResizeSettings151(double width,double height){
            compactPreferences151=height<490;
            int spacing=compactPreferences151?3:9;
            settingsBody151.Margin=new Thickness(3,spacing/2,3,spacing/2);
            settingsTitle151.Margin=new Thickness(2,0,2,spacing);
            swatchCard151.Padding=new Thickness(11,spacing+1,11,spacing+1);
            swatchCard151.Margin=new Thickness(0,0,0,compactPreferences151?5:0);
            panelPrompt151.Visibility=When151(!compactPreferences151);
            fpsHelp151.Margin=new Thickness(0,2,0,spacing);
            LayoutSettings151();
            FpsButton151.MaxHeight=Settings151.MaxHeight=height<210?30:35;
            FpsButton151.Width=width<385?98:112;
            Settings151.Width=width<385?79:94;
            settingsText151.FontSize=width<385?12:13;
            fpsTitle151.FontSize=width<385?12:13;
        }
        string FpsData151(bool on,string corner,string color,int size){
            return (on?"1 ":"0 ")+corner+" "+color+" "+size.ToString(CultureInfo.InvariantCulture);
        }
        void SendFps151(bool toggle=false,string corner=null,string color=null,int size=0){
            if(!connected151)return;
            // Edits can be faster than the desktop heartbeat. Merge against the
            // last requested values, but light up only confirmed selections.
            string[] pending=waiting151?wanted151.Split(' '):null;
            bool on=pending==null?fpsOn151:pending[0]=="1";
            if(toggle)on=!on;
            if(corner==null)corner=pending==null?corner151:pending[1];
            if(color==null)color=pending==null?color151:pending[2];
            if(size==0)size=pending==null?size151:Int32.Parse(pending[3],CultureInfo.InvariantCulture);
            try{
                sent151=DateTime.UtcNow;
                wanted151=FpsData151(on,corner,color,size);
                Write151(fpsCommand151,sent151.Ticks.ToString(CultureInfo.InvariantCulture)+" "+wanted151);
                waiting151=true;failed151=false;
            }catch(Exception ex)when(ex is IOException||ex is UnauthorizedAccessException){waiting151=false;failed151=true;}
            StyleFps151();
        }
        internal static bool ParseFps151(string data,long now){
            if(String.IsNullOrEmpty(data)||data.Length>70)return false;
            string[] f=data.Split(' ');
            long ticks;int rgb;
            if(f.Length!=5||!Int64.TryParse(f[0],NumberStyles.None,CultureInfo.InvariantCulture,out ticks)||
                ticks>now+TimeSpan.TicksPerSecond*2||ticks<now-TimeSpan.TicksPerSecond*10||
                (f[1]!="0"&&f[1]!="1")||Array.IndexOf(corners151,f[2])<0||
                f[3].Length!=6||!Int32.TryParse(f[3],NumberStyles.AllowHexSpecifier,CultureInfo.InvariantCulture,out rgb)||
                (f[4]!="16"&&f[4]!="24"&&f[4]!="32"))return false;
            return true;
        }
        static readonly string[] sources151={"off","live","idle","missing","starting","running","failed","blocked","consent"};
        string ReadSensor151(DateTime now){
            try{
                if(!PlainFile151(new FileInfo(fpsInfo151),48))return "";
                var fields=File.ReadAllText(fpsInfo151).Split(' ');
                long stamp;
                if(fields.Length==2&&Int64.TryParse(fields[0],NumberStyles.None,CultureInfo.InvariantCulture,out stamp)&&
                   stamp>=now.Ticks-10*TimeSpan.TicksPerSecond&&stamp<=now.Ticks+2*TimeSpan.TicksPerSecond&&
                   Array.IndexOf(sources151,fields[1])>=0)return fields[1];
            }catch(IOException){}catch(UnauthorizedAccessException){}
            return "";
        }
        void PollFps151(){
            var now=DateTime.UtcNow;
            var status=ReadSensor151(now);
            if(status!=sensor151){sensor151=status;DescribeFps151();}
            if(waiting151&&(now-sent151).TotalSeconds>=4){
                waiting151=false;failed151=true;StyleFps151();
            }
            try{
                var f=new FileInfo(fpsState151);
                if(PlainFile151(f,70)){
                    bool fresh=lastState151>now.AddSeconds(-10)&&lastState151<now.AddSeconds(2);
                    if(connected151&&fresh&&f.LastWriteTimeUtc==stamp151)return;
                    string data=File.ReadAllText(fpsState151);
                    if(ParseFps151(data,now.Ticks)){
                        string[] fields=data.Split(' ');
                        lastState151=new DateTime(Int64.Parse(fields[0],CultureInfo.InvariantCulture),DateTimeKind.Utc);
                        stamp151=f.LastWriteTimeUtc;
                        string response=data.Substring(fields[0].Length+1);
                        bool confirmed=waiting151&&lastState151>=sent151&&response==wanted151;
                        bool changed=!connected151||confirmed||response!=FpsData151(fpsOn151,corner151,color151,size151);
                        connected151=true;
                        fpsOn151=fields[1]=="1";corner151=fields[2];color151=fields[3].ToUpperInvariant();
                        size151=Int32.Parse(fields[4],CultureInfo.InvariantCulture);
                        if(confirmed){waiting151=false;failed151=false;}
                        if(changed)StyleFps151();
                        return;
                    }
                }
            }catch(IOException){}catch(UnauthorizedAccessException){}
            if(connected151){
                connected151=false;waiting151=false;failed151=false;StyleFps151();
            }
        }
        DateTime stamp151;
        void DescribeFps151(){
            string note="Sin lectura",help="En espera de FPS de la ventana activa.";
            bool warning=false;
            switch(sensor151){
                case "running":note="Espera juego";help="RTSS activo. Vuelve al juego para medir.";break;
                case "live":note="En vivo";help="Midiendo los FPS de la ventana activa.";break;
                case "starting":note="Iniciando";help="Abriendo RTSS. Revisa el aviso de Windows.";break;
                case "missing":note="Falta RTSS";help="RTSS no instalado. Se requiere telemetría del juego.";warning=true;break;
                case "consent":note="Sin permiso";help="Windows no autorizó RTSS. Apaga y activa FPS para reintentar.";warning=true;break;
                case "blocked":note="Verificar RTSS";help="No se pudo verificar la firma de RTSS.";warning=true;break;
                case "failed":note="Error de RTSS";help="No se abrió RTSS. Apaga y activa FPS para reintentar.";warning=true;break;
                case "idle":help="Abre RTSS o un juego con telemetría.";break;
            }
            bool on=connected151&&fpsOn151&&!waiting151&&!failed151;
            fpsNote151.Visibility=When151(on);
            fpsNote151.Text=on?note:"";
            fpsNote151.Foreground=Ink(warning?0xffcc80:0xb8e7e3);
            fpsHelp151.Text=!connected151?"Abre Luma para personalizar el contador.":failed151?"Sin respuesta. Vuelve a intentarlo.":waiting151?"Aplicando…":
                fpsOn151?help:"Elige una esquina y activa FPS arriba.";
            fpsHelp151.Foreground=Ink(failed151||on&&warning?0xffbd77:0xc3d2e8);
            AutomationProperties.SetHelpText(FpsButton151,fpsHelp151.Text);
        }
        void StyleFps151(){
            bool lit=connected151&&fpsOn151;
            fpsBox151.Background=Blend(Tint62(panelSecond,panelBase,lit?35:12),Tint62(panelAccent,panelBase,16));
            fpsBox151.BorderBrush=Glass(lit?panelSecond:panelAccent,lit?221:112);
            FpsButton151.IsEnabled=connected151;
            fpsTitle151.Text=!connected151?"FPS · —":waiting151?"FPS · …":failed151?"FPS · !":fpsOn151?"FPS · Sí":"FPS · No";
            fpsIcon151.Foreground=Ink(lit?panelSecond:0xd2d7ed);
            string title=!connected151?"Abre Luma para activar el contador":fpsOn151?"Ocultar contador de FPS":"Mostrar contador de FPS";
            AutomationProperties.SetName(FpsButton151,title);
            AutomationProperties.SetItemStatus(FpsButton151,!connected151?"Sin conexión":waiting151?"Aplicando":failed151?"Reintentar":fpsOn151?"Activo":"Apagado");
            ToolTipService.SetToolTip(FpsButton151,title);
            Settings151.Background=Glass(settingsOpen151?panelSecond:0xbaaaff,settingsOpen151?53:23);
            settingsIcon151.Glyph=settingsOpen151?"\uE73E":"\uE9E9";
            settingsText151.Text=settingsOpen151?"Listo":"Ajustes";
            AutomationProperties.SetName(Settings151,settingsOpen151?"Listo":"Personalizar panel y contador de FPS");
            ToolTipService.SetToolTip(Settings151,settingsOpen151?"Listo":"Personalizar");
            DescribeFps151();
            preview151.Foreground=Ink(Convert.ToInt32(color151,16));
            preview151.HorizontalAlignment=corner151[1]=='l'?HorizontalAlignment.Left:HorizontalAlignment.Right;
            preview151.VerticalAlignment=corner151[0]=='t'?VerticalAlignment.Top:VerticalAlignment.Bottom;
            preview151.FontSize=size151*.7;
            for(int i=0;i<4;i++){
                bool on=corners151[i]==corner151;
                ((FontIcon)Placements151[i].Content).Opacity=on?0:.76;
                Placements151[i].Background=Glass(panelSecond,on?42:8);
                MarkSelection151(Placements151[i],on);
            }
            for(int i=0;i<3;i++){
                bool on=sizes151[i]==size151;
                Sizes151[i].Background=Glass(panelSecond,on?66:13);
                MarkSelection151(Sizes151[i],on);
            }
            for(int i=0;i<6;i++){
                bool on=colors151[i]==color151;
                ((Border)Swatches151[i].Content).Child.Opacity=on?1:0;
                MarkSelection151(Swatches151[i],on);
            }
            if(initialized151&&!settingsOpen151&&!audioOpen&&!monitorOpen145)Route151();
            if(settingsOpen151)SettingsRoute151();
        }
        void MarkSelection151(Button b,bool on){
            b.IsEnabled=connected151;
            AutomationProperties.SetItemStatus(b,on?"Elegido":"");
        }
    }
}
