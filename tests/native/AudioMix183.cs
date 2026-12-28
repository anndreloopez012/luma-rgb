using System;
using System.Collections;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using System.Threading;
using System.Windows.Forms;

// No Main, worker, endpoint enumeration, volume writes or playback from Luma.
// Only exercise the WinForms controls and examine queued edits. Never run them.
static class AudioMix183 {
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
    static Assembly app;
    static int checks;
    static Type T(string name){return app.GetType(name,true);}
    static object New(string name){return Activator.CreateInstance(T(name),true);}
    static object Get(object obj,string name){return obj.GetType().GetField(name,Flags).GetValue(obj);}
    static void Set(object obj,string name,object value){
        var type=obj.GetType();
        var field=type.GetField(name,Flags);
        if(field!=null)field.SetValue(obj,value);
        else type.GetProperty(name,Flags).SetValue(obj,value,null);
    }
    static void Check(bool ok,string label){
        if(!ok)throw new InvalidOperationException(label);
        checks++;
    }
    static bool TextOrInput(Control c){
        return c is Button||c is Label||c is TextBox||c.AccessibleRole==AccessibleRole.Slider;
    }
    static void Layout(Control parent){
        var box=parent as ScrollableControl;
        bool scroll=box!=null&&box.AutoScroll;
        if(scroll)Check(!box.HorizontalScroll.Visible,"Unexpected horizontal scrolling");
        foreach(Control child in parent.Controls){
            if(!child.Visible)continue;
            Check(child.Left>=0&&child.Right<=parent.ClientSize.Width&&
                child.Top>=0&&(scroll||child.Bottom<=parent.ClientSize.Height),"Clipped "+child.Text+" "+child.Bounds);
            if(TextOrInput(child))foreach(Control other in parent.Controls){
                if(child==other)break;
                if(!other.Visible||!TextOrInput(other))continue;
                var cut=Rectangle.Intersect(child.Bounds,other.Bounds);
                Check(cut.Width<=2||cut.Height<=2,"Overlap "+child.Text+" / "+other.Text+" "+cut);
            }
            Layout(child);
        }
    }
    static void Paint(Form form,string file){
        form.PerformLayout();form.Refresh();Application.DoEvents();
        using(var image=new Bitmap(form.ClientSize.Width,form.ClientSize.Height)){
            form.DrawToBitmap(image,new Rectangle(Point.Empty,image.Size));
            image.Save(file+".png",ImageFormat.Png);
        }
    }
    static Button ButtonFor(Control level,string name){
        return level.Parent.Controls.OfType<Button>().Single(b=>b.Text.Contains(name));
    }
    static void Interact(Form form,object hub,int count,bool all){
        var controls=(IDictionary)Get(form,"levels183");
        var queued=(IDictionary)Get(hub,"faders");
        Check(controls.Count==count&&queued.Count==0,"One fader per output and no volume writes on opening");
        Check(((Button)Get(form,"all")).Visible==(count>1),"Group action visibility");
        foreach(DictionaryEntry pair in controls){
            var fader=(Control)pair.Value;
            var probe=Get(fader,"probe") as Button;
            if(pair.Key.ToString()=="e3"){Check(probe==null,"No playback preview on a virtual output");continue;}
            Check(probe!=null&&probe.Enabled==((int)Get(fader,"level")>0&&!(bool)Get(fader,"muted")),"Preview respects level and mute");
        }
        if(count==9){
            var fixedVolume=(Control)controls["e8"];
            Check(!fixedVolume.Enabled&&!((Button)fixedVolume.Tag).Enabled,"Fixed endpoint disabled");
            Check(((Control)controls["e1"]).AccessibleName!=((Control)controls["e6"]).AccessibleName,
                "Distinguish devices with duplicate names");
        }
        if(count==4&&!all){
            ((Button)Get(form,"all")).PerformClick();
            var scene=Get(form,"draft");
            var targets=(string[])Get(scene,"targets");
            Check(Get(hub,"next")!=null&&(string)Get(scene,"main")=="e0"&&targets.Length==2&&
                  targets.Contains("e1")&&targets.Contains("e2"),"Group excludes virtual endpoint");
            Check(queued.Count==0,"Route selection must not stage volume writes");
        }
        if(count!=2)return;
        var first=(Control)controls["e0"];
        var second=(Control)controls["e1"];
        if(all){
            Check((bool)Get(second,"muted"),"Second output muted");
            ButtonFor(second,"Solo").PerformClick();
            var scene=Get(form,"draft");
            Check((string)Get(scene,"main")=="e1"&&((string[])Get(scene,"targets")).Length==0&&
                  Get(hub,"next")!=null&&queued.Count==0,"Single output selected without adjusting levels");
            return;
        }
        var outputs=(Array)Get(Get(form,"snapshot"),"outputs");
        Set(outputs.GetValue(1),"Muted",true);
        var refresh=form.GetType().GetMethod("RefreshLevels183",Flags);
        refresh.Invoke(form,null);
        Check(!((Button)Get(second,"probe")).Enabled&&((Label)Get(second,"route")).Text=="En silencio","Live mute disables playback preview");
        Set(outputs.GetValue(1),"Muted",false);
        refresh.Invoke(form,null);
        Check(((Button)Get(second,"probe")).Enabled&&((Label)Get(second,"route")).Text!="En silencio","Live mute state restored without a layout rebuild");
        var arrow=second.GetType().GetMethod("OnKeyDown",Flags);
        var left=new KeyEventArgs(Keys.Left);
        arrow.Invoke(second,new object[]{left});
        Check((int)Get(second,"level")==19&&(int)Get(first,"level")==38&&left.Handled&&
              queued.Count==1&&queued.Contains("e1"),"Arrow affects only the selected output");
        arrow.Invoke(second,new object[]{new KeyEventArgs(Keys.Right|Keys.Shift)});
        Check((int)Get(second,"level")==24&&queued.Count==1,"Accelerated volume changes");
        ((Button)first.Tag).PerformClick();
        Check(queued.Count==2&&queued.Contains("e0"),"Mute queued independently");
        ButtonFor(second,"Añadir").PerformClick();
        var draft=Get(form,"draft");
        Check(((string[])Get(draft,"targets")).SequenceEqual(new[]{"e1"})&&(bool)Get(form,"dirty"),"Add to mix");
        var remember=(Button)Get(form,"remember183");
        Check(!(bool)Get(draft,"rememberLevels"),"Volume recall is opt-in");
        remember.PerformClick();
        Check((bool)Get(Get(form,"draft"),"rememberLevels"),"Enable recall");
        Paint(form,"mix");Layout(form);
        remember.PerformClick();
        Check(!(bool)Get(Get(form,"draft"),"rememberLevels"),"Disable recall");
        ButtonFor((Control)controls["e0"],"Quitar").PerformClick();
        draft=Get(form,"draft");
        Check((string)Get(draft,"main")=="e1"&&((string[])Get(draft,"targets")).Length==0,
            "Removing the primary promotes the other output");
    }
    static void Case(int count,bool all){
        string[] names={"Proyector de sala · HDMI","Altavoces (Audio HD)",
            "Auriculares inalámbricos con cancelación activa de ruido, sonido envolvente y micrófono integrado",
            "Steam Streaming Speakers","Barra de sonido · DisplayPort","Auriculares Bluetooth",
            "Altavoces (Audio HD)","Salida digital · Óptica","Monitor externo"};
        int[] values={38,20,54,9,29,0,76,91,-1};
        var outputs=Array.CreateInstance(T("MirrorAudio113+Endpoint"),count);
        for(int i=0;i<count;i++){
            var endpoint=New("MirrorAudio113+Endpoint");
            Set(endpoint,"Id","e"+i);Set(endpoint,"Name",names[i]);Set(endpoint,"Default",i==0);
            Set(endpoint,"Volume",values[i]);Set(endpoint,"Muted",i==(count==2&&all?1:2));
            outputs.SetValue(endpoint,i);
        }
        // Skip the constructor entirely so the WASAPI worker cannot be started.
        var type=T("AudioProfiles113");
        var hub=FormatterServices.GetUninitializedObject(type);
        var view=New("AudioProfiles113+View");
        var profiles=type.GetMethod("Choices",BindingFlags.Static|BindingFlags.NonPublic)
            .Invoke(null,new[]{New("AudioProfiles113+Store"),outputs});
        string state=all?"all":"system";
        Set(view,"outputs",outputs);Set(view,"profiles",profiles);Set(view,"active",state);Set(view,"message","");
        Set(hub,"gate",new object());Set(hub,"outputs",outputs);Set(hub,"view",view);
        Set(hub,"faders",Activator.CreateInstance(type.GetField("faders",Flags).FieldType));
        Check(Get(hub,"thread")==null,"Unexpected audio worker");
        string stem="audio-"+count+"-"+state;
        using(var wake=new AutoResetEvent(false)){
            Set(hub,"wake",wake);
            using(var form=(Form)Activator.CreateInstance(T("Luz+AudioPage113"),Flags,null,new[]{hub},null)){
                form.FormBorderStyle=FormBorderStyle.None;form.ShowInTaskbar=false;form.Show();
                ((System.Windows.Forms.Timer)Get(form,"tick")).Stop();
                Paint(form,stem);Layout(form);
                if(count>3){
                    var rows=(ScrollableControl)Get(form,"rows");
                    Check(rows.VerticalScroll.Visible,"Additional devices reachable");
                    rows.AutoScrollPosition=new Point(0,rows.DisplayRectangle.Height);
                    Paint(form,stem+"-last");
                    Check(rows.Controls.Cast<Control>().Max(c=>c.Bottom)<=rows.ClientSize.Height,"Last device reachable");
                    rows.AutoScrollPosition=Point.Empty;
                }
                Interact(form,hub,count,all);
                Check(Get(hub,"thread")==null,"Audio worker started");
                Console.WriteLine("PASS {0} {1}x{2}",stem,form.ClientSize.Width,form.ClientSize.Height);
            }
        }
    }
    [STAThread] static int Main(string[] args){
        try{
            if(args.Length!=1||args[0]!="--lab-hub"||String.IsNullOrEmpty(Environment.GetEnvironmentVariable("LUMA_LAB_DESKTOP")))
                throw new InvalidOperationException("Run with AudioMix183.ps1 on a private desktop.");
            app=Assembly.LoadFrom(Path.Combine(Environment.CurrentDirectory,"Luma.exe"));
            Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
            foreach(int count in new[]{0,1,2,4,9})Case(count,false);
            foreach(int count in new[]{2,4,9})Case(count,true);
            Console.WriteLine("PASS audio mixer UI and queued edits, {0} checks. Synthetic outputs only.",checks);
            return 0;
        }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
    }
}
