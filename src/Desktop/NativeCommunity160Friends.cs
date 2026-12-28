using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

internal static partial class NativeLibrary159 {
    internal static string SocialSteam160(string url){
        string steam=Convert.ToString(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamPath","")).Replace('/','\\');
        return Store("steam","steam.exe",url,steam);
    }
    internal static string DesktopSocial160(bool epic){
        if(epic)return Store("com.epicgames.launcher","EpicGamesLauncher.exe","");
        uint len=32768;
        var value=new StringBuilder((int)len);
        if(AssocQueryStringW(0x1000,2,"goggalaxy","open",value,ref len)!=0)return "Revisa la instalación de GOG GALAXY.";
        return OpenSocialClient160(value.ToString(),false);
    }
    internal static bool ValidDiscord160(string path){
        return LocalFile(path,4L<<30)&&String.Equals(Path.GetFileName(path),"Discord.exe",insensitive)&&
            SignedBy(path,@"\ADiscord Inc\.?\z");
    }
    internal static string OpenSocialClient160(string path,bool discord){
        if(!Pe(path))return "No se encontró el cliente.";
        using(var guard=File.OpenRead(path)){
            bool valid=discord?ValidDiscord160(path):
                String.Equals(Path.GetFileName(path),"GalaxyClient.exe",insensitive)&&SignedBy(path,@"\AGOG\s+sp\.?\s+z\s+o\.o\.?\z");
            if(!valid)return "No se pudo verificar la firma del cliente.";
            return Start(path,"");
        }
    }
}
internal static partial class NativeCommunity160 {
    const ulong SteamBase=76561197960265728UL;
    internal sealed class Friend {
        internal string id,name="",avatar="",state="";
        internal bool online,ingame;
    }
    internal static string FriendId(string text,uint account){
        ulong id;
        if(!UInt64.TryParse(text,NumberStyles.None,CultureInfo.InvariantCulture,out id)||id==0||id.ToString(CultureInfo.InvariantCulture)!=text)return "";
        if(id<=UInt32.MaxValue)id+=SteamBase;
        if(id<=SteamBase||id>SteamBase+UInt32.MaxValue||SteamBase+account==id)return "";
        return id.ToString(CultureInfo.InvariantCulture);
    }
    // Stream only the Friends section of the active Steam user's VDF. A cache
    // entry is not evidence of a current friendship or an online presence.
    internal static Friend[] ReadFriends(IEnumerable<string> lines,uint user){
        var result=new Dictionary<string,Friend>();
        bool read=false;int level=0,limit=0;
        Friend active=null;
        var field=new Regex("^\"(name|avatar)\"\\s+\"(.*)\"$",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(40));
        foreach(string line in lines){
            if((limit+=line.Length)>4194304)break;
            if(line.Length>4096)continue;
            string s=line.Trim();
            if(!read){read=s.Equals("\"friends\"",StringComparison.OrdinalIgnoreCase);continue;}
            if(s=="{"){level++;continue;}
            if(s=="}"){
                if(level==2&&active!=null){
                    if(active.name!="")result[active.id]=active;
                    active=null;
                }
                if(--level<=0||result.Count>=500)break;
                continue;
            }
            if(level==1){
                var id=FriendId(s.Trim('"'),user);
                active=id==""?null:new Friend{id=id};
            }else if(level==2&&active!=null){
                var m=field.Match(s);
                if(!m.Success)continue;
                var raw=m.Groups[2].Value;
                if(m.Groups[1].Value.Equals("name",StringComparison.OrdinalIgnoreCase))active.name=Plain(raw.Replace("\\\"","\""),62);
                else if(Regex.IsMatch(raw,@"\A[a-fA-F0-9]{40}\z"))active.avatar=raw.ToLowerInvariant();
            }
        }
        return result.Values.ToArray();
    }
    static Friend[] Contacts(string folder,uint user){
        if(folder==""||user==0)return new Friend[0];
        try{
            var vdf=Path.Combine(folder,"userdata",user.ToString(CultureInfo.InvariantCulture),"config","localconfig.vdf");
            if(!NativeLibrary159.LocalFile(vdf,4194304))return new Friend[0];
            using(var file=new FileStream(vdf,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))
            using(var input=new StreamReader(file,Encoding.UTF8))return ReadFriends(Lines(input),user);
        }catch{return new Friend[0];}
    }
    static IEnumerable<string> Lines(StreamReader r){string s;while((s=r.ReadLine())!=null)yield return s;}
    static string Avatar(string root,string avatar){
        if(!Regex.IsMatch(avatar??"",@"\A[a-f0-9]{40}\z"))return "";
        foreach(string suffix in new[]{"_full","_medium",""}){
            string img=Path.Combine(root,@"appcache\avatarcache",avatar.Substring(0,2),avatar+suffix+".jpg");
            if(NativeLibrary159.LocalFile(img,1048576))return NativeLibrary159.NativeArt(img);
        }
        return "";
    }
    static string OpenSteam(string url){
        if(!Regex.IsMatch(url??"",@"\Asteam://(?:open/friends|friends/message/76561[0-9]{12}|openurl/https://steamcommunity\.com/my/stats/[1-9][0-9]{0,9}/achievements/)\z"))
            return "No se reconoce este acceso de Steam.";
        return NativeLibrary159.SocialSteam160(url);
    }
    static Item EpicChoice(){return Choice("Epic Games","Abre el cliente para consultar tu cuenta y las invitaciones.","epic",()=>NativeLibrary159.DesktopSocial160(true));}
    static Item GalaxyChoice(){return Choice("GOG GALAXY","Abre el cliente para ver tu biblioteca y tus contactos.","gog",()=>NativeLibrary159.DesktopSocial160(false));}
    static Item XboxChoice(){
        return Choice("Xbox Social","Abre Game Bar para gestionar tu grupo e invitaciones.","xbox",()=>{
            using(var p=Process.Start(new ProcessStartInfo("ms-gamebar:"){UseShellExecute=true}))return "";
        });
    }
    static readonly object friendsLock=new object();
    static uint friendOwner;
    static long snapshot186;
    internal static string SocialKey186(uint user,string address){
        return NativeLibrary159.NativeHash("Steam chat/"+user.ToString(CultureInfo.InvariantCulture)+"/"+address);
    }
    internal static void ResetSocial186(){
        lock(friendsLock){
            snapshot186++;states=new Friend[0];friendOwner=0;stateTime=DateTime.MinValue;
        }
    }
    static DateTime stateTime;
    static Friend[] states=new Friend[0];
    internal static bool ParseStates(Friend[] friends,string html){
        if(html==null||html.Length>2097152)return false;
        // No scripts or links are followed. Only enrich contacts already known
        // locally and require a matching Steam ID on the same friend block.
        var timeout=TimeSpan.FromMilliseconds(180);
        var flags=RegexOptions.CultureInvariant|RegexOptions.IgnoreCase;
        var head=new Regex(@"<div\b[^>]{0,2200}\bdata-steamid\s*=\s*""([0-9]{17})""[^>]{0,2200}>",flags,timeout);
        var marker=new Regex(@"\bclass\s*=\s*""([^""]{0,480})""",flags,timeout);
        var game=new Regex(@"<(span|a)\b[^>]{0,600}\bclass\s*=\s*""[^""]{0,180}\bfriend_game_link\b[^""]{0,180}""[^>]{0,600}>\s*(?:<(?:a|span)\b[^>]{0,500}>\s*)?([^<>]{1,180})\s*</(?:a|span)>",flags,timeout);
        var map=friends.ToDictionary(x=>x.id);
        var known=new HashSet<string>();
        var invalid=new HashSet<string>();
        foreach(var f in friends){f.state="";f.online=f.ingame=false;}
        foreach(Match row in head.Matches(html)){
            Friend friend;
            if(!map.TryGetValue(row.Groups[1].Value,out friend))continue;
            var tags=marker.Match(row.Value).Groups[1].Value.ToLowerInvariant().Split(new[]{' ','\t','\r','\n'},StringSplitOptions.RemoveEmptyEntries);
            if(!tags.Contains("friend_block_v2")&&!tags.Contains("friend_block"))continue;
            int start=row.Index+row.Length;
            string body=html.Substring(start,Math.Min(2400,html.Length-start));
            var next=head.Match(body);
            if(next.Success)body=body.Substring(0,next.Index);
            bool ingame=tags.Contains("in-game")||tags.Contains("in_game")||tags.Contains("ingame");
            bool online=ingame||tags.Contains("online");
            bool offline=tags.Contains("offline");
            if((offline&&online)||invalid.Contains(friend.id)){
                friend.state="";friend.online=friend.ingame=false;
                invalid.Add(friend.id);continue;
            }
            if(!online&&!offline)continue;
            string status=online?"En línea":"Sin conexión";
            if(ingame){
                var label=Plain(WebUtility.HtmlDecode(game.Match(body).Groups[2].Value),80);
                status=label==""?"En partida":"Jugando a "+label;
            }
            // Duplicated rows sometimes belong to different update cycles.
            // Conflicting states are unknown, never an offline/online edge.
            if(!known.Add(friend.id)&&friend.state!=status){
                friend.state="";friend.online=friend.ingame=false;
                invalid.Add(friend.id);continue;
            }
            friend.online=online;friend.ingame=ingame;friend.state=status;
        }
        return known.Any(id=>!invalid.Contains(id));
    }
    internal static string MissingPresence177(string html){
        if(String.IsNullOrWhiteSpace(html))return "Steam no respondió con una lista de amigos. Inténtalo más tarde.";
        if(html.IndexOf("profile_private_info",StringComparison.OrdinalIgnoreCase)>=0||
           html.IndexOf("This profile is private",StringComparison.OrdinalIgnoreCase)>=0||
           html.IndexOf("friends list is private",StringComparison.OrdinalIgnoreCase)>=0)
            return "Steam mantiene privada la lista. Puedes ver tus contactos locales o abrir Amigos en Steam.";
        if(html.IndexOf("friend_block",StringComparison.OrdinalIgnoreCase)>=0)
            return "Steam no mostró estados que coincidan con tus contactos locales.";
        return "Steam no publicó la actividad. Abre Amigos en Steam para consultarla.";
    }
    static string Refresh(uint user){
        uint active;
        var dir=SteamFolder(out active);
        if(user==0||user!=active)return "Actualiza la sesión de Steam.";
        long ticket;
        lock(friendsLock){
            if(friendOwner==user&&DateTime.UtcNow>=stateTime&&DateTime.UtcNow-stateTime<TimeSpan.FromSeconds(30))return "Ya se consultó el estado hace unos segundos.";
            ticket=++snapshot186;states=new Friend[0];friendOwner=user;stateTime=DateTime.UtcNow;
        }
        try{
            var entries=Contacts(dir,user);
            var url=new Uri("https://steamcommunity.com/profiles/"+(SteamBase+user).ToString(CultureInfo.InvariantCulture)+"/friends/?l=english");
            var bytes=PublicGet(url,false,2097152);
            string page=bytes==null?null:Encoding.UTF8.GetString(bytes);
            if(!ParseStates(entries,page))return MissingPresence177(page);
            if(SteamFolder(out active)!=dir||active!=user)return "Cambió la cuenta de Steam. Actualiza Amigos.";
            lock(friendsLock){
                if(ticket!=snapshot186||friendOwner!=user)return "Actualiza la sesión de Steam.";
                states=entries;
            }
            return "";
        }catch(WebException ex){
            var response=ex.Response as HttpWebResponse;
            if(response!=null){
                int status=(int)response.StatusCode;
                response.Close();
                if(status>=500)return "El servicio de Steam no está disponible. Se muestran los contactos locales.";
                if(status==429)return "Steam solicita una pausa. Inténtalo más tarde.";
                if(status==401||status==403)return "Steam requiere acceso desde su cliente para consultar esta lista.";
            }
            if(ex.Status==WebExceptionStatus.TrustFailure||ex.Status==WebExceptionStatus.SecureChannelFailure)
                return "No se pudo verificar la conexión segura con Steam. Se muestran los contactos locales.";
            if(ex.Status==WebExceptionStatus.Timeout)return "Steam tardó demasiado en responder. Se muestran los contactos locales.";
            return "Sin conexión con Steam. Se muestran los contactos locales.";
        }catch{return MissingPresence177(null);}
    }
    internal static Result Social(){
        var list=new List<Item>();
        list.Add(Choice("Invitar o unirse en Steam","Abre Amigos. Elige un contacto y confirma allí tu invitación.","steam.friends",()=>OpenSteam("steam://open/friends")));
        list.Add(DiscordChoice());list.Add(PresenceChoice());
        uint user;
        string root=SteamFolder(out user);
        var contacts=Contacts(root,user);
        DateTime expires=DateTime.MinValue;
        if(contacts.Length>0){
            lock(friendsLock)if(user==friendOwner&&DateTime.UtcNow>=stateTime&&DateTime.UtcNow-stateTime<TimeSpan.FromMinutes(2)&&states.Length>0){
                foreach(var current in contacts){
                    var snapshot=states.FirstOrDefault(s=>s.id==current.id);
                    if(snapshot==null)continue;
                    current.online=snapshot.online;current.ingame=snapshot.ingame;current.state=snapshot.state;
                }
                expires=stateTime.AddMinutes(2);
            }
            list.Add(Choice("Consultar estados públicos","Una consulta a Steam con tu ID de perfil. Sin iniciar sesión.","update.steam",()=>Refresh(user)));
        }
        list.Add(XboxChoice());list.Add(EpicChoice());list.Add(GalaxyChoice());
        foreach(var f in contacts.OrderByDescending(c=>c.ingame).ThenByDescending(c=>c.online).ThenBy(c=>c.name)){
            string address=f.id;
            var item=Choice(f.name,"Steam   ·   "+(f.state==""?"Contacto local":f.state)+"   ·   Abrir chat","steam.chat",()=>{
                uint active;
                var dir=SteamFolder(out active);
                if(active!=user||!Contacts(dir,active).Any(c=>c.id==address))return "Actualiza los contactos de Steam.";
                return OpenSteam("steam://friends/message/"+address);
            });
            // Local selection key only. Contact names need not be unique, and
            // status changes reorder the list while a player navigates.
            item.id=SocialKey186(user,address);
            item.image=Avatar(root,f.avatar);
            item.online=f.online;item.ingame=f.ingame;
            list.Add(item);
        }
        string summary=contacts.Length==0?"Invitaciones y grupos en cada cliente":contacts.Length+" contactos locales de Steam";
        uint currentUser;
        if(SteamFolder(out currentUser)!=root||user!=currentUser)return new Result{summary="Cambió la sesión de Steam. Actualiza Amigos."};
        if(expires!=DateTime.MinValue){
            int matched=contacts.Count(c=>c.state!="");
            summary=contacts.Count(c=>c.online)+" en línea   ·   "+contacts.Count(c=>c.ingame)+" en partida";
            if(matched!=contacts.Length)summary+="   ·   "+(contacts.Length-matched)+" sin verificar";
        }
        return new Result{summary=summary,items=list.ToArray(),socialOwner=user,validUntil=expires};
    }
}
