using System;
using System.Linq;
using System.Windows.Forms;

partial class Luz {
    // Windows can leave the original foreground window in control after a
    // gamepad opens a topmost tool window. Keep controller input local to
    // the overlay. Never redirect the keyboard or grant process privileges.
    internal Func<IntPtr> foreground156=GetForegroundWindow;
    bool OriginalPad156(Destination154 at,IntPtr foreground){
        if(at==null||at.previous!=foreground||!at.Alive||Iconic154(foreground))return false;
        var frame=GetPads62();
        if(frame==null||frame.pads==null||!frame.pads.Any(p=>p!=null&&p.session81>0))return false;
        var now=DateTime.UtcNow.Ticks;
        return (frame.sample68==0&&padFeed62!=null)||(frame.sample68>=now-TimeSpan.TicksPerSecond&&frame.sample68<=now+TimeSpan.TicksPerSecond);
    }
    bool wideFocused156;
    bool PassiveWide156(){
        return wide154!=null&&!changing156&&!wideFocused156&&sheet154!=null&&Visible&&Enabled&&
            OriginalPad156(wide154,foreground156());
    }
    bool PadTarget156(){
        return IsHandleCreated&&(ContainsFocus&&foreground156()==Handle||PassiveWide156());
    }
    static bool PagePad156(Form page){
        if(page==null||page.IsDisposed||!page.Visible||!page.Enabled)return false;
        var host=page.TopLevelControl as Luz;
        if(host!=null&&host.wide154!=null)
            return host.Front57!=null&&host.Front57.View==page&&host.Enabled&&!host.changing156&&
                (host.foreground156()==host.Handle||host.PassiveWide156());
        return page.TopLevelControl!=null&&GetForegroundWindow()==page.TopLevelControl.Handle;
    }
    static bool LogicalPad156(Control view){
        var host=view.TopLevelControl as Luz;
        return host!=null&&host.wide154!=null&&host.Front57!=null&&host.Front57.View==view&&host.PassiveWide156();
    }
    static bool LogicalRing156(Control button){
        var host=button.TopLevelControl as Luz;
        if(host==null||host.wide154==null||host.Front57==null||host.keys)return false;
        var page=host.Front57.View;
        return page!=null&&page.ActiveControl==button&&LogicalPad156(page);
    }
}
