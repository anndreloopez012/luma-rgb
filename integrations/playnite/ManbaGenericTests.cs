using System;
using System.Runtime.InteropServices;
using System.Text;

// These checks run in a temporary x86 process. SDL's virtual devices and
// mapping edits are private to this process. No physical handle is acquired.
public sealed partial class LumaCollections {
    internal static partial class ManbaMapping {
        [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern int SDL_Init(uint flags);
        [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern void SDL_Quit();
        [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern int SDL_JoystickAttachVirtual(int type,int axes,int buttons,int hats);
        [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern int SDL_JoystickDetachVirtual(int index);
        [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern IntPtr SDL_GameControllerOpen(int index);
        [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern void SDL_GameControllerClose(IntPtr controller);
        [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern IntPtr SDL_GameControllerGetJoystick(IntPtr controller);
        [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern int SDL_JoystickSetVirtualButton(IntPtr joystick,int button,byte down);
        [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern void SDL_GameControllerUpdate();
        [DllImport("SDL3.dll",CallingConvention=CallingConvention.Cdecl)] static extern Guid SDL_GetGamepadGUIDForID(int id);
        static int assertions;
        static void Check(bool ok,string name){
            assertions++;if(!ok)throw new Exception(name);
        }
        internal static void Checks(){
            const string id="0300455e5e040000ea02000000007801";
            const string name="Mando inalámbrico";
            const string baseMap=id+","+name+",a:b3,b:b6,x:b5,y:b1,leftx:a0,lefttrigger:a4,back:b2,guide:b15,dpup:h0.1,crc:5e45,platform:Windows,";
            string look="B7A9FF 60E6BA 101117 xbox aurora ";
            Check(SelectedGuid(look+id)==id,"selected GUID");
            Check(SelectedGuid(look+"-")==""&&SelectedGuid(look+id+"z")==""&&
                SelectedGuid(look+id+" more")==""&&SelectedGuid("foo")==""&&SelectedGuid(look+new string('0',32))=="","invalid selection");
            var lines=id+" ABXY\r\n"+SwitchGuid+" BAYX";
            Check(ParseGroup(lines).Count==2&&ParseGroup(lines)[SwitchGuid]=="BAYX","two models");
            Check(ParseGroup(lines+"\n"+id+" ABXY").Count==2,"twins");
            Check(ParseGroup(lines+"\n"+id+" BAYX").Count==1&&!ParseGroup(lines+"\n"+id+" BAYX").ContainsKey(id),"distinct calibrations");
            Check(ParseGroup("").Count==0&&ParseGroup("bad").Count==0&&ParseGroup(lines+"!").Count==0,"invalid group ignored");
            Check(ParseGroup(new string('x',701)).Count==0,"oversized group");
            Check(Rebind(baseMap,id,Face)==baseMap,"identity");
            Check(Rebind(baseMap,id,"BAYX")==baseMap.Replace("a:b3,b:b6,x:b5,y:b1","a:b6,b:b3,x:b1,y:b5"),"swap");
            Check(Rebind(baseMap,id,"YABX")==baseMap.Replace("a:b3,b:b6,x:b5,y:b1","a:b6,b:b5,x:b1,y:b3"),"arbitrary layout");
            foreach(string bad in new[]{"a:b3","y:b3","y:+a3","y:h0.1","y:b6","y:b300","y:b03","y:b","y:b1,a:b4","y:b1,guide:b1"}){
                Check(Rebind(baseMap.Replace("y:b1",bad),id,Face)==null,"unsafe input "+bad);
            }
            Check(Rebind(baseMap,SwitchGuid,Face)==null&&Rebind(baseMap,id,"ZZZZ")==null,"model and mapping mismatch");
            Check(Rebind(baseMap.Replace("Windows","Linux"),id,Face)==null&&
                Rebind(baseMap.Replace("crc:5e45","crc:0000"),id,Face)==null,"metadata");
            Check(Equivalent(baseMap,baseMap.Replace("crc:5e45,",""),id)&&
                !Equivalent(baseMap,baseMap.Replace("guide:b15","guide:b16"),id),"verify all bindings");
            const string old=SwitchGuid+",*,a:b0,b:b1,x:b2,y:b3,platform:Windows,crc:97bb,";
            Check(SetLayout(old,"BAYX")==Rebind(old,SwitchGuid,"BAYX"),"Manba compatibility");
            int count=0;
            foreach(char a in Face)foreach(char b in Face)foreach(char x in Face)foreach(char y in Face){
                var map=new string(new[]{a,b,x,y});if(!Valid(map))continue;
                Check(ToPhysical(ToPhysical(map,true),true)==map,"label conversion");
                var inverse=new char[4];
                for(int i=0;i<4;i++)inverse[Face.IndexOf(map[i])]=Face[i];
                Check(Rebind(Rebind(baseMap,id,map),id,new string(inverse))==baseMap,"permutations");
                count++;
            }
            Check(count==24,"4 factorial");
            if(SDL_Init(0x2000)!=0)throw new Exception("SDL2 initialization");
            int index=-1;
            IntPtr handle=IntPtr.Zero;
            try{
                index=SDL_JoystickAttachVirtual(1,6,16,0);
                Check(index>=0,"attach SDL virtual joystick");
                handle=SDL_GameControllerOpen(index);
                Check(handle!=IntPtr.Zero,"open private SDL test controller");
                var joystick=SDL_GameControllerGetJoystick(handle);
                var native=Read(handle);
                int instance=SDL_JoystickGetDeviceInstanceID(index);
                var guid=DeviceGuid(index);
                int nativeId=NativeId(handle,instance);
                Check(nativeId>0&&guid==BitConverter.ToString(SDL_GetGamepadGUIDForID(nativeId).ToByteArray()).Replace("-","").ToLowerInvariant(),"SDL2 / 3 GUID");
                Check(native.StartsWith(guid+",",StringComparison.Ordinal),"mapping GUID");
                Check(IsVirtual(index),"exclude virtual");
                State state;
                Check(Inspect("BAYX",Face,out state,guid)==Result.Incompatible,"virtual skipped automatically");
                string changed=Rebind(native,guid,"BAYX");
                Check(changed!=null,"parse the installed SDL2 mapping");
                // This handle was created inside this fixture. Exercise the
                // lower-level mapping transaction, including restoration.
                Check(Change(handle,guid,instance,native,changed)==Result.Applied,"SDL mapping change");
                Check(SDL_JoystickSetVirtualButton(joystick,0,1)==0,"press virtual south");
                SDL_GameControllerUpdate();
                Check(Held(handle)==2,"virtually swapped");
                Check(Release(false)==Result.Held,"held release barrier");
                Check(SDL_JoystickSetVirtualButton(joystick,0,0)==0,"release virtual south");
                SDL_GameControllerUpdate();
                Check(Release(false)==Result.Ready&&Equivalent(Read(handle),native,guid),"restore controller");
                Check(SDL_JoystickSetVirtualButton(joystick,0,1)==0,"press restored south");
                SDL_GameControllerUpdate();
                Check(Held(handle)==1,"restored identity");
                SDL_JoystickSetVirtualButton(joystick,0,0);SDL_GameControllerUpdate();
                SDL_GameControllerClose(handle);handle=IntPtr.Zero;
                Check(Write(native.Replace("platform:Windows","face:bayx,platform:Windows")),"Nintendo face metadata");
                handle=SDL_GameControllerOpen(index);
                Check(handle!=IntPtr.Zero,"reopen");
                joystick=SDL_GameControllerGetJoystick(handle);
                SDL_JoystickSetVirtualButton(joystick,0,1);SDL_GameControllerUpdate();
                Check(UsesLabels(handle,instance)&&Held(handle)==2,"Nintendo label swap in unmodified Playnite SDL");
                SDL_JoystickSetVirtualButton(joystick,0,0);SDL_GameControllerUpdate();
                var switchBase=Read(handle);
                var xboxTarget=Rebind(switchBase,guid,FromBridge("ABXY",true));
                Check(Change(handle,guid,instance,switchBase,xboxTarget)==Result.Applied,"Nintendo over SDL2 to Xbox layout");
                SDL_JoystickSetVirtualButton(joystick,0,1);SDL_GameControllerUpdate();
                Check(Held(handle)==1,"south sends A when managed as Xbox");
                SDL_JoystickSetVirtualButton(joystick,0,0);SDL_GameControllerUpdate();
                var switchTarget=Rebind(switchBase,guid,FromBridge("BAYX",true));
                Check(Change(handle,guid,instance,Read(handle),switchTarget)==Result.Applied,"return to Nintendo layout");
                SDL_JoystickSetVirtualButton(joystick,0,1);SDL_GameControllerUpdate();
                Check(Held(handle)==2,"south sends B when managed as Nintendo");
                SDL_JoystickSetVirtualButton(joystick,0,0);SDL_GameControllerUpdate();
                int twin=SDL_JoystickAttachVirtual(1,6,16,0);
                IntPtr second=IntPtr.Zero;
                try{
                    Check(twin>=0&&DeviceGuid(twin)==guid,"two controllers with identical GUID");
                    second=SDL_GameControllerOpen(twin);
                    Check(second!=IntPtr.Zero,"second gamepad");
                    int twinId=SDL_JoystickGetDeviceInstanceID(twin);
                    Check(Group(guid+" ABXY") == Result.Incompatible,"production skips both virtual inputs");
                    Func<Model> group=delegate{
                        var model=new Model();
                        model.Collect(instance,handle,false);model.Collect(twinId,second,false);
                        return model;
                    };
                    var secondJs=SDL_GameControllerGetJoystick(second);
                    var pair=group();
                    Check(!pair.Blocked&&pair.Count==2,"same model accepted");
                    Check(ApplyModel(guid,pair,"ABXY")==Result.Applied,"group change");
                    SDL_JoystickSetVirtualButton(joystick,0,1);SDL_JoystickSetVirtualButton(secondJs,0,1);SDL_GameControllerUpdate();
                    Check(Held(handle)==1&&Held(second)==1,"both emit A");
                    SDL_JoystickSetVirtualButton(joystick,0,0);SDL_GameControllerUpdate();
                    Check(ApplyModel(guid,group(),"BAYX")==Result.Held,"holding only second blocks writes");
                    SDL_JoystickSetVirtualButton(secondJs,0,0);SDL_GameControllerUpdate();
                    Check(ApplyModel(guid,group(),"BAYX")==Result.Applied,"both change after release");
                    SDL_JoystickSetVirtualButton(joystick,0,1);SDL_JoystickSetVirtualButton(secondJs,0,1);SDL_GameControllerUpdate();
                    Check(Held(handle)==2&&Held(second)==2,"both emit B");
                    SDL_JoystickSetVirtualButton(joystick,0,0);SDL_JoystickSetVirtualButton(secondJs,0,0);SDL_GameControllerUpdate();
                    Check(ApplyModel(guid,group(),"ABXY")==Result.Applied,"return to A");
                    Check(ApplyModel(guid,group(),null)==Result.Missing&&Equivalent(Read(handle),switchBase,guid)&&Equivalent(Read(second),switchBase,guid),"both restored");
                }finally{
                    if(second!=IntPtr.Zero)SDL_GameControllerClose(second);
                    if(twin>=0)SDL_JoystickDetachVirtual(twin);
                }
            }finally{
                Stop();
                if(handle!=IntPtr.Zero)SDL_GameControllerClose(handle);
                if(index>=0)SDL_JoystickDetachVirtual(index);
                SDL_Quit();
            }
            Console.WriteLine("PASS Playnite controller | {0} checks, 24 layouts, SDL2/3 virtual remap and restore",assertions);
        }
    }
    public static int Main(){
        try{ManbaMapping.Checks();return 0;}
        catch(Exception e){Console.WriteLine("FAIL "+e);return 1;}
    }
}
