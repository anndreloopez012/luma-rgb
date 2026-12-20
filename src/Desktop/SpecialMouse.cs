using System;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Threading;
using Microsoft.Win32;

partial class Luz
{
    // Local, anonymous diagnostic state for the three G buttons. No input
    // history, typed keys, hardware identifiers, network or disk persistence.
    MemoryMappedFile mouseLive53;
    MemoryMappedViewAccessor mouseView53;
    int revisionMouse53;
    void StartMouseLive53(){
        try{
            mouseLive53=MemoryMappedFile.CreateNew(@"Local\Luma.G604.131",32);
            mouseView53=mouseLive53.CreateViewAccessor(0,32);
            mouseView53.Write(0,131);
        }catch{CloseMouseLive53();}
    }
    void CloseMouseLive53(){
        if(mouseView53!=null){mouseView53.Dispose();mouseView53=null;}
        if(mouseLive53!=null){mouseLive53.Dispose();mouseLive53=null;}
    }
    void MouseLive53(int status,int id=0,bool down=false){
        var v=mouseView53;
        if(v==null)return;
        try{
            v.Write(28,++revisionMouse53);
            Thread.MemoryBarrier();
            v.Write(4,status);
            if(status!=2)v.Write(24,0);
            if(id>=20&&id<=22){
                int i=id-20,bit=1<<i;
                if(down){
                    v.Write(8,7+i);
                    v.Write(12+4*i,v.ReadInt32(12+4*i)+1);
                }
                v.Write(24,down?v.ReadInt32(24)|bit:v.ReadInt32(24)&~bit);
            }
            Thread.MemoryBarrier();
            v.Write(28,++revisionMouse53);
        }catch{CloseMouseLive53();}
    }
    internal static bool IdentifyReceiver53(int pid){return pid==0xc539;}
    bool SpecialEnabled53,SpecialReady53;
    string SpecialStatus53="Perfil del ratón";
    bool WantsSpecial53 {get{return SpecialEnabled53&&IdentifyReceiver53((int)receiver53);}}
    bool SpecialAvailable53(int id){
        if(id<0||id>=Map53.Length)return false;
        if(Extra53(id))return extraLinks53.ContainsKey(id);
        if(id>=20&&id<=25||WantsSpecial53&&(id==11||id==12))return SpecialReady53;
        return true;
    }
    string SpecialHint53(int id){
        if(id>=20&&id<=25||WantsSpecial53&&(id==11||id==12)){
            if(!SpecialReady53){
                if(!IdentifyReceiver53((int)receiver53))return "Identifica la rueda del G604 en la PC para vincular el receptor LIGHTSPEED.";
                return SpecialEnabled53?SpecialStatus53+" · Revisa el receptor y el perfil de fábrica del G604.":"Activa Botones G en la PC para usar el control físico.";
            }
            if(id>=20&&id<=22)return "Sin macro envía F"+(id-7)+" para juegos. Si asignas una macro, solo se ejecuta esa acción.";
            return "La macro sustituye la función del G604. Quita la asignación para recuperar "+(id<=12?"la navegación.":"el control de DPI.");
        }
        return Map53[id].hint;
    }
    void SetSpecial53(bool on){
        if(on&&!IdentifyReceiver53((int)receiver53))return;
        using(var k=Registry.CurrentUser.CreateSubKey(key))k.SetValue("SpecialMouse53",on?1:0,RegistryValueKind.DWord);
        SpecialEnabled53=on;
        Bind51();
    }
    Thread specialWorker53;
    ManualResetEvent specialEnd53;
    volatile int specialAssignments53;
    readonly bool[] specialHeld53=new bool[3];
    void BindSpecial53(){
        int mask=0;
        // Only G604 slots belong to this 32-bit mask. Extended HID IDs
        // would otherwise wrap modulo 32 and shadow unrelated G buttons.
        foreach(int id in bindings51.Keys)if(id>=11&&id<=25)mask|=1<<id;
        specialAssignments53=mask;
        if(!WantsSpecial53){
            StopSpecial53();
            SpecialStatus53=receiver53==0?"Identificar ratón":"Perfil del ratón";
            return;
        }
        if(specialWorker53!=null)return;
        SpecialStatus53="Conectando G604";
        MouseLive53(1);
        var end=specialEnd53=new ManualResetEvent(false);
        specialWorker53=new Thread(()=>SpecialLoop53(end)){IsBackground=true,Name="Luma · HID++"};
        specialWorker53.Start();
    }
    void StopSpecial53(){
        var end=specialEnd53;
        if(end==null)return;
        specialEnd53=null;
        end.Set();
        SpecialReady53=false;
        MouseLive53(0);
        ReleaseSpecial53();
        // A removed receiver can take a moment to cancel its I/O.
        specialWorker53.Join(1800);
        specialWorker53=null;
    }
    void ReleaseSpecial53(){
        for(int i=0;i<3;i++)if(specialHeld53[i])GameKey53(i,false);
    }
    void GameKey53(int i,bool down){
        if(specialHeld53[i]==down)return;
        byte keyCode=(byte)(124+i); // VK_F13 to VK_F15
        if(down&&(GetAsyncKeyState(keyCode)&0x8000)!=0)return;
        keybd_event(keyCode,(byte)Legend60(keyCode,0),down?0u:2u,UIntPtr.Zero);
        specialHeld53[i]=down;
    }
    void PressSpecial53(int id,bool down){
        if(!SpecialReady53)return;
        bool side=id>=20&&id<=22;
        if(side)MouseLive53(2,id,down);
        if(!down){if(side)GameKey53(id-20,false);return;}
        if(detected53!=null||detectedExtra53!=null)return;
        if(id==18||id==19){
            // Mouse tilt stays native in function. Only Ctrl+Alt adds a macro.
            int size=IntPtr.Size==8?40:28;
            byte[] bytes=new byte[size];
            Buffer.BlockCopy(BitConverter.GetBytes(id==18?-120:120),0,bytes,IntPtr.Size+8,4);
            Buffer.BlockCopy(BitConverter.GetBytes(0x1000),0,bytes,IntPtr.Size+12,4);
            SendInput(1,bytes,size);
            if((GetAsyncKeyState(17)&GetAsyncKeyState(18)&0x8000)==0)return;
        }
        if(armed51.Contains(id))Run51(id);
        else if(side&&!inDialog&&hubDialog==null)GameKey53(id-20,true);
    }
    void SpecialLoop53(ManualResetEvent end){
        // All WinForms state and key-down/key-up tracking lives on the UI
        // thread. Stale callbacks from a disconnected receiver are discarded.
        Action<Action> post=action=>{
            if(end.WaitOne(0))return;
            try{BeginInvoke((Action)(()=>{if(specialEnd53==end&&!stop)action();}));}
            catch(InvalidOperationException){}
        };
        Action<bool,string> state=(ready,message)=>post(()=>{
            SpecialStatus53=message;
            MouseLive53(ready?2:3);
            if(ready==SpecialReady53)return;
            SpecialReady53=ready;
            if(!ready)ReleaseSpecial53();
            Bind51();
        });
        try{
            while(!end.WaitOne(0)){
                try{
                    using(var transport=new LogitechTransport(0xc539)){
                        var buttons=new LogitechButtons(transport,id=>(specialAssignments53&(1<<id))!=0,
                            (id,down)=>post(()=>PressSpecial53(id,down)),
                            on=>state(on,on?"G604 activo":"Reconectando"));
                        buttons.Run(()=>end.WaitOne(0));
                    }
                }catch(InvalidDataException){state(false,"Perfil no compatible");}
                catch(TimeoutException){state(false,"Enciende el G604");}
                catch(Exception){state(false,"Revisa LIGHTSPEED");}
                if(end.WaitOne(5000))break;
            }
        }finally{end.Dispose();}
    }
}
