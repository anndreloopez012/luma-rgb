using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Controls;
using System.Windows.Media;
using System.Web.Script.Serialization;
using Game=NativeLibrary159.Entry;
using Keys=System.Windows.Forms.Keys;

internal sealed partial class ClassicHost {
    // Generate a tiny in-memory appinfo file for both the inline and indexed
    // variants. No installed client or actual game data is accessed.
    static Dictionary<string,int> SmartFixture(uint version){
        using(var file=new MemoryStream())
        using(var w=new BinaryWriter(file)){
            bool indexed=version==0x07564429;
            var keys=new List<string>();
            Action<string> text=s=>{w.Write(System.Text.Encoding.ASCII.GetBytes(s));w.Write((byte)0);};
            Action<byte,string> key=(tag,name)=>{
                w.Write(tag);
                if(indexed){if(!keys.Contains(name))keys.Add(name);w.Write(keys.IndexOf(name));}
                else text(name);
            };
            w.Write(version);w.Write(1);
            if(indexed)w.Write(0L);
            Action<int,string> write=(id,category)=>{
                w.Write(id);long before=file.Position;w.Write(0);
                w.Write(new byte[version==0x07564427?40:60]);
                key(0,"appinfo");key(2,"appid");w.Write(id);
                key(0,"common");key(0,"category");
                key(1,category);text("1");key(1,"category_37");text("0");
                w.Write((byte)8);w.Write((byte)8);
                key(1,"category_39");text("1");
                w.Write((byte)8);w.Write((byte)8);
                long after=file.Position;
                file.Position=before;w.Write((int)(after-before-4));file.Position=after;
            };
            write(1,"category_39");write(2,"category_38");write(3,"category_44");write(4,"category_1");write(4,"category_1");
            w.Write(0);
            if(indexed){
                long start=file.Position;file.Position=8;w.Write(start);file.Position=start;
                w.Write(keys.Count);foreach(var k in keys)text(k);
            }
            file.Position=0;return NativeCommunity160.ReadSmartTags(file,new HashSet<uint>{1,2,3,4});
        }
    }
    // v42 shards have a per-file key table and variable-length index summaries.
    static byte[] ShardFixture(uint inner=1,bool repeated=false,bool released=true,int kind=1){
        var names=System.Text.Encoding.ASCII.GetBytes("appinfo\0appid\0common\0category\0category_39\0");
        using(var file=new MemoryStream())
        using(var w=new BinaryWriter(file)){
            int n=repeated?2:1;
            w.Write(0x0756442a);w.Write(1);w.Write(NativeCommunity160.SmartShard(1));w.Write(256);
            w.Write(n);w.Write(84*n);w.Write(5);w.Write(names.Length);w.Write(55);
            w.Write(0L);
            for(int i=0;i<n;i++){
                w.Write(1);w.Write(0);w.Write(55);w.Write(68);
                w.Write(new byte[16]);w.Write((byte)(released?0:1));w.Write(new byte[20]);
                w.Write(kind);w.Write(new byte[27]);
            }
            w.Write(names);w.Write(new byte[20]);
            w.Write((byte)0);w.Write(0);
            w.Write((byte)2);w.Write(1);w.Write(inner);
            w.Write((byte)0);w.Write(2);
            w.Write((byte)0);w.Write(3);
            w.Write((byte)1);w.Write(4);w.Write((byte)'1');w.Write((byte)0);
            w.Write(new byte[]{8,8,8,8});
            return file.ToArray();
        }
    }
    internal static void CheckSmartShards(){
        int shard=NativeCommunity160.SmartShard(1);
        Func<byte[],uint,int,int> lookup=(bytes,id,index)=>{
            try{
                using(var input=new MemoryStream(bytes)){
                    var parsed=NativeCommunity160.ReadSmartShard(input,new HashSet<uint>{id},index,System.Diagnostics.Stopwatch.StartNew());
                    return parsed.Count==0?0:parsed["steam_1"];
                }
            }catch(InvalidDataException){return 0;}
        };
        var valid=ShardFixture();
        Require(shard==183&&lookup(valid,1,shard)==3,"Steam v42 shard lookup and indexed VDF");
        Require(lookup(valid,2,shard)==0&&lookup(valid,1,shard^1)==0,"other app or other shard");
        Require(lookup(ShardFixture(2),1,shard)==0&&lookup(ShardFixture(1,true),1,shard)==0,"mismatched or duplicate app");
        Require(lookup(ShardFixture(1,false,false),1,shard)==0&&lookup(ShardFixture(1,false,true,32),1,shard)==0,"prerelease and DLC excluded");
        Require(lookup(valid.Take(valid.Length-1).ToArray(),1,shard)==0,"truncated shard");
        foreach(int offset in new[]{0,4,12,16,20,24,28,32,48,52,56}){
            var corrupt=valid.ToArray();
            Buffer.BlockCopy(BitConverter.GetBytes(uint.MaxValue),0,corrupt,offset,4);
            Require(lookup(corrupt,1,shard)==0,"malformed v42 header/index");
        }
    }
    static void CheckSmart(){
        CheckSmartShards();
        foreach(uint version in new uint[]{0x07564427,0x07564428,0x07564429}){
            var tags=SmartFixture(version);
            Require(tags.Count==2&&tags["steam_1"]==3&&tags["steam_2"]==2,"co-op vs online, duplicate ignored");
        }
        var known=new Dictionary<string,int>();
        var products=new HashSet<string>{"steam_1297999995"};
        NativeStores160.IncludeVerifiedCouch175(products,known);
        Require(known.Count==0,"GOG couch confirmation must never match other stores");
        products.Add(NativeStores160.KeyOf("GOG","1297999995"));
        NativeStores160.IncludeVerifiedCouch175(products,known);
        Require(known.Count==1&&known["gog_1297999995"]==3,"GOG couch release");
        var meta=new Dictionary<string,object>{{"description","Shared/Split Screen Co-op"},{"title","Multiplayer"}};
        Require(NativeStores160.SmartMetadata(meta)==0,"only explicit play labels");
        meta["gameModes"]=new[]{"Cooperativo en línea","Single Player"};
        Require(NativeStores160.SmartMetadata(meta)==2,"online co-op is not couch");
        meta["features"]=new object[]{new Dictionary<string,object>{{"name","Shared/Split Screen Co-op"}}};
        Require(NativeStores160.SmartMetadata(meta)==3,"confirmed couch mode");
        const string epic=@"{""items"":{""product"":{""item"":{""id"":""product"",""namespace"":""demo"",""itemType"":""DURABLE"",
            ""title"":""Luma test"",""status"":""ACTIVE"",""releaseInfo"":[{""appId"":""test-App"",""platform"":[""Windows""]}],
            ""categories"":[{""path"":""games""}],""tags"":[{""name"":""Cooperativo local""}]}}}}";
        string key=NativeStores160.KeyOf("Epic","test-App");
        Require(NativeStores160.SmartEpic(epic,new HashSet<string>{key})[key]==3,"Epic metadata exact id");
        Require(NativeStores160.SmartEpic(epic,new HashSet<string>{"steam_1"}).Count==0,"ignore unrelated entries");
        string id=Guid.NewGuid().ToString("D"),other=Guid.NewGuid().ToString("D");
        var files=new Dictionary<string,string>();
        var map=new Dictionary<string,string>{{id,"steam_1"},{other,"steam_2"}};
        ImportSmart(files,2,new[]{id},new[]{other},map);
        var restored=new JavaScriptSerializer().Deserialize<SmartProfile>(files[SmartName(2)]);
        Require(restored.Accept(2)&&!restored.Accept(1)&&restored.progress["steam_1"]==1&&restored.progress["steam_2"]==2,"smart profile import");
        bool invalid=false;
        try{ImportSmart(files,1,new[]{id},new[]{id},map);}catch(InvalidDataException){invalid=true;}
        Require(invalid,"contradictory progress");
        using(var h=new ClassicHost(true))h.VerifySmart();
    }
    void CheckSeats175(System.Windows.FrameworkElement view){
        const string usb=@"USB\VID_057E&PID_2009\";
        var interfaces=String.Join("\0",new[]{usb+"A",usb.ToLowerInvariant()+"B",usb+"X\\child",usb,
            @"USB\VID_057E&PID_2009&MI_00\X",@"HID\VID_057E&PID_2009\X",@"BTHENUM\VID_057E&PID_2009\X",
            @"USB\VID_057E&PID_20090\X"})+"\0\0";
        Require(ClassicPadHealth179.Parents(interfaces.ToCharArray())==2&&ClassicPadHealth179.Parents(new char[2])==0
            &&ClassicPadHealth179.Parents((usb+"A\0").ToCharArray())==-1,"only complete, present USB parent records");
        var panel=seats175;
        var pads=Enumerable.Range(1,8).Select(i=>new Luz.LivePad62{session81=i,player132=i,route81=i+50,virtualOn=true,
            activeOutput=i<=4?"xbox":"ps",outputStatus="ready",hidden=true}).ToArray();
        long now=DateTime.UtcNow.Ticks;
        var frame=new Luz.Pads62{sample68=now,pads=pads.Take(2).ToArray()};
        Require(panel!=null&&!panel.testing,"test is opt in");
        Input(Keys.Y);Input(Keys.Down);Input(Keys.Enter);Input(Keys.X);
        Require(panel.testing&&focus==0&&menu=="smartgame"&&!align.IsHitTestVisible&&smartFooter.Text.Contains("Terminar prueba"),"test does not mark or navigate");
        panel.usb=2;panel.outputs=2;
        pads[0].mask161=32768;panel.Draw(frame,15,15,now);
        Require(panel.confirmed==0&&panel.lit==0,"Y used to open a test never confirms a player");
        frame.sample68=++now;
        pads[0].mask161=0;panel.Draw(frame,15,15,now);
        frame.sample68=++now;
        pads[0].tx=83;
        panel.Draw(frame,15,15,now);
        Require(panel.sessions==2&&panel.confirmed==1&&panel.lit==1&&panel.totals.All(t=>t.Text=="2"),
            "two receivers, two sessions and two outputs do not prove player two moved");
        Require(panel.guide.Text.Contains("Centra"),"show neutral step before asking for a different direction");
        pads[0].tx=0;frame.sample68=++now;panel.Draw(frame,15,15,now);
        Require(panel.guide.Text.Contains("J2"),"name the idle second player");
        Capture(view,"pad-test",1280,720);
        var identity=(DockPanel)smartPreview.Children[0];
        Require(identity.Children[0] is Border&&((Border)identity.Children[0]).ActualHeight==132&&
            panel.description.Visibility==System.Windows.Visibility.Collapsed&&panel.metrics.ActualHeight==90,
            "art remains, summary and source make room for test");
        Require(smartPreview.DesiredSize.Height<=align.ActualHeight+1&&panel.badges.All(b=>b.ActualWidth>44)
            &&panel.metrics.Children.Cast<Border>().All(b=>b.Child.DesiredSize.Height<=b.ActualHeight+1&&
                b.Child.DesiredSize.Width<=b.ActualWidth+1),"all labels, counters and badges fit");
        pads[0].tx=0;
        pads[1].player132=1;pads[0].player132=2;
        panel.outputs=1;panel.Draw(frame,15,0,now+=3000000);
        Require(panel.confirmed==2&&panel.lit==0&&panel.totals[2].Text=="1","confirmation follows a session to its new seat");
        pads[1].player132=2;pads[0].player132=1;
        panel.outputs=-1;panel.Draw(frame,15,0,now);
        Require(panel.confirmed==1&&panel.totals[2].Text=="—","unknown count never presented as zero");
        pads[1].tx=83;
        panel.Draw(frame,15,15,now);
        Require(panel.connected==2&&panel.lit==2&&panel.confirmed==3&&!panel.conflict,"two distinct pads, physical plus XInput counted once");
        pads[1].tx=0;pads[0].mask161=4096;
        frame.pads=frame.pads.Reverse().ToArray();
        panel.Draw(frame,15,0,now+=3000000);
        Require(panel.connected==2&&panel.lit==1&&panel.confirmed==3&&!panel.conflict,"stable seats after reorder");
        pads[1].route81=pads[0].route81;
        panel.Draw(frame,0,0,now);
        Require(panel.conflict&&panel.confirmed==0,"duplicate virtual output");
        pads[1].route81=52;pads[0].mask161=0;
        frame.pads=pads;panel.Draw(frame,15,0,now);
        frame.pads[7].ty=-75;
        panel.Draw(frame,15,0,now+=3000000);
        Require(panel.connected==8&&panel.sessions==8&&!panel.conflict&&panel.lit==128&&panel.confirmed==128,"eighth physical seat");
        frame.pads=pads.Take(1).ToArray();panel.Draw(frame,0,0,now);
        Require(panel.connected==1&&panel.lit==0,"disconnect clears last pulse");
        pads[0].stamp161++;panel.Draw(frame,0,0,now);
        Require(panel.lit==1,"released tap between frames");
        frame.sample68=now+=3000000;panel.Draw(frame,0,0,now);
        Require(panel.lit==0&&panel.confirmed==1,"short tap displayed only once, verification persists");
        pads[0].session81++;pads[0].stamp161++;panel.Draw(frame,0,0,now);
        Require(panel.lit==0&&panel.confirmed==0,"reconnection does not replay last tap or inherit activity");
        pads[0].mask161=-1;pads[0].sequence152++;panel.Draw(frame,0,0,now);
        Require(panel.lit==1,"short tap from older bridge");
        panel.Draw(frame,0,0,now+=11000000);
        Require(panel.connected==0&&panel.sessions==0&&panel.confirmed==0,"expired frame");
        panel.Draw(null,5,0,now);
        panel.Draw(null,5,4,now);
        Require(panel.connected==2&&panel.sessions==0&&panel.lit==4,"XInput only, non-contiguous indexes");
        var generic=new ClassicController();
        uint first=0,last=0,axis=32768;bool both=true;
        Func<uint,uint[],int> read=(i,data)=>{
            if(i!=2&&(i!=7||!both))return 1;
            data[2]=32768;data[3]=i==7?axis:32768;
            data[8]=i==2?first:last;
            return 0;
        };
        long ms=0;
        Func<Keys> scan=()=>generic.ReadGeneric175(read,ms+=40);
        Require(scan()==Keys.None&&generic.xOnline==132&&generic.xMoving==0,"two non-contiguous WinMM slots");
        panel.Draw(null,generic.xOnline,generic.xMoving,now);
        last=1;Require(scan()==Keys.Enter&&scan()==Keys.None,"generic eight does not accept twice");
        first=2;Require(scan()==Keys.Escape&&generic.xMoving==132,"generic three independent of held eight");
        panel.Draw(null,generic.xOnline,generic.xMoving,now+=3000000);
        Require(panel.connected==2&&panel.lit==132,"display generic three and eight together");
        both=false;first=0;Require(scan()==Keys.None&&generic.xOnline==4,"generic disconnect");
        both=true;Require(scan()==Keys.None,"generic reconnect requires neutral");
        last=0;scan();last=128;Require(scan()==Keys.Home,"generic start opens game options");
        last=0;scan();axis=0;Require(scan()==Keys.F2,"generic stick up does not toggle favorite");
        axis=32768;first=last=1;Require(scan()==Keys.Enter&&scan()==Keys.None,"two generic presses cause one menu action");
        Input(Keys.Escape);
        Require(menu=="smartgame"&&!panel.testing&&align.IsHitTestVisible&&focus==0&&smartFooter.Text==smartHint&&
            panel.description.Visibility==System.Windows.Visibility.Visible&&panel.metrics.Visibility==System.Windows.Visibility.Collapsed,
            "B restores the same row, summary and source");
        Input(Keys.Y);frame.sample68=now;panel.Draw(frame,0,0,now);
        Require(panel.confirmed==0&&panel.lit==0,"repeat test starts clean");
        Input(Keys.Escape);
    }
    void VerifySmart(){
        var view=Canvas();
        var local=new Game("steam_1","Planeta azul","Steam","","",()=>{throw new InvalidOperationException("Unexpected launch");}){token="1"};
        var remote=new Game("steam_2","Anillos","Steam","","",null){token="2"};
        var other=new Game("steam_3","Multiplayer Co-op","Steam","","",null){token="3"};
        Bind(new[]{local,remote,other,new Game("utility_9","Tool","Steam","","",null)},"Steam");
        smartTags=SmartFixture(0x07564429);
        order.history[local.id]=new Luz.History159{wins=3,total=3,seconds=10};
        order.Push(other.id);
        Require(Collection(SmartTitles[0]).Single()==local&&Collection(SmartTitles[1]).Length==2,"exact mode, no title inference");
        Require(Collection(SmartTitles[2]).Single()==remote&&!Collection(SmartTitles[3]).Any(),"unplayed only, no trophy inference");
        Tools("collections");MoveTool(tools.Count-1);Input(Keys.Enter);
        Require(menu=="smart"&&tools.Count==4&&smartReady[1]==1,"smart collection overview");
        Input(Keys.Down);Capture(view,"smart",1280,720);
        Require(smartSlot==1&&align.ScrollableHeight==0&&smartPreview.DesiredSize.Height<=align.ActualHeight+1,"smart preview fits");
        Input(Keys.Up);Input(Keys.Enter);
        Require(grid.Active&&grid.Current==local,"smart grid");
        // Fixture only. Exercise the full portrait footprint, without
        // depending on covers installed in a particular player's library.
        var portrait=new DrawingGroup();
        using(var pen=portrait.Open()){
            pen.DrawRectangle(new LinearGradientBrush(Ink("#295474").Color,Ink("#111229").Color,75),null,new System.Windows.Rect(0,0,101,132));
            pen.DrawEllipse(new LinearGradientBrush(Ink("#7AFCE8").Color,Ink("#1B396A").Color,60),null,new System.Windows.Point(50,63),33,33);
            pen.PushTransform(new RotateTransform(-23,50,63));
            pen.DrawEllipse(null,new Pen(Ink("#CBF6FB"),2),new System.Windows.Point(50,63),47,9);pen.Pop();
        }
        covers[local.id]=new DrawingImage(portrait);
        Input(Keys.Home);MoveTool(tools.FindIndex(b=>((TextBlock)b.Content).Text=="Estado y multijugador"));Input(Keys.Enter);
        Require(menu=="smartgame"&&tools.Count==7,"mode and completion controls");
        CheckSeats175(view);
        Input(Keys.Down);Input(Keys.Down);Input(Keys.Enter);Capture(view,"smart-profile",1280,720);
        Require(Collection(SmartTitles[3]).Single()==local&&focus==2&&align.ScrollableHeight==0,"finish a game");
        Input(Keys.Escape);Input(Keys.Escape);Input(Keys.Escape);
        Require(toolOpen&&menu=="smart"&&focus==0,"return to exact collection");
        Input(Keys.Escape);Require(menu=="collections"&&focus==tools.Count-1,"back to collection link");Input(Keys.Escape);
        SwitchPlayer(1);Require(!Collection(SmartTitles[3]).Any()&&Collection(SmartTitles[2]).Length==3,"guest isolated");
        Require(MarkSmart(local,true,(int)SmartMode.Solo)&&!Collection(SmartTitles[0]).Any(),"solo override");
        Require(MarkSmart(local,true,0)&&Collection(SmartTitles[0]).Single()==local,"restore local tag");
        Require(MarkSmart(remote,true,(int)SmartMode.Couch)&&Collection(SmartTitles[0]).Length==2,"manual tags");
        Require(!MarkSmart(remote,true,99)&&Collection(SmartTitles[0]).Length==2,"reject invalid mark");
        SwitchPlayer(0);Require(Collection(SmartTitles[3]).Single()==local&&Collection(SmartTitles[0]).Length==1,"restore original player");
        Require(MarkSmart(local,false,0)&&!Collection(SmartTitles[3]).Any(),"restore automatic progress");
        readOnly=true;Require(!MarkSmart(remote,false,2),"respect read-only profile");
    }
}
