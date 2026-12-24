using System;
using System.Linq;
using System.Windows;
using System.Windows.Forms.Integration;
using System.Windows.Interop;
using System.Windows.Threading;
using Game=NativeLibrary159.Entry;
using Keys=System.Windows.Forms.Keys;

internal sealed partial class ClassicHost {
    // Exercise WPF as a WinForms guest without entering the tray, discovering
    // stores, sending input, reading profiles or claiming the foreground.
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
                win.UpdateLayout();
                Require(!win.IsActive&&h.timed==""&&!h.pending,"noninteractive");
            }finally{win.Close();}
            Require(h.disposed&&!h.clock.IsEnabled&&!h.message.IsEnabled,"close window, suspend timers");
        }
        Console.WriteLine("WinForms / WPF window passed: "+checkedCases);
        return 0;
    }
}
