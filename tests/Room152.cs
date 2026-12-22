using System;
using System.Linq;

partial class Luz {
    static LivePad62[] RoomFixtures152(int count){
        string[] names={"Manba One","Manba One","DualSense","Xbox Wireless Controller","Nintendo Switch Pro Controller","DualShock 4","Elite Series 2","USB Gamepad"};
        return Enumerable.Range(1,count).Select(i=>new LivePad62{
            id=i.ToString("x24"),session81=i,name=names[i-1],player132=i,preferred152=i,
            family=i==4||i==7?"xbox":i==3||i==6?"ps":i==8?"generic":"switch",
            face=true,gyro=true,rumble=i!=8,battery152=i==8?-1:96-i*7,remember152=true,
            virtualOn=i<=2,hidden=i<=2,provider=i<=2?"vigem":"none",activeOutput=i<=2?"xbox":"switch",
            outputStatus=i==8?"fallback":"ready"
        }).ToArray();
    }
    static void CheckRoom152(Action<bool,string> check){
        var f=new Pads62{roomOnline152=true,pads=RoomFixtures152(8)};
        var model=new RoomOrder152();
        check(model.Refresh(f)&&model.Stable&&model.Active==f.pads[0],"Sala con ocho plazas");
        var input=new RoomInput152();
        check(input.Step(f.pads,true)==null,"Ignora el botón al llegar");
        f.pads[1].accept152++;
        var action=input.Step(f.pads,true);
        check(action!=null&&action.session==2&&action.button==1&&model.Join(action.session)&&model.index==1,"Toque corto de A en el segundo mando idéntico");
        check(input.Step(f.pads,true)==null&&model.joined.Count==1,"No duplica el toque");
        check(model.Shift(-1)&&model.Order().SequenceEqual(new long[]{2,1,3,4,5,6,7,8})&&f.pads[1].player132==2,"Borrador de orden sin cambiar la salida");
        check(!model.Shift(-1)&&!model.Shift(2)&&!model.Refresh(f)&&model.Active.session81==2,"Límites y permanencia del borrador");
        f.pads[3].menu152=512;
        check(input.Step(f.pads,false)==null&&input.Step(f.pads,true)==null&&input.Step(f.pads,true)==null,"Nunca activa al volver del juego con RB pulsado");
        f.pads[3].menu152=0;input.Step(f.pads,true);
        f.pads[3].menu152=4;
        check(input.Step(f.pads,true).button==4&&input.Step(f.pads,true)==null,"Una sola petición de vibración");
        f.pads[3].sequence152++;f.pads[3].press152=1024;f.pads[3].menu152=0;
        check(input.Step(f.pads,true).button==1024&&input.Step(f.pads,true)==null,"Start entre dos lecturas se procesa una vez");
        f.pads=RoomFixtures152(8);
        f.pads[1].session81=12;
        check(model.Refresh(f)&&!model.dirty&&model.joined.Count==0&&!model.Join(2),"Reconexión invalida solo la confirmación anterior y el borrador");
        f.pads[1].remember152=false;
        check(!model.Stable,"Nunca persiste un mando anónimo");
        f.pads=f.pads.Take(1).ToArray();
        check(model.Refresh(f)&&model.rows.Count==1&&model.Active==f.pads[0],"Un mando tras desconectar siete");
        f.pads=new LivePad62[0];
        check(model.Refresh(f)&&model.Active==null&&!model.Stable,"Sala vacía");
    }
}
