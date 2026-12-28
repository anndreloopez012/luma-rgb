using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Net;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Web.Script.Serialization;

partial class Luz {
    internal static string Local60{get{return Path.Combine(DataDir,"Deck-PC.json");}}
    internal static HubServer.Layout LocalDeck60(string path){
        if(File.Exists(path)){
            var l=new JavaScriptSerializer().Deserialize<HubServer.Layout>(File.ReadAllText(path));
            if(!HubServer.Valid(l))throw new InvalidDataException("Deck no válido");
            return NormalizeLayout152(l);
        }
        var p=HubServer.DefaultPad("home");
        p.cols=4;p.rows=3;
        p.keys=new List<HubServer.PadKey>();
        string[] ids={DefaultCommand152("console","tools"),null,DefaultCommand152("xbox","capture"),DefaultCommand152("steam","clip"),
            "mic","play","down","up","monitor","screen","games",DefaultCommand152("discord","mix")};
        for(int i=0;i<ids.Length;i++){
            string k=ids[i];
            p.keys.Add(k==null?null:new HubServer.PadKey{id=k,title=i==8?"CPU":i==9?"Luz":HubServer.Commands[k],tone=new[]{0,0,5,2,3,1,2,2,1,4,0,2}[i],
                wide=i==0?2:1,metric=i==8?"cpu":i==9?"scene":""});
        }
        return new HubServer.Layout{panels=new List<HubServer.Pad>{p},favorites=new List<string>()};
    }
    internal static void Atomic60(string path,string json){
#if LUMA_PARITY
        Smart115.Atomic(path,json);
#else
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{
            File.WriteAllText(tmp,json);
            if(File.Exists(path))File.Replace(tmp,path,null);
            else File.Move(tmp,path);
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
#endif
    }
    internal static int SaveLocal60(string path,HubServer.Layout x){
        if(!HubServer.Valid(x))return 400;
        if(LocalDeck60(path).revision!=x.revision)return 409;
        var copy=new JavaScriptSerializer().Deserialize<HubServer.Layout>(Json4(x));copy.revision++;
        var s=Json4(copy);
        if(System.Text.Encoding.UTF8.GetByteCount(s)>65000)return 413;
        Atomic60(path,s);x.revision=copy.revision;return 200;
    }
    static string Winpollo60(){
        try{
            string path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"WinhancedStreamingCompanion\Winpollo\config\sunshine.conf");
            if(!File.Exists(path))return "Winpollo no detectado";
            var m=System.Text.RegularExpressions.Regex.Match(File.ReadAllText(path),@"(?m)^\s*port\s*=\s*(\d+)\s*$");
            int port=m.Success?int.Parse(m.Groups[1].Value):50489;
            if(port<1024||port>65535)return "Winpollo sin señal";
            var r=(HttpWebRequest)WebRequest.Create("http://127.0.0.1:"+port+"/serverinfo");
            r.Timeout=r.ReadWriteTimeout=950;r.Proxy=null;r.AllowAutoRedirect=false;
            using(var res=r.GetResponse())using(var sr=new StreamReader(res.GetResponseStream())){
                var data=new char[8192];string s=new string(data,0,sr.ReadBlock(data,0,data.Length));
                if(s.Contains("SUNSHINE_SERVER_FREE"))return "Winpollo disponible";
                if(s.Contains("SUNSHINE_SERVER_BUSY"))return "Winpollo en sesión";
            }
        }catch{}
        return "Winpollo sin señal";
    }
    [DllImport("winmm.dll")]static extern int joyGetPosEx(uint id,[In,Out]uint[] state);
    [DllImport("xinput1_4.dll")]static extern int XInputGetState(uint id,[Out]byte[] data);
    static int PadInput60(bool navigation=false,Luz host=null){
        // The side panel and its full-width pages share the same input lease.
        // Virtual controllers are deliberately neutral for the game underneath.
        var shell=host??(Form.ActiveForm as Luz);
        int live;
        if(shell!=null&&shell.WideInput156(navigation,out live))return live;
        var b=new byte[16];
        for(uint i=0;i<4;i++)if(XInputGetState(i,b)==0){
            int buttons=BitConverter.ToUInt16(b,4),x=BitConverter.ToInt16(b,8),y=BitConverter.ToInt16(b,10);
            if(navigation)return PadMask153(buttons,x,y,b[6],b[7]);
            return buttons|(x>19000?8:x< -19000?4:y>19000?1:y< -19000?2:0);
        }
        var j=new uint[13];j[0]=52;j[1]=255;
        for(uint i=0;i<4;i++)if(joyGetPosEx(i,j)==0){
            uint pov=j[10],buttons=j[8];
            int dir=pov==0?1:pov==9000?8:pov==18000?2:pov==27000?4:j[2]<14000?4:j[2]>52000?8:j[3]<14000?1:j[3]>52000?2:0;
            return dir|((buttons&1)>0?4096:0)|((buttons&2)>0?8192:0)|((buttons&4)>0?16384:0)|((buttons&8)>0?32768:0)|((buttons&16)>0?256:0)|((buttons&32)>0?512:0)|(navigation&&(buttons&64)>0?32:0);
        }
        return navigation?-1:0;
    }
    internal static int Move60(HubServer.Pad p,int at,int dx,int dy){
        int count=p.cols*p.rows,start=at/count*count;
        var a=p.keys.ElementAtOrDefault(at);
        int x=at%p.cols+(dx>0?HubServer.Width58(a):dx),y=at/p.cols%p.rows+(dy>0?HubServer.Height58(a):dy);
        if(dx==0&&dy==0)return at;
        while(x>=0&&x<p.cols&&y>=0&&y<p.rows){
            for(int i=start;i<Math.Min(start+count,p.keys.Count);i++)
                if(p.keys[i]!=null&&HubServer.Slots58(p,i,p.keys[i]).Contains(start+y*p.cols+x))return i;
            x+=dx;y+=dy;
        }
        return at;
    }
    sealed class Sofa60:Form{
        public Action<Keys> Go;
        public Sofa60(){DoubleBuffered=true;KeyPreview=true;AutoScaleMode=AutoScaleMode.None;}
        protected override bool ProcessCmdKey(ref Message msg,Keys keys){
            if(Go!=null&&new[]{Keys.Left,Keys.Right,Keys.Up,Keys.Down,Keys.Enter,Keys.Escape,Keys.PageUp,Keys.PageDown,Keys.Tab,Keys.Space,Keys.X}.Contains(keys)){
                Go(keys);return true;
            }
            return base.ProcessCmdKey(ref msg,keys);
        }
    }
    async void ConsoleDeck60(){
        try{
            LoadLibrary();
            var l=LocalDeck60(Local60);
            await SofaView60(l);
        }catch{MessageBox.Show("Revisa la copia del Deck local. Conservamos el archivo original.","Luma Deck");}
    }
    async Task SofaView60(HubServer.Layout layout){
        using(var f=new Sofa60{Text="Luma · Consola",BackColor=bg,ClientSize=new Size(900,548)})
        using(var pulse=new Timer{Interval=36})
        using(var brush=new Button{Font=Font}){
            int panel=0,page=0,focus=0,last=-1;
            var stack=new Stack<int[]>();
            var swaps=new HashSet<HubServer.PadKey>();
            var p=layout.panels[0];
            bool working=false;
            var rects=new Dictionary<int,Rectangle>();
            long refresh=0,probe=0,repeat=0;
            var clock=Stopwatch.StartNew();
            string status="Consultando Winpollo…",note="";
            Action reset=()=>{
                p=layout.panels[panel];
                int count=p.cols*p.rows;
                focus=Enumerable.Range(page*count,count).FirstOrDefault(i=>p.keys.ElementAtOrDefault(i)!=null);
                if(focus<page*count)focus=page*count;
                note="";rects.Clear();f.Invalidate();
            };
            Action<int> flip=d=>{
                int n=Pages60(p);
                if(page+d>=0&&page+d<n){page+=d;reset();}
            };
            Action back=()=>{
                if(stack.Count==0){f.Close();return;}
                var a=stack.Pop();panel=a[0];page=a[1];reset();focus=a[2];
            };
            Func<string,bool> fire=id=>{
                if(id=="mic"){note=Mic(true)?"Micrófono silenciado":"Micrófono activo";return true;}
                if(id=="lights"||id=="tools"||id=="games"||id=="monitor"){
                    Home57();Tab42(id=="lights"?0:id=="monitor"?1:id=="games"?3:4);return true;
                }
                if(id=="toggle"){enabled=!enabled;Save();note=enabled?"Luces encendidas":"Luces apagadas";return true;}
                if(id=="fixed"||id=="screen"||id=="game"){ClearSmart();SetMode(id=="fixed"?0:id=="screen"?1:2);return true;}
                if(id.StartsWith("mode")){Profile4(id.Substring(4),true);return true;}
                if(id=="find")return Vibrate();
                if(id=="desktop"){Keys4(91,68);return true;}
                if(id=="capture"||id=="record"||id=="clip"){Keys4(91,18,(byte)(id=="capture"?44:id=="record"?82:71));return true;}
                if(id=="mute"||id=="deaf"){
                    if(Windows4("discord")==null)return false;
                    int pid;GetWindowThreadProcessId(GetForegroundWindow(),out pid);
                    using(var proc=Process.GetProcessById(pid))if(proc.ProcessName!="Discord")return false;
                    Keys4(17,16,(byte)(id=="mute"?77:68));return true;
                }
                if(id.Length==4&&id.StartsWith("obs")&&Process.GetProcessesByName("obs64").Length>0){Keys4(17,18,(byte)(111+int.Parse(id.Substring(3))));return true;}
                int idx=Array.IndexOf(mediaKeys,id=="previous"?"prev":id=="silent"?"mute":id);
                if(idx>=0){byte vk=(byte)(173+idx);keybd_event(vk,0,1,UIntPtr.Zero);keybd_event(vk,0,3,UIntPtr.Zero);return true;}
                if(id=="keyboard"||id=="mix"){Process.Start(Path.Combine(Environment.SystemDirectory,id=="mix"?"SndVol.exe":"osk.exe"));return true;}
                return OpenApp(id.StartsWith("app")?id.Substring(3):id);
            };
            Action<bool> run=async extra=>{
                var key=p.keys.ElementAtOrDefault(focus);
                if(key==null||working)return;
                if(extra&&string.IsNullOrEmpty(key.hold)){note="Sin acción secundaria";f.Invalidate();return;}
                if(!extra&&!string.IsNullOrEmpty(key.folder)){
                    if(stack.Count>=16)return;
                    stack.Push(new[]{panel,page,focus});panel=layout.panels.FindIndex(t=>t.name==key.folder);page=0;reset();return;
                }
                bool alt=swaps.Contains(key);working=true;note="";
                try{
                    foreach(var id in extra?new[]{key.hold}:alt?new[]{key.alternate}:new[]{key.id}.Concat(key.steps??new string[0])){
                        if(f.IsDisposed||!f.Visible)return;
                        if(id.StartsWith("wait"))await Task.Delay(int.Parse(id.Substring(4)));
                        else if(!fire(id)){note="Acción no disponible";return;}
                    }
                    if(!extra&&!string.IsNullOrEmpty(key.alternate)){if(alt)swaps.Remove(key);else swaps.Add(key);}
                    if(note=="")note="Acción enviada";
                }catch{note="Revisa la aplicación o el dispositivo";}
                finally{working=false;if(!f.IsDisposed)f.Invalidate();}
            };
            f.Go=k=>{
                if(k==Keys.Escape){back();return;}
                if(working)return;
                note="";
                if(k==Keys.Tab){panel=(panel+1)%layout.panels.Count;stack.Clear();page=0;reset();}
                else if(k==Keys.Enter||k==Keys.Space||k==Keys.X)run(k==Keys.X);
                else if(k==Keys.PageUp||k==Keys.PageDown)flip(k==Keys.PageUp?-1:1);
                else focus=Move60(p,focus,k==Keys.Left?-1:k==Keys.Right?1:0,k==Keys.Up?-1:k==Keys.Down?1:0);
                if(!f.IsDisposed)f.Invalidate();
            };
            f.MouseDown+=(s,e)=>{
                if(e.Y<75){if(e.X<75)back();else if(e.X<460)f.Go(Keys.Tab);return;}
                if(e.Y>481){if(e.X>760)flip(e.X<830?-1:1);return;}
                foreach(var pair in rects)if(pair.Value.Contains(e.Location)){focus=pair.Key;run(e.Button==MouseButtons.Right);break;}
            };
            f.Paint+=(s,e)=>{
                var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
                using(var wash=new LinearGradientBrush(f.ClientRectangle,C(0x212443),C(0x0c111d),36f))g.FillRectangle(wash,f.ClientRectangle);
                Title54(g,"‹",new Rectangle(15,5,50,62),35,lav,true);
                Title54(g,"LUMA   /   CONSOLA",new Rectangle(78,9,342,19),12,lav);
                Title54(g,(panel==0?"Esta PC":p.name)+"    ⌄",new Rectangle(78,27,390,40),24,white);
                Title54(g,status,new Rectangle(518,15,245,43),16,status.Contains("disponible")||status.Contains("sesión")?mint:muted,true);
                Title54(g,DateTime.Now.ToString("HH:mm"),new Rectangle(766,12,108,48),25,white,true);
                rects.Clear();
                int count=p.cols*p.rows,sw=854/p.cols,sh=404/p.rows;
                for(int at=page*count;at<Math.Min((page+1)*count,p.keys.Count);at++){
                    var key=p.keys[at];if(key==null)continue;
                    var r=new Rectangle(26+at%p.cols*sw,75+at/p.cols%p.rows*sh,sw*HubServer.Width58(key)-9,sh*HubServer.Height58(key)-9);
                    rects[at]=r;var state=g.Save();g.TranslateTransform(r.Left,r.Top);
                    if(key.id=="console"&&string.IsNullOrEmpty(key.metric)&&r.Width>=290&&r.Height>=84){
                        var tile=new Rectangle(2,2,r.Width-5,r.Height-5);
                        using(var shape=Round(2,2,tile.Width,tile.Height,15))
                        using(var light=new LinearGradientBrush(tile,C(0x373074),C(0x182e58),15f)){
                            g.FillPath(light,shape);g.SetClip(shape);
                            float x=r.Width-74,y=r.Height*.49f;
                            for(int n=0;n<12;n++)using(var ink=new Pen(A(24+n*7,n%2==0?lav:mint),2)){
                                g.DrawBezier(ink,x-144,r.Height+12,x-78,r.Height-10-n*5,x-14,y+52-n*13,x+103,-20+n*6);
                            }
                            using(var ring=new Pen(mint,4))g.DrawArc(ring,x-33,y-33,66,66,-51,284);
                            using(var ink=new SolidBrush(white))g.FillPolygon(ink,new[]{new PointF(x-9,y-16),new PointF(x+16,y),new PointF(x-9,y+16)});
                            Title54(g,"ABRIR BIBLIOTECA",new Rectangle(24,r.Height/2-33,r.Width-160,21),12,mint);
                            Title54(g,key.title,new Rectangle(22,r.Height/2-10,r.Width-151,43),30,white);
                            g.ResetClip();
                        }
                    }else{
                        var face=key;
                        if(swaps.Contains(key)){face=key.Copy59();face.id=key.alternate;face.steps=null;}
                        DeckFace(brush,g,face,at==focus,new Rectangle(Point.Empty,r.Size));
                    }
                    if(at==focus)using(var edge=new Pen(mint,3))using(var path=Round(-1,-1,r.Width+1,r.Height+1,16))g.DrawPath(edge,path);
                    g.Restore(state);
                }
                if(rects.Count==0)Title54(g,"Añade teclas en el editor de Esta PC",new Rectangle(80,220,740,60),24,white,true);
                Title54(g,"A   Elegir      B   Volver      X   Secundaria      Y   Panel",new Rectangle(28,486,403,44),14,white);
                Title54(g,note==""?PageLabel60(p,page):note,new Rectangle(432,486,314,44),15,mint,true);
                Title54(g,"‹    "+(page+1)+" / "+Pages60(p)+"    ›",new Rectangle(751,486,130,44),20,lav,true);
            };
            pulse.Tick+=async delegate{
                if(f.IsDisposed||!f.Visible)return;
                long now=clock.ElapsedMilliseconds;
                if(now>=refresh){refresh=now+1000;Update42();f.Invalidate();}
                if(now>=probe){probe=now+6000;status=await Task.Run((Func<string>)Winpollo60);return;}
                if(!PagePad156(f)||Front57==null||Front57.View!=f){last=-1;return;}
                int btn=PadInput60(false,this);
                if(last<0||btn==0){last=btn;return;}
                if((btn&0xf000)!=0&&(last&btn&0xf000)!=0){last=btn;return;}
                if(btn==last&&(btn>15||now<repeat))return;
                repeat=now+(btn==last?145:370);last=btn;
                if((btn&8192)!=0)f.Go(Keys.Escape);else if((btn&4096)!=0)f.Go(Keys.Enter);
                else if((btn&16384)!=0)f.Go(Keys.X);else if((btn&32768)!=0)f.Go(Keys.Tab);
                else if((btn&768)!=0)flip((btn&256)!=0?-1:1);
                else if((btn&15)!=0)f.Go((btn&1)!=0?Keys.Up:(btn&2)!=0?Keys.Down:(btn&4)!=0?Keys.Left:Keys.Right);
            };
            reset();pulse.Start();await Page57(f,2);
        }
    }
}
