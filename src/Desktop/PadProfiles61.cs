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
        foreach(var name in more.Concat(profiles.Keys).Select(PadName61))games.Add(name);
        if(rules!=null)foreach(var name in rules.Keys)games.Add(name);
        foreach(var name in padPrefs61.Keys){
            if(name.StartsWith("g:")||name.StartsWith("v:"))games.Add(name.Substring(2));
        }
        try{
            var path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"ManbaConsola\juegos-locales.txt");
            if(File.Exists(path)&&new FileInfo(path).Length<65536)
                foreach(var name in File.ReadAllLines(path))if(name.Length>0&&name.Length<240)games.Add(name);
        }catch(IOException){}catch(UnauthorizedAccessException){}
        foreach(var title in Games62())games.Add(title);
        games.Add(gameTitle);games.Add(padGame61);
        return games.Where(x=>!String.IsNullOrWhiteSpace(x)).OrderBy(x=>x,StringComparer.CurrentCultureIgnoreCase).ToArray();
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
            var active=gameTitle??"";
            if(active==""){
                var exe=PadName61(currentPath);
                if(exe!=""&&(Layout62(exe)!=""||Virtual62(exe)||GetPads62().pads.Any(p=>Prefs62.tuning.ContainsKey(Key62(p.id,exe)))||Prefs62.identities.ContainsKey(Key62("",exe))||Prefs62.identities.ContainsKey(Key62(Id62,exe))))active=exe;
            }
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
                padGame61=active;
            }
            var click=new FileInfo(Path.Combine(wd,"padclick61.txt"));
            if(click.Exists&&click.Length>0&&click.Length<=64&&(click.Attributes&FileAttributes.ReparsePoint)==0&&
                (now-click.LastWriteTimeUtc).TotalSeconds<10){
                long stamp;var choice=WidgetChoice61(File.ReadAllText(click.FullName),padSeen61,now.Ticks,out stamp);
                if(choice!=""){padSeen61=stamp;padTemporary61=choice=="auto"?"":choice;padWidget61="";}
            }
            var profile=loadout62!=""?loadout62:active;
            var mode=padTemporary61!=""?padTemporary61:Layout62(profile);
            if(mode=="")mode=Layout62("");
            var next=PadResult61(GetPads62().xboxForced?"xbox":mode,Calibrated62());
            var dest=Policy63(profile)=="auto"&&Virtual62(active)?active:"";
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
        return Fit42(p.name,34)+(padTemporary61!=""?"  ·  Temporal":p.virtualOn?"  ·  Xbox virtual":"  ·  Conectado");
    }

    void PadCalibrate61(){
        string target=Id62;
        if(CurrentPad62==null){MessageBox.Show(this,"Enciende o elige un mando en Ajustes.","Luma");return;}
        using(var dialog=new Form{Text="Luma   ·   Calibrar mando",FormBorderStyle=FormBorderStyle.FixedDialog,
            StartPosition=FormStartPosition.CenterScreen,ClientSize=new Size(526,344),MaximizeBox=false,MinimizeBox=false,
            ShowInTaskbar=false,KeyPreview=true,BackColor=Color.FromArgb(12,23,37),ForeColor=Color.White})
        using(var timer=new System.Windows.Forms.Timer{Interval=25}){
            int step=0;bool released=false,done=false;
            string sequence="",letters="ABXY";
            string[] places={"abajo","derecha","izquierda","arriba"};
            string notice="Suelta los cuatro botones para empezar";
            var apply=new Button{Text="Guardar",Bounds=new Rectangle(342,274,150,42),FlatStyle=FlatStyle.Flat,Enabled=false,
                BackColor=Color.FromArgb(79,229,197),ForeColor=Color.FromArgb(9,30,44),Cursor=Cursors.Hand};
            var cancel=new Button{Text="Cancelar",Bounds=new Rectangle(34,274,130,42),FlatStyle=FlatStyle.Flat,DialogResult=DialogResult.Cancel};
            var reset=new Button{Text="Restablecer",Bounds=new Rectangle(174,274,150,42),FlatStyle=FlatStyle.Flat};
            dialog.Controls.AddRange(new Control[]{apply,cancel,reset});dialog.CancelButton=cancel;
            reset.Click+=delegate{Prefs62.calibration[target]="ABXY";Store62();dialog.Close();};
            apply.Click+=delegate{if(done&&PadOrder61(sequence)&&Id62==target&&CurrentPad62!=null){Prefs62.calibration[target]=sequence;Store62();dialog.Close();}};
            dialog.Paint+=delegate(object sender,PaintEventArgs e){
                var g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                using(var small=new Font("Segoe UI Semibold",11))
                using(var title=new Font("Segoe UI Semibold",22))
                using(var accent=new SolidBrush(Color.FromArgb(105,241,215)))
                using(var dim=new SolidBrush(Color.FromArgb(164,190,211)))
                using(var normal=new SolidBrush(Color.FromArgb(34,54,74))){
                    g.DrawString("MANDO     /     "+(done?"LISTO":(step+1)+" DE 4"),small,accent,30,24);
                    g.DrawString(done?"Distribución reconocida":"Pulsa el botón de "+places[step],title,Brushes.White,28,52);
                    for(int i=0;i<4;i++){
                        float x=40+i*117;
                        g.FillEllipse(i<=step?accent:normal,x,117,72,72);
                        g.DrawString(new[]{"↓","→","←","↑"}[i],title,i<=step?normal:dim,x+21,132);
                    }
                    g.DrawString(notice,small,dim,new RectangleF(32,206,460,57));
                }
            };
            timer.Tick+=delegate{
                int count;int bits=ReadFace61(out count);
                var last=notice;var before=step;
                if(count!=1||bits<0||Id62!=target||CurrentPad62==null){notice="Vuelve a conectar el mando seleccionado.";released=false;}
                else if(bits==0){released=true;notice="Pulsa y suelta el botón indicado en tu mando.";}
                else if(released){
                    released=false;
                    int slot=Array.IndexOf(new[]{1,2,4,8},bits);
                    if(slot<0||sequence.Contains(letters[slot]))notice="Pulsación repetida. Suelta los botones y vuelve a probar.";
                    else{
                        sequence+=letters[slot];step++;
                        if(step==4){
                            timer.Stop();done=true;apply.Enabled=true;
                            notice="Los cuatro botones son distintos. Guarda para aplicar a tus perfiles.";
                        }else notice="Suelta antes de continuar.";
                    }
                }
                if(last!=notice||before!=step)dialog.Invalidate();
            };
            timer.Start();dialog.ShowDialog(this);
        }
    }
}
