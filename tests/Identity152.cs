using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;

partial class Luz {
    internal static void TestIdentity152(Action<bool,string> check){
        string steam="steam://rungameid/128",epic="com.epicgames.launcher://apps/ns%3Acatalog%3ADemo?action=launch&silent=true";
        string sg="pn"+new string('a',32),eg="pn"+new string('b',32);
        string s=StoreKey152("Steam","128"),e=StoreKey152("Epic","Demo"),old=HubIdentity.Hash(epic).Substring(0,16);
        check(s==HubIdentity.Hash(steam).Substring(0,16)&&e!=old&&e!=StoreKey152("Epic","Demo2"),"Keys per store and edition");
        check(StoreKey152("Steam","0128")==null&&StoreKey152("Epic","//other")==null&&StoreKey152("Other","128")==null,"Ignore malformed store IDs");
        var deck=new HubServer.Layout{
            revision=55,favorites=new List<string>{eg,sg,"local",s,old},panels=new List<HubServer.Pad>{HubServer.DefaultPad("home")}
        };
        var k=deck.panels[0].keys[0];k.id="app"+sg;k.hold="app"+eg;k.alternate="app"+old;k.steps=new[]{"wait250","app"+eg,"lights"};
        string path=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")+".test152");
        var before=sharedShelf152;
        try{
            foreach(bool installed in new[]{false,true,false,true}){
                var cat=new ConsoleLibrary80.Catalog();
                cat.items[sg]=new ConsoleLibrary80.Entry{id=Guid.Parse(sg.Substring(2)).ToString(),source="Steam",name="Original",storeId="128",installed=installed};
                cat.items[eg]=new ConsoleLibrary80.Entry{id=Guid.Parse(eg.Substring(2)).ToString(),source="Epic",name="Demo",storeId="Demo",installed=installed,cover="demo.png"};
                var apps=new List<Shortcut>();
                if(installed){
                    AddTo102(apps,"Original","Steam",steam);
                    apps.Add(new Shortcut{source="Epic",id=e,name="Traducido",target=epic,legacy152=old});
                    apps.Add(new Shortcut{source="Epic",id=StoreKey152("Epic","Demo2"),name="Demo"});
                }
                var shelf=MergeCatalog152(apps,cat);LegacyEpic152.Bind(shelf,path);sharedShelf152=shelf;
                check(shelf.items.Count==(installed?3:2)&&shelf.byId[s]==shelf.byId[sg]&&shelf.byId[e]==shelf.byId[eg]&&
                    shelf.byId[s].installed==installed&&shelf.byId[e].installed==installed,"Stable catalogue through installation cycle");
                check(!shelf.json.Contains("com.epicgames")&&!shelf.json.Contains("steam://")&&shelf.pictures.ContainsKey(eg),"Opaque IDs with cover alias");
                if(File.Exists(path))check(shelf.byId[old]==shelf.byId[e]&&shelf.pictures.ContainsKey(old),"Remember Epic target after removal");
                NormalizeLayout152(deck);
                check(k.id=="app"+s&&k.hold=="app"+e&&k.steps.SequenceEqual(new[]{"wait250","app"+e,"lights"})&&
                    deck.revision==55&&deck.favorites[0]==e&&deck.favorites[1]==s&&deck.favorites[2]=="local"&&HubServer.Valid(deck),"Preserve favorite order and action chains");
                if(installed)check(deck.favorites.Count==3&&k.alternate=="app"+e,"Collapse aliases without losing commands");
                check(DefaultCommand152("console","tools")=="tools"&&DefaultCommand152("xbox","clip")=="clip"&&DefaultCommand152("steam","games")=="games","No absent client in defaults");
            }
            check(File.Exists(path),"Record known Epic alias for current Windows user");
        }finally{sharedShelf152=before;if(File.Exists(path))File.Delete(path);}
    }
}
