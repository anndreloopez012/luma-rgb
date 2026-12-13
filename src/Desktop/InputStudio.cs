using System;
using System.Linq;
using Microsoft.Win32;

partial class Luz
{
    static readonly uint[] get52={112,10,22,104},set52={113,11,23,105};
    static readonly int[] lo52={1,0,0,1},hi52={20,31,3,20};
    static readonly string[] fields52={"Velocidad del puntero","Repetición del teclado","Espera de repetición","Líneas de la rueda"};
    internal static bool Setting52(int index,int value)
    {
        return index>=0&&index<fields52.Length&&value>=lo52[index]&&value<=hi52[index];
    }
    string InputStudio52(string owner,string value)
    {
        if(value.Length==0){
            var values=Enumerable.Range(0,4).Select(i=>{
                int n;
                return new {id=i,title=fields52[i],min=lo52[i],max=hi52[i],available=ReadSetting51(get52[i],0,out n,0),value=n};
            }).ToArray();
            bool g604=G60460;
            return Json4(new {receiver=receiver53!=0,mouseProfile=g604?"g604":"hid",keyboard=Keyboard60(),settings=values,actions=Steps51,bindings=Triggers51.Select((title,index)=>new{
                title=MouseTitle60(index,g604),label=MouseLabel60(index,g604),row=Map53[index].row,hint=Map53[index].hint,index=index,active=armed51.Contains(index),
                steps=bindings51.ContainsKey(index)?bindings51[index]:new string[0]
            }).ToArray()});
        }
        var fields=value.Split(':');
        int id,level;
        if(fields.Length!=3||!int.TryParse(fields[1],out id))return null;
        mouseEnd=DateTime.MinValue;
        if(fields[0]=="setting"&&int.TryParse(fields[2],out level)&&Setting52(id,level)){
            if(!Confirm4("¿Cambiar el ajuste de Windows para todos los dispositivos?\n"+fields52[id]+" · "+level)
               ||hub==null||!hub.Granted(owner,64))return null;
            if(!WriteSetting51(set52[id],id==0?0:(uint)level,id==0?(IntPtr)level:IntPtr.Zero,3))return null;
            int actual;
            return ReadSetting51(get52[id],0,out actual,0)&&actual==level?"{}":null;
        }
        if(fields[0]!="macro"||id<0||id>=Triggers51.Length)return null;
        bool remove=fields[2]=="remove";
        string[] steps=fields[2].Split(',');
        if(!remove&&!ValidMacro51(id,steps))return null;
        if(!remove&&id>=20&&id<=25&&(!G60460||id<=22&&receiver53==0))return null;
        string prompt=remove?"¿Eliminar la macro de "+MouseTitle60(id,G60460)+"?":"¿Guardar esta macro global en "+MouseTitle60(id,G60460)+"?\n"+string.Join(" → ",steps.Select(s=>Steps51[s]));
        if(!remove)prompt+="\n"+Map53[id].hint;
        if(!Confirm4(prompt)||hub==null||!hub.Granted(owner,64))return null;
        string[] old;
        bool had=bindings51.TryGetValue(id,out old);
        if(remove)bindings51.Remove(id);else bindings51[id]=steps;
        try{
            Bind51();
            if(!remove&&!armed51.Contains(id))throw new InvalidOperationException();
            using(var k=Registry.CurrentUser.CreateSubKey(key))
                k.SetValue("Hotkeys51",bindings51.Select(p=>p.Key+"|"+string.Join("|",p.Value)).ToArray(),RegistryValueKind.MultiString);
            return "{}";
        }catch{
            if(had)bindings51[id]=old;else bindings51.Remove(id);
            Bind51();return null;
        }
    }
}
