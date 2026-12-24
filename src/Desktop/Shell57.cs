using System;
using System.Drawing;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Forms;

partial class Luz
{
    // Pages share the main window. Nesting preserves the parent form's draft and focus.
    sealed class Layer57 {
        public Form View;
        public Panel Host;
        public int Tab;
        public Control Previous;
    }
    readonly List<Layer57> layers57=new List<Layer57>();
    Layer57 Front57 { get { return layers57.LastOrDefault(); } }
    bool standalone57=false;
    int Current57 { get { return Front57==null?desktopTab:Front57.Tab; } }
    // A full-width root (e.g. lighting) is painted by Luz itself rather
    // than by an embedded Form. Remember its route back to the panel.
    string panelTarget154;
    bool ReturnPanel154(){
        if(panelTarget154==null||Front57!=null||!Visible||Disposing||IsDisposed)return false;
        var target=panelTarget154;panelTarget154=null;
        HomeScreen129();
        var page=Front57==null?null:Front57.View as StartPage129;
        if(page!=null){
            var button=page.Controls.OfType<Button>().FirstOrDefault(b=>b.AccessibleName==target);
            if(button!=null&&button.CanFocus)button.Focus();
        }
        return page!=null;
    }
    bool Back57(bool user=true){
        var top=Front57;
        if(top==null)return true;
        var panel=top.View as StartPage129;
        if(user&&panel!=null&&panel.CancelEdit154())return false;
        top.View.Close();
        if(layers57.Contains(top))return false;
        // Only user-initiated back may restore a side sheet. Setup, navigation
        // and shutdown also unwind layers, but must never reopen the overlay.
        if(user&&Front57==null&&!Disposing&&!IsDisposed){
            if(panelTarget154==null)ReturnWide154();
            else if(ScriptPage154(top.Tab))ReturnPanel154();
        }
        return true;
    }
    bool Home57(){
        while(Front57!=null)if(!Back57(false))return false;
        panelTarget154=null;
        return true;
    }
    static bool ScriptPage154(int page){return page>=ModuleTab116&&page<ModuleTab116+names116.Length;}
    bool Start57(int page){
        if(standalone57)return true;
        Reveal();
        // Retain a single desktop panel under embedded destinations. Script
        // modules run their own dispatcher and require an empty host.
        bool panel=layers57.Count>0&&layers57[0].View is StartPage129;
        int keep=panel&&!ScriptPage154(page)?1:0;
        if(Front57!=null&&(Current57==page||panel&&page==129)){
            int root=page==129?1:keep+1;
            while(layers57.Count>root)if(!Back57(false))break;
            if(Front57!=null){Front57.Host.Show();Front57.View.Show();Front57.View.Focus();}
            return false;
        }
        while(layers57.Count>keep)if(!Back57(false))return false;
        if(page==129)panelTarget154=null;
        EndSearch42();dragY=-1;keys=false;focus=-1;
        return true;
    }
    void Navigate57(int page){
        if(page==2){EditDeck();return;}
        if(!Home57())return;
        Tab42(page);
    }
    void Layout57(){
        StopSlide155();
        var page=Front57;
        var area=stage155?stageArea155:Screen.FromControl(this).WorkingArea;
        int height=page==null?625:Math.Max(625,Math.Min(area.Height-8,page.View.Height+81));
        if(ClientSize.Height!=height||stage155&&stageHeight155!=height){
            stageHeight155=height;
            if(stage155)Align155(true);else ClientSize=new Size(920,height);
            using(var shape=Round(0,0,920,height,16)){
                var old=Region;Region=new Region(shape);if(old!=null)old.Dispose();
            }
            Top=Math.Max(area.Top,Math.Min(Top,area.Bottom-Height));
        }
        if(page!=null){
            var holder=page.Host;var view=page.View;
            holder.Bounds=new Rectangle(0,64,920,height-69);
            holder.AutoScrollMinSize=new Size(view.Width,view.Height);
            if(holder.AutoScrollPosition==Point.Empty)
                view.Location=new Point(Math.Max(0,(holder.ClientSize.Width-view.Width)/2),Math.Max(0,(holder.ClientSize.Height-view.Height)/2));
            holder.Show();holder.BringToFront();
        }
        keys=false;focus=-1;Render();
    }
    Task<DialogResult> Page57(Form view,int tab){
        var tcs=new TaskCompletionSource<DialogResult>();
        var parent=Front57;
        var size=view.ClientSize;
        view.TopLevel=false;view.FormBorderStyle=FormBorderStyle.None;
        view.AutoScaleMode=AutoScaleMode.None;view.StartPosition=FormStartPosition.Manual;
        view.ClientSize=size;
        var holder=new Panel{Visible=false,AutoScroll=true,BackColor=bg};
        var page=new Layer57{Host=holder,View=view,Tab=tab,Previous=parent==null?null:parent.View.ActiveControl};
        if(parent!=null)parent.Host.Hide();
        layers57.Add(page);Controls.Add(holder);holder.Controls.Add(view);
        view.FormClosed+=delegate{
            layers57.Remove(page);
            holder.Controls.Remove(view);Controls.Remove(holder);holder.Dispose();
            if(!Disposing&&!IsDisposed){Layout57();if(Front57!=null)Slide155(Front57.View,-1);}
            if(page.Previous!=null&&page.Previous.CanFocus)page.Previous.Focus();
            tcs.TrySetResult(view.DialogResult);
        };
        foreach(var button in view.Controls.OfType<Button>().Where(b=>b.DialogResult!=DialogResult.None)){
            var local=button;
            local.Click+=delegate{view.DialogResult=local.DialogResult;view.Close();};
        }
        Tone129();Layout57();view.Show();view.BringToFront();Slide155(view,1);
        if(view is ExplorePage115)((ExplorePage115)view).Ready153();
        else view.SelectNextControl(null,true,true,true,true);
        return tcs.Task;
    }
    static Task<DialogResult> Detail57(Form child,Form owner){
        var shell=owner==null?null:owner.TopLevelControl as Luz;
        if(shell!=null&&!shell.standalone57)return shell.Page57(child,shell.Current57);
        return Task.FromResult(child.ShowDialog(owner));
    }
}
