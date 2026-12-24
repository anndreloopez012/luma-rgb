using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Interop;
using Microsoft.Win32;

// No second splash window and no input injection. The first press only
// dismisses the animation. The callback is detached before returning focus.
internal sealed partial class ClassicIntro {
    internal Grid layer;
    internal readonly Storyboard story=new Storyboard();
    internal FrameworkElement glow;
    internal int palette;
    internal ImageSource artwork,plasma;
    internal bool custom;
}
internal sealed partial class ClassicSky {
    internal sealed class Light {
        internal readonly IntPtr window;
        internal readonly int bits,pulse;
        internal readonly long stamp;
        internal Light(IntPtr hwnd,int palette,double strength){
            window=hwnd;bits=4|palette;pulse=(int)Math.Round(100*Math.Max(0,Math.Min(1,strength)));stamp=DateTime.UtcNow.Ticks;
        }
    }
    static volatile Light published;
    internal static Light CueFor(IntPtr window){
        var frame=published;
        return window!=IntPtr.Zero&&frame!=null&&frame.window==window?frame:null;
    }
    internal bool Lamp;
    internal FrameworkElement BootGlow;
    IntPtr owner;
    void WithdrawLight(){
        if(CueFor(owner)!=null)published=null;
    }
    void PublishLight(bool visible){
        if(!visible||!Lamp||reference||disposed){WithdrawLight();return;}
        var win=Window.GetWindow(host);
        if(win==null){WithdrawLight();return;}
        owner=new WindowInteropHelper(win).Handle;
        int slot=Math.Max(0,selected-10);
        var light=BootGlow??sky.FindName(bank==null?"OrbitLight120_"+slot:"OrbitLight155"+bank) as FrameworkElement;
        if(light==null||!light.IsVisible||owner==IntPtr.Zero){WithdrawLight();return;}
        published=new Light(owner,slot,moving?light.Opacity:.28);
    }
    internal ClassicIntro PrepareIntro(bool alternate){
        int palette=Math.Max(0,selected-10);
        return new ClassicIntro{palette=palette,custom=alternate,artwork=palette==0?cosmos:legacy[palette],
            plasma=sky.Resources["LumaPlasma151"] as ImageSource};
    }
}
internal sealed partial class ClassicHost {
    ClassicIntro intro;
    int introStop;
    bool skipped;
    const string visualRegistry=@"HKEY_CURRENT_USER\Software\LumaPC";
    static int FormerOption(string key){
        try{return (int)Registry.GetValue(visualRegistry,key,0);}catch{return 0;}
    }
    int IntroChoice(){
        if(prefs.intro.HasValue)return prefs.intro.Value;
        int mode=test?0:FormerOption("View129");
        return (mode&2)!=0?2:Math.Min(2,(mode>>5)&3);
    }
    void ChangeIntro(bool lamp){
        int index=focus;
        var previous=prefs.intro;var ambient=prefs.ambient;
        if(lamp)prefs.ambient=!sky.Lamp;
        else prefs.intro=(IntroChoice()+1)%3;
        if(!SaveProfiles()){
            prefs.intro=previous;prefs.ambient=ambient;
            Announce("No se pudieron guardar las preferencias de ambiente.");return;
        }
        if(lamp)sky.Lamp=prefs.ambient.Value;
        Tools("quick");MoveTool(index);
    }
    void StartIntro(){
        if(test)return;
        int prior=FormerOption("Panorama120");
        sky.Lamp=openSide!=null&&(prefs.ambient??(prior>=0&&prior<=15&&(prior&3)<3&&(prior&4)!=0));
        int mode=IntroChoice();
        if(mode==2||nextPage!=""||!SystemParameters.ClientAreaAnimation||SystemParameters.HighContrast||
            SystemParameters.PowerLineStatus==PowerLineStatus.Offline)return;
        try{
            intro=sky.PrepareIntro(mode==1);
            intro.Build();sky.BootGlow=intro.glow;
            surface.Children.Add(intro.layer);
            intro.story.Completed+=IntroEnded;
            intro.story.Begin(intro.layer,true);
        }catch{StopIntro();}
    }
    void IntroEnded(object sender,EventArgs args){StopIntro();}
    void StopIntro(){
        var clip=intro;intro=null;
        if(clip==null)return;
        sky.BootGlow=null;
        clip.story.Completed-=IntroEnded;
        if(clip.layer==null)return;
        clip.story.Remove(clip.layer);
        surface.Children.Remove(clip.layer);
    }
    bool SkipIntro(){
        if(intro==null)return skipped&&unchecked((uint)(Environment.TickCount-introStop))<150;
        introStop=Environment.TickCount;skipped=true;StopIntro();return true;
    }
    static void CheckIntro(){
        using(var h=new ClassicHost(true)){
            var view=h.Canvas();
            int before=h.surface.Children.Count;
            h.intro=h.sky.PrepareIntro(false);h.intro.Build();
            var clip=h.intro;
            h.surface.Children.Add(clip.layer);clip.story.Begin(clip.layer,true);
            clip.story.SeekAlignedToLastTick(clip.layer,TimeSpan.FromMilliseconds(970),TimeSeekOrigin.BeginTime);
            clip.story.Pause(clip.layer);
            Capture(view,"intro",1280,720);
            Require(h.SkipIntro()&&h.surface.Children.Count==before&&h.intro==null&&h.SkipIntro(),"skip intro does not confirm");
            Require(ClassicSky.CueFor(IntPtr.Zero)==null,"no output in preview");
            var cue=new ClassicSky.Light(new IntPtr(9),1,.36);
            Require(cue.bits==5&&cue.pulse==36&&Luz.OrbitColors120(cue.bits,cue.pulse,cue.stamp,cue.stamp).Length==6,"ambient cue");
            Require(Luz.OrbitColors120(cue.bits,cue.pulse,cue.stamp,cue.stamp+TimeSpan.TicksPerSecond)==null,"expire stale lighting");
        }
    }
}
