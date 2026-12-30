using System;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Item=NativeCommunity160.Item;
using Result=NativeCommunity160.Result;
using Friend=NativeCommunity160.Friend;

internal static partial class NativeCommunity160 {
    // Resolve the opaque local key a second time when the player confirms.
    // Neither a display name, a cached URL nor a row position is a destination.
    internal static string ResolveContact188(uint owner,string key,Friend[] contacts){
        if(owner==0||String.IsNullOrEmpty(key)||contacts==null)return "";
        string address="";
        foreach(var contact in contacts){
            if(contact==null||String.IsNullOrEmpty(contact.id)||FriendId(contact.id,owner)!=contact.id||
                SocialKey186(owner,contact.id)!=key)continue;
            if(address!="")return "";
            address=contact.id;
        }
        return address;
    }
    internal static Item ContactTarget188(uint owner,string key,bool profile){
        return Choice(profile?"Ver perfil público":"Jugar juntos",profile?
            "Abre el perfil de Steam en tu navegador.":
            "En Amigos de Steam, selecciona Invitar o Unirse si la partida lo permite.",
            profile?"steam.profile":"steam.party",()=>{
                uint active;
                var root=SteamFolder(out active);
                if(owner==0||owner!=active)return "Cambió la cuenta de Steam.";
                string address=ResolveContact188(owner,key,Contacts(root,active));
                if(address==""||SteamFolder(out active)!=root||active!=owner)
                    return "Actualiza tus contactos de Steam.";
                if(!profile)return OpenSteam("steam://open/friends");
                using(var browser=Process.Start(new ProcessStartInfo("https://steamcommunity.com/profiles/"+address+"/"){
                    UseShellExecute=true
                }))return "";
            });
    }
}

internal sealed partial class ClassicDetails {
    bool InContact188{get{return current!=null&&current.page=="friends"&&current.friend188!="";}}
    static Result GuestSocial188(){return new Result{summary="Vuelve al jugador principal para consultar sus contactos."};}
    Item SelectedContact188(){
        if(!storeProgress177||!InContact188||social==null||current.owner188==0||social.socialOwner!=current.owner188)return null;
        return social.items.FirstOrDefault(i=>i.action=="steam.chat"&&i.perform!=null&&i.id==current.friend188);
    }
    void RestoreContact188(Place place){
        if(place!=current||place.returnKey188=="")return;
        string key=place.returnKey188;place.returnKey188="";
        listFor=null;Commands();
        int i=rows.FindIndex(r=>r.item!=null&&r.item.action=="steam.chat"&&r.item.id==key);
        current.at=i<0?0:i;
        if(i<0)notice="El contacto ya no aparece con este filtro.";
        Draw(false);
    }
    void ShowContact188(Item item){
        if(invoking||!storeProgress177||social==null||!social.items.Contains(item)||item.action!="steam.chat")return;
        if(social.socialOwner==0||String.IsNullOrEmpty(item.id)){notice="Actualiza tus contactos de Steam.";Draw(false);return;}
        current.returnKey188=item.id;
        trail.Push(current);listFor=null;
        Show(new Place{page="friends",friend188=item.id,owner188=social.socialOwner});
    }
    void OpenGroups188(){
        if(invoking||!storeProgress177||current.filter==3)return;
        if(!InContact188&&current.at<rows.Count&&rows[current.at].item!=null&&rows[current.at].item.action=="steam.chat")
            current.returnKey188=rows[current.at].item.id;
        trail.Push(current);listFor=null;
        Show(new Place{page="friends",filter=3});
    }
    string SocialSubtitle188(){
        if(!storeProgress177)return GuestSocial188().summary;
        if(social==null)return "Leyendo contactos…";
        if(current.voice188!=0)return "El atajo alterna el estado de Discord. Si lo personalizaste, puede tener otro efecto.";
        if(InContact188)return SelectedContact188()==null?"Este contacto ya no está disponible.":"Tú eliges cuándo abrir Steam. Las invitaciones se confirman allí.";
        if(current.filter==0)return social.summary;
        if(current.filter==3)return "Invitaciones, voz y avisos de la sesión";
        if(current.filter==4)return "Actividad de esta sesión   ·   A para abrir el chat";
        return current.filter==1?"En partida":"Conectados";
    }
    static string FriendNote188(Item item){
        const string suffix="   ·   Abrir chat";
        var value=item.detail??"";
        return value.EndsWith(suffix,StringComparison.Ordinal)?value.Substring(0,value.Length-suffix.Length):value;
    }
    // Separate daily contacts from provider and settings shortcuts. Even a
    // large contact list has a single-button route to the invitation panel.
    bool SocialRows188(Result result){
        if(!storeProgress177){
            RowFor(0xe72b,"Volver","La actividad de otros jugadores es privada.",Back);
            return true;
        }
        if(current.voice188!=0){
            bool mic=current.voice188==1;
            RowFor(0xe72b,"Cancelar","Volver sin tocar la llamada.",Back);
            if(result.items.Any(i=>i.action=="discord"&&i.perform!=null))
                RowFor(mic?0xe720:0xe7f5,mic?"Alternar micrófono":"Alternar audio de voz",
                    mic?"Ctrl + Mayús + M puede activar tu micrófono.":"Ctrl + Mayús + D puede activar tu audio y tu micrófono.",VoiceSend188);
            return true;
        }
        if(InContact188){
            Item contact=SelectedContact188();
            if(contact!=null){
                RowFor(0xe8bd,"Abrir chat","Abre la conversación en Steam.",()=>Run(contact));
                foreach(bool profile in new[]{false,true}){
                    Item command=NativeCommunity160.ContactTarget188(current.owner188,current.friend188,profile);
                    RowFor(profile?0xe77b:0xe7fc,command.title,command.detail,()=>Run(command));
                }
                Item update=result.items.FirstOrDefault(i=>i.action=="update.steam"&&i.perform!=null);
                if(update!=null)RowFor(0xe72c,update.title,update.detail,()=>Run(update));
            }
            RowFor(0xe72b,"Volver a Amigos","Regresa al listado de contactos.",Back);
            return true;
        }
        if(current.filter>2)return false;
        var contacts=result.items.Where(i=>i.action=="steam.chat"&&i.perform!=null).ToArray();
        if(current.filter==0&&contacts.Length==0)return false;
        foreach(var candidate in contacts){
            Item contact=candidate;
            if(current.filter==1&&!contact.ingame||current.filter==2&&!contact.online)continue;
            RowFor(contact.ingame?0xe7fc:0xe77b,contact.title,FriendNote188(contact),()=>ShowContact188(contact),contact);
        }
        if(current.filter==0)
            RowFor(0xe716,"Invitaciones y grupos","Steam, Discord, Xbox, Epic Games y GOG.",OpenGroups188);
        if((rows.Count==0||current.filter==0)&&result.validUntil==DateTime.MinValue){
            var update=result.items.FirstOrDefault(i=>i.action=="update.steam"&&i.perform!=null);
            if(update!=null)RowFor(0xe72c,update.title,update.detail,()=>Run(update));
        }
        return true;
    }
    void ContactHero188(Grid inner,Item selected){
        bool contact=storeProgress177&&selected!=null&&selected.action=="steam.chat";
        string action=selected==null?"":selected.action;
        bool voice=current.voice188!=0||action=="discord"||action=="update.discord";
        bool provider=!contact&&!InContact188&&storeProgress177&&selected!=null;
        Brush accent=voice?ColorOf(0xbcb7ff):action=="xbox"?ColorOf(0x9ae4a9):contact&&selected.ingame?Mint:Ice;
        var glow=new RadialGradientBrush(((SolidColorBrush)accent).Color,Colors.Transparent){Opacity=.20};
        At(inner,new Border{Background=glow},0,0,643,652);
        int symbol=current.voice188==1?0xe720:voice?0xe7f5:action=="update.steam"?0xe72c:action=="xbox"?0xe7fc:0xe716;
        UIElement portrait;
        if(contact&&String.IsNullOrEmpty(selected.image)&&!String.IsNullOrWhiteSpace(selected.title)){
            var first=System.Globalization.StringInfo.GetNextTextElement(selected.title.Trim());
            var monogram=Label(first.ToUpperInvariant(),101,accent,true);
            monogram.TextAlignment=TextAlignment.Center;
            portrait=monogram;
        }else portrait=contact?(UIElement)TileImage(selected,218,false):Glyph(symbol,118,accent);
        At(inner,Tag(portrait,ColorOf(0x0b1f2f),45,accent),204,169,234,234);
        string badge=contact?(selected.ingame?"EN PARTIDA":selected.online?"EN LÍNEA":"STEAM"):
            voice?"DISCORD":action=="xbox"?"XBOX":action=="epic"?"EPIC GAMES":action=="gog"?"GOG":
            action=="steam.friends"||action=="update.steam"?"STEAM":"COMUNIDAD";
        At(inner,Chip(badge,accent),210,434,223,56);
        string title=contact||provider?selected.title:current.voice188==1?"Micrófono de Discord":current.voice188==2?"Audio de voz de Discord":InContact188?"Contacto no disponible":
            current.filter==3?"Invitaciones y grupos":current.filter==4?"Actividad de Steam":"Amigos y Discord";
        var label=Label(title,42,Paper,true,true);label.Width=516;label.TextAlignment=TextAlignment.Center;
        At(inner,new Grid{Children={new Viewbox{Child=label,StretchDirection=StretchDirection.DownOnly,
            VerticalAlignment=VerticalAlignment.Center}}},63,508,517,130);
        string status=contact?FriendNote188(selected):provider?selected.detail:current.voice188!=0?"Abre Discord para Windows y entra en una llamada antes de continuar.":!storeProgress177?GuestSocial188().summary:
            InContact188?"Vuelve a la lista para elegir otro contacto.":"Confirma la invitación en la plataforma que elijas.";
        var note=Label(status,26,Muted,false,true);note.TextAlignment=TextAlignment.Center;note.Width=516;
        At(inner,new Viewbox{Child=note,StretchDirection=StretchDirection.DownOnly},63,651,517,154);
    }
}
