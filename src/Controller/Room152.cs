using System;
using System.Collections.Generic;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Linq;
using System.Text;

// The bridge is the only writer. Store opaque device keys and receiver
// disambiguators locally, never raw serials, names, button history or HID paths.
public partial class Pad {
    static readonly Dictionary<string,string> owners152=new Dictionary<string,string>();
    static string roomFile152;
    static bool roomDirty152,roomReadOnly152;
    static long nextSave152;
    static bool Key152(string s){
        return s!=null&&s.Length==24&&s.All(c=>c>='0'&&c<='9'||c>='a'&&c<='f');
    }
    static void LoadRoom152(string path){
        roomFile152=path;
        roomReadOnly152=roomDirty152=false;
        Array.Clear(previousPlayers132,0,MaxPlayers132);
        owners152.Clear();collisions132.Clear();
        try{
            var file=new FileInfo(path);
            if(!file.Exists)return;
            roomReadOnly152=true;
            if(file.Length>16384||(file.Attributes&FileAttributes.ReparsePoint)!=0)return;
            var rows=File.ReadAllLines(path);
            if(rows.Length<17||rows.Length>273||rows[0]!="LUMA152")return;
            var seats=new string[MaxPlayers132];
            var owners=new Dictionary<string,string>();
            var aliases=new HashSet<string>();
            for(int n=0;n<MaxPlayers132;n++){
                string value=rows[n+1];
                if(value=="-")continue;
                if(!Key152(value)||seats.Contains(value))return;
                seats[n]=value;
            }
            for(int n=17;n<rows.Length;n++){
                var fields=rows[n].Split(' ');
                if(fields.Length==1&&Key152(fields[0])&&aliases.Count<128&&aliases.Add(fields[0]))continue;
                if(fields.Length!=2||!fields.All(Key152)||owners.ContainsKey(fields[0])||owners.Count>=128)return;
                owners.Add(fields[0],fields[1]);
            }
            seats.CopyTo(previousPlayers132,0);
            foreach(var pair in owners)owners152.Add(pair.Key,pair.Value);
            collisions132.UnionWith(aliases);
            roomReadOnly152=false;
        }catch(Exception){roomReadOnly152=true;}
    }
    static bool SaveRoom152(){
        if(roomReadOnly152||roomFile152==null)return false;
        string temp=roomFile152+"."+Guid.NewGuid().ToString("N")+".tmp";
        bool created=false;
        try{
            string folder=Path.GetDirectoryName(roomFile152);
            Directory.CreateDirectory(folder);
            if((File.GetAttributes(folder)&FileAttributes.ReparsePoint)!=0)return false;
            if(File.Exists(roomFile152)&&(File.GetAttributes(roomFile152)&FileAttributes.ReparsePoint)!=0)return false;
            using(var f=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            using(var w=new StreamWriter(f,Encoding.ASCII)){
                created=true;
                w.WriteLine("LUMA152");
                foreach(var seat in previousPlayers132)w.WriteLine(seat??"-");
                foreach(var value in collisions132)w.WriteLine(value);
                foreach(var pair in owners152)w.WriteLine(pair.Key+" "+pair.Value);
            }
            if(File.Exists(roomFile152))File.Replace(temp,roomFile152,null);
            else File.Move(temp,roomFile152);
            roomDirty152=false;return true;
        }catch(Exception){return false;}
        finally{if(created)try{File.Delete(temp);}catch{}}
    }

    // Orders are deliberately assigned on connection. An existing output or
    // running game never loses its player because somebody edited the room.
    bool remember152;
    int Preferred152 {get{return remember152?Array.IndexOf(previousPlayers132,key)+1:0;}}
    static int Assign152(string key,bool remember){
        int priority=remember?Array.IndexOf(previousPlayers132,key):-1;
        bool[] busy=new bool[MaxPlayers132];
        foreach(var p in pads.Values)if(p.player132>0&&p.player132<=busy.Length)busy[p.player132-1]=true;
        if(priority>=0&&!busy[priority])return priority+1;
        // Keep places for sleeping players within the first page. Never
        // promote a ninth seat ahead of a vacant first-eight slot.
        for(int start=0;start<MaxPlayers132;start+=8){
            int free=-1;
            for(int i=start;i<start+8;i++){
                if(busy[i])continue;
                if(free==-1)free=i;
                if(previousPlayers132[i]==null){free=i;break;}
            }
            if(free==-1)continue;
            if(priority<0&&remember){
                // Do not overwrite somebody else's pending preferred place.
                if(previousPlayers132[free]==null||!pads.Values.Any(p=>p.key==previousPlayers132[free])){
                    previousPlayers132[free]=key;roomDirty152=true;
                }
            }
            return free+1;
        }
        throw new InvalidOperationException("No hay una plaza de mando libre.");
    }
    static bool StoreOrder152(long[] sessions){
        if(sessions==null||sessions.Length<1||sessions.Length>8||sessions.Length!=pads.Count||
            sessions.Distinct().Count()!=sessions.Length)return false;
        var desired=new string[MaxPlayers132];
        for(int i=0;i<sessions.Length;i++){
            var p=pads.Values.FirstOrDefault(item=>item.session81==sessions[i]);
            if(p==null||!p.remember152||!Key152(p.key)||desired.Contains(p.key))return false;
            desired[i]=p.key;
        }
        var old=(string[])previousPlayers132.Clone();
        // Dormant controllers keep their seat unless the new order claims it.
        foreach(var prior in old){
            if(prior==null||desired.Contains(prior))continue;
            int at=Array.IndexOf(old,prior);
            if(desired[at]!=null)at=Array.IndexOf(desired,null);
            if(at>=0)desired[at]=prior;
        }
        desired.CopyTo(previousPlayers132,0);
        if(SaveRoom152())return true;
        old.CopyTo(previousPlayers132,0);return false;
    }

    // 80 bytes: UTC stamp, signed count and up to eight current sessions.
    // This channel accepts no path, profile, control sequence or command.
    static MemoryMappedFile roomMap152;
    static MemoryMappedViewAccessor roomView152;
    static long roomAck152,nextCheck152;
    static bool roomSaved152,roomOnline152;
    static void RoomTick152(long now){
        if(now<nextCheck152)return;
        nextCheck152=now+100;
        if(roomDirty152&&now>=nextSave152){
            nextSave152=now+5000;
            SaveRoom152();
        }
        if(roomFile152==null)return;
        try{
            if(roomView152==null){
                if(roomMap152==null)roomMap152=MemoryMappedFile.CreateOrOpen(@"Local\Luma.Room152",80);
                roomView152=roomMap152.CreateViewAccessor(0,80);
                roomOnline152=true;
            }
            long stamp=roomView152.ReadInt64(0);
            if(!Fresh(stamp,roomAck152,DateTime.UtcNow.Ticks))return;
            int count=roomView152.ReadInt32(8);
            if(count<1||count>8)return;
            var sessions=new long[count];
            roomView152.ReadArray(16,sessions,0,count);
            System.Threading.Thread.MemoryBarrier();
            if(roomView152.ReadInt64(0)!=stamp)return;
            roomAck152=stamp;roomSaved152=StoreOrder152(sessions);nextTelemetry=0;
        }catch(Exception){nextCheck152=now+5000;roomOnline152=false;}
    }
    static void CloseRoom152(){
        if(roomDirty152)SaveRoom152();
        if(roomView152!=null)roomView152.Dispose();
        if(roomMap152!=null)roomMap152.Dispose();
    }
    int accept152,battery152=-1,menu152,press152,sequence152;
    bool armed152;
    long nextHealth152;
    void ReadRoom152(long now){
        // Track only changes to the mapped confirm button. A held input on
        // waking does not count as joining, nor does a layout change.
        int face=Map61(bits,buttonMap);
        if(bits==0)armed152=true;
        else if(armed152&&(face&1)!=0){armed152=false;accept152++;}
        int current=Menu152(face);
#if LUMA_PARITY
        ReadLibrary161(face,current);
#endif
        int edge=current&~menu152&2046;
        if(edge!=0&&(edge&(edge-1))==0){press152=edge;sequence152++;}
        menu152=current;
        if(now<nextHealth152)return;
        nextHealth152=now+5000;
        int level;
        int state=SDL_GetGamepadPowerInfo(dev,out level);
        battery152=(state==1||state==3||state==4)&&level>=0&&level<=100?level:-1;
    }
    int Menu152(int result){
        if(SDL_GetGamepadButton(dev,11)!=0||ayOut<-19000)result|=16;
        if(down81||ayOut>19000)result|=32;
        if(SDL_GetGamepadButton(dev,13)!=0||axOut<-19000)result|=64;
        if(SDL_GetGamepadButton(dev,14)!=0||axOut>19000)result|=128;
        if(SDL_GetGamepadButton(dev,9)!=0)result|=256;
        if(SDL_GetGamepadButton(dev,10)!=0)result|=512;
        if(SDL_GetGamepadButton(dev,6)!=0)result|=1024;
        return result;
    }
}
