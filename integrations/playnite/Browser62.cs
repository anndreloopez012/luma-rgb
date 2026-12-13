using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using CefSharp;
using CefSharp.Handler;
using CefSharp.Wpf;

// The CefSharp libraries ship with Playnite. Only construct these classes when
// a public page is selected. No embedded URL handlers, external apps or bindings.
public sealed partial class LumaCollections {
    internal sealed partial class GameCenter {
        sealed class StoreBrowser:IViewer {
            readonly Grid panel=new Grid{Background=B(Ink)};
            readonly Grid content=new Grid{ClipToBounds=true};
            readonly TextBlock status=T("Cargando…",21,Mint,true);
            readonly TextBlock speed=T("X    Precisión",22,White,true);
            readonly Canvas aim=new Canvas{IsHitTestVisible=false};
            readonly Border dot=Box(null,B("#BC142236"),12,0,0);
            readonly string home,origin;
            readonly Action close;
            readonly DispatcherTimer timeout=new DispatcherTimer{Interval=TimeSpan.FromSeconds(25)};
            readonly DispatcherTimer notice=new DispatcherTimer{Interval=TimeSpan.FromSeconds(5)};
            ChromiumWebBrowser web;
            RequestContext context;
            volatile bool disposed;
            bool fine,warning;
            string state="";
            int lastX,lastY,lastClick;
            double px=-1,py=-1;
            public FrameworkElement Panel{get{return panel;}}
            internal StoreBrowser(Playnite.SDK.IPlayniteAPI api,string title,string url,string accept,string cancel,Action exit){
                home=url;origin=new Uri(url).Host;close=exit;
                try {
                    // Trigger Playnite's own lazy Chromium startup if necessary. Do not
                    // initialize or shut down the process-wide engine from a plugin.
                    if(Cef.IsInitialized!=true&&api!=null){
                        using(var warm=api.WebViews.CreateOffscreenView()){}
                    }
                    if(Cef.IsInitialized!=true)throw new InvalidOperationException("CEF");
                    panel.RowDefinitions.Add(new RowDefinition{Height=new GridLength(62)});
                    panel.RowDefinitions.Add(new RowDefinition());
                    panel.RowDefinitions.Add(new RowDefinition{Height=new GridLength(62)});
                    var bar=Columns(0,0,0,0,0);bar.Margin=new Thickness(21,0,21,0);
                    var left=Row();
                    left.Children.Add(Icon("\uE774",23,Mint));
                    var brand=T(title+"    /    "+origin,22,White,true);
                    brand.Margin=new Thickness(14,0,12,0);left.Children.Add(brand);
                    var head=new Viewbox{Child=left,StretchDirection=StretchDirection.DownOnly,HorizontalAlignment=HorizontalAlignment.Left};
                    Grid.SetColumnSpan(head,2);Put(bar,head,0);
                    var progress=new Viewbox{Child=status,StretchDirection=StretchDirection.DownOnly,HorizontalAlignment=HorizontalAlignment.Center};
                    Grid.SetColumnSpan(progress,2);Put(bar,progress,2);
                    var done=Box(T(cancel+"     Cerrar",20,Ink,true),Blend(Mint,Blue),13,18,6);
                    done.HorizontalAlignment=HorizontalAlignment.Right;done.VerticalAlignment=VerticalAlignment.Center;Click(done,close);Put(bar,done,4);
                    Put(panel,bar,0);
                    Put(panel,content,0,1);
                    var tools=Row();
                    Action<TextBlock,string> tool=(label,key)=>{
                        var item=Box(label,B("#142738"),12,19,7);item.Margin=new Thickness(4,0,4,0);
                        if(key!=null)Click(item,()=>Input(key));tools.Children.Add(item);
                    };
                    tool(T("✥    Puntero",22,White,true),null);
                    tool(T(accept+"    Pulsar",22,Mint,true),null);
                    tool(T("LT / RT    Desplazar",22,White,true),null);
                    tool(T("LB    Atrás",22,White,true),"Previous");
                    tool(T("RB    Adelante",22,White,true),"Next");
                    tool(speed,"Precise");
                    tool(T("Y    Recargar",22,White,true),"Refresh");
                    Put(panel,new Viewbox{Child=tools,StretchDirection=StretchDirection.DownOnly,Margin=new Thickness(16,5,16,5)},0,2);
                    // An explicit, non-shared, non-persisted context per panel. Never use
                    // the global browser's Playnite authentication cookies or cache.
                    context=new RequestContext(new RequestContextSettings{CachePath="",PersistSessionCookies=false});
                    if(context.IsGlobal||!String.IsNullOrEmpty(context.CachePath))throw new InvalidOperationException("context");
                    web=new ChromiumWebBrowser{Focusable=false,AllowDrop=false,RequestContext=context,
                        BrowserSettings=new BrowserSettings{JavascriptAccessClipboard=CefState.Disabled,JavascriptDomPaste=CefState.Disabled,
                            JavascriptCloseWindows=CefState.Disabled,WindowlessFrameRate=40},
                        RequestHandler=new Navigation(origin,Warn),LifeSpanHandler=new Popups(origin,Warn),
                        DownloadHandler=new Downloads(),PermissionHandler=new Deny(),MenuHandler=new Menus(),
                        DialogHandler=new Files(),JsDialogHandler=new Dialogs()};
                    web.LoadError+=OnError;
                    web.FrameLoadEnd+=Loaded;
                    web.LoadingStateChanged+=Busy;
                    content.Children.Add(web);
                    dot.Width=dot.Height=22;dot.BorderThickness=new Thickness(3);dot.BorderBrush=B(Mint);
                    dot.Child=new System.Windows.Shapes.Ellipse{Fill=B(White),Margin=new Thickness(4)};
                    aim.Children.Add(dot);content.Children.Add(aim);
                    content.SizeChanged+=delegate{MoveAim(0,0);};
                    web.MouseMove+=delegate(object sender,System.Windows.Input.MouseEventArgs e){
                        var p=e.GetPosition(web);px=p.X;py=p.Y;dot.Visibility=Visibility.Hidden;
                    };
                    timeout.Tick+=delegate{timeout.Stop();SetState("Carga lenta   ·   Y para reintentar",true);};
                    notice.Tick+=delegate{notice.Stop();status.Text=state;status.Foreground=B(warning?Gold:Mint);};
                    timeout.Start();
                    web.Address=home;
                }catch{Dispose();throw;}
            }
            void Post(Action action){
                if(disposed||panel.Dispatcher.HasShutdownStarted)return;
                panel.Dispatcher.BeginInvoke(new Action(delegate{if(!disposed)action();}));
            }
            void SetState(string message,bool warn=false){
                state=message;warning=warn;
                if(!notice.IsEnabled){status.Foreground=B(warn?Gold:Mint);status.Text=message;}
            }
            void Warn(){
                Post(delegate{status.Text="Enlace fuera del catálogo   ·   Vista sin sesión";status.Foreground=B(Gold);notice.Stop();notice.Start();});
            }
            void OnError(object s,LoadErrorEventArgs e){
                if(!e.Frame.IsMain||e.ErrorCode==CefErrorCode.Aborted)return;
                Post(delegate{timeout.Stop();SetState("Sin conexión segura   ·   Y para reintentar",true);});
            }
            void Loaded(object s,FrameLoadEndEventArgs e){
                if(!e.Frame.IsMain)return;
                var code=e.HttpStatusCode;
                Post(delegate{
                    timeout.Stop();
                    if(code>=400||code<200)SetState(code==403?"El sitio restringe esta vista   ·   Usa Cerrar":"Página no disponible   ·   Y para reintentar",true);
                    else SetState("Vista sin sesión    ·    Sin compras ni descargas");
                });
            }
            void Busy(object s,LoadingStateChangedEventArgs e){
                if(e.IsLoading)Post(delegate{timeout.Stop();timeout.Start();SetState("Cargando…");});
            }
            void MoveAim(double dx,double dy){
                double w=content.ActualWidth,h=content.ActualHeight;
                if(w<2||h<2)return;
                px=px<0?w*.5:Math.Max(1,Math.Min(w-1,px+dx));
                py=py<0?h*.5:Math.Max(1,Math.Min(h-1,py+dy));
                Canvas.SetLeft(dot,px-11);Canvas.SetTop(dot,py-11);dot.Visibility=Visibility.Visible;
            }
            static bool Early(ref int when,int delay){
                int now=Environment.TickCount;
                if(when!=0&&unchecked((uint)(now-when))<delay)return true;
                when=now;return false;
            }
            public void Input(string key){
                if(disposed)return;
                if(key=="Precise"){
                    if(Early(ref lastX,280))return;
                    fine=!fine;speed.Text=fine?"X    Fino  ✓":"X    Precisión";speed.Foreground=B(fine?Mint:White);return;
                }
                if(!web.IsBrowserInitialized)return;
                var browser=web.GetBrowser();if(browser==null||!browser.IsValid)return;
                if(key=="Refresh"){
                    if(!Early(ref lastY,520))web.LoadUrl(home);
                    return;
                }
                if(key=="Next"){if(browser.CanGoForward)browser.GoForward();return;}
                if(key=="Previous"){if(browser.CanGoBack)browser.GoBack();return;}
                var host=browser.GetHost();if(host==null)return;
                double step=fine?5:Math.Max(20,content.ActualWidth/43);
                MoveAim(key=="Left"?-step:key=="Right"?step:0,key=="Up"?-step:key=="Down"?step:0);
                var point=new CefSharp.MouseEvent((int)px,(int)py,CefEventFlags.None);
                host.SendMouseMoveEvent(point,false);
                if(key=="Enter"){
                    if(Early(ref lastClick,280))return;
                    host.SendMouseClickEvent(point,MouseButtonType.Left,false,1);
                    host.SendMouseClickEvent(point,MouseButtonType.Left,true,1);
                }
                if(key=="PageUp"||key=="PageDown")host.SendMouseWheelEvent(point,0,(key=="PageUp"?1:-1)*(fine?75:350));
            }
            public void Dispose(){
                if(disposed)return;
                disposed=true;timeout.Stop();notice.Stop();
                if(web!=null){
                    web.LoadError-=OnError;web.FrameLoadEnd-=Loaded;web.LoadingStateChanged-=Busy;
                    content.Children.Remove(web);web.Dispose();web=null;
                }
                if(context!=null){context.Dispose();context=null;}
            }
            sealed class Navigation:RequestHandler{
                readonly string origin;readonly Action warn;
                internal Navigation(string host,Action blocked){origin=host;warn=blocked;}
                protected override bool OnBeforeBrowse(IWebBrowser view,IBrowser browser,IFrame frame,IRequest req,bool gesture,bool redirect){
                    if(req.Url=="about:blank")return false;
                    if(!frame.IsMain)return !Subframe(req.Url);
                    if(req.Method=="GET"&&BrowseAllowed(req.Url,origin))return false;
                    warn();return true;
                }
                protected override bool OnOpenUrlFromTab(IWebBrowser view,IBrowser b,IFrame frame,string url,WindowOpenDisposition mode,bool gesture){
                    if(gesture&&BrowseAllowed(url,origin))b.MainFrame.LoadUrl(url);else warn();
                    return true;
                }
                protected override IResourceRequestHandler GetResourceRequestHandler(IWebBrowser v,IBrowser b,IFrame f,IRequest r,bool nav,bool file,string sender,ref bool disable){
                    return new Guard(origin);
                }
                protected override bool OnCertificateError(IWebBrowser v,IBrowser b,CefErrorCode code,string url,ISslInfo ssl,IRequestCallback callback){return false;}
            }
            static bool Subframe(string url){
                Uri u;
                return url=="about:blank"||url=="about:srcdoc"||
                    (Uri.TryCreate(url,UriKind.Absolute,out u)&&u.Scheme=="https"&&u.IsDefaultPort&&u.UserInfo==""&&u.HostNameType==UriHostNameType.Dns&&
                     !u.IsLoopback&&u.Host.Contains(".")&&!u.Host.EndsWith(".local"));
            }
            sealed class Guard:ResourceRequestHandler{
                readonly string origin;
                internal Guard(string server){origin=server;}
                protected override bool OnProtocolExecution(IWebBrowser v,IBrowser b,IFrame f,IRequest r){return false;}
                protected override CefReturnValue OnBeforeResourceLoad(IWebBrowser v,IBrowser b,IFrame f,IRequest r,IRequestCallback cb){
                    if(r.ResourceType==ResourceType.MainFrame)return BrowseAllowed(r.Url,origin)&&r.Method=="GET"?CefReturnValue.Continue:CefReturnValue.Cancel;
                    return Subframe(r.Url)?CefReturnValue.Continue:CefReturnValue.Cancel;
                }
            }
            sealed class Popups:LifeSpanHandler {
                readonly string origin;readonly Action warn;
                internal Popups(string host,Action blocked){origin=host;warn=blocked;}
                protected override bool OnBeforePopup(IWebBrowser view,IBrowser browser,IFrame frame,string url,string name,WindowOpenDisposition disposition,
                    bool gesture,IPopupFeatures features,IWindowInfo info,IBrowserSettings settings,ref bool noJs,out IWebBrowser child){
                    child=null;noJs=true;
                    if(gesture&&BrowseAllowed(url,origin))browser.MainFrame.LoadUrl(url);else warn();
                    return true;
                }
            }
            sealed class Downloads:DownloadHandler {
                protected override bool CanDownload(IWebBrowser v,IBrowser b,string url,string method){return false;}
                protected override bool OnBeforeDownload(IWebBrowser v,IBrowser b,DownloadItem item,IBeforeDownloadCallback cb){cb.Dispose();return true;}
                protected override void OnDownloadUpdated(IWebBrowser v,IBrowser b,DownloadItem item,IDownloadItemCallback cb){if(item.IsInProgress)cb.Cancel();}
            }
            sealed class Deny:PermissionHandler{
                protected override bool OnRequestMediaAccessPermission(IWebBrowser v,IBrowser b,IFrame f,string origin,MediaAccessPermissionType grants,IMediaAccessCallback cb){cb.Cancel();return true;}
                protected override bool OnShowPermissionPrompt(IWebBrowser v,IBrowser b,ulong id,string origin,PermissionRequestType grants,IPermissionPromptCallback cb){cb.Continue(PermissionRequestResult.Deny);return true;}
            }
            sealed class Menus:ContextMenuHandler{
                protected override void OnBeforeContextMenu(IWebBrowser v,IBrowser b,IFrame f,IContextMenuParams p,IMenuModel menu){menu.Clear();}
            }
            sealed class Files:DialogHandler {
                protected override bool OnFileDialog(IWebBrowser v,IBrowser b,CefFileDialogMode mode,string title,string initial,
                    IReadOnlyCollection<string> types,IReadOnlyCollection<string> extensions,IReadOnlyCollection<string> labels,IFileDialogCallback cb){cb.Cancel();return true;}
            }
            sealed class Dialogs:JsDialogHandler{
                protected override bool OnJSDialog(IWebBrowser v,IBrowser b,string origin,CefJsDialogType type,string text,string def,IJsDialogCallback cb,ref bool hide){hide=true;return false;}
                protected override bool OnBeforeUnloadDialog(IWebBrowser v,IBrowser b,string text,bool reload,IJsDialogCallback cb){cb.Continue(true);return true;}
            }
        }
    }
}
