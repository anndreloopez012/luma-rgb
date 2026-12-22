using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

partial class Luz {
    // A shareable scene is only a palette and the global RGB parameters.
    // Hardware assignments, paths, game rules, power and account data stay local.
    sealed class Design152 {
        internal const string Extension=".lumascene";
        internal const int MaxBytes=512,Capacity=36;
        const string Header="LUMA-SCENE/1";
        static readonly UTF8Encoding Encoding152=new UTF8Encoding(false,true);
        internal readonly string name,look;
        internal readonly int rgb,brightness,effect,speed,mode;
        internal readonly Palette62 palette;
        internal Design152(string title,string theme,int color,int level,int fx,int rate,int lightMode=0){
            palette=ParseLook62(theme);
            if(palette==null||!GoodName(title)||color<0||color>0xffffff||level<1||level>100||
                fx<0||fx>5||rate<25||rate>300||lightMode<0||lightMode>2)throw new InvalidDataException();
            name=title;look=LookCode62(palette);rgb=color;brightness=level;effect=fx;speed=rate;mode=lightMode;
        }
        internal static readonly Design152[] Collection={
            new Design152("Aurora polar","palette:aurora",0x5af5d3,65,3,70),
            new Design152("Mar profundo","palette:ocean",0x54c1ff,48,2,55),
            new Design152("Última órbita","palette:solar",0xffaa49,55,0,100),
            new Design152("Neón rosa","palette:orchid",0xff60b2,68,5,100),
            new Design152("Bosque lunar","palette:forest",0x8bde9d,31,2,35),
            new Design152("Caldera","palette:ember",0xff8842,52,4,65),
            new Design152("Prisma","custom:86F3ED:F892BC",0xc6c2fa,66,1,40),
            new Design152("Modo cine","custom:FFA893:FFCC70",0xfaa567,42,0,100,1),
            new Design152("Océano índigo","custom:BDB0FF:7CA3FF",0x6d83ff,58,3,60,2),
            new Design152("Cobre","custom:F9AC79:95DDB5",0xf6af77,34,0,100),
            new Design152("Niebla","custom:A9D3EF:DEDFE9",0xcef2ff,28,3,30),
            new Design152("Luz de lectura","custom:FDE4B9:EBA4A9",0xffd7a1,42,0,100)
        };
        internal string Description{
            get{return mode==1?"Pantalla":mode==2?"En juego · pantalla":effect==0?"Color fijo":effectNames[effect];}
        }
        internal static bool GoodName(string title){
            return !String.IsNullOrWhiteSpace(title)&&title.Length<=24&&title==title.Trim()&&
                Regex.IsMatch(title,@"\A[0-9a-zA-ZáéíóúñüÁÉÍÓÚÑÜ][0-9a-zA-ZáéíóúñüÁÉÍÓÚÑÜ _-]*\z");
        }
        internal Design152 Named(string title){return new Design152(title,look,rgb,brightness,effect,speed,mode);}
        internal bool SameLight(Design152 p){
            return p!=null&&rgb==p.rgb&&brightness==p.brightness&&speed==p.speed&&effect==p.effect&&mode==p.mode;
        }
        internal bool Same(Design152 p){return SameLight(p)&&look==p.look;}
        internal static Design152 Current(Luz app){
            return new Design152("Mi escena",LookCode62(look62),app.normal,app.brightness,app.effect,app.speed,app.mode);
        }
        internal string Encode(){
            return String.Format(CultureInfo.InvariantCulture,
                Header+"\nname={0}\nui={1}\nrgb={2:X6}\nlevel={3}\nfx={4}\nspeed={5}\nmode={6}\n",
                name,look,rgb,brightness,effect,speed,mode);
        }
        static int Number(string field){
            int n;
            if(!Int32.TryParse(field,NumberStyles.None,CultureInfo.InvariantCulture,out n)||
                field!=n.ToString(CultureInfo.InvariantCulture))throw new InvalidDataException();
            return n;
        }
        internal static Design152 Decode(string text){
            if(text==null||text.Length>MaxBytes||text.IndexOf('\0')>=0)throw new InvalidDataException();
            string[] lines=text.Replace("\r\n","\n").Split('\n');
            string[] keys={"name=","ui=","rgb=","level=","fx=","speed=","mode="};
            if(lines.Length!=9||lines[0]!=Header||lines[8]!="")throw new InvalidDataException();
            var fields=new string[keys.Length];
            for(int i=0;i<keys.Length;i++){
                if(!lines[i+1].StartsWith(keys[i],StringComparison.Ordinal))throw new InvalidDataException();
                fields[i]=lines[i+1].Substring(keys[i].Length);
            }
            if(!Regex.IsMatch(fields[2],@"\A[a-fA-F0-9]{6}\z"))throw new InvalidDataException();
            return new Design152(fields[0],fields[1],Convert.ToInt32(fields[2],16),
                Number(fields[3]),Number(fields[4]),Number(fields[5]),Number(fields[6]));
        }
        static string LocalPath(string file){
            if(String.IsNullOrEmpty(file)||file.Length<4||file[1]!=':'||file.IndexOf(':',2)>=0)throw new InvalidDataException();
            string path=Path.GetFullPath(file);
            if(path.Length<4||path[1]!=':'||path.IndexOf(':',2)>=0||
                !String.Equals(Path.GetExtension(path),Extension,StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException();
            var disk=new DriveInfo(Path.GetPathRoot(path));
            if(disk.DriveType!=DriveType.Fixed&&disk.DriveType!=DriveType.Removable)throw new InvalidDataException();
            for(var dir=new DirectoryInfo(Path.GetDirectoryName(path));dir!=null;dir=dir.Parent)
                if((dir.Attributes&FileAttributes.ReparsePoint)!=0)throw new InvalidDataException();
            return path;
        }
        internal static Design152 Read(string file){
            string path=LocalPath(file);
            if((File.GetAttributes(path)&(FileAttributes.Directory|FileAttributes.ReparsePoint))!=0)throw new InvalidDataException();
            using(var input=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read)){
                if(input.Length<1||input.Length>MaxBytes)throw new InvalidDataException();
                byte[] data=new byte[(int)input.Length];
                for(int pos=0;pos<data.Length;){
                    int n=input.Read(data,pos,data.Length-pos);
                    if(n<1)throw new EndOfStreamException();
                    pos+=n;
                }
                return Decode(Encoding152.GetString(data));
            }
        }
        internal void Export(string file){
            string path=LocalPath(file);
            byte[] data=Encoding152.GetBytes(Encode());
            // Never overwrite a file, even if it looks like a valid scene.
            using(var output=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                output.Write(data,0,data.Length);output.Flush(true);
            }
        }
    }

    sealed class Shelf152 {
        readonly string root;
        internal readonly List<Design152> scenes=new List<Design152>();
        readonly Dictionary<Design152,string> keys=new Dictionary<Design152,string>();
        internal int skipped;
        internal Shelf152(string directory){
            root=Path.GetFullPath(directory);
            if(!Directory.Exists(root))return;
            if((File.GetAttributes(root)&FileAttributes.ReparsePoint)!=0)throw new InvalidDataException();
            foreach(var f in new DirectoryInfo(root).EnumerateFiles("*"+Design152.Extension)
                .Take(128).OrderByDescending(x=>x.LastWriteTimeUtc)){
                if(!Regex.IsMatch(f.Name,@"\A[a-f0-9]{32}\.lumascene\z"))continue;
                try{
                    var p=Design152.Read(f.FullName);
                    scenes.Add(p);keys.Add(p,f.Name);
                    if(scenes.Count==Design152.Capacity)break;
                }catch(IOException){skipped++;}catch(InvalidDataException){skipped++;}
                 catch(UnauthorizedAccessException){skipped++;}catch(ArgumentException){skipped++;}
            }
        }
        internal Design152 Add(Design152 scene){
            var existing=scenes.FirstOrDefault(p=>p.Same(scene)&&p.name==scene.name);
            if(existing!=null)return existing;
            if(scenes.Count>=Design152.Capacity)throw new InvalidOperationException();
            Directory.CreateDirectory(root);
            string id=Guid.NewGuid().ToString("N")+Design152.Extension;
            scene.Export(Path.Combine(root,id));
            scenes.Insert(0,scene);keys.Add(scene,id);return scene;
        }
        internal bool Contains(Design152 p){return keys.ContainsKey(p);}
        internal void Remove(Design152 scene){
            string file=Path.Combine(root,keys[scene]);
            if(Design152.Read(file).Encode()!=scene.Encode())throw new InvalidDataException();
            File.Delete(file);
            keys.Remove(scene);scenes.Remove(scene);
        }
    }

    // Undo only the aspects the gallery actually changed. Another edit from
    // the phone, widget or game should never be overwritten without consent.
    sealed class Revision152 {
        internal readonly Design152 before,after;
        internal readonly bool ui,lights;
        internal Revision152(Design152 from,Design152 to,bool palette,bool rgb){
            before=from;after=to;ui=palette&&from.look!=to.look;lights=rgb&&!from.SameLight(to);
        }
        internal bool CanUndo(Design152 current){
            return (!ui||current.look==after.look)&&(!lights||after.SameLight(current));
        }
        internal void Apply(Design152 target,Action<string> theme,Action<Design152> light){
            if(ui)theme(target.look);
            if(lights)light(target);
        }
    }
    void GalleryLights152(Design152 p){
        normal=p.rgb;brightness=p.brightness;speed=p.speed;effect=p.effect;mode=p.mode;
        Save();
    }
    void GalleryTheme152(string code){
        if(MobileLook62(code)==null)throw new InvalidDataException();
    }
}
