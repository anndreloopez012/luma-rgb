using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Windows.Forms.Integration;
using System.Management.Automation;
using System.Management.Automation.Runspaces;
using System.Windows.Threading;
using W = System.Windows;
using WC = System.Windows.Controls;

partial class Luz {
    // Keep the installed scripts and their event handlers in one STA. Installation
    // and Playnite still use their original command-line entry points.
    const int ModuleTab116 = 120, GuideTab116 = 125;
    static readonly string[] names116 = {"Stream110","Emulators110","Saves110","Lamp110"};
    static readonly string[] titles116 = {"Streaming","Emuladores","Partidas portátiles","Luz de consola"};
    bool moduleBusy116;

    // The installer and Playnite ask the current instance to navigate.
    // Only a fixed page number and an optional saved-game UUID cross processes.
    static readonly string[] verbs116={"--streaming","--emuladores","--partidas","--luz-consola"};
    static System.Threading.EventWaitHandle routeSignal116;
    static System.IO.MemoryMappedFiles.MemoryMappedFile routeData116;
    static void Route116(string[] args){
        try{
            routeData116=System.IO.MemoryMappedFiles.MemoryMappedFile.CreateOrOpen(@"Local\LumaPC.Nav116",17);
            routeSignal116=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,@"Local\LumaPC.NavSignal116");
            if(args.Length==0||args.Length>2)return;
            int slot=Array.IndexOf(verbs116,args[0]);
            Guid key=Guid.Empty;
            if(slot<0||args.Length==2&&(slot!=2||!Guid.TryParseExact(args[1],"D",out key)))return;
            using(var data=routeData116.CreateViewAccessor(0,17)){
                data.WriteArray(1,key.ToByteArray(),0,16);data.Write(0,(byte)(1+slot));
            }
            routeSignal116.Set();
        }catch(IOException){}catch(UnauthorizedAccessException){}
    }
    void ReadRoute116(){
        if(routeSignal116==null||routeData116==null||!routeSignal116.WaitOne(0))return;
        try{
            int slot;
            var id=new byte[16];
            using(var data=routeData116.CreateViewAccessor(0,17)){
                slot=data.ReadByte(0)-1;data.ReadArray(1,id,0,16);
            }
            if(slot>=0&&slot<names116.Length)RunModule110(names116[slot],new Guid(id));
        }catch(IOException){}catch(UnauthorizedAccessException){}
    }
    void RunModule110(string name,Guid saved=default(Guid)){
        int index=Array.IndexOf(names116,name);
        if(index<0 || !Start57(ModuleTab116+index))return;
        string file=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Modules",name+".ps1");
        if(!File.Exists(file)){
            Notice116(index,"Módulo pendiente","Abre el instalador de Luma y añade este módulo. Se conservarán tus perfiles.");
            return;
        }
        // Let a previous module finish unwinding its script scope before starting the next.
        BeginInvoke(new Action(delegate{
            if(IsDisposed||Disposing||moduleBusy116||Front57!=null)return;
            moduleBusy116=true;
            try{InvokePanel116(index,file,saved);}
            catch(Exception e){
                System.Diagnostics.Trace.WriteLine("Luma panel "+name+" · "+e.GetType().Name);
                if(!IsDisposed&&!Disposing&&Front57==null)
                    Notice116(index,"No fue posible cargar el panel","Comprueba los módulos de la instalación y Windows PowerShell 5.1. Abre Menú → Sistema → Diagnóstico para revisar el equipo.");
            }
            finally{moduleBusy116=false;}
        }));
    }

    void InvokePanel116(int index,string file,Guid saved=default(Guid)){
        var previous=Runspace.DefaultRunspace;
        bool opened=false;
        var state=InitialSessionState.CreateDefault();
        // Match the standalone module host. Never change a user or machine policy.
        const string key="PSExecutionPolicyPreference";
        string initial=Environment.GetEnvironmentVariable(key);
        bool local=String.IsNullOrEmpty(initial);
        foreach(var hive in new[]{Microsoft.Win32.Registry.CurrentUser,Microsoft.Win32.Registry.LocalMachine}){
            using(var policy=hive.OpenSubKey(@"SOFTWARE\Microsoft\PowerShell\1\ShellIds\Microsoft.PowerShell")){
                if(policy==null)continue;
                string selected=policy.GetValue("ExecutionPolicy") as string;
                if(String.Equals(selected,"Restricted",StringComparison.OrdinalIgnoreCase)||String.Equals(selected,"AllSigned",StringComparison.OrdinalIgnoreCase))local=false;
            }
        }
        if(local)state.ExecutionPolicy=Microsoft.PowerShell.ExecutionPolicy.RemoteSigned;
        using(var run=RunspaceFactory.CreateRunspace(state)){
            run.ThreadOptions=PSThreadOptions.UseCurrentThread;
            run.ApartmentState=System.Threading.ApartmentState.STA;
            try{
                UseWaitCursor=true;
                run.Open();
                Runspace.DefaultRunspace=run;
                run.SessionStateProxy.SetVariable("LumaPage116",new Action<object>(item=>{
                    if(opened)throw new InvalidOperationException();
                    var wrap=item as PSObject;
                    if(local)Environment.SetEnvironmentVariable(key,initial);
                    UseWaitCursor=false;
                    Embed116(wrap==null?item:wrap.BaseObject,index);
                    opened=true;
                }));
                using(var ps=PowerShell.Create()){
                    ps.Runspace=run;
                    ps.AddCommand(file).AddParameter("Action","Configure");
                    if(index==0)ps.AddParameter("Edition",edition110.handheld?"handheld":"desktop");
                    if(index==2&&saved!=Guid.Empty)ps.AddParameter("Id",saved.ToString("D"));
                    ps.Invoke();
                    if(!opened)throw new InvalidOperationException(ps.HadErrors?String.Join(" ",ps.Streams.Error.Select(e=>e.ToString())):"Panel not available");
                }
            }finally{
                Runspace.DefaultRunspace=previous;
                if(local)Environment.SetEnvironmentVariable(key,initial);
                if(!IsDisposed)UseWaitCursor=false;
            }
        }
    }

    void Embed116(object module,int index){
        var w=module as W.Window;
        var f=module as Form;
        if(w==null&&f==null)throw new InvalidOperationException();
        var frame=new DispatcherFrame();
        ElementHost bridge=null;
        if(w!=null){
            // Transfer the content, including its inherited styles. The WPF
            // window is never made visible or registered as a taskbar window.
            var content=(W.FrameworkElement)w.Content;
            w.Content=null;
            var surface=new WC.Border{
                Width=892,Height=542,Child=content,Background=w.Background,
                UseLayoutRounding=true,SnapsToDevicePixels=true
            };
            surface.Resources.MergedDictionaries.Add(w.Resources);
            WC.TextBlock.SetFontFamily(surface,w.FontFamily);
            WC.TextBlock.SetFontSize(surface,w.FontSize);
            WC.TextBlock.SetForeground(surface,w.Foreground);
            var fit=new WC.Viewbox{Stretch=W.Media.Stretch.Uniform,Child=surface};
            bridge=new ElementHost{Dock=DockStyle.Fill,Child=fit,BackColor=bg};
            f=new Form{ClientSize=new Size(892,542),Text=titles116[index],BackColor=bg};
            f.Controls.Add(bridge);
            bool allowed=false;
            w.Closed+=delegate{allowed=true;};
            f.FormClosing+=delegate(object sender,FormClosingEventArgs e){
                if(!allowed)w.Close();
                if(!allowed)e.Cancel=true;
            };
            content.PreviewKeyDown+=(o,e)=>{
                if(e.Handled)return;
                if(e.Key==W.Input.Key.Escape&&W.Input.Keyboard.FocusedElement is WC.ComboBox&&
                    ((WC.ComboBox)W.Input.Keyboard.FocusedElement).IsDropDownOpen)return;
                if(e.Key==W.Input.Key.Escape){e.Handled=true;BeginInvoke(new Action(()=>Back57()));}
                if(e.Key==W.Input.Key.K&&W.Input.Keyboard.Modifiers==W.Input.ModifierKeys.Control){
                    e.Handled=true;BeginInvoke(new Action(Explore115));
                }
            };
        }
        f.AutoScaleMode=AutoScaleMode.None;
        f.ShowInTaskbar=false;
        f.FormClosed+=delegate{frame.Continue=false;};
        f.Disposed+=delegate{frame.Continue=false;};
        try{
            var completed=Page57(f,ModuleTab116+index);
            if(!completed.IsCompleted)Dispatcher.PushFrame(frame);
        }finally{
            if(bridge!=null&&!bridge.IsDisposed)bridge.Child=null;
            if(!f.IsDisposed)f.Dispose();
        }
    }

    async void Notice116(int i,string headline,string body){
        using(var view=new Form{Text=titles116[i],ClientSize=new Size(884,535),BackColor=bg}){
            view.Controls.Add(new Label{Text=titles116[i].ToUpperInvariant(),ForeColor=mint,Bounds=new Rectangle(48,94,775,35),Font=new Font("Segoe UI",12,FontStyle.Bold)});
            view.Controls.Add(new Label{Text=headline,ForeColor=white,Bounds=new Rectangle(46,145,778,68),Font=new Font("Segoe UI",23,FontStyle.Bold)});
            view.Controls.Add(new Label{Text=body,ForeColor=muted,Bounds=new Rectangle(49,223,710,112),Font=new Font("Segoe UI",13)});
            Btn51(view,"Volver",49,361,154,45,view.Close);
            await Page57(view,ModuleTab116+i);
        }
    }

    async void Guide116(){
        if(!Start57(GuideTab116))return;
        string path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Guia-Luma.txt");
        using(var view=new Form{Text="Guía de Luma",ClientSize=new Size(884,539),BackColor=bg}){
            view.Controls.Add(new Label{Text="Guía de Luma",Font=new Font("Segoe UI",21,FontStyle.Bold),ForeColor=white,Bounds=new Rectangle(16,4,500,54)});
            var search=new TextBox{BackColor=card,ForeColor=white,BorderStyle=BorderStyle.FixedSingle,AccessibleName="Buscar en la guía",Bounds=new Rectangle(453,14,252,34),Font=new Font("Segoe UI",13)};
            var doc=new RichTextBox{ReadOnly=true,DetectUrls=false,BorderStyle=BorderStyle.None,BackColor=card,ForeColor=white,Font=new Font("Segoe UI",12),Bounds=new Rectangle(17,72,848,456),ScrollBars=RichTextBoxScrollBars.Vertical};
            try{doc.Text=File.ReadAllText(path);}
            catch(IOException){doc.Text="Vuelve a instalar el manual desde el instalador de Luma.";}
            catch(UnauthorizedAccessException){doc.Text="Windows no permite leer este manual.";}
            doc.SelectAll();doc.SelectionIndent=18;doc.SelectionRightIndent=18;doc.Select(0,0);
            view.Controls.AddRange(new Control[]{search,doc});
            var next=Btn51(view,"Buscar",716,9,147,40,()=>{
                string term=search.Text.Trim();
                if(term.Length==0){search.Focus();return;}
                int pos=doc.SelectionStart+doc.SelectionLength;
                int hit=doc.Text.IndexOf(term,Math.Min(doc.TextLength,pos),StringComparison.CurrentCultureIgnoreCase);
                if(hit<0)hit=doc.Text.IndexOf(term,StringComparison.CurrentCultureIgnoreCase);
                search.ForeColor=hit<0?Color.LightSalmon:white;
                if(hit>=0){doc.HideSelection=false;doc.Select(hit,term.Length);doc.ScrollToCaret();}
            });
            search.TextChanged+=delegate{search.ForeColor=white;};
            view.AcceptButton=next;
            await Page57(view,GuideTab116);
        }
    }
}
