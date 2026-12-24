using System;
using System.Linq;
using System.Collections.Generic;
using Playnite.SDK.Models;
public static class Fixtures {
 static void Check(bool ok,string why) { if(!ok)throw new Exception(why); }
 public static int Main() {
   var plugin=Guid.NewGuid();
   var p1=new Platform("PC (Windows)");
   var p2=new Platform("Nintendo Switch");
   var p3=new Platform("PlayStation 2");
   var platforms=new[]{p1,p2,p3};
   var stores=new Dictionary<Guid,string>{{plugin,"GOG"},{Guid.NewGuid(),"Empty store"}};
   var game=new Game("a"){PluginId=plugin,IsInstalled=true,PlatformIds=new List<Guid>{p1.Id}};
   var rom=new Game("b"){PlatformIds=new List<Guid>{p2.Id}};
   var hidden=new Game("c"){Hidden=true,PlatformIds=new List<Guid>{p3.Id}};
   var collection=new List<Game>{game,rom,hidden};
   var current=new List<FilterPreset>{new FilterPreset{Name="Favorites",Settings=new FilterPresetSettings{Favorite=true}}};
   var added=LumaCollections.Plan(collection,platforms,stores,current);
   Console.WriteLine(string.Join(", ",added.Select(p=>p.Name)));
   Check(added.Count==5,"unused platforms or sources were added");
   Check(added.All(p=>p.ShowInFullscreeQuickSelection),"not in controller menu");
   Check(added.First(p=>p.Name=="GOG").Settings.Library.Ids.Single()==plugin,"source");
   Check(added.First(p=>p.Name=="PC").Settings.Platform.Ids.Single()==p1.Id,"platform");
   Check(added.First(p=>p.Name=="Nintendo Switch").Settings.Platform.Ids.Single()==p2.Id,"emulation");
   var recent=added.Single(p=>p.Name=="Recientes");
   Check(!recent.Settings.IsInstalled&&recent.Settings.LastActivity.Values.Contains((int)PastTimeSegment.Today)&&
      !recent.Settings.LastActivity.Values.Contains((int)PastTimeSegment.Never)&&recent.SortingOrder==SortOrder.LastActivity&&
      recent.SortingOrderDirection==SortOrderDirection.Descending,"recent and installed are separate");
   var local=added.Single(p=>p.Name=="Instalados");
   Check(local.Settings.IsInstalled&&local.Settings.Platform==null&&local.Settings.Library==null&&
      local.SortingOrder==SortOrder.Name&&local.SortingOrderDirection==SortOrderDirection.Ascending,"installed A-Z across stores and platforms");
   current.AddRange(added);
   Check(!LumaCollections.Plan(collection,platforms,stores,current).Any(),"duplicates");
   current.Last().Name="Custom";
   Check(!LumaCollections.Plan(collection,platforms,stores,current).Any(),"overwritten custom label");
   hidden.Hidden=false;
   Check(LumaCollections.Plan(collection,platforms,stores,current).Single().Settings.Platform.Ids.Single()==p3.Id,"new platform");
   Console.WriteLine("OK Luma Deck 9 SDK checks");

   Check(!LumaCollections.CanTarget(IntPtr.Zero,IntPtr.Zero,IntPtr.Zero),"ignore missing window");
   Check(!LumaCollections.CanTarget(new IntPtr(1),new IntPtr(2),new IntPtr(1)),"avoid wrong foreground");
   Check(LumaCollections.CanTarget(new IntPtr(1),new IntPtr(1),new IntPtr(1)),"verified voice");
   Check(LumaCollections.VoiceShortcut("Abrir Discord")==null&&LumaCollections.VoiceShortcut("otro")==null,"voice allowlist");
   Console.WriteLine("OK Luma Deck 4 voice checks");
   var xboxOne=new Platform("Microsoft Xbox One");
   var xboxSeries=new Platform("Microsoft Xbox Series");
   var platforms2=new[]{p1,p2,p3,xboxOne,xboxSeries};
   var stores2=new Dictionary<Guid,string>{
       {new Guid("cb91dfc9-b977-43bf-8e70-55f46e410fab"),"Steam"},
       {new Guid("00000002-dbd1-46c6-b5d0-b1ba559d10e4"),"Epic"},
       {new Guid("aebe8b7c-6dc3-4a66-af31-e7375c6b5e9e"),"GOG"},
       {new Guid("7e4fbb5e-2ae3-48d4-8ba0-6b30e7a4e287"),"Xbox"}
   };
   var games2=stores2.Keys.Select(k=>new Game(k.ToString()){PluginId=k,PlatformIds=platforms2.Select(q=>q.Id).ToList()}).ToList();
   var extra=new FilterPreset{Name="Xbox favorites",Settings=new FilterPresetSettings{Platform=new IdItemFilterItemProperties(xboxOne.Id)}};
   var oldReady=new FilterPreset{Id=new Guid("6198935d-bfb2-410e-3bcb-63a7a55d9255"),Name="Instalados",Settings=new FilterPresetSettings{IsInstalled=true}};
   oldReady.ShowInFullscreeQuickSelection=false;
   var all=new FilterPreset{Name="All",Settings=new FilterPresetSettings(),GroupingOrder=GroupableField.None,SortingOrder=SortOrder.Name,SortingOrderDirection=SortOrderDirection.Ascending};
   var most=new FilterPreset{Name="Most Played",Settings=new FilterPresetSettings(),GroupingOrder=GroupableField.None,SortingOrder=SortOrder.Playtime,SortingOrderDirection=SortOrderDirection.Descending};
   var user=new List<FilterPreset>{new FilterPreset{Name="Favorites"},most,all,new FilterPreset{Name="Recently Played"},extra,oldReady};
   var auto=LumaCollections.Plan(games2,platforms2,stores2,user);
   var oldPlatforms=new List<FilterPreset>();
   foreach(var f in auto.Where(v=>v.Settings.Platform!=null && v.Name.Contains("Xbox"))){f.ShowInFullscreeQuickSelection=true;oldPlatforms.Add(f);}
   Check(oldPlatforms.Count==2,"migrating both Xbox families");
   user.AddRange(auto);
   var edits=new List<FilterPreset>();
   var order=LumaCollections.Arrange(user.OrderBy(p=>p.Name).ToList(),platforms2,edits);
   var sorted=order.Select(id=>user.Single(u=>u.Id==id)).ToList();
   var visible=sorted.Where(p=>p.ShowInFullscreeQuickSelection).ToList();
   Console.WriteLine(string.Join(" > ",visible.Select(p=>p.Name)));
   Check(visible.Select(p=>p.Name).SequenceEqual(new[]{"Instalados","Recently Played","Favorites","Steam","Epic","GOG","Xbox Game Pass","PC","Nintendo Switch","PlayStation 2","Xbox favorites"}),"native order");
   Check(edits.Count==6&&oldPlatforms.All(q=>!q.ShowInFullscreeQuickSelection),"old tabs hidden");
   foreach(var inactive in new[]{all,most}){
       Check(sorted.Contains(inactive)&&!inactive.ShowInFullscreeQuickSelection,"catalog item preserved");
       Check(LumaCollections.RailReplacement(inactive.Id,sorted,visible,edits,true)==visible[1].Id,"active hidden preset to recent");
       Check(LumaCollections.RailReplacement(inactive.Id,sorted,visible,new List<FilterPreset>(),true)==visible[1].Id,"desktop migration");
       Check(LumaCollections.RailReplacement(inactive.Id,sorted,visible,new List<FilterPreset>(),false)==Guid.Empty,"preserve manual selection");
   }
   Check(oldReady.ShowInFullscreeQuickSelection&&visible[0]==oldReady&&edits.Contains(oldReady),"reactivate previous hidden preset without adding another");
   var native=new FilterPreset{Name="Installed",Settings=new FilterPresetSettings{IsInstalled=true},SortingOrder=SortOrder.Name,SortingOrderDirection=SortOrderDirection.Ascending};
   var manual=new FilterPreset{Name="Instalados",Settings=new FilterPresetSettings{IsInstalled=true,Favorite=true}};
   var recheck=new List<FilterPreset>{native,manual};
   Check(!LumaCollections.Plan(collection,platforms,stores,recheck).Any(x=>x.Id==local.Id),"reuse equivalent native preset");
   recheck.Add(oldReady);LumaCollections.Arrange(recheck,platforms,new List<FilterPreset>());
   Check(manual.ShowInFullscreeQuickSelection&&manual.Settings.Favorite&&!native.ShowInFullscreeQuickSelection&&oldReady.ShowInFullscreeQuickSelection,"only hide duplicate stock filters");
   Check(LumaCollections.RailReplacement(extra.Id,sorted,visible,edits,true)==Guid.Empty,"non-target unchanged");
   Check(extra.ShowInFullscreeQuickSelection&&extra.Name=="Xbox favorites","user preset untouched");
   Check(visible.Single(p=>p.Name=="Xbox Game Pass").Settings.Library.Ids.Single()==stores2.Keys.Single(k=>stores2[k]=="Xbox"),"Xbox plugin filter");
   edits.Clear();
   Check(LumaCollections.Arrange(sorted,platforms2,edits).SequenceEqual(order)&&edits.Count==0,"sync order idempotent");
   Check(!LumaCollections.Plan(games2,platforms2,stores2,sorted).Any(),"no duplicate Xbox tab");
   all.Name="Todos";most.Name="Más jugados";
   all.ShowInFullscreeQuickSelection=most.ShowInFullscreeQuickSelection=true;
   LumaCollections.Arrange(sorted,platforms2,edits);
   Check(!all.ShowInFullscreeQuickSelection&&!most.ShowInFullscreeQuickSelection,"Spanish presets");
   all.Settings.Favorite=true;all.ShowInFullscreeQuickSelection=true;
   LumaCollections.Arrange(sorted,platforms2,new List<FilterPreset>());
   Check(all.ShowInFullscreeQuickSelection,"same name with user criteria preserved");
   Console.WriteLine("OK Luma Deck compact rail, migration, fallback and custom filters");
   return 0;
 }
}
