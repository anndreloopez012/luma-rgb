using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Windows.Forms.Integration;
using W = System.Windows;
using WC = System.Windows.Controls;
using WI = System.Windows.Input;

partial class Luz {
    // Keep one reader per foreground page. Never synthesize system keystrokes.
    static bool OwnPad153(Form view){
        return view is Sofa60||view is Centro145||view is StoragePage125||
            view is Lobby152||view is PadCheck81||view is Gallery152||
#if LUMA_PARITY
            view is PairPanel186||
#endif
            (view!=null&&view.Name=="PadCalibration61");
    }
    static int PadMask153(int buttons,int x,int y,int left,int right){
        int dir=buttons&15;
        // Digital input wins over the stick. Use its dominant axis on diagonals.
        if(dir==0&&Math.Max(Math.Abs(x),Math.Abs(y))>19000)
            dir=Math.Abs(x)>Math.Abs(y)?(x<0?4:8):(y<0?2:1);
        return (buttons&0xf320)|dir|(left>=150?1024:0)|(right>=150?2048:0);
    }
    sealed class PadGesture153 {
        int last=-1;
        long repeat;
        internal void Reset(){last=-1;}
        internal Keys Step(int state,long now){
            // Require a neutral sample on entry, reconnect or returning from a game.
            if(state<0){Reset();return Keys.None;}
            if(last<0&&state!=0)return Keys.None;
            int prior=last;
            last=state;
            if(state==0)return Keys.None;
            int edge=state&~prior;
            if((edge&8192)!=0)return Keys.Escape;
            if((edge&32)!=0)return Keys.Home;
            if((edge&32768)!=0)return Keys.Y;
            if((edge&16384)!=0)return Keys.X;
            if((edge&4096)!=0)return Keys.Enter;
            if((edge&256)!=0)return Keys.PageUp;
            if((edge&512)!=0)return Keys.PageDown;
            if((edge&1024)!=0)return Keys.BrowserBack;
            if((edge&2048)!=0)return Keys.BrowserForward;
            if(state>15)return Keys.None;
            // Only the directions repeat. Do not turn a held button into another click.
            if(state==prior&&now<repeat)return Keys.None;
            repeat=now+(state==prior?135:385);
            return (state&1)!=0?Keys.Up:(state&2)!=0?Keys.Down:(state&4)!=0?Keys.Left:Keys.Right;
        }
    }

    void PadNavigation153(){
        var pad=new PadGesture153();
        var clock=Stopwatch.StartNew();
        var tick=new Timer{Interval=38};
        Form last=null;
        Control dispatching=null;
        tick.Tick+=delegate{
            var view=Front57==null?null:Front57.View;
            var target=view??this;
            if(target==dispatching)return;
            if(IsDisposed||Disposing||!Visible||!Enabled||!PadTarget156()||
                Control.MouseButtons!=MouseButtons.None||dragY>=0||OwnPad153(view)||
                (view!=null&&(view.IsDisposed||view.Disposing||!view.Visible||!view.Enabled))){
                pad.Reset();return;
            }
            if(view!=last){last=view;pad.Reset();}
            int state;
            try{state=PadInput60(true,this);}
            catch(DllNotFoundException){tick.Stop();return;}
            catch(EntryPointNotFoundException){tick.Stop();return;}
            tick.Interval=state<0?600:38;
            var key=pad.Step(state,clock.ElapsedMilliseconds);
            if(key==Keys.None||!PadTarget156())return;
            // A click may enter the module's nested dispatcher. Keep that new page
            // navigable but never re-enter a click on the same page.
            var parent=dispatching;
            dispatching=target;
            try{DispatchPad153(view,key);}
            catch(ObjectDisposedException){pad.Reset();}
            catch(InvalidOperationException){
                if(!target.IsDisposed&&!target.Disposing&&target.Visible)throw;
                pad.Reset();
            }
            finally{dispatching=parent;}
        };
        Deactivate+=delegate{pad.Reset();feed156.Reset();};
        VisibleChanged+=delegate{
            pad.Reset();feed156.Reset();last=null;
            if(Visible){tick.Interval=38;tick.Start();}else tick.Stop();
        };
        Disposed+=delegate{tick.Dispose();};
    }

    int headerCount153;
    ContextMenuStrip popup153;
    void PadRing153(){
        if(!keys||focus<0||focus>=hits.Count)return;
        var r=hits[focus].Item1;
        using(var line=new Pen(white,2))
        using(var path=Round(r.X,r.Y,r.Width-1,r.Height-1,8))g.DrawPath(line,path);
    }
    void FocusHit153(int index){
        if(index<0||index>=hits.Count)return;
        ActiveControl=null;
        BeginNavigation153();focus=index;
        Render();
    }
    void CycleHeader153(int delta){
        // Header42 registers Volver before the tabs. Use the displayed order.
        var row=Enumerable.Range(0,Math.Min(headerCount153,hits.Count)).OrderBy(i=>hits[i].Item1.Left).ToArray();
        if(row.Length==0)return;
        int at=keys?Array.IndexOf(row,focus):-1;
        if(at<0)at=delta>0?-1:0;
        FocusHit153(row[(at+delta+row.Length)%row.Length]);
    }

    // Compare rectangles in the same coordinate space, including controls nested
    // in scroll panels. Prefer neighbors along the requested axis over diagonals.
    static int NextPad153(Rectangle origin,Rectangle[] targets,Keys key){
        bool horizontal=key==Keys.Left||key==Keys.Right;
        int sign=key==Keys.Left||key==Keys.Up?-1:1;
        int best=-1,score=int.MaxValue;
        for(int i=0;i<targets.Length;i++){
            var r=targets[i];if(r.IsEmpty)continue;
            int x=r.Left+r.Width/2-origin.Left-origin.Width/2;
            int y=r.Top+r.Height/2-origin.Top-origin.Height/2;
            int along=sign*(horizontal?x:y),cross=Math.Abs(horizontal?y:x);
            if(along<=0)continue;
            int gap=along-(horizontal?origin.Width+r.Width:origin.Height+r.Height)/2;
            int offset=cross-(horizontal?origin.Height+r.Height:origin.Width+r.Width)/2;
            if(gap< -3&&offset>=0)continue;
            // A wide hero card directly under the focus beats a small button
            // beside it, even if that button's centre is slightly nearer.
            int miss=Math.Max(0,cross-(horizontal?r.Height:r.Width)/2);
            int distance=Math.Max(0,gap)*4+miss+Math.Max(0,offset)*8+(along+cross)/4;
            if(distance<score){best=i;score=distance;}
        }
        return best;
    }

    void DispatchPad153(Form view,Keys key){
        if(IsDisposed||Disposing||view!=null&&(view.IsDisposed||view.Disposing||!view.Visible))return;
        if(popup153!=null&&popup153.Visible){PopupPad153(key);return;}
        var menu=view as ExplorePage115;
        var mapping=view as PadPage61;
        bool draft=view!=null&&view.Controls.ContainsKey(alert115);
        if(mapping!=null&&mapping.PickerPad153(key))return;
        if(menu!=null&&key!=Keys.Home){menu.PadMenu153(key);return;}
        if(!draft){
            if(key==Keys.Y){Explore115();return;}
            if(key==Keys.Home){HomeScreen129();return;}
            if(key==Keys.PageUp||key==Keys.PageDown){CycleHeader153(key==Keys.PageUp?-1:1);return;}
            if(key==Keys.BrowserBack||key==Keys.BrowserForward){
                int delta=key==Keys.BrowserBack?-1:1;
                if(view is AppsPage155)((AppsPage155)view).Page(delta);
                else if(view is StartPage129)((StartPage129)view).Step(delta);
                else if(view==null&&desktopTab==3){
                    libraryPage=Math.Max(0,libraryPage+delta);
                    Render();
                }
                return;
            }
        }
        if(key==Keys.Escape){
            if(view!=null){
                var combo=view.ActiveControl as ComboBox;
                if(combo!=null&&combo.DroppedDown){combo.DroppedDown=false;return;}
                Back57();
            }else{
                var msg=new Message();
                ProcessCmdKey(ref msg,Keys.Escape);
            }
            return;
        }
        if(key!=Keys.Enter&&!Arrow153(key))return;
        bool header=keys&&focus>=0&&focus<headerCount153;
        if(view!=null&&(!header||view.ContainsFocus||draft)){
            keys=false;focus=-1;Render();
            if(!MoveForm153(view,key)&&!draft&&key==Keys.Up)CycleHeader153(1);
            return;
        }
        if(header&&view!=null&&key==Keys.Down){
            keys=false;focus=-1;Render();
            view.SelectNextControl(null,true,true,true,true);return;
        }
        if(header&&(key==Keys.Left||key==Keys.Right)){
            CycleHeader153(key==Keys.Left?-1:1);return;
        }
        if(header&&key==Keys.Up)return;
        int first=hits.FindIndex(h=>h.Item1.Top>=60);
        if(!keys||focus<0||focus>=hits.Count){
            if(first>=0&&key!=Keys.Up)FocusHit153(first);else CycleHeader153(1);
            return;
        }
        if(key==Keys.Enter){
            hits[focus].Item2();
            Render();return;
        }
        if(hits[focus].Item1.Width==361&&(key==Keys.Left||key==Keys.Right)){
            var msg=new Message();ProcessCmdKey(ref msg,key);return;
        }
        var boxes=hits.Select((item,i)=>i<headerCount153||item.Item1.Top>=60?item.Item1:Rectangle.Empty).ToArray();
        FocusHit153(NextPad153(boxes[focus],boxes,key));
    }
    void PopupPad153(Keys key){
        var popup=popup153;
        if(key==Keys.Escape){popup.Close();return;}
        var items=popup.Items.OfType<ToolStripMenuItem>().Where(i=>i.Available&&i.Enabled).ToArray();
        if(items.Length==0)return;
        int i0=Array.FindIndex(items,item=>item.Selected);
        if(key==Keys.Enter&&i0>=0){
            var selected=items[i0];
            if(selected.HasDropDownItems)selected.ShowDropDown();
            else{selected.PerformClick();if(!popup.IsDisposed)popup.Close();}
        }else if(Arrow153(key)||key==Keys.Enter){
            int delta=key==Keys.Left||key==Keys.Up?-1:1;
            if(i0<0)i0=delta<0?0:-1;
            items[(i0+delta+items.Length)%items.Length].Select();
        }
    }
    static bool Arrow153(Keys key){
        return key==Keys.Left||key==Keys.Right||key==Keys.Up||key==Keys.Down;
    }

    static IEnumerable<Control> PadControls153(Control parent){
        foreach(Control item in parent.Controls){
            if(!item.Visible||!item.Enabled)continue;
            if(item is ButtonBase||item is ComboBox||item is ListBox||item is NumericUpDown||
                item is TrackBar||item is TextBoxBase){
                if(item.CanFocus&&item.TabStop)yield return item;
            }else if(item.HasChildren){
                foreach(var child in PadControls153(item))yield return child;
            }
        }
    }
    static void PadFocus153(Control target){
        var page=target.GetContainerControl() as ContainerControl;
        if(page!=null&&LogicalPad156(page)){
            var prior=page.ActiveControl;
            page.ActiveControl=target;
            if(prior!=null)prior.Invalidate();
            target.Invalidate();
        }else target.Focus();
        for(Control p=target.Parent;p!=null;p=p.Parent){
            var scroll=p as ScrollableControl;
            if(scroll!=null&&scroll.AutoScroll)scroll.ScrollControlIntoView(target);
        }
    }
    static bool MoveForm153(Control view,Keys key){
        var host=view.Controls.OfType<ElementHost>().FirstOrDefault(c=>c.Enabled&&c.Visible&&c.Child!=null);
        if(host!=null)return MoveModule153(host,key);
        var choices=PadControls153(view).ToArray();
        var active=choices.FirstOrDefault(c=>c.ContainsFocus);
        // An embedded view can have a selection before WinForms transfers native
        // focus, especially during a switch from the Xbox shell. Use only the
        // current page's enabled, visible controls. The foreground guard still
        // runs before any live pad event is dispatched.
        if(active==null&&(Arrow153(key)||key==Keys.Enter&&LogicalPad156(view))){
            var container=view as ContainerControl;
            if(container!=null)active=choices.FirstOrDefault(c=>c==container.ActiveControl);
        }
        if(active==null){
            if(choices.Length==0)return false;
            PadFocus153(choices[0]);return true;
        }
        var combo=active as ComboBox;
        var box=active as ListBox;
        if(key==Keys.Enter){
            if(active is Button)((Button)active).PerformClick();
            else if(active is RadioButton)((RadioButton)active).PerformClick();
            else if(active is CheckBox)active.AccessibilityObject.DoDefaultAction();
            else if(combo!=null)combo.DroppedDown=!combo.DroppedDown;
            else if(box is CheckedListBox&&box.SelectedIndex>=0){
                var list=(CheckedListBox)box;
                list.SetItemChecked(list.SelectedIndex,!list.GetItemChecked(list.SelectedIndex));
            }
            return true;
        }
        int step=key==Keys.Up||key==Keys.Left?-1:1;
        if(combo!=null&&combo.DroppedDown){
            if(combo.Items.Count>0)combo.SelectedIndex=Math.Max(0,Math.Min(combo.Items.Count-1,combo.SelectedIndex+step));
            return true;
        }
        if(box!=null&&(key==Keys.Up||key==Keys.Down)){
            int n=box.SelectedIndex+step;
            if(n>=0&&n<box.Items.Count){box.SelectedIndex=n;return true;}
        }
        if(key==Keys.Left||key==Keys.Right){
            var axis=active as PadKey61;
            if(axis!=null&&axis.adjust158!=null){axis.adjust158(step);return true;}
            var number=active as NumericUpDown;
            if(number!=null){if(step>0)number.UpButton();else number.DownButton();return true;}
            var slider=active as TrackBar;
            if(slider!=null){
                slider.Value=Math.Min(slider.Maximum,Math.Max(slider.Minimum,slider.Value+step*slider.SmallChange));
                return true;
            }
        }
        var areas=choices.Select(c=>c.Parent.RectangleToScreen(c.Bounds)).ToArray();
        int next=NextPad153(areas[Array.IndexOf(choices,active)],areas,key);
        if(next<0)return false;
        PadFocus153(choices[next]);return true;
    }
    // Workspace116 embeds WPF controls in an ElementHost. Route events only
    // inside its focused child. A first press establishes focus without acting.
    static bool MoveModule153(ElementHost host,Keys key){
        var root=host.Child;
        if(!root.IsKeyboardFocusWithin){
            host.Focus();
            root.MoveFocus(new WI.TraversalRequest(WI.FocusNavigationDirection.First));
            return true;
        }
        var active=WI.Keyboard.FocusedElement as W.UIElement;
        if(active==null||!active.IsEnabled||!active.IsVisible||!root.IsAncestorOf(active))return false;
        if(key==Keys.Enter){
            var choice=active as WC.ComboBox;
            var item=active as WC.ListBoxItem;
            var button=active as WC.Primitives.ButtonBase;
            if(choice!=null&&choice.Items.Count>0)choice.SelectedIndex=(choice.SelectedIndex+1)%choice.Items.Count;
            else if(item!=null)item.IsSelected=true;
            else if(button!=null){
                var toggle=button as WC.Primitives.ToggleButton;
                if(toggle!=null)toggle.SetCurrentValue(WC.Primitives.ToggleButton.IsCheckedProperty,button is WC.RadioButton||toggle.IsChecked!=true);
                button.RaiseEvent(new W.RoutedEventArgs(WC.Primitives.ButtonBase.ClickEvent,button));
            }
            return true;
        }
        var direction=key==Keys.Up?WI.FocusNavigationDirection.Up:key==Keys.Down?WI.FocusNavigationDirection.Down:
            key==Keys.Left?WI.FocusNavigationDirection.Left:WI.FocusNavigationDirection.Right;
        return active.MoveFocus(new WI.TraversalRequest(direction));
    }
    sealed partial class PadPage61 {
        internal bool PickerPad153(Keys key){
            if(chooser==null||!chooser.Visible)return false;
            if(key==Keys.Escape)DismissPicker();
            else if(key==Keys.Enter&&(query.Focused||options.Focused||LogicalPad156(this)))ChooseProfile(options.SelectedIndex);
            else if((key==Keys.Up||key==Keys.Down)&&options.Items.Count>0)options.SelectedIndex=Math.Max(0,Math.Min(options.Items.Count-1,options.SelectedIndex+(key==Keys.Down?1:-1)));
            else if(key==Keys.Enter||Arrow153(key))MoveForm153(chooser,key);
            return true;
        }
    }
    internal sealed partial class ExplorePage115 {
        Button[] CardsPad153(){
            return body.Controls.OfType<Button>().Where(b=>b.Enabled&&b.Visible).OrderBy(b=>b.Top).ThenBy(b=>b.Left).ToArray();
        }
        void FocusCard153(int index){
            var cards=CardsPad153();
            if(cards.Length==0)nav[shelf].Focus();
            else PadFocus153(cards[Math.Max(0,Math.Min(cards.Length-1,index))]);
        }
        internal void PadMenu153(Keys key){
            if(HandleSearch153(key))return;
            if(key==Keys.Y){BackExplore154();return;}
            if(key==Keys.Escape){
                if(search.TextLength==0){BackExplore154();return;}
                search.Clear();FocusCard153(0);return;
            }
            if(key==Keys.PageUp||key==Keys.PageDown){
                int dir=key==Keys.PageUp?-1:1;
                SelectGroup153((shelf+dir+nav.Length)%nav.Length);
                FocusCard153(0);return;
            }
            if(key==Keys.BrowserBack||key==Keys.BrowserForward){
                int dir=key==Keys.BrowserBack?-1:1;
                if(page153+dir>=0&&page153+dir<pages153){ChangePage153(dir);FocusCard153(0);}
                return;
            }
            if(!Arrow153(key)&&key!=Keys.Enter)return;
            int group=Array.IndexOf(nav,ActiveControl as Button);
            if(group>=0){
                if(key==Keys.Up||key==Keys.Down){
                    int next=(group+(key==Keys.Up?-1:1)+nav.Length)%nav.Length;
                    nav[next].Focus();
                }else if(key==Keys.Enter||key==Keys.Right){
                    if(group!=shelf||search.TextLength>0)SelectGroup153(group);
                    FocusCard153(0);
                }
                return;
            }
            var cards=CardsPad153();
            int i=Array.IndexOf(cards,ActiveControl as Button);
            if(i<0){
                if(key==Keys.Left||cards.Length==0)nav[shelf].Focus();
                else if(key==Keys.Enter&&(ActiveControl==search||ActiveControl is Button)){
                    if(ActiveControl==search)cards[0].PerformClick();else ((Button)ActiveControl).PerformClick();
                }else FocusCard153(0);
                return;
            }
            if(key==Keys.Enter){cards[i].PerformClick();return;}
            if(key==Keys.Left||key==Keys.Right){
                if(key==Keys.Left&&i%2==0||key==Keys.Right&&(i%2==1||i+1==cards.Length))nav[shelf].Focus();
                else FocusCard153(i+(key==Keys.Left?-1:1));
                return;
            }
            int delta=key==Keys.Up?-1:1;
            if(i+2*delta>=0&&i/2+delta<=(cards.Length-1)/2)FocusCard153(i+2*delta);
            else if(page153+delta>=0&&page153+delta<pages153){
                ChangePage153(delta);
                int row=delta>0?0:Math.Max(0,(CardsPad153().Length-1)/2);
                FocusCard153(2*row+i%2);
            }else if(delta<0)FocusSearch();
        }
    }
}
