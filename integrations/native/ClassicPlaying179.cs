using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using Game=NativeLibrary159.Entry;
using Keys=System.Windows.Forms.Keys;

internal sealed partial class ClassicHost {
    // Created only after RunSession has matched the actual game. This is
    // deliberately independent of the current card, overlay metadata, and
    // foreground window. Never infer a game from a PID sent by another app.
    internal sealed class Playing179 {
        internal readonly Game game;
        internal readonly IntPtr window;
        internal readonly int pid;
        internal readonly long born;
        internal bool finished;
        long requested;
        internal long SinceClose181{get{return requested==0?-1:(Stopwatch.GetTimestamp()-requested)*1000/Stopwatch.Frequency;}}
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr window);
        [DllImport("user32.dll")] static extern bool IsWindowEnabled(IntPtr window);
        [DllImport("user32.dll")] static extern IntPtr GetLastActivePopup(IntPtr window);
        [DllImport("user32.dll",EntryPoint="PostMessageW")] static extern bool CloseWindow179(IntPtr window,uint command,IntPtr w,IntPtr l);
        internal Playing179(Game selected,IntPtr handle,int id,long start){
            game=selected;window=handle;pid=id;born=start;
        }
        internal bool Matches(){
            if(finished||window==IntPtr.Zero||pid<=4||born<=0||game==null)return false;
            try{
                using(var proc=Match(game,window)){
                    return proc!=null&&proc.Id==pid&&!proc.HasExited&&proc.StartTime.ToUniversalTime().Ticks==born;
                }
            }catch{return false;}
        }
        // This is a normal window-close request. Never escalate it to
        // termination, chase children, or answer a game's own save dialog.
        [DllImport("user32.dll",EntryPoint="GetWindowLongW")] static extern int WindowStyle179(IntPtr handle,int index);
        // Windows sometimes leaves the game in front of a controller overlay.
        // Accept a fresh, same-seat confirmation only while that exact game
        // retains focus and the visible topmost panel still belongs to us.
        bool Front(IntPtr panel,Func<IntPtr,bool> retained,IntPtr library){
            var actual=GetForegroundWindow();
            if(actual==panel)return true;
            if(retained==null||actual==IntPtr.Zero||(WindowStyle179(panel,-20)&8)==0)return false;
            if(actual!=window){
                // A minimized game may be closed from its own library, never
                // via a passive panel over an unrelated foreground app.
                int owner;
                using(var self=Process.GetCurrentProcess()){
                    if(actual!=library||GetWindowThreadProcessId(actual,out owner)==0||owner!=self.Id)return false;
                }
            }
            return retained(actual)&&GetForegroundWindow()==actual;
        }
        internal bool Request(IntPtr panel,bool lab,Func<IntPtr,bool> retained=null,IntPtr library=default(IntPtr)){
            try{
                if(lab){if(!LabDesktop())return false;}
                else{
                    int owner;
                    using(var self=Process.GetCurrentProcess()){
                        if(panel==IntPtr.Zero||!Front(panel,retained,library)||!IsWindowVisible(panel)||
                            !IsWindowEnabled(panel)||GetWindowThreadProcessId(panel,out owner)==0||owner!=self.Id)return false;
                    }
                }
                if(!Matches()||!IsWindowVisible(window)||!IsWindowEnabled(window))return false;
                IntPtr popup=GetLastActivePopup(window);
                if(popup!=IntPtr.Zero&&popup!=window&&IsWindowVisible(popup))return false;
                long now=Stopwatch.GetTimestamp();
                if(requested!=0&&now-requested<2*Stopwatch.Frequency)return false;
                int current;
                if(finished||GetWindowThreadProcessId(window,out current)==0||current!=pid||!lab&&!Front(panel,retained,library))return false;
                if(!CloseWindow179(window,0x0010,IntPtr.Zero,IntPtr.Zero))return false;
                requested=now;return true;
            }catch{return false;}
        }
    }
    // The card remains usable after Alt+Tab. A second X can only resume
    // the same verified game, never start another copy of its executable.
    void ActiveButton179(){
        if(disposed||surface==null)return;
        var activeGame=playing179;
        var button=Part<Button>("PART_ButtonPlay");
        bool same=activeGame!=null&&!activeGame.finished&&chosen!=null&&chosen.id==activeGame.game.id;
        string label=same?"Reanudar":"Jugar";
        button.Content=label;
        System.Windows.Automation.AutomationProperties.SetName(button,label);
        System.Windows.Automation.AutomationProperties.SetItemStatus(button,same?"En partida":"");
    }
    bool ResumeSession179(Game game){
        if(!pending||game==null||game.start==null)return false;
        var session=Running179;
        if(session==null){Announce("Comprobando la partida en curso…");return true;}
        if(session.game.id!=game.id){Side(false);return true;}
        if(!test)Luz.Resume179(session.window);
        return true;
    }
    internal Func<bool> overlayOwns179;
    Playing179 playing179;
    Playing179 asking179;
    string exitFrom179;
    int exitIndex179;
    internal Playing179 Running179{
        get{return pending&&playing179!=null&&playing179.Matches()?playing179:null;}
    }
    void Detach179(){
        if(playing179==null)return;
        playing179.finished=true;playing179=null;asking179=null;confirmSeat181=0;ActiveButton179();
        if(!disposed&&toolOpen&&(menu=="finish"||menu=="quick"||menu=="menu"||menu=="game"))HideTools();
    }
    void Back179(){
        var prior=exitFrom179;
        asking179=null;
        if(Running179==null){ClosePanel();return;}
        Tools(prior);MoveTool(exitIndex179);
    }
    // A player must keep one uninterrupted connection through the close
    // gesture. A reconnect may reuse the bridge identifier or Windows slot.
    void DropPadChoice185(){
        if(toolOpen&&menu=="finish"&&focus==1&&confirmSeat181!=0)MoveTool(0);
    }
    void InputPad185(ClassicController pad,Keys key){
        bool choosing=toolOpen&&menu=="finish";
        if(choosing){
            if(confirmSeat181!=0&&!pad.Connected185(confirmSeat181)){
                DropPadChoice185();
                // Never apply an A or a held direction to a just-reset choice.
                if(key!=Keys.Escape)return;
            }
            key=pad.PanelAction183(key,true);
        }
        Input(key,pad.LastSeat,pad.FreshAccept181);
        // An unrelated held direction cannot move off Cancel upon entry.
        if(!choosing&&toolOpen&&menu=="finish")pad.PanelAction183(key,true);
    }
    void Ask179(Playing179 session){
        if(session==null||session!=Running179){ClosePanel();Announce("La partida ya terminó.");return;}
        exitFrom179=menu;exitIndex179=focus;asking179=session;Tools("finish");
    }
    void Finish179(Playing179 session){
        if(session==null||session!=asking179||session!=Running179){ClosePanel();Announce("Esta partida ya no está activa.");return;}
        var owner=Window.GetWindow(surface);
        IntPtr handle=owner==null?IntPtr.Zero:new WindowInteropHelper(owner).Handle;
        bool sent=session.Request(handle,test);
        asking179=null;
        ClosePanel();
        Announce(sent?"Cierre solicitado. Revisa si el juego pide guardar.":"Vuelve al juego y revisa si hay un diálogo abierto.");
        if(!test&&session.Matches())Luz.Resume179(session.window);
    }
    void Rows179(string page){
        if(page!="menu"&&page!="quick"&&page!="game"&&page!="finish")return;
        var runningGame=Running179;
        if(page=="finish"){
            Row("Cancelar",Back179);
            if(runningGame==null||asking179!=runningGame)return;
            var explanation=SmartText("Guarda tu progreso antes de salir. Si el juego pide confirmación, podrás responder en su ventana.",22,"#CBDCE9");
            explanation.Margin=new Thickness(24,16,16,20);
            choices.Children.Insert(0,explanation);
            Row("Cerrar juego",()=>Finish179(runningGame));
            return;
        }
        if(runningGame==null)return;
        if(page=="game"&&(details.Active?target:grid.Active?grid.Current:chosen).id!=runningGame.game.id)return;
        var identity=new DockPanel{Margin=new Thickness(18,0,12,17)};
        var cover=Cover(runningGame.game);
        if(cover!=null){
            var art=new Border{Width=66,Height=87,CornerRadius=new CornerRadius(7),Margin=new Thickness(0,0,15,0),
                Background=new System.Windows.Media.ImageBrush(cover){Stretch=System.Windows.Media.Stretch.UniformToFill}};
            DockPanel.SetDock(art,Dock.Left);identity.Children.Add(art);
        }
        var description=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
        description.Children.Add(SmartText("EN PARTIDA",17,"#72F3E1",true));
        var name=SmartText(runningGame.game.name,23,"#F2FCFF",true);
        name.MaxHeight=66;name.TextTrimming=TextTrimming.CharacterEllipsis;
        description.Children.Add(name);identity.Children.Add(description);choices.Children.Add(identity);
        Row("Volver al juego",()=>{
            ClosePanel();
            if(!test&&runningGame==Running179)Luz.Resume179(runningGame.window);
        });
        Row("Cerrar juego",()=>Ask179(runningGame));
        choices.Children.Add(new Border{Height=1,Background=Ink("#395466"),Margin=new Thickness(18,13,18,12)});
    }
}

partial class Luz {
    internal static void Resume179(IntPtr window){Focus154(window);}
    sealed partial class WpfLibrary161 {
        internal ClassicHost.Playing179 Running179{get{return IsDisposed?null:host.Running179;}}
    }
}
