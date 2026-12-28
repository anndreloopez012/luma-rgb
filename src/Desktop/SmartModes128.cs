using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

partial class Luz {
    sealed class Mode128 {
        internal readonly string name,detail;
        internal readonly int icon,hue,light,level,ac,dc;
        internal Mode128(string name,string detail,int icon,int hue,int fx,int level,int ac,int dc){
            this.name=name;this.detail=detail;this.icon=icon;this.hue=hue;
            light=fx;this.level=level;this.ac=ac;this.dc=dc;
        }
    }
    // Power indices are Windows overlay choices, never vendor voltages or clocks.
    // Brightness is a ceiling, so a dim room never suddenly becomes brighter.
    static readonly Mode128[] modes128={
        new Mode128("Cinemático","Pantalla • equilibrio",0xe8b2,0xbd93ff,-1,60,1,1),
        new Mode128("Competitivo","Azul tenue • máximo en CA",0xe7fc,0x5683ed,0,18,2,1),
        new Mode128("Nocturno","Ámbar suave • ahorro",0xe708,0xff8a4d,0,12,0,0),
        new Mode128("Portátil","Verde tenue • ahorro",0xe945,0x50c79a,0,6,0,0),
        new Mode128("Sala","Pantalla • ahorro en batería",0xe7f4,0x68c4fa,-1,80,1,0),
        new Mode128("Trabajo","Blanco cálido • equilibrio",0xe756,0xffdfbf,0,45,1,0),
        new Mode128("Streaming","Violeta • máximo en CA",0xe839,0x9261fa,2,36,2,0)
    };
    static void ModeSettings128(Smart115.Rule rule,int index,string light,bool ac,bool dc){
        var mode=modes128[index];
        if(!String.IsNullOrEmpty(light)){
            var scene=Scene.Decode(light);
            scene.Effect=mode.light;scene.Hue=mode.hue;scene.Level=Math.Min(scene.Level,mode.level);
            // Keep the zone map and gain, but use the scene hue on active zones.
            if(mode.light>=0){
                for(int i=0;i<scene.Tint.Length;i++)scene.Tint[i]=-1;
                for(int i=0;i<scene.Group.Length;i++)if(scene.Group[i]!=-2)scene.Group[i]=-1;
            }
            rule.light=scene.Encode();
        }
        if(ac)rule.ac=mode.ac;
        if(dc)rule.dc=mode.dc;
    }
    bool CanTest128(Smart115.Rule rule){
        return book115!=null&&book115.enabled&&loadError115==""&&scope128!=""&&
            rule!=null&&rule.enabled&&rule.Valid()&&!rule.Device&&
            (rule.key=="all-games"||rule.key==scope128||rule.key==liveExe115);
    }
    bool Test128(Smart115.Rule rule,string label,string expected){
        if(!CanTest128(rule)||scope128!=expected||!temporary128.Set(expected,rule,label))return false;
        next115=0;RulesTick115();
        return temporary128.rule!=null;
    }
    void Undo128(){
        temporary128.Clear();next115=0;RulesTick115();
    }
    string Preview128(int index,string expected){
        if(scope128==""||expected!=scope128)return "Abre el juego y espera a que aparezca su nombre.";
        if(!book115.enabled)return "Reanuda los perfiles inteligentes para probar una plantilla.";
        var current=baseRule128==null?new Smart115.Rule{key=scope128,title="Partida actual"}:baseRule128.Copy();
        string light=edition110.Has("lighting")?MakeLights115(2):"";
        bool ac=Power110.Read(false)>=0;
        bool dc=(SystemInformation.PowerStatus.BatteryChargeStatus&BatteryChargeStatus.NoSystemBattery)==0&&Power110.Read(true)>=0;
        if(light==""&&!ac&&!dc)return "Este equipo no tiene energía compatible ni el módulo de luces activo.";
        ModeSettings128(current,index,light,ac,dc);
        return Test128(current,modes128[index].name,expected)?"":"La partida ha cambiado. Revisa el nombre y vuelve a probar.";
    }
    string Source128(){
        if(book115==null||!book115.enabled)return "Perfiles en pausa";
        if(temporary128.rule!=null)return "Temporal  ·  "+temporary128.label;
        if(baseRule128==null)return "Ajustes del equipo";
        if(baseRule128.key=="all-games")return "Perfil general";
        return baseRule128.key.StartsWith("pn")?"Perfil de la biblioteca":"Perfil del ejecutable";
    }
}
