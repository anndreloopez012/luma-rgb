using System;
using System.IO;
using System.Runtime.InteropServices;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Hosting;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media.Imaging;
using System.Runtime.InteropServices.WindowsRuntime;
using Forms=System.Windows.Forms;
using Key151=Windows.System.VirtualKey;
using System.Threading.Tasks;
class Review {
  [ComImport,InterfaceType(ComInterfaceType.InterfaceIsIUnknown),Guid("3cbcf1bf-2f76-4e9c-96ab-e84b37972554")]
  interface IHost {
    void AttachToWindow(IntPtr h);
    IntPtr get_WindowHandle();
  }
  [DllImport("user32.dll")]static extern bool MoveWindow(IntPtr h,int x,int y,int w,int height,bool repaint);
  static int result=1;
  static Grid sheet;
  [STAThread] static int Main() {
    try{
      using(var win=new Forms.Form{ShowInTaskbar=false,Left=-6000,Top=-3000,StartPosition=Forms.FormStartPosition.Manual,ClientSize=new System.Drawing.Size(1680,1600)})
      using(var manager=WindowsXamlManager.InitializeForCurrentThread())
      using(var source=new DesktopWindowXamlSource()){
        var host=(IHost)(object)source;
        host.AttachToWindow(win.Handle);
        var hwnd=host.get_WindowHandle();
        MoveWindow(hwnd,0,0,1680,1600,true);
        win.Shown+=async (s,e)=>{
          try {
            var root=new Grid{HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Top,Width=478,Height=500};
            sheet=new Grid{HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Top};
            sheet.Children.Add(root);source.Content=sheet;
            var dir=Path.Combine(Path.GetFullPath("build"),"widget-test-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            var state=Path.Combine(dir,"state.txt");
            var cmd=Path.Combine(dir,"click.txt");
            var ui=new LumaPanel.LightPanel(dir,m=>{throw new Exception(m);});
            root.Children.Add(ui.Root);
            await Shot(root,"widget-offline");
            await CheckHeader151(ui,root,dir);
            File.WriteAllText(state,"7950847 2");
            ui.Poll();
            await Shot(root,"widget-on");
            int count=0;
            foreach(var b in ui.Keys) {
              var peer=new Windows.UI.Xaml.Automation.Peers.ButtonAutomationPeer(b);
              ((Windows.UI.Xaml.Automation.Provider.IInvokeProvider)peer.GetPattern(Windows.UI.Xaml.Automation.Peers.PatternInterface.Invoke)).Invoke();
              await Task.Delay(110);
              var parts=File.ReadAllText(cmd).Split(' ');
              int expected=count<10?LumaPanel.LightPanel.Colors[count]:0xffffff;
              int m=count<10?0:count-10;
              if(parts.Length!=4||parts[1]!=expected.ToString()||parts[2]!=m.ToString()||parts[3]!=(count<10?"C":"M")||Math.Abs(DateTime.UtcNow.Ticks-long.Parse(parts[0]))>TimeSpan.TicksPerSecond*2)throw new Exception("command "+count);
              File.WriteAllText(state,parts[1]+" "+parts[2]);ui.Poll();
              if(Windows.UI.Xaml.Automation.AutomationProperties.GetItemStatus(b)!="Seleccionado")throw new Exception("sync "+count);
              count++;
            }
            Console.WriteLine(count+" controls acknowledged");
            int n=0;
            foreach(var size in new[]{new[]{352,365},new[]{420,435},new[]{478,500},new[]{640,690},new[]{352,500},new[]{640,365}}) {
              root.Width=size[0];root.Height=size[1];
              File.WriteAllText(state,LumaPanel.LightPanel.Colors[3+n]+" "+n%3);ui.Poll();
              await Shot(root,"widget-view"+n++);
              foreach(var b in ui.Keys){
                var p=b.TransformToVisual(root).TransformPoint(new Windows.Foundation.Point(0,0));
                if(b.ActualWidth<28||b.ActualHeight<30||p.X<0||p.Y<0||p.X+b.ActualWidth>root.Width+1||p.Y+b.ActualHeight>root.Height+1)throw new Exception("layout "+b.TabIndex+" "+p+" "+b.ActualWidth+"x"+b.ActualHeight);
              }
            }
            File.WriteAllText(state,"99999999 -1");ui.Poll();
            await Shot(root,"widget-invalid");
            File.WriteAllText(state,"255 2");ui.Poll();
            if(Windows.UI.Xaml.Automation.AutomationProperties.GetItemStatus(ui.Keys[12])!="Seleccionado") throw new Exception("recover");
            var pad=Path.Combine(dir,"pad61.txt");
            var padCommand=Path.Combine(dir,"padclick61.txt");
            string[] profiles={"xbox","ps","switch","auto"};
            string previousLight=File.ReadAllText(cmd);
            if(ui.PadKeys[0].ActualHeight>0||File.Exists(padCommand))throw new Exception("legacy support");
            foreach(var invalid in new[]{"","auto","XBOX","ps 1","custom!"}){
              File.WriteAllText(pad,invalid);ui.Poll();root.UpdateLayout();
              if(ui.PadKeys[0].ActualHeight>0)throw new Exception("invalid profile");
            }
            File.WriteAllText(pad,"custom");ui.Poll();
            root.Width=478;root.Height=500;
            await Shot(root,"widget-custom");
            for(int k=0;k<4;k++){
              var button=ui.PadKeys[k];
              if(Windows.UI.Xaml.Automation.AutomationProperties.GetItemStatus(button)!="")throw new Exception("custom profile");
              if(button.XYFocusUp==null||k<3&&ui.Keys[k+10].XYFocusDown==null)
                throw new Exception("pad navigation");
            }
            for(int k=0;k<4;k++){
              var button=ui.PadKeys[k];
              var peer=new Windows.UI.Xaml.Automation.Peers.ButtonAutomationPeer(button);
              ((Windows.UI.Xaml.Automation.Provider.IInvokeProvider)peer.GetPattern(Windows.UI.Xaml.Automation.Peers.PatternInterface.Invoke)).Invoke();
              await Task.Delay(110);ui.Poll();
              var fields=File.ReadAllText(padCommand).Split(' ');
              if(fields.Length!=2||fields[1]!=profiles[k]||Math.Abs(DateTime.UtcNow.Ticks-long.Parse(fields[0]))>TimeSpan.TicksPerSecond*2)
                throw new Exception("pad command "+k);
              if(File.ReadAllText(cmd)!=previousLight||Windows.UI.Xaml.Automation.AutomationProperties.GetItemStatus(button)!="Aplicando")
                throw new Exception("pending / isolated "+k);
              int effective=k==3?2:k;
              File.WriteAllText(pad,profiles[effective]);ui.Poll();
              if(Windows.UI.Xaml.Automation.AutomationProperties.GetItemStatus(ui.PadKeys[effective])!="En uso")
                throw new Exception("effective profile "+k);
            }
            Console.WriteLine("4 pad controls acknowledged, Auto resolved to current profile");
            n=0;
            foreach(var size in new[]{new[]{352,365},new[]{420,435},new[]{478,500},new[]{640,690},new[]{352,500},new[]{640,365},new[]{352,421}}){
              root.Width=size[0];root.Height=size[1];
              File.WriteAllText(pad,profiles[n%3]);
              File.WriteAllText(state,LumaPanel.LightPanel.Colors[n]+" "+n%3);ui.Poll();
              await Shot(root,"widget-pad"+n++);
              foreach(var set in new[]{ui.Keys,ui.PadKeys})foreach(var b in set){
                var p=b.TransformToVisual(root).TransformPoint(new Windows.Foundation.Point(0,0));
                if(b.ActualWidth<28||b.ActualHeight<30||p.X<0||p.Y<0||p.X+b.ActualWidth>root.Width+1||p.Y+b.ActualHeight>root.Height+1)
                  throw new Exception("pad layout "+size[0]+"x"+size[1]+" tab "+b.TabIndex+" at "+p+" "+b.ActualWidth+"x"+b.ActualHeight);
              }
            }
            await CheckDashboard151(ui,root,dir);
            await CheckAudio(ui,root,dir,cmd,padCommand);
            await Gallery67(ui,root,dir,state,pad);
            await CheckPulse129(ui,root,dir);
            await CheckMonitor145(ui,root,dir);
            var padAgain=new Windows.UI.Xaml.Automation.Peers.ButtonAutomationPeer(ui.PadKeys[1]);
            ((Windows.UI.Xaml.Automation.Provider.IInvokeProvider)padAgain.GetPattern(Windows.UI.Xaml.Automation.Peers.PatternInterface.Invoke)).Invoke();
            var again=new Windows.UI.Xaml.Automation.Peers.ButtonAutomationPeer(ui.Keys[2]);
            ((Windows.UI.Xaml.Automation.Provider.IInvokeProvider)again.GetPattern(Windows.UI.Xaml.Automation.Peers.PatternInterface.Invoke)).Invoke();
            await Task.Delay(2700);ui.Poll();
            if(Windows.UI.Xaml.Automation.AutomationProperties.GetItemStatus(ui.Keys[2])!="")throw new Exception("timeout");
            if(Windows.UI.Xaml.Automation.AutomationProperties.GetItemStatus(ui.PadKeys[1])!="")throw new Exception("pad timeout");
            await Shot(root,"widget-timeout");
            File.WriteAllText(Path.Combine(Path.GetDirectoryName(pad),"look62.txt"),"FF956A FFD687 1B1012 ps ember -");
            File.WriteAllText(pad,"ps");ui.Poll();
            if(Windows.UI.Xaml.Automation.AutomationProperties.GetItemStatus(ui.PadKeys[1])!="En uso")throw new Exception("reconnect");
            File.Delete(Path.Combine(Path.GetDirectoryName(pad),"look62.txt"));
            File.Delete(padCommand);File.Delete(pad);
            ui.Poll();await Task.Delay(2600);ui.Poll();root.UpdateLayout();
            if(ui.Keys[12].XYFocusDown!=ui.AudioOpen||ui.PadKeys[1].Parent==null||((Grid)ui.PadKeys[1].Parent).Visibility!=Visibility.Collapsed)
              throw new Exception("Return to lighting-only layout");
            File.Delete(Path.Combine(dir,"pulse-ready129.txt"));File.Delete(Path.Combine(dir,"monitor-ready145.txt"));File.Delete(cmd);File.Delete(state);Directory.Delete(dir);
            Console.WriteLine("Recovery/timeout OK");
            result=0;
          }catch(Exception ex){Console.WriteLine(ex);}
          win.Close();
        };
        Forms.Application.Run(win);
        source.Content=null;sheet=null;
      }
    }catch(Exception ex){Console.WriteLine(ex);return 2;}
    return result;
  }
  static async Task Click(Button b){
    var peer=new Windows.UI.Xaml.Automation.Peers.ButtonAutomationPeer(b);
    ((Windows.UI.Xaml.Automation.Provider.IInvokeProvider)peer.GetPattern(Windows.UI.Xaml.Automation.Peers.PatternInterface.Invoke)).Invoke();
    await Task.Delay(100);
  }
  static void CheckBox(FrameworkElement root,Button b) {
    var origin=b.TransformToVisual(root).TransformPoint(new Windows.Foundation.Point(0,0));
    if(b.ActualWidth<28||b.ActualHeight<20||origin.X<0||origin.Y<0||
        origin.X+b.ActualWidth>root.ActualWidth+1||origin.Y+b.ActualHeight>root.ActualHeight+1)
      throw new Exception("Invalid button "+b.TabIndex+" "+origin+" "+b.ActualWidth+"x"+b.ActualHeight);
  }
  // Hit test the actual topmost visual. Invoking a known automation peer
  // alone bypasses disabled parents and any transparent control above it.
  static Button HeaderHit151(Grid root,Button expected,string name){
    root.UpdateLayout();
    CheckBox(root,expected);
    if(!expected.IsEnabled||!expected.IsHitTestVisible||expected.Visibility!=Visibility.Visible)
      throw new Exception(name+" unavailable");
    var visual=expected.TransformToVisual(sheet);
    Button reached=null;
    foreach(double x in new[]{.5,.21,.79})foreach(double y in new[]{.5,.27,.73}){
      var point=visual.TransformPoint(new Windows.Foundation.Point(expected.ActualWidth*x,expected.ActualHeight*y));
      var hits=Windows.UI.Xaml.Media.VisualTreeHelper.FindElementsInHostCoordinates(point,sheet,false);
      UIElement front=null;
      foreach(var element in hits){front=element;break;}
      DependencyObject node=front;
      while(node!=null&&!(node is Button))node=Windows.UI.Xaml.Media.VisualTreeHelper.GetParent(node);
      reached=node as Button;
      if(!Object.ReferenceEquals(reached,expected))throw new Exception(name+" failed at "+point+" front="+
          (front==null?"empty":front.GetType().Name)+" target="+(reached==null?"none":Windows.UI.Xaml.Automation.AutomationProperties.GetName(reached)));
    }
    return reached;
  }
  static async Task HeaderTicks151(LumaPanel.LightPanel ui,Grid root,bool settings){
    for(int tick=0;tick<2;tick++){
      await Task.Delay(510);
      ui.Poll();
      root.UpdateLayout();
      if(ui.PreferencesVisible151!=settings||ui.HomeScroll151.Visibility!=(settings?Visibility.Collapsed:Visibility.Visible))
        throw new Exception("Wrong visible pane after tick "+tick);
      HeaderHit151(root,ui.Settings151,"Settings");
      if(settings)HeaderHit151(root,ui.Reset151,"Settings content");
    }
  }
  static async Task CheckHeader151(LumaPanel.LightPanel ui,Grid root,string dir){
    string state=Path.Combine(dir,"fps-state151.txt"),cmd=Path.Combine(dir,"fps-select151.txt"),info=Path.Combine(dir,"fps-info151.txt");
    try{
      root.Width=sheet.Width=500;root.Height=sheet.Height=520;
      root.UpdateLayout();await Task.Delay(120);
      if(ui.FpsButton151.IsEnabled)throw new Exception("FPS online without desktop");
      await Click(HeaderHit151(root,ui.Settings151,"Settings offline"));
      await HeaderTicks151(ui,root,true);
      await Click(HeaderHit151(root,ui.Settings151,"Return from offline settings"));
      var previous=ui.FpsButton151.IsEnabled;
      File.WriteAllText(state,DateTime.UtcNow.Ticks+" 0 tl 69FFDB 24");ui.Poll();
      await HeaderTicks151(ui,root,false);
      if(previous||!ui.FpsButton151.IsEnabled)throw new Exception("FPS did not reconnect");
      if(!ui.HeaderKey151(ui.Settings151,Key151.GamepadA,Key151.GamepadA,false)||
         !ui.HeaderKey151(ui.Settings151,Key151.GamepadA,Key151.GamepadA,true)||
         ui.HeaderKey151(ui.Settings151,Key151.Down,Key151.Down,false)||!ui.PreferencesVisible151||
         ui.Placements151[1].XYFocusRight!=ui.Sizes151[0]||ui.Placements151[2].XYFocusDown!=ui.PreferenceKeys151["stats"])
        throw new Exception("Controller activation, hold or route into preferences");
      if(!ui.HeaderKey151(ui.Settings151,Key151.Enter,Key151.Enter,false)||ui.PreferencesVisible151)
        throw new Exception("Translated activation");
      for(int pass=0;pass<2;pass++){
        bool panel=pass==1,on=pass==0;
        if(panel){
          await Click(HeaderHit151(root,ui.Settings151,"Settings online"));
          await HeaderTicks151(ui,root,true);
        }
        await Click(HeaderHit151(root,ui.FpsButton151,"Toggle FPS"));
        if(!File.Exists(cmd)||!File.ReadAllText(cmd).EndsWith((on?" 1":" 0")+" tl 69FFDB 24"))
          throw new Exception("Topmost FPS button did not write desired request");
        if(ui.FpsOn151==on)throw new Exception("Unconfirmed FPS shown as active");
        File.WriteAllText(state,DateTime.UtcNow.Ticks+(on?" 1":" 0")+" tl 69FFDB 24");
        await HeaderTicks151(ui,root,panel);
        var b=HeaderHit151(root,ui.FpsButton151,"FPS after refresh");
        if(ui.FpsOn151!=on||Windows.UI.Xaml.Automation.AutomationProperties.GetItemStatus(b)!=(on?"Activo":"Apagado"))
          throw new Exception("Visible FPS state lost after polling");
        if(on){
          foreach(var pair in new[]{"running|Espera juego","blocked|Verificar RTSS","consent|Sin permiso","failed|Error de RTSS",
            "starting|Iniciando","missing|Falta RTSS","idle|Sin lectura","invalid|Sin lectura","live|En vivo"}){
            var f=pair.Split('|');
            File.WriteAllText(info,DateTime.UtcNow.Ticks+" "+f[0]);ui.Poll();
            if(ui.FpsNote151!=f[1])throw new Exception("Wrong FPS status "+f[0]);
          }
          File.WriteAllText(info,DateTime.UtcNow.AddSeconds(-11).Ticks+" live");ui.Poll();
          if(ui.FpsNote151!="Sin lectura")throw new Exception("Stale FPS shown as live");
          File.WriteAllText(info,DateTime.UtcNow.Ticks+" running");ui.Poll();
        }else if(ui.FpsNote151!="")throw new Exception("FPS source remains after switch off");
        await Shot(root,panel?"header151-settings":"header151-home");
      }
      await Click(HeaderHit151(root,ui.Settings151,"Return from settings"));
      await HeaderTicks151(ui,root,false);
      if(!ui.HeaderKey151(ui.FpsButton151,Key151.Space,Key151.GamepadA,false)||
         !ui.HeaderKey151(ui.FpsButton151,Key151.Space,Key151.GamepadA,true)||
         !File.ReadAllText(cmd).EndsWith(" 1 tl 69FFDB 24"))
        throw new Exception("Controller should toggle FPS exactly once");
      File.WriteAllText(state,DateTime.UtcNow.Ticks+" 1 tl 69FFDB 24");ui.Poll();
      Console.WriteLine("15.1 · 9-point header hit tests, actual XAML buttons, offline settings, FPS confirmation and polling OK");
    }finally{
      File.Delete(state);File.Delete(cmd);File.Delete(info);ui.Poll();
      root.Width=sheet.Width=478;root.Height=sheet.Height=500;
    }
  }
  static async Task CheckDashboard151(LumaPanel.LightPanel ui,Grid root,string dir){
    string fps=Path.Combine(dir,"fps-state151.txt"),send=Path.Combine(dir,"fps-select151.txt"),file=Path.Combine(dir,"monitor145.txt"),
      prefs=Path.Combine(dir,"dashboard151.txt"),sound=Path.Combine(dir,"audio113.txt");
    var audioBody="1\tsystem\t+\t0\nsystem\tNormal\tSeguir Windows\t1\nall\tTodas\tSalidas físicas\t1\n"+
      new string('a',32)+"\tCompetitivo\t2 apps\t1\n"+new string('b',32)+"\tCine en casa\t2 salidas\t1";
    var trace=new System.Text.StringBuilder("145");
    var rng=new Random(18);
    for(int i=30;i>=0;i--)trace.Append("\n"+i*2000+" "+rng.Next(28,55)+" "+rng.Next(51,93)+" "+(65-i/3)+" "+(71-i/2)+" "+
      rng.Next(113,162)+" "+rng.Next(60,100)+" "+rng.Next(61,76)+" "+rng.Next(157,245)+" "+rng.Next(56,68)+" "+rng.Next(31,70));
    try{
      string initial=DateTime.UtcNow.Ticks+" 0 tl 69FFDB 24";
      if(ui.FpsButton151.IsEnabled||!LumaPanel.LightPanel.ParseFps151(initial,DateTime.UtcNow.Ticks))throw new Exception("FPS offline");
      foreach(var malformed in new[]{initial+"x",initial.Replace("tl","trz"),initial.Replace("69FFDB","zz0000"),initial.Replace(" tl "," tex "),initial.Replace(" 0 "," 8 "),"0 0 tl FFFFFF 16"})
        if(LumaPanel.LightPanel.ParseFps151(malformed,DateTime.UtcNow.Ticks))throw new Exception("FPS malformed");
      File.WriteAllText(fps,initial);File.WriteAllText(file,trace.ToString());File.WriteAllText(sound,audioBody);
      root.Width=478;root.Height=500;ui.Poll();await Shot(root,"dashboard151",2);
      CheckBox(root,ui.Settings151);CheckBox(root,ui.FpsButton151);
      if(!ui.FpsButton151.IsEnabled||ui.FpsOn151||ui.AudioShortcuts151.Length!=4)throw new Exception("Initial FPS and shortcuts");
      foreach(var b in ui.AudioShortcuts151)CheckBox(root,b);
      await Click(ui.AudioShortcuts151[2]);
      if(!File.ReadAllText(Path.Combine(dir,"audio-select113.txt")).EndsWith(new string('a',32)))throw new Exception("Shortcut choose");
      File.WriteAllText(sound,audioBody.Replace("1\tsystem","1\t"+new string('a',32)));ui.Poll();
      await Click(ui.FpsButton151);
      if(!File.ReadAllText(send).EndsWith(" 1 tl 69FFDB 24")||ui.FpsOn151)throw new Exception("FPS pending");
      File.WriteAllText(fps,DateTime.UtcNow.Ticks+" 1 tl 69FFDB 24");ui.Poll();
      if(!ui.FpsOn151)throw new Exception("FPS ack");
      await Click(ui.Settings151);
      if(!ui.PreferencesVisible151)throw new Exception("Open settings");
      await Shot(root,"dashboard151-settings",2);
      await Click(ui.Placements151[3]);
      if(!File.ReadAllText(send).EndsWith(" 1 br 69FFDB 24"))throw new Exception("FPS corner");
      File.WriteAllText(fps,DateTime.UtcNow.Ticks+" 1 br 69FFDB 24");ui.Poll();
      await Click(ui.Sizes151[2]);
      if(!File.ReadAllText(send).EndsWith(" 1 br 69FFDB 32"))throw new Exception("FPS size");
      // Deliberately change color while the size change is still in flight.
      await Click(ui.Swatches151[2]);
      if(!File.ReadAllText(send).EndsWith(" 1 br FFC96B 32"))throw new Exception("FPS color");
      File.WriteAllText(fps,DateTime.UtcNow.Ticks+" 1 br FFC96B 32");ui.Poll();
      await Click(ui.Expand151["lights"]);await Click(ui.PreferenceKeys151["c5"]);
      await Shot(root,"dashboard151-custom",2);
      if(!ui.SettingsBack151(Windows.System.VirtualKey.GamepadB)||!ui.PreferencesVisible151)throw new Exception("Back from elements");
      await Click(ui.PreferenceKeys151["pads"]);await Click(ui.PreferenceKeys151["stats"]);await Click(ui.Expand151["audio"]);
      await Click(ui.PreferenceKeys151["a-all"]);await Click(ui.Settings151);
      if(ui.PreferencesVisible151||ui.AudioShortcuts151.Length!=3||!ui.Hidden151("c5")||ui.Keys[5].Visibility!=Visibility.Collapsed)throw new Exception("Personal controls");
      if(ui.Keys[9].XYFocusUp==null||ui.Keys[12].XYFocusDown!=ui.AudioOpen)throw new Exception("Reflow");
      var second=new LumaPanel.LightPanel(dir,m=>{throw new Exception(m);});
      if(!second.Hidden151("pads")||!second.Hidden151("c5")||!second.Hidden151("stats")||second.AudioShortcuts151.Length!=3)throw new Exception("Persistence");
      await Shot(root,"dashboard151-short",2);
      await Click(ui.Settings151);await Click(ui.Reset151);await Click(ui.Settings151);
      if(ui.Keys[5].Visibility!=Visibility.Visible||ui.Hidden151("pads")||ui.AudioShortcuts151.Length!=4)throw new Exception("Reset");
      foreach(var size in new[]{new[]{352,365},new[]{442,176},new[]{640,690},new[]{540,420},new[]{352,112}}){
        root.Width=size[0];root.Height=size[1];
        await Shot(root,"dashboard151-"+size[0]+"-"+size[1],2);
        CheckBox(root,ui.FpsButton151);CheckBox(root,ui.Settings151);
        if(size[1]<300&&ui.HomeScroll151.ScrollableHeight<=0)throw new Exception("Legacy surface scroll");
        if(size[1]>=365)foreach(var b in ui.AudioShortcuts151)CheckBox(root,b);
      }
      root.Width=478;root.Height=500;
      File.WriteAllText(sound,audioBody.Replace("Cine en casa","Auriculares de mi cuarto")+"\n"+new string('c',32)+"\tNoche\tSolo esta salida\t1");
      ui.Poll();await Shot(root,"dashboard151-long",2);
      if(ui.AudioShortcuts151.Length!=5)throw new Exception("All profiles on single dashboard");
      await Click(ui.AudioShortcuts151[4]);
      if(!File.ReadAllText(Path.Combine(dir,"audio-select113.txt")).EndsWith(new string('c',32)))throw new Exception("Fifth output");
      await FitDashboard151(ui,root,dir,audioBody);
      await Click(ui.ReadingButtons151[2]);
      if(ui.MonitorDetail145!=1)throw new Exception("Direct sensor detail");
      await Click(ui.MonitorBack);await Click(ui.MonitorBack);
      await Click(ui.FpsButton151);
      if(!File.ReadAllText(send).EndsWith(" 0 br FFC96B 32"))throw new Exception("Disable FPS");
      File.WriteAllText(fps,"0 0 br FFC96B 32");ui.Poll();
      if(ui.FpsButton151.IsEnabled)throw new Exception("Stale FPS");
      Console.WriteLine("15.1 · dashboard, sticky controls, personal shortcuts, settings, gamepad, overlay protocol and restoration OK");
    }finally{
      foreach(var path in new[]{fps,file,send,prefs,sound,Path.Combine(dir,"audio-select113.txt")})File.Delete(path);
      root.Width=478;root.Height=500;ui.Poll();
    }
  }
  static async Task FitDashboard151(LumaPanel.LightPanel ui,Grid root,string dir,string audioBody){
    var sound=Path.Combine(dir,"audio113.txt");
    var fps=Path.Combine(dir,"fps-state151.txt");
    string body=audioBody.Replace("1\tsystem","1\t"+new string('c',32))+"\n"+new string('c',32)+"\tAuriculares de mi cuarto\tEn línea\t1\n"+new string('d',32)+"\tPantalla de la sala\tEn línea\t1";
    File.WriteAllText(sound,body);ui.Poll();
    if(ui.AudioShortcuts151.Length!=6)throw new Exception("Missing sixth output");
    foreach(var size in new[]{new[]{478,460},new[]{478,500},new[]{386,350},new[]{460,394},new[]{500,510},new[]{442,176}}){
      root.Width=size[0];root.Height=size[1];
      string id=size[0]+"-"+size[1];
      File.WriteAllText(fps,DateTime.UtcNow.Ticks+" 1 br FFC96B 32");ui.Poll();
      await Shot(root,"fit151-"+id,2);
      Console.WriteLine(id+" home overflow "+ui.HomeScroll151.ScrollableHeight+" trimmed "+ui.ClippedAudio151);
      if(size[1]>=350){
        foreach(var row in new[]{ui.Keys,ui.PadKeys,ui.AudioShortcuts151})foreach(var button in row)CheckBox(root,button);
        if(ui.ClippedAudio151||ui.HomeScroll151.ScrollableHeight>1)throw new Exception("Dashboard has overflow at "+id);
        if(ui.AudioShortcuts151[2].XYFocusDown!=ui.AudioShortcuts151[5])throw new Exception("Grid focus");
      }
      CheckBox(root,ui.Settings151);CheckBox(root,ui.FpsButton151);
      await Click(ui.Settings151);
      await Shot(root,"fit151-settings-"+id,2);
      Console.WriteLine(id+" settings overflow "+ui.SettingsOverflow151);
      if(size[1]>=350){
        foreach(var pair in ui.Expand151)CheckBox(root,pair.Value);
        if(ui.SettingsOverflow151>1)throw new Exception("Settings overflow "+id);
      }
      CheckBox(root,ui.Settings151);
      await Click(ui.Settings151);
    }
    root.Width=478;root.Height=500;
    File.WriteAllText(sound,audioBody);ui.Poll();
  }
  static async Task CheckAudio(LumaPanel.LightPanel ui,Grid root,string dir,string cmd,string padCommand) {
    string oldLight=File.ReadAllText(cmd),oldPad=File.ReadAllText(padCommand);
    string audio=Path.Combine(dir,"audio113.txt"),select=Path.Combine(dir,"audio-select113.txt");
    string custom=new String('a',32),missing=new String('b',32),speaker="o"+new String('f',24);
    string entries="\nsystem\tNormal\tSeguir Windows\t1\nall\tTodas\tSalidas físicas\t1\n"+
      custom+"\tNoche con auriculares\t2 apps\t1\n"+missing+"\tEstudio USB\tSolo esta salida\t0\n"+
      speaker+"\tSala de juegos\tSolo esta salida\t1";
    string body="1\tsystem\t+\t0"+entries;
    root.Width=352;root.Height=365;
    await Shot(root,"widget-audio-entry");
    CheckBox(root,ui.AudioOpen);
    if(ui.PadKeys[3].XYFocusDown!=ui.AudioOpen||ui.AudioOpen.XYFocusUp==null)throw new Exception("audio navigation");
    await Click(ui.AudioOpen);
    await Shot(root,"widget-audio-offline");
    if(ui.AudioKeys[0].Visibility!=Visibility.Collapsed||ui.HomeScroll151.Visibility!=Visibility.Collapsed)
      throw new Exception("offline");
    File.WriteAllText(audio,body);ui.Poll();
    int n=0;
    foreach(var size in new[]{new[]{352,365},new[]{478,500},new[]{640,690}}){
      root.Width=size[0];root.Height=size[1];
      await Shot(root,"widget-audio"+n++);
      CheckBox(root,ui.AudioBack);CheckBox(root,ui.AudioPrevious);CheckBox(root,ui.AudioNext);
      foreach(var b in ui.AudioKeys)CheckBox(root,b);
    }
    if(ui.AudioKeys[3].IsEnabled||Windows.UI.Xaml.Automation.AutomationProperties.GetItemStatus(ui.AudioKeys[0])!="En uso")
      throw new Exception("audio availability");
    await Click(ui.AudioKeys[1]);
    var command=File.ReadAllText(select).Split(' ');
    if(command.Length!=2||command[1]!="all"||Math.Abs(DateTime.UtcNow.Ticks-long.Parse(command[0]))>TimeSpan.TicksPerSecond*2||
        Windows.UI.Xaml.Automation.AutomationProperties.GetItemStatus(ui.AudioKeys[1])!="Aplicando")throw new Exception("audio command");
    File.WriteAllText(audio,"1\tall\t+\t1"+entries);ui.Poll();
    if(Windows.UI.Xaml.Automation.AutomationProperties.GetItemStatus(ui.AudioKeys[1])!="En uso")throw new Exception("audio confirmation");
    root.Width=478;root.Height=500;
    await Shot(root,"widget-audio-all");
    await Click(ui.AudioNext);
    if(ui.AudioKeys[1].Visibility!=Visibility.Collapsed)throw new Exception("audio last page");
    await Click(ui.AudioKeys[0]);
    if(File.ReadAllText(select).Split(' ')[1]!=speaker)throw new Exception("audio output");
    File.WriteAllText(audio,"1\t"+speaker+"\t+\t0"+entries);ui.Poll();
    await Shot(root,"widget-audio-output");
    await Click(ui.AudioPrevious);
    await Click(ui.AudioKeys[2]);
    if(File.ReadAllText(select).Split(' ')[1]!=custom)throw new Exception("audio saved profile");
    File.WriteAllText(audio,"1\t"+custom+"\t!\t0"+entries);ui.Poll();
    if(!ui.AudioShortcut113(Windows.System.VirtualKey.GamepadRightShoulder)||ui.AudioKeys[1].Visibility!=Visibility.Collapsed||
      !ui.AudioShortcut113(Windows.System.VirtualKey.GamepadLeftShoulder)||ui.AudioKeys[1].Visibility!=Visibility.Visible)
      throw new Exception("audio shoulder controls");
    if(!ui.AudioShortcut113(Windows.System.VirtualKey.GamepadB)||ui.AudioShortcut113(Windows.System.VirtualKey.GamepadB))
      throw new Exception("audio controller back");
    if(((Grid)ui.PadKeys[0].Parent).Visibility!=Visibility.Visible||((Grid)ui.Keys[5].Parent).Visibility!=Visibility.Visible)
      throw new Exception("audio back");
    await Click(ui.AudioOpen);
    await Shot(root,"widget-audio-warning");
    root.Width=352;root.Height=365;
    File.WriteAllText(audio,body.Replace("Noche con auriculares","Auriculares de mi cuarto"));ui.Poll();
    await Shot(root,"widget-audio-long");
    await Click(ui.AudioKeys[2]);
    await Task.Delay(5100);ui.Poll();
    if(Windows.UI.Xaml.Automation.AutomationProperties.GetItemStatus(ui.AudioKeys[2])!="")
      throw new Exception("audio timeout");
    await Shot(root,"widget-audio-timeout");
    File.SetLastWriteTimeUtc(audio,DateTime.UtcNow.AddSeconds(-31));ui.Poll();
    if(ui.AudioKeys[0].Visibility!=Visibility.Collapsed)throw new Exception("audio heartbeat expired");
    File.WriteAllText(audio,body.Replace(custom,"../test"));ui.Poll();
    if(ui.AudioKeys[0].Visibility!=Visibility.Collapsed)throw new Exception("audio invalid id");
    File.WriteAllText(audio,body);ui.Poll();
    if(ui.AudioKeys[0].Visibility!=Visibility.Visible)throw new Exception("audio recover");
    await Click(ui.AudioBack);
    if(File.ReadAllText(cmd)!=oldLight||File.ReadAllText(padCommand)!=oldPad)throw new Exception("audio isolation");
    root.Width=478;root.Height=500;
    File.Delete(audio);File.Delete(select);
    Console.WriteLine("Audio navigation, controls, acknowledgement, stale heartbeat, reconnection and isolation OK");
  }
  // Examples use invented profile labels and in-memory identifiers. They are
  // rendered by the shipping XAML with no access to LocalState or real devices.
  static async Task Gallery67(LumaPanel.LightPanel ui,Grid root,string dir,string state,string pad){
    var look=Path.Combine(dir,"look62.txt");
    var device=Path.Combine(dir,"device63.txt");
    var sound=Path.Combine(dir,"audio113.txt");
    var command=Path.Combine(dir,"audio-select113.txt");
    var previousHue=File.ReadAllText(state);
    var previousPad=File.ReadAllText(pad);
    var profile=new string('a',32);
    var speakers=new string('d',32);
    var mock="1\t"+profile+"\t+\t0\nsystem\tNormal\tSeguir Windows\t1\nall\tTodas\tSalidas físicas\t1\n"+
        profile+"\tCompetitivo\t2 apps\t1\n"+speakers+"\tCine en casa\t2 salidas\t1";
    try{
        File.WriteAllText(look,"B7A9FF 60E6BA 101117 xbox aurora -");
        File.WriteAllText(state,LumaPanel.LightPanel.Colors[2]+" 2");
        File.WriteAllText(pad,"xbox");
        File.WriteAllText(device,"xbox-one");
        root.Width=478;root.Height=500;
        ui.Poll();await Shot(root,"widget-cover67",2);
        root.Width=640;root.Height=600;await Shot(root,"widget-cover67-native");
        foreach(var b in ui.Keys)CheckBox(root,b);
        foreach(var b in ui.PadKeys)CheckBox(root,b);
        File.WriteAllText(sound,mock);
        await Click(ui.AudioOpen);
        await Shot(root,"widget-mix67-native");
        root.Width=478;root.Height=500;await Shot(root,"widget-mix67",2);
        foreach(var b in ui.AudioKeys)CheckBox(root,b);
        if(Windows.UI.Xaml.Automation.AutomationProperties.GetItemStatus(ui.AudioKeys[2])!="En uso")throw new Exception("Detached audio selection");
        ui.FocusMode();
        if(File.Exists(command))throw new Exception("Focus changed profile");
        await Click(ui.AudioBack);
        root.Width=640;root.Height=600;
        File.WriteAllText(look,"FF956A FFD687 1B1012 ps ember -");
        File.WriteAllText(state,LumaPanel.LightPanel.Colors[5]+" 1");
        File.WriteAllText(device,"ps");
        File.WriteAllText(pad,"ps");
        ui.Poll();await Shot(root,"widget-ember67",2);
        root.Width=352;root.Height=365;
        File.WriteAllText(look,"72BFFF 5AF2ED 081521 switch ocean -");
        File.WriteAllText(state,LumaPanel.LightPanel.Colors[3]+" 0");
        File.WriteAllText(device,"switch");
        File.WriteAllText(pad,"switch");
        ui.Poll();await Shot(root,"widget-pocket67",2);
        Console.WriteLine("6.7 · three palettes, controller focus and synthetic gallery OK");
    }finally{
        foreach(var file in new[]{look,device,sound})if(File.Exists(file))File.Delete(file);
        File.WriteAllText(state,previousHue);
        File.WriteAllText(pad,previousPad);
        root.Width=478;root.Height=500;ui.Poll();
    }
  }
  static async Task CheckPulse129(LumaPanel.LightPanel ui,Grid root,string dir){
    var state=Path.Combine(dir,"pulse129.txt");
    var ready=Path.Combine(dir,"pulse-ready129.txt");
    if(File.ReadAllText(ready)!="1")throw new Exception("Widget heartbeat missing");
    foreach(var bad in new[]{"","1 - - - - -","1 - - - - 110","1 30 90 / 20 10","2 30 90 70 20 10","1 05 90 70 20 10","1 - 9 1 1 1\n","1 test 70 63 13 85"})
      if(LumaPanel.LightPanel.Summary129(bad)!=null)throw new Exception("Invalid widget payload accepted");
    try{
      int n=0;
      foreach(var size in new[]{new[]{478,500},new[]{640,690},new[]{352,365}}){
        root.Width=size[0];root.Height=size[1];root.UpdateLayout();
        File.WriteAllText(state,"1 126 80 65 32 78");ui.Poll();
        await Shot(root,"widget-pulse129-"+n,2);
        if(n<2&&!ui.Display129.Contains("126 FPS"))throw new Exception("FPS summary not drawn");
        foreach(var button in ui.Keys)CheckBox(root,button);
        foreach(var button in ui.PadKeys)CheckBox(root,button);
        CheckBox(root,ui.AudioOpen);n++;
      }
      File.SetLastWriteTimeUtc(state,DateTime.UtcNow.AddSeconds(-10));ui.Poll();
      if(ui.Display129!="")throw new Exception("Stale stats retained");
      root.Width=640;root.Height=600;root.UpdateLayout();
      File.WriteAllText(state,"1 - 64 60 30 -");ui.Poll();
      if(!ui.Display129.Contains("GPU 64 %")||ui.Display129.Contains("FPS"))throw new Exception("Invalid fallback");
      Console.WriteLine("12.9 · passive metrics, compact layout, invalid/stale data and fallback OK");
    }finally{File.Delete(state);root.Width=478;root.Height=500;ui.Poll();}
  }
  static async Task CheckMonitor145(LumaPanel.LightPanel ui,Grid root,string dir){
    var file=Path.Combine(dir,"monitor145.txt");
    var request=Path.Combine(dir,"monitor-ready145.txt");
    string valid="145\n0 24 56 55 63 127 62 58 198 60 87";
    string previousLight=File.ReadAllText(Path.Combine(dir,"click.txt")),previousPad=File.ReadAllText(Path.Combine(dir,"padclick61.txt"));
    foreach(string invalid in new[]{"","145","145\n",valid+" ",valid.Replace("145","100"),valid.Replace("0 24","7 24"),
        valid.Replace("0 24","- 24"),valid.Replace("56","101"),valid.Replace("127","0"),valid.Replace("63","0.1"),
        valid.Replace("198","6000"),valid.Replace("60","222"),valid.Replace("87","08"),valid.Replace("24","0\n1"),
        valid+"\n"+valid.Substring(4),new String('7',4097)})
      if(LumaPanel.LightPanel.ReadMonitor145(invalid)!=null)throw new Exception("Malformed payload accepted "+invalid.Length);
    if(LumaPanel.LightPanel.ReadMonitor145(valid)==null||!File.Exists(request))throw new Exception("Dashboard monitor lease missing");
    if(ui.Keys[2].XYFocusUp==null||ui.MonitorOpen.XYFocusDown==null||ui.AudioOpen.XYFocusUp==null)
      throw new Exception("Monitor navigation");
    try{
      await Click(ui.MonitorOpen);
      await Shot(root,"monitor145-pending",2);
      if(File.ReadAllText(request)!="1"||ui.MonitorSamples145!=0||ui.Reading145(0)!="—")throw new Exception("Missing readings fabricated");
      // Synthetic fixtures only in the isolated XAML host.
      var data=new System.Text.StringBuilder("145");
      var random=new Random(1415);
      for(int i=30;i>=0;i--){
        data.Append("\n"+i*2000+" "+random.Next(25,59)+" "+random.Next(53,96)+" "+(64-i/3)+" "+(89-i/2));
        data.Append(" "+random.Next(93,165)+" "+(i==8?"-":random.Next(58,96).ToString())+" "+random.Next(61,76)+" "+random.Next(175,299)+" "+random.Next(61,78)+" "+random.Next(56,109));
      }
      File.WriteAllText(file,data.ToString());ui.Poll();
      if(ui.MonitorSamples145!=31||ui.Reading145(2)!="64 %")throw new Exception("Monitor hydration");
      int n=0;
      foreach(var size in new[]{new[]{478,500},new[]{352,365},new[]{640,690},new[]{352,500},new[]{640,365}}){
        root.Width=size[0];root.Height=size[1];
        for(int page=0;page<3;page++){
          if(ui.MonitorPage145!=page)throw new Exception("Pages");
          await Shot(root,"monitor145-"+n+"-"+page,2);
          CheckBox(root,ui.MonitorBack);CheckBox(root,ui.MonitorPrevious);CheckBox(root,ui.MonitorNext);
          foreach(var b in ui.MonitorCards)if(b.Visibility==Visibility.Visible)CheckBox(root,b);
          await Click(ui.MonitorCards[1]);
          if(ui.MonitorDetail145!=1)throw new Exception("Details");
          if(!ui.MonitorShortcut145(Windows.System.VirtualKey.GamepadLeftShoulder)||ui.MonitorDetail145!=0)
            throw new Exception("Detail page");
          await Shot(root,"monitor145-detail-"+n+"-"+page,2);
          CheckBox(root,ui.MonitorCards[0]);
          if(!ui.MonitorShortcut145(Windows.System.VirtualKey.GamepadB)||ui.MonitorDetail145!=-1)
            throw new Exception("Exit detail");
          if(!ui.MonitorShortcut145(Windows.System.VirtualKey.GamepadRightShoulder))throw new Exception("Switch page");
        }
        n++;
      }
      root.Width=478;root.Height=500;
      await Click(ui.MonitorPrevious);
      if(ui.MonitorPage145!=2)throw new Exception("Page wrap");
      File.SetLastWriteTimeUtc(file,DateTime.UtcNow.AddSeconds(-10));ui.Poll();
      if(ui.MonitorSamples145!=0||ui.Reading145(1)!="—")throw new Exception("Stale monitor");
      await Shot(root,"monitor145-offline",2);
      File.WriteAllText(file,"145\n0 0 68 51 - - - 72 98 - -");ui.Poll();
      if(ui.MonitorSamples145!=1||ui.Reading145(1)!="98 W"||ui.Reading145(2)!="—")throw new Exception("Recovery");
      await Click(ui.MonitorNext);
      if(ui.Reading145(0)!="0 %"||ui.Reading145(3)!="—")throw new Exception("Missing versus zero");
      await Click(ui.MonitorNext);
      await Click(ui.MonitorCards[0]);
      await Shot(root,"monitor145-no-fps",2);
      await Click(ui.MonitorBack);
      if(!ui.MonitorShortcut145(Windows.System.VirtualKey.GamepadB)||ui.MonitorShortcut145(Windows.System.VirtualKey.GamepadB))throw new Exception("Back");
      if(previousLight!=File.ReadAllText(Path.Combine(dir,"click.txt"))||previousPad!=File.ReadAllText(Path.Combine(dir,"padclick61.txt")))
        throw new Exception("Monitor changed unrelated settings");
      Console.WriteLine("14.5 · graphs, details, gamepad, responsive layouts, parser, timeout, recovery and isolation OK");
    }finally{File.Delete(file);File.Delete(request);}
  }
  static async Task Shot(FrameworkElement root,string name,int scale=1){
    sheet.Width=root.Width*scale;sheet.Height=root.Height*scale;
    if(scale>1)root.RenderTransform=new Windows.UI.Xaml.Media.ScaleTransform{ScaleX=scale,ScaleY=scale};
    root.UpdateLayout();
    await Task.Delay(180);
    var bmp=new RenderTargetBitmap();
    await bmp.RenderAsync(scale==1?root:sheet);
    if(scale>1){root.RenderTransform=null;sheet.Width=root.Width;sheet.Height=root.Height;root.UpdateLayout();}
    var arr=(await bmp.GetPixelsAsync()).ToArray();
    using(var pic=new System.Drawing.Bitmap(bmp.PixelWidth,bmp.PixelHeight,System.Drawing.Imaging.PixelFormat.Format32bppPArgb)){
      var data=pic.LockBits(new System.Drawing.Rectangle(0,0,pic.Width,pic.Height),System.Drawing.Imaging.ImageLockMode.WriteOnly,pic.PixelFormat);
      Marshal.Copy(arr,0,data.Scan0,arr.Length);
      pic.UnlockBits(data);
      pic.Save("build/"+name+".png",System.Drawing.Imaging.ImageFormat.Png);
      Console.WriteLine(name+" "+pic.Size);
    }
  }
}
