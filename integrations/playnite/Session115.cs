using System;
using System.Collections.Generic;
using System.IO.MemoryMappedFiles;
using System.IO;
using Playnite.SDK.Models;

public sealed partial class LumaCollections {
    // An anonymous page backed by the OS lives only while the publisher is
    // alive. The client can choose only its own, previously saved rules.
    internal sealed class Games115:IDisposable {
        readonly List<Guid> running=new List<Guid>();
        readonly string name;
        MemoryMappedFile map;
        int revision;
        internal Games115(string name){this.name=name;}
        internal void Change(Guid id,bool on){
            if(id==Guid.Empty)return;
            lock(running){
                running.Remove(id);
                if(on)running.Add(id);
                try{
                    if(running.Count==0){Dispose();return;}
                    if(map==null)map=MemoryMappedFile.CreateNew(name,272,MemoryMappedFileAccess.ReadWrite);
                    using(var writer=map.CreateViewAccessor(0,272,MemoryMappedFileAccess.ReadWrite)){
                        writer.Write(0,++revision);
                        int count=Math.Min(16,running.Count);
                        writer.Write(4,count);
                        for(int i=0;i<count;i++){
                            var bytes=running[running.Count-1-i].ToByteArray();
                            writer.WriteArray(16+16*i,bytes,0,16);
                        }
                        System.Threading.Thread.MemoryBarrier();
                        if(revision%2==0)revision++;
                        writer.Write(0,++revision);
                    }
                }catch(IOException){}catch(UnauthorizedAccessException){}
            }
        }
        public void Dispose(){
            lock(running){
                running.Clear();
                if(map!=null){
                    try{using(var v=map.CreateViewAccessor())v.Write(0,0);}catch(IOException){}
                    map.Dispose();map=null;
                }
            }
        }
    }
    readonly Games115 session115=new Games115(@"Local\Luma.Games115");
    void Track115(Game game,bool start){
        try{if(game!=null&&!game.Hidden)session115.Change(game.Id,start);
            else if(game!=null&&!start)session115.Change(game.Id,false);}
        catch(Exception e){logger.Warn("Luma Deck session: "+e.GetType().Name);}
    }
}
