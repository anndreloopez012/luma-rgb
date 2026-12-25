using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;
using Keys=System.Windows.Forms.Keys;

internal sealed partial class ClassicReader {
    // Keep the actual control, its controller route and navigation guards under test.
    // The reserved .invalid origin exists only in this process. The handler fulfils
    // every request in memory and a resolver rule also prevents external lookups.
    internal sealed class OfflinePage {
        internal const string Origin="https://catalogue.invalid";
        internal const string Flags="--disable-background-networking --disable-component-update --disable-sync --no-first-run "+
            "--host-resolver-rules=\"MAP * ~NOTFOUND\" --disable-quic --proxy-server=127.0.0.1:0";
        internal readonly string Profile;
        readonly string rootFolder;
        internal Exception Error;
        internal int Rendered;
        internal OfflinePage(){
            var dir=new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            while(dir!=null&&!dir.Name.Equals("build",StringComparison.OrdinalIgnoreCase))dir=dir.Parent;
            if(dir==null||!NativeLibrary159.LocalFolder(dir.FullName))throw new IOException("Prueba disponible solo en build");
            var root=dir.FullName;
            foreach(var part in new[]{"review161","reader"}){
                root=Path.Combine(root,part);
                Directory.CreateDirectory(root);
                if(!NativeLibrary159.LocalFolder(root))throw new IOException("Ubicación de prueba no disponible");
            }
            rootFolder=root;
            Profile=Path.Combine(root,"reader-"+Guid.NewGuid().ToString("N"));
            if(Directory.Exists(Profile)||File.Exists(Profile))throw new IOException("Carpeta de prueba ocupada");
        }
        static bool SafeTree(DirectoryInfo dir){
            if(!NativeLibrary159.LocalFolder(dir.FullName))return false;
            foreach(var item in dir.EnumerateFileSystemInfos()){
                if((item.Attributes&FileAttributes.ReparsePoint)!=0)return false;
                var sub=item as DirectoryInfo;
                if(sub!=null&&!SafeTree(sub))return false;
            }
            return true;
        }
        internal bool Cleanup(){
            var dir=new DirectoryInfo(Profile);
            if(!dir.Exists)return true;
            Guid unique;
            if(!String.Equals(dir.Parent.FullName,rootFolder,StringComparison.OrdinalIgnoreCase)||
               !dir.Name.StartsWith("reader-",StringComparison.Ordinal)||!Guid.TryParseExact(dir.Name.Substring(7),"N",out unique)||
               !SafeTree(dir))return false;
            dir.Delete(true);
            return true;
        }
        internal bool AllowedUrl(string url){
            return url!=null&&url.StartsWith(Origin+"/",StringComparison.Ordinal)&&
                Allowed("https://www.gog.com"+url.Substring(Origin.Length),"www.gog.com");
        }
        internal CoreWebView2WebResourceResponse Reply(CoreWebView2Environment env,string url){
            if(url=="https://images.steamusercontent.com/ugc/123/demo/"){
                var image=Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAOakS0kAAAAASUVORK5CYII=");
                return env.CreateWebResourceResponse(new MemoryStream(image),200,"OK","Content-Type: image/png");
            }
            string name;
            if(url==Origin+"/games")name="Catálogo";
            else if(url==Origin+"/games/demo") name="Ficha";
            else return env.CreateWebResourceResponse(null,404,"Not found","");
            Rendered++;
            var html="<!doctype html><html lang='es'><head><meta charset='utf-8'><title>"+name+"</title>"+
                "<style>body{margin:64px;background:#06101b;color:white;font:32px 'Segoe UI';height:3000px}"+
                "a{color:#65ffe0;padding:10px;margin-right:18px}h1{font-weight:500}</style></head>"+
                "<body><h1>"+name+"</h1><a hidden href='/invisible'>Oculto</a>"+
                "<a id='demo' href='/games/demo'>Ficha de prueba</a><a id='pay' href='/checkout'>Pago</a>"+
                "<a id='file' href='/demo.zip'>Descarga</a><a id='other' href='https://other.invalid/'>Otro sitio</a></body></html>";
            return env.CreateWebResourceResponse(new MemoryStream(Encoding.UTF8.GetBytes(html)),200,"OK",
                "Content-Type: text/html; charset=utf-8\r\nCache-Control: no-store");
        }
        internal async Task Wait(Func<bool> ready,string label){
            for(int n=0;n<250;n++){
                if(Error!=null)throw new InvalidOperationException("Iniciar WebView2",Error);
                if(ready())return;
                await Task.Delay(35);
            }
            throw new TimeoutException(label);
        }
    }

    static void Verify(bool condition,string what){if(!condition)throw new InvalidOperationException(what);}
    async Task Step(Keys key){
        Input(key);
        await offline.Wait(()=>!busy,key.ToString());
    }
    async Task Dom(string test){
        Verify(await core.ExecuteScriptAsync("Boolean("+test+")")=="true",test);
    }
    async Task Page(string name){
        await offline.Wait(()=>core!=null&&core.DocumentTitle==name&&status.Text.Contains("Desplazar"),name);
        await Dom("document.body && document.querySelector('h1').getBoundingClientRect().width>100");
    }
    async Task Exercise(){
        await Page("Catálogo");
        Verify(core.Profile.IsInPrivateModeEnabled&&core.Profile.ProfilePath.StartsWith(offline.Profile+Path.DirectorySeparatorChar,
            StringComparison.OrdinalIgnoreCase),"Perfil temporal");
        var cfg=core.Settings;
        Verify(core.IsMuted&&!cfg.AreHostObjectsAllowed&&!cfg.IsWebMessageEnabled&&!cfg.IsPasswordAutosaveEnabled&&
            !cfg.IsGeneralAutofillEnabled&&!cfg.AreDevToolsEnabled&&!cfg.AreBrowserAcceleratorKeysEnabled,"Aislamiento");
        using(var capture=new MemoryStream()){
            await core.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,capture);
            capture.Position=0;
            using(var image=new System.Drawing.Bitmap(capture)){
                Verify(image.Width>=400&&image.Height>=200,"Superficie de lectura");
                var background=image.GetPixel(10,10);
                Verify(Math.Abs(background.R-6)+Math.Abs(background.G-16)+Math.Abs(background.B-27)<12,"Color del documento");
            }
        }
        await Step(Keys.Down);await Dom("window.scrollY>220");
        await Step(Keys.Up);await Dom("Math.abs(window.scrollY)<2");
        await Step(Keys.Right);await Dom("document.activeElement.id==='demo'");
        await Step(Keys.Left);await Dom("document.activeElement.id==='other'");
        await Step(Keys.A);Verify(status.Text.StartsWith("Selecciona"),"Cambio de sitio");
        await Step(Keys.Left);await Step(Keys.Enter);Verify(status.Text.StartsWith("Selecciona"),"Descarga");
        await Step(Keys.Left);await Step(Keys.A);Verify(status.Text.StartsWith("Selecciona"),"Pago");
        Verify(offline.Rendered==1,"Se abrió un enlace restringido");
        await Step(Keys.Left);await Step(Keys.A);await Page("Ficha");
        Verify(core.CanGoBack&&offline.Rendered==2,"Navegación interna");
        await Step(Keys.PageUp);await Page("Catálogo");
        await Step(Keys.PageDown);await Page("Ficha");
        await core.ExecuteScriptAsync("window.check=0;fetch('/test',{method:'POST'}).then(r=>window.check=r.status)");
        for(int n=0;n<50&&await core.ExecuteScriptAsync("window.check")=="0";n++)await Task.Delay(30);
        await Dom("window.check===403");
        core.Navigate(OfflinePage.Origin+"/account");
        await offline.Wait(()=>status.Text.StartsWith("Enlace fuera"),"Navegación de cuenta");
        Verify(core.Source==OfflinePage.Origin+"/games/demo","Permanecer en la ficha");
    }

    internal async Task CheckGuide(){
        await Page("Guía visual");
        Verify(!core.Settings.IsScriptEnabled&&!core.Settings.IsWebMessageEnabled,"Guía sin scripts ni mensajes del sitio");
        Verify(Target(guide.Url(true))&&!Target(guide.Url(false))&&!Target(guide.Url(true)+"&id=2")&&
            !Target(OfflinePage.Origin+"/games")&&!Target(OfflinePage.Origin+"/account"),"Destino fijo de la guía");
        await Dom("document.images.length===1 && !document.links.length && !document.scripts.length && document.querySelectorAll('h2').length===2");
        for(int n=0;n<30&&await core.ExecuteScriptAsync("document.images[0].naturalWidth")=="0";n++)await Task.Delay(50);
        await Dom("document.images[0].naturalWidth===1");
        const string first="Math.abs(document.querySelectorAll('h2')[0].getBoundingClientRect().top)<2";
        const string second="Math.abs(document.querySelectorAll('h2')[1].getBoundingClientRect().top)<2";
        const string image="Math.abs(document.images[0].getBoundingClientRect().top)<2";
        await Step(Keys.Down);await Dom("window.scrollY>200");
        await Step(Keys.PageDown);await Dom("window.scrollY>300&&"+second);
        await Step(Keys.PageUp);await Dom("window.scrollY<300&&"+first);
        // The same image becomes an actual illustration. It should now be a
        // stop between the headings, both with RB and on the return with LB.
        await core.ExecuteScriptAsync("document.images[0].style.cssText='width:120px;height:90px'");
        await Step(Keys.PageDown);await Dom(image);
        await Step(Keys.PageDown);await Dom(second);
        await Step(Keys.PageUp);await Dom(image);
        await Step(Keys.PageUp);await Dom(first);
        await Step(Keys.PageUp);await Dom("window.scrollY<2");
    }

    internal static int Smoke(){
        Verify(Check(),"Destinos del catálogo");
        var sample=new OfflinePage();
        var panel=new Grid();
        var win=new Window{ShowActivated=false,ShowInTaskbar=false,WindowStyle=WindowStyle.None,WindowStartupLocation=WindowStartupLocation.Manual,
            Top=-20000,Left=-20000,Width=1280,Height=720,Content=panel,Opacity=0};
        var frame=new DispatcherFrame();
        var guard=new DispatcherTimer{Interval=TimeSpan.FromSeconds(40)};
        int code=1,closedCount=0;
        guard.Tick+=delegate{Console.Error.WriteLine("Tiempo agotado en WebView2");frame.Continue=false;};
        ClassicReader reader=null;
        try{
            win.Show();
            guard.Start();
            win.Dispatcher.BeginInvoke(new Action(async ()=>{
                try{
                    reader=new ClassicReader(panel,OfflinePage.Origin+"/games",()=>{closedCount++;},sample);
                    await reader.Exercise();
                    reader.Input(Keys.B);reader.Input(Keys.B);
                    Verify(closedCount==1&&panel.Children.Count==0,"Regreso a la tienda");
                    await ClassicDetails.CheckGallery(panel,sample);
                    code=0;
                }catch(Exception ex){Console.Error.WriteLine(ex);}
                finally{frame.Continue=false;}
            }));
            Dispatcher.PushFrame(frame);
        }finally{
            guard.Stop();
            if(reader!=null)reader.Dispose();
            win.Close();
            for(int n=0;n<40;n++){
                try{
                    if(sample.Cleanup())break;
                }catch(IOException){}
                catch(UnauthorizedAccessException){}
                if(n==39){code=1;Console.Error.WriteLine("No se pudo limpiar el perfil temporal del lector");break;}
                System.Threading.Thread.Sleep(100);
            }
        }
        if(code==0)Console.WriteLine("OK · WebView2 local · tienda, guía ilustrada, controles, historial, restricciones y limpieza");
        return code;
    }
}
