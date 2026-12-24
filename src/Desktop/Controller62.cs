using System;
using System.Collections.Generic;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using Microsoft.Win32;

partial class Luz {
    // Only normalized axis values and local, opaque identifiers cross this boundary.
    internal sealed class LivePad62 {
        public long session81=0,route81=0,edgeAt81=-1;
        public int player132=0;
#if LUMA_PARITY
        public int mask161=-1,edge161,stamp161;
#endif
        public int preferred152=0,menu152=0,accept152=0,battery152=-1,press152=0,sequence152=0;
        public bool remember152=false;
        public int downEdges81=0,sentEdges81=0,motion81=0,gz81=0;
        public int feedback81=0,motor81=0,motorErrors81=0,motorStops81=0,accel101=-1;
        public string rumbleLink81="";
        public bool down81=false,hasDown81=false;
        public string id="",name="",family="",guid="";
        public string activeOutput="none",provider="none",outputStatus="disconnected",output="auto";
        public bool outputNeutral=false,motionSupported=false,hidden=false,compatibleHide=false;
        public bool face=false,gyro=false,rumble=false,leftStick=false,rightStick=false,lt=false,rt=false,stable=false,serial=false,virtualOn=false,sdl=false;
        public int lx=0,ly=0,rx=0,ry=0,l=0,r=0,gx=0,gy=0,bits=0,tx=0,ty=0,ux=0,uy=0,tl=0,tr=0;
    }
    internal sealed class Pads62 {
        public long pulseAck81=0;
        public bool pulseAccepted81=false;
        public long roomAck152=0;
        public bool roomSaved152=false,roomOnline152=false;
        public string id="";
        [ScriptIgnore] public long sample68;
        public LivePad62[] pads=new LivePad62[0];
        public long test=0,center=0;
        public string provider="none",output="auto",activeOutput="none",outputStatus="disconnected",hideStatus="off";
        public bool xboxForced=false,outputNeutral=false,vigemAvailable=false,ds4Available=false;
        public bool result=false,centerOk=false,virtualAvailable=false,virtualEnabled=false,gyroEnabled=false;
    }
    internal sealed class Tuning62 {
        public int left=100,right=100,deadL=0,deadR=0,triggerL=0,triggerR=0,maxL=100,maxR=100,rumble=100,gyro=100;
        public bool invertX=false,invertY=false,useGyro=true;
        public Tuning62 Copy(){return (Tuning62)MemberwiseClone();}
        public bool Valid(){
            return left>=25&&left<=200&&right>=25&&right<=200&&deadL>=0&&deadL<=45&&deadR>=0&&deadR<=45
                && triggerL>=0&&triggerR>=0&&triggerL<=90&&triggerR<=90&&maxL<=100&&maxR<=100
                &&maxL>=triggerL+10&&maxR>=triggerR+10&&rumble>=0&&rumble<=100&&gyro>=0&&gyro<=200;
        }
    }
    internal sealed class Devices62 {
        public string selected="";
        public bool viiper81=false;
        public Dictionary<string,Tuning62> tuning=new Dictionary<string,Tuning62>();
        public Dictionary<string,string> calibration=new Dictionary<string,string>();
        public Dictionary<string,string> maps=new Dictionary<string,string>();
        public Dictionary<string,string> identities=new Dictionary<string,string>();
        public Dictionary<string,bool> outputs=new Dictionary<string,bool>();
        public Dictionary<string,string> names68=new Dictionary<string,string>();
        public Dictionary<string,string> titles158=new Dictionary<string,string>();
    }
    Devices62 prefs62;
    string loadout62="",sent62="",face62="",display62="",published62="";
    long test62,center62;
    int previewRumble62;
    DateTime read62;
    Pads62 latest62;
    static bool GoodId62(string id){return id!=null&&Regex.IsMatch(id,@"\A[0-9a-f]{24}\z");}
    // Bridges before 13.2 expose only the array order.
    static int Player132(LivePad62 pad,int index){
        return pad!=null&&pad.player132>=1&&pad.player132<=16?pad.player132:index+1;
    }
    internal static Pads62 Decode62(byte[] data){
        if(data==null||data.Length<2||data.Length>32756)return null;
        try{
            var snapshot=new JavaScriptSerializer{MaxJsonLength=32768,RecursionLimit=8}.Deserialize<Pads62>(Encoding.UTF8.GetString(data));
            if(snapshot==null||snapshot.pads==null||snapshot.pads.Length>64)return null;
            foreach(var p in snapshot.pads){
                if(p==null||!GoodId62(p.id)||p.name==null||p.name.Length>300)return null;
                p.name=Regex.Replace(p.name,@"[\x00-\x1F]"," ").Trim();
            }
            return snapshot;
        }catch{return null;}
    }
    Func<Pads62> padFeed62=null;
    Pads62 GetPads62(){
        if(padFeed62!=null)return padFeed62();
        var now=DateTime.UtcNow;
        if(now>=read62&&now-read62<TimeSpan.FromMilliseconds(44)&&latest62!=null)return latest62;
        read62=now;
        try{
            using(var link=MemoryMappedFile.OpenExisting(@"Local\Luma.Pads62",MemoryMappedFileRights.Read))
            using(var r=link.CreateViewAccessor(0,32768,MemoryMappedFileAccess.Read)){
                for(int n=0;n<3;n++){
                    long t=r.ReadInt64(0);int size=r.ReadInt32(8);
                    if(t==0)continue;
                    if(t>now.Ticks+10000000||now.Ticks-t>25000000L||size<2||size>32756)break;
                    var bytes=new byte[size];r.ReadArray(12,bytes,0,size);
                    if(r.ReadInt64(0)==t){
                        var snapshot=Decode62(bytes)??new Pads62();
                        snapshot.sample68=t;return latest62=snapshot;
                    }
                }
                if(latest62!=null&&r.ReadInt64(0)==0)return latest62;
            }
        }catch(IOException){}catch(UnauthorizedAccessException){}catch(ArgumentException){}
        return latest62=new Pads62();
    }
    Devices62 Prefs62 {
        get{
            if(prefs62==null){
                try{
                    using(var k=Registry.CurrentUser.OpenSubKey(key)){
                        string json=k==null?"{}":k.GetValue("Pads62","{}") as string;
                        if(json!=null&&json.Length<=500000){
                            var p=new JavaScriptSerializer().Deserialize<Devices62>(json);
                            if(p!=null&&p.maps!=null&&p.outputs!=null&&p.tuning!=null&&p.calibration!=null){
                                if(!GoodId62(p.selected))p.selected="";
                                if(p.identities==null)p.identities=new Dictionary<string,string>();
                                if(p.names68==null)p.names68=new Dictionary<string,string>();
                                if(p.titles158==null)p.titles158=new Dictionary<string,string>();
                                prefs62=p;
                            }
                        }
                    }
                }catch{}
                if(prefs62==null)prefs62=new Devices62();
            }
            return prefs62;
        }
    }
    void Store62(bool changeSelection=true){
        try{
            var json=new JavaScriptSerializer().Serialize(Prefs62);
            if(json.Length>500000)throw new IOException();
            using(var k=Registry.CurrentUser.CreateSubKey(key))k.SetValue("Pads62",json);
        }catch{prefs62=null;throw;}
        sent62=padWritten61=padWidget61="";if(changeSelection)padTemporary61=loadout62="";
        PadTick61();
    }
    LivePad62 CurrentPad62 {
        get{var data=GetPads62();string id=Prefs62.selected==""?data.id:Prefs62.selected;
            return data.pads.FirstOrDefault(p=>p.id==id)??data.pads.FirstOrDefault(p=>p.id==data.id)??data.pads.FirstOrDefault();}
    }
    string Id62 {get{var p=CurrentPad62;return p==null?Prefs62.selected:p.id;}}
    static string Key62(string id,string game){return id+"|"+(game??"").ToLowerInvariant();}
    static bool Manba62(LivePad62 pad){return pad!=null&&pad.family=="switch"&&(pad.guid??"").IndexOf("7e0500000920",StringComparison.OrdinalIgnoreCase)>=0;}
    static Tuning62 Initial62(LivePad62 p){return new Tuning62{useGyro=Manba62(p)};}
    internal static Tuning62 Resolve62(Devices62 prefs,string id,string game,LivePad62 pad){
        Tuning62 value;
        foreach(string key in new[]{Key62(id,game),Key62(id,"")})
            if(prefs.tuning.TryGetValue(key,out value)&&value!=null&&value.Valid())return value.Copy();
        return Initial62(pad);
    }
    string Layout62(string game){
        string mode;
        if(Prefs62.maps.TryGetValue(Key62("",game),out mode))return PadSelect61(mode)?mode:PadRead61(game);
        if(Prefs62.maps.TryGetValue(Key62(Id62,game),out mode)&&PadSelect61(mode))return mode;
        return PadRead61(game);
    }
    bool Virtual62(string game){
        bool value;
        if(Prefs62.outputs.TryGetValue(Key62(Id62,game),out value))return value;
        return Manba62(CurrentPad62)&&PadVirtual61(game);
    }
    void ChangeMap62(string game,string value){
        if(value!=""&&!PadSelect61(value))return;
        ClaimPad158(game);
        string k=Key62("",game);
        if(value=="")Prefs62.maps[k]="";else if(PadSelect61(value))Prefs62.maps[k]=value;else return;
        Store62();
    }
    void ChangeVirtual62(string game,bool value){
        if(game==""||CurrentPad62==null)throw new IOException();
        ClaimPad158(game);
        Prefs62.outputs[Key62(Id62,game)]=value;
        Store62();
    }
    IEnumerable<string> Games62(){
        return Prefs62.maps.Keys.Concat(Prefs62.outputs.Keys).Concat(Prefs62.tuning.Keys).Concat(Prefs62.identities.Keys)
            .Where(k=>k.Length>25&&k[24]=='|'||k.Length>1&&k[0]=='|').Select(k=>k.Substring(k[0]=='|'?1:25));
    }
    string Calibrated62(LivePad62 pad,string profile=""){
        string map;
        if(pad!=null&&!String.IsNullOrEmpty(profile)&&Prefs62.calibration.TryGetValue(Key62(pad.id,profile),out map)&&PadOrder61(map))return map;
        if(pad!=null&&Prefs62.calibration.TryGetValue(pad.id,out map)&&PadOrder61(map))return map;
        return Manba62(pad)?PadValue61("calibration",Faces61):Faces61;
    }
    // The layout and the routing rule belong to the team. Measurements stay with each device.
    object[] Routes64(Pads62 frame,string mode,string profile,string rule){
        return frame.pads.Where(p=>GoodId62(p.id)).GroupBy(p=>p.id).Select(g=>g.First()).Take(16).Select(p=>{
            var t=Resolve62(Prefs62,p.id,profile,p);
            if(test62!=0&&p.id==Id62&&DateTime.UtcNow.Ticks-test62<8000000)t.rumble=previewRumble62;
            var map=PadResult61(frame.xboxForced?"xbox":mode,Calibrated62(p,profile));
            var output=OutputFor81(rule,mode,p.family,Prefs62.viiper81);
            return (object)new{p.id,map,output,t.left,t.right,t.deadL,t.deadR,t.triggerL,t.triggerR,t.maxL,t.maxR,
                t.rumble,t.gyro,t.invertX,t.invertY,t.useGyro};
        }).ToArray();
    }
    string lastGroup64;
    internal string Group64(Pads62 frame,string mode,string profile=""){
        var layout=frame.xboxForced?"xbox":mode;
        var rows=frame.pads.Where(p=>p.guid!=null&&p.guid.Length==32&&p.guid.All(Uri.IsHexDigit)&&p.guid.Any(c=>c!='0'))
            .Take(16).GroupBy(p=>p.guid.ToLowerInvariant()).OrderBy(g=>g.Key,StringComparer.Ordinal)
            .Select(g=>new{guid=g.Key,maps=g.Select(p=>PadResult61(layout,Calibrated62(p,profile))).Distinct().ToArray()})
            .Where(g=>g.maps.Length==1).Select(g=>g.guid+" "+g.maps[0]);
        return String.Join("\n",rows);
    }
    void Publish62(string mode,string map,string profile,string previousGame){
        var pad=CurrentPad62;
        string id=Id62;
        var t=Resolve62(Prefs62,id,profile,pad);
        if(test62!=0&&DateTime.UtcNow.Ticks-test62<8000000)t.rumble=previewRumble62;
        var frame=GetPads62();
        var rule=Policy63(profile);
        string output=OutputFor81(rule,mode,pad==null?"":pad.family,Prefs62.viiper81&&pad!=null);
        var exclusive=Allowed63;
        var devices=Routes64(frame,mode,profile,rule);
        var group=Group64(frame,mode,profile);
        if(group!=lastGroup64&&PadWrite61(PadFolder61,"mando64.grupo",group))lastGroup64=group;
        string json=Json4(new{id,map,output,devices,allowShared=false,exclusive,t.left,t.right,t.deadL,t.deadR,t.triggerL,t.triggerR,t.maxL,t.maxR,
            t.rumble,t.gyro,t.invertX,t.invertY,t.useGyro,game=GameName68(padGame61),test=test62,center=center62});
        if(sent62!=json&&PadWrite61(PadFolder61,"mando62.json",json))sent62=json;
        face62=mode;
        Notify63(frame,pad);
        PublishLook62(frame.xboxForced?"xbox":mode,pad);
    }
    void SendPulse62(bool center,int intensity){
        if(CurrentPad62==null)return;
        if(center)center62=DateTime.UtcNow.Ticks;
        else{test62=DateTime.UtcNow.Ticks;previewRumble62=intensity;}
        PadTick61();
    }
    static string GameCode62(string name){
        using(var hash=System.Security.Cryptography.SHA256.Create())
            return BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(name.ToLowerInvariant())),0,8).Replace("-","").ToLowerInvariant();
    }
    string MobilePad62(string action){
        var keys=PadGames61().Where(x=>x.Length<=240&&x.IndexOfAny(Path.GetInvalidFileNameChars())<0)
            .Take(500).ToArray();
        var games=keys.Select(x=>new{id=GameCode62(x),name=GameLabel68(x)}).ToArray();
        if(action.StartsWith("output:",StringComparison.Ordinal)){
            var route=action.Substring(7);
            if(CurrentPad62==null||!Route63(route)||(route=="follow"&&!Allowed63))return null;
            SetPolicy63(loadout62!=""?loadout62:padGame61,route);
        }else if(action.StartsWith("mode:",StringComparison.Ordinal)){
            var command=action.Substring(5);
            if(command!="auto"&&command!="xbox"&&command!="ps"&&command!="switch")return null;
            padTemporary61=command=="auto"?"":command;
        }else if(action.StartsWith("profile:",StringComparison.Ordinal)){
            string code=action.Substring(8);
            var idx=Array.FindIndex(games,x=>x.id==code);
            if(idx<0&&code!="auto")return null;
            loadout62=idx<0?"":keys[idx];
            padTemporary61="";
        }else if(action!="")return null;
        PadTick61();
        var pad=CurrentPad62;
        var settings=Resolve62(Prefs62,Id62,loadout62!=""?loadout62:padGame61,pad);
        var frame=GetPads62();
        string policy=Policy63(loadout62!=""?loadout62:padGame61);
        var players=frame.pads.Select((p,i)=>new{slot=Player132(p,i),selected=pad!=null&&p.id==pad.id,p.family,p.provider,p.outputStatus,p.activeOutput,p.outputNeutral,p.hidden,p.compatibleHide}).ToArray();
        return Json4(new{players,frame.hideStatus,hidden=pad!=null&&pad.hidden,compatibleHide=pad!=null&&pad.compatibleHide,
            identity=policy,canFollow=Allowed63,family=pad==null?"generic":pad.family,
            output=OutputFor63(policy,face62,pad==null?"":pad.family),frame.provider,frame.outputStatus,frame.activeOutput,frame.outputNeutral,frame.xboxForced,order=PadLayout61(face62),mode=PadOrder61(face62)?"custom":face62,@override=padTemporary61==""?"auto":padTemporary61,
            profile=loadout62==""?"auto":GameCode62(loadout62),profiles=games,active=GameLabel68(padGame61),connected=pad!=null,
            device=pad==null?"":pad.name,gyro=pad!=null&&pad.gyro,rumble=pad!=null&&pad.rumble,
            settings.left,settings.right,settings.triggerL,settings.triggerR,gyroGain=settings.gyro,
            lt=pad==null?0:pad.l,rt=pad==null?0:pad.r,virtualOn=pad!=null&&pad.virtualOn});
    }
}
