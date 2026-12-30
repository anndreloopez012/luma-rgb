using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Forms.Integration;
using System.Windows.Interop;
using System.Windows.Threading;
using Game=NativeLibrary159.Entry;
using Keys=System.Windows.Forms.Keys;

internal sealed partial class ClassicHost {
    // Exercise WPF as a WinForms guest without entering the tray, discovering
    // stores, sending input, reading profiles or claiming the foreground.
    static void CheckCategoryViewport189(ClassicHost h,Window win){
        var games=Enumerable.Range(1,38).Select(i=>new Game("local_"+i,"Ensayo "+i,
            "Consola de prueba "+i.ToString("D2"),"","",()=>{throw new InvalidOperationException();})).ToArray();
        h.Bind(games,"Consola de prueba 24");
        Action<string> verify=context=>{
            win.UpdateLayout();
            win.Dispatcher.Invoke(DispatcherPriority.ApplicationIdle,(Action)(()=>{}));
            var viewport=FindVisible<ScrollViewer>(h.categories).Single();
            var item=FindVisible<CheckBox>(h.categories).Single(x=>x.IsChecked==true);
            var rect=Position(item,viewport);
            Require((string)item.Tag==h.groups[h.group]&&rect.Width>0&&rect.Left>=-1&&rect.Right<=viewport.ActualWidth+1,
                "active collection in view "+context+" "+rect);
        };
        verify("icons");
        h.surface.Resources["LumaCategoryMode"]="Nombres";
        verify("labels after icons");
        for(int i=0;i<11;i++)h.Input(Keys.PageDown);
        verify("repeated RB");
        h.categories.Width=1150;
        verify("resize");
        h.surface.Resources["LumaCategoryMode"]="Iconos";
        verify("icons after names");
        h.Category(h.groups.Length-1);
        h.Input(Keys.PageDown);verify("wrap to first");
        h.Input(Keys.PageUp);verify("wrap to last");
        h.categories.ClearValue(FrameworkElement.WidthProperty);
    }
    static int CheckWindow(){
        System.Windows.Forms.Application.EnableVisualStyles();
        using(var h=new ClassicHost(true)){
            var win=h.MakeWindow();
            win.WindowState=WindowState.Normal;win.WindowStartupLocation=WindowStartupLocation.Manual;
            win.Top=-24000;win.Left=-24000;win.Width=1280;win.Height=720;
            win.Opacity=0;win.ShowActivated=false;win.ShowInTaskbar=false;
            ElementHost.EnableModelessKeyboardInterop(win);
            try{
                win.Show();win.UpdateLayout();
                win.Dispatcher.Invoke(DispatcherPriority.ApplicationIdle,(Action)(()=>{}));
                Require(new WindowInteropHelper(win).Handle!=IntPtr.Zero&&win.IsLoaded&&!win.IsActive,"inactive HWND");
                var entries=Enumerable.Range(0,31).Select(i=>new Game("steam_"+(i+100),"Ensayo "+i.ToString("D2"),"Steam","","",
                    ()=>{throw new InvalidOperationException();})).ToArray();
                h.Bind(entries,"Steam");
                for(int i=0;i<10;i++)h.Input(Keys.Right);
                Require(h.more,"window last card");
                h.Input(Keys.Enter);h.Input(Keys.PageDown);
                Require(h.grid.Active&&h.grid.VisibleEntries.Count()==7,"window last page");
                h.Input(Keys.Enter);Require(h.details.Active,"window details");h.Input(Keys.Escape);h.Input(Keys.Escape);
                Require(!h.grid.Active&&h.more,"window return");
                CheckCategoryViewport189(h,win);
                win.UpdateLayout();
                Require(!win.IsActive&&h.timed==""&&!h.pending,"noninteractive");
            }finally{win.Close();}
            Require(h.disposed&&!h.clock.IsEnabled&&!h.message.IsEnabled,"close window, suspend timers");
        }
        Console.WriteLine("WinForms / WPF window passed: "+checkedCases);
        return 0;
    }
}
