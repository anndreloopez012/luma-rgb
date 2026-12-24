using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using Keys=System.Windows.Forms.Keys;

// An ephemeral reading surface for public store pages. No sign-in, downloads,
// native objects, page-to-host commands or protocol handoff.
internal sealed partial class ClassicReader:IDisposable {
    readonly Grid host;
    readonly Grid view=new Grid{Background=Brush("#07121E")};
    readonly TextBlock status=Label("",22,"#BCD4E6");
    readonly Action closed;
    readonly string site;
    readonly OfflinePage offline;
    readonly SteamGuide guide;
    bool Target(string url){
        if(guide!=null)return url==guide.Url(offline!=null);
        return offline==null?Allowed(url,site):offline.AllowedUrl(url);
    }
    WebView2CompositionControl web;
    CoreWebView2 core;
    bool done,busy;
    internal static bool Allowed(string url,string site){
        try{
            if(!ClassicStoreData.BrowseAllowed(url,site))return false;
            var uri=new Uri(url);
            if(uri.AbsolutePath.IndexOf('%')>=0){
                var part=Uri.UnescapeDataString(uri.AbsolutePath);
                if(part.IndexOfAny(new[]{'%','\\','?','#'})>=0||part.Any(Char.IsControl))return false;
            }
            return true;
        }catch{return false;}
    }
    static SolidColorBrush Brush(string color){return (SolidColorBrush)new BrushConverter().ConvertFromString(color);}
    static TextBlock Label(string txt,int size,string color){
        return new TextBlock{Text=txt,FontSize=size,Foreground=Brush(color),VerticalAlignment=VerticalAlignment.Center,
            TextTrimming=TextTrimming.CharacterEllipsis};
    }
    internal ClassicReader(Grid layer,string destination,Action close):this(layer,destination,close,null){}
    ClassicReader(Grid layer,string destination,Action close,OfflinePage fixture,SteamGuide article=null){
        offline=fixture;guide=article;
        if(!Target(destination))throw new ArgumentException("Invalid site");
        closed=close;host=layer;site=new Uri(destination).IdnHost;
        Panel.SetZIndex(view,550);
        view.RowDefinitions.Add(new RowDefinition{Height=new GridLength(92)});
        view.RowDefinitions.Add(new RowDefinition());
        view.RowDefinitions.Add(new RowDefinition{Height=new GridLength(74)});
        var bar=new DockPanel{Margin=new Thickness(50,0,50,0)};
        var name=Label("L U M A     /     "+(guide==null?site:"Guías de Steam     ·     "+guide.Pictures+(guide.Pictures==1?" imagen":" imágenes")),29,"#6FF3DE");name.FontWeight=FontWeights.Bold;
        var leave=Label("   "+Skin62.Button("B")+"    Volver   ",25,"#F3F9FF");
        leave.Cursor=System.Windows.Input.Cursors.Hand;leave.MouseLeftButtonUp+=delegate{Finish();};
        DockPanel.SetDock(leave,Dock.Right);bar.Children.Add(leave);bar.Children.Add(name);view.Children.Add(bar);
        status.TextWrapping=TextWrapping.Wrap;status.Margin=new Thickness(50,0,50,0);Grid.SetRow(status,2);view.Children.Add(status);
        status.Text="Preparando la página…";
        host.Children.Add(view);
        Open(destination);
    }
    void Hint(){
        if(guide!=null){
            status.Text="↑ ↓   Desplazar      "+Skin62.Button("LT")+" / "+Skin62.Button("RT")+"   Página      "+
                Skin62.Button("LB")+" / "+Skin62.Button("RB")+"   Sección o imagen      "+Skin62.Button("B")+"   Volver al texto";
            return;
        }
        status.Text="↑ ↓   Desplazar      ← →   Enlaces      "+Skin62.Button("A")+"   Abrir enlace      "+
            Skin62.Button("LB")+" / "+Skin62.Button("RB")+"   Atrás y adelante      "+Skin62.Button("B")+"   Volver a Luma";
    }
    void Fail(string text){
        if(done)return;
        status.Text=text+"     ·     "+Skin62.Button("B")+(guide==null?"   Volver a la tienda":"   Volver al texto");
    }
    async void Open(string url){
        try{
            var path=offline==null?Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Preview","Reader"):offline.Profile;
            var root=Path.GetDirectoryName(path);
            Directory.CreateDirectory(root);
            if(!NativeLibrary159.LocalFolder(root))throw new IOException();
            Directory.CreateDirectory(path);
            if(!NativeLibrary159.LocalFolder(path))throw new IOException();
            var settings=new CoreWebView2CreationProperties{UserDataFolder=path,IsInPrivateModeEnabled=true,AreBrowserExtensionsEnabled=false};
            if(offline!=null)settings.AdditionalBrowserArguments=OfflinePage.Flags;
            var panel=new WebView2CompositionControl{
                CreationProperties=settings,
                Margin=new Thickness(40,0,40,0),Focusable=false
            };
            web=panel;Grid.SetRow(web,1);view.Children.Add(web);
            await panel.EnsureCoreWebView2Async();
            if(done)return;
            core=panel.CoreWebView2;
            core.IsMuted=true;
            var cfg=core.Settings;
            cfg.AreHostObjectsAllowed=false;cfg.IsWebMessageEnabled=false;
            if(guide!=null)cfg.IsScriptEnabled=false;
            cfg.IsPasswordAutosaveEnabled=false;cfg.IsGeneralAutofillEnabled=false;
            cfg.AreDevToolsEnabled=false;cfg.AreDefaultContextMenusEnabled=false;
            cfg.AreDefaultScriptDialogsEnabled=false;cfg.AreBrowserAcceleratorKeysEnabled=false;
            cfg.IsStatusBarEnabled=false;cfg.IsZoomControlEnabled=false;
            core.NewWindowRequested+=(s,e)=>{
                e.Handled=true;
                var target=e.Uri;
                if(!e.IsUserInitiated||!Target(target))return;
                view.Dispatcher.BeginInvoke(new Action(()=>{if(!done)core.Navigate(target);}));
            };
            core.ProcessFailed+=(s,e)=>{if(e.ProcessFailedKind==CoreWebView2ProcessFailedKind.BrowserProcessExited||
                e.ProcessFailedKind==CoreWebView2ProcessFailedKind.RenderProcessExited)Fail("El visor se cerró. Vuelve a abrir esta página");};
            core.PermissionRequested+=(s,e)=>{e.State=CoreWebView2PermissionState.Deny;};
            core.BasicAuthenticationRequested+=(s,e)=>{e.Cancel=true;};
            core.DownloadStarting+=(s,e)=>{e.Cancel=true;e.Handled=true;Fail("Las descargas están desactivadas en el visor");};
            core.LaunchingExternalUriScheme+=(s,e)=>{e.Cancel=true;};
            core.NavigationStarting+=(s,e)=>{
                if(!Target(e.Uri)){e.Cancel=true;Fail("Enlace fuera del catálogo o trámite de cuenta");}
                else status.Text="Cargando "+site+"…";
            };
            core.FrameNavigationStarting+=(s,e)=>{if(guide!=null||!Target(e.Uri))e.Cancel=true;};
            core.NavigationCompleted+=(s,e)=>{
                if(done)return;
                if(e.IsSuccess&&e.HttpStatusCode<400)Hint();else if(e.WebErrorStatus!=CoreWebView2WebErrorStatus.OperationCanceled)Fail("Página no disponible");
            };
            core.AddWebResourceRequestedFilter("*",CoreWebView2WebResourceContext.All);
            core.WebResourceRequested+=(s,e)=>{
                Uri dest;
                var environment=((CoreWebView2)s).Environment;
                if(done||e.ResourceContext==CoreWebView2WebResourceContext.Media||
                   (e.Request.Method!="GET"&&e.Request.Method!="HEAD")||
                   !Uri.TryCreate(e.Request.Uri,UriKind.Absolute,out dest)||dest.Scheme!="https"||!dest.IsDefaultPort||
                   !String.IsNullOrEmpty(dest.UserInfo)||dest.HostNameType!=UriHostNameType.Dns||dest.IsLoopback||
                   (e.ResourceContext==CoreWebView2WebResourceContext.Document&&!Target(e.Request.Uri))){
                    e.Response=environment.CreateWebResourceResponse(null,403,"Unavailable","");
                }else if(guide!=null&&e.ResourceContext==CoreWebView2WebResourceContext.Document){
                    e.Response=guide.Reply(environment);
                }else if(guide!=null&&(e.ResourceContext!=CoreWebView2WebResourceContext.Image||!SteamGuide.Asset(e.Request.Uri))){
                    e.Response=environment.CreateWebResourceResponse(null,403,"Unavailable","");
                }else if(offline!=null)e.Response=offline.Reply(environment,e.Request.Uri);
            };
            core.Navigate(url);
        }catch(Exception ex){if(offline!=null)offline.Error=ex;Fail("No se pudo abrir el visor. Comprueba WebView2 Runtime");}
    }

    // Only fixed navigation instructions are sent to the document. The A
    // action returns a URL for a second origin/path check in managed code.
    const string Link=@"(()=>{const a=[...document.links].filter(x=>typeof x.href==='string'&&x.href.startsWith('https://')&&x.getClientRects().length&&getComputedStyle(x).visibility==='visible');
if(!a.length)return '';
let i=a.indexOf(document.activeElement);
if(step===0)return i<0?'':a[i].href;
i=i<0?(step>0?0:a.length-1):(i+step+a.length)%a.length;
let x=a[i];x.focus({preventScroll:true});x.scrollIntoView({block:'center',behavior:'instant'});
x.animate([{outline:'4px solid #50ffc8'},{outline:'4px solid #50ffc8'}],1600);return '';})()";
    internal async void Input(Keys k){
        if(k==Keys.Escape||k==Keys.Back||k==Keys.B){Finish();return;}
        if(done||busy||core==null)return;
        if(k==Keys.A)k=Keys.Enter;
        if(k==Keys.F7)k=Keys.Up;
        if(k==Keys.F9)k=Keys.Down;
        busy=true;
        try{
            if(guide!=null&&(k==Keys.PageUp||k==Keys.PageDown)){
                await core.ExecuteScriptAsync(Section.Replace("forward",k==Keys.PageDown?"true":"false"));return;
            }
            if(k==Keys.PageUp){if(core.CanGoBack)core.GoBack();return;}
            if(k==Keys.PageDown){if(core.CanGoForward)core.GoForward();return;}
            if(k==Keys.Up||k==Keys.Down||k==Keys.BrowserBack||k==Keys.BrowserForward){
                int dy=k==Keys.Up?-225:k==Keys.Down?225:k==Keys.BrowserBack?-590:590;
                await core.ExecuteScriptAsync("window.scrollBy(0,"+dy+")");return;
            }
            if(guide!=null||k!=Keys.Enter&&k!=Keys.Left&&k!=Keys.Right)return;
            var value=await core.ExecuteScriptAsync(Link.Replace("step",k==Keys.Left?"(-1)":k==Keys.Right?"1":"0"));
            if(done||k!=Keys.Enter)return;
            var address=new System.Web.Script.Serialization.JavaScriptSerializer{MaxJsonLength=4096}.Deserialize<string>(value);
            if(Target(address))core.Navigate(address);else Fail("Selecciona un enlace del catálogo con ← o →");
        }catch{Fail("No se pudo seguir el enlace");}
        finally{busy=false;}
    }
    void Finish(){if(!done){Dispose();closed();}}
    public void Dispose(){
        if(done)return;done=true;
        host.Children.Remove(view);
        if(web!=null)web.Dispose();web=null;core=null;
    }
    internal static bool Check(){
        string url="https://www.gog.com/en/games";
        return Allowed(url,null)&&Allowed(url,"www.gog.com")&&!Allowed(url,"store.steampowered.com")&&
            !Allowed("https://www.gog.com/%63heckout",null)&&!Allowed("https://www.gog.com/%2563heckout",null)&&
            !Allowed("https://www.gog.com/cart",null)&&!Allowed("file:///offline",null)&&!Allowed("steam://open",null);
    }
}
