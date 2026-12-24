using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;
using Entry=NativeLibrary159.Entry;
using Keys=System.Windows.Forms.Keys;
using Path=System.IO.Path;

// The only way to associate audio is a selection in this panel. No metadata
// lookup, default directory scan, bundled track or network playback.
internal sealed class ClassicMusic : IDisposable {
    const int Page=6;
    const string Default="background";
    static readonly byte[] Scope=Encoding.UTF8.GetBytes("Luma.Classic.Music.161");
    static readonly Brush Ice=Hue("#9BD8FF"),Mint=Hue("#65FFE0"),Frost=Hue("#C0D1E5"),
        White=Hue("#F7FBFF"),Ink=Hue("#09111D"),Pale=Hue("#95AEC7"),Peach=Hue("#FFD096");
    public sealed class Track {
        public string path;
        public long length,time;
    }
    public sealed class Preferences {
        public int volume=25;
        public bool mute;
        public Dictionary<string,Track> links=new Dictionary<string,Track>();
    }
    sealed class Choice {
        internal string path,label;
        internal bool folder;
    }
    readonly Grid host,screen=new Grid();
    readonly Action back;
    readonly Action<string> setLabel;
    readonly bool test;
    readonly string saved;
    readonly DispatcherTimer settle;

    readonly Stack<KeyValuePair<string,int>> positions=new Stack<KeyValuePair<string,int>>();
    readonly Preferences prefs;
    readonly StackPanel options=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
    readonly Image poster=new Image{Width=305,Height=428,Stretch=Stretch.UniformToFill};
    readonly RotateTransform spindle=new RotateTransform();
    TextBlock heading,status,subhead,bottom,notice,playing;
    Choice[] files;
    Entry game;
    MediaPlayer audio;
    string file,folder,slot,lastLabel="";
    int cursor,index,request;
    bool disposed,enabled=true,loading;
    internal bool Active{get;private set;}
    static SolidColorBrush Hue(string value){
        var b=new SolidColorBrush((Color)ColorConverter.ConvertFromString(value));b.Freeze();return b;
    }
    static string KeyOf(Entry item){return item==null?null:NativeLibrary159.NativeHash("music/"+item.id);}
    string Key{get{return KeyOf(game);}}
    bool Picker{get{return slot!=null;}}
    internal ClassicMusic(Grid host,Action back,Action<string> setLabel,string isolatedFolder,bool test){
        this.host=host;this.back=back;this.setLabel=setLabel;this.test=test;
        if(!test&&!String.IsNullOrWhiteSpace(isolatedFolder))
            saved=Path.Combine(isolatedFolder,"music161","choices.dat");
        prefs=Read();
        settle=new DispatcherTimer(DispatcherPriority.Background,host.Dispatcher){Interval=TimeSpan.FromMilliseconds(500)};
        settle.Tick+=Start;
        screen.Visibility=Visibility.Collapsed;host.Children.Add(screen);
        screen.PreviewMouseWheel+=Wheel;
    }

    Preferences Read(){
        try{
            if(!test&&saved!=null&&NativeLibrary159.LocalFile(saved,2<<20)){
                var buf=ProtectedData.Unprotect(Convert.FromBase64String(File.ReadAllText(saved)),Scope,DataProtectionScope.CurrentUser);
                var value=new JavaScriptSerializer().Deserialize<Preferences>(Encoding.UTF8.GetString(buf));
                if(value!=null&&value.links!=null&&value.volume>=0&&value.volume<=100)return value;
            }
        }catch{}
        return new Preferences();
    }
    bool Save(){
        if(test)return true;
        try{
            if(saved==null)return false;
            string directory=Path.GetDirectoryName(saved);
            string root=Path.GetDirectoryName(directory);
            if(!Directory.Exists(root)){
                if(!NativeLibrary159.LocalFolder(Path.GetDirectoryName(root)))return false;
                Directory.CreateDirectory(root);
            }
            if(!NativeLibrary159.LocalFolder(root))return false;
            Directory.CreateDirectory(directory);
            if(!NativeLibrary159.LocalFolder(directory)||File.Exists(saved)&&!NativeLibrary159.LocalFile(saved,2<<20))return false;
            string json=new JavaScriptSerializer().Serialize(prefs);
            byte[] bytes=ProtectedData.Protect(Encoding.UTF8.GetBytes(json),Scope,DataProtectionScope.CurrentUser);
            if(bytes.Length>1400000)return false;
            Smart115.Atomic(saved,Convert.ToBase64String(bytes));return true;
        }catch{return false;}
    }

    static bool AudioName(string path){
        string ext=Path.GetExtension(path).ToLowerInvariant();
        return ext==".mp3"||ext==".wav"||ext==".flac"||ext==".m4a";
    }
    // Reject shortcuts, playlists, remote URIs, renamed HTML and files that
    // changed on disk since they were chosen. Never open audio in test mode.
    static Track Inspect(string path){
        if(!NativeLibrary159.LocalFile(path,512L<<20)||!AudioName(path))return null;
        string extension=Path.GetExtension(path).ToLowerInvariant();
        byte[] b=new byte[16];
        using(var input=File.OpenRead(path))if(input.Read(b,0,b.Length)!=b.Length)return null;
        string head=Encoding.ASCII.GetString(b);
        bool valid=extension==".mp3"?(head.StartsWith("ID3",StringComparison.Ordinal)||(b[0]==255&&(b[1]&0xe6)==0xe2)):
            extension==".flac"?head.Substring(0,4)=="fLaC":
            extension==".wav"?head.Substring(0,4)=="RIFF"&&head.Substring(8,4)=="WAVE":
            head.Substring(4,4)=="ftyp"&&new[]{"M4A ","isom","mp42","mp41"}.Contains(head.Substring(8,4));
        if(!valid)return null;
        var info=new FileInfo(path);
        return new Track{path=path,length=info.Length,time=info.LastWriteTimeUtc.Ticks};
    }
    Track Lookup(string key){
        Track t;
        return key!=null&&prefs.links.TryGetValue(key,out t)?t:null;
    }
    static string Name(Track t){return t==null?"":Path.GetFileNameWithoutExtension(t.path);}
    Track Selected{get{return game==null?null:Lookup(Key)??Lookup(Default);}}
    bool Audible{get{return !test&&enabled&&!disposed&&!prefs.mute&&prefs.volume>0;}}
    internal void SetActive(bool value){
        if(disposed||enabled==value)return;
        enabled=value;Schedule();
    }
    internal void Select(Entry item){
        if(disposed||ReferenceEquals(game,item))return;
        if(Active&&Picker)DoneBrowsing();
        game=item;Schedule();
        if(Active){cursor=game==null?1:0;ShowPoster();Draw();}
    }
    void Schedule(){
        settle.Stop();
        var choice=Selected;
        if(!Audible||choice==null){Stop();return;}
        if(audio!=null&&String.Equals(file,choice.path,StringComparison.OrdinalIgnoreCase)){
            audio.Volume=prefs.volume/100.0;return;
        }
        Stop();settle.Start();
    }
    void Start(object sender,EventArgs e){
        settle.Stop();
        var choice=Selected;
        if(!Audible||choice==null)return;
        try{
            var disk=Inspect(choice.path);
            if(disk==null||disk.time!=choice.time||disk.length!=choice.length){Failed();return;}
            var uri=new Uri(disk.path,UriKind.Absolute);
            if(!uri.IsFile||uri.IsUnc){Failed();return;}
            audio=new MediaPlayer{Volume=prefs.volume/100.0};
            file=disk.path;
            audio.MediaOpened+=Opened;audio.MediaEnded+=Ended;audio.MediaFailed+=Error;
            audio.Open(uri);
        }catch{Failed();}
    }
    void Opened(object sender,EventArgs e){
        if(audio!=sender||!Audible)return;
        try{
            if(!audio.HasAudio||audio.HasVideo){Failed();return;}
            audio.Play();Label(Path.GetFileNameWithoutExtension(file));Spin(true);
        }catch{Failed();}
    }
    void Ended(object sender,EventArgs e){
        if(audio!=sender||!Audible)return;
        try{audio.Position=TimeSpan.Zero;audio.Play();}catch{Failed();}
    }
    void Error(object sender,ExceptionEventArgs e){if(audio==sender)Failed();}
    void Failed(){
        Stop();
        if(Active)Message("No se pudo leer esta pista. Vuelve a elegir el archivo.",true);
    }
    void Stop(){
        settle.Stop();
        var old=audio;audio=null;file=null;
        if(old!=null){
            old.MediaOpened-=Opened;old.MediaEnded-=Ended;old.MediaFailed-=Error;
            try{old.Close();}catch{}
        }
        Label("");Spin(false);
    }
    void Label(string name){
        if(lastLabel!=name&&setLabel!=null)setLabel(name);
        lastLabel=name;Playing();
    }

    internal void Open(Entry title){
        if(disposed)return;
        Close();Select(title);Active=true;cursor=game==null?1:0;
        host.Visibility=Visibility.Visible;screen.Visibility=Visibility.Visible;
        Layout();ShowPoster();Draw();Spin(lastLabel!="");
        if(Motion()){
            var move=new TranslateTransform();screen.RenderTransform=move;
            var ease=new CubicEase{EasingMode=EasingMode.EaseOut};
            move.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(23,0,TimeSpan.FromMilliseconds(245)){EasingFunction=ease,FillBehavior=FillBehavior.Stop});
            screen.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(0,1,TimeSpan.FromMilliseconds(230)){EasingFunction=ease,FillBehavior=FillBehavior.Stop});
        }
    }
    internal void Close(){
        if(!Active)return;
        Active=false;DoneBrowsing();Spin(false);
        screen.Visibility=Visibility.Collapsed;
        if(host.Children.Count==1)host.Visibility=Visibility.Collapsed;
        poster.Source=null;
    }
    void Exit(){
        if(Picker){DoneBrowsing();Draw();return;}
        Close();if(back!=null)back();
    }
    public void Dispose(){
        if(disposed)return;
        disposed=true;Close();Stop();settle.Tick-=Start;
        screen.PreviewMouseWheel-=Wheel;host.Children.Remove(screen);
    }
    void Toggle(){
        prefs.mute=!prefs.mute;
        if(!Save()){prefs.mute=!prefs.mute;Message("No se pudo guardar el cambio.",true);return;}
        Schedule();Draw();Message(prefs.mute?"Música silenciada.":"Música activada.",false);
    }
    void Volume(int level){
        int old=prefs.volume;bool muted=prefs.mute;
        prefs.volume=Math.Max(0,Math.Min(100,level));
        if(prefs.volume>0)prefs.mute=false;
        if(!Save()){prefs.volume=old;prefs.mute=muted;Message("No se pudo guardar el volumen.",true);return;}
        Schedule();Draw();
    }
    void Assign(string key,Track track){
        if(key==null)return;
        Track old=Lookup(key);if(track==null&&old==null)return;
        if(track==null)prefs.links.Remove(key);else prefs.links[key]=track;
        if(!Save()){
            if(old!=null)prefs.links[key]=old;else prefs.links.Remove(key);
            Message("No se pudo guardar la pista.",true);return;
        }
        DoneBrowsing();Schedule();Draw();
        Message(track==null?"Se quitó la asociación. Conservas el archivo.":prefs.mute||prefs.volume==0?
            "Pista guardada. El sonido está silenciado.":"Pista guardada en este equipo.",false);
    }

    // The picker enumerates just the directory the player opens, never any
    // children of that directory. No audio data is read until confirmation.
    static Choice[] ListFolder(string folder){
        var entries=new List<Choice>();
        if(folder==""){
            string music=Environment.GetFolderPath(Environment.SpecialFolder.MyMusic);
            if(NativeLibrary159.LocalFolder(music))entries.Add(new Choice{path=music,label="Mi música",folder=true});
            string home=Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if(NativeLibrary159.LocalFolder(home)){
                string downloads=Path.Combine(home,"Downloads");
                if(NativeLibrary159.LocalFolder(downloads))entries.Add(new Choice{path=downloads,label="Descargas",folder=true});
            }
            foreach(var drive in DriveInfo.GetDrives()){
                try{
                    if(drive.DriveType!=DriveType.Fixed&&drive.DriveType!=DriveType.Removable||!drive.IsReady)continue;
                    entries.Add(new Choice{path=drive.Name,label=drive.Name+"   "+drive.VolumeLabel,folder=true});
                }catch(IOException){}catch(UnauthorizedAccessException){}
            }
            return entries.ToArray();
        }else{
            if(!NativeLibrary159.LocalFolder(folder))throw new DirectoryNotFoundException();
            foreach(var file in new DirectoryInfo(folder).EnumerateFileSystemInfos()){
                try{
                    var attr=file.Attributes;
                    if((attr&(FileAttributes.ReparsePoint|FileAttributes.Hidden|FileAttributes.System))!=0)continue;
                    bool isDir=(attr&FileAttributes.Directory)!=0;
                    if(!isDir&&!AudioName(file.Name))continue;
                    entries.Add(new Choice{path=file.FullName,label=file.Name,folder=isDir});
                }catch(IOException){}catch(UnauthorizedAccessException){}
            }
        }
        return entries.OrderByDescending(row=>row.folder).ThenBy(row=>row.label,StringComparer.CurrentCultureIgnoreCase).ToArray();
    }
    async void Browse(string directory,int at){
        if(test||!Picker||!Active)return;
        int token=++request;
        loading=true;folder=directory;files=new Choice[0];index=0;Draw();
        try{
            var choices=await Task.Run(()=>ListFolder(directory));
            if(request!=token)return;
            files=choices;index=Math.Max(0,Math.Min(at,choices.Length-1));
        }catch{
            if(request!=token)return;
            loading=false;Draw();Message("No se puede abrir la carpeta. Pulsa B para volver.",true);return;
        }
        loading=false;Draw();
    }
    void Up(){
        if(!Picker||folder==""){Exit();return;}
        var parent=positions.Count==0?new KeyValuePair<string,int>("",0):positions.Pop();
        Browse(parent.Key,parent.Value);
    }
    void DoneBrowsing(){
        request++;folder="";files=null;slot=null;loading=false;positions.Clear();
    }
    void Accept(){
        if(Picker){
            if(loading||files.Length==0||test)return;
            var choice=files[index];
            if(choice.folder){positions.Push(new KeyValuePair<string,int>(folder,index));Browse(choice.path,0);return;}
            try{
                var track=Inspect(choice.path);
                if(track!=null){Assign(slot,track);return;}
            }catch{}
            Message("Elige un archivo local compatible de hasta 512 MB.",true);return;
        }
        if(cursor<2){
            if(test){Message("El selector está desactivado en la vista de prueba.",false);return;}
            slot=cursor==0?Key:Default;
            Browse("",0);
        }else if(cursor==2)Volume(prefs.volume==100?95:prefs.volume+5);
        else if(cursor==3)Toggle();
        else Exit();
    }
    void Wheel(object sender,MouseWheelEventArgs e){
        if(!Active)return;
        e.Handled=true;Input(e.Delta>0?Keys.Up:Keys.Down);
    }
    internal void Input(Keys key){
        if(!Active||disposed)return;
        if(key==Keys.Escape||key==Keys.B||key==Keys.Back){Up();return;}
        if(key==Keys.A||key==Keys.Enter||key==Keys.Space){Accept();return;}
        if(Picker){
            if(loading||files.Length==0)return;
            int delta=key==Keys.Up?-1:key==Keys.Down?1:key==Keys.PageDown||key==Keys.Right?Page:key==Keys.PageUp||key==Keys.Left?-Page:0;
            index=Math.Max(0,Math.Min(files.Length-1,index+delta));
            Draw();return;
        }
        if(key==Keys.Y){Toggle();return;}
        if((key==Keys.X||key==Keys.Delete)&&cursor<2){Assign(cursor==0?Key:Default,null);return;}
        if(key==Keys.Left||key==Keys.Right){
            cursor=2;Volume(prefs.volume+(key==Keys.Left?-5:5));return;
        }
        if(key==Keys.Down||key==Keys.Up){
            cursor=Math.Max(game==null?1:0,Math.Min(4,cursor+(key==Keys.Down?1:-1)));
            Draw();
        }
    }

    static TextBlock Text(string value,double size,Brush ink,bool bold=false){
        return new TextBlock{Text=value,FontSize=size,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,
            Foreground=ink,TextTrimming=TextTrimming.CharacterEllipsis,VerticalAlignment=VerticalAlignment.Center};
    }
    static TextBlock Mark(string value,double size,Brush ink){
        var b=Text(value,size,ink);b.FontFamily=new FontFamily("Segoe MDL2 Assets");return b;
    }
    static bool Motion(){return SystemParameters.ClientAreaAnimation&&!SystemParameters.HighContrast;}
    void Spin(bool on){
        DoubleAnimation turn=null;
        if(on&&Active&&Motion()){
            turn=new DoubleAnimation(0,360,TimeSpan.FromSeconds(15)){RepeatBehavior=RepeatBehavior.Forever};
            Timeline.SetDesiredFrameRate(turn,24);
        }
        spindle.BeginAnimation(RotateTransform.AngleProperty,turn);
    }
    void Message(string value,bool error){
        if(notice==null)return;
        notice.Text=value;notice.Foreground=error?Peach:Mint;
    }
    void Playing(){
        if(playing==null)return;
        status.Text=prefs.mute||prefs.volume==0?"SILENCIADO":lastLabel!=""?"SONANDO AHORA":"MÚSICA DE BIBLIOTECA";
        playing.Text=lastLabel!=""?lastLabel:Name(Selected);
        if(playing.Text=="")playing.Text="Sin pista asignada";
    }
    async void ShowPoster(){
        poster.Source=null;
        if(test||game==null)return;
        var requested=game;
        try{
            var picture=await Task.Run(()=>ClassicArt.Get(requested,"cover"));
            if(Active&&game==requested)poster.Source=picture;
        }catch{}
    }
    static void Put(Canvas canvas,UIElement part,double x,double y){
        Canvas.SetLeft(part,x);Canvas.SetTop(part,y);canvas.Children.Add(part);
    }

    void Layout(){
        if(screen.Children.Count!=0)return;
        screen.Background=Hue("#FB060B12");
        var outer=new Grid{Margin=new Thickness(78,55,78,45)};
        screen.Children.Add(outer);
        foreach(var h in new[]{96,0,66})outer.RowDefinitions.Add(new RowDefinition{Height=h==0?new GridLength(1,GridUnitType.Star):new GridLength(h)});
        var cap=new StackPanel{Orientation=Orientation.Horizontal};
        cap.Children.Add(Mark("\uE8D6",42,Mint));
        var caption=Text("Música",45,White,true);caption.Margin=new Thickness(20,0,0,0);cap.Children.Add(caption);
        outer.Children.Add(cap);
        var close=Text("B    Volver",27,Frost,true);close.HorizontalAlignment=HorizontalAlignment.Right;close.Cursor=Cursors.Hand;
        close.MouseLeftButtonUp+=delegate{Up();};outer.Children.Add(close);
        var body=new Grid{Margin=new Thickness(0,32,0,32)};
        body.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(640)});
        body.ColumnDefinitions.Add(new ColumnDefinition());
        Grid.SetRow(body,1);outer.Children.Add(body);
        var art=new Grid{ClipToBounds=true};
        var paint=new LinearGradientBrush(Color.FromRgb(19,48,65),Color.FromRgb(13,18,36),70);
        var frame=new Border{CornerRadius=new CornerRadius(30),Background=paint,Child=art};
        body.Children.Add(frame);
        var sleeve=new Canvas{Width=580,Height=450,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,0,125)};
        art.Children.Add(sleeve);
        var record=new Canvas{Width=418,Height=418,RenderTransform=spindle,RenderTransformOrigin=new Point(.5,.5)};
        Put(sleeve,record,158,16);
        for(int i=0;i<=34;i++){
            double inset=i*4.1;
            Put(record,new Ellipse{Width=418-inset*2,Height=418-inset*2,Stroke=i==0?Pale:Hue("#314054"),
                StrokeThickness=i==0?2:.85,Fill=i==0?Ink:null},inset,inset);
        }
        Put(record,new Ellipse{Width=132,Height=132,Fill=Mint},143,143);
        Put(record,new Ellipse{Width=26,Height=26,Fill=Ink},196,196);
        Put(record,new Ellipse{Width=10,Height=10,Fill=White},202,153);
        var jacket=new Grid{Width=305,Height=428,Clip=new RectangleGeometry(new Rect(0,0,305,428),19,19),
            Background=new LinearGradientBrush(Color.FromRgb(14,79,95),Color.FromRgb(48,25,85),62)};
        var glyph=Mark("\uE8D6",124,Mint);glyph.HorizontalAlignment=HorizontalAlignment.Center;
        jacket.Children.Add(glyph);jacket.Children.Add(poster);Put(sleeve,jacket,8,11);
        var now=new StackPanel{VerticalAlignment=VerticalAlignment.Bottom,Margin=new Thickness(39,0,39,48)};
        status=Text("",19,Mint,true);playing=Text("",31,White,true);playing.Margin=new Thickness(0,7,0,8);
        now.Children.Add(status);now.Children.Add(playing);
        title=Text("",23,Frost);now.Children.Add(title);art.Children.Add(now);
        var stack=new StackPanel{VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(67,0,0,0)};
        Grid.SetColumn(stack,1);body.Children.Add(stack);
        heading=Text("",35,White,true);subhead=Text("",23,Frost);subhead.Margin=new Thickness(0,7,0,22);
        stack.Children.Add(heading);stack.Children.Add(subhead);stack.Children.Add(options);
        notice=Text("",22,Mint);notice.Margin=new Thickness(0,16,0,0);notice.MinHeight=33;stack.Children.Add(notice);
        bottom=Text("",24,Frost,true);
        var line=new Border{BorderBrush=Hue("#274255"),BorderThickness=new Thickness(0,1,0,0),Child=bottom,Padding=new Thickness(0,10,0,0)};
        Grid.SetRow(line,2);outer.Children.Add(line);
    }
    TextBlock title;

    void Draw(){
        options.Children.Clear();Playing();Message("",false);
        title.Text=game==null?"Toda la biblioteca":game.name;
        if(Picker){
            heading.Text=slot==Default?"Elegir fondo de biblioteca":"Elegir pista para el juego";
            subhead.Text=folder==""?"Carpetas y discos de este equipo":folder;
            if(loading||files.Length==0){
                var info=Text(loading?"Leyendo carpeta…":"No hay pistas compatibles en esta carpeta.",26,White);
                info.Height=100;options.Children.Add(info);
            }else{
                int start=index/Page*Page;
                for(int i=start;i<Math.Min(files.Length,start+Page);i++){
                    var f=files[i];
                    Row(i,f.folder?"\uE8B7":"\uE8D6",f.label,"",f.folder?"Abrir":"Elegir",i==index);
                }
            }
            bottom.Text="A   Seleccionar       B   Subir un nivel       ←   →   Página       "+(files.Length>0?(index+1)+" / "+files.Length:"");
            if(!loading)Message("MP3, FLAC, WAV o M4A   ·   Hasta 512 MB   ·   Solo se guarda el vínculo.",false);
            return;
        }
        heading.Text="Sonido de las portadas";
        subhead.Text="Al detenerte en una portada, suena la pista de ese juego o el fondo elegido.";
        if(game!=null)Row(0,"\uE7FC",game.name,Name(Lookup(Key)),"Elegir",cursor==0);
        Row(1,"\uE8F1","Fondo de biblioteca",Name(Lookup(Default)),"Elegir",cursor==1);
        Row(2,"\uE767","Volumen de música","Solo para Luma",prefs.volume+" %",cursor==2);
        Row(3,prefs.mute?"\uE74F":"\uE767","Silenciar música","Los sonidos del mando se mantienen.",prefs.mute?"Sí":"No",cursor==3);
        Row(4,"\uE72B","Volver a la biblioteca","","B",cursor==4);
        bottom.Text="A   Elegir        ←   →   Volumen        Y   Silenciar        B   Volver"+
            (cursor<2&&Lookup(cursor==0?Key:Default)!=null?"        X   Quitar pista":"");
        Message("Elige archivos locales que tengas permiso para reproducir.",false);
    }
    void Row(int at,string glyph,string name,string hint,string action,bool on){
        if(!Picker&&at<2&&hint=="")hint=at==0?"Usar el fondo de biblioteca":"Sin música de fondo";
        var group=new Grid();
        group.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(62)});
        group.ColumnDefinitions.Add(new ColumnDefinition());
        group.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(144)});
        group.Children.Add(Mark(glyph,31,on?Mint:Ice));
        var labels=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
        labels.Children.Add(Text(name,27,White,true));
        if(!Picker&&at==2){
            var rail=new Grid{Height=8,Margin=new Thickness(0,13,0,4)};
            rail.Children.Add(new Border{Background=Hue("#365065"),CornerRadius=new CornerRadius(4)});
            var fill=new Border{Background=Mint,CornerRadius=new CornerRadius(4),RenderTransform=new ScaleTransform(prefs.volume/100.0,1)};
            rail.Children.Add(fill);labels.Children.Add(rail);
        }else if(hint!="")labels.Children.Add(Text(hint,21,Frost));
        Grid.SetColumn(labels,1);group.Children.Add(labels);
        var value=Text(action,23,on?Mint:Ice,true);value.HorizontalAlignment=HorizontalAlignment.Right;
        Grid.SetColumn(value,2);group.Children.Add(value);
        var card=new Border{Height=Picker?87:103,Padding=new Thickness(25,0,25,0),CornerRadius=new CornerRadius(17),
            Background=on?Hue("#123442"):Hue("#0F1E30"),BorderBrush=on?Mint:Hue("#293C4B"),BorderThickness=new Thickness(on?2.5:1),
            Margin=new Thickness(0,0,0,10),Child=group,Cursor=Cursors.Hand};
        AutomationProperties.SetName(card,name+" "+hint+" "+action);
        card.MouseLeftButtonUp+=delegate(object sender,MouseButtonEventArgs e){
            e.Handled=true;
            if(Picker)index=at;
            else{
                cursor=at;
                if(at==2){
                    double x=e.GetPosition(labels).X;
                    if(x>=0&&x<=labels.ActualWidth&&labels.ActualWidth>0){Volume((int)Math.Round(100*x/labels.ActualWidth));return;}
                }
            }
            Accept();
        };
        options.Children.Add(card);
        if(on&&Motion())card.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(.72,1,TimeSpan.FromMilliseconds(140)){FillBehavior=FillBehavior.Stop});
    }
}
