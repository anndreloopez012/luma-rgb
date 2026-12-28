#if LUMA_OWNED_LAB
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

// A temporary loopback endpoint supplies only synthetic list responses and
// records the argv received by the helper. This exercises the host's actual
// spawn, CSV, legacy CLI, cache and stream path, not GameStream or pairing.
internal static partial class ClassicRemote {
    static void LoopCheck(bool ok,string reason){
        if(!ok)throw new InvalidOperationException("Moonlight CLI test: "+reason);
    }
    // Print just option names for a read-only check against the signed
    // portable client's help. No address, host profile or command is used.
    internal static int Options183(){
        var row=ParseLabel(Title("Fixture",Guid.NewGuid()));
        foreach(var enabled in new[]{true,false}){
            var p=new Profile{address="10.4.3.2:50489",resolution="1920x1200",fps=120,mbps=35,audio="stereo",codec="AV1",
                adaptive=true,hdr=enabled,localAudio=enabled,multi=enabled,overlay=enabled};
            var command=Arguments(p,row,row.id,6,false,100,1000);
            foreach(string token in command.Split(' ').Where(x=>x.StartsWith("--",StringComparison.Ordinal)))
                Console.WriteLine(token);
        }
        return 0;
    }
    static void ProbeLoopback(){
        var root=AppDomain.CurrentDomain.BaseDirectory;
        var path=Path.Combine(root,"LoopProbe.exe");
        LoopCheck(NativeLibrary159.LocalFile(path,1<<20),"fixture");
        var p=new Profile{address="10.4.3.2:50489",resolution="1920x1200",fps=120,mbps=35,audio="stereo",codec="AV1",
            adaptive=true,hdr=true,localAudio=false,multi=false,overlay=false};
        var app=new Client{path=path,major=6,profile=p};
        string title="La órbita de Ana & Jorge";
        string label=Title(title,Guid.NewGuid());
        string hidden=Title("Hidden",Guid.NewGuid());
        var dir=Directory.CreateDirectory(Path.Combine(root,"boxart"));
        File.WriteAllText(Path.Combine(root,"portable.dat"),"");
        var art=Path.Combine(dir.FullName,"fixture.png");
        File.WriteAllBytes(art,Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII="));
        var csv=Header+"\r\n\"Desktop\",0,false,false,false,false,\"\"\r\n\""+hidden+"\",1,false,false,true,true,\"\"\r\n\""+
            label+"\",2,true,false,false,true,\""+new Uri(art).AbsoluteUri+"\"\r\n";
        var responses=new[]{csv,csv+"truncated\n","unknown option --csv",label+"\n","","","Computer example.invalid has not been paired.","Failed to connect to example.invalid"};
        var seen=new string[responses.Length][];
        var server=new TcpListener(IPAddress.Loopback,0);
        var old=Environment.GetEnvironmentVariable("LUMA_TEST_PORT");
        try{
            server.ExclusiveAddressUse=true;
            server.Start(1);
            Environment.SetEnvironmentVariable("LUMA_TEST_PORT",((IPEndPoint)server.LocalEndpoint).Port.ToString());
            var fixture=Task.Run(()=>{
                for(int n=0;n<responses.Length;n++){
                    using(var peer=server.AcceptTcpClient()){
                        peer.ReceiveTimeout=4000;peer.SendTimeout=4000;
                        using(var stream=peer.GetStream())
                        using(var reader=new StreamReader(stream,Encoding.UTF8,true,1024,true))
                        using(var writer=new StreamWriter(stream,new UTF8Encoding(false))){
                            LoopCheck(reader.ReadLine()==Environment.GetEnvironmentVariable("LUMA_REMOTE_LAB"),"session");
                            var count=int.Parse(reader.ReadLine());
                            LoopCheck(count>=2&&count<=48,"args");
                            seen[n]=Enumerable.Range(0,count).Select(k=>reader.ReadLine()).ToArray();
                            writer.WriteLine(n==2||n>=6?"error":"ok");
                            writer.WriteLine(Convert.ToBase64String(Encoding.UTF8.GetBytes(responses[n])));
                        }
                    }
                }
            });
            var catalog=List(app,true);
            var cards=Cards(catalog,p);
            LoopCheck(cards.Length==1&&cards[0].name==title,"hidden filtering or title");
            Directory.CreateDirectory(Preview);
            var row=catalog.games.Single();
            string first=CopyArt(app,row);
            LoopCheck(!String.IsNullOrEmpty(first),"initial cover");
            // A later refresh must replace the stale copy atomically. A broken
            // replacement must leave the last complete image intact.
            var original=File.ReadAllBytes(art);
            File.WriteAllText(first,"old");
            File.SetLastWriteTimeUtc(first,DateTime.UtcNow.AddHours(-1));
            LoopCheck(CopyArt(app,row)==first&&File.ReadAllBytes(first).SequenceEqual(original),"changed cover");
            File.WriteAllText(art,"truncated");
            File.SetLastWriteTimeUtc(first,DateTime.UtcNow.AddHours(-1));
            LoopCheck(CopyArt(app,row)==""&&File.ReadAllBytes(first).SequenceEqual(original),"invalid cover preserves cache");
            File.WriteAllBytes(art,original.Take(35).Concat(original.Skip(original.Length-12)).ToArray());
            LoopCheck(CopyArt(app,row)==""&&File.ReadAllBytes(first).SequenceEqual(original),"broken pixels with intact PNG header and trailer");
            File.WriteAllBytes(art,original);
            File.WriteAllText(first,"bad cache");
            File.SetLastWriteTimeUtc(first,DateTime.UtcNow.AddSeconds(10));
            LoopCheck(CopyArt(app,row)==first&&File.ReadAllBytes(first).SequenceEqual(original),"repair corrupt newer cached file");
            row.cover=first;
            LoopCheck(!String.IsNullOrEmpty(row.cover)&&Cards(catalog,p)[0].cover==row.cover,"scoped box art");
            var other=Json().Deserialize<Profile>(Json().Serialize(p));
            other.address="10.4.3.3:50489";
            var elsewhere=Json().Deserialize<Catalog>(Json().Serialize(catalog));elsewhere.address=other.address;
            LoopCheck(Cards(elsewhere,other)[0].cover=="","do not reuse cover from other PC");
            var bad=false;
            try{List(app,true);}catch(InvalidDataException){bad=true;}
            LoopCheck(bad,"partial response");
            var fallback=List(app,true);
            LoopCheck(Cards(fallback,p).Single().id==cards[0].id,"legacy identity");
            for(int n=0;n<2;n++){
                var info=Start(app,Arguments(p,row,row.id,app.major,n==1,20,1000,n==0));
                info.CreateNoWindow=true;
                using(var process=Process.Start(info)){
                    LoopCheck(process.WaitForExit(8000)&&process.ExitCode==0,"stream process");
                }
            }
            foreach(var issue in new[]{SyncIssue183.Pairing,SyncIssue183.Offline}){
                bool expectedFailure=false;
                try{List(app,true);}catch(ClientFailure183 ex){expectedFailure=ex.issue==issue;}
                LoopCheck(expectedFailure&&Cards(catalog,p).Single().cover==first,"client failure retains last good card");
            }
            LoopCheck(fixture.Wait(5000),"fixture completion");
            for(int n=0;n<4;n++){
                var expected=n<3?new[]{"list",p.address,"--csv"}:new[]{"list",p.address};
                LoopCheck(seen[n].SequenceEqual(expected),"list arguments");
            }
            for(int n=4;n<=5;n++){
                var args=seen[n];bool normal=n==4;
                LoopCheck(args.Take(3).SequenceEqual(new[]{"stream",p.address,label}),"exact app label");
                LoopCheck(args.Skip(3).Take(6).SequenceEqual(new[]{"--resolution",normal?"1920x1200":"1280x720",
                    "--fps",normal?"120":"60","--bitrate",normal?"35000":"8000"}),"quality plan");
                LoopCheck(args.Contains(normal?"--multi-controller":"--no-multi-controller")&&
                    !args.Contains(normal?"--no-multi-controller":"--multi-controller"),"controller mode");
            }
            Console.WriteLine("PASS local Moonlight CLI contract: 8 loopback exchanges, private CLI fixture only.");
        }finally{
            server.Stop();Environment.SetEnvironmentVariable("LUMA_TEST_PORT",old);
        }
    }
}
#endif
