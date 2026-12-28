using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
partial class Luz {
    bool maintenanceOpen80,setup80;
    void Maintenance80(){
        if(!Home57())return;
        Tab42(4);maintenanceOpen80=true;Render();
    }
    void Tour80(){
        if(!Home57())return;
        Tab42(4);setup80=true;Render();
    }
    void BackupNow80(){
        try{
            var local=Snapshot80();BackupDeck60(local);
            MessageBox.Show("Se guardaron el Deck y los perfiles de esta cuenta de Windows, incluidos audio, reglas, jugadores, fondo y avances disponibles. Los diseños móviles se exportaron por separado y se pueden importar desde el Deck.","Copia local");
        }catch{MessageBox.Show("No se pudo completar la copia. Revisa los perfiles de audio y juego, el espacio disponible y los permisos de la carpeta de Luma.");}
    }
    void PickRestore80(){
        if(!Directory.Exists(Vault80)||!Directory.EnumerateFiles(Vault80,"*.luma").Any()){
            MessageBox.Show("Crea primero una copia desde Guardar perfiles.");return;
        }
        using(var dialog=new OpenFileDialog{Title="Recuperar perfiles y Deck de esta PC",Filter="Copias de esta cuenta|*.luma",InitialDirectory=Vault80,Multiselect=false}){
            if(dialog.ShowDialog(this)!=DialogResult.OK)return;
            try{
                if(!String.Equals(Path.GetDirectoryName(dialog.FileName),Vault80,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException();
                string name=Path.GetFileName(dialog.FileName);
                var snapshot=ReadBackup80(name);
                string audio=snapshot.audio==null?"Audio · conservar perfiles actuales":"Audio · recuperar perfiles guardados";
                string games=snapshot.games==null?"Juegos · conservar reglas actuales":"Juegos · recuperar reglas guardadas";
                if(MessageBox.Show("Al volver a abrir Luma se recuperarán "+snapshot.values.Count+" ajustes y el Deck de esta PC.\n\n"+
                    audio+"\n"+games+(HasConsole140(snapshot)?"\nConsola · recuperar los jugadores y preferencias incluidos"+(snapshot.previews=="steam-allowed"?" (avances en línea de Steam)":""):"")+"\n\nSe guardará una copia antes de empezar. Las sesiones móviles y las partidas se conservan. ¿Programar la restauración?",
                    "Luma · Recuperar",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
                Atomic60(Pending80,name);
                MessageBox.Show("Al terminar tu partida, cierra la biblioteca, usa Salir de Luma en la bandeja y vuelve a abrirla. También se aplicará al iniciar sesión.");
            }catch{MessageBox.Show("Selecciona una copia válida de esta cuenta en la carpeta de Luma.");}
        }
    }
    void Workspace80(){
        if(setup80){Welcome123();return;}
        Heading56("Mantenimiento",2,316,152,lav);
        Chip("Modo seguro",420,77,158,OpenSafe140,false,0xe72e);
        Chip("Módulos",588,77,149,Modules123,false,0xe74c);
        Chip("Volver",747,77,144,()=>Navigate57(4),false,0xe72b);
        Txt("Perfiles y Deck de esta cuenta   ·   Windows conserva tus sesiones vinculadas",27,140,14,muted);
        string[] titles={"Guardar perfiles","Restaurar copia","Compatibilidad",checking80?"Comprobando…":"Buscar actualización","Versión anterior","Primeros pasos"};
        string[] sub={"Jugadores, audio, juegos y Deck","Con copia de seguridad previa","Catálogo de hardware","Descarga verificada","Preparar la edición previa","Repetir la configuración"};
        Action[] act={BackupNow80,PickRestore80,Catalog80,()=>Updates80(false,false),()=>Updates80(true,false),Tour80};
        for(int i=0;i<6;i++){
            int x=26+i%3*292,y=173+i/3*154;
            bool hover=Hit(x,y,281,141,act[i]);Color hue=C(hues55[i]);
            Surface53(x,y,281,141,hue,hover);Emblem55(g,(new[]{7,3,0,6,1,2})[i],x+14,y+8,49);
            Ico(0xe76c,x+245,y+26,13,hue);
            Title54(g,titles[i],new Rectangle(x+16,y+61,248,31),17,white,true);
            Title54(g,sub[i],new Rectangle(x+16,y+93,248,33),14,C(0xc2ccdf),true);
        }
        {
            Chip(auto80?"Aviso al iniciar   ·   Sí":"Aviso al iniciar   ·   No",26,493,219,ToggleUpdates80,auto80,0xe787,42);
            Chip(automatic100?"Automática   ·   Sí":"Automática   ·   No",257,493,219,ToggleAuto100,automatic100,0xe895,42);
            Title54(g,"Solo versiones con firma del mismo editor",new Rectangle(486,496,405,36),14,muted,true);
        }
    }
}
