using System;
using System.Collections.Generic;
using System.Linq;

partial class Luz
{
    // Derive the output keys from the same virtual keys and keyboard layout
    // used by the editor. A nested initializer runs only after Map53 exists.
    static class KeyCatalog131
    {
        internal static readonly Dictionary<string,string> labels=new Dictionary<string,string>();
        internal static readonly Dictionary<string,int> rows=new Dictionary<string,int>();
        internal static readonly Dictionary<string,byte> codes=new Dictionary<string,byte>();
        static void Add(int code,string label,int row){
            string step="k"+code;
            labels.Add(step,label);rows.Add(step,row);codes.Add(step,(byte)code);
        }
        static KeyCatalog131(){
            foreach(var t in Map53.Where(t=>t.vk>0&&!t.direct))
                Add(t.vk,t.label,t.row);
            for(int i=13;i<=24;i++)Add(111+i,"F"+i,0);
            Add(16,"Mayús",5);Add(17,"Ctrl",5);Add(18,"Alt",5);Add(91,"Windows",5);
        }
    }
    static Dictionary<string,string> KeyChoices131 {get{return KeyCatalog131.labels;}}
    static Dictionary<string,int> KeyRows131 {get{return KeyCatalog131.rows;}}
    static string StepLabel131(string step){
        string label;
        if(step==null)return "";
        if(KeyChoices131.TryGetValue(step,out label))return KeyRows131[step]==7&&step!="k144"?"Num · "+label:label;
        if(Steps51.TryGetValue(step,out label)||ProgramChoices131.TryGetValue(step,out label))return label;
        return ProgramId131(step)?"Programa no disponible":"Acción no disponible";
    }

    // RegisterHotKey would consume (and possibly re-trigger) a directly
    // registered F key. Check both directions, including steps in a sequence.
    static bool Conflict131(IDictionary<int,string[]> bindings,int id,string[] steps){
        if(steps==null||id<0||id>=Map53.Length)return false;
        var source=Map53[id];
        if(source.direct&&steps.Contains("k"+source.vk))return true;
        foreach(var pair in bindings){
            if(pair.Key==id)continue;
            var other=Map53[pair.Key];
            if(other.direct&&steps.Contains("k"+other.vk)||
               source.direct&&pair.Value.Contains("k"+source.vk))return true;
        }
        return false;
    }
    bool AssignmentConflict131(int id,string[] steps){
        return Conflict131(bindings51,id,steps);
    }
    static bool Pressed131(byte code){return (GetAsyncKeyState(code)&0x8000)!=0;}
    bool KeyDown131(byte code){return heldKeys131.Contains(code)||Pressed131(code);}
    bool Modified131(){return KeyDown131(16)||KeyDown131(17)||KeyDown131(18)||KeyDown131(91)||KeyDown131(92);}
    static bool SideKey131(int id,string[] steps,out byte code){
        code=0;
        if(id<20||id>22)return false;
        if(steps==null){code=(byte)(124+id-20);return true;} // F13, F14, F15
        return steps.Length==1&&KeyCatalog131.codes.TryGetValue(steps[0],out code);
    }
    bool WouldTrigger131(byte code){
        return armed51.Any(i=>Map53[i].vk==code&&(Map53[i].direct||KeyDown131(17)&&KeyDown131(18)));
    }
    static byte[] KeyPacket131(byte code,bool down){
        int size=IntPtr.Size==8?40:28;
        var data=new byte[size];
        data[0]=1; // INPUT_KEYBOARD
        data[IntPtr.Size]=code;
        data[IntPtr.Size+2]=(byte)Legend60(code,0);
        bool extended=code>=33&&code<=40||code>=44&&code<=46||code==91||code==93||
            code==111||code==144||code>=173&&code<=179;
        data[IntPtr.Size+4]=(byte)((down?0:2)|(extended?1:0));
        return data;
    }
    static bool Emit131(byte code,bool down){
        var data=KeyPacket131(code,down);
        return SendInput(1,data,data.Length)==1;
    }
    bool Tap131(byte code){
        if(WouldTrigger131(code)||KeyDown131(code))return false;
        var pair=KeyPacket131(code,true).Concat(KeyPacket131(code,false)).ToArray();
        uint sent=SendInput(2,pair,pair.Length/2);
        if(sent==1)Emit131(code,false);
        return sent==2;
    }

    // Record ownership by physical button. Two buttons may map to one key
    // and neither may release a key that was already down on the keyboard.
    sealed class HeldKeys131
    {
        readonly byte[] active=new byte[3];
        readonly Func<byte,bool> pressed;
        readonly Func<byte,bool,bool> emit;
        internal HeldKeys131(Func<byte,bool> pressed,Func<byte,bool,bool> emit){
            this.pressed=pressed;this.emit=emit;
        }
        internal bool Contains(byte code){return Array.IndexOf(active,code)>=0;}
        internal void Press(int slot,byte code){
            if(active[slot]!=0||code==0)return;
            if(!Contains(code)&&(pressed(code)||!emit(code,true)))return;
            active[slot]=code;
        }
        internal void Release(int slot){
            byte code=active[slot];
            if(code==0)return;
            active[slot]=0;
            if(!Contains(code)&&!emit(code,false))active[slot]=code;
        }
        internal void Clear(){
            for(int i=0;i<active.Length;i++)Release(i);
        }
    }
    readonly HeldKeys131 heldKeys131=new HeldKeys131(Pressed131,Emit131);
}
