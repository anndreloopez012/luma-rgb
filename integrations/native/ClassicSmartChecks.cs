using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Controls;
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
    static void CheckSmart(){
        foreach(uint version in new uint[]{0x07564427,0x07564428,0x07564429}){
            var tags=SmartFixture(version);
            Require(tags.Count==2&&tags["steam_1"]==3&&tags["steam_2"]==2,"co-op vs online, duplicate ignored");
        }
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
        Input(Keys.Home);MoveTool(tools.FindIndex(b=>((TextBlock)b.Content).Text=="Estado y multijugador"));Input(Keys.Enter);
        Require(menu=="smartgame"&&tools.Count==7,"mode and completion controls");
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
