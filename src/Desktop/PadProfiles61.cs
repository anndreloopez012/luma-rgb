using System;
using System.Collections.Generic;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Drawing;
using System.Linq;
using System.Text;
using Microsoft.Win32;
using System.Windows.Forms;
using System.Web.Script.Serialization;

partial class Luz
{
    const string Faces61="ABXY";
    const string PadLink61=@"Local\Luma.Faces61";
    static string PadFolder61 {get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"LumaPC");}}
    Dictionary<string,string> padPrefs61;
    string padGame61="",padTemporary61="",padWritten61="",padWidget61="";
    long padSeen61=DateTime.UtcNow.Ticks;
    DateTime padLastGame61;
    bool padWriting61;
    static string PadName61(string path){
        try{return Path.GetFileNameWithoutExtension(path??"")??"";}catch{return "";}
    }
    // Only an explicit executable selection creates a path profile. An older
    // name rule continues to cover any other installation, even on a new PC.
    static string PathId68(string file){
        try{
            if(String.IsNullOrWhiteSpace(file)||!Path.IsPathRooted(file)||PadFile61(file)==""||
               PadName61(file).Length>240||Path.GetPathRoot(file).Length<=1)return "";
            string full=Path.GetFullPath(file);
            // Keep the public profile key short and opaque. Never serialize
            // the install folder or username.
            return "@path68-"+GameCode62(full);
        }catch{return "";}
    }
    string GameName68(string id){
        string name;
        if(!String.IsNullOrEmpty(id)&&Prefs62.names68.TryGetValue(id,out name)&&
           !String.IsNullOrWhiteSpace(name)&&name.Length<=240&&name.IndexOfAny(Path.GetInvalidFileNameChars())<0)
            return name;
        return IsTitle158(id)?"":id??"";
    }
    string GameLabel68(string id){
        string label=PadLabel158(id);if(label!="")return label;
        var name=GameName68(id);
        return name==id||String.IsNullOrEmpty(id)?name:name+"  ·  "+id.Substring(Math.Max(0,id.Length-6)).ToUpperInvariant();
    }
    string ProfileKey68(string file){
        string id=PathId68(file);
        return id!=""&&Prefs62.names68.ContainsKey(id)?id:PadName61(file);
    }
    static void MigrateValues68<T>(Dictionary<string,T> rows,string from,string to,Func<T,T> copy){
        string suffix=Key62("",from);
        foreach(var pair in rows.Where(p=>p.Key.EndsWith(suffix,StringComparison.OrdinalIgnoreCase)).ToArray()){
            var target=Key62(pair.Key.Substring(0,pair.Key.Length-suffix.Length),to);
            if(!rows.ContainsKey(target))rows[target]=copy(pair.Value);
        }
    }
    string BindPath68(string file,bool persist){
        string id=PathId68(file),name=PadFile61(file);
        if(id==""||name=="")return "";
        var p=Prefs62;
        if(p.names68.ContainsKey(id))return id;
        MigrateValues68(p.maps,name,id,x=>x);
        MigrateValues68(p.identities,name,id,x=>x);
        MigrateValues68(p.tuning,name,id,x=>x==null?null:x.Copy());
        MigrateValues68(p.outputs,name,id,x=>x);
        string legacy=PadRead61(name);
        if(!p.maps.ContainsKey(Key62("",id))&&PadSelect61(legacy))p.maps[Key62("",id)]=legacy;
        if(PadVirtual61(name)&&Id62!=""&&!p.outputs.ContainsKey(Key62(Id62,id)))p.outputs[Key62(Id62,id)]=true;
        p.names68[id]=name;
        if(persist)Store62(false);
        return id;
    }
    internal static bool PadOrder61(string value){
        return value!=null&&value.Length==4&&Faces61.All(c=>value.Contains(c));
    }
    internal static string PadResult61(string profile,string calibration){
        var order=PadOrder61(profile)?profile:profile=="switch"?"BAYX":Faces61;
        if(!PadOrder61(calibration))calibration=Faces61;
        return new string(Faces61.Select(c=>order[calibration.IndexOf(c)]).ToArray());
    }
    internal static bool PadSelect61(string input){
        return input=="xbox"||input=="ps"||input=="switch"||PadOrder61(input);
    }
    void ReadPad61(){
        if(padPrefs61!=null)return;
        padPrefs61=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        try{
            using(var k=Registry.CurrentUser.OpenSubKey(key)){
                var json=k==null?"{}":Convert.ToString(k.GetValue("ControllerProfiles61","{}"));
                if(json.Length>160000)return;
                var items=new JavaScriptSerializer().Deserialize<Dictionary<string,string>>(json);
                if(items!=null)foreach(var a in items.Take(2000)){
                    if(a.Key.Length<=270&&PadSelect61(a.Value))padPrefs61[a.Key]=a.Value;
                }
            }
        }catch{}
    }
    string PadValue61(string id,string fallback){
        ReadPad61();string value;
        return padPrefs61.TryGetValue(id,out value)?value:fallback;
    }
    string[] PadGames61(){
        ReadPad61();
        var games=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach(var name in more.Concat(profiles.Keys).Select(ProfileKey68))games.Add(name);
        if(rules!=null)foreach(var name in rules.Keys)games.Add(name);
        foreach(var name in padPrefs61.Keys){
            if(name.StartsWith("g:")||name.StartsWith("v:"))games.Add(name.Substring(2));
        }
        try{
            foreach(var folder in new[]{@"ManbaConsola",@"LumaPC\Controller"}){
            var path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),folder,"juegos-locales.txt");
            if(File.Exists(path)&&new FileInfo(path).Length<65536)
                foreach(var name in File.ReadAllLines(path))if(name.Length>0&&name.Length<240)games.Add(name);
            }
        }catch(IOException){}catch(UnauthorizedAccessException){}
        foreach(var title in Games62())games.Add(title);
        foreach(var name in Prefs62.names68.Keys)games.Add(name);
        foreach(var id in Prefs62.titles158.Keys)if(IsTitle158(id))games.Add(id);
        if(!String.IsNullOrEmpty(gameTitle))games.Add(ProfileKey68(currentPath));
        games.Add(padGame61);
        return games.Where(x=>!String.IsNullOrWhiteSpace(x)).OrderBy(GameLabel68,StringComparer.CurrentCultureIgnoreCase).ToArray();
    }
    string PadRead61(string game){
        return String.IsNullOrEmpty(game)?PadValue61("default","xbox"):PadValue61("g:"+game,"");
    }
    void PadSetting61(string id,string value){
        ReadPad61();
        if(value=="")padPrefs61.Remove(id);
        else if(PadSelect61(value))padPrefs61[id]=value;
        else return;
        using(var k=Registry.CurrentUser.CreateSubKey(key)){
            k.SetValue("ControllerProfiles61",new JavaScriptSerializer().Serialize(padPrefs61));
        }
        padTemporary61="";padWritten61="";padWidget61="";
        PadTick61();
    }
    void PadSave61(string game,string value){
        PadSetting61(String.IsNullOrEmpty(game)?"default":"g:"+game,value);
    }
    bool PadVirtual61(string game){return !String.IsNullOrEmpty(game)&&PadValue61("v:"+game,"")=="xbox";}
    void SetPadVirtual61(string game,bool on){
        if(!String.IsNullOrWhiteSpace(game))PadSetting61("v:"+game,on?"xbox":"");
    }
    static bool PadWrite61(string dir,string file,string value){
        try{
            if(!Directory.Exists(dir))return false;
            string dest=Path.Combine(dir,file),temp=dest+".new";
            if(File.Exists(dest)&&(File.GetAttributes(dest)&FileAttributes.ReparsePoint)!=0)return false;
            if(File.Exists(temp)&&(File.GetAttributes(temp)&FileAttributes.ReparsePoint)!=0)return false;
            File.WriteAllText(temp,value,new UTF8Encoding(false));
            if(File.Exists(dest))File.Replace(temp,dest,null);else File.Move(temp,dest);
            return true;
        }catch{return false;}
    }
    internal static string WidgetChoice61(string input,long seen,long utc,out long stamp){
        stamp=0;var fields=(input??"").Trim().Split(' ');
        if(fields.Length!=2||!long.TryParse(fields[0],out stamp)||stamp<=seen||
            stamp<utc-TimeSpan.TicksPerSecond*8||stamp>utc+TimeSpan.TicksPerSecond)return "";
        string action=fields[1];
        return action=="auto"||action=="xbox"||action=="ps"||action=="switch"?action:"";
    }
    void PadTick61(){
        if(padWriting61)return;
        padWriting61=true;
        try{
            var now=DateTime.UtcNow;
            var path=currentPath;
            var active=gameTitle??"";
            var exact=PathId68(path);
            if(exact!=""&&Prefs62.names68.ContainsKey(exact))active=exact;
            if(active==""){
                var exe=PadName61(path);
                if(exe!=""&&(Layout62(exe)!=""||Virtual62(exe)||GetPads62().pads.Any(p=>Prefs62.tuning.ContainsKey(Key62(p.id,exe)))||Prefs62.identities.ContainsKey(Key62("",exe))||Prefs62.identities.ContainsKey(Key62(Id62,exe))))active=exe;
            }
            active=ForegroundPad158(active);
            if(active!=""&&active.Length<=240&&active.IndexOfAny(Path.GetInvalidFileNameChars())<0){
                padLastGame61=now;
            }else{
                // Game Bar can take focus temporarily. Keep the active title in that overlay.
                active="";
                string app=PadName61(currentPath).ToLowerInvariant();
                if(app=="gamebar"||app=="gamebarftserver"||app=="lumapanel"||app=="applicationframehost"||
                   (now-padLastGame61).TotalMilliseconds<1500)active=padGame61;
            }
            if(!String.Equals(active,padGame61,StringComparison.OrdinalIgnoreCase)){
                if(IsTitle158(active))loadout62=padTemporary61="";
                padGame61=active;
            }
            var click=new FileInfo(Path.Combine(wd,"padclick61.txt"));
            if(click.Exists&&click.Length>0&&click.Length<=64&&(click.Attributes&FileAttributes.ReparsePoint)==0&&
                (now-click.LastWriteTimeUtc).TotalSeconds<10){
                long stamp;var choice=WidgetChoice61(File.ReadAllText(click.FullName),padSeen61,now.Ticks,out stamp);
                if(choice!=""){padSeen61=stamp;padTemporary61=choice=="auto"?"":choice;padWidget61="";}
            }
            var profile=loadout62!=""?loadout62:active;
            var mode=ResolveMode158(profile);
            var next=PadResult61(GetPads62().xboxForced?"xbox":mode,Calibrated62(CurrentPad62,profile));
            var dest=Policy63(profile)=="auto"&&Virtual62(active)?GameName68(active):"";
            var cache=next+"|"+dest;
            if(cache!=padWritten61){
                Directory.CreateDirectory(PadFolder61);
                if(PadWrite61(PadFolder61,"mando61.activo",next)&&PadWrite61(PadFolder61,"mando61.juego",dest))padWritten61=cache;
            }
            Publish62(mode,next,profile,dest);
            var label=PadOrder61(mode)?"custom":mode;
            if(label!=padWidget61&&PadWrite61(wd,"pad61.txt",label))padWidget61=label;
        }catch(IOException){}catch(UnauthorizedAccessException){}
        finally{padWriting61=false;}
    }

    static int ReadFace61(out int count){
        count=0;
        try{
            using(var link=MemoryMappedFile.OpenExisting(PadLink61,MemoryMappedFileRights.Read))
            using(var reader=link.CreateViewAccessor(0,16,MemoryMappedFileAccess.Read)){
                long elapsed=DateTime.UtcNow.Ticks-reader.ReadInt64(0);
                if(elapsed<0||elapsed>TimeSpan.TicksPerSecond*3)return -1;
                count=reader.ReadInt32(8);
                return reader.ReadInt32(12);
            }
        }catch{return -1;}
    }
    string PadStatus61(){
        var p=CurrentPad62;
        if(p==null)return Prefs62.selected==""?"Conecta un mando compatible":"Dispositivo sin conexión · revisa Ajustes";
        return Fit42(p.name,34)+(padTemporary61!=""?"  ·  Temporal":p.outputStatus=="fallback"?"  ·  Físico":p.virtualOn?(p.activeOutput=="ps"?"  ·  DualShock 4":"  ·  Xbox virtual"):"  ·  Conectado");
    }

    async void PadCalibrate61(string game){
        string target=Id62;
        if(CurrentPad62==null){MessageBox.Show(this,"Enciende o elige un mando en Ajustes.","Luma");return;}
        using(var dialog=new StudioForm117{Name="PadCalibration61",Text="Luma   ·   Calibrar mando",FormBorderStyle=FormBorderStyle.FixedDialog,
            StartPosition=FormStartPosition.CenterScreen,ClientSize=new Size(884,540),MaximizeBox=false,MinimizeBox=false,
            AutoScaleMode=AutoScaleMode.None,ShowInTaskbar=false,KeyPreview=true,BackColor=Studio117.Base,ForeColor=Color.White})
        using(var timer=new System.Windows.Forms.Timer{Interval=25}){
            int step=0;bool released=false,done=false;
            string sequence="",letters="ABXY";
            string[] places={"abajo","derecha","izquierda","arriba"};
            string notice="Suelta los cuatro botones para empezar";
            var apply=new StudioButton117(dialog,"Guardar",679,473,199,50,()=>{}){Enabled=false,BackColor=C(0x514285)};
            var cancel=new StudioButton117(dialog,"Cancelar",6,473,154,50,()=>{}){DialogResult=DialogResult.Cancel};
            var reset=new StudioButton117(dialog,"Restablecer",173,473,157,50,()=>{});
            dialog.CancelButton=cancel;
            Action<string> save=map=>{
                if(CurrentPad62==null||Id62!=target){
                    notice="Vuelve a conectar el mando seleccionado.";
                    dialog.Invalidate();return;
                }
                try{ClaimPad158(game);Prefs62.calibration[game==""?target:Key62(target,game)]=map;Store62(false);}
                catch{notice="No se pudo guardar la calibración. Vuelve a intentarlo.";dialog.Invalidate();return;}
                dialog.Close();
            };
            reset.Click+=delegate{save("ABXY");};
            apply.Click+=delegate{if(done&&PadOrder61(sequence))save(sequence);};
            dialog.Paint+=delegate(object sender,PaintEventArgs e){
                var g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                var sea=Studio117.Sea;var violet=Studio117.Violet;var text=Studio117.Paper;var dim=Studio117.Dim;
                var tile=Studio117.Tile;var edge=Studio117.Border;
                Studio117.Heading(g,0xe7fc,game==""?"Calibrar mando":"Calibrar para este juego",368,525);
                Studio117.Text(g,done?"CONFIGURACIÓN LISTA":"PASO   "+(step+1)+"   /   4",new Rectangle(574,9,300,43),14,done?sea:violet,true,true);
                Studio117.Plate(g,new Rectangle(5,76,510,368),Studio117.Tint(tile,violet,11),tile,edge,20);
                Studio117.Plate(g,new Rectangle(529,76,350,368),Studio117.Tint(tile,sea,9),tile,edge,20);
                Studio117.Text(g,done?"Distribución reconocida":"Pulsa el botón de "+places[step],new Rectangle(30,94,460,48),25,text,true);
                Studio117.Text(g,"Sigue la posición física, sin importar la letra.",new Rectangle(31,141,453,31),15,dim);
                var pos=new[]{new Point(704,348),new Point(790,263),new Point(618,263),new Point(704,178)};
                var arrows=new[]{0xe74b,0xe72a,0xe72b,0xe74a};
                for(int i=0;i<4;i++){
                    bool known=i<sequence.Length,active=i==step;
                    var tint=known?sea:active?violet:dim;var center=pos[i];
                    int x=29+i*116;
                    Studio117.Plate(g,new Rectangle(x,195,103,110),Studio117.Tint(tile,tint,active?22:8),tile,active||known?tint:edge,14);
                    Studio117.Text(g,(i+1).ToString("00"),new Rectangle(x+12,203,42,22),12,tint,true);
                    if(known)Studio117.Glyph(g,0xe73e,new Rectangle(x+66,202,30,21),14,sea);
                    Studio117.Glyph(g,arrows[i],new Rectangle(x,223,103,41),23,tint);
                    Studio117.Text(g,char.ToUpper(places[i][0])+places[i].Substring(1),new Rectangle(x,264,103,30),15,text,true,true);
                    var part=new Rectangle(center.X-35,center.Y-35,70,70);
                    using(var fill=new SolidBrush(active?tint:Studio117.Tint(tile,tint,known?22:6)))
                    using(var stroke=new Pen(active?text:known?tint:C(0x55596d),active?2f:1.2f)){
                        g.FillEllipse(fill,part);g.DrawEllipse(stroke,part);
                    }
                    if(known)Studio117.Text(g,sequence[i].ToString(),part,29,tint,true,true);
                    else Studio117.Glyph(g,arrows[i],part,24,active?Studio117.Base:dim);
                }
                Studio117.Glyph(g,0xe7fc,new Rectangle(667,236,74,56),29,dim);
                Studio117.Text(g,"VISTA DEL MANDO",new Rectangle(540,95,328,32),13,sea,true,true);
                Studio117.Text(g,"Los botones guardados aparecen con su letra.",new Rectangle(548,395,311,37),13,dim,false,true,true);
                Studio117.Badge(g,done?0xe73e:0xe946,29,349,42,done?sea:violet);
                Studio117.Text(g,notice,new Rectangle(86,324,401,92),16,text,false,false,true);
            };
            timer.Tick+=delegate{
                if(dialog.IsDisposed||!dialog.Visible){timer.Stop();released=false;return;}
                if(!PagePad156(dialog)){released=false;return;}
                var physical=GetPads62().pads.FirstOrDefault(p=>p.id==target);
                int bits=physical==null?-1:physical.bits;
                var last=notice;var before=step;
                if(bits<0||Id62!=target){notice="Vuelve a conectar el mando seleccionado.";released=false;}
                else if(done){
                    if(bits==0)released=true;
                    else if(released){
                        released=false;
                        int slot=Array.IndexOf(new[]{1,2,4,8},bits);
                        if(slot>=0&&letters[slot]==sequence[0])apply.PerformClick();
                        else if(slot>=0&&letters[slot]==sequence[1])cancel.PerformClick();
                        return;
                    }
                    notice="Botón inferior para guardar · botón derecho para cancelar.";
                }
                else if(bits==0){released=true;notice="Pulsa y suelta el botón indicado en tu mando.";}
                else if(released){
                    released=false;
                    int slot=Array.IndexOf(new[]{1,2,4,8},bits);
                    if(slot<0||sequence.Contains(letters[slot]))notice="Pulsación repetida. Suelta los botones y vuelve a probar.";
                    else{
                        sequence+=letters[slot];step++;
                        if(step==4){
                            done=true;apply.Enabled=true;
                            notice="Botón inferior para guardar · botón derecho para cancelar.";
                        }else notice="Suelta antes de continuar.";
                    }
                }
                if(last!=notice||before!=step)dialog.Invalidate();
            };
            // Embedded forms may only receive VisibleChanged when the host reappears.
            // Check visibility in Tick as well and require a fresh button release.
            dialog.VisibleChanged+=delegate{
                released=false;
                if(dialog.Visible&&!dialog.IsDisposed&&!dialog.Disposing)timer.Start();else timer.Stop();
            };
            try{
                if(standalone57)dialog.ShowDialog(this);
                else await Page57(dialog,Current57);
            }catch{
                if(!stop&&!IsDisposed)MessageBox.Show(this,"No se pudo abrir la calibración del mando.","Luma");
            }
        }
    }
}
