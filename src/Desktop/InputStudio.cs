using System;
using System.Linq;
using System.Collections.Generic;

partial class Luz
{
    static readonly uint[] get52={112,10,22,104},set52={113,11,23,105};
    static readonly int[] lo52={1,0,0,1},hi52={20,31,3,20};
    static readonly string[] fields52={"Velocidad del puntero","Repetición del teclado","Espera de repetición","Líneas de la rueda"};
    internal static bool Setting52(int index,int value)
    {
        return index>=0&&index<fields52.Length&&value>=lo52[index]&&value<=hi52[index];
    }
    static string[] SharedSteps131(string[] steps,bool programsAllowed){
        if(steps==null)return new string[0];
        return !programsAllowed&&steps.Length==1&&ProgramId131(steps[0])?new[]{"program"}:steps;
    }
    string InputStudio52(string owner,string value)
    {
        var source=hub;
        if(source==null||!source.Granted(owner,64))return null;
        if(value.Length==0){
            bool programsAllowed=source.Granted(owner,66);
            if(programsAllowed)RefreshPrograms131();
            var values=Enumerable.Range(0,4).Select(i=>{
                int n;
                return new {id=i,title=fields52[i],min=lo52[i],max=hi52[i],available=ReadSetting51(get52[i],0,out n,0),value=n};
            }).ToArray();
            bool g604=G60460;
            string payload=Json4(new {receiver=IdentifyReceiver53((int)receiver53),mouseProfile=g604?"g604":"hid",specialEnabled=SpecialEnabled53,specialReady=SpecialReady53,
                specialStatus=SpecialStatus53,keyboard=Keyboard60(),settings=values,actions=Steps51,keys=KeyChoices131,keyRows=KeyRows131,
                programsAllowed,programsLoading=programsAllowed&&ProgramsLoading131,programs=programsAllowed?ProgramChoices131:new Dictionary<string,string>(),
                bindings=Triggers51.Select((title,index)=>new{
                title=MouseTitle60(index,g604),label=MouseLabel60(index,g604),row=Map53[index].row,hint=SpecialHint53(index),available=SpecialAvailable53(index),index=index,active=armed51.Contains(index),
                vk=Map53[index].vk,direct=Map53[index].direct,steps=SharedSteps131(bindings51.ContainsKey(index)?bindings51[index]:null,programsAllowed)
            }).ToArray()});
            return hub==source&&source.Granted(owner,programsAllowed?66:64)?payload:null;
        }
        var fields=value.Split(':');
        int id,level;
        if(fields.Length!=3||!int.TryParse(fields[1],out id))return null;
        if(fields[0]=="setting"&&int.TryParse(fields[2],out level)&&Setting52(id,level)){
            if(!Confirm4("¿Cambiar el ajuste de Windows para todos los dispositivos?\n"+fields52[id]+" · "+level)
               ||hub!=source||!source.Granted(owner,64))return null;
            if(!WriteSetting51(set52[id],id==0?0:(uint)level,id==0?(IntPtr)level:IntPtr.Zero,3))return null;
            int actual;
            return ReadSetting51(get52[id],0,out actual,0)&&actual==level?"{}":null;
        }
        if(fields[0]!="macro"||id<0||id>=Triggers51.Length)return null;
        bool remove=fields[2]=="remove";
        string[] steps=remove?null:fields[2].Split(',');
        bool program=!remove&&ProgramId131(steps[0]);
        int permission=program?66:64;
        if(!source.Granted(owner,permission))return null;
        if(!remove&&(!ValidMacro51(id,steps)||AssignmentConflict131(id,steps)||!SpecialAvailable53(id)))return null;
        string trigger=MouseTitle60(id,G60460);
        string prompt=remove?"¿Quitar la asignación de "+trigger+"?":"¿Guardar esta asignación en "+trigger+"?\n"+
            (program?"Abrir programa · ":"")+String.Join(" → ",steps.Select(StepLabel131));
        if(program)prompt+="\n"+programs131.apps[steps[0]].target;
        if(!remove)prompt+="\n"+SpecialHint53(id);
        if(!Confirm4(prompt)||hub!=source||!source.Granted(owner,permission))return null;
        return SaveAssignment131(id,steps)?"{}":null;
    }
}
