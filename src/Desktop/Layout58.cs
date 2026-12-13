using System;
using System.Collections.Generic;
using System.Linq;

internal sealed partial class HubServer
{
    // Zero is the legacy 1x1 size. Only the upper left corner stores a key.
    internal static int Width58(PadKey k){return k==null||k.wide==0?1:k.wide;}
    internal static int Height58(PadKey k){return k==null||k.tall==0?1:k.tall;}
    internal static int[] Slots58(Pad p, int pos, PadKey k){
        int w=Width58(k), h=Height58(k);
        if(pos<0||pos>=90||w<1||h<1||w>p.cols||h>p.rows||
            pos%p.cols+w>p.cols||pos/p.cols%p.rows+h>p.rows||
            pos+(h-1)*p.cols+w>90)return null;
        var slots=new int[w*h];
        for(int i=0;i<slots.Length;i++)slots[i]=pos+i/w*p.cols+i%w;
        return slots;
    }
    internal static bool Fits58(Pad p){
        var used=new bool[90];
        for(int i=0;i<p.keys.Count;i++){
            if(p.keys[i]==null)continue;
            int[] slots=Slots58(p,i,p.keys[i]);
            if(slots==null||slots.Any(j=>used[j]))return false;
            foreach(int j in slots)used[j]=true;
        }
        return true;
    }
    internal static int Anchor58(Pad p,int at,int w,int h){
        int count=p.cols*p.rows;
        return at/count*count+Math.Min(at/p.cols%p.rows,p.rows-h)*p.cols+Math.Min(at%p.cols,p.cols-w);
    }
    // Build in isolation. Pin the new rectangle, preserve unaffected anchors, then
    // relocate the displaced keys (largest first). Failed operations never mutate p.
    internal static List<PadKey> Arrange58(Pad p,int source,int target,PadKey key){
        var used=new bool[90];
        var result=new PadKey[90];
        Func<int,PadKey,bool> put=(at,k)=>{
            var slots=Slots58(p,at,k);
            if(slots==null||slots.Any(i=>used[i]))return false;
            foreach(int i in slots)used[i]=true;
            result[at]=k;
            return true;
        };
        if(key!=null&&!put(target,key))return null;
        var pending=new List<PadKey>();
        for(int i=0;i<p.keys.Count;i++){
            var k=p.keys[i];
            if(i==source||k==null)continue;
            if(!put(i,k))pending.Add(k);
        }
        foreach(var k in pending.OrderByDescending(k=>Width58(k)*Height58(k))){
            if(source>=0&&put(source,k))continue;
            if(!Enumerable.Range(0,90).Any(i=>put(i,k)))return null;
        }
        return result.Take(Array.FindLastIndex(result,k=>k!=null)+1).ToList();
    }
}
