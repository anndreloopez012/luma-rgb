'use strict';
window.Studio52=({view,api,button,node,select,online,can,inventory,toast,go,mixer})=>{
  const hex=n=>'#'+(n&0xffffff).toString(16).padStart(6,'0');
  const palette=[0x9e76ff,0x498aff,0x28d9ff,0x37f2bb,0xfde171,0xff8544,0xff4582,0xffffff];
  const svg=(p,art)=>{
    const doc=new DOMParser().parseFromString('<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 350 222" aria-hidden="true">'+art+'</svg>','image/svg+xml');
    if(doc.documentElement.localName==='svg')p.append(document.importNode(doc.documentElement,true));
  };
  const tower=(p,parts)=>{
    const mounts=[[-27,-27],[27,-27],[-27,27],[27,27]].map(([x,y])=>'<circle cx="'+x+'" cy="'+y+'" r="2.1" fill="#101525" stroke="#98a5c1" stroke-width=".8"/>').join('');
    const blades=Array.from({length:9},(_,i)=>'<path transform="rotate('+i*40+')" d="M-3 -6 Q-14 -17 -6 -24 Q8 -26 13 -20 Q2 -17 4 -6Z" fill="currentColor" opacity=".38" stroke="currentColor" stroke-width=".5"/>').join('');
    const fan=(x,y,z,r)=>'<g data-z="'+z+'" transform="translate('+x+' '+y+') scale('+r+')"><rect x="-32" y="-32" width="64" height="64" rx="8" fill="#111827" stroke="#444c65"/><circle r="29" stroke="currentColor" stroke-width="6" opacity=".7" fill="none" filter="url(#glow52)"/><circle r="28" stroke="currentColor" stroke-width="3.2" fill="#101227"/><circle r="25" stroke="white" stroke-width=".7" opacity=".85" fill="none"/>'+mounts+'<g class="rotor52">'+blades+'</g><circle r="8" fill="#191e2e" stroke="#424e69"/><circle r="5" fill="currentColor" opacity=".45"/></g>';
    const ram=parts.filter(d=>d.id>=8&&d.id<12).map(({id})=>'<g data-z="'+id+'" transform="translate('+(111+(id-8)*8)+' 35)"><rect width="6" height="63" rx="2" fill="#373856"/><path d="M3 3V58" stroke="currentColor" stroke-width="4"/><path d="M3 5V47" stroke="#fff" stroke-width=".9"/></g>').join('');
    const fins=Array.from({length:27},(_,i)=>'<path d="M'+(8+i*5)+' 3v10" stroke="#5f6680" stroke-width="1.5"/>').join('');
    svg(p,`
      <defs>
        <linearGradient id="metal52" x2=".7" y2="1"><stop stop-color="#535e83"/><stop offset=".35" stop-color="#2a3147"/><stop offset="1" stop-color="#0a0f20"/></linearGradient>
        <linearGradient id="glass52" x2=".9" y2=".5"><stop stop-color="#bfc9ff" stop-opacity=".13"/><stop offset=".55" stop-color="#7286ff" stop-opacity=".02"/><stop offset="1" stop-color="#3d5d85" stop-opacity=".19"/></linearGradient>
        <radialGradient id="aura52"><stop stop-color="#9478ff" stop-opacity=".33"/><stop offset="1" stop-color="#4636ad" stop-opacity="0"/></radialGradient>
        <filter id="glow52" x="-80%" y="-80%" width="260%" height="260%"><feGaussianBlur stdDeviation="4"/></filter>
      </defs>
      <ellipse cx="172" cy="110" rx="174" ry="117" fill="url(#aura52)"/>
      <path d="M28 176L221 215 329 181 123 151Z" fill="#030611" opacity=".9" filter="url(#glow52)"/>
      <path d="M54 26 135 7 304 23 226 46Z" fill="url(#metal52)" stroke="#7583a0"/>
      <path d="M72 25 137 11 276 24 222 39Z" fill="#11162a" stroke="#53617f" stroke-dasharray="3 2"/>
      <path d="M105 23L229 35M125 19L246 31M145 15L260 27" stroke="#3e4966" stroke-width="3" stroke-dasharray="1 2"/>
      <g transform="matrix(1 .116 0 .93 54 26)">
        <rect width="172" height="177" rx="4" fill="url(#metal52)" stroke="#697490"/>
        <rect x="6" y="6" width="160" height="161" rx="3" fill="#090e1c" stroke="#070918" stroke-width="3"/>
        <rect x="14" y="27" width="133" height="107" rx="4" fill="#191d34" stroke="#52576a"/>
        <path d="M18 74h34l20 17h50m-103-9h29l20 17h43M10 20h146" fill="none" stroke="#44486a" stroke-width="2"/>
        ${fan(33,52,6,.73)}${ram}
        <path d="M80 54C46 19 60 9 111 16S162 26 153 54M85 53C70 27 74 23 114 24S147 38 145 55" fill="none" stroke="#49546b" stroke-width="6"/>
        <path d="M80 54C46 19 60 9 111 16S162 26 153 54M85 53C70 27 74 23 114 24S147 38 145 55" fill="none" stroke="#171c29" stroke-width="4"/>
        <circle cx="81" cy="60" r="25" fill="#161d36" stroke="#485170" stroke-width="2"/>
        <g data-z="4"><circle cx="81" cy="60" r="22" fill="none" stroke="currentColor" stroke-width="4"/><circle cx="81" cy="60" r="18" fill="none" stroke="currentColor" stroke-width=".9"/></g>
        <g data-z="5" fill="currentColor"><path d="M71 60l10-9 10 9-10 9zM76 60l5 5 5-5-5-5z" fill-rule="evenodd"/></g>
        <g transform="translate(9 103)" data-z="0"><rect width="146" height="28" rx="3" fill="url(#metal52)" stroke="#75809b"/>${fins}<rect x="3" y="15" width="139" height="4" rx="2" fill="currentColor"/><path d="M22 15H131" stroke="#fff" opacity=".6"/></g>
        <path d="M10 142H160V164H10Z" fill="url(#metal52)"/><path d="M18 154h49" stroke="#090e19" stroke-width="10" stroke-dasharray="2 1.5"/><path data-z="7" d="M12 144H158" stroke="currentColor" stroke-width="2"/>
        <path d="M6 9v153M166 9v153" stroke="#91a1ba" stroke-width=".8"/>
        <path d="M7 7H166V166H7Z" fill="url(#glass52)"/><path d="M7 7H69L7 104Z" fill="white" opacity=".035"/>
      </g>
      <g transform="matrix(.99 -.286 0 .93 226 46)">
        <rect width="79" height="177" rx="4" fill="url(#metal52)" stroke="#435171"/>
        <rect x="5" y="5" width="69" height="166" rx="3" fill="#090f1c"/>
        ${fan(39,34,1,.84)}${fan(39,88,2,.84)}${fan(39,142,3,.84)}
        <rect x="5" y="5" width="69" height="166" fill="url(#glass52)"/>
        <path d="M6 6H47L6 145Z" fill="#fff" opacity=".055"/>
      </g>`);
  };
  function mouse(p){
    svg(p,`<defs><linearGradient id="shell52" x2=".85" y2="1"><stop stop-color="#666e92"/><stop offset=".47" stop-color="#252a41"/><stop offset="1" stop-color="#101222"/></linearGradient></defs>
      <g transform="translate(174 108) rotate(16)"><rect x="-62" y="-91" width="124" height="190" rx="58" fill="#050616" stroke="var(--accent)" stroke-width="4"/>
      <rect x="-60" y="-96" width="120" height="188" rx="56" fill="url(#shell52)" stroke="#8594ad"/>
      <path d="M0 -96V-20M-58 -13Q0 -31 58 -13M-40 -4Q-62 34 -32 74" stroke="#0b0d1d" stroke-width="3" fill="none"/>
      <rect x="-8" y="-76" width="16" height="38" rx="8" fill="#0b0d1a" stroke="var(--accent)" stroke-width="2"/>
      <path d="M-5 -69h10m-10 6h10m-10 6h10m-10 6h10m-10 6h10" stroke="#76788c" stroke-width="3"/>
      <circle cy="42" r="16" fill="none" stroke="var(--accent)" stroke-width="5" stroke-dasharray="90 11"/></g>`);
  }
  const root=node(view,'section','','wide hub52');
  const title=node(root,'div','','row');node(title,'h2','Periféricos','heading42');
  button(title,'Inventario',inventory,'secondary52');
  const tabs=node(root,'div','','tabs52');
  const modes=node(root,'div','','sub62');
  const area=node(root,'div','','area52');
  let revision=0,part=0,accessoryId=null,dirty=false,writing=false,screen=0,sceneStatus=null;
  const note=(p,s)=>node(p,'p',s,'hint52');
  const changed=()=>dirty=true;
  function leave(){return !writing&&(!dirty||confirm('¿Salir sin aplicar la vista previa?'));}
  window.pending52=()=>root.isConnected&&(dirty||writing);
  window.leave52=()=>!root.isConnected||leave();
  // Keep editors mounted if a different permission changes mid-preview.
  root.addEventListener("permission71",e=>{
    const {next,changed,rgbChanged}=e.detail;
    online=next;
    const sound=(screen===2||screen===3), lights=screen===0||pane==="rgb";
    const relevant=sound?!!(changed&4):lights?rgbChanged:!!(changed&64);
    const input=screen===1||screen===5;
    if(input&&!lights&&(changed&2)){
      area.querySelector('.assign132')?.dispatchEvent(new Event('library132'));
      if(!relevant)return;
    }
    const allowed=sound?can(4):lights?online.rgb:can(64);
    if(!relevant&&(!input||dirty||writing))return;
    if(relevant&&!allowed){
      // Revoke the protected subview immediately, including a stale pending selector.
      dirty=false;document.querySelector("dialog.pickDialog52[open]")?.close();
      area.replaceChildren();sceneStatus=null;
    }
    load(screen,true);
  });
  function setTabs(i){
    [...tabs.children].forEach((n,j)=>n.setAttribute('aria-pressed',j===i));
  }
  function colorBar(parent,value,change){
    const bar=node(parent,'div','','colors52');
    const input=node(bar,'input');input.type='color';input.setAttribute('aria-label','Color personalizado');
    const paint=v=>{
      input.value=hex(v);
      [...bar.querySelectorAll('button')].forEach((b,i)=>b.setAttribute('aria-pressed',palette[i]===v));
    };
    for(const v of palette){
      const b=button(bar,'',()=>{paint(v);change(v);});
      b.setAttribute('aria-label',hex(v));b.style.setProperty('--swatch',hex(v));
    }
    bar.append(input);input.oninput=()=>{const v=parseInt(input.value.slice(1),16);paint(v);change(v);};paint(value);
    return paint;
  }
  function slider(p,name,v,fn){
    const row=node(p,'div','','level52');
    node(row,'span',name);
    const input=node(row,'input');input.type='range';input.min=0;input.max=100;input.value=v;input.setAttribute('aria-label',name);
    const val=node(row,'strong',v+'%');
    input.oninput=()=>{val.textContent=input.value+'%';fn(Number(input.value));};
    return input;
  }
  function picker(p,options,at,label,change){
    const input=select(p,options,label);input.value=String(at);
    input.onchange=()=>{
      const value=input.value;
      if(!leave()){input.value=String(at);return;}
      dirty=false;change(value);
    };
    return input;
  }
  function form52(){
    area.replaceChildren();
    return [node(area,'div','','display52'),node(area,'div','','settings52')];
  }
  async function apply(value,feedback){
    if(writing||!root.isConnected)return;
    writing=true;area.inert=true;
    feedback.textContent='Aplicando…';
    try{
      await api('lights52',value);dirty=false;
      toast('Cambios aplicados');await load(screen,true);
    }catch(e){feedback.textContent=e.message;}
    finally{writing=false;area.inert=false;}
  }
  let view58=0;
  function cabinet(data){
    const parts=data.parts;
    if(!parts.length){note(area,'Sin zonas de gabinete detectadas. Actualiza cuando termine la detección.');return;}
    const z=parts.find(x=>x.id===part)||parts[0];part=z.id;
    const [hero,form]=form52();
    const figure=node(hero,'div','','tower52');tower(figure,parts);
    for(const target of figure.querySelectorAll('[data-z]')){
      const item=parts.find(x=>x.id===Number(target.dataset.z));
      if(!item){
        target.style.pointerEvents='none';
        target.querySelectorAll('.rotor52').forEach(f=>f.style.animation='none');
        continue;
      }
      target.style.cursor='pointer';
      const surface=target.closest('svg');surface.removeAttribute('aria-hidden');
      target.setAttribute('role','button');target.setAttribute('tabindex','0');
      target.setAttribute('aria-label',item.name);target.setAttribute('aria-pressed',String(item===z));
      target.onkeydown=event=>{if(event.key==='Enter'||event.key===' '){event.preventDefault();target.onclick();}};
      target.onclick=()=>{if(item!==z&&leave()){dirty=false;part=item.id;cabinet(data);}};
    }
    const angles=node(hero,'div','','angles58');
    const scene=figure.querySelector('svg');
    const views58=['0 0 350 222','38 16 199 204','207 11 120 210'];
    function frame58(i){
      figure.classList.toggle('detail58',i!==0);
      scene.setAttribute('viewBox',views58[i]);
      [...angles.children].forEach((b,n)=>b.setAttribute('aria-pressed',n===i));
    }
    ['Gabinete','Interior','Frente'].forEach((name,i)=>button(angles,name,()=>{view58=i;frame58(i);}));
    if(view58!==0)view58=z.id>=1&&z.id<=3?2:1;
    frame58(view58);
    const label=node(hero,'div','','legend52');
    node(label,'span','TOCA UNA ZONA');const light=node(label,'b',z.name);
    node(form,'label','Zona de iluminación');
    picker(form,Object.fromEntries(parts.map(a=>[a.id,a.name])),z.id,'Zona de iluminación',id=>{part=Number(id);cabinet(data);});
    const quick=node(form,'div','','zones52');
    ['GPU','Refrigeración','Gabinete','RAM'].forEach((name,i)=>{
      const group=parts.filter(a=>a.category===i);
      if(!group.length)return;
      const key=button(quick,name,()=>{if(leave()){dirty=false;part=group[(group.indexOf(z)+1)%group.length].id;cabinet(data);}});
      key.setAttribute('aria-pressed',z.category===i);
    });
    let color=z.color,level=z.level,region=z.off?7:z.grouped?6:z.regional;
    const draw=()=>{
      for(const g of figure.querySelectorAll('[data-z]')){
        const a=parts.find(o=>o.id===Number(g.dataset.z)),selected=a===z;
        const v=selected?color:a?.color;
        const off=selected?region===7:!a||a.off||a.regional===7;
        g.style.color=off?'#31394e':hex(v>=0?v:data.normal);
        g.style.opacity=off?.35:String(.15+.85*(selected?level:a.level)/100);
        g.classList.toggle('focused52',selected);
      }
      light.textContent=z.name+' · '+(region===7?'Apagado':level+'%');
    };
    node(form,'label','Color y brillo');
    const paint=colorBar(form,color<0?data.normal:color,v=>{color=v;region=6;source.value='6';changed();draw();});
    slider(form,'Brillo',level,v=>{level=v;changed();draw();});
    node(form,'label','Al sincronizar pantalla');
    const source=select(form,['Toda la pantalla','Izquierda','Centro','Derecha','Arriba','Abajo','Color fijo','Apagado'],'Al sincronizar pantalla');
    source.value=String(region);
    source.onchange=()=>{region=Number(source.value);changed();draw();};
    const bar=node(form,'div','','controls52');
    button(bar,'Color general',()=>{color=-1;paint(data.normal);if(region===7)source.value=String(region=6);changed();draw();});
    const save=button(bar,'Aplicar zona',()=>apply(['zone',part,color,level,region].join(':'),msg),'primary');
    const msg=note(form,'');
    sceneStatus=next=>{
      data.scene=next.scene;data.enabled=next.enabled;
      save.disabled=!!data.scene;
      msg.textContent=data.scene?'Hay un perfil de juego activo. Vuelve al escritorio para editar.':!data.enabled?'Las luces están apagadas. Los cambios se guardarán para el próximo encendido.':z.grouped?'Al aplicar, se separará esta zona del grupo.':'La vista previa representa el color base de la zona.';
    };
    sceneStatus(data);
    draw();
  }
  function accessories(data){
    const devices=data.extras;
    if(!devices.length){note(area,'No se detectó iluminación compatible en esta categoría. Consulta Inventario para ver los dispositivos conectados.');return;}
    const unit=Math.max(0,devices.findIndex(device=>device.id===accessoryId));
    const d=devices[unit],isMouse=deviceGroup(d)===5;
    accessoryId=d.id;
    const [hero,form]=form52();
    const choose=node(hero,'div','','chooser52');
    const names=new Map();
    devices.forEach((dev,i)=>{
      const key=dev.name.trim().replace(/\s+/g,' ').toUpperCase();
      if(!names.has(key))names.set(key,[]);
      names.get(key).push(i);
    });
    const models=[...names.values()], at=models.findIndex(group=>group.includes(unit)),channels=models[at];
    picker(choose,models.map(group=>devices[group[0]].name),at,'Modelo',n=>{accessoryId=devices[models[n][0]].id;accessories(data);});
    if(channels.length>1)picker(choose,channels.map((j,i)=>'Canal '+(i+1)+' de '+channels.length+' · '+devices[j].labels.length+' LED'),channels.indexOf(unit),'Canal del modelo',n=>{accessoryId=devices[channels[n]].id;accessories(data);});
    const picture=node(hero,'div','','map52');
    const colors=d.colors.slice(),chosen=new Set(),keys=[];
    let level=d.level,color=d.color,base=!d.manual;
    if(isMouse)mouse(picture);
    const isKeyboard=deviceGroup(d)===1;

    const keyboard=node(picture,'div','',isKeyboard&&d.labels.length>8?'keyboard52':'leds52');
    if(isMouse&&d.labels.length===1)keyboard.hidden=true;
    const legend=node(hero,'div','','legend52');
    node(legend,'span',d.manual?'COLOR MANUAL':d.paired?'VINCULADO':'SIN VINCULAR');
    const info=node(legend,'b');
    function draw(){
      const main=color<0?data.normal:color;
      picture.style.setProperty('--accent',hex(colors[0]>=0?colors[0]:main));
      picture.style.opacity=String(.25+.75*level/100);
      keys.forEach((b,i)=>{
        b.style.setProperty('--led',hex(colors[i]>=0?colors[i]:main));
        b.setAttribute('aria-pressed',chosen.has(i));
      });
      info.textContent=chosen.size?chosen.size+' de '+d.labels.length+' seleccionadas':d.labels.length+' LED';
    }
    const placed=new Set();
    function add(parent,i){
      if(i<0||placed.has(i))return;
      placed.add(i);
      const b=button(parent,d.labels[i],()=>{
        if(!d.paired||!leave())return;
        if(dirty)reset();
        if(!chosen.has(i))chosen.add(i);else chosen.delete(i);
        base=!d.manual&&!chosen.size;draw();sync();
      });keys[i]=b;b.title=d.labels[i];b.setAttribute('aria-label',d.labels[i]+' · LED '+(i+1));
    }
    if(isKeyboard&&d.labels.length>8){
      for(const line of ['Esc F1 F2 F3 F4 F5 F6 F7 F8 F9 F10 F11 F12','1 2 3 4 5 6 7 8 9 0 - = ⌫','Tab Q W E R T Y U I O P [ ]','Caps A S D F G H J K L ; Enter','Z X C V B N M , . / ↑','Space ← ↓ →']){
        const r=node(keyboard,'div');
        for(const label of line.split(' '))add(r,d.labels.indexOf(label));
      }
    }
    const rest=node(keyboard,'div','','rest52');
    d.labels.forEach((label,i)=>add(rest,i));draw();
    if(isKeyboard&&d.labels.length>8){
      const fit=node(picture,'div','','fit52');fit.append(keyboard);
      const auto=()=>{
        if(!fit.isConnected)return;
        const scale=Math.min(1,fit.clientWidth/638);
        keyboard.style.zoom=fit.classList.contains('big52')?'1':String(scale);
      };
      const zoom=button(legend,'Ampliar',()=>{
        const big=fit.classList.toggle('big52');
        zoom.textContent=big?'Ver todo':'Ampliar';auto();
      },'zoom52');
      auto();
      if(window.ResizeObserver){
        const watcher=new ResizeObserver(()=>{if(fit.isConnected)auto();else watcher.disconnect();});
        watcher.observe(fit);
      }
    }
    if(!d.paired){
      keys.forEach(b=>b.disabled=true);
      node(form,'h3','Vincular iluminación');
      const msg=note(form,'Al vincular, Luma enviará el color general al accesorio. Evita controlar la misma luz con dos aplicaciones.');
      button(form,'Vincular con Luma',()=>apply('link:'+d.id+':1',msg),'primary');return;
    }
    const instructions=node(form,'h3');
    const groups=node(form,'div','','zones52');
    const group=(name,match)=>button(groups,name,()=>{
      if(!leave())return;
      reset();chosen.clear();
      d.labels.forEach((label,i)=>{if(match(label))chosen.add(i);});base=false;draw();sync();
    });
    const reset=()=>{dirty=false;colors.splice(0,colors.length,...d.colors);level=d.level;color=d.color;};
    if(!d.manual)button(groups,'Base',()=>{if(leave()){reset();chosen.clear();base=true;draw();sync();}});
    group('Todas',()=>true);
    if(isKeyboard&&d.labels.length>8){
      if(d.labels.some(x=>['W','A','S','D'].includes(x)))group('WASD',x=>['W','A','S','D'].includes(x));
      if(d.labels.some(x=>['←','→','↑','↓'].includes(x)))group('Flechas',x=>['←','→','↑','↓'].includes(x));
      if(d.labels.some(x=>/^F\d+$/.test(x)))group('F1–12',x=>/^F\d+$/.test(x));
    }
    if(isMouse&&d.manual)chosen.add(0);
    let current=color;
    function preview(v){
      if(!base&&!chosen.size){msg.textContent='Selecciona al menos una luz.';return;}
      current=v;if(base)color=v;else for(const i of chosen)colors[i]=v;
      changed();draw();msg.textContent='Vista previa · pulsa Aplicar para guardar.';
    }
    const paint=colorBar(form,color<0?data.normal:color,preview);
    const range=d.manual?null:slider(form,'Brillo',level,v=>{level=v;changed();draw();});
    const bar=node(form,'div','','controls52');
    if(!d.manual)button(bar,'Heredar',()=>{preview(-1);paint(base||color<0?data.normal:color);});
    const save=button(bar,'Aplicar',()=>{
      if(base)return apply(['base',d.id,color,level].join(':'),msg);
      if(!chosen.size||current===undefined||d.manual&&current<0)return;
      if(d.manual){if(!confirm('El dispositivo puede guardar el mapa en memoria. ¿Solicitar confirmación en Windows?'))return;toast('Confirma el mapa en Windows');}
      return apply(['paint',d.id,current,chosen.size===d.labels.length?'all':[...chosen].join(',')].join(':'),msg);
    },'primary');
    const msg=note(form,'');
    if(!d.manual)button(form,'Desvincular luz',()=>{if(confirm('¿Dejar de sincronizar este accesorio?'))return apply('link:'+d.id+':0',msg);},'unlink52');
    function sync(){
      instructions.textContent=base?'Color del accesorio':'Color de la selección';
      if(range){range.parentNode.hidden=!base;range.value=level;range.nextSibling.textContent=level+'%';}
      current=base?color:colors[[...chosen][0]];
      paint(current>=0?current:color>=0?color:data.normal);
      msg.textContent=d.manual?'Requiere confirmación en Windows. El dispositivo guarda un mapa fijo.':isKeyboard?'Toca varias teclas para agruparlas. Usa Ampliar para elegir con precisión.':'Los LED individuales mantienen sus colores propios.';
      save.disabled=!base&&!chosen.size;
    }
    sync();draw();
  }
  function soundArt54(parent,mic,projector,screen54,kind){
    const grille=Array.from({length:9},(_,i)=>'<rect x="'+(103+8*i)+'" y="102" width="4" height="45" rx="2" fill="url(#steel54)"/>').join('');
    const rings=[73,87,101].map(r=>'<circle cx="175" cy="111" r="'+r+'" stroke="currentColor" stroke-opacity=".26" stroke-dasharray="2 6" fill="none"/>').join('');
    const wave=Array.from({length:63},(_,i)=>{
      const x=20+i*5,h=3+21*Math.abs(Math.sin(i*.36)*Math.cos(i*.17));
      return '<path d="M'+x+' '+(111-h)+'v'+(h*2)+'" stroke="currentColor" stroke-opacity=".38" stroke-width="2"/>';
    }).join('');
    const art=mic?`<g transform="rotate(14 175 111)" stroke="#a7a7cd">
      <path d="M175 135V184M141 185H209" stroke="url(#steel54)" stroke-width="12" stroke-linecap="round"/>
      <path d="M128 88V105a47 47 0 0 0 94 0V88" stroke="currentColor" stroke-width="5" fill="none"/>
      <rect x="139" y="27" width="72" height="109" rx="36" fill="url(#steel54)"/>
      <rect x="144" y="32" width="62" height="79" rx="31" fill="#16203b"/>
      <g transform="translate(301 -64) rotate(90)">${grille}</g>
      <circle cx="175" cy="123" r="5" fill="currentColor"/></g>`:
      projector?`<g transform="rotate(-8 175 111)">
        <path d="M196 100L300 11L332 85L215 150Z" fill="url(#beam54)"/>
        <rect x="89" y="56" width="172" height="105" rx="21" fill="url(#steel54)" stroke="#b9cbea"/>
        <rect x="87" y="85" width="176" height="86" rx="18" fill="url(#night54)" stroke="#aabadd"/>
        <rect x="94" y="92" width="162" height="70" rx="13" fill="#141b33" stroke="#131a2a"/>
        ${grille}
        <circle cx="215" cy="126" r="33" fill="url(#steel54)"/>
        <circle cx="215" cy="126" r="28" fill="#101425"/>
        <circle cx="215" cy="126" r="22" fill="url(#night54)" stroke="currentColor" stroke-width="2"/>
        <circle cx="215" cy="126" r="14" fill="url(#lens54)"/>
        <circle cx="209" cy="120" r="4" fill="white"/><circle cx="113" cy="70" r="4" fill="currentColor"/></g>`:
      screen54?`<g transform="rotate(-6 175 110)"><path d="M175 130v42M137 174h76" stroke="#9aa7c7" stroke-width="11"/><rect x="81" y="43" width="188" height="111" rx="10" fill="url(#night54)" stroke="currentColor"/>${wave}</g>`:
      /^Altavo/.test(kind)?`<g transform="rotate(-7 175 111)">
        ${[133,217].map(x=>'<g transform="translate('+x+' 108)"><rect x="-36" y="-67" width="72" height="134" rx="15" fill="url(#steel54)"/><rect x="-32" y="-62" width="64" height="125" rx="12" fill="url(#night54)" stroke="#101425"/><circle r="12" cy="-34" fill="url(#lens54)" stroke="currentColor"/><circle r="28" cy="20" fill="#151932" stroke="currentColor" stroke-width="2"/><circle r="23" cy="20" fill="url(#night54)" stroke="#14162e"/><circle r="10" cy="20" fill="url(#lens54)" stroke="currentColor"/><path d="M-6 55h12" stroke="#82fee5" stroke-width="2"/></g>').join('')}
      </g>`:
      `<g transform="rotate(-14 175 105)"><path d="M112 127C80 4 270 4 238 127" stroke="url(#steel54)" stroke-width="23" fill="none"/><path d="M102 124C76 -9 274 -9 248 124" stroke="currentColor" stroke-width="2" fill="none"/>
      ${[-1,1].map(s=>'<g transform="translate('+(175+62*s)+' 147) rotate('+s*12+')"><rect x="-23" y="-42" width="46" height="84" rx="21" fill="url(#steel54)"/><rect x="-17" y="-36" width="34" height="72" rx="16" fill="url(#night54)" stroke="currentColor" stroke-width="2"/><circle r="9" fill="none" stroke="currentColor" stroke-width="3" stroke-dasharray="49 9"/></g>').join('')}</g>`;
    svg(parent,`<defs>
      <linearGradient id="steel54" x2=".95" y2="1"><stop stop-color="#d7e6ff"/><stop offset=".5" stop-color="#677da2"/><stop offset="1" stop-color="#182037"/></linearGradient>
      <linearGradient id="night54" x2=".5" y2="1"><stop stop-color="#59668d"/><stop offset="1" stop-color="#0f1327"/></linearGradient>
      <linearGradient id="beam54"><stop stop-color="currentColor" stop-opacity=".6"/><stop offset="1" stop-color="currentColor" stop-opacity="0"/></linearGradient>
      <radialGradient id="lens54"><stop stop-color="currentColor"/><stop offset="1" stop-color="#182137"/></radialGradient></defs>${rings}${wave}${art}`);
  }
  function audio(items,mic){
    const matching=rows=>{
      const byId=new Map();
      for(const d of rows)if(d?.mic===mic&&d.id&&(!byId.has(d.id)||d.primary))byId.set(d.id,d);
      return [...byId.values()].sort((a,b)=>Number(b.primary)-Number(a.primary)||Number(a.kind==='Virtual')-Number(b.kind==='Virtual'));
    };
    const devices=matching(items);
    area.classList.add('audio52');
    const epoch=revision,updates=new Map();
    const panel=node(area,'div','','route100');
    const summary=node(panel,'div');
    node(summary,'strong',devices.length===1?mic?'1 entrada':'1 salida':devices.length+(mic?' entradas':' salidas'));
    const routeNote=node(summary,'small',mic?'El nivel se lee en Windows. No se envía audio.':'Volumen por dispositivo de Windows.');
    const routeText=routeNote.textContent;
    button(panel,'Mezclador',mixer);
    if(!devices.length)note(area,mic?'Sin entradas activas en Windows.':'Sin salidas activas en Windows.');
    let sub=false,edits=0;
    for(const d of devices){
      const projector=/EPSON PJ/i.test(d.name),screen54=d.kind==='Pantalla';
      if(!d.primary&&!sub){
        node(area,'div',devices.some(x=>x.primary)?mic?'Otras entradas':'Otras salidas':'Dispositivos disponibles','other54');sub=true;
      }
      const card=node(area,'div','','sound52'+(d.primary?' main54':'')+(mic?' mic54':''));
      const match=d.name.match(/^(.+?) \((.*)\)$/);
      const title=match?(screen54?match[1]:match[2]):d.name;
      const detail=match?(screen54?match[2]:match[1]):'';
      const kind=projector?'Proyector':d.kind;
      if(d.primary){
        node(card,'div',mic?'Entrada predeterminada':'Salida predeterminada','flag54');
        soundArt54(node(card,'div','','art54'),mic,projector,screen54,kind);
      }
      const header=node(card,'div','','head54');
      const label=node(header,'div','','name54');
      node(label,'h3',title);node(label,'small',[kind,detail!==kind?detail:''].filter(Boolean).join('  ·  '));
      const btn=button(header,'',()=>sendAudio('mute',d.muted?0:1));
      const level53=v=>card.style.setProperty('--level53',v+'%');
      const volume=slider(card,'Volumen',d.level,level53);
      volume.setAttribute('aria-label','Volumen de '+d.name);
      volume.onchange=()=>sendAudio('level',Number(volume.value));
      const live=node(card,'div','','meter100');
      const channel=node(live,'span');
      const leds=node(live,'div');
      leds.setAttribute('aria-hidden','true');
      const peak=node(live,'strong');
      const steps=[];
      if(d.primary){
        const points=node(card,'div','','steps100');
        for(const [text,offset,value] of [['−5',-5],['20 %',0,20],['40 %',0,40],['60 %',0,60],['+5',5]]){
          const b=button(points,text,()=>sendAudio('level',offset?Math.max(0,Math.min(100,d.level+offset)):value));
          b.setAttribute('aria-label',(offset?'Ajustar nivel ':'Fijar nivel en ')+text);
          steps.push({b,offset,value});
        }
      }
      const status=note(card,'');
      status.setAttribute('role','status');
      let sending=false;
      function paint(){
        level53(d.level);card.classList.toggle('muted53',d.muted);
        volume.value=d.level;volume.nextSibling.textContent=d.level+'%';
        btn.textContent=d.muted?'Activar':'Silenciar';btn.setAttribute('aria-pressed',d.muted);
        btn.setAttribute('aria-label',btn.textContent+' '+d.name);
        const sample=Number.isFinite(d.peak)?Math.max(0,Math.min(100,Math.round(d.peak))):null;
        live.hidden=sample===null&&!d.muted;
        channel.textContent=d.muted?'Silencio':'Pico';
        peak.textContent=d.muted?'—':sample+' %';
        leds.style.setProperty('--peak100',(d.muted?0:sample||0)+'%');
        for(const {b,offset,value} of steps){
          b.disabled=sending||(offset===-5&&d.level<=0)||(offset===5&&d.level>=100);
          if(!offset)b.setAttribute('aria-pressed',d.level===value);
        }
      }
      async function sendAudio(kind,n){
        if(sending||!can(4)||revision!==epoch||!card.isConnected)return;
        edits++;sending=true;volume.disabled=btn.disabled=true;steps.forEach(({b})=>b.disabled=true);
        try{
          const row=await api('sound52',[kind,d.id,n].join(':'),undefined,6500);
          if(!row||row.id!==d.id||row.mic!==mic||!Number.isFinite(row.level))throw Error('El dispositivo cambió. Vuelve a consultar los dispositivos.');
          Object.assign(d,row);status.textContent='';
        }catch(e){status.textContent=e.message;}
        finally{edits++;sending=false;volume.disabled=btn.disabled=false;paint();}
      }
      updates.set(d.id,next=>{if(!sending&&!volume.matches(':active')){Object.assign(d,next);paint();}});
      paint();
    }
    async function poll54(){
      if(!panel.isConnected||revision!==epoch||!can(4))return;
      try{
        if(!document.hidden&&!view.closest('[hidden]')&&!document.querySelector('dialog[open]')){
          const before=edits,next=matching(await api('sound52','',undefined,6500));
          if(!panel.isConnected||revision!==epoch||!can(4)||edits!==before||area.querySelector('input:disabled, input:active'))return;
          if(next.length!==devices.length||next.some(x=>!devices.some(y=>x.id===y.id&&x.primary===y.primary&&x.name===y.name))){
            area.replaceChildren();audio(next,mic);return;
          }
          routeNote.textContent=routeText;
          next.forEach(x=>updates.get(x.id)?.(x));
        }
      }catch{
        if(panel.isConnected)panel.querySelector('small').textContent='Sin lectura reciente. Reintentando…';
      }
      finally{if(panel.isConnected&&revision===epoch&&can(4))setTimeout(poll54,period);}
    }
    const period=devices.some(d=>d.primary&&Number.isFinite(d.peak))?1400:3500;
    setTimeout(poll54,period);
  }
  // These controls edit only a local preview. Keep focus while their pressed state changes.
  function option132(parent,label,choose,icon){
    const b=node(parent,'button',label);b.type='button';b.onclick=choose;
    if(icon){
      const ns='http://www.w3.org/2000/svg';
      const mark=document.createElementNS(ns,'svg'),path=document.createElementNS(ns,'path');
      mark.setAttribute('aria-hidden','true');mark.setAttribute('viewBox','0 0 24 24');
      path.setAttribute('d',icon);mark.append(path);b.prepend(mark);
    }
    return b;
  }
  function keyboard132(parent,keys,keyRows,selected,changed){
    // Use Windows' legends, including the user's punctuation and keypad layout.
    const ids=Object.keys(keys);
    const available=new Set(ids);
    const take=codes=>codes.map(code=>'k'+code).filter(id=>available.delete(id));
    const letters=s=>take([...s].map(c=>c.charCodeAt(0)));
    const functions=take(Array.from({length:24},(_,i)=>112+i));
    const numeric=take([144,111,106,109,103,104,105,107,100,101,102,97,98,99,96,110]);
    const main=[letters('1234567890'),letters('QWERTYUIOP'),letters('ASDFGHJKL').concat(/^ñ$/i.test(keys.k192)?take([192]):[]),
      letters('ZXCVBNM').concat(take([188,190,189])),take([17,16,18,32,13])].filter(row=>row.length);
    const rest=[...available].sort((a,b)=>keyRows[a]-keyRows[b]);
    const tabs=node(parent,'div','','keySets132'),surface=node(parent,'div','','keySurface132');
    const sets=[['ABC',main.flat()],['F1–F24',functions],['Num',numeric],['Más',rest]].filter(([,list])=>list.length);
    let active=sets.find(([,list])=>list.includes(selected))||sets[0];
    function display([name,list]){
      [...tabs.children].forEach(b=>b.setAttribute('aria-pressed',b.textContent===name));
      surface.replaceChildren();
      const board=node(surface,'div','','keys132');
      const key=(p,id)=>{
        const b=option132(p,keys[id],()=>{
          board.querySelector('[aria-pressed=true]')?.setAttribute('aria-pressed',false);
          selected=id;b.setAttribute('aria-pressed',true);changed(id);
        });
        b.setAttribute('aria-pressed',id===selected);
        b.dataset.code=id;
        if(name==='Num'&&id!=='k144')b.setAttribute('aria-label','Num · '+keys[id]);
      };
      if(name==='ABC'){
        for(const row of main){
          const line=node(board,'div','','keyLine132');
          row.forEach(id=>key(line,id));
        }
      }else{
        board.classList.add(name==='Num'?'num132':name==='Más'?'more132':'fn132');
        list.forEach(id=>key(board,id));
      }
    }
    for(const group of sets)option132(tabs,group[0],()=>{if(active!==group)display(active=group);});
    if(active)display(active);
  }
  let trigger=-1;
  function inputs(data,macro,focus=false){
    const [hero,form]=form52();
    const confirmation='Confirma el cambio en la PC.';
    const msg=note(form,confirmation);
    async function commit(value){
      if(writing||!form.isConnected||!can(64))return;
      writing=true;area.inert=true;msg.textContent='Esperando confirmación en la PC…';
      try{await api('input52',value);dirty=false;await load(screen,true);toast('Ajustes guardados en Windows');}
      catch{msg.textContent='No se guardó. Revisa la confirmación y si el atajo está disponible.';}
      finally{
        writing=false;area.inert=false;
        if(macro&&root.isConnected)requestAnimationFrame(()=>{
          const target=area.querySelector('.types132 [aria-pressed=true]');
          if(target&&document.activeElement===document.body)target.focus({preventScroll:true});
        });
      }
    }
    if(!macro){
      let choice=data.settings.find(x=>x.available);
      if(!choice){note(hero,'Windows no proporcionó ajustes de entrada.');return;}
      const display=node(hero,'div','','map52 settingArt52');
      const legend=node(hero,'div','','legend52');
      const label=node(legend,'span'),value=node(legend,'b');
      const show=s=>{
        display.replaceChildren();
        if(s.id===0||s.id===3){mouse(display);display.style.setProperty('--accent','#72ebdc');}
        else{
          const keys=node(display,'div','','settingKeys52');
          for(const x of 'QWERTYASDFGHZXCVBN')node(keys,'b',x);
        }
        label.textContent=s.title;value.textContent=s.value+' / '+s.max;
      };
      for(const s of data.settings){
        if(!s.available)continue;
        const card=node(form,'div','','inputCard52');
        node(card,'strong',s.title);
        const line=node(card,'div','','row'),range=node(line,'input');range.type='range';
        range.setAttribute('aria-label',s.title);range.min=s.min;range.max=s.max;range.value=s.value;
        const n=node(line,'b',s.value);
        const save=button(line,'Aplicar',()=>commit('setting:'+s.id+':'+range.value));
        save.disabled=true;
        range.oninput=()=>{
          data.settings.forEach(o=>{if(o!==s)o.restore?.();});
          n.textContent=range.value;save.disabled=Number(range.value)===s.value;
          dirty=!save.disabled;show({...s,value:range.value});
        };
        s.restore=()=>{range.value=s.value;n.textContent=s.value;save.disabled=true;};
      }
      form.append(msg);note(hero,'Ajustes globales de Windows. La velocidad del puntero es independiente del DPI del sensor.');
      show(choice);return;
    }
    const g604=data.mouseProfile==='g604'||(!data.mouseProfile&&data.receiver);
    const specific=k=>k.index>=20&&k.index<=25;
    const ready=g604&&data.specialReady===true;
    const available=k=>specific(k)?ready&&k.available===true:k.row===-2?k.available===true:k.available!==false;
    const gameKey=k=>ready&&available(k)&&k.index>=20&&k.index<=22&&!k.steps.length?'F'+(k.index-7):'';
    const isMouse=screen===5;
    const visible=data.bindings.filter(k=>(k.row<0)===isMouse&&
      (k.steps?.length||(k.row===-2?available(k):g604||!specific(k))));
    if(!visible.length){note(hero,'No hay controles configurables.');return;}
    if(!visible.some(k=>k.index===trigger))trigger=isMouse&&g604&&visible.some(k=>k.index===22)?22:visible[0].index;
    const active=visible.find(k=>k.index===trigger);
    if(!active||!active.label){note(hero,'Actualiza Luma en Windows para editar las asignaciones.');return;}
    const group=x=>x.row<0?0:x.row<6?1:x.row<9?2:3;
    const mode=group(active);
    const menu=node(hero,'div','','group53');
    const focusEditor=()=>{
      const current=form.querySelector('.types132 [aria-pressed=true],.steps62 .pick52')||form.querySelector('.pick52');
      current?.focus({preventScroll:true});
      form.scrollIntoView({block:matchMedia('(max-width:799px)').matches?'start':'nearest',
        behavior:document.documentElement.classList.contains('still129')?'instant':'smooth'});
    };
    const choose=i=>{
      if(i===trigger){focusEditor();return;}
      if(!leave())return;
      dirty=false;trigger=i;inputs(data,true,true);
    };
    menu.hidden=isMouse;
    ['','Principal','Num y más','F directa'].forEach((title,i)=>{
      if(!title||isMouse||!visible.some(k=>group(k)===i))return;
      const b=button(menu,title,()=>{
        if(mode===i||!leave())return;
        dirty=false;trigger=visible.find(v=>group(v)===i).index;inputs(data,true);
        area.querySelector('.group53 [aria-pressed=true]')?.focus({preventScroll:true});
      });
      b.setAttribute('aria-pressed',i===mode);
    });
    function key53(p,k){
      const b=button(p,k.label,()=>choose(k.index));
      b.setAttribute('aria-pressed',k.index===trigger);
      const game=gameKey(k);
      b.setAttribute('aria-label',k.title+(!available(k)?', no disponible':k.active?', asignado':game?', envía '+game:''));
      b.title=k.title;
      b.classList.toggle('assigned53',available(k)&&k.active);
      b.classList.toggle('paused53',!available(k));
      if(game)node(b,'span',game,'gameKey53');
      return b;
    }
    const profile=node(hero,'div','','legend52');
    node(profile,'span',mode===0?'MOUSE':'TECLADO');
    const model=node(profile,'b',mode===0?(g604?'Logitech G604':'HID · Windows'):(data.keyboard||'Windows'));
    model.style.whiteSpace='normal';model.style.overflowWrap='anywhere';
    const stage=node(hero,'div','','stage53');
    if(mode===0){
      stage.classList.add('mouse58');
      const top=node(stage,'div','','top53');
      svg(top,`<defs><linearGradient id="case53" x1="0" y1="0" x2=".7" y2="1"><stop stop-color="#677595"/><stop offset=".45" stop-color="#343d59"/><stop offset="1" stop-color="#121525"/></linearGradient></defs>
      <path d="M86 96Q92 10 176 6Q266 7 267 102L258 161Q247 216 178 216Q102 216 88 169Z" stroke="#8497b6" stroke-width="2" fill="url(#case53)"/>
      <path d="M175 8V100M88 104Q168 84 267 100" fill="none" stroke="#101324" stroke-width="4"/>
      <rect x="154" y="17" width="42" height="139" rx="20" fill="#0a0d1b"/>
      <path d="M108 140 Q106 192 148 196 M112 142 Q110 187 149 192 M234 144 Q230 184 208 194 M239 140 Q238 184 210 198" stroke="#8690b2" stroke-opacity=".4" fill="none"/>
      <path d="M159 79h30M159 87h30M159 95h30M159 103h30" stroke="#a1adc7"/>
      <path d="M192 179a15 15 0 1 0 0 14" stroke="#80f0d9" stroke-width="4" fill="none"/>`);
      const over=node(top,'div','','over53');
      [[13,0,0],[14,2,0],[15,1,1],[16,1,0],[17,1,2],[18,0,1],[19,2,1],[23,-1,0],[24,-1,1]].filter(([i])=>g604||i<20).forEach(([i,x,y])=>{
        const b=key53(over,data.bindings[i]);b.style.gridColumn=String(x+2);b.style.gridRow=String(y+1);
      });
      const side=node(stage,'div','','side53');
      svg(side,`<defs><linearGradient id="grip58" x1="0" y1="0" x2=".5" y2="1"><stop stop-color="#52617e"/><stop offset="1" stop-color="#161b2d"/></linearGradient></defs>
      <path d="M10 156 C24 80 189 6 281 52 Q333 76 341 154 C293 192 66 192 10 156Z" fill="url(#grip58)" stroke="#8997b9"/>
      <path d="M21 155C115 186 292 175 329 153" stroke="#66efda" stroke-width="3" fill="none"/>
      <path d="M51 106Q166 35 289 70 M33 142l19-27M41 143l19-27M49 144l19-27M291 142l19-27M299 143l19-27" stroke="#7d8daa" opacity=".5" fill="none"/>`);
      const thumb=node(side,'div','','thumb58');
      if(!g604)thumb.style.gridTemplateColumns='repeat(2,minmax(0,1fr))';
      for(const id of (g604?[22,21,20,12,11,25]:[12,11]))key53(thumb,data.bindings[id]);
      node(stage,'small',g604?'← Frente del ratón · Botones del pulgar':'X1 y X2 requieren un ratón con controles laterales.');
      if(!g604&&visible.some(specific)){
        const archived=node(stage,'div','','quick58');
        visible.filter(specific).forEach(k=>key53(archived,k));
        node(stage,'small','Asignaciones guardadas de tu G604');
      }
      const extra=visible.filter(k=>k.row===-2);
      if(extra.length){
        node(stage,'small','Botones adicionales vinculados en la PC');
        const slots=node(stage,'div','','extraButtons53');
        for(const k of extra)key53(slots,k);
      }
      if(g604||data.receiver||visible.some(specific)){
        const status=node(hero,'div','','mouseStatus53');
        status.dataset.ready=String(ready);
        status.setAttribute('role','status');
        const modern=typeof data.specialReady==='boolean';
        node(status,'strong',modern&&(g604||data.receiver)&&data.specialStatus||'Botones G · Logitech G604');
        node(status,'p',!modern?'Actualiza Luma en Windows para usar los botones G sin escribir números.':
          ready?'Por defecto, G7 envía F13, G8 envía F14 y G9 envía F15. El teclado conserva sus números.':
          !data.receiver?'En la PC, abre Periféricos → Botones y teclas → Identificar y pulsa la rueda del G604 por LIGHTSPEED.':
          !data.specialEnabled?'En la PC, abre Periféricos → Botones y teclas → Activar G.':
          'Comprueba la conexión LIGHTSPEED en la PC y pulsa Actualizar dispositivos.');
      }else if(data.bindings.some(k=>k.row===-2)){
        const help=node(hero,'details','','mouseStatus53');
        node(help,'summary','¿Faltan botones de tu ratón?');
        node(help,'p','En la PC abre Periféricos → Botones y teclas. Para un G604, pulsa Identificar y haz clic con la rueda por LIGHTSPEED. Para otros ratones, pulsa Detectar botón. Solo se reconocen botones que Windows recibe por separado.');
      }
    }else{
      const board=node(stage,'div','','board53');
      board.dataset.mode=mode;
      const base=node(board,'div','','case58');
      const rows=mode===1?[0,1,2,3,4,5]:mode===2?[6,7,8]:[9];
      for(const row of rows){
        const line=node(base,'div','','line53');line.dataset.row=row;
        const keys=data.bindings.filter(k=>k.row===row);
        if(row===0&&keys.some(k=>k.label==='Esc'))keys.unshift(keys.splice(keys.findIndex(k=>k.label==='Esc'),1)[0]);
        for(const [index,k] of keys.entries()){
          const b=key53(line,k);
          if(row===7){
            const pos=[0,1,2,3,7,4,5,6,8,9,10,12,13,14,16,18][index];
            b.style.gridColumn=pos%4+1+' / span '+(index===14?2:1);
            b.style.gridRow=Math.floor(pos/4)+1+' / span '+(index===4?2:1);
          }
        }
      }
      if(mode===1){
        const jump=node(stage,'div','','jump58');
        for(const [name,where] of [['Izquierda',0],['Centro',.5],['Derecha',1]]){
          button(jump,name,()=>board.scrollTo({left:(board.scrollWidth-board.clientWidth)*where,behavior:document.documentElement.classList.contains('still129')?'instant':'smooth'}));
        }
        requestAnimationFrame(()=>jump.hidden=board.scrollWidth<=board.clientWidth);
      }
      if(mode===3)note(stage,'F12 está reservada por Windows.');
      requestAnimationFrame(()=>{
        const b=board.querySelector('[aria-pressed=true]');
        if(b)board.scrollLeft=b.getBoundingClientRect().left-board.getBoundingClientRect().left+board.scrollLeft-board.clientWidth/2;
      });
    }
    const recap=node(hero,'div','','recap53');
    node(recap,'strong',active.title);
    const editable=available(active);
    node(recap,'span',!editable?(active.steps.length?'En pausa':'No disponible'):
      active.active?'Activa':active.steps.length?'Revisar':gameKey(active)||'Libre');
    if(!editable)recap.classList.add('paused53');
    if(active.hint&&(editable||typeof data.specialReady==='boolean'))note(hero,active.hint);
    const keys=data.keys||{},keyRows=data.keyRows||{},modern=Object.keys(keys).length>0;
    const isProgram=id=>id==='program'||/^p[0-9A-F]{32}$/.test(id);
    const labelOf=id=>isProgram(id)?(can(2)&&data.programsAllowed&&id!=='program'?data.programs?.[id]||'Programa no disponible':'Programa de la PC'):
      keys[id]?(keyRows[id]===7&&id!=='k144'?'Num · ':'')+keys[id]:data.actions[id]||'No disponible';
    const removeName=modern?'Eliminar asignación':'Eliminar macro';
    const remove=()=>button(form,removeName,()=>commit('macro:'+trigger+':remove'),'danger');
    const flow=node(hero,'div','','flow52');
    if(modern){
      form.classList.add('assign132');
      form.addEventListener('library132',()=>{
        if(can(2))return;
        data.programs={};data.programsAllowed=false;
        for(const k of data.bindings)if(isProgram(k.steps[0]))k.steps=['program'];
      });
      const lead=node(form,'div','','assignLead132');
      node(lead,'strong','Asignar a');
      option132(lead,'Ver mapa',()=>{
        const current=stage.querySelector('[aria-pressed=true]');
        current?.focus({preventScroll:true});current?.scrollIntoView({block:'center',inline:'nearest'});
      },'M5 14l7-7 7 7');
    }else node(form,'label',isMouse?'Buscar botón':'Buscar tecla');
    picker(form,Object.fromEntries(visible.map(b=>[b.index,b.title])),trigger,'Activador',v=>{trigger=Number(v);inputs(data,true,true);});
    msg.setAttribute('role','status');
    if(focus)requestAnimationFrame(()=>{if(form.isConnected)focusEditor();});
    if(!editable){
      const showSaved=()=>{
        flow.replaceChildren();
        active.steps.forEach((step,i)=>node(flow,'span',(i+1)+'  ·  '+labelOf(step)));
      };
      showSaved();form.addEventListener('library132',showSaved);
      if(active.steps.length){remove();form.append(msg);}
      button(form,'Volver a consultar la PC',()=>load(screen),'secondary52');
      return;
    }
    const initial=active.steps[0];
    let type=!modern||active.steps.length>1?'macro':!initial||keys[initial]?'key':isProgram(initial)?'program':'action';
    const drafts={key:[],action:[],program:[],macro:[]};
    drafts[type]=active.steps.slice();
    const types=node(form,'div','','types132');
    types.hidden=!modern;
    if(modern){
      types.setAttribute('role','group');types.setAttribute('aria-label','Tipo de asignación');
      for(const [id,name,path] of [
        ['key','Tecla','M4 5h16a2 2 0 0 1 2 2v10a2 2 0 0 1-2 2H4a2 2 0 0 1-2-2V7a2 2 0 0 1 2-2ZM6 9h.2m3.7 0h.2m3.7 0h.2m3.7 0h.2M6 12h.2m3.7 0h.2m3.7 0h.2m3.7 0h.2M8 15h8'],
        ['action','Acción','M14 2 4 14h7l-1 8L20 10h-7Z'],
        ['program','Programa','M3 4h18v16H3zm0 5h18M7 6.5h.2m4 6 4 2-4 2z'],
        ['macro','Macro','M3 4h6v6H3zM15 14h6v6h-6zM12 7h3a3 3 0 0 1 3 3v1M6 13v1a3 3 0 0 0 3 3h3']
      ]){
        const b=option132(types,name,()=>{
          if(id===type)return;
          if(id==='macro'&&!drafts.macro.length&&type!=='program')drafts.macro=drafts[type].slice();
          type=id;display();
        },path);
        b.dataset.type=id;
      }
    }
    const panel=node(form,'div','','assignmentPanel132');
    const preview=node(form,'div','','assignmentPreview132');preview.hidden=!modern;
    preview.setAttribute('role','status');preview.setAttribute('aria-atomic','true');
    const save=button(form,modern?'Guardar asignación':'Guardar macro',()=>{
      if(type==='program'&&(!can(2)||!data.programsAllowed))return;
      return commit('macro:'+trigger+':'+drafts[type].join(','));
    },'primary');
    if(active.steps.length)remove();
    form.append(msg);
    function conflict(chosen){
      const direct=data.bindings.find(k=>k.direct&&(k===active||k.steps.length)&&chosen.includes('k'+k.vk));
      if(direct)return direct.label+' ya es una tecla directa. Elige otra tecla.';
      const source=active.direct&&data.bindings.find(k=>k!==active&&k.steps.includes('k'+active.vk));
      if(source)return source.title+' ya envía '+active.label+'. Cambia esa asignación primero.';
      return '';
    }
    function refresh(){
      const chosen=drafts[type],same=chosen.join(',')===active.steps.join(',');
      dirty=Object.values(drafts).some(steps=>steps.some(Boolean)&&steps.filter(Boolean).join(',')!==active.steps.join(','));
      const valid=id=>id&&(type==='program'?can(2)&&data.programsAllowed&&data.programs?.[id]:keys[id]||data.actions[id]);
      const warning=chosen.some(Boolean)&&conflict(chosen);
      msg.textContent=warning||confirmation;
      msg.classList.toggle('warning132',!!warning);
      save.disabled=!!warning||same||!chosen.every(valid)||!chosen.some(id=>!id.startsWith('wait'));
      const label=chosen.filter(Boolean).map(labelOf).join(' → ');
      flow.replaceChildren();
      if(!modern){
        chosen.forEach((s,i)=>{if(s)node(flow,'span',(i+1)+'  ·  '+labelOf(s));});
        return;
      }
      preview.replaceChildren();
      node(preview,'b',active.row>=0?active.title:active.label);node(preview,'span','→');
      node(preview,'strong',label||({key:'Elige una tecla',action:'Elige una acción',program:'Elige un programa',macro:'Añade un paso'})[type]);
      preview.classList.toggle('chosen132',!!label);
    }
    function chooseOne(id){
      drafts[type]=id?[id]:[];
      refresh();
    }
    function shortcuts(parent,selectId){
      const quick=node(parent,'div','','quick58');
      for(const [id,label] of [['mic','Micrófono'],['play','Play / pausa'],['switch','Cambiar app'],['shot','Captura']]){
        if(data.actions[id])option132(quick,label,()=>selectId(id)).dataset.action=id;
      }
      return quick;
    }
    function actionPanel(){
      const options=Object.fromEntries(Object.entries(data.actions).filter(([id])=>id&&!id.startsWith('wait')));
      const list=select(panel,{'':'Elegir acción',...options},'Acción');
      list.value=drafts.action[0]||'';
      const quick=shortcuts(panel,id=>{list.value=id;list.onchange();});
      const mark=()=>[...quick.children].forEach(b=>b.setAttribute('aria-pressed',list.value===b.dataset.action));
      list.onchange=()=>{chooseOne(list.value);mark();};
      mark();
    }
    let waitedForPrograms=false;
    function programPanel(){
      if(!can(2)){
        note(panel,'Activa el permiso Juegos en la PC para elegir un programa.');return;
      }
      const choices=data.programsAllowed?Object.entries(data.programs||{}).filter(([id])=>isProgram(id)&&id!=='program'):[];
      if(!choices.length){
        const info=note(panel,data.programsLoading?'La PC está preparando la lista de programas.':'No hay programas disponibles. Revisa la biblioteca en la PC.');
        const retry=button(panel,'Actualizar programas',async()=>{
          const latest=await api('input52','',undefined,6500);
          if(!info.isConnected||!can(2)||!can(64))return;
          data.programs=latest.programs;data.programsAllowed=latest.programsAllowed;data.programsLoading=latest.programsLoading;
          display();types.querySelector('[aria-pressed=true]').focus({preventScroll:true});
        },'secondary52');
        // The PC builds its first local catalog asynchronously. Retry only once
        // and only while this picker is still visible to an authorized phone.
        if(data.programsLoading&&!waitedForPrograms){
          waitedForPrograms=true;
          setTimeout(()=>{
            if(info.isConnected&&!document.hidden&&!view.closest('[hidden]')&&can(66))retry.click();
          },1000);
        }
        return;
      }
      const search=node(panel,'input','','filter132');
      search.type='search';search.autocomplete='off';search.placeholder='Buscar programa en la PC';
      search.setAttribute('aria-label','Buscar programa');
      const list=node(panel,'div','','programs132');
      const clean=s=>s.normalize('NFD').replace(/[\u0300-\u036f]/g,'').toLowerCase();
      choices.sort(([a,x],[b,y])=>Number(b===drafts.program[0])-Number(a===drafts.program[0])||x.localeCompare(y,'es'));
      const filter=()=>{
        const q=clean(search.value.trim());
        list.replaceChildren();list.scrollTop=0;
        const rows=choices.filter(([,name])=>clean(name).includes(q));
        if(!rows.length)note(list,'Sin coincidencias. Prueba con otro nombre.');
        function batch(start){
          for(const [id,name] of rows.slice(start,start+40)){
            const b=option132(list,'',()=>{
              if(!can(2))return;
              list.querySelector('[aria-pressed=true]')?.setAttribute('aria-pressed',false);
              b.setAttribute('aria-pressed',true);chooseOne(id);
            });
            b.setAttribute('aria-pressed',id===drafts.program[0]);
            node(b,'b',Array.from(name)[0]?.toUpperCase()).setAttribute('aria-hidden','true');
            node(b,'span',name);
          }
          if(rows.length>start+40){
            const more=option132(list,'Ver más programas',()=>{
              more.remove();batch(start+40);list.children[start+40]?.focus();
            });
          }
        }
        batch(0);
      };
      search.oninput=filter;filter();
    }
    function macroPanel(){
      const picks=node(panel,'div','','steps62');
      const quick=shortcuts(panel,id=>{drafts.macro[0]=id;steps();focusStep(0);});
      const add=option132(panel,'＋ Añadir paso',()=>{
        if(drafts.macro.length>=6)return;
        drafts.macro.push('');steps();focusStep(drafts.macro.length-1);
      });
      add.className='add132';
      if(modern)note(panel,'Combina hasta 6 teclas, acciones o pausas. Se ejecutan en orden.');
      function focusStep(index){
        requestAnimationFrame(()=>picks.children[index]?.querySelector('.pick52')?.focus());
      }
      function steps(){
        picks.replaceChildren();
        if(!drafts.macro.length)drafts.macro.push('');
        drafts.macro.forEach((id,i)=>{
          const label='Paso '+(i+1),row=node(picks,'div','','step62');
          node(row,'label',label);
          const list=select(row,{'':'Elegir paso',...data.actions},label);
          if(modern){
            const group=node(list,'optgroup');group.label='Teclas';
            for(const key of Object.keys(keys))group.append(new Option('Tecla · '+labelOf(key),key));
          }
          list.value=id;
          const remove=option132(row,'×',()=>{
            drafts.macro.splice(i,1);steps();focusStep(Math.min(i,drafts.macro.length-1));
          });
          remove.className='delete62';remove.setAttribute('aria-label','Quitar '+label.toLowerCase());
          list.onchange=()=>{drafts.macro[i]=list.value;mark();};
        });
        mark();
      }
      function mark(){
        quick.hidden=drafts.macro.some(Boolean)||drafts.macro.length>1;
        add.hidden=drafts.macro.length>=6;
        refresh();
      }
      steps();
    }
    function display(){
      [...types.children].forEach(b=>b.setAttribute('aria-pressed',b.dataset.type===type));
      panel.replaceChildren();
      panel.dataset.type=type;
      if(type==='key')keyboard132(panel,keys,keyRows,drafts.key[0],chooseOne);
      else if(type==='action')actionPanel();
      else if(type==='program')programPanel();
      else macroPanel();
      refresh();
    }
    form.addEventListener('library132',()=>{
      if(!can(2))drafts.program=isProgram(active.steps[0])?['program']:[];
      if(type==='program')display();else refresh();
    });
    display();
  }

  // Light zones and shortcuts belong to their device. Non-input RGB stays under Gabinete.
  const deviceGroup=d=>{
    if(d.kind===5)return 1;
    if(d.kind===6)return 5;
    if(/keyboard|teclado/i.test(d.name)||['W','A','S','D'].every(l=>d.labels.includes(l)))return 1;
    return /mouse(?!pad)|ratón/i.test(d.name)?5:0;
  };
  let pane='',lit66=null;
  const updates66=note(root,'');updates66.hidden=true;updates66.setAttribute('role','status');
  root.insertBefore(updates66,area);
  root.addEventListener('hardware66',async e=>{
    const {lighting,inventory,scene,resumed}=e.detail;
    if(lighting)lit66=null;
    const cabinetZone=screen===0&&pane==='cabinet';
    const changed=lighting&&[0,1,5].includes(screen)||inventory&&screen!==0;
    if(!changed&&!resumed&&!(scene&&cabinetZone))return;
    if(writing||dirty){
      if(!writing&&cabinetZone&&sceneStatus&&(resumed||scene)){
        const epoch=revision;
        try{
          const live=await api('lights52','',undefined,6500);
          if(root.isConnected&&revision===epoch&&dirty&&!writing)sceneStatus?.(live);
        }catch{}
      }
      if(!changed||!dirty||writing)return;
      updates66.hidden=false;updates66.textContent='Cambió el equipo. Conservamos tu edición. Actualiza los dispositivos antes de aplicarla a otro modelo.';
      return;
    }
    load(screen,true);
  });
  async function load(i,force=false,target=''){
    if(!root.isConnected)return;
    if(!force&&!leave())return;
    if(i!==screen)accessoryId=null;
    if(force&&dirty&&!writing)return;
    dirty=false;
    const id=++revision;
    const input=i===1||i===5,chosen=target||(i===screen?pane:'');
    updates66.hidden=true;
    let live66=null;
    if(online.rgb&&(input||i===0)){
      try{
        live66=await api('lights52','',undefined,6500);
        if(id!==revision||!root.isConnected)return;
        lit66=new Set(live66.extras.map(deviceGroup));
      }catch(e){
        if(id!==revision||!root.isConnected)return;
        lit66=null;
      }
    }
    if(dirty){updates66.hidden=false;updates66.textContent='Hay cambios sin aplicar.';return;}
    const lights66=online.rgb&&lit66?.has(i);
    const options=i===0?[['cabinet','Componentes'],['rgb','Otras luces']]:
      input?[...(can(64)?[['keys',i===1?'Teclas y macros':'Botones y macros']]:[]),...(lights66?[['rgb','Iluminación']]:[])]:[];
    pane=options.some(([key])=>key===chosen)?chosen:options[0]?.[0]||'';
    screen=i;setTabs(i);modes.replaceChildren();modes.hidden=options.length<2;
    for(const [key,name] of options){
      const b=button(modes,name,()=>{if(pane!==key)return load(i,false,key);});
      b.setAttribute('aria-pressed',key===pane);
    }
    area.className='area52';area.replaceChildren();sceneStatus=null;
    if(input&&online.rgb&&!lights66){
      updates66.hidden=false;
      updates66.textContent=lit66===null?'No se pudo comprobar la iluminación. Pulsa Actualizar dispositivos.':can(64)?'Solo configuración · sin luces RGB disponibles.':'Sin iluminación RGB compatible. Autoriza Control remoto para configurar los controles.';
      if(!options.length)return;
    }
    if(input?!options.length:i===0?!online.rgb:i<4?!can(4):!can(64)){
      note(area,'Activa '+(input?'Control remoto o Iluminación':i===0?'Iluminación':i<4?'Audio avanzado':'Control remoto')+' en Luma para Windows → Conectar móvil → Permisos.');return;
    }
    note(area,'Consultando Windows…');
    try{
      const data=i===0||pane==='rgb'?(live66||await api('lights52')):await api(i===2||i===3?'sound52':'input52');
      if(!root.isConnected||revision!==id)return;
      area.replaceChildren();
      if(pane==='rgb')accessories({...data,extras:data.extras.filter(d=>deviceGroup(d)===i)});
      else if(i===0)cabinet(data);
      else if(i===2||i===3)audio(data,i===3);
      else inputs(data,input);
    }catch(e){if(revision===id){area.replaceChildren();note(area,e.message);button(area,'Reintentar',()=>load(i));}}
  }
  ['Gabinete','Teclado','Audio','Micrófono','Ajustes','Mouse'].forEach((v,i)=>button(tabs,v,()=>load(i)));
  const bottom=node(root,'div','','bottom52');
  button(bottom,'Actualizar dispositivos',()=>load(screen),'secondary52');
  button(bottom,'Mando',()=>go(7),'secondary52');
  note(root,'Los controles disponibles dependen del dispositivo y de los permisos de este teléfono.');
  load(online.rgb?0:can(4)?2:can(64)?1:0,true);
};
