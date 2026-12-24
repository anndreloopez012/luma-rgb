using System;
using System.Runtime.InteropServices;

internal static class RadiosChecks159 {
    // No radio enumeration, permissions, network operations or writes on CI.
    internal static void Run(Action<bool,string> check){
        var none=Radios159.State(new string[0]);
        check(!none.present&&!none.canToggle,"No inventar una radio sin adaptador");
        var locked=Radios159.State(new[]{"Disabled","Unknown"});
        check(locked.present&&!locked.on&&!locked.canToggle,"Respetar bloqueo físico o de Windows");
        var enabled=Radios159.State(new[]{"Off","On"});
        check(enabled.on&&enabled.canToggle,"La lectura muestra al menos una radio encendida");
        check(!Radios159.Matches(new[]{"Off","On"},true),"Un cambio parcial no indica éxito");
        check(!Radios159.Matches(new string[0],false),"No confirmar un adaptador que se desconectó");
        check(Radios159.Matches(new[]{"Off","Disabled"},false),"Radio apagada sin desbloquear radio deshabilitada");
        check(Radios159.Display(" \tConsola\u202eSala\n")=="Consola Sala","Los nombres no cambian el sentido del texto del panel");
        check(Marshal.SizeOf(typeof(Radios159.Adapter))==532&&Marshal.SizeOf(typeof(Radios159.Available))==628,"Estructuras nativas WLAN");
        check(Marshal.OffsetOf(typeof(Radios159.Available),"quality").ToInt32()==604&&
            Marshal.OffsetOf(typeof(Radios159.Available),"flags").ToInt32()==620,"Offsets de señal y perfil WLAN");
        check(Marshal.SizeOf(typeof(Radios159.Connection))==(IntPtr.Size==8?40:24),"Parámetros de conexión por arquitectura");
        var one=Guid.NewGuid();var two=Guid.NewGuid();
        var item=new Radios159.Available{profile="Hogar",connectable=1,bssType=1,quality=53};
        check(item.Entry(one)==null,"Una red nueva requiere la interfaz oficial de Windows");
        item.flags=2;item.connectable=0;
        check(item.Entry(one)==null,"No ofrecer redes bloqueadas");
        item.flags=3;
        var active=item.Entry(one);
        item.flags=2;item.connectable=1;item.quality=101;
        var alt=item.Entry(two);
        item.profile="hogar";item.quality=66;
        var lower=item.Entry(one);
        item.profile="Casa";item.quality=97;
        var best=item.Entry(one);
        item.profile="\t";item.quality=75;
        var list=Radios159.Visible(new[]{null,alt,active,lower,best,item.Entry(one)});
        check(list.Length==3&&list[0].connected&&list[0].name=="Hogar"&&list[1].name=="Casa","Red actual primero, resto por intensidad");
        check(alt.quality==100&&Radios159.Find(list,alt)==null,"No redirigir una selección a otro adaptador");
        check(Radios159.Find(list,lower)==lower&&Radios159.Find(list,null)==null,"Perfil exacto sin ignorar mayúsculas ni aceptar selección vacía");
    }
}
