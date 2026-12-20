using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows.Forms;

partial class Luz
{
    // The HID worker only reads this flag. All state and drawing stay on the
    // UI thread, with a single observer for the visible assignment panel.
    volatile bool PulseListening131;
    MapPulse131 pulses131;
    void WatchPulses131(Control diagram,Action<int,bool> change,Func<bool> previewKeyboard,Func<int,bool> chooseKey){
        if(pulses131!=null)pulses131.Dispose();
        pulses131=new MapPulse131(this,diagram,change,previewKeyboard,chooseKey);
        pulses131.Refresh();
    }
    bool SignalAssignment131(int id,bool down){
        if(!PulseListening131)return false;
        pulses131.Set(id,down,MapPulse131.Logitech);
        return true;
    }
    bool PulseHotkey131(int id){
        if(!PulseListening131)return false;
        // A key already reserved by RegisterHotKey can arrive here instead
        // of WM_KEYDOWN. It has no matching WM_HOTKEY release.
        if(armed51.Contains(id)&&!Mouse53(id))pulses131.Hotkey(Map53[id].vk);
        return true;
    }
    void ClearSpecialPulses131(){
        if(PulseListening131)pulses131.Release(MapPulse131.Logitech);
    }
    void ClearRawPulses131(IntPtr device){
        if(PulseListening131)pulses131.Release(device);
    }

    // A small visible minimum keeps a wheel notch or quick tap legible. A
    // held control stays lit until every reporting device has released it.
    sealed class MapPulse131:IMessageFilter,IDisposable
    {
        internal static readonly IntPtr Logitech=new IntPtr(-1);
        static readonly IntPtr Keyboard=new IntPtr(-2);
        static readonly int[] buttons={13,14,15,11,12};
        sealed class Light {
            internal readonly HashSet<IntPtr> held=new HashSet<IntPtr>();
            internal long until;
        }
        readonly Dictionary<int,Light> lights=new Dictionary<int,Light>();
        readonly HashSet<int> consumed=new HashSet<int>();
        readonly Stopwatch clock=Stopwatch.StartNew();
        readonly Timer fade=new Timer{Interval=32};
        readonly Luz owner;
        readonly Control diagram;
        readonly Action<int,bool> draw;
        readonly Func<bool> preview;
        readonly Func<int,bool> choose;
        Form window;
        bool disposed;

        internal MapPulse131(Luz owner,Control diagram,Action<int,bool> draw,Func<bool> preview,Func<int,bool> choose){
            this.owner=owner;this.diagram=diagram;this.draw=draw;this.preview=preview;this.choose=choose;
            diagram.Disposed+=Close;
            diagram.VisibleChanged+=Refresh;
            diagram.Leave+=Leave;
            fade.Tick+=delegate{Expire(clock.ElapsedMilliseconds);};
        }
        void Attach(Form form){
            if(window==form)return;
            if(window!=null){window.Activated-=Refresh;window.Deactivate-=Pause;}
            window=form;
            if(window!=null){window.Activated+=Refresh;window.Deactivate+=Pause;}
        }
        void Close(object sender,EventArgs e){Dispose();}
        public void Dispose(){
            if(disposed)return;
            disposed=true;
            diagram.Disposed-=Close;
            diagram.VisibleChanged-=Refresh;
            diagram.Leave-=Leave;
            Attach(null);
            Pause(null,null);
            fade.Dispose();
            owner.pulses131=null;
        }
        internal void Refresh(object sender=null,EventArgs e=null){
            if(disposed)return;
            // Peripherals can be embedded inside Luz or shown on its own.
            Attach(diagram.TopLevelControl as Form);
            if(owner.stop||!diagram.Visible||window==null||window!=Form.ActiveForm){
                Pause(null,null);return;
            }
            if(owner.PulseListening131)return;
            if(owner.heldKeys131!=null)owner.heldKeys131.Clear();
            if(!owner.mouseBound51)owner.mouseBound51=owner.Register53(2,true);
            owner.PulseListening131=true;
            Application.AddMessageFilter(this);
        }
        void Pause(object sender,EventArgs e){
            if(!owner.PulseListening131)return;
            owner.PulseListening131=false;
            Application.RemoveMessageFilter(this);
            if(owner.mouseBound51&&!owner.RequiresRaw51){
                owner.Register53(2,false);
                owner.mouseBound51=false;
            }
            if(!owner.extraBound53&&owner.detectedExtra53==null)owner.extraDevices53.Clear();
            fade.Stop();
            consumed.Clear();
            if(!disposed)foreach(int id in lights.Keys.ToArray())draw(id,false);
            lights.Clear();
        }
        void Leave(object sender,EventArgs e){
            consumed.Clear();
            foreach(int id in lights.Keys.Where(i=>!Mouse53(i)).ToArray()){
                lights.Remove(id);
                draw(id,false);
            }
        }
        internal void Set(int id,bool down,IntPtr source){
            if(disposed||!owner.PulseListening131)return;
            Light light;
            bool lit=lights.TryGetValue(id,out light);
            if(down){
                if(!lit)lights[id]=light=new Light();
                light.held.Add(source);
                light.until=clock.ElapsedMilliseconds+150;
                if(!lit)draw(id,true);
            }else if(lit&&light.held.Remove(source)&&light.held.Count==0)fade.Start();
        }
        internal void Expire(long now){
            foreach(int id in lights.Where(p=>p.Value.held.Count==0&&p.Value.until<=now).Select(p=>p.Key).ToArray()){
                lights.Remove(id);
                draw(id,false);
            }
            if(!lights.Values.Any(l=>l.held.Count==0))fade.Stop();
        }
        internal void Release(IntPtr device){
            foreach(int id in lights.Keys.ToArray())Set(id,false,device);
        }
        void Tap(int id,IntPtr device){Set(id,true,device);Set(id,false,device);}
        internal void Raw(IntPtr device,ushort flags,short delta){
            for(int i=0;i<buttons.Length;i++){
                if((flags&(1<<(2*i)))!=0)Set(buttons[i],true,device);
                if((flags&(2<<(2*i)))!=0)Set(buttons[i],false,device);
            }
            if(delta==0)return;
            if((flags&1024)!=0)Tap(delta>0?16:17,device);
            if((flags&2048)!=0)Tap(delta<0?18:19,device);
        }
        bool KeyboardFocus(Control target){
            if(disposed||!owner.PulseListening131||!diagram.ContainsFocus||!diagram.Enabled||window!=Form.ActiveForm)return false;
            for(var c=target;c!=null;c=c.Parent){
                if(c is TextBoxBase||c is ComboBox||c is UpDownBase||c is ListControl)return false;
                if(c==diagram)return true;
            }
            return false;
        }
        void Key(int vk,bool down,bool tap){
            // The standard and direct F-key maps share their physical VK.
            for(int i=0;i<Map53.Length;i++)if(vk>0&&Map53[i].vk==vk){
                if(tap)Tap(i,Keyboard);else Set(i,down,Keyboard);
            }
        }
        internal void Hotkey(int vk){
            Control target=window;
            while(target is ContainerControl&&((ContainerControl)target).ActiveControl!=null)
                target=((ContainerControl)target).ActiveControl;
            if(!KeyboardFocus(target)||preview!=null&&!preview())return;
            Key(vk,true,true);
            if(choose!=null)choose(vk);
        }
        public bool PreFilterMessage(ref Message message){
            // Only key transitions delivered by this WinForms thread to the
            // focused diagram. Never inspect text, WM_CHAR or other windows.
            bool down=message.Msg==0x100||message.Msg==0x104;
            if(!down&&message.Msg!=0x101&&message.Msg!=0x105)return false;
            if(!KeyboardFocus(Control.FromChildHandle(message.HWnd)))return false;
            bool listening=preview==null||preview();
            if(!listening&&consumed.Count==0)return false;
            int vk=message.WParam.ToInt32();
            if(!down){
                Key(vk,false,false);
                return consumed.Remove(vk);
            }
            if((message.LParam.ToInt64()&0x40000000)!=0)return consumed.Contains(vk);
            if(!listening)return false;
            Key(vk,true,false);
            if(choose==null||!choose(vk))return false;
            if(!disposed&&diagram.ContainsFocus)consumed.Add(vk);
            return true;
        }
    }
}
