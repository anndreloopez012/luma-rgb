using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;

partial class Luz {
    internal static void CheckData156(Action<bool,string> check){
        check(GameData156.Read(IntPtr.Zero)==null,"Sin ventana no hay juego");
        var lib=new ConsoleLibrary80.Catalog();
        var steam=new ConsoleLibrary80.Entry{id=Guid.NewGuid().ToString(),installed=true,name="Juego",source="Steam",storeId="123"};
        var rom=new ConsoleLibrary80.Entry{id=Guid.NewGuid().ToString(),installed=true,name="Consola",source="Playnite",storeId="123"};
        string key=ConsoleLibrary80.Key(steam.id),otherKey=ConsoleLibrary80.Key(rom.id);
        lib.items.Add(key,steam);lib.items.Add(otherKey,rom);
        check(GameData156.Exact158(lib,new[]{otherKey},false,"")==null,"El GUID solo no adjudica una partida");
        check(GameData156.Exact158(lib,new[]{otherKey},true,"")==rom,"Un juego de emulador con recibo");
        check(GameData156.Exact158(lib,new[]{otherKey,key},true,"")==null,"Sesiones ambiguas sin coincidencia de tienda");
        check(GameData156.Exact158(lib,new[]{otherKey,key},true,"123")==steam,"El manifiesto distingue dos títulos");
        check(GameData156.Exact158(lib,null,false,"123")==steam,"Steam abierto fuera de Playnite");
        steam.downloading=true;check(GameData156.Exact158(lib,null,false,"123")==null,"No aplicar durante la instalación");steam.downloading=false;
        var fallback=GameData156.FromEntry158(steam,971,309);
        check(fallback!=null&&fallback.Revision<0&&fallback.SteamArt158&&fallback.id==steam.id,"Portada de respaldo desde la biblioteca");
        check(!GameData156.FromEntry158(rom,970,307).SteamArt158,"Sin arte de otra tienda");
        steam.storeId="123/../";check(!GameData156.FromEntry158(steam,971,309).SteamArt158,"Identificador de Steam inválido");
        using(var app=Process.GetCurrentProcess())
        using(var window=new Form()){
            var hwnd=window.Handle;
            long birth=app.StartTime.ToUniversalTime().Ticks;
            string suffix=String.Format(CultureInfo.InvariantCulture,"{0}.{1}",app.Id,birth);
            var data=new GameData156{
                id=Guid.NewGuid().ToString("D"),pid=app.Id,born=birth,title="  Mi juego 🎮  ",
                notes=new string('a',6001),description="Uno\r\nDos",guide="https://steamcommunity.com/app/35210/guides/",
                store="Steam",platform="PC",total=2,unlocked=1,started=birth,seconds=32,
                awards=new[]{new GameData156.Award156{name="Uno",description="Primer paso",unlocked=true,date="Hoy"},
                    new GameData156.Award156{name="Spoiler",description="Secreto",hidden=true,date="Ayer"}}
            };
            var serializer=new JavaScriptSerializer();
            var folderArt=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"LumaPC","Art156",suffix);
            data.logo=Path.Combine(folderArt,"logo.png");
            data.background=Path.Combine(folderArt,"background.png");
            data.awards[0].icon=Path.Combine(folderArt,"award-511.png");
            data.awards[1].icon=Path.Combine(folderArt,"award-1.png");
            data.manual="https://store.steampowered.com/manual/35210/";
            check(GameData156.Read(hwnd)==null,"No hay título sin señal de Playnite");
            using(var marker=new EventWaitHandle(true,EventResetMode.ManualReset,@"Local\Luma.Playnite155.Game."+suffix))
            using(var map=MemoryMappedFile.CreateNew(@"Local\Luma.Playnite156.Game."+suffix,262144))
            using(var view=map.CreateViewAccessor()){
                Action write=()=>{
                    var bytes=Encoding.UTF8.GetBytes(serializer.Serialize(data));
                    view.Write(0,1);view.Write(4,bytes.Length);view.WriteArray(8,bytes,0,bytes.Length);view.Write(0,2);
                };
                write();
                var got=GameData156.Read(hwnd);
                check(got!=null&&got.id==data.id&&got.title=="Mi juego 🎮"&&got.guide==data.guide&&
                    got.total==2&&got.unlocked==1&&got.started==birth&&got.seconds==32,"Información de la partida del proceso original");
                check(got!=null&&got.notes.Length==6000&&got.description=="Uno\nDos"&&got.awards.Length==2&&
                    got.awards[0].date=="Hoy"&&got.awards[1].name=="Logro oculto"&&got.awards[1].description==""&&
                    got.awards[1].date=="","Notas limitadas y logros ocultos sin pistas");
                check(got!=null&&got.Revision==2&&got.logo==data.logo&&got.background==data.background&&
                    got.manual==data.manual&&got.awards[0].icon==data.awards[0].icon&&got.awards[1].icon=="",
                    "Recursos de sesión, logros reordenados y manual de la misma aplicación");
                using(var request=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\Luma.Playnite156.Awards."+suffix)){
                    check(got!=null&&got.RequestIcons()&&request.WaitOne(0),"Los iconos solo se piden al abrir logros");
                    marker.Reset();check(!got.RequestIcons()&&!request.WaitOne(0),"No pedir imágenes sin sesión");marker.Set();
                }
                data.manual="https://cdn.akamai.steamstatic.com/steam/apps/35210/manuals/Manual_v2.es.pdf";
                data.background=Path.Combine(folderArt,"..","otro","background.png");
                data.logo=Path.Combine(folderArt+"1","logo.png");
                data.awards[0].icon=Path.Combine(folderArt,"award-512.png");
                write();got=GameData156.Read(hwnd);
                check(got!=null&&got.manual==data.manual&&got.logo==""&&got.background==""&&got.awards[0].icon=="",
                    "Ruta de otro proceso e índice de logro fuera de rango");
                data.manual="https://store.steampowered.com/manual/1/";
                data.background=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),@"Playnite\library\files\fixture.webp");
                write();got=GameData156.Read(hwnd);
                check(got!=null&&got.manual==""&&got.background==data.background,"Solo manual del mismo juego y WebP local");
                data.manual="https://cdn.akamai.steamstatic.com/steam/apps/35210/manuals/../Manual.pdf";
                write();got=GameData156.Read(hwnd);
                check(got!=null&&got.manual=="","Sin rutas relativas en manuales");
                marker.Reset();check(GameData156.Read(hwnd)==null,"La partida terminó");marker.Set();
                view.Write(0,3);check(GameData156.Read(hwnd)==null,"Revisión en curso");
                view.Write(0,0);check(GameData156.Read(hwnd)==null,"Revisión inicial");
                view.Write(0,4);view.Write(4,262137);check(GameData156.Read(hwnd)==null,"Cuerpo excesivo");
                view.Write(4,2);view.Write(8,(byte)0xff);check(GameData156.Read(hwnd)==null,"Datos incompletos");
                data.pid++;write();check(GameData156.Read(hwnd)==null,"PID diferente");data.pid--;
                data.born++;write();check(GameData156.Read(hwnd)==null,"PID reutilizado");data.born--;
                data.total=1;data.unlocked=2;data.awards=null;data.notes=null;data.store="Epic";
                data.cover=@"\\not-a-host\cover.jpg";data.seconds=-123;write();
                got=GameData156.Read(hwnd);
                check(got!=null&&got.guide==""&&got.cover==""&&got.notes==""&&got.total==-1&&got.unlocked==-1&&
                    got.awards.Length==0&&got.seconds==0,"Estado desconocido, portada remota y guía de otra tienda");
                data.store="Steam";data.guide+="?next=example";write();got=GameData156.Read(hwnd);
                check(got!=null&&got.guide=="","Guía con parámetros rechazada");
                data.id=Guid.Empty.ToString("D");write();check(GameData156.Read(hwnd)==null,"Juego sin identificador");
            }
        }
        string folder=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"LumaArt-"+Guid.NewGuid().ToString("N"))).FullName;
        string path=Path.Combine(folder,"portada.png");
        try{
            using(var img=new Bitmap(640,384)){
                using(var g=Graphics.FromImage(img))g.Clear(Color.Aquamarine);
                img.Save(path,ImageFormat.Png);
            }
            check(new GameData156{cover=path}.Artwork()==null,"Carátula externa a la biblioteca");
            var outside=new GameData156{background=path,logo=path};
            check(outside.Background()==null&&outside.Logo()==null&&outside.Icon(new GameData156.Award156{icon=path})==null&&outside.Icon(null)==null,
                "Sin fondo, logo o icono externo a la biblioteca y la sesión");
            check(GameData156.Picture(path,folder,144,144,144*144)==null,"Rechazar un icono de dimensiones excesivas");
            using(var logo=GameData156.Picture(path,folder,320,192,4000000))
                check(logo!=null&&logo.Width==320&&logo.Height==192,"Escala proporcional del logotipo");
            using(var backdrop=GameData156.Picture(path,folder,1600,900,28000000))
                check(backdrop!=null&&backdrop.Width==640&&backdrop.Height==384,"Fondo sin ampliación innecesaria");
            check(GameData156.Picture(path,folder+"-other")==null,"Carátula fuera de la raíz");
            using(var cover=GameData156.Picture(path,folder)){
                File.Delete(path);
                check(cover!=null&&cover.Width==512&&cover.GetPixel(40,20).ToArgb()==Color.Aquamarine.ToArgb(),"Copia sin bloquear el archivo");
            }
            File.WriteAllText(path,"Esta extensión no garantiza que sea una imagen.");
            check(GameData156.Picture(path,folder)==null,"Portada no válida");
        }finally{if(File.Exists(path))File.Delete(path);Directory.Delete(folder);}
    }
}
