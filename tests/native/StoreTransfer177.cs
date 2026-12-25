// Dedicated test binary. This file is never included in Luma. A private
// loopback server supplies deterministic bytes to our own worker, exercising
// the real process monitor, controller navigation, cancellation and receipts.
// It does not start a client or claim that Legendary supports resumption.
using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Controls;
using Keys=System.Windows.Forms.Keys;
using Entry=NativeLibrary159.Entry;

internal sealed partial class ClassicInstall {
    const int Block177=65536,Length177=Block177*4;
    const string App177="Demo177";
    static readonly DirectoryInfo Root177=new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
    static readonly string File177=Path.Combine(Root177.FullName,App177,"payload.bin");
    static void Assert177(bool ok,string step){if(!ok)throw new InvalidOperationException(step);}
    static byte[] Bytes177(int index){
        var block=new byte[Block177];
        for(int i=0;i<block.Length;i++)block[i]=(byte)((i+index)%251);
        return block;
    }
    // Receives no arbitrary URL, file name, parameters or shell commands.
    static int Worker177(int port){
        Assert177(Environment.GetEnvironmentVariable("LUMA_FIXTURE_177")==Root177.Name,"private worker");
        var request=(HttpWebRequest)WebRequest.Create("http://127.0.0.1:"+port+"/"+Root177.Name);
        request.Proxy=null;request.AllowAutoRedirect=false;request.Timeout=10000;request.ReadWriteTimeout=10000;
        int start=File.Exists(File177)?checked((int)new FileInfo(File177).Length):0;
        if(start>0)request.AddRange(start);
        try{
            using(var response=(HttpWebResponse)request.GetResponse())
            using(var input=response.GetResponseStream())
            using(var file=new FileStream(File177,FileMode.Append,FileAccess.Write,FileShare.Read)){
                Assert177((int)response.StatusCode==(start>0?206:200)&&response.ContentLength==Length177-start,"HTTP length");
                for(int offset=start;offset<Length177;offset+=Block177){
                    var expected=Bytes177(offset/Block177);
                    var block=new byte[Block177];
                    for(int n=0;n<Block177;){
                        int count=input.Read(block,n,Block177-n);
                        if(count==0)return 2;
                        n+=count;
                    }
                    for(int i=0;i<block.Length;i++)Assert177(block[i]==expected[i],"payload");
                    file.Write(block,0,block.Length);file.Flush(true);
                    int percent=(offset+Block177)*100/Length177;
                    var stream=percent%50==0?Console.Out:Console.Error;
                    stream.WriteLine("Progress: "+percent+"%");stream.Flush();
                }
            }
        }catch(IOException){return 2;}catch(WebException){return 2;}
        return 0;
    }
    static void Serve177(TcpListener server,int start,int end,ClassicInstall ui,Receipt receipt){
        var incoming=server.AcceptTcpClientAsync();
        Assert177(incoming.Wait(10000),"accept worker");
        using(var client=incoming.Result){
            client.ReceiveTimeout=client.SendTimeout=10000;
            using(var net=client.GetStream())
            using(var reader=new StreamReader(net,Encoding.ASCII,false,1024,true)){
                Assert177(reader.ReadLine()=="GET /"+Root177.Name+" HTTP/1.1","worker route");
                string range="";
                for(int i=0;i<64;i++){
                    string line=reader.ReadLine();
                    Assert177(line!=null&&line.Length<2048,"HTTP header");
                    if(line=="")break;
                    if(line.StartsWith("Range:",StringComparison.OrdinalIgnoreCase))range=line.Substring(6).Trim();
                }
                Assert177(range==(start==0?"":"bytes="+start+"-"),"resume offset");
                string status=start==0?"200 OK":"206 Partial Content\r\nContent-Range: bytes "+start+"-"+(Length177-1)+"/"+Length177;
                var head=Encoding.ASCII.GetBytes("HTTP/1.1 "+status+"\r\nContent-Length: "+(Length177-start)+"\r\nConnection: close\r\n\r\n");
                if(end==Length177){
                    // Leave the confirmation open. A successful finish must
                    // retire this action, including its controller focus.
                    Assert177(SpinWait.SpinUntil(()=>receipt.job.CanCancel,5000),"last job");
                    ui.DisplayProgress();ui.Input(Keys.Down);ui.Input(Keys.Enter);
                    Assert177(ui.page=="cancel"&&ui.cursor==0,"pending confirmation");
                }
                net.Write(head,0,head.Length);
                for(int offset=start;offset<end;offset+=Block177){
                    net.Write(Bytes177(offset/Block177),0,Block177);
                    int expected=Math.Min(99,(offset+Block177)*100/Length177);
                    Assert177(SpinWait.SpinUntil(()=>receipt.job.percent==expected,7000),"monitor "+expected);
                    ui.DisplayProgress();
                    Assert177(ui.page==(end==Length177?"cancel":"receipt")&&ui.selected==receipt&&receipt.percent==expected&&receipt.state==State.Checking,"receipt "+expected);
                }
                if(end==3*Block177){
                    Assert177(receipt.job.CanCancel,"owned job");
                    ui.Input(Keys.Down);ui.Input(Keys.Enter);
                    Assert177(ui.page=="cancel"&&ui.cursor==0&&!receipt.job.cancelled,"safe confirmation");
                    ui.Input(Keys.Down);ui.Input(Keys.Enter);
                    Assert177(ui.page=="desk"&&receipt.job.cancelled,"confirmed cancellation");
                }
                // The first response deliberately ends at 50%, before the
                // advertised content length. A clean HTTP 200 is insufficient.
            }
        }
    }
    static void Attempt177(ClassicInstall ui,int start,int end){
        var server=new TcpListener(IPAddress.Loopback,0);
        server.Start(1);
        var job=new Transfer();
        Task<string> task=null;
        try{
            int port=((IPEndPoint)server.LocalEndpoint).Port;
            var info=new ProcessStartInfo(Assembly.GetExecutingAssembly().Location,"--fetch "+port){
                CreateNoWindow=true,UseShellExecute=false,WorkingDirectory=Root177.FullName};
            info.EnvironmentVariables["LUMA_FIXTURE_177"]=Root177.Name;
            var game=new Entry(NativeStores160.KeyOf("Epic",App177),"Demo","Epic","","",null){token=App177};
            var receipt=ui.Create(game,job);
            Assert177(receipt!=null&&ui.receipts.Count==1,"one request per game");
            ui.Downloads();ui.Input(Keys.Enter);
            task=Task.Run(()=>MonitorCommand(info,job));
            Serve177(server,start,end,ui,receipt);
            Assert177(task.Wait(12000)&&!job.CanCancel,"worker exited");
            Assert177(new FileInfo(File177).Length==end,"partial bytes");
            var actual=new Plan{app=App177,title="Demo",size=Length177,bytes=Length177,installed=true,parent=Root177.FullName.TrimEnd('\\')};
            var selected=new Plan{app=App177,title="Demo",size=Length177,bytes=Length177};
            if(end<Length177){
                bool cancelled=end==3*Block177;
                Assert177(task.Result==null&&job.cancelled==cancelled,"failed transfer");
                if(cancelled)Assert177(ConfirmInstallation(selected,actual,actual.parent,job)!="","reject cancelled receipt");
                ui.Finish(receipt,false,"Interrupted");
                Assert177(receipt.state==(cancelled?State.Cancelled:State.Unknown)&&!receipt.busy&&!File.Exists(ReceiptFile(App177)),"no false completion");
            }else{
                Assert177(task.Result==""&&job.percent==99&&!job.Cancel(),"pending verification");
                var data=File.ReadAllBytes(File177);
                for(int i=0;i<data.Length;i++)Assert177(data[i]==(i/Block177+i%Block177)%251,"resumed bytes");
                selected.bytes++;
                Assert177(ConfirmInstallation(selected,actual,actual.parent,job)!=""&&!File.Exists(ReceiptFile(App177)),"reject changed bytes");
                selected.bytes--;
                selected.title="Other";
                Assert177(ConfirmInstallation(selected,actual,actual.parent,job)!=""&&!File.Exists(ReceiptFile(App177)),"reject wrong edition");
                selected.title="Demo";
                Assert177(ConfirmInstallation(selected,actual,actual.parent,job)=="","matching installation");
                ui.Finish(receipt,true,"");
                Assert177(receipt.state==State.Done&&receipt.percent==100&&File.Exists(ReceiptFile(App177)),"registered local fixture");
                Assert177(ui.page=="receipt"&&ui.selected==receipt&&ui.cursor==0&&!ui.rows.Exists(r=>r.name=="Cancelar descarga"),"retire stale confirmation");
            }
        }finally{
            server.Stop();
            if(task!=null&&!task.IsCompleted){job.Cancel();task.Wait(12000);}
            job.Dispose();
        }
    }
    static void Discover180(){
        var steam=new Entry("steam_32","Faro","Steam","","",null){token="32"};
        string root=Root177.FullName.TrimEnd('\\'),other=Path.Combine(root,"other");
        string apps=Directory.CreateDirectory(Path.Combine(root,"steamapps")).FullName;
        string twin=Directory.CreateDirectory(Path.Combine(other,"steamapps")).FullName;
        string file=Path.Combine(apps,"appmanifest_32.acf");
        string paused="\"AppState\"\n{\n\"appid\" \"32\"\n\"StateFlags\" \"512\"\n"+
            "\"BytesToDownload\" \"1000\"\n\"BytesDownloaded\" \"480\"\n}";
        File.WriteAllText(file,paused);
        var cards=new[]{steam};
        Func<NativeStores160.SteamSample[]> read=()=>NativeStores160.OngoingSteam180(cards,root);
        var found=read();
        Assert177(found.Length==1&&found[0].paused&&found[0].Percent==48,"paused transfer on disk");
        Assert177(NativeStores160.OngoingSteam180(new[]{steam,steam},root).Length==0,"ambiguous library");
        File.WriteAllText(file,paused.Replace("512","1048576"));
        found=read();
        Assert177(found.Length==1&&!found[0].paused&&found[0].Percent==48,"active transfer on disk");
        File.WriteAllText(file,paused.Replace("512","6"));
        Assert177(read().Length==0,"old data, no current transfer");
        File.WriteAllText(file,paused.Replace("32","33"));
        Assert177(read().Length==0,"product mismatch");
        File.WriteAllText(file,paused);
        File.WriteAllText(Path.Combine(apps,"libraryfolders.vdf"),"\"path\" \""+other.Replace(@"\",@"\\")+"\"");
        File.WriteAllText(Path.Combine(twin,"appmanifest_32.acf"),paused);
        Assert177(read().Length==0,"same manifest in two volumes");
        Console.WriteLine("PASS Steam passive discovery across 2 library directories, paused, active, stale and conflicting IDs");
    }
    [STAThread] static int Main(string[] args){
        try{
            Assert177(Regex.IsMatch(Root177.Name,@"\Atransfer-[0-9a-f]{32}\z")&&Root177.Parent.Name=="build"&&
                Clean(Root177.FullName)&&NativeLibrary159.LocalFolder(Root177.FullName.TrimEnd('\\')),"isolated build directory");
            if(args.Length==2&&args[0]=="--fetch")return Worker177(int.Parse(args[1]));
            Assert177(args.Length==0&&!Directory.Exists(Path.Combine(Root177.FullName,App177)),"fresh build");
            Directory.CreateDirectory(Path.Combine(Root177.FullName,App177));
            Discover180();
            int refresh=0;
            using(var ui=new ClassicInstall(new Grid(),()=>{},()=>refresh++,s=>{},true)){
                Attempt177(ui,0,2*Block177);
                Attempt177(ui,2*Block177,3*Block177);
                Attempt177(ui,3*Block177,Length177);
                Assert177(refresh==1,"refresh after verification only");
            }
            Console.WriteLine("PASS loopback HTTP 200/206, interrupted at 50%, cancelled at 75%, resumed 262144 bytes, 99% until verified, 1 local receipt");
            return 0;
        }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
    }
}
