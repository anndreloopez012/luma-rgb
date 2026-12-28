'use strict';
// Surface only acknowledged state. No device name, profile or input sample is persisted.
window.Pad62=(()=>{
  const systems={xbox:'Xbox',ps:'PlayStation',switch:'Nintendo'};
  const keys={xbox:['A','B','X','Y'],ps:['✕','○','□','△'],switch:['B','A','Y','X']};
  const colors={xbox:['#75f4c2','#ff93a1','#76c3ff','#ffd17d'],ps:['#80caff','#ff8397','#ffabde','#6ef4c8'],switch:Array(4).fill('#f1f4ff')};
  const paths={pad:'M9 6h6c5-3 6 2 7 9s-3 5-6 1H8c-3 4-7 6-6-1s2-12 7-9ZM6 10v4m-2-2h4m8-1h.3m2 2h.3',
    theme:'M21 12a9 9 0 1 0-9 9c3 0-3-6 2-6s7 0 7-3ZM6 11h.3M9 7h.3M14 6h.3M17 9h.3',
    auto:'M3 11a9 9 0 0 1 16-4l2 3m0-6v6h-6M21 13a9 9 0 0 1-16 4l-2-3m0 6v-6h6',
    arrow:'m9 6 6 6-6 6',ok:'m5 12 5 5 9-10'};
  let toggle,session;
  const tag=(parent,type,text='',cls='')=>{
    const n=document.createElement(type);n.className=cls;n.textContent=text;parent.append(n);return n;
  };
  const label=(n,s)=>{if(n.textContent!==String(s))n.textContent=s;};
  const pressed=(b,v)=>b.setAttribute('aria-pressed',String(v));
  const drawing=(p,svg,box='0 0 24 24')=>{
    // Drawing markup is local. Server values are inserted as text or validated colours.
    const d=new DOMParser().parseFromString('<svg xmlns="http://www.w3.org/2000/svg" aria-hidden="true" viewBox="'+box+'">'+svg+'</svg>','image/svg+xml');
    const el=document.importNode(d.documentElement,true);p.append(el);return el;
  };
  const glyph=(p,k)=>drawing(p,'<path d="'+paths[k]+'"/>');
  const hex=s=>typeof s==='string'&&/^#[0-9a-f]{6}$/i.test(s);
  const validId=s=>typeof s==='string'&&/^[A-Za-z0-9_-]{1,96}$/.test(s);
  const validTheme=s=>s&&hex(s.accent)&&hex(s.secondary)&&hex(s.background);
  // Luma assigns these numbers on the PC. They may be sparse and are not XInput indices.
  const playerRows=s=>Array.isArray(s.players)?s.players.filter(p=>Number.isSafeInteger(p?.slot)&&p.slot>0):[];
  function applyTheme(s){
    if(!validTheme(s))return;
    const doc=document.documentElement;
    doc.classList.add('tone62');
    for(const [k,v] of Object.entries({a:s.accent,b:s.secondary,base:s.background}))
      doc.style.setProperty('--'+k+'62',v);
    document.querySelector('meta[name="theme-color"]').content=s.background;
  }
  function header(go){
    toggle=tag(document.querySelector('header'),'button','','toggle62');
    glyph(toggle,'pad');tag(toggle,'span','Mando');
    toggle.onclick=()=>go(7);toggle.hidden=true;
  }
  // Local vector miniatures use only theme colours. No device images or remote font.
  function shortcuts(parent,go,can,mixer){
    const box=tag(parent,'div','','jumps62');
    const art={
      pad:'<g transform="rotate(-15 40 31)"><path class="shell115" d="M22 14q-9-2-13 13L5 46q-1 13 11 7l12-13h23l11 12q11 7 12-5l-5-21q-4-14-13-12l-8 2H31Z"/><path d="M14 28h14m-7-7v14m32-8h.2m5-5h.2m5 5h.2m-5 5h.2" stroke-width="3.6"/><circle cx="33" cy="35" r="4"/><circle cx="46" cy="35" r="4"/><path d="M36 23h7"/></g>',
      hardware:'<g transform="rotate(-14 40 33)"><rect x="3" y="20" width="49" height="30" rx="6" class="shell115"/><path d="M11 29h33m-33 7h33m-23 7h17" stroke-width="3" stroke-dasharray=".1 6.5"/><path d="M20 43h15"/><rect x="56" y="10" width="20" height="34" rx="10" class="shell115"/><path d="M56 25h20m-10-15v9"/></g>',
      sound:'<path d="M12 38v-8a28 28 0 0 1 56 0v8M17 28a23 23 0 0 1 46 0"/><g class="shell115"><rect x="9" y="29" width="15" height="24" rx="6"/><rect x="56" y="29" width="15" height="24" rx="6"/></g><path d="M30 36v7m5-11v15m5-21v26m5-20v15m5-11v7"/>',
      theme:'<g transform="rotate(-25 40 31)"><rect x="25" y="5" width="23" height="49" rx="6" class="shell115" transform="rotate(68 36 43)"/><rect x="25" y="5" width="23" height="49" rx="6" class="shell115" transform="rotate(34 36 43)"/><rect x="25" y="5" width="23" height="49" rx="6" class="shell115"/><path d="M25 20h23M25 32h23"/><circle cx="36" cy="43" r="3"/><path d="M60 4v10m-5-5h10"/></g>'
    };
    const entries=[
      [7,'Mando','pad',can(64)?'Modos y perfiles':'Ver permiso','mando control xbox playstation nintendo distribución giroscopio calibración'],
      [6,'Periféricos','hardware','PC y accesorios','configurar componentes gabinete dispositivos teclado mouse raton altavoces audio microfono luces rgb inventario ventiladores'],
      [8,'Apariencia','theme',can(128)?'Colores e iconos':'Ver permiso','paleta tema colores configuración iconos playnite']
    ];
    if(can(4))entries.splice(2,0,[null,'Mezclador','sound','Audio por app','volumen sonido audio salida juegos música programas aplicaciones']);
    for(const [id,t,k,h,kw] of entries){
      const b=tag(box,'button');b.dataset.keywords=kw;b.dataset.art=k;
      b.onclick=()=>id===null?mixer():go(id);
      const text=tag(b,'div');tag(text,'strong',t);tag(text,'small',h);
      drawing(b,art[k],'0 0 80 60');
    }
    return box;
  }
  function diagram(p){
    const btn=(i,x,y)=>'<g transform="translate('+x+' '+y+')"><circle r="12" fill="#131722" stroke="#8088a655" stroke-width="1.5"/><circle r="10" fill="url(#cap62)" stroke="#ffffff17"/><text data-key="'+i+'" y="5" font-size="14" font-weight="700" text-anchor="middle"/></g>';
    const stick=(x,y)=>'<g transform="translate('+x+' '+y+')"><circle r="23" stroke="#a5bcdb4a" stroke-width="1.5" fill="#0a0d19"/><circle r="19.5" stroke="#747f99" fill="url(#rim62)"/><circle r="16" fill="#121421" stroke="#a0b7d82e"/><circle r="13.5" fill="url(#cap62)" stroke-dasharray="1 3" stroke="#8f9bbe"/></g>';
    const waves=Array.from({length:6},(_,i)=>'<path transform="translate(0 '+i*2+')" d="M142 54q12 0 18 -3t13 '+i+' 13 -1 16 -1" stroke="url(#ink62)" stroke-width="1" opacity=".84"/>').join('');
    return drawing(p,`
      <defs>
        <linearGradient id="face62" x1="0" x2=".25" y2="1"><stop stop-color="#515b7c"/><stop offset=".24" stop-color="#2e354d"/><stop offset="1" stop-color="#111320"/></linearGradient>
        <linearGradient id="cap62" x1="0" x2="0" y2="1"><stop stop-color="#30364b"/><stop offset="1" stop-color="#171a28"/></linearGradient>
        <linearGradient id="rim62" x1=".3" x2=".7" y2="1"><stop stop-color="#606888"/><stop offset=".6" stop-color="#31384c"/><stop offset="1" stop-color="#1c2033"/></linearGradient>
        <linearGradient id="ink62"><stop stop-color="var(--pop62)"/><stop offset="1" stop-color="var(--light)"/></linearGradient>
        <pattern id="grip62" width="4" height="4" patternUnits="userSpaceOnUse"><circle fill="#a3b3cf" r=".55" cx="2" cy="2"/></pattern>
      </defs>
      <path fill="#252a40" stroke="#7c84a9" d="M48 49Q49 8 109 15l6 17m181 17Q295 8 235 15l-6 17"/>
      <path fill="url(#face62)" stroke="#8588aa" d="M46 42Q56 18 90 20h164q34-2 44 22 26 58 13 105-9 26-28 13l-48-43H109l-48 43q-19 13-28-13Q20 100 46 42Z"/>
      <path fill="url(#grip62)" opacity=".66" d="M35 87Q28 137 44 152T98 119Q51 122 35 87M309 87Q316 137 300 152T246 119Q293 122 309 87"/>
      <path stroke="url(#ink62)" stroke-width="2" d="M68 25q4-2 20-2h168q16 0 20 2"/>
      <path fill="#090c18" stroke="#586687" d="M133 34h78v27q0 12-9 12h-60q-9 0-9-12Z"/>
      ${waves}${stick(80,62)}${stick(211,94)}
      <g transform="translate(126 93)">
        <circle r="23" fill="#121526" stroke="#727da0"/>
        <path d="M-6-18H6v12h12V6H6v12H-6V6h-12V-6h12Z" fill="url(#rim62)" stroke="#808cab"/>
        <path d="M-3-11l3-3 3 3m0 22-3 3-3-3M11-3l3 3-3 3m-22 0-3-3 3-3" stroke="#d3d8ed"/>
      </g>
      <g fill="#161926" stroke="#737e9c"><circle cx="116" cy="46" r="7"/><circle cx="227" cy="46" r="7"/><circle cx="171" cy="91" r="9"/></g>
      <path d="M112 46h8m103-2h8m-8 4h8" stroke="#afb5cf"/>
      <path d="m166 92 5-5 5 5v3h-10Z" stroke="var(--pop62)"/>
      ${btn(0,264,87)}${btn(1,289,62)}${btn(2,239,62)}${btn(3,264,37)}
    `,'0 0 344 172');
  }
  function labels(p,k,order){
    for(const n of p.querySelectorAll('[data-key]')){
      const i=k==='custom'?keys.xbox.indexOf(order?.[n.dataset.key]):Number(n.dataset.key);
      if(k!=='custom'){
        label(n,keys[k][i]);n.style.fill=colors[k][i];
      }else{
        label(n,keys.xbox[i]||'·');n.style.fill=colors.xbox[i]||'#dce0ed';
      }
    }
  }
  function choice(p,k,click){
    const b=tag(p,'button');b.onclick=click;
    const icons=tag(b,'span','','keys62');icons.setAttribute('aria-hidden','true');
    keys[k].forEach((t,j)=>{const span=tag(icons,'b',t);span.style.color=colors[k][j];});
    tag(b,'span',systems[k]);return b;
  }
  function modePicker(p,act){
    const g=tag(p,'div','','modes62');
    const btns=Object.keys(systems).map(k=>choice(g,k,()=>act(k)));
    const auto=tag(p,'button','','auto62');glyph(auto,'auto');
    auto.onclick=()=>act('auto');
    return {auto,paint:v=>{pressed(auto,v==='auto');btns.forEach((b,i)=>pressed(b,Object.keys(systems)[i]===v));}};
  }
  function top(p,title,go,target,name){
    const row=tag(p,'div','','top62');
    tag(row,'h2',title);const jump=tag(row,'button',name);
    glyph(jump,'arrow');jump.onclick=()=>go(target);
  }
  function makeOutput63(art,body,write){
    const jump=tag(art,'button','','jumpOutput63');
    const badge=tag(jump,'span');glyph(jump,'arrow');
    const box=tag(body,'section','','glass62 output63');
    box.id='output63';box.tabIndex=-1;
    jump.setAttribute('aria-controls',box.id);
    jump.onclick=()=>{
      box.focus({preventScroll:true});
      box.scrollIntoView({block:'center',behavior:document.documentElement.classList.contains('still129')?'instant':'smooth'});
    };
    const top=tag(box,'div','','outputTop63');
    tag(top,'h3','Salida en Windows');
    const status=tag(top,'span');status.setAttribute('role','status');
    const context=tag(box,'small');
    const route=tag(box,'div','','route63');
    const from=tag(route,'div');tag(from,'small','Solicitada');
    const request=tag(from,'strong');
    glyph(route,'arrow');
    const to=tag(route,'div');tag(to,'small','En uso');
    const current=tag(to,'strong');current.setAttribute('aria-live','polite');
    const filter=tag(box,'div','','filter65');filter.hidden=true;
    const filterText=tag(filter,'p');
    const filterTitle=tag(filterText,'strong');
    const filterInfo=tag(filterText,'small');
      const group=tag(box,'div','','players64');
      group.hidden=true;
      const count=tag(group,'strong');
      const players=tag(group,'ul');
      players.setAttribute('aria-label','Salida por jugador');
      const capacity=tag(group,'p','','capacity132');capacity.hidden=true;
      tag(group,'small','El modo es común. Cada mando conserva su calibración.');
      let lineup='';
    const forced=tag(box,'p','','forced63');forced.setAttribute('role','status');
    const action=tag(box,'div','','policy63');
    action.setAttribute('role','group');action.setAttribute('aria-label','Salida del perfil');
    const buttons={};
    for(const [key,name] of [['auto','Auto'],['follow','Seguir modo'],['native','Original']]){
      const b=buttons[key]=tag(action,'button',name);
      b.onclick=()=>{if(b.getAttribute('aria-pressed')!=='true')write('output:'+key);};
    }
    const muted=tag(box,'p','','permit63');muted.hidden=true;
    const note=tag(box,'p','','hint63');
    const warn=tag(box,'p','','warn63');warn.setAttribute('role','status');
    const permission=tag(box,'p','','permit63');
    const policies={auto:'Auto usa la salida prevista para el juego o la aplicación en primer plano.',
      follow:'Seguir modo solicita el tipo de mando que elijas en Distribución.',
      native:'Original conserva el mando físico y desactiva la salida virtual de Luma.'};
    const physical={switch:'Switch',ps:'PlayStation',xbox:'Xbox',generic:'Genérico'};
    const states={
      ready:['Activa',''],
      release:['Suelta botones y gatillos','La salida se reanudará cuando el mando vuelva a la posición de reposo.'],
      fallback:['Físico por seguridad','Luma dejó el mando físico activo para evitar entradas dobles. Cambia de modo o reconecta el mando para volver a intentar la salida virtual.'],
      shared:['Dos entradas','El juego puede detectar el mando físico y el virtual a la vez. Pulsa Original para dejar solo el físico.'],
      'hide-required':['En pausa','No se pudo aislar el mando físico. Para evitar entradas dobles, selecciona Original.'],
      missing:['No disponible','Faltan componentes para la salida virtual. Revisa Mando en la PC o pulsa Original.'],
      driver:['Sin controlador','El controlador virtual no está disponible en Windows. Pulsa Original para usar el mando físico.'],
      unavailable:['Sin soporte','No se pudo activar la salida solicitada. Prueba Original o revisa el dispositivo en Luma.'],
      waiting:['En espera','Se actualizará cuando la PC confirme la salida.'],
      disconnected:['Sin conexión','Enciende o conecta el mando a la PC para comprobar la salida.']
    };
      const xboxModel=p=>p.provider==='vibeshine'?'Xbox Series':p.provider==='vigem'?'Xbox 360':'Xbox · XInput';
      const hidden=p=>p.hidden===true&&p.outputStatus==='ready'&&
          ['vigem','vibeshine'].includes(p.provider)&&['xbox','ps'].includes(p.activeOutput);
      const filterMessages={
        restart:'Reinicia Windows para terminar de instalar HidHide.',
        waiting:'HidHide está comprobando la entrada física.',
        missing:'HidHide no está disponible en esta PC.',
        off:'HidHide está desactivado en esta PC.',
        conflict:'Revisa las reglas de HidHide en la PC.',
        error:'HidHide no pudo confirmar el filtro de este mando.'
      };
      function updateFilter(s,state){
        const single=hidden(s)&&s.connected;
        const steam=single&&s.hideStatus==='steam';
        box.classList.toggle('steam132',steam);
        const show=s.connected&&typeof s.hidden==='boolean'&&(single||state==='shared');
        filter.hidden=!show;
        if(!show)return;
        filter.dataset.confirmed=single&&!steam?'yes':'no';
        label(filterTitle,steam?'Excepción de Steam':single?'Entrada única':'Entrada compartida');
        label(filterInfo,steam?'Steam puede detectar el mando físico y el virtual. Para evitar entradas dobles, quita steam.exe de las excepciones de HidHide.':
          single?'HidHide oculta el mando físico a los juegos.':
          Object.hasOwn(filterMessages,s.hideStatus)?filterMessages[s.hideStatus]:
          s.compatibleHide?'El mando físico aún puede estar visible.':'No se pudo identificar una entrada física segura.');
      }
      function updatePlayers(s,rows){
        group.hidden=rows.length<2;
        capacity.hidden=rows.length<=4||!(s.xboxForced||s.output==='xbox'||s.activeOutput==='xbox');
        if(!capacity.hidden)label(capacity,'Los juegos que solo usan XInput admiten hasta 4 mandos. '+
          (s.xboxForced?'La app Xbox exige esta salida.':'Los mandos adicionales pueden usar DualShock 4 en juegos compatibles.'));
        if(group.hidden){
          if(lineup){players.replaceChildren();lineup='';}
          return;
        }
        const list=rows.sort((a,b)=>a.slot-b.slot).map(p=>{
          const status=Object.hasOwn(states,p.outputStatus)?p.outputStatus:'unavailable';
          const ready=status==='ready'||status==='shared'||status==='fallback';
          const family=Object.hasOwn(physical,p.family)?physical[p.family]:'Mando';
          const virtual=status!=='fallback'&&['ps','xbox'].includes(p.activeOutput)&&p.provider!=='none';
          const device=virtual?(p.activeOutput==='ps'?'DualShock 4':xboxModel(p)):family+' físico';
          const muted=virtual&&p.outputNeutral===true&&ready;
          const protectedOutput=hidden(p);
          const steam=protectedOutput&&s.hideStatus==='steam',safe=protectedOutput&&!steam;
          const note=muted?'En pausa':steam?'Revisa Steam':safe?'Entrada única':status==='ready'&&!virtual?'Física':states[status][0];
          return [p.slot,!!p.selected,ready?device:'Sin confirmar',steam?'steam':status,note,safe&&muted];
        });
        const stamp=JSON.stringify(list);
        if(stamp===lineup)return;
        lineup=stamp;
        label(count,list.length+' mandos');
        const items=document.createDocumentFragment();
        for(const [slot,selected,device,status,detail,protectedPause] of list){
          const row=tag(items,'li');row.dataset.state=status;
          const index=tag(row,'b','J'+slot);index.setAttribute('aria-label','Jugador '+slot);
          const name=tag(row,'div');tag(name,'strong',device);
          if(selected){row.setAttribute('aria-current','true');tag(name,'small','Seleccionado');}
          if(protectedPause)tag(name,'small','Entrada única');
          tag(row,'span',detail);
        }
        players.replaceChildren(items);
      }
      return (s,profile,rows)=>{
      const available=Object.hasOwn(policies,s.identity);
      box.hidden=jump.hidden=!available;
      if(!available)return;
      const state=!s.connected?'disconnected':Object.hasOwn(states,s.outputStatus)?s.outputStatus:'unavailable';
      const [short,reason]=states[state];
        updateFilter(s,state);
        updatePlayers(s,rows);
        const xboxName=xboxModel(s);
      const names={xbox:xboxName,ps:'DualShock 4',switch:'Mando físico',auto:'Automática'};
        const isPhysical=state==='fallback'||s.activeOutput==='switch'||(state==='ready'&&(s.activeOutput==='none'||s.provider==='none'));
      muted.hidden=!s.outputNeutral||!['xbox','ps'].includes(s.activeOutput)||!['ready','shared'].includes(state);
      label(muted,'Salida virtual en pausa mientras el menú tiene el foco.');
      const real=state==='disconnected'?'Sin mando':isPhysical?
        (physical[s.family]||'Mando')+' físico':
        (s.activeOutput==='ps'||s.activeOutput==='xbox')?names[s.activeOutput]:'Sin confirmar';
      const xbox=s.xboxForced===true;
      const requested=xbox?names.xbox:Object.hasOwn(names,s.output)?names[s.output]:'Sin confirmar';
      forced.hidden=!xbox;
      label(forced,xbox?'La app Xbox solicita '+xboxName+' y pausa el modo y el perfil manuales. Puedes cambiarlos ahora. Se recuperarán al salir de Xbox.':'');
      label(status,s.connected&&hidden(s)?(s.hideStatus==='steam'?'Revisa Steam':'Entrada única'):short);box.dataset.state=state;jump.dataset.state=state;
      label(context,'Perfil · '+profile);
      label(request,requested);label(current,real);
      label(badge,'Salida · '+(state==='ready'?real:short));
      for(const [id,b] of Object.entries(buttons))pressed(b,s.identity===id);
      buttons.follow.disabled=s.canFollow!==true;
      permission.hidden=s.canFollow===true;
      label(permission,'Para usar Seguir modo, habilita primero la salida virtual en Luma para Windows.');
      const notNintendo=s.connected&&s.family!=='switch'&&(s.mode==='switch'||s.output==='switch'||isPhysical);
      label(note,(xbox?'Al salir de Xbox · '+buttons[s.identity].textContent:policies[s.identity])+(notNintendo?' El modo Nintendo cambia la distribución. Tu mando físico conserva su identidad.':''));
      warn.hidden=!reason;label(warn,xbox&&state==='shared'?'Windows puede ver dos entradas. Selecciona Original y sal de la app Xbox para usar solo el mando físico.':reason);
    };
  }
  function makePad(p,go,write){
    top(p,'Mando',go,8,'Apariencia');
    const grid=tag(p,'div','','layout62'),hero=tag(grid,'article','','glass62 padArt62');
    const name=tag(hero,'strong','','device62'),desc=tag(hero,'small');
    const art=tag(hero,'div','','illustration62');diagram(art);
    const pressure=tag(hero,'div','','pressure62');
    const triggers=['LT','RT'].map(k=>{
      const g=tag(pressure,'div');tag(g,'b',k);const bar=tag(g,'meter');
      bar.min=0;bar.max=100;bar.setAttribute('aria-label','Gatillo '+k);
      return {bar,out:tag(g,'small'),lbl:g.querySelector('b')};
    });
    const chips=tag(hero,'div','','caps62');
    const caps=['Giroscopio','Vibración','Xbox virtual'].map(t=>tag(chips,'span',t));
    const body=tag(grid,'div','','stack62');
    const dist=tag(body,'section','','glass62 dist62');
    tag(dist,'h3','Distribución');
    const modes=modePicker(dist,k=>write('mode:'+k));tag(modes.auto,'span','Auto · Usar el perfil');
    const full=tag(dist,'p');
    const output63=makeOutput63(hero,body,write);
    const profile=tag(body,'section','','glass62 profile62');
    tag(profile,'h3','Perfil de juego');
    const menu=tag(profile,'select');menu.setAttribute('aria-label','Perfil de juego');
    menu.onchange=()=>{const id=menu.value;menu.value=selected;write('profile:'+id);};
    const hint=tag(profile,'p');
    const values=tag(profile,'div','','tune62');
    const output=['Stick izq.','Stick der.','Giro','Inicio gatillo izq.','Inicio gatillo der.'].map(t=>{const d=tag(values,'div');tag(d,'small',t);return tag(d,'strong');});
    const pct=x=>Number.isFinite(x)?Math.round(x)+' %':'—';
    const detail=tag(profile,'p');
    let catalog='',selected='auto';
    return s=>{
      if(!Array.isArray(s?.profiles)||typeof s.connected!=='boolean')throw Error('La PC no devolvió el estado del mando.');
      const lineup=playerRows(s),player=lineup.find(p=>p.selected);
      label(name,s.connected?((player?'Jugador '+player.slot+' · ':'')+(s.device||'Mando conectado')):'Sin mando activo');
      name.classList.toggle('ready62',s.connected);
      const mode=Object.hasOwn(systems,s.mode)?s.mode:'custom';
      const target=s.profiles.find(row=>String(row.id)===String(s.profile))?.name||s.active||'Perfil general';
      label(desc,!s.connected?'Conecta o activa tu mando en la PC.':(systems[mode]||'Personalizado')+' · '+target);
      labels(art,mode,s.order);
      art.classList.toggle('off62',!s.connected);
      triggers.forEach(({bar,out,lbl},i)=>{
        const v=i?s.rt:s.lt,k=(mode==='ps'?['L2','R2']:mode==='switch'?['ZL','ZR']:['LT','RT'])[i];
        label(lbl,k);bar.setAttribute('aria-label','Gatillo '+k);
        bar.value=Number(v)||0;label(out,pct(v));
      });
      pressure.hidden=!s.connected;
      output63(s,target,lineup);
      [s.gyro,s.rumble,!s.identity&&s.virtualOn].forEach((yes,i)=>caps[i].hidden=!yes);
      chips.hidden=!s.connected||caps.every(v=>v.hidden);
      modes.paint(s.override||'auto');
      full.hidden=s.connected&&(!s.override||s.override==='auto');
      label(full,!s.connected?'Puedes preparar los ajustes antes de conectar.':s.override&&s.override!=='auto'?'Se mantiene entre juegos hasta elegir Auto o cerrar Luma.':'Los botones siguen la distribución guardada.');
      const rows=s.profiles.filter(x=>validId(String(x.id))&&x.id!=='auto'&&x.name);
      const signature=JSON.stringify(rows);
      if(catalog!==signature){
        menu.replaceChildren(new Option('Auto · Seguir el juego','auto'));
        for(const row of rows)menu.add(new Option(row.name,row.id));
        catalog=signature;
      }
      selected=String(s.profile??'auto');if(menu.value!==selected)menu.value=selected;
      label(hint,selected==='auto'?'Al cambiar de juego, Luma adapta los ajustes.':'El perfil se mantiene entre juegos hasta elegir Auto o cerrar Luma.');
      detail.hidden=!!s.identity;
      label(detail,s.virtualOn?'Los ajustes de palancas y gatillos se aplican a Xbox virtual.':'Palancas y gatillos requieren activar la salida Xbox virtual en Luma para Windows.');
      [s.left,s.right,s.gyro?s.gyroGain:null,s.triggerL,s.triggerR].forEach((v,j)=>{
        label(output[j],pct(v));output[j].parentElement.hidden=v==null;
      });
    };
  }
  function makeTheme(p,go,write){
    top(p,'Apariencia',go,7,'Mando');
    const local=tag(p,'button','Lectura y movimiento','readingLink129');
    local.onclick=()=>go(4,false,'Lectura y movimiento');
    const grid=tag(p,'div','','layout62');
    const box=tag(grid,'article','','glass62');
    tag(box,'h3','Paleta del sistema');
    tag(box,'p','Se aplica a la biblioteca, tu teléfono y el panel de Luma.');
    const gallery=tag(box,'div','','palettes62');
    const edit=tag(box,'div','','custom62');
    const inks=['Principal','Detalle'].map(t=>{
      const wrap=tag(edit,'label');const input=tag(wrap,'input');
      input.type='color';input.setAttribute('aria-label','Color '+t.toLowerCase());tag(wrap,'span',t);
      input.oninput=()=>{dirty=true;preview();};
      return input;
    });
    const apply=tag(edit,'button','Aplicar');apply.disabled=true;
    apply.onclick=async()=>{
      const next=inks.map(x=>x.value.slice(1)).join(':');
      if(await write('custom:'+next))dirty=false;
      preview();
    };
    const other=tag(grid,'div','','stack62');
    const previewBox=tag(other,'div','','glass62 preview62');
    const active=tag(previewBox,'small');
    const sample=tag(previewBox,'div','','sample62');
    const phase=tag(sample,'div');tag(phase,'strong','Biblioteca');tag(phase,'small','Instalados');
    const launch=tag(sample,'div');const accept=tag(launch,'b');tag(launch,'span','Jugar');
    const back=tag(sample,'div');const cancel=tag(back,'b');tag(back,'span','Volver');
    const icons=tag(other,'section','','glass62');
    tag(icons,'h3','Iconos de los botones');
    tag(icons,'p','Cambia los iconos de la biblioteca sin modificar lo que hacen los botones.');
    const choose=modePicker(icons,k=>write('icons:'+k));
    tag(choose.auto,'span','Sincronizar con el mando');
    const hint=tag(icons,'p');
    let dirty=false,saved=null,record='';
    function preview(){
      if(!saved)return;
      apply.disabled=!dirty;
      sample.style.setProperty('--previewA',inks[0].value);
      sample.style.setProperty('--previewB',inks[1].value);
      label(active,dirty?'Vista previa · Sin guardar':(saved.palettes.find(x=>x.id===saved.id)?.name||'Personalizada')+' · En uso');
    }
    return s=>{
      if(!validTheme(s)||!Array.isArray(s.palettes))throw Error('Actualiza Luma para elegir colores.');
      applyTheme(s);
      if(saved?.id!==s.id||saved?.accent!==s.accent||saved?.secondary!==s.secondary)dirty=false;
      saved=s;
      const signature=JSON.stringify(s.palettes);
      if(record!==signature){
        gallery.replaceChildren();
        for(const item of s.palettes){
          if(!validId(item.id)||!validTheme(item))continue;
          const b=tag(gallery,'button');b.dataset.id=item.id;
          b.style.setProperty('--one',item.accent);b.style.setProperty('--two',item.secondary);b.style.setProperty('--base',item.background);
          const art=tag(b,'i');art.setAttribute('aria-hidden','true');
          drawing(art,'<path d="M-8 56Q45 49 63 22T153 3" stroke-width="32" opacity=".24" stroke="var(--one)"/><path d="M-8 49Q22 3 53 21T153 5" stroke-width="8" opacity=".74" stroke="var(--two)"/><path d="M-8 56Q45 49 63 22T153 3" stroke-width="11" stroke="var(--one)"/><path d="M-8 43Q22 -3 53 15T153 -1" stroke-width=".7" stroke="white"/>','0 0 144 51');
          tag(b,'strong',item.name);glyph(b,'ok');
          b.onclick=()=>write('palette:'+item.id);
        }
        record=signature;
      }
      for(const b of gallery.children)pressed(b,b.dataset.id===s.id);
      if(!dirty){if(inks[0].value!==s.accent.toLowerCase())inks[0].value=s.accent;if(inks[1].value!==s.secondary.toLowerCase())inks[1].value=s.secondary;}
      choose.paint(s.icons);
      const k=Object.hasOwn(keys,s.effective)?s.effective:'xbox';
      label(accept,keys[k][0]);label(cancel,keys[k][1]);
      label(hint,(s.icons==='auto'?'Sincronizado · ':'Iconos fijos · ')+systems[k]);
      preview();
    };
  }
  function stop(){
    if(session){session.stop();session=null;}
  }
  function route({i,view,api,can,go,locked}){
    stop();pressed(toggle,i===7);
    if(i!==7&&i!==8)return;
    const pad=i===7;
    if(!can(pad?64:128)){
      locked('Activa '+(pad?'Control remoto':'Automatizaciones'));
      if(!pad)tag(view,'button','Lectura y movimiento','readingLink129 wide').onclick=()=>go(4,false,'Lectura y movimiento');
      return;
    }
    const card=tag(view,'section','','wide space62');
    const feedback=tag(card,'p','Consultando Windows…','error62');
    feedback.setAttribute('role','status');
    const retry=tag(card,'button','Reintentar');retry.hidden=true;
    const body=tag(card,'div');body.hidden=true;
    const paint=(pad?makePad:makeTheme)(body,go,write);
    let version=0,timer=0,writing=false,mounted=true,paused=false;
    const current=q=>mounted&&card.isConnected&&q===version;
    const visible=()=>!paused&&mounted&&card.isConnected&&!document.hidden&&!document.getElementById('controls').hidden;
    async function read(value=''){
      if(!visible()||writing)return false;
      clearTimeout(timer);
      const q=++version;
      if(value){writing=true;body.inert=true;card.setAttribute('aria-busy','true');}
      try{
        const data=await api(pad?'pad62':'theme62',value,undefined,value?12000:6500);
        if(!current(q))return false;
        if(data?.error||data?.ok===false)throw Error(data.note||'No se pudo aplicar el cambio.');
        paint(data);
        body.hidden=false;retry.hidden=true;feedback.hidden=true;
        return true;
      }catch(e){
        if(!current(q))return false;
        feedback.hidden=false;label(feedback,e.message);retry.hidden=false;
        // Never show stale telemetry or the previous game as live.
        body.hidden=true;
        return false;
      }finally{
        if(current(q)){
          if(value){writing=false;body.inert=false;card.removeAttribute('aria-busy');}
          if(visible())timer=setTimeout(()=>read(),retry.hidden?(pad?700:3000):4500);
        }
      }
    }
    function write(value){return read(value);}
    function resume(){if(visible()&&!writing)read();}
    retry.onclick=resume;
    session={
      busy:()=>writing,stop(){mounted=false;clearTimeout(timer);},
      pause(){paused=true;clearTimeout(timer);if(!writing)version++;},
      // Only /state can restore a suspended screen, after checking its permission.
      sync(){if(paused){paused=false;resume();}}
    };
    resume();
  }
  return {header,shortcuts,route,busy:()=>!!session?.busy(),
    pause(){session?.pause();},
    close(){toggle.hidden=true;document.querySelectorAll('.pickDialog52').forEach(d=>d.close());},
    reset(){this.close();stop();document.documentElement.classList.remove('tone62');document.querySelector('meta[name="theme-color"]').content='#101117';},
    sync(s){
      toggle.hidden=false;
      if(s.theme&&!session?.busy())applyTheme(s.theme);
      session?.sync();
    }
  };
})();
