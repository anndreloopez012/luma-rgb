'use strict';
const Suite=(()=>{
  const el=id=>document.getElementById(id), view=el('suite'), nav=el('nav');
  const pages=['Luces','Monitor','Deck','Juegos','Más','Control'];
  const paths=['M12 3a7 7 0 0 0-4 13v2h8v-2a7 7 0 0 0-4-13ZM9 22h6','M3 12h4l3-8 4 16 3-8h4','M3 3h7v7H3ZM14 3h7v7h-7ZM3 14h7v7H3ZM14 14h7v7h-7Z','M8 6h8q4 0 5 8l1 4q-1 4-6-2H8q-5 6-6 2l1-4q1-8 5-8ZM6 11h4M8 9v4M15 12h.2M18 10h.2','M4 6h16M4 12h16M4 18h16M9 4v4M14 10v4M8 16v4'];
  paths.push('M5 10V8a7 7 0 0 1 14 0v8a7 7 0 0 1-14 0ZM12 5v5');
  const presets={gaming:'Gaming',competitive:'Competitivo',code:'Programación',cinema:'Cine',night:'Nocturno',stream:'Streaming',console:'Consola'};
  const signals={off:'Normal',heat:'Temperatura GPU',mic:'Micrófono',download:'Descarga',battery:'Batería',events:'Eventos del juego',music:'Graves · medios · agudos'};
  // A first QR pairing resets all private state. Keep only the destination
  // requested by a valid PWA shortcut, still subject to the new permissions.
  function destination175(){
    const target=new URLSearchParams(location.search).get('tab');
    return /^[0-8]$/.test(target)?Number(target):2;
  }
  let page=destination175(),access=-1,online={},tick=0,version=0,profile='',stats={},reading=false,edit=false;
  let paused=true,pauseId=0;
  // A handoff contains only the selected game's opaque Moonlight catalogue key.
  // Consume it before QR parsing, then wait for this origin's own session.
  let incoming127='';
  if(page===3&&/^#seguir-pn[0-9a-f]{32}$/.test(location.hash)){
    incoming127=location.hash.slice(8);
    history.replaceState(null,'',location.pathname+location.search);
  }
  const can=bit=>access>=0&&(access&bit)===bit;
  // Local presentation only. Never attach these choices to a paired identity,
  // a Deck export, an automation or a Windows colour profile.
  const readingKey129='luma.reading.129',motion129=matchMedia('(prefers-reduced-motion: reduce)');
  const defaults129=()=>({size:'normal',still:false,contrast:false,art:true,zoom:false});
  const reading129=defaults129();
  try{
    const saved=JSON.parse(localStorage.getItem(readingKey129));
    if(['normal','large','extra'].includes(saved?.size))reading129.size=saved.size;
    for(const k of ['still','contrast','art'])if(typeof saved?.[k]==='boolean')reading129[k]=saved[k];
  }catch{}
  try{reading129.zoom=localStorage.getItem('luma.zoom')==='yes';}catch{}
  function applyReading129(){
    const root=document.documentElement;
    root.dataset.reading129=reading129.size;
    root.classList.toggle('contrast129',reading129.contrast);
    root.classList.toggle('still129',reading129.still||motion129.matches);
    root.classList.toggle('fixedArt129',!reading129.art);
    if(root.classList.contains('still129'))document.getAnimations?.().forEach(a=>a.cancel());
  }
  applyReading129();
  motion129.addEventListener?.('change',()=>{
    applyReading129();
    view.querySelector('.reading129')?.dispatchEvent(new Event('motion129'));
  });
  const node=(parent,tag,text='',cls='')=>{
    const n=document.createElement(tag);n.textContent=text;n.className=cls;parent.append(n);return n;
  };
  function button(parent,text,fn,cls=''){
    const b=node(parent,'button',text,cls);
    b.onclick=async()=>{if(b.disabled)return;b.disabled=true;try{await fn();}catch(e){toast(e.message);}finally{b.disabled=false;}};
    return b;
  }
  function section(title,desc='',wide=false){
    const card=node(view,'section','',wide?'card wide':'card');
    node(card,'h3',title);if(desc)node(card,'p',desc);return card;
  }
  function grid(p){return node(p,'div','','keys');}
  function select(p,items,label){
    const n=node(p,'select');n.setAttribute('aria-label',label);
    for(const [id,name] of Object.entries(items))n.add(new Option(name,id));
    return n;
  }
  function toast(msg){
    const target=el('message');target.textContent=msg;
    clearTimeout(tick);tick=setTimeout(()=>target.textContent='',4200);
  }
  async function api(route,value='',body,deadline=90000){
    if(paused)throw Error('Espera a que Luma vuelva a conectarse.');
    const session=generation60;
    const watch175=route==='library'||route==='events';
    const request175=watch175?++issued175:0;
    const permission175=feedVersion71;
    // Deck shortcuts can be pressed before the first activity poll finishes.
    // Older servers do not return a profile, so they keep their original IDs.
    const game177=route==='review127'||route==='open'&&!namedIds152.includes(value)&&value!=='spotify';
    if(game177){
      if(!shelf175)await api('events','games',undefined,6500);
      if(paused||session!==generation60||permission175!==feedVersion71||!can(2))
        throw Error('La sesión cambió. Selecciona el juego de nuevo.');
      if(shelf175?.profile)value=(shelf175.command||shelf175.profile)+'.'+value;
    }
    const activation177=game177?shelf175?.profile:null;
    const ctrl=new AbortController(),timeout=setTimeout(()=>ctrl.abort(),deadline);
    try{
      const r=await fetch('/'+route,{method:'POST',signal:ctrl.signal,body,redirect:'error',
        headers:{'X-Luma':'3','X-Value':encodeURIComponent(value)},credentials:'same-origin',cache:'no-store'});
      if(session!==generation60)throw Error('Cambió la sesión.');
      if((watch175||game177)&&permission175!==feedVersion71)
        throw Object.assign(Error('La conexión cambió. Comprueba la biblioteca.'),{superseded175:true});
      if(r.status===401){
        if(!paused)unpaired();
        throw Error('Vuelve a vincular este teléfono.');
      }
      if(r.status===403&&route==='wake')forgetWake();
      if(game177&&r.status===409){
        // Do not silently retry a launch or an installation for another player.
        lastPoll71=0;pollFeed71();
        throw Error('Cambió la partida o el jugador. Elige el juego de nuevo.');
      }
      if(r.status===423&&(route==='mouse'||route==='type')){
        const reason=await r.json();
        throw Error(reason.input120==='focus'?'Selecciona otra ventana. Los permisos de Luma solo se cambian en la PC.':'Windows bloqueó la entrada. Selecciona una ventana sin privilegios de administrador.');
      }
      if(r.status===404||r.status===405||r.status===403&&((route==='health'&&can(1))||(route==='events'&&can(2))))throw Object.assign(Error('Función no disponible en esta versión de Luma.'),{unsupported:true});
      if(!r.ok)throw Error(r.status===409?'conflict':r.status===413?'El Deck excede el tamaño permitido. Exporta un panel y libera espacio.':r.status===403?'Revisa los permisos en la PC.':r.status===429?'Espera un momento.':'Acción cancelada o función no disponible en esta PC.');
      const result=await r.json();
      if(session!==generation60)throw Error('Cambió la sesión.');
      if(game177&&(activation177!==shelf175?.profile||permission175!==feedVersion71))
        throw Error('Cambió el jugador. Comprueba la partida en la PC.');
      if(watch175&&(permission175!==feedVersion71||!can(2)||!syncShelf175(result,request175,route)))
        throw Object.assign(Error('La biblioteca está cambiando. Vuelve a intentarlo.'),{superseded175:true});
      return result;
    }catch(e){if(e instanceof TypeError||e.name==='AbortError')throw Error('Sin respuesta de la PC.');throw e;}
    finally{clearTimeout(timeout);}
  }
  async function run(route,value=''){
    const r=await api(route,value);if(r.note)toast(r.note);return r;
  }
  function locked(title){
    const box=section(title,'Desde Luma en Windows abre Conectar móvil, selecciona este teléfono y pulsa Permisos. Activa solo lo que quieras usar.',true);
    node(box,'small','Los ajustes se actualizan automáticamente.');
  }
  function go(i,internal=false,expand=''){
    if(page===6&&!internal&&window.leave52&&!window.leave52())return;
    if(edit&&saving)return toast('Espera a que termine el guardado.');
    if(edit&&!internal&&past60.length&&!confirm(durable60?'¿Salir del editor y conservar el borrador en este dispositivo?':'¿Salir del editor y mantener el borrador solo en esta sesión?'))return;
    if(edit)clearHistory60();
    if(edit){cancel59?.();draft=null;override='';moving=-1;}
    if(page!==i){padPage=0;clearTimeout(tick);el('message').textContent='';}
    document.querySelectorAll('dialog.sheet,.pickDialog52').forEach(d=>d.close());
    closeCovers71?.();closeCovers71=null;
    document.body.dataset.page=i;
    if(!internal&&page!==i)history.replaceState(null,'','/?tab='+i);
    page=i;version++;edit=false;
    for(const b of nav.children){
      const target=Number(b.dataset.page);
      b.setAttribute('aria-current',i===target?'page':'false');
      b.classList.toggle('child115',target===4&&i>5);
    }
    // Hide light-only shortcuts on navigation, before the next state poll.
    if(i!==0){el('lightActions').hidden=true;el('lightActions').replaceChildren();}
    el('controls').classList.toggle('sub',i!==0);view.hidden=i===0;view.replaceChildren();
    if(i===0){
      el('levelPresets').replaceChildren();
      for(const value of [15,40,70,100])button(el('levelPresets'),value+' %',()=>send('brightness',value));
      const actions=el('lightActions');actions.replaceChildren();
      button(actions,'Gabinete y periféricos',()=>go(6));
      if(can(128)){
        button(actions,'Modos',()=>go(4,false,'Modos inteligentes'));
        button(actions,'Luz reactiva',()=>go(4,false,'Luz reactiva'));
      }
      if(can(4))button(actions,'Mezclador',mixer);
      actions.hidden=!actions.childElementCount;
    }
    Pad62.route({i,view,api,button,node,select,can,toast,go,locked});
    if(i===1){if(can(1))monitor();else locked('Activa Estadísticas');}
    if(i===2)deck();
    if(i===5)remote51();
    hardware511.setAttribute('aria-pressed',i===6);
    if(i===6)window.Studio52({view,api,button,node,select,online,can,inventory:inventory511,toast,go,mixer});
    if(i===3){if(can(2))games();else locked('Activa Juegos y ventanas');}
    if(i===4)equipment115(expand);
    if(!view.hidden&&view.animate&&!document.documentElement.classList.contains('still129')){
      view.animate([{opacity:.58,transform:'translateY(5px)'},{opacity:1,transform:'none'}],{duration:180,easing:'ease-out'});
    }
    window.scrollTo(0,0);
    poll();
  }
  // Page numbers remain stable in shortcuts, widget actions and ?tab= bookmarks.
  let activeGroup115=0;
  const order115=[2,3,5,0,1,4];
  function navigationIcon115(host,path){
    const ns='http://www.w3.org/2000/svg',s=document.createElementNS(ns,'svg'),p=document.createElementNS(ns,'path');
    s.setAttribute('viewBox','0 0 24 24');s.setAttribute('aria-hidden','true');
    p.setAttribute('d',path);s.append(p);host.prepend(s);
  }
  function equipment115(expand){
    if(can(128))modes4();
    tools();
    const groups=[...view.children];
    const hub=node(view,'div','','equipment115 wide');
    const intro=node(hub,'section','','more42');
    const top=node(intro,'div','','head115');
    node(top,'h2','Mi equipo','heading42');
    const field=node(top,'div','','search115');
    navigationIcon115(field,'M16 16l5 5M18 10a7.5 7.5 0 1 1-15 0 7.5 7.5 0 0 1 15 0Z');
    const search=node(field,'input');search.type='search';search.placeholder='Buscar un ajuste';
    search.setAttribute('aria-label',search.placeholder);search.autocomplete='off';search.spellcheck=false;
    const shortcuts=Pad62.shortcuts(intro,go,can,mixer);
    const gestures=node(intro,'details','','tips156');
    const guide=node(gestures,'summary','Gestos de navegación');
    navigationIcon115(guide,'M9 13V5a2 2 0 0 1 4 0v6m0-3h2a1 1 0 0 1 1 1v2m0-2h2a1 1 0 0 1 1 1v2m0-1q3 0 2 5l-2 5h-9l-6-7q-1-4 3-2l2 2M2 6h4M4 4 2 6l2 2');
    for(const [label,hint] of [
      ['Cambiar de sección','Desliza por los iconos y suelta en el que quieras abrir.'],
      ['Avanzar y volver','Desliza a los lados por un espacio libre. En Deck y Control usa la barra para no activar botones.'],
      ['Cerrar un panel','En los paneles de consulta y las listas, desliza el título hacia abajo.'],
      ['Volver arriba','Toca el icono de la sección que ya tienes abierta.']
    ]){
      const line=node(gestures,'p');
      node(line,'strong',label);
      node(line,'span',hint);
    }
    const area=node(hub,'div','','library115');
    const filters=node(area,'div','','filters115');
    filters.setAttribute('role','group');filters.setAttribute('aria-label','Grupo de ajustes');
    const count=node(area,'p','','results115');count.setAttribute('role','status');
    const quick=node(area,'div','','quick115');
    const aliases=['iluminación color led rgb brillo efecto','estado cpu gpu temperatura actividad rendimiento diagnóstico historial','panel editar widgets botones aplicaciones','biblioteca favoritos tiendas abrir juegos ventanas steam playnite','','mouse raton teclado escribir control remoto gestos touchpad'];
    for(const id of order115.filter(i=>i!==4)){
      const b=button(quick,pages[id],()=>go(id));b.dataset.keywords=aliases[id];
      navigationIcon115(b,paths[id]);
    }
    const categories=['Juego','Compartir','Equipo','Luma'];
    const headings=['Modos y automatización','Archivos y portapapeles',can(16)&&can(32)?'Pantalla y energía':can(16)?'Pantalla':'Energía','Aplicación y preferencias'];
    const meta={
      'Modos inteligentes':[0,2,'Elige un ambiente','escenas automático cine gaming noche'],
      'Luz reactiva':[0,0,'Música, temperatura y eventos','audio sincronizar luces led'],
      'Al entrar en un juego':[0,6,'Iluminación automática','regla perfil automatización juegos'],
      'Archivos y capturas':[1,9,'Enviar y recibir','transferencia imagen foto'],
      'Texto y enlaces':[1,10,'Portapapeles compartido','pegar copiar url'],
      'Monitor principal':[2,11,'Resolución, frecuencia y brillo','pantalla refresco hz'],
      'Energía':[2,12,'Encender, suspender y apagar','encendido remoto wake wol reiniciar apagado temporizador'],
      'Configuración':[3,7,'Guarda tus ajustes y perfiles','copia respaldo backup','Copia de seguridad'],
      'Lectura y movimiento':[3,2,'Texto, animaciones y contraste','letra fuente tamaño zoom accesibilidad colores portada carátula reflejo animación'],
      'Este dispositivo':[3,5,'Permisos, instalación y sesión','actualizar salir teléfono desconectar']
    };
    const controls=new Map(),tools115=[];
    for(const g of groups){
      const h=g.querySelector('h3');if(!h)continue;
      const name=h.textContent;
      const [category,icon,hint,tags,display=name]=meta[name]||[3,2,'Permisos y ajustes',''];
      if(!controls.has(category)){
        const wrap=node(area,'section','','group42');
        const b=button(filters,categories[category],()=>choose(category));
        b.setAttribute('aria-controls',wrap.id='group115-'+category);
        node(wrap,'h4',headings[category]);controls.set(category,{b,wrap});
      }
      const {wrap}=controls.get(category);
      const d=node(wrap,'details','','tool');d.dataset.section=String(category);
      const summary=node(d,'summary');mark55(summary,icon);
      const title=node(summary,'div');node(title,'strong',display);node(title,'small',hint);
      h.remove();d.append(g);tools115.push(d);
      d.dataset.keywords=[categories[category],headings[category],name,tags].join(' ');
      d.ontoggle=()=>{
        if(!d.open)return;
        for(const other of tools115)if(other!==d)other.open=false;
        requestAnimationFrame(()=>{
          if(d.isConnected&&d.open&&d.getBoundingClientRect().bottom>innerHeight-100)d.scrollIntoView({block:'start'});
        });
      };
      if(expand===name){activeGroup115=category;d.open=true;}
    }
    function choose(category){
      activeGroup115=category;
      for(const [i,{wrap,b}] of controls){
        wrap.hidden=i!==category;b.setAttribute('aria-pressed',String(!wrap.hidden));
        if(wrap.hidden)wrap.querySelectorAll('details[open]').forEach(d=>d.open=false);
      }
    }
    const empty=node(area,'div','','empty115');
    node(empty,'strong','Sin coincidencias');
    node(empty,'p','Prueba otra palabra o revisa los permisos en Windows.');
    button(empty,'Mostrar ajustes',()=>{search.value='';filter();});
    const normalize=t=>t.normalize('NFD').replace(/[\u0300-\u036f]/g,'').toLowerCase();
    function filter(){
      const q=normalize(search.value.trim()).split(/\s+/).filter(Boolean);
      const matches=b=>{
        const text=normalize(b.textContent+' '+b.dataset.keywords);
        return q.every(term=>text.includes(term));
      };
      let n=0;
      for(const b of [...shortcuts.children,...quick.children,...tools115]){
        b.hidden=b.parentElement===quick&&!q.length||!matches(b);
        if(!b.hidden)n++;
      }
      for(const list of [quick,shortcuts])list.hidden=[...list.children].every(b=>b.hidden);
      gestures.hidden=!!q.length;
      filters.hidden=!!q.length||controls.size===1;
      count.hidden=!q.length||n===0;empty.hidden=n>0;
      count.textContent=n===1?'1 coincidencia':n+' coincidencias';
      if(!q.length)choose(controls.has(activeGroup115)?activeGroup115:controls.keys().next().value);
      else for(const {wrap} of controls.values())wrap.hidden=!wrap.querySelector('details:not([hidden])');
    }
    search.oninput=filter;
    search.onkeydown=e=>{
      if(e.key==='Escape'&&search.value){e.preventDefault();search.value='';filter();}
      if(e.key==='Enter'&&!count.hidden){
        e.preventDefault();search.blur();
        const found=hub.querySelector('.jumps62 button:not([hidden]),.quick115 button:not([hidden]),details:not([hidden]) summary');
        found?.focus({preventScroll:true});found?.scrollIntoView({block:'nearest'});
      }
    };
    filter();
  }
  for(const id of order115){
    const b=button(nav,pages[id],()=>{
      // Reselecting a tab must not discard edits, reset the keyboard or send a second request.
      if(id!==page)return go(id);
      window.scrollTo({top:0,behavior:document.documentElement.classList.contains('still129')?'auto':'smooth'});
    });b.dataset.page=id;
    b.setAttribute('aria-label',pages[id]);
    navigationIcon115(b,paths[id]);
  }
  const metrics={fps:['FPS',''],low:['1 % low',' FPS'],cpu:['CPU',' %'],gpu:['GPU',' %'],cpuTemp:['CPU',' °C'],gpuTemp:['GPU',' °C'],ram:['RAM',' GB'],vram:['VRAM',' GB'],watts:['Potencia GPU',' W'],cpuPower:['Potencia CPU',' W'],fan:['Ventilador GPU',' %'],rpm:['Ventilador',' RPM'],pump:['Bomba',' RPM'],ping:['Red del juego',' ms'],rtt:['Móvil ↔ PC',' ms'],down:['Bajada',' Mbps'],up:['Subida',' Mbps'],download:['Descarga',' %']};
  Object.assign(metrics,{frameMs:['Fotograma',' ms'],batteryPc:['Batería PC',' %'],minutesPc:['Autonomía',' min']});
  let activeReport=0;
  const chartSamples=[];
  function tabs42(parent,labels,onChange,active=0){
    const bar=node(parent,'div','','sections42 wide');
    labels.forEach((label,i)=>{
      button(bar,label,()=>{
        [...bar.children].forEach((x,j)=>x.setAttribute('aria-pressed',i===j));
        onChange(i);
      }).setAttribute('aria-pressed',active===i);
    });
    return bar;
  }
  Pad62.header(go);
  const hardware511=button(document.querySelector('header'),'Periféricos',()=>go(6),'device511');
  hardware511.setAttribute('aria-label','Periféricos y componentes');
  navigationIcon115(hardware511,'M3 5h18v13H3zM7 9h.5M11 9h.5M15 9h.5M17 13H7');
  hardware511.hidden=true;
  // Keep notices local to this authorized session. The first response is a
  // watermark so an existing library cannot generate a burst of old alerts.
  const eventKind71={
    available:['Biblioteca',6],install:['Instalación',9],achievement:['Logro',1],friend:['Amigos',10],play:['Partida',6]
  };
  let feed71=[],known71=new Set(),eventBase71=false,polling71=false,feedVersion71=0,unread71=0,lastPoll71=0;
  let supported71=null,silence71=false;
  const alert71=button(el('controls'),'',openFeed71,'eventPopup71');
  alert71.setAttribute('aria-live','polite');alert71.hidden=true;
  let hideAlert71;
  // One memory-only generation per player activation, never a player name
  // or login. Library and events may arrive in either order on slow networks.
  let issued175=0,shelf175=null;
  function receive175(previous,data,request){
    if(data?.profile175==null&&data?.revision175==null)
      return previous?.profile?null:{profile:'',revision:0,request};
    const profile=data?.profile175,revision=data?.revision175,command=data?.command179;
    if(typeof profile!=='string'||!/^[a-f0-9]{32}$/.test(profile)||
        command!==undefined&&(typeof command!=='string'||!/^[a-f0-9]{32}$/.test(command))||
        !Number.isSafeInteger(revision)||revision<1)return null;
    if(previous){
      if(profile!==previous.profile&&request<=previous.request)return null;
      if(profile===previous.profile&&revision<previous.revision)return null;
      if(profile===previous.profile&&previous.command&&(!command||
          command!==previous.command&&revision===previous.revision&&request<=previous.request))return null;
    }
    return {profile,revision,command,request:Math.max(previous?.request||0,request)};
  }
  function syncShelf175(data,request,route){
    const next=receive175(shelf175,data,request);
    if(!next)return false;
    const changed=shelf175&&next.profile!==shelf175.profile;
    shelf175=next;
    if(changed){
      // Keep pairing, mute, local favorites, Deck drafts and game links.
      forgetNotices175();feedLabels71();
      aliases152.clear();named152=active152=null;
      stop5();eraseArt102();
      clearTimeout(tick);el('message').textContent='';
      document.querySelectorAll('dialog.link152[open],dialog.choosePanel100[open]').forEach(d=>d.close());
      if(page===2&&!edit&&!saving&&!running5)renderDeck();
      if(page===3)view.querySelector('.resume127')?.dispatchEvent(new CustomEvent('player175',{detail:route}));
    }
    return true;
  }
  function clearFeed71(){
    feedVersion71++;lastPoll71=0;supported71=null;polling71=false;silence71=false;
    shelf175=null;forgetNotices175();
  }
  function forgetNotices175(){
    clearTimeout(hideAlert71);
    eventBase71=false;known71.clear();feed71=[];unread71=0;
    activity100=[];stream100=null;stale100=false;
    document.querySelectorAll("dialog.console100[open]").forEach(d=>d.close());
    alert71.hidden=true;alert71.replaceChildren();
    document.querySelector('dialog.feed71[open]')?.close();
  }
  function feedLabels71(){
    document.querySelectorAll('button.alertCount71').forEach(b=>{
      b.textContent='Avisos'+(unread71?' · '+unread71:'');
      b.classList.toggle('pending71',unread71>0);
    });
  }
  function feedButton71(host){
    if(can(2)){button(host,'Avisos',openFeed71,'alertCount71');feedLabels71();}
  }
  function openFeed71(){
    if(!can(2)||paused)return;
    alert71.hidden=true;
    const d=sheet('Avisos');d.classList.add('feed71');
    node(d,'p','Recibe los eventos nuevos de la PC mientras Luma está en primer plano.');
    const controls=node(d,'div','','controlRow71');
    const mute=button(controls,'',()=>{silence71=!silence71;draw();});
    const clear=button(controls,'Vaciar',()=>{feed71=[];draw();});
    const list=node(d,'div','','checkList71');
    function draw(){
      unread71=0;feedLabels71();list.replaceChildren();
      clear.disabled=feed71.length===0;
      mute.textContent=silence71?'Mostrar avisos':'Silenciar avisos';
      mute.setAttribute('aria-pressed',String(silence71));
      if(!feed71.length)node(list,'small',supported71===false?'Los avisos requieren una versión compatible de Luma en la PC.':'Aquí verás partidas, instalaciones, amigos y logros que comunique tu biblioteca.');
      for(const ev of feed71){
        const row=node(list,'div','','eventRow71');
        mark55(row,eventKind71[ev.kind][1]);
        const body=node(row,'div');
        const time=Date.parse(ev.utc);
        node(body,'small',eventKind71[ev.kind][0]+(Number.isFinite(time)?' · '+new Date(time).toLocaleString('es',{hour:'2-digit',minute:'2-digit'}):''));
        node(body,'strong',ev.title);
      }
    }
    d.addEventListener('notice71',draw);draw();pollFeed71();
  }
  async function pollFeed71(){
    if(paused||!can(2)||document.hidden||polling71||supported71===false||Date.now()-lastPoll71<4500)return;
    const session=feedVersion71;
    polling71=true;lastPoll71=Date.now();
    try{
      const data=await api('events',page===3||page===2?'games':'',undefined,6500);
      if(session!==feedVersion71||!can(2)||paused||document.hidden)return;
      if(!Array.isArray(data?.events)){
        supported71=false;stale100=false;stream100=null;activity100=[];updateConsole100();
        document.querySelector('dialog.feed71[open]')?.dispatchEvent(new Event('notice71'));return;
      }
      supported71=true;readEvents100(data);context152(data);
      if(page===3&&typeof data.playing127==='string'&&Array.isArray(data.transfers)){
        view.querySelector('.resume127')?.dispatchEvent(new CustomEvent('activity127',{detail:data}));
      }
      const fresh=[];
      for(const e of data.events.slice(0,180)){
        if(!e||!Object.hasOwn(eventKind71,e.kind)||!['string','number'].includes(typeof e.id)||typeof e.title!=='string')continue;
        const id=e.kind+'-'+String(e.id);
        if(known71.has(id))continue;
        known71.add(id);
        if(eventBase71)fresh.push({title:e.title.slice(0,230),kind:e.kind,utc:e.utc});
      }
      eventBase71=true;
      if(known71.size>600)known71=new Set([...known71].slice(-450));
      if(!fresh.length)return;
      feed71=[...fresh,...feed71].sort((a,b)=>(Date.parse(b.utc)||0)-(Date.parse(a.utc)||0)).slice(0,40);
      unread71=Math.min(feed71.length,unread71+fresh.length);
      const drawer=document.querySelector('dialog.feed71[open]');
      if(drawer)drawer.dispatchEvent(new Event('notice71'));
      else{
        feedLabels71();
        if(!silence71&&!edit&&!document.querySelector('dialog[open]')&&page!==5){
          alert71.replaceChildren();mark55(alert71,eventKind71[feed71[0].kind][1]);
          const body=node(alert71,'span');
          node(body,'small',fresh.length>1?fresh.length+' avisos nuevos':eventKind71[feed71[0].kind][0]);
          node(body,'strong',feed71[0].title);
          alert71.hidden=false;clearTimeout(hideAlert71);
          hideAlert71=setTimeout(()=>{alert71.hidden=true;},5500);
        }
      }
    }catch(e){
      if(session===feedVersion71&&!e.unsupported&&!e.superseded175){stale100=true;updateConsole100();}
      if(session===feedVersion71&&e.unsupported){
        supported71=false;stale100=false;stream100=null;activity100=[];updateConsole100();document.querySelector('dialog.feed71[open]')?.dispatchEvent(new Event('notice71'));
      }
    }finally{if(session===feedVersion71)polling71=false;}
  }
  // Health is read on demand, never as part of the normal telemetry loop.
  function health71(){
    if(!can(1)||paused)return;
    const d=sheet('Centro de diagnóstico');d.classList.add('health71');
    const top=node(d,'div','','status71');
    const ring=node(top,'div','','ring71');
    const side=node(top,'div');const summary=node(side,'strong');const time=node(side,'small');
    const list=node(d,'div','','checkList71');
    const controls=node(d,'div','','controlRow71');
    const refresh=button(controls,'Reanalizar',check,'primary');
    button(controls,'Inventario',inventory511);
    summary.setAttribute('role','status');
    async function check(){
      if(!can(1)||paused||!d.open)return;
      refresh.disabled=true;
      summary.textContent='Comprobando la PC…';time.textContent='Solo lectura';
      ring.textContent='…';ring.style.setProperty('--arc','0%');
      try{
        const report=await api('health','',undefined,14000);
        if(!d.open||paused||!can(1))return;
        if(!Array.isArray(report?.checks)||!report.checks.length)throw Object.assign(Error(),{unsupported:true});
        const checks=report.checks.filter(c=>c&&typeof c.name==='string').slice(0,60);
        const good=checks.filter(c=>c.state==='ok').length,review=checks.filter(c=>c.state==='attention').length;
        ring.textContent=good+'/'+checks.length;
        ring.style.setProperty('--arc',(100*good/Math.max(1,checks.length))+'%');
        summary.textContent=review?(review===1?'1 punto para revisar':review+' puntos para revisar'):good===checks.length?'Todo listo':'Sin alertas activas';
        time.textContent='Luma '+(report.version||'')+' · '+new Date().toLocaleTimeString();
        const order={attention:0,ok:1,idle:2};
        list.replaceChildren();
        for(const c of checks.sort((a,b)=>(order[a.state]??2)-(order[b.state]??2))){
          const kind=Object.hasOwn(order,c.state)?c.state:'idle';
          const row=node(list,'div','','healthRow71');row.dataset.state=kind;
          const name=node(row,'div');node(name,'strong',c.name);
          node(name,'small',{ok:'Listo',attention:'Revisar',idle:'En espera'}[kind]);
          if(c.detail)node(row,'p',c.detail);
        }
      }catch(e){
        if(!d.open)return;
        summary.textContent=e.unsupported?'Actualiza Luma en la PC':'Sin diagnóstico';
        time.textContent=e.unsupported?'El monitor sigue disponible.':e.message;
        ring.textContent='—';list.replaceChildren();
      }finally{refresh.disabled=false;}
    }
    check();
  }
  function quick71(host,includeHosts=false){
    const bar=node(host,'div','','controlRow71 wide');
    if(can(1))button(bar,'Diagnóstico',health71,'healthBtn71');
    feedButton71(bar);
    if(includeHosts)button(bar,'Mis equipos',hostSheet71);
    if(!bar.childElementCount)bar.remove();
  }
  async function inventory511(){
    const d=sheet('Mi equipo');d.classList.add('inventory511');
    if(!can(1)){node(d,'p','Para ver el equipo, autoriza Estadísticas en Conectar móvil de Windows.');return;}
    const note=node(d,'p','Consultando dispositivos en Windows…');
    const list=node(d,'div');
    let request=0,previous='';
    const draw=async()=>{
      const epoch=++request;
      try{
        const devices=await api('inventory');
        if(epoch!==request||!d.open||!can(1))return;
        if(!Array.isArray(devices))throw Error('Actualiza Luma en la PC.');
        const text=JSON.stringify(devices);
        if(text===previous)return;
        const expanded=new Map([...list.querySelectorAll('details')].map(el=>[el.dataset.group,el.open]));
        const y=d.scrollTop,focus=document.activeElement?.closest('details')?.dataset.group;
        const groups=new Map();
        for(const item of devices){
          if(!groups.has(item.group))groups.set(item.group,[]);
          groups.get(item.group).push(item);
        }
        const block=document.createDocumentFragment();
        let selected=null;
        for(const [name,entries] of groups){
          const part=node(block,'details');
          part.dataset.group=name;
          part.open=expanded.get(name)??['Iluminación','Componentes','Entrada'].includes(name);
          const head=node(part,'summary',name);node(head,'small',String(entries.length));
          if(name===focus)selected=head;
          for(const item of entries){
            const row=node(part,'div');
            node(row,'strong',item.name);node(row,'small',item.detail);
          }
        }
        if(!devices.length)node(block,'p','Windows está preparando el inventario.');
        previous=text;
        list.replaceChildren(block);
        if(selected)selected.focus({preventScroll:true});d.scrollTop=y;
        note.textContent='Detección automática · '+devices.length+' referencias · × agrupa interfaces';
      }catch(e){if(epoch===request){previous='';note.textContent=e.message;}}
    };
    d.addEventListener('hardware66',draw);
    button(d,'Volver a consultar',draw,'primary');
    await draw();
  }
  // Motivos de línea compartidos con el panel de Windows.
  function mark55(parent,index){
    const paths=[
      'M12 31v4m5-12v20m5-25v29m5-21v12m5-24v36m5-29v22m5-16v10m5-14v18m5-11v4',
      'M15 22l17-10 17 10v20L32 52 15 42z M15 22l17 10 17-10M32 32v20',
      'M14 21h36M14 32h36M14 43h36 M20 17v8m21 3v8m-14 3v8',
      'M36 27a12 12 0 1 0 0 .1M44 32a12 12 0 1 0 0 .1M52 37a12 12 0 1 0 0 .1',
      'M13 21h38v21H13zM19 28h1m7 0h1m7 0h1m7 0h1M22 36h20',
      'M22 12H42Q45 12 45 16V48Q45 52 41 52H23Q19 52 19 48V16Q19 12 22 12ZM24 29q8-8 16 0m-12 5q4-4 8 0M32 39h.2',
      'M13 27Q16 16 26 20Q32 22 38 20Q48 16 51 27L55 42Q54 51 44 42L39 37H25L20 42Q10 51 9 42ZM18 29h10m-5-5v10m17-3h.5m4.5-5h.5',
      'M13 24a19 19 0 1 1 1 18M11 15v10h10M32 20v13l9 6',
      'M15 15h13v13H15zM36 15h13v13H36zM15 36h13v13H15zM36 36h13v13H36z',
      'M14 18h13l4 5h19v22H14ZM32 28v12m-5-5 5 5 5-5',
      'M24 35l16-6M22 39l17 6M17 36a5 5 0 1 0 .1 0M45 19a5 5 0 1 0 .1 0M44 42a5 5 0 1 0 .1 0',
      'M13 17h38v25H13ZM32 42v6M23 48h18',
      'M32 13v20M21 20a18 18 0 1 0 22 0',
      'M17 12l32 19-15 3 8 14-8 4-8-15-9 10Z',
      'M30 23a7 7 0 1 1-14 0a7 7 0 1 1 14 0M9 46q1-12 14-12t14 12M37 17a7 7 0 0 1 0 14M42 35q10 1 11 11',
      'M21 15h22v9q0 11-11 13q-11-2-11-13ZM21 18h-7q0 12 8 12M43 18h7q0 12-8 12M32 37v10M23 48h18',
      'M14 27V15h36v29H35M14 36q8 0 8 8M14 29q15 0 15 15M14 43h1M31 23l9 5-9 5Z'
    ];
    const ns='http://www.w3.org/2000/svg',svg=document.createElementNS(ns,'svg');
    svg.setAttribute('class','mark55');svg.setAttribute('viewBox','0 0 64 64');svg.setAttribute('aria-hidden','true');
    const path=d=>{const p=document.createElementNS(ns,'path');p.setAttribute('d',d);svg.append(p);};
    path('M32 2a30 30 0 1 1-22 51');path(paths[index]||paths[0]);parent.prepend(svg);
    return svg;
  }
  function metric71(id){
    if(!can(1))return;
    const [title,unit]=metrics[id];
    const d=sheet(({cpu:'Uso de CPU',gpu:'Uso de GPU',cpuTemp:'Temp. CPU',gpuTemp:'Temp. GPU',ram:'Memoria RAM',vram:'Memoria gráfica'})[id]||title);
    d.classList.add('metric71');
    const panel=node(d,'div','','chart71 wide58');
    const state=node(panel,'small');
    const reading=node(panel,'strong');
    const note=node(d,'p');
    const hints={fps:'FPS y 1 % low requieren un juego y una fuente de fotogramas como RTSS o el complemento local.',
      frameMs:'Tiempo medio estimado por fotograma a partir de los FPS disponibles.',
      batteryPc:'Nivel de batería del equipo Windows vinculado.',
      minutesPc:'Autonomía estimada por Windows. Puede variar al cambiar la carga de trabajo.',
      cpuTemp:'Para la temperatura del procesador necesitas un sensor de CPU compatible.',
      cpuPower:'Potencia informada por el sensor del procesador.',pump:'Requiere una lectura de RPM identificada como bomba.',
      rpm:'Última lectura disponible de un ventilador del sistema.',download:'Progreso de la descarga activa de Steam.',
      ping:'Medición comunicada por un complemento del juego.',rtt:'Tiempo de respuesta de la consulta de estadísticas a la PC. Es independiente del ping del juego.'};
    const explain=hints[id]||(id==='low'?hints.fps:'Las lecturas dependen de las funciones de tu equipo y de sus controladores.');
    const tip=node(d,'small',explain);
    const show=()=>{
      if(!d.open||!can(1))return;
      const v=stats[id],series=trends57.get(id)||[];
      reading.textContent=v==null?'Sin datos':v+unit;
      state.textContent=stale60()?'ÚLTIMA LECTURA':v==null?'SIN SEÑAL':'EN VIVO';
      note.textContent=series.length?'Mín. '+Math.min(...series)+unit+'   ·   Máx. '+Math.max(...series)+unit+'   ·   '+series.length+' muestras':'Esperando lecturas de la PC.';
      graph57(panel,id);
      tip.hidden=v!=null&&!hints[id]&&id!=='low';
    };
    show();const timer=setInterval(show,1200);
    d.addEventListener('close',()=>clearInterval(timer),{once:true});
  }
  function monitor(){
    const top71=node(view,'div','','monitorHeading71 wide');
    node(top71,'h2','Rendimiento','heading42');quick71(top71);
    tabs42(view,['Resumen','Sensores','Sesiones'],i=>{activeReport=i;draw();},activeReport);
    const top=section('','',true);top.id='gameInfo';
    top.querySelector('h3').remove();
    const name=node(top,'div','','row');
    const left=node(name,'div');
    node(left,'small','AHORA','eyebrow42');node(left,'strong','','big').id='sessionTitle';
    node(name,'span','','sessionTime').id='playTime';
    node(top,'p').id='padLine';node(top,'small').id='stamp60';mark55(top,6);
    const chart=section('Actividad','',true);chart.id='loadChart';
    const legend=node(chart,'div','','legend42');
    node(legend,'span','CPU');node(legend,'span','GPU');
    const svg=document.createElementNS('http://www.w3.org/2000/svg','svg');
    svg.setAttribute('viewBox','0 0 320 88');svg.setAttribute('preserveAspectRatio','none');svg.setAttribute('aria-label','Uso reciente de CPU y GPU en porcentaje');
    chart.append(svg);
    for(const c of ['#b9a1ff','#5ce2c3']){
      const path=document.createElementNS(svg.namespaceURI,'path');path.setAttribute('stroke',c);
      path.setAttribute('vector-effect','non-scaling-stroke');svg.append(path);
      const tip=document.createElementNS(svg.namespaceURI,'circle');
      tip.setAttribute('fill',c);tip.setAttribute('r',2);svg.append(tip);
    }
    node(chart,'small','Recogiendo muestras…').id='chartCaption';
    const area=node(view,'div','','tiles wide');area.id='liveTiles';
    for(const [id,v] of Object.entries(metrics)){
      const box=node(area,'div','','card meter');box.id='metric-'+id;
      box.tabIndex=0;box.setAttribute('role','button');box.onclick=()=>metric71(id);
      box.onkeydown=e=>{if(e.key==='Enter'||e.key===' '){e.preventDefault();metric71(id);}};
      node(box,'small',({cpuTemp:'Temp. CPU',gpuTemp:'Temp. GPU',cpu:'Uso de CPU',gpu:'Uso de GPU',ram:'Memoria RAM',vram:'Memoria gráfica'})[id]||v[0]);
      node(box,'strong','—');node(box,'i');mark55(box,/fps|low/.test(id)?6:/Temp/.test(id)?3:/rpm|pump|fan/.test(id)?7:/up|down|rtt|ping/.test(id)?2:0);
    }
    section('Diagnóstico','',true).id='advice';
    section('Últimas sesiones','',true).id='history';
    draw();
  }
  function draw(){
    if(!el('gameInfo'))return;
    const s=stats;
    el('sessionTitle').textContent=s.gameLabel||s.title||'Escritorio';
    el('playTime').textContent=s.title&&s.time?s.time:'En vivo';
    el('padLine').textContent='Mando · '+(s.pad||'Consultando…')+(s.timer?' · Apagado en '+Math.ceil(s.timer/60)+' min':'');
    if(s.batteryPc!=null)el('padLine').textContent+=' · '+(s.acPc?'Conectado':'Batería')+' '+s.batteryPc+' %'+(!s.acPc&&s.minutesPc>0?' · ~'+s.minutesPc+' min':'');
    el('loadChart').hidden=activeReport!==0;
    el('advice').hidden=activeReport!==1;el('history').hidden=activeReport!==2;
    el('liveTiles').hidden=activeReport===2;
    const main=['cpu','gpu','ram','vram','fps','low','frameMs','gpuTemp','watts','batteryPc'];
    for(const [id,v] of Object.entries(metrics)){
      const card=el('metric-'+id),n=s[id],cap=s[id+'Max'];
      card.hidden=activeReport===0&&(!main.includes(id)||n==null);
      if(card.hidden||activeReport===2)continue;
      card.querySelector('strong').textContent=n==null?'Sin datos':n+(cap?' / '+cap:'')+v[1];
      card.classList.toggle('dim',n==null);
      card.style.order=n==null?50:main.includes(id)?main.indexOf(id):12;
      const gauge=card.querySelector('i');
      gauge.hidden=n==null||(!cap&&v[1]!==' %');
      card.classList.toggle('dial53',!gauge.hidden);
      if(!gauge.hidden){gauge.style.width=Math.min(100,n*100/(cap||100))+'%';card.style.setProperty('--level53',gauge.style.width);}
    }
    if(activeReport===0)el('loadChart').querySelectorAll('path').forEach((path,j)=>{
      let continuous=false,d='',end;
      chartSamples.forEach((v,i)=>{
        if(v[j]==null){continuous=false;return;}
        const x=2+i*316/Math.max(1,chartSamples.length-1),y=86-Math.min(100,Math.max(0,v[j]))*.84;
        d+=(continuous?'L':'M')+x+' '+y+' l.01 0 ';continuous=true;end=[x,y];
      });
      if(path.getAttribute('d')!==d)path.setAttribute('d',d);
      const tip=path.nextElementSibling;
      tip.style.display=continuous?'':'none';
      if(continuous){tip.setAttribute('cx',end[0]);tip.setAttribute('cy',end[1]);}
    });
    el('chartCaption').textContent=chartSamples.length<2?'Recogiendo muestras…':'Últimas '+chartSamples.length+' muestras · 0 a 100 %';
    const tips=[];
    if(s.ram>s.ramMax*.9)tips.push('RAM casi llena. Revisa aplicaciones en segundo plano.');
    if(s.vram>s.vramMax*.92)tips.push('VRAM casi llena. Prueba texturas de menor resolución.');
    if(s.gpu>95)tips.push('GPU al máximo. Para reducir su carga prueba limitar los FPS.');
    if(s.rtt>100)tips.push('Respuesta lenta entre el teléfono y la PC. Revisa la señal Wi-Fi.');
    if(!tips.length)tips.push('Sin avisos de memoria, carga gráfica o conexión local.');
    if(s.fps==null)tips.push('Los FPS requieren un juego compatible con RivaTuner o un complemento.');
    if(s.cpuTemp==null)tips.push('Las temperaturas y RPM adicionales dependen de los sensores publicados.');
    for(const [id,items] of [['advice',tips],['history',s.history?.length?s.history:['Las partidas aparecerán aquí al salir del juego.']]]){
      const area=el(id);
      if(area.hidden)continue;
      const signature=JSON.stringify(items);
      if(area.dataset.current===signature)continue;
      area.dataset.current=signature;
      area.querySelectorAll('p').forEach(x=>x.remove());items.forEach(t=>{const item=node(area,'p');node(item,'span',t);mark55(item,id==='history'?6:2);});
    }
  }
  let sample60=0,arrival60=0,lag60=0;
  function stale60(){return !!sample60&&lag60+performance.now()-arrival60>=7500;}
  function clearSamples60(){sample60=arrival60=lag60=0;trends57.clear();chartSamples.length=0;}
  function freshness60(){
    const old=stale60();
    document.body.classList.toggle('stale60',old);
    const line=el('stamp60');if(line)line.textContent=sample60?((old?'En pausa · última muestra ':'Muestra ')+new Date(sample60).toLocaleTimeString()):'Esperando la primera muestra';
    if(old&&el('playTime'))el('playTime').textContent='En pausa';
  }
  setInterval(()=>{if(document.hidden)return;if(page===1||page===2){freshness60();if(page===2&&stale60())updateTiles57();}},1500);
  async function poll(){
    if(paused||reading||document.hidden||el('controls').hidden||!can(1))return;
    const generation=generation60;
    reading=true;
    try{
      const start=performance.now(),s=await api('stats','',undefined,6500);
      if(paused||!can(1)||generation!==generation60)return;
      const at=Number(s.sampleUtc)||0,fresh=at>0&&sample60!==at;
      if(fresh){
        if(sample60&&(at<sample60||at-sample60>=7500))clearSamples60();
        sample60=at;arrival60=performance.now();lag60=Math.max(0,Number(s.serverUtc||at)-at);
      }
      s.rtt=Math.round(performance.now()-start);
      const different=profile!==(s.title||'');stats=s;profile=s.title||'';
      if(fresh&&!stale60())history57(s);
      if(fresh&&!stale60()&&(s.cpu!=null||s.gpu!=null)){
        chartSamples.push([s.cpu,s.gpu]);if(chartSamples.length>30)chartSamples.shift();
      }
      if(page===1)draw();
      freshness60();if(page===2)updateTiles57();
      if(page===2&&different&&!links152.has(active152?.id)&&!edit&&!running5&&!document.querySelector('dialog[open]')){override='';padPage=0;trail.length=0;renderDeck();}
      if(el('padState'))el('padState').textContent=s.pad||'Buscando mando…';
    }catch{}finally{if(generation===generation60)reading=false;}
  }
  const actions={
    keyboard:['Teclado','keyboard','',64],
    mic:['Micrófono','microphone','',4],mute:['Mute Discord','discord','mute',4],deaf:['Ensordecer','discord','deaf',4],
    capture:['Captura','capture','',8],clip:['Últimos segundos','clip','',2],record:['Grabar / parar','record','',2],
    spotify:['Spotify','open','spotify',2],next:['Siguiente','media','next',0],play:['Play / pausa','media','play',0],
    down:['Volumen −','media','down',0],up:['Volumen +','media','up',0],lights:['Iluminación','tab','',0],
    discord:['Discord','open','discord',2],console:['Luma','open','console',2],xbox:['Xbox','open','xbox',2],desktop:['Escritorio','desktop','',2],
    obs:['OBS','open','obs',2],code:['VS Code','open','code',2],steam:['Steam','open','steam',2],
    find:['Buscar mando','find','',2],monitor:['Estadísticas','tab','1',1]
  };
  for(let i=1;i<=4;i++)actions['obs'+i]=['Escena '+i,'obs',i,2];
  Object.entries(presets).forEach(([k,label])=>actions['mode'+k]=[label,'automation',k,128]);
  function stored(k,fallback){try{return JSON.parse(localStorage.getItem(k))??fallback;}catch{return fallback;}}
  function save(k,v){localStorage.setItem(k,JSON.stringify(v));}
  Object.assign(actions,{
    mix:['Mezclador','mixer','',4],games:['Biblioteca','tab','3',2],tools:['Utilidades','tab','4',0],
    previous:['Anterior','media','prev',0],silent:['Silencio','media','mute',0],
    toggle:['Luces','power','',0],screen:['Pantalla','mode','1',0],game:['Solo en juegos','mode','2',0],fixed:['Color fijo','mode','0',0]
  });
  const tones=['Violeta','Turquesa','Azul','Rosa','Ámbar','Verde','Gris'];
  const icons={
    keyboard:'M2 5h20v14H2ZM5 9h.3m3 0h.3m3 0h.3m3 0h.3m3 0h.3M5 12h.3m3 0h.3m3 0h.3m3 0h.3m3 0h.3M8 15h8',
    open:'M3 4h18v13H3ZM8 21h8M12 17v4M9 8l6 3-6 3Z',
    automation:'M13 2 4 14h7l-1 8 10-13h-8Z',
    mic:'M9 5a3 3 0 0 1 6 0v7a3 3 0 0 1-6 0ZM5 10v2a7 7 0 0 0 14 0v-2M12 19v3M9 22h6',
    mute:'M9 5a3 3 0 0 1 6 0v5M9 9v3a3 3 0 0 0 4 3M5 10v2a7 7 0 0 0 11 6M19 13v-3M12 19v3M3 3l18 18',
    capture:'M3 7h4l2-3h6l2 3h4v13H3ZM16 13a4 4 0 1 1-8 0 4 4 0 1 1 8 0',
    discord:'M4 5h16v13H9l-5 3ZM8 11h.5M12 11h.5M16 11h.5',
    console:'M3 11l9-8 9 8M5 10v10h5v-6h4v6h5V10',
    xbox:'M22 12a10 10 0 1 1-20 0 10 10 0 1 1 20 0M5 5c5 1 12 9 14 14M19 5C14 6 7 14 5 19',
    down:'M3 9h4l5-4v14l-5-4H3ZM16 12h6',up:'M3 9h4l5-4v14l-5-4H3ZM16 12h6m-3-3v6',
    play:'M5 5v14l10-7ZM18 5v14',next:'M5 5v14l10-7ZM19 5v14',previous:'M19 5v14L9 12ZM5 5v14',
    silent:'M3 9h4l5-4v14l-5-4H3ZM16 9l6 6m0-6l-6 6',
    cursor51:'M4 3l16 9-7 1 4 7-3 1-4-7-5 5Z',wake:'M12 2v10M7 5a9 9 0 1 0 10 0',monitor:paths[1],lights:paths[0],games:paths[3],tools:paths[4],mix:paths[4],
    desktop:'M2 4h20v13H2ZM12 17v4M7 21h10',record:'M21 12a9 9 0 1 1-18 0 9 9 0 1 1 18 0M9 9h6v6H9Z',
    clip:'M4 4v6h6M4 10a8 8 0 1 1 1 7M12 8v5l3 2',toggle:'M12 3v9M7 5a9 9 0 1 0 10 0',
    spotify:'M9 18V6l11-3v13M9 18a3 3 0 1 1-3-3h3M20 16a3 3 0 1 1-3-3h3',
    open:'M13 4h7v7M20 4L9 15M9 5H4v15h15v-5',automation:'M13 2L4 14h7l-1 8 10-13h-8Z'
  };
  // Share the same session-local art across the panel, editor, action sheet
  // and library. Only visible items enter the bounded request queue.
  const appArt102=new Map(),artQueue102=new Map(),loadingArt102=new Map();
  let artEpoch102=0,artBusy102=0;

  const artRequests102=new WeakMap();
  const artObserver102=window.IntersectionObserver&&new IntersectionObserver(entries=>{
    for(const e of entries){
      if(e.isIntersecting||!e.target.isConnected){
        artObserver102.unobserve(e.target);
        const ask=artRequests102.get(e.target);
        artRequests102.delete(e.target);
        if(e.isIntersecting)ask?.();
      }
    }
  },{rootMargin:'36px'});
  document.addEventListener('visibilitychange',drainArt102);
  function eraseArt102(){
    artObserver102?.disconnect();
    artEpoch102++;appArt102.clear();artQueue102.clear();loadingArt102.clear();
    document.querySelectorAll('img.artApp102').forEach(n=>n.remove());
    document.querySelectorAll('dialog.deckPick102,dialog.actionEditor102').forEach(d=>d.close());
  }
  function paintArt102(icon,id,url){
    if(!url||!can(2)||paused||icon.dataset.id102!==id)return;
    const img=new Image();img.alt='';img.decoding='async';img.className='artApp102';
    const epoch=artEpoch102;
    img.onload=()=>{
      if(epoch!==artEpoch102||paused||!can(2)||!icon.isConnected||icon.dataset.id102!==id)return;
      if(icon.matches('svg'))icon.replaceWith(img);else icon.replaceChildren(img);
    };
    img.src=url;
  }
  async function fetchArt102(id,icons){
    artBusy102++;
    const epoch=artEpoch102;
    loadingArt102.set(id,icons);
    try{
      const {image}=await api('icon',id,undefined,5200);
      if(epoch!==artEpoch102||paused||!can(2)||typeof image!=='string'||image.length>720000||
          image&&!/^data:image\/(?:png|jpeg);base64,[a-z0-9+/]+=*$/i.test(image))return;
      if(appArt102.size>=64)appArt102.delete(appArt102.keys().next().value);
      appArt102.set(id,image);
      if(image)for(const icon of icons)paintArt102(icon,id,image);
    }catch{}finally{
      if(loadingArt102.get(id)===icons)loadingArt102.delete(id);
      setTimeout(()=>{artBusy102--;drainArt102();},130);
    }
  }
  function drainArt102(){
    while(!paused&&!document.hidden&&can(2)&&artBusy102<2&&artQueue102.size){
      const [id,targets]=artQueue102.entries().next().value;
      artQueue102.delete(id);
      const icons=new Set([...targets].filter(x=>x.isConnected&&x.dataset.id102===id));
      if(icons.size)fetchArt102(id,icons);
    }
  }
  function includeArt102(icon,id){
    if(!id||!can(2)||paused||!/^[\w-]{1,48}$/.test(id))return;
    icon.dataset.id102=id;
    if(appArt102.has(id))return paintArt102(icon,id,appArt102.get(id));
    const ask=()=>{
      if(!icon.isConnected||!can(2)||paused||icon.dataset.id102!==id)return;
      if(appArt102.has(id))return paintArt102(icon,id,appArt102.get(id));
      const bucket=loadingArt102.get(id)||artQueue102.get(id);
      if(bucket)bucket.add(icon);else artQueue102.set(id,new Set([icon]));
      drainArt102();
    };
    if(!artObserver102){queueMicrotask(ask);return;}
    artRequests102.set(icon,ask);
    artObserver102.observe(icon);
  }
  const appId102=cmd=>cmd.startsWith('app')?cmd.slice(3):actions[cmd]?.[1]==='open'?actions[cmd][2]:'';
  function optionArt102(host,item){
    const logo=node(host,'i','','appMark102');
    logo.setAttribute('aria-hidden','true');
    if(item.id){
      logo.textContent=Array.from(item.name)[0]?.toUpperCase()||'•';
      includeArt102(logo,item.id);
    }else symbol(logo,item.value,actions[item.value]?.[1]);
    return logo;
  }
  function choices102(list){
    const rows=[],byId=new Map(),apps=new Set();
    for(const a of list){
      if(!/^[\w-]{1,48}$/.test(a.id)||byId.has(a.id)||typeof a.name!=='string')continue;
      const isApp=a.icon102===true||['Aplicaciones','Mis accesos'].includes(a.source);
      const disabled=a.installed===false||a.downloading===true;
      const value=actions[a.id]?.[1]==='open'?a.id:'app'+a.id;
      const group=isApp?'Apps':'Juegos';
      const detail=[a.web102?'Reproductor web':a.source,a.downloading?'En descarga':disabled?'Sin instalar':''].filter(Boolean).join(' · ');
      const item={value,id:a.id,name:a.name,group,detail,disabled};
      byId.set(a.id,item);if(isApp)apps.add(value);rows.push(item);
    }
    const collator=new Intl.Collator('es',{sensitivity:'base',numeric:true});
    rows.sort((a,b)=>a.group.localeCompare(b.group)||Number(a.disabled)-Number(b.disabled)||collator.compare(a.name,b.name));
    return {rows,byId,apps,art:optionArt102,id:appId102};
  }
  function symbol(b,name,route){
    const ns='http://www.w3.org/2000/svg',s=document.createElementNS(ns,'svg'),p=document.createElementNS(ns,'path');
    s.setAttribute('viewBox','0 0 24 24');s.setAttribute('aria-hidden','true');
    p.setAttribute('d',icons[name]||icons[route]||paths[2]);s.appendChild(p);b.prepend(s);
    if(route==="open")includeArt102(s,appId102(name));
  }
  let layout=null,padPage=0,override='',draft=null,moving=-1,saving=false,loading=false;
  const clone=v=>JSON.parse(JSON.stringify(v));
  function legacy(base){
    const out=clone(base);
    out.favorites=[...new Set(stored('fav4',[]))].filter(id=>/^[\w-]{1,48}$/.test(id)).slice(0,250);
    const custom=stored('custom4',[]);
    for(const k of Object.keys(localStorage).filter(k=>k.startsWith('deck4.')).slice(0,31)){
      const name=k.slice(6),labels=stored('labels4.'+k,{});
      if(!name||name.length>96)continue;
      const keys=stored(k,[]).slice(0,90).filter(id=>actions[id]||/^app[\w-]+$/.test(id)).map((id,i)=>({
        id,title:String(labels[id]||actions[id]?.[0]||custom.find(a=>'app'+a.id===id)?.name||'Juego').slice(0,60),tone:Math.floor(i/3)%6}));
      const p={name,cols:3,rows:4,keys};
      if(name==='home')out.panels[0]=p;else out.panels.push(p);
    }
    return out;
  }
  async function loadLayout(){
    if(paused||loading||saving||edit)return;
    loading=true;const session=generation60;
    try{
      let data=await api('layout','',undefined,6500);
      if(session!==generation60)return;
      if(!data.revision){
        try{
          const migrated=legacy(data);
          if(migrated.favorites.length||migrated.panels.length>1||localStorage.getItem('deck4.home'))
            data=await api('layout','',JSON.stringify(migrated));
        }catch{}
      }
      if(session!==generation60||saving||edit)return;
      layout=resolve152(data);
      if(!edit&&(page===2||page===3))go(page,true);
    }catch(e){if(session===generation60)toast(e.message);}
    finally{if(session===generation60)loading=false;}
  }
  // Only the Deck is stored. The opaque scope separates users of the same browser.
  let scope60='',generation60=0,durable60=true;
  let past60=[],future60=[],current60=null;
  const memory60=new Map();
  function setScope60(s){
    const scope=typeof s==='string'&&/^[\w.-]{8,128}$/.test(s)?s:'';
    if(scope===scope60)return;
    eraseArt102();generation60++;reading=loading=saving=false;clearSamples60();stats={};scope60=scope;memory60.clear();clearHistory60();
    resetContext152();
    cancel59?.();stop5();flipped.clear();trail.length=0;
    layout=draft=null;override='';edit=false;moving=-1;padPage=0;
    document.querySelectorAll('dialog.sheet').forEach(d=>d.close());
    if(el('deckBody'))el('deckBody').replaceChildren();
  }
  function slot60(k){return 'luma.deck6.'+scope60+'.'+k;}
  function keep60(k,data){
    const raw=data&&JSON.stringify({at:Date.now(),data});
    memory60.set(k,raw);
    if(!scope60)return false;
    try{
      if(raw)localStorage.setItem(slot60(k),raw);
      else localStorage.removeItem(slot60(k));
      return true;
    }catch{return false;}
  }
  function own60(obj,key){return Object.prototype.hasOwnProperty.call(obj,key);}
  function validateDeck60(value){
    const check=(ok,msg='Formato de Deck no válido.')=>{if(!ok)throw Error(msg);};
    const integer=(n,min,max)=>Number.isInteger(n)&&n>=min&&n<=max;
    const label=(t,max)=>typeof t==='string'&&t.length<=max&&!/[\u0000-\u001f\u007f-\u009f]/.test(t);
    const fields=(item,list)=>item&&typeof item==='object'&&!Array.isArray(item)&&Object.keys(item).every(x=>list.includes(x));
    const command=id=>typeof id==='string'&&(own60(actions,id)||/^app[\w-]{1,48}$/.test(id));
    const app=id=>typeof id==='string'&&/^[\w-]{1,48}$/.test(id);
    check(fields(value,['revision','favorites','panels'])&&integer(value.revision,0,2147483647));
    const {favorites,panels}=value;
    check(Array.isArray(favorites)&&favorites.length<=250&&favorites.every(app)&&new Set(favorites).size===favorites.length);
    check(Array.isArray(panels)&&integer(panels.length,1,32)&&panels[0]?.name==='home');
    const seen=new Set();
    for(const p of panels){
      check(fields(p,['name','cols','rows','keys','pageNames'])&&label(p.name,96)&&p.name.trim()&&!seen.has(p.name.toLowerCase()));
      seen.add(p.name.toLowerCase());
      check(integer(p.cols,2,5)&&integer(p.rows,2,6)&&Array.isArray(p.keys)&&p.keys.length<=90);
      check(p.pageNames==null||(Array.isArray(p.pageNames)&&p.pageNames.length<=Math.ceil(90/(p.cols*p.rows))&&p.pageNames.every(t=>t===null||label(t,48))));
      const cells=new Set();
      for(const [i,k] of p.keys.entries()){
        if(k==null)continue;
        check(fields(k,['id','title','tone','wide','tall','metric','badge','hold','alternate','folder','steps']));
        check(command(k.id)&&label(k.title,60)&&integer(k.tone,0,6));
        check(integer(k.wide??0,0,p.cols)&&integer(k.tall??0,0,p.rows));
        check([k.hold,k.alternate].every(x=>x==null||x===''||command(x))&&(k.badge==null||label(k.badge,8)));
        check(k.metric==null||k.metric===''||(typeof k.metric==='string'&&own60(indicators57,k.metric)));
        check(k.steps==null||Array.isArray(k.steps)&&k.steps.length<=8&&k.steps.every(x=>command(x)||['wait250','wait500','wait1000','wait2000'].includes(x)));
        check(k.folder==null||k.folder===''||typeof k.folder==='string'&&k.folder!==p.name&&panels.some(dest=>dest?.name===k.folder),'Hay una tecla que enlaza a un panel inexistente o al mismo panel.');
        const slots=slots58(p,i,k);
        check(slots&&!slots.some(n=>cells.has(n)),'Revisa el tamaño y la posición de las teclas.');
        slots.forEach(n=>cells.add(n));
      }
    }
    return value;
  }
  function recover60(k){
    try{
      const raw=memory60.has(k)?memory60.get(k):scope60&&localStorage.getItem(slot60(k));
      if(!raw||raw.length>1200000)return;
      const item=JSON.parse(raw);validateDeck60(item.data);
      if(Number.isFinite(item.at))return item;
    }catch{}
  }
  function clearHistory60(){past60=[];future60=[];current60=null;}
  function snapshot60(){
    if(!edit||!draft)return;
    const text=JSON.stringify(draft);
    if(!current60)current60={text:JSON.stringify(layout),name:override,at:padPage};
    if(text!==current60.text){
      past60.push(current60);if(past60.length>25)past60.shift();future60=[];
      durable60=keep60('draft',text===JSON.stringify(layout)?null:draft);
    }
    current60={text,name:override,at:padPage};
  }
  function travel60(back){
    const from=back?past60:future60,to=back?future60:past60;
    if(saving||!edit||!from.length)return;
    to.push(current60);current60=from.pop();
    draft=JSON.parse(current60.text);padPage=current60.at;override=current60.name;moving=-1;
    durable60=keep60('draft',current60.text===JSON.stringify(layout)?null:draft);
    renderDeck();
  }
  document.addEventListener('keydown',e=>{
    if(!edit||!(e.ctrlKey||e.metaKey)||e.altKey||document.querySelector('dialog[open]')||e.target.closest?.('input,textarea,[contenteditable]'))return;
    const key=e.key.toLowerCase();
    if(key==='z'||key==='y'){e.preventDefault();travel60(key==='z'&&!e.shiftKey);}
  });
  function leaveEdit60(){
    clearHistory60();edit=false;draft=null;moving=-1;override='';padPage=0;
    trail.length=0;flipped.clear();
    renderDeck();
  }
  function begin60(p,change){
    if(saving)return false;
    const saved=recover60('draft');
    if(saved&&!confirm('Hay un borrador local. ¿Apartarlo como copia e iniciar otra edición?'))return false;
    if(saved){keep60('apartado',saved.data);keep60('draft',null);}
    clearHistory60();moving=-1;edit=true;draft=clone(layout);override=p.name;durable60=true;
    snapshot60();change?.();renderDeck();return true;
  }
  function restore60(data){
    const retained=recover60('draft');
    if(retained&&JSON.stringify(retained.data)!==JSON.stringify(data))keep60('apartado',retained.data);
    clearHistory60();moving=-1;edit=true;draft=clone(data);override='home';padPage=0;
    draft.revision=layout.revision;
    renderDeck();
  }
  function short60(data){
    const count=data.panels.reduce((n,x)=>n+x.keys.filter(Boolean).length,0);
    return data.panels.length+' '+(data.panels.length===1?'panel':'paneles')+' · '+count+' teclas · '+data.favorites.length+' favoritos';
  }
  function history60(){
    const d=sheet('Copias en este dispositivo');d.classList.add('history60');
    node(d,'p','Elige una copia para revisarla en el editor. Solo Guardar cambia el Deck de la PC.');
    for(const [id,title] of [['draft','Borrador'],['apartado','Borrador anterior'],['saved','Antes de guardar'],['conflict','Versión de la PC']]){
      const item=recover60(id);if(!item)continue;
      const card=node(d,'div','','snapshot60');
      node(card,'strong',title);
      node(card,'small',new Date(item.at).toLocaleString()+' · rev. '+item.data.revision);
      node(card,'p',short60(item.data));
      button(card,'Revisar',()=>{d.close();restore60(item.data);});
      button(card,'Borrar',()=>{if(confirm('¿Borrar únicamente esta copia local?')){keep60(id,null);d.close();renderDeck();}},'danger');
    }
  }
  function conflict60(remote){
    keep60('conflict',remote);
    const d=sheet('Hay cambios en la PC');d.classList.add('history60');
    node(d,'p','Nadie ha sobrescrito tu trabajo. Puedes revisar cualquiera de las dos versiones antes de guardar.');
    for(const [title,data] of [['Mi borrador',draft],['Deck de la PC',remote]]){
      const card=node(d,'div','','snapshot60');
      node(card,'strong',title+' · rev. '+data.revision);node(card,'p',short60(data));
      node(card,'small',data.panels.map(p=>p.name==='home'?'General':p.name).join(' · '));
    }
    button(d,'Revisar mi borrador',()=>{
      layout=remote;draft.revision=remote.revision;clearHistory60();
      d.close();renderDeck();toast('Revisa tu edición. Guardar sustituirá la versión de la PC.');
    },'primary');
    button(d,'Usar la PC y conservar mi borrador',()=>{
      keep60('draft',draft);layout=remote;d.close();leaveEdit60();
    });
  }
  async function writeLayout(value){
    if(saving)throw Error('Espera a que termine el guardado.');
    const session=generation60;
    const body=JSON.stringify(validateDeck60(resolve152(clone(value))));
    if(new TextEncoder().encode(body).length>65000)throw Error('El Deck excede 65 kB. Exporta un panel y libera espacio.');
    saving=true;const surface=el('deckBody');if(surface)surface.inert=true;
    try{
      const next=await api('layout','',body);
      if(session!==generation60)throw Error('Cambió la sesión. Abre el Deck de nuevo.');
      keep60('saved',layout);layout=next;online.revision=layout.revision;
    }catch(e){
      if(e.message==='conflict'&&session===generation60){
        const remote=await api('layout');
        if(session!==generation60)throw Error('Cambió la sesión.');
        if(edit){conflict60(remote);return false;}
        layout=remote;
        if(page===3)go(3,true);
        throw Error('Los favoritos cambiaron en la PC. Revisa la lista e inténtalo de nuevo.');
      }
      throw e;
    }finally{if(session===generation60)saving=false;if(surface)surface.inert=false;}
    return true;
  }
  function sheet(title){
    const d=node(document.body,'dialog','','sheet');
    const bar=node(d,'div','','row');node(bar,'h2',title);bar.classList.add('dialog55');mark55(bar,title==='Mezclador'?0:title==='Encendido remoto'?12:title==='Teclado'?4:title==='Mi equipo'?1:title==='Social'?14:title==='Logros'?15:title==='Streaming'?16:8);
    button(bar,'Cerrar',()=>d.close());
    d.onclose=()=>d.remove();d.onclick=e=>{if(e.target===d&&e.clientY<d.getBoundingClientRect().top)d.close();};
    d.showModal();return d;
  }
  // Links belong to this pairing. Store only a catalogue key and panel name,
  // never game titles, application paths, commands or the activity feed.
  const links152=new Map(),aliases152=new Map();
  const namedIds152=['console','xbox','steam','obs','discord','code'];
  const key152=x=>typeof x==='string'&&/^[\w-]{1,48}$/.test(x);
  let active152=null,named152=null,haptics152=false;
  function resetContext152(){
    active152=named152=null;links152.clear();aliases152.clear();
    haptics152=!!scope60&&stored(slot60('pulse152'),null)?.data===true;
    const saved=scope60&&stored(slot60('links152'),null)?.data;
    if(Array.isArray(saved))for(const pair of saved.slice(0,250)){
      if(Array.isArray(pair)&&key152(pair[0])&&typeof pair[1]==='string'&&pair[1].length<=96)links152.set(pair[0],pair[1]);
    }
  }
  function vibrate152(){
    if(haptics152&&!paused&&!document.hidden)try{navigator.vibrate?.(12);}catch{}
  }
  function resolve152(data){
    if(!data||!aliases152.size)return data;
    const resolve=id=>aliases152.get(id)||id;
    const command=id=>id?.startsWith('app')?'app'+resolve(id.slice(3)):id;
    data.favorites=[...new Set(data.favorites.map(resolve))];
    for(const p of data.panels)for(const k of p.keys){
      if(!k)continue;
      for(const field of ['id','alternate','hold'])if(k[field])k[field]=command(k[field]);
      if(k.steps)k.steps=k.steps.map(command);
    }
    return data;
  }
  function catalogue152(data){
    if(!data.aliases152||!can(2))return;
    const known=new Set(data.apps.filter(a=>a.installed!==false&&!a.downloading).map(a=>a.id));
    named152=new Set(namedIds152.filter(id=>known.has(id)));
    const canonical=new Set(data.apps.map(a=>a.id));
    aliases152.clear();
    for(const [from,to] of Object.entries(data.aliases152)){
      if(!key152(from)||!key152(to)||canonical.has(from)||!canonical.has(to))continue;
      aliases152.set(from,to);
    }
    if(!edit&&!saving)resolve152(layout);
  }
  function context152(data){
    if(!can(2)||!Array.isArray(data.named152))return;
    const next=new Set(data.named152);
    const changed=namedIds152.some(id=>(named152?.has(id)??true)!==next.has(id));
    const before=active152?.id;
    const game=data.game152;
    // Never replace a panel under a finger, during a sequence or an edit.
    // The next activity poll reconciles a session that changed in the meantime.
    if(page===2&&(running5||edit||saving||document.querySelector('dialog[open],.padKey:active')))return;
    named152=next;
    active152=key152(game?.id)&&typeof game.name==='string'?game:null;
    const switched=before!==active152?.id&&(links152.has(before)||links152.has(active152?.id));
    if(switched){override='';padPage=0;trail.length=0;}
    if(page===2&&(switched||changed))renderDeck();
  }
  function panelFor(data){
    const match=name=>data.panels.find(p=>p.name.toLowerCase()===name.toLowerCase());
    const linked=can(2)&&active152&&links152.get(active152.id);
    return (override&&match(override))||(linked&&match(linked))||match(profile)||data.panels[0];
  }
  function available(id){
    const a=actions[id];
    if(id.startsWith('app'))return can(2);
    if(!a||!can(a[3]))return false;
    if(id==='console'&&online.consoleName==='Biblioteca')return false;
    if(named152&&namedIds152.includes(id))return named152.has(id);
    if(a[1]==='media')return online.media;
    if(a[1]==='mode'||a[1]==='power'||id==='lights')return online.rgb;
    return true;
  }
  const flipped=new Set(),trail=[];
  let running5=null;
  function stop5(){if(running5)running5.cancel=true;}
  async function fire5(k,hold,slot,body,tile){
    if(paused||document.hidden||!tile.isConnected)return;
    if(running5){stop5();return toast('Secuencia detenida');}
    if(hold&&!k.hold&&k.metric){
      const d=sheet(indicators57[k.metric]);
      const card=node(d,'div','','padKey scope58 wide58 tall58');card.dataset.tone=k.tone;
      live57(card,k.metric);node(card,'span',k.title);
      if(notes102[k.metric])node(d,'p',notes102[k.metric]);
      const hint=node(d,'p','');hint.className='range58';
      const read=()=>{
        const data=trends57.get(k.metric);
        hint.textContent=data?.length&&can(1)?'Mín. '+Math.min(...data)+'    ·    Máx. '+Math.max(...data)+'    ·    '+data.length+' muestras':'La lectura se actualiza mientras el panel esté conectado.';
      };
      read();const refresh58=setInterval(read,1000);
      d.addEventListener('close',()=>clearInterval(refresh58),{once:true});
      button(d,k.folder?'Abrir '+k.folder:actions[k.id]?.[0]||'Ejecutar',()=>{d.close();return fire5(k,false,slot,body,tile);},'primary');
      return;
    }
    if(!hold&&k.folder){
      vibrate152();
      if(trail.length>=16)trail.shift();
      trail.push([override,padPage]);override=k.folder;padPage=0;renderDeck();return;
    }
    const alternate=k.alternate&&flipped.has(slot);
    const list=hold?[k.hold]:alternate?[k.alternate]:[k.id,...(k.steps||[])];
    if(list.some(id=>!id.startsWith('wait')&&!available(id)))return toast('Faltan permisos o una acción no está disponible.');
    vibrate152();
    const job={cancel:false};running5=job;
    const cancel=list.length>1?button(body,'Detener secuencia',stop5,'danger'):null;
    tile.classList.add('firing');
    try{
      for(const [index,id] of list.entries()){
        if(job.cancel||paused||document.hidden||!tile.isConnected)return;
        if(cancel)cancel.textContent='Detener · '+(index+1)+' de '+list.length;
        if(id.startsWith('wait')){await new Promise(done=>setTimeout(done,Number(id.slice(4))));continue;}
        const [,route,value]=actions[id]||['Juego','open',id.slice(3)];
        if(route==='tab'){go(Number(value));break;}
        if(route==='keyboard'){keyboard();break;}
        if(route==='mixer'){mixer();break;}
        if(route==='capture'){await receive(body,route);continue;}
        await run(route,route==='power'?(online.on?'0':'1'):value);
        if(route==='automation')afterMode(value);
        if(route==='mode'||route==='power')await refresh();
        if(route==='microphone'||id==='silent')setTimeout(refresh,2200);
      }
      if(!hold&&k.alternate&&!job.cancel){
        if(alternate)flipped.delete(slot);else flipped.add(slot);
        tile.classList.toggle('flipped',!alternate);tile.label60?.();
      }
    }finally{cancel?.remove();tile.classList.remove('firing');running5=null;}
  }
  function gestures5(tile,k){
    let timer,x,y,suppress=false;
    tile.oncontextmenu=e=>e.preventDefault();
    tile.onpointerdown=e=>{
      clearTimeout(timer);suppress=false;x=e.clientX;y=e.clientY;
      timer=setTimeout(()=>{
        if(paused||document.hidden||!tile.isConnected)return;
        suppress=true;tile.long5=true;tile.click();tile.long5=false;
      },580);
    };
    tile.onpointermove=e=>{if(Math.hypot(e.clientX-x,e.clientY-y)>12){clearTimeout(timer);suppress=true;}};
    tile.onpointerup=tile.onpointercancel=tile.onpointerleave=()=>clearTimeout(timer);
    tile.addEventListener('click',e=>{if(suppress&&!tile.long5){e.stopImmediatePropagation();suppress=false;}},true);
  }
  const indicators57={
    cpu:'CPU',gpu:'GPU',ram:'RAM',vram:'VRAM',fps:'FPS',low:'1 % low',gpuTemp:'Temp. GPU',cpuTemp:'Temp. CPU',
    watts:'Potencia GPU',fan:'Ventilador GPU',down:'Descarga',up:'Subida',time:'Sesión',clock:'Reloj',
    rpm:'Ventilador',pump:'Bomba',download:'Descarga Steam',brightness:'Brillo',scene:'Modo RGB',baseColor:'Color base',leds:'LED activos',
    ramFree:'RAM libre',vramFree:'VRAM libre',frameMs:'Cuadro medio',stability:'1 % low / FPS',networkTotal:'Subida + bajada',
    micStatus:'Micrófono',soundStatus:'Audio',padsConnected:'Mandos',padMode:'Modo mando',sleepLeft:'Apagado en',cpuPower:'Potencia CPU'
  };
  const groups57=[
    ['Rendimiento',1,'cpu','gpu','ram','vram','ramFree','vramFree'],['Partida',0,'fps','low','frameMs','stability','time','clock'],
    ['Sensores',4,'gpuTemp','cpuTemp','fan','watts','pump','rpm'],['Red',2,'down','up','networkTotal','download'],
    ['Iluminación',3,'brightness','scene','baseColor','leds'],
    ['Equipo',5,'micStatus','soundStatus','padsConnected','padMode','sleepLeft','cpuPower']
  ];
  const group57=id=>groups57.find(g=>g.slice(2).includes(id));
  const units102={ramFree:' GB',vramFree:' GB',frameMs:' ms',stability:' %',networkTotal:' Mbps'};
  const padLabels102=new Map([['xbox','Xbox'],['ps','PS4'],['switch','Switch'],['ns2pro','Switch 2'],['mixed','Mixto'],['none','Sin mando']]);
  const notes102={
    frameMs:'Tiempo medio estimado a partir de los FPS. Requiere una lectura de la partida.',
    stability:'Relación entre el 1 % low y los FPS de la misma muestra. Una cifra cercana al 100 % indica mayor uniformidad.',
    networkTotal:'Suma de los caudales de subida y bajada de las interfaces activas de la PC.',
    ramFree:'RAM física disponible según Windows.',vramFree:'VRAM disponible según el controlador de gráficos.',
    micStatus:'Estado de silencio del micrófono predeterminado de Windows.',soundStatus:'Estado de silencio de la salida de audio predeterminada.',
    sleepLeft:'Tiempo restante del apagado programado en Luma.',cpuPower:'Lectura del sensor de potencia del procesador.',
    padsConnected:'Mandos detectados por Luma o, si falta el puente, mediante XInput.',padMode:'Salida activa de los mandos detectados.'
  };
  const valid102=v=>Number.isFinite(v)&&v>=0;
  function measurement102(s,key){
    let n=null;
    if(key==='ramFree'||key==='vramFree'){
      const k=key==='ramFree'?'ram':'vram',max=s[k+'Max'];
      if(valid102(s[k])&&valid102(max)&&max>0&&max>=s[k])n=max-s[k];
    }else if(key==='frameMs'){
      if(valid102(s.fps)&&s.fps>0)n=1000/s.fps;
    }else if(key==='stability'){
      if(valid102(s.fps)&&s.fps>0&&valid102(s.low))n=100*s.low/s.fps;
    }else if(key==='networkTotal'){
      if(valid102(s.down)&&valid102(s.up))n=s.down+s.up;
    }else return s[key];
    return valid102(n)?Math.round(n*10)/10:null;
  }
  function tween102(element,frames,duration){
    if(!element?.animate||!element.isConnected||document.documentElement.classList.contains('still129')||document.hidden||paused)return;
    element.animate(frames,{duration,easing:'cubic-bezier(.18,.85,.35,1)'});
  }
  const traces102=[...Object.keys(metrics),...Object.keys(units102)];
  const trends57=new Map();
  function history57(sample){
    for(const key of traces102){
      const measurement=measurement102(sample,key);
      if(!valid102(measurement)){trends57.delete(key);continue;}
      const series=trends57.get(key)||[];
      series.push(measurement);if(series.length>18)series.shift();trends57.set(key,series);
    }
  }
  function graph57(tile,id){
    const series=trends57.get(id);
    if(!tile.closest('.catalog57')&&!tile.matches('.wide58,.tall58')&&['cpu','gpu','ram','vram','ramFree','vramFree','stability','fan','download'].includes(id))return;
    let svg=tile.querySelector('.trend57');
    if(!can(1)||!series||series.length<2){svg?.remove();return;}
    if(!svg){
      const ns='http://www.w3.org/2000/svg';
      svg=document.createElementNS(ns,'svg');svg.setAttribute('class','trend57');
      svg.setAttribute('viewBox','0 0 100 24');svg.setAttribute('preserveAspectRatio','none');
      svg.setAttribute('aria-hidden','true');svg.append(document.createElementNS(ns,'polyline'));tile.append(svg);
    }
    const low=Math.min(...series),high=Math.max(...series);
    const data=series.map((v,i)=>i*100/(series.length-1)+','+(high>low?21-18*(v-low)/(high-low):12)).join(' ');
    if(svg.firstChild.getAttribute('points')!==data){
      svg.firstChild.setAttribute('points',data);
      if(!svg.children[1])svg.append(document.createElementNS(svg.namespaceURI,'polygon'));
      svg.children[1].setAttribute('points','0,24 '+data+' 100,24');
      if(!svg.children[2]){
        const dot=document.createElementNS(svg.namespaceURI,'circle');
        dot.setAttribute('cx','98');dot.setAttribute('r','1.4');svg.append(dot);
      }
      const last=high>low?21-18*(series[series.length-1]-low)/(high-low):12;
      svg.children[2].setAttribute('cy',last);
      if(tile.matches('.padKey'))tween102(svg.children[2],[{opacity:0},{opacity:1}],300);
    }
  }
  const glyphs102={
    micStatus:'M9 7a3 3 0 0 1 6 0v5a3 3 0 0 1-6 0ZM6 11v1a6 6 0 0 0 12 0v-1M12 18v3M9 21h6',
    soundStatus:'M4 10h3l5-4v12l-5-4H4ZM15 9q3 3 0 6M18 6q6 6 0 12',
    padMode:'M9 7h6Q20 5 21 16q0 4-5-1H8q-5 5-5 1Q4 5 9 7ZM6 11h4M8 9v4M15 12h.2M17 10h.2',
    sleepLeft:'M12 4v7M7 7a7 7 0 1 0 10 0',
    cpuPower:'M14 4 6 13h5l-1 7 8-10h-5Z',
    networkTotal:'M8 17V5m-4 4 4-4 4 4m4-2v12m-4-4 4 4 4-4',
    up:'M12 19V5M6 11l6-6 6 6',down:'M12 5v14m-6-6 6 6 6-6',
    frameMs:'M3 12h4l2-6 4 12 3-8 2 2h3',
    time:'M9 3h6M12 3v3M20 6l-2 2M19 13a7 7 0 1 1-14 0 7 7 0 1 1 14 0ZM12 9v4l3 2',
    gpuTemp:'M10 6a2 2 0 0 1 4 0v8a4 4 0 1 1-4 0ZM12 11v6M17 7h2M17 10h1'
  };
  function dial102(tile,id){
    const dial=node(tile,'div','','dial57');
    dial.setAttribute('aria-hidden','true');
    if(['clock','cpu','gpu','fan','ram','vram','ramFree','vramFree','stability','brightness','download'].includes(id)){
      dial.classList.add('needle57');return;
    }
    if(group57(id)===groups57[4]){dial.classList.add('bulb57');return;}
    const alias={padsConnected:'padMode',watts:'cpuPower',fps:'frameMs',low:'frameMs',cpuTemp:'gpuTemp'};
    const path=glyphs102[alias[id]||id];
    if(!path){mark55(dial,group57(id)===groups57[2]?7:0);return;}
    const ns='http://www.w3.org/2000/svg',svg=document.createElementNS(ns,'svg');
    svg.setAttribute('viewBox','0 0 24 24');svg.setAttribute('class','sensor102');
    const line=document.createElementNS(ns,'path');line.setAttribute('d',path);
    svg.append(line);dial.append(svg);
  }
  function live57(tile,id){
    tile.dataset.metric=id;
    const compact=tile.closest('.deckGrid')&&!tile.matches('.wide58,.tall58');
    if(compact||tile.matches('.wide58,.tall58')||tile.closest('.catalog57')){
      dial102(tile,id);
      if(compact)tile.querySelector('.dial57').classList.add('mini102');
    }
    const number=node(tile,'strong','—','value57');
    const meter=node(tile,'i','','track57');
    meter.setAttribute('aria-hidden','true');
    read57(tile,number,meter);
  }
  function read57(tile,number,bar){
    const id=tile.dataset.metric,rgb=group57(id)===groups57[4];
    const audio=id==='micStatus'||id==='soundStatus';
    const permitted=id==='clock'||(rgb?online.rgb:can(audio?4:1));
    const now=new Date();
    let value=measurement102(stats,id),unit=units102[id]||metrics[id]?.[1]||'';
    if(id==='padsConnected'&&!valid102(value))value=null;
    if(id==='padMode')value=padLabels102.get(value);
    if(audio){
      const state=id==='micStatus'?online.mic60:online.sound60;
      value=state===0?'Activo':state===1?'Silenciado':null;
    }
    if(id==='sleepLeft'){
      const s=stats.timer;
      value=!valid102(s)?null:s===0?'Inactivo':[s/3600,s/60%60,s%60].map(v=>String(Math.floor(v)).padStart(2,'0')).join(':');
    }
    if(id==='fps'||id==='low')unit='';
    if(id==='time'&&!value)value='Sin juego';
    if(id==='clock')value=String(now.getHours()).padStart(2,'0')+':'+String(now.getMinutes()).padStart(2,'0');
    if(id==='scene')value=online.on?['Fijo','Pantalla','Juegos'][online.mode]:'Apagado';
    if(id==='brightness'){value=online.brightness;unit=' %';}
    if(id==='baseColor')value='#'+Number(online.color||0).toString(16).padStart(6,'0').toUpperCase();
    if(id==='leds')value=online.leds;
    const stale=stale60()&&!rgb&&!audio&&id!=='clock';
    const label=!permitted?'Sin acceso':stale?'En pausa':value==null||value===''?'Sin señal':String(value)+unit;
    const live=permitted&&!stale&&value!=null&&value!=='';
    if(number.textContent!==label){
      if(number.textContent!=='—'){
        tween102(number,[{opacity:.55,transform:'translateY(2px)'},{opacity:1,transform:'none'}],230);
        tween102(tile.querySelector('.sensor102'),[{transform:'scale(.86)',opacity:.45},{transform:'scale(1.05)',offset:.65},{transform:'scale(1)',opacity:1}],300);
      }
      number.textContent=label;
      number.style.setProperty('--chars102',String(Math.max(4,label.length)));
    }
    tile.classList.toggle('noSignal57',!live);
    const cap=['cpu','gpu','fan','download','brightness','stability'].includes(id)?100:
      id==='ramFree'?stats.ramMax:id==='vramFree'?stats.vramMax:stats[id+'Max'];
    const amount=cap&&live?Math.min(100,Math.max(0,Number(value)*100/cap)):null;
    bar.hidden=amount===null;
    if(amount!==null)bar.style.setProperty('--amount',amount+'%');
    const dial=tile.querySelector('.dial57');
    if(dial){
      if(audio)dial.classList.toggle('muted102',live&&value==='Silenciado');
      dial.style.setProperty('--position',((id==='clock'?now.getSeconds()/60:amount/100)*270-135)+'deg');
      if(rgb)dial.style.setProperty('--bulb',live?'var(--scene)':'transparent');
    }
    graph57(tile,id);
    const desc=tile.querySelector('span')?.textContent||indicators57[id];
    tile.setAttribute('aria-label',desc+' · '+label);
  }
  function action60(tile,k,slot){
    const target=tile.querySelector(".action58");if(!target)return;
    const second=k.alternate&&flipped.has(slot),id=second?k.alternate:k.id;
    let label=actions[id]?.[0]||"Abrir juego";
    if(id==="mic"&&can(4)&&online.mic60>=0)label=online.mic60===1?"Activar mic.":"Silenciar mic.";
    if(id==="silent"&&can(4)&&online.sound60>=0)label=online.sound60===1?"Activar audio":"Silenciar";
    if(id==="toggle"&&online.rgb)label=online.on?"Apagar luz":"Encender luz";
    if(!second&&k.steps?.length)label+=" +"+k.steps.length;
    if(k.folder)label="Abrir "+(k.folder==="home"?"General":k.folder);
    if(!available(id)&&!k.folder)label="Sin acceso";
    if(target.textContent!=="↗ "+label)target.textContent="↗ "+label;
    const reading=tile.querySelector('.value57')?.textContent;
    tile.setAttribute("aria-label",k.title+(reading?' · '+reading:'')+" · "+label);
  }
  function updateTiles57(){
    if(paused||document.hidden||page!==2)return;
    document.querySelectorAll('.padKey[data-metric]').forEach(tile=>{read57(tile,tile.querySelector('.value57'),tile.querySelector('.track57'));tile.label60?.();});
  }
  function catalog57(pick){
    const dialog=sheet('Widgets');dialog.classList.add('catalog57');
    node(dialog,'p','Elige qué quieres ver. Puedes cambiar la acción de la tecla por separado.');
    const tabs=node(dialog,'div','','filters57'),area=node(dialog,'div','','catalogGrid57');
    function drawWidgets(g){
      for(const [n,b] of [...tabs.children].entries())b.setAttribute('aria-pressed',groups57[n]===g);
      area.replaceChildren();
      for(const id of g.slice(2)){
        const tile=button(area,'',()=>{pick(id,g[1]);dialog.close();},'padKey');
        tile.dataset.tone=g[1];
        live57(tile,id);
        if(notes102[id]){tile.title=notes102[id];tile.setAttribute('aria-description',notes102[id]);}
        node(tile,'span',indicators57[id]);
      }
    }
    groups57.forEach(g=>button(tabs,g[0],()=>drawWidgets(g)));
    drawWidgets(groups57[0]);
    node(dialog,'small','Sin señal indica que falta una lectura. Activa los permisos correspondientes si aparece Sin acceso.');

  }
  // Match Layout58 on Windows. Anchor cells own the data, covered cells remain null.
  function slots58(p,at,k){
    const w=k?.wide||1,h=k?.tall||1;
    if(at<0||at>=90||w<1||h<1||at%p.cols+w>p.cols||Math.floor(at/p.cols)%p.rows+h>p.rows||at+(h-1)*p.cols+w>90)return null;
    return Array.from({length:w*h},(_,i)=>at+Math.floor(i/w)*p.cols+i%w);
  }
  function anchor58(p,i,w,h){
    const n=p.rows*p.cols;
    return Math.floor(i/n)*n+Math.min(Math.floor(i/p.cols)%p.rows,p.rows-h)*p.cols+Math.min(i%p.cols,p.cols-w);
  }
  function arrange58(p,from=-1,target=-1,key=null){
    const result=[],used=new Set(),pending=[];
    function put(i,k){
      const area=slots58(p,i,k);
      if(!area||area.some(j=>used.has(j)))return false;
      area.forEach(j=>used.add(j));result[i]=k;return true;
    }
    if(key&&!put(target,key))return null;
    p.keys.forEach((k,i)=>{if(k&&i!==from&&!put(i,k))pending.push(k);});
    const size=k=>(k.wide||1)*(k.tall||1);
    for(const k of pending.sort((a,b)=>size(b)-size(a))){
      if(from>=0&&put(from,k))continue;
      let i=0;while(i<90&&!put(i,k))i++;
      if(i===90)return null;
    }
    return Array.from(result,k=>k||null);
  }
  // Compute each frame from the snapshot at pointerdown, never from the previous frame.
  function project59(p,i,edge,dx,dy){
    const original=p.keys[i],n=p.cols*p.rows;
    let x=i%p.cols,y=Math.floor(i/p.cols)%p.rows,w=original.wide||1,h=original.tall||1;
    let right=x+w,bottom=y+h;
    if(!edge){
      x=Math.max(0,Math.min(p.cols-w,x+dx));y=Math.max(0,Math.min(p.rows-h,y+dy));
    }else{
      if(edge.includes('w'))x=Math.max(0,Math.min(right-1,x+dx));
      if(edge.includes('e'))right=Math.max(x+1,Math.min(p.cols,right+dx));
      if(edge.includes('n'))y=Math.max(0,Math.min(bottom-1,y+dy));
      if(edge.includes('s'))bottom=Math.max(y+1,Math.min(p.rows,bottom+dy));
      w=right-x;h=bottom-y;
    }
    const at=Math.floor(i/n)*n+y*p.cols+x;
    const keys=arrange58(p,i,at,{...original,wide:w,tall:h});
    return {at,keys,x,y,w,h,changed:at!==i||w!==(original.wide||1)||h!==(original.tall||1)};
  }
  let cancel59=null;
  function direct59(area,p,draw){
    let gesture=null,blockUntil=0;
    area.addEventListener('click',e=>{
      if(e.detail&&performance.now()<blockUntil){e.stopImmediatePropagation();e.preventDefault();}
    },true);
    area.oncontextmenu=e=>{if(e.target.closest('[data-slot]'))e.preventDefault();};
    area.addEventListener('pointerdown',e=>{
      if(!e.isPrimary||e.button!==0||gesture||moving>=0||saving)return;
      const tile=e.target.closest('[data-slot]');
      if(!tile)return;
      const i=Number(tile.dataset.slot),edge=e.target.closest('.grip59')?.dataset.edge||'';
      const bounds=area.getBoundingClientRect(),style=getComputedStyle(area);
      const cols=style.gridTemplateColumns,rows=style.gridTemplateRows;
      const cg=parseFloat(style.columnGap)||0,rg=parseFloat(style.rowGap)||0;
      const centers=(list,gap,at)=>{
        const sizes=list.split(/\s+/).map(parseFloat);
        const centers=[];let offset=0;
        for(const length of sizes){centers.push(offset+length/2);offset+=length+gap;}
        return change=>{
          let nearest=at;
          for(let j=0;j<centers.length;j++){
            if(Math.abs(centers[j]-centers[at]-change)<Math.abs(centers[nearest]-centers[at]-change))nearest=j;
          }
          return nearest-at;
        };
      };
      const stepX=centers(cols,cg,i%p.cols+(edge.includes('e')?(p.keys[i].wide||1)-1:0));
      const stepY=centers(rows,rg,Math.floor(i/p.cols)%p.rows+(edge.includes('s')?(p.keys[i].tall||1)-1:0));
      const before=area.scrollLeft;
      let x=e.clientX,y=e.clientY,active=false,raf=0,plan=null,last='',badge;
      blockUntil=0;
      const id=e.pointerId;
      gesture={id};
      if(tile.hasPointerCapture&&e.isTrusted)tile.setPointerCapture(id);
      const update=()=>{
        raf=0;
        if(!area.isConnected||!edit||document.hidden){finish(false);return;}
        const box=area.getBoundingClientRect();
        const above=box.top-49;
        const tipTop=above>64&&above<innerHeight-65?above:y>155?76:innerHeight-125;
        area.classList.toggle('docked59',tipTop===above);
        badge.style.top=tipTop+'px';
        const dx=stepX(x-e.clientX+area.scrollLeft-before+bounds.left-box.left);
        const dy=stepY(y-e.clientY+bounds.top-box.top);
        const token=dx+','+dy;
        if(last!==token){
          plan=project59(p,i,edge,dx,dy);
          last=token;
          area.querySelectorAll('.draw59').forEach(n=>n.remove());
          draw(plan.keys||p.keys,plan.keys?plan.at:i);
          area.classList.toggle('invalid59',!plan.keys);
          badge.textContent=plan.keys?plan.w+' × '+plan.h+'   ·   Col. '+(plan.x+1)+'   ·   Fila '+(plan.y+1)+'   ·   '+Math.ceil(plan.keys.length/(p.cols*p.rows))+' pág.':'No cabe aquí';
        }
      };
      function frame(){
        update();
        if(!gesture||!active)return;
        const r=area.getBoundingClientRect();
        const prev=area.scrollLeft,top=window.scrollY;
        if(x<r.left+23)area.scrollLeft-=10;
        if(x>r.right-23)area.scrollLeft+=10;
        const navY=(document.querySelector('.saveBar60')||nav).getBoundingClientRect().top;
        const floor=navY>innerHeight/2?Math.min(innerHeight,navY):innerHeight;
        if(y<60&&r.top<0)window.scrollBy(0,-10);
        if(y>floor-26&&r.bottom>floor)window.scrollBy(0,10);
        if(area.scrollLeft!==prev||window.scrollY!==top)raf=requestAnimationFrame(frame);
      }
      function move(event){
        if(event.pointerId!==id)return;
        x=event.clientX;y=event.clientY;
        if(!active){
          if(Math.max(Math.abs(x-e.clientX),Math.abs(y-e.clientY))<6)return;
          active=true;
          area.style.gridTemplateColumns=cols;area.style.gridTemplateRows=rows;
          area.classList.add('direct59');
          badge=node(document.body,'output','','feedback59');
        }
        if(event.cancelable)event.preventDefault();
        if(!raf)raf=requestAnimationFrame(frame);
      }
      function end(event){
        if(event.pointerId!==id)return;
        if(raf)cancelAnimationFrame(raf);
        if(active&&event.type==='pointerup'){x=event.clientX;y=event.clientY;update();}
        finish(event.type==='pointerup');
      }
      function esc(event){if(event.key==='Escape'){event.preventDefault();finish(false);}}
      function cancel(){finish(false);}
      function finish(commit){
        if(!gesture)return;
        gesture=null;cancel59=null;
        window.removeEventListener('pointermove',move);
        window.removeEventListener('pointerup',end);
        window.removeEventListener('pointercancel',end);
        window.removeEventListener('keydown',esc);
        window.removeEventListener('blur',cancel);
        document.removeEventListener('visibilitychange',cancel);
        tile.removeEventListener('lostpointercapture',end);
        cancelAnimationFrame(raf);
        if(!active)return;
        blockUntil=performance.now()+350;
        area.classList.remove('direct59','invalid59','docked59');
        area.style.gridTemplateColumns='';area.style.gridTemplateRows='';
        area.querySelectorAll('.draw59').forEach(n=>n.remove());
        badge.remove();
        if(!commit||!area.isConnected)return;
        if(!plan?.keys){toast('Sin espacio. Conservamos el diseño.');return;}
        if(!plan.changed)return;

        p.keys=plan.keys;
        const scroll=area.scrollLeft;
        renderDeck();
        const next=document.querySelector('#deckBody .deckGrid');
        if(next)next.scrollLeft=scroll;
      }
      cancel59=cancel;
      window.addEventListener('pointermove',move,{passive:false});
      window.addEventListener('pointerup',end);
      window.addEventListener('pointercancel',end);
      window.addEventListener('keydown',esc);
      window.addEventListener('blur',cancel);
      document.addEventListener('visibilitychange',cancel);
      tile.addEventListener('lostpointercapture',end);
    });
  }
  async function editKey(p,i){
    const orig=p.keys[i];
    const d=sheet('Editar tecla '+(i+1));d.classList.add('studio52','actionEditor102');
    const preview=node(d,'div','','preview52');
    const previewButton=node(preview,'div','','padKey');
    let wide=orig?.wide||1,tall=orig?.tall||1;
    const sizing=node(d,'div','','sizeBar58');
    const dimensions=button(sizing,'',()=>{
      const dialog=sheet('Tamaño de la tecla');
      node(dialog,'p','Toca la esquina opuesta para definir el ancho y el alto.');
      const matrix=node(dialog,'div','','matrix58');
      matrix.style.setProperty('--cols',p.cols);
      let w=wide,h=tall;
      const note=node(dialog,'p');note.setAttribute('aria-live','polite');
      const accept=button(dialog,'Vista previa',()=>{wide=w;tall=h;render();dialog.close();},'primary');
      function refresh(){
        const layout=arrange58(p,i,anchor58(p,i,w,h),{wide:w,tall:h});
        [...matrix.children].forEach((b,j)=>{
          const x=j%p.cols+1,y=Math.floor(j/p.cols)+1;
          b.classList.toggle('in58',x<=w&&y<=h);b.setAttribute('aria-pressed',x===w&&y===h);
        });
        accept.disabled=!layout;
        note.textContent=layout?w+' × '+h+' · '+Math.ceil(layout.length/(p.cols*p.rows))+' pág. · Las teclas desplazadas se reubicarán.':'No hay espacio suficiente. Prueba un tamaño menor.';
      }
      for(let row=1;row<=p.rows;row++)for(let col=1;col<=p.cols;col++){
        button(matrix,col+' × '+row,()=>{w=col;h=row;refresh();});
      }
      refresh();
    });
    const all=Object.fromEntries(Object.keys(actions).filter(available).map(k=>[k,actions[k][0]]));
    if(orig&&!all[orig.id])all[orig.id]=orig.title;
    const bar57=node(d,'div','','row label57');node(bar57,'label','Mostrar en la tecla');
    button(bar57,'Ver widgets',()=>catalog57((id,c)=>{
      display.value=id;display.dispatchEvent(new Event('change',{bubbles:true}));
      palette.children[c].click();
    }));
    const display=select(d,{'':'Icono de la acción',...Object.fromEntries(Object.entries(indicators57).map(([k,v])=>[k,'Widget · '+v]))},'Icono o widget');
    display.value=orig?.metric||'';
    if(!can(1))node(d,'small','Para ver los datos activa Estadísticas en los permisos del teléfono.');
    const actionRow=node(d,'div','','row label57');node(actionRow,'label','Al pulsar');
    const picker=select(d,all,'Acción');
    let appLibrary=null,actionChosen=false;
    function attachActions(b){
      if(!appLibrary)return;
      b.deckChoices102=appLibrary;
      b.dispatchEvent(new Event('catalog102'));
    }
    const jump=can(2)?button(actionRow,'Aplicaciones',()=>{
      if(!appLibrary)return;
      picker.quick102='Apps';picker.nextElementSibling?.click();
    }):null;
    if(jump)jump.disabled=true;
    if(orig)picker.value=orig.id;
    node(d,'label','Nombre visible');const text=node(d,'input');text.maxLength=60;text.value=orig?.title||picker.selectedOptions[0]?.text||'';
    picker.onchange=()=>{actionChosen=true;if(!display.value)text.value=picker.selectedOptions[0].text.slice(0,60);};
    display.onchange=()=>{
      if(display.value&&!orig&&!actionChosen){
        const default57=({micStatus:'mic',soundStatus:'silent',sleepLeft:'tools'})[display.value]||(group57(display.value)===groups57[4]?'lights':'monitor');
        if(all[default57])picker.value=default57;
      }
      text.value=indicators57[display.value]||picker.selectedOptions[0]?.text.slice(0,60)||'';
    };
    node(d,'label','Color');const palette=node(d,'div','','swatches');let tone=orig?.tone??0;
    tones.forEach((name,n)=>{
      const b=button(palette,'',()=>{tone=n;[...palette.children].forEach((c,j)=>c.setAttribute('aria-pressed',j===n));});
      b.dataset.tone=n;b.setAttribute('aria-label',name);b.setAttribute('aria-pressed',n===tone);
    });
    const extra=node(d,'details'),summary=node(extra,'summary','Gestos, panel y secuencia');
    const symbols=node(d,'div','','symbols52');
    const badge=node(symbols,'input');badge.placeholder='Icono';badge.setAttribute('aria-label','Emoji o iniciales');
    for(const icon of ['🎮','🎧','⚡','🎥','✦','↺']){
      const key=button(symbols,icon,()=>{badge.value=icon==='↺'?'':icon;render();});
      if(icon==='↺')key.setAttribute('aria-label','Recuperar icono de la acción');
    }
    d.insertBefore(symbols,extra);badge.maxLength=8;badge.value=orig?.badge||'';
    const choose=(name,val,opts)=>{
      node(extra,'label',name);const b=select(extra,{'':'Ninguno',...opts},name);
      if(val&&!opts[val])b.append(new Option(val,val));
      b.value=val||'';return b;
    };
    const folder=choose('Abrir panel en lugar de la acción',orig?.folder,Object.fromEntries(draft.panels.filter(x=>x!==p).map(x=>[x.name,x.name==='home'?'General':x.name])));
    const hold=choose('Mantener pulsado',orig?.hold,all);
    const alternate=choose('Alternar con esta acción al siguiente toque',orig?.alternate,all);
    node(extra,'p','La acción principal va primero. Abrir una pantalla termina la secuencia.');
    const steps=[],opts={...all,wait250:'Pausa · 250 ms',wait500:'Pausa · 500 ms',wait1000:'Pausa · 1 s',wait2000:'Pausa · 2 s'};
    const addStep=val=>{
      if(steps.length>=8)return;
      const b=choose('Paso '+(steps.length+2),val,opts);steps.push(b);attachActions(b);
      extra.append(add);add.hidden=steps.length===8;
    };
    const add=button(extra,'＋ Añadir paso',()=>addStep(''));
    (orig?.steps||[]).forEach(addStep);
    const stages=node(preview,'div','','previewMeta52');
    node(stages,'small','VISTA PREVIA');
    const place=node(stages,'div','','previewGrid52');
    place.style.gridTemplateColumns='repeat('+p.cols+',1fr)';
    const perPage=p.rows*p.cols;
    const offset=Math.floor(i/perPage)*perPage;
    for(let n=0;n<perPage;n++){
      const mark=node(place,'i');mark.dataset.tone=p.keys[offset+n]?.tone??6;
      mark.classList.toggle('used',!!p.keys[offset+n]);
      if(offset+n===i)mark.classList.add('marked');
    }
    const desc=node(stages,'span');
    const render=()=>{
      const k=picker.value;
      const btn=previewButton;
      btn.replaceChildren();btn.dataset.tone=tone;
      delete btn.dataset.metric;btn.classList.remove('noSignal57');symbols.hidden=!!display.value;
      if(display.value)live57(btn,display.value);
      else if(badge.value.trim()||folder.value)node(btn,'b',badge.value.trim()||'▤');
      else symbol(btn,k,actions[k]?.[1]||'open');
      node(btn,'span',text.value.trim()||picker.selectedOptions[0]?.text||'Acción');
      dimensions.textContent='Tamaño     '+wide+' × '+tall+'     ›';
      const anchor=anchor58(p,i,wide,tall),key={wide,tall,tone};
      const packed=arrange58(p,i,anchor,key);
      const slots=new Set(slots58(p,anchor,key));
      [...place.children].forEach((mark,n)=>{
        const marked=slots.has(offset+n);
        mark.classList.toggle('marked',marked);
        mark.classList.toggle('used',!!packed?.[offset+n]);
        mark.dataset.tone=marked?tone:packed?.[offset+n]?.tone??6;
      });
      const count=1+steps.filter(b=>b.value).length;
      desc.textContent=folder.value?'Abre '+folder.value:[count===1?'1 acción':count+' pasos',hold.value?'Mantener':'',alternate.value?'Alternar':''].filter(Boolean).join(' · ');
      if(hold.value||count>1||alternate.value)node(btn,'em',[hold.value?'◷':'',count>1?'×'+count:'',alternate.value?'⇄':''].join(''));
    };
    d.addEventListener('input',render);d.addEventListener('change',render);
    palette.addEventListener('click',render);render();
    const footer=node(d,'div','','apply52');
    button(footer,'Aplicar al Deck',()=>{
      if(!picker.value)return;
      const item={wide,tall,metric:display.value,badge:badge.value.trim(),folder:folder.value,hold:hold.value,alternate:alternate.value,steps:steps.map(b=>b.value).filter(Boolean),id:picker.value,title:(text.value.trim()||picker.selectedOptions[0].text).slice(0,60),tone};
      const packed=arrange58(p,i,anchor58(p,i,wide,tall),item);
      if(!packed)return toast('No cabe en el panel. Elige un tamaño menor.');
      p.keys=packed;d.close();renderDeck();
    },'primary');
    if(orig){
      const manage=node(d,'div','','manage52');d.insertBefore(manage,footer);
      button(manage,'Mover',()=>{moving=i;d.close();renderDeck();});
      button(manage,'Vaciar',()=>{p.keys[i]=null;d.close();renderDeck();},'danger');
    }
    if(can(2)){
      const hint=node(d,'small','Buscando juegos y aplicaciones…');d.insertBefore(hint,footer);
      try{
        const list=await api('library');
        if(!d.isConnected||!can(2)||paused)return;
        catalogue152(list);
        appLibrary=choices102(list.apps);
        for(const b of [picker,hold,alternate,...steps])attachActions(b);
        if(jump)jump.disabled=!appLibrary.apps.size;
        hint.remove();
      }catch{hint.textContent='Biblioteca no disponible.';}
    }
  }
  function panelName60(p){return p.name==='home'?'General':p.name;}
  function unique60(wanted,except){
    const bad=name=>['home','auto'].includes(name.toLowerCase())||draft.panels.some(p=>p!==except&&p.name.toLowerCase()===name.toLowerCase());
    let name=wanted,n=2;
    while(bad(name)){
      const suffix=' '+n++;
      name=wanted.slice(0,96-suffix.length)+suffix;
    }
    return name;
  }
  // Use real anchor geometry for the miniature. Covered slots must stay empty.
  function miniature60(root,p,n){
    const mini=node(root,'div','','miniature60');
    mini.style.gridTemplateColumns='repeat('+p.cols+',1fr)';
    mini.style.gridTemplateRows='repeat('+p.rows+',1fr)';
    mini.setAttribute('aria-hidden','true');
    const count=p.rows*p.cols,skip=new Set();
    for(let j=0;j<count;j++){
      const i=n*count+j,k=p.keys[i];if(skip.has(i)||i>=90)continue;
      const cell=node(mini,'i');
      cell.style.gridColumn=(j%p.cols+1)+' / span '+(k?.wide||1);
      cell.style.gridRow=(Math.floor(j/p.cols)+1)+' / span '+(k?.tall||1);
      if(k){
        cell.dataset.tone=k.tone;
        for(const pos of slots58(p,i,k))skip.add(pos);
      }
    }
    return mini;
  }
  function download60(kind,p,n){
    let file,title;
    if(kind==='deck'){
      file={format:'luma.deck',version:1,layout:validateDeck60({...draft,revision:0})};
      title='Deck';
    }else{
      let panel=p;
      if(kind==='page'){
        const count=p.cols*p.rows;
        panel={...p,keys:p.keys.slice(count*n,count*(n+1)),pageNames:[pageTitle60(p,n)]};
      }
      file={format:'luma.'+kind,version:1,panel};
      title=panelName60(p)+(kind==='page'?' - '+pageTitle60(p,n):'');
    }
    const url=URL.createObjectURL(new Blob([JSON.stringify(file)],{type:'application/json'}));
    const a=document.createElement('a');
    a.download='Luma - '+title.replace(/[^\p{L}\p{N} ._-]/gu,'-').trim().slice(0,90)+' - '+new Date().toISOString().slice(0,10)+'.json';
    a.href=url;document.body.append(a);a.click();a.remove();setTimeout(()=>URL.revokeObjectURL(url),30000);
  }
  function panelPage60(p,n){
    const count=p.cols*p.rows;
    return {keys:p.keys.slice(n*count,(n+1)*count),title:p.pageNames?.[n]||''};
  }
  function appendPage60(p,entry){
    const count=p.cols*p.rows,total=pages60(p);
    while(entry.keys.length&&!entry.keys.at(-1))entry.keys.pop();
    if(total*count>=90||total*count+entry.keys.length>90)throw Error('No hay espacio para otra página en este panel.');
    const names=Array.from({length:total},(_,j)=>p.pageNames?.[j]||'');
    names.push(entry.title);
    const keys=p.keys.slice();keys.length=total*count;keys.push(...entry.keys);
    const result={...p,keys,pageNames:names};
    if(keys.some((k,i)=>k&&!slots58(result,i,k)))throw Error('La última página no tiene suficientes casillas.');
    return result;
  }
  function checkImport60(obj,index){
    const invalid=()=>{throw Error('Selecciona un archivo JSON de Luma Deck, panel o página de la versión 1.');};
    if(!obj||obj.version!==1||typeof obj.format!=='string'||Object.keys(obj).length!==3)invalid();
    const next=clone(draft),target=next.panels[index];
    let result,name,at=0,kind;
    if(obj.format==='luma.deck'){
      result=validateDeck60(obj.layout);
      result.revision=draft.revision;name='home';kind='Reemplazar el Deck completo';
    }else{
      const entry=obj.panel;
      if(!entry||typeof entry.name!=='string'||!entry.name.trim()||entry.name.length>96)invalid();
      if(obj.format==='luma.panel'){
        entry.name=unique60(entry.name==='home'?'General':entry.name);
        next.panels.push(entry);name=entry.name;kind='Añadir panel · '+name;
      }else if(obj.format==='luma.page'){
        if(entry.rows!==target.rows||entry.cols!==target.cols)throw Error('La página necesita un panel de '+entry.cols+' columnas y '+entry.rows+' filas.');
        if(!Array.isArray(entry.keys)||pages60(entry)!==1)invalid();
        const sample=clone(next);
        sample.panels[index]={...entry,name:target.name};
        validateDeck60(sample);
        at=pages60(target);name=target.name;
        next.panels[index]=appendPage60(target,panelPage60(entry,0));
        kind='Añadir una página a '+panelName60(target);
      }else invalid();
      result=validateDeck60(next);
    }
    if(new TextEncoder().encode(JSON.stringify(result)).length>65000)throw Error('La importación excede el límite de 65 kB.');
    return {result,name,at,kind};
  }
  async function reviewImport60(file,manager,p,report){
    if(file.size>96000)throw Error('Archivo demasiado grande. Usa un archivo de Luma de hasta 96 kB.');
    let obj;
    try{obj=JSON.parse((await file.text()).replace(/^\uFEFF/,''));}catch{throw Error('El archivo no contiene JSON válido.');}
    if(!manager.open||!draft||!draft.panels.includes(p))return;
    const {result,name,at,kind}=checkImport60(obj,draft.panels.indexOf(p));
    const d=sheet('Revisar importación');d.classList.add('panels60');
    node(d,'h3',kind);node(d,'p',short60(result));
    let blocked=0;
    const reportCards=node(d,'div','','review60');
    for(const panel of result.panels){
      if(obj.format!=='luma.deck'&&panel.name!==name)continue;
      const card=node(reportCards,'details');
      const summary=node(card,'summary');miniature60(summary,panel,panel.name===name?at:0);
      node(summary,'strong',panelName60(panel)+' · '+pages60(panel)+' pág.');
      const describe=id=>actions[id]?.[0]||(id.startsWith('wait')?'Pausa '+id.slice(4)+' ms':'App · '+id.slice(3));
      panel.keys.forEach((k,i)=>{
        if(!k)return;
        const all=[k.id,...(k.steps||[]),k.hold,k.alternate].filter(Boolean);
        const limited=all.some(v=>!v.startsWith('wait')&&!available(v));if(limited)blocked++;
        const text=node(card,'p');
        node(text,'b',(i+1)+' · '+k.title+(limited?' · Restringida':''));
        node(text,'small',[k.folder?'Abrir '+k.folder:[k.id,...(k.steps||[])].map(describe).join(' → '),k.hold?'Mantener · '+describe(k.hold):'',k.alternate?'Alternar · '+describe(k.alternate):''].filter(Boolean).join(' · '));
      });
    }
    if(blocked)node(d,'p',blocked+' teclas con acciones restringidas. Importar no concede permisos.');
    node(d,'p','Abre cada panel para ver sus acciones. Las aplicaciones deben existir en esta PC. Puedes deshacer antes de guardar.');
    button(d,'Aplicar al borrador',()=>{
      if(!manager.open||!edit)return;
      draft=result;override=name;padPage=at;moving=-1;d.close();manager.close();renderDeck();
    },'primary');
    report.textContent='';
  }
  function manage60(p){
    const d=sheet('Paneles y páginas');d.classList.add('panels60');
    const index=draft.panels.indexOf(p),n=padPage,total=pages60(p),count=p.cols*p.rows;
    const jump=(name,page=0)=>{moving=-1;override=name;padPage=page;d.close();renderDeck();};
    function group(title,detail){
      const section=node(d,'section');
      node(section,'h3',title);if(detail)node(section,'small',detail);
      return section;
    }
    function menu(root,items){
      const bar=node(root,'div','','options60');
      for(const [text,act,style,disabled] of items)button(bar,text,act,style).disabled=!!disabled;
      return bar;
    }
    function request(title,initial,accept,isPage=false){
      const modal=sheet(title);modal.classList.add('panels60');
      const input=node(modal,'input');input.maxLength=isPage?48:96;input.value=initial;
      input.placeholder=isPage?'Nombre de la página':'Nombre del panel';input.setAttribute('aria-label',input.placeholder);
      const message=node(modal,'p');message.setAttribute('role','alert');
      const ok=button(modal,'Aplicar',()=>{
        const name=input.value.trim();
        if(!name||/[\u0000-\u001f\u007f-\u009f]/.test(name)){message.textContent='Elige un nombre visible.';return;}
        if(!isPage&&unique60(name,title==='Renombrar panel'?p:null)!==name){message.textContent='Este nombre ya está en uso. Prueba otro.';return;}
        modal.close();accept(name);
      },'primary');
      input.onkeydown=e=>{if(!e.isComposing&&e.key==='Enter')ok.click();};
      input.focus();input.select();
    }
    function remove(){
      const links=draft.panels.filter(x=>x.keys.some(k=>k?.folder===p.name));
      const dialog=sheet('Eliminar panel');dialog.classList.add('panels60');
      node(dialog,'p','Se eliminará «'+p.name+'» con sus '+total+' páginas. Puedes deshacer el cambio antes de guardar.');
      let replacement;
      if(links.length){
        node(dialog,'p','Hay enlaces desde '+links.map(panelName60).join(', ')+'. Redirígelos a un panel distinto o elimina sus teclas.');
        replacement=select(dialog,{'':'Selecciona un destino'},'Destino de los enlaces');
        for(const x of draft.panels)if(x!==p&&!links.includes(x))replacement.add(new Option(panelName60(x),'panel:'+x.name));
        replacement.add(new Option('Eliminar también las teclas enlazadas','remove'));
      }
      const message=node(dialog,'p');message.setAttribute('role','alert');
      button(dialog,'Eliminar panel',()=>{
        if(replacement&&!replacement.value){message.textContent='Indica qué hacer con los enlaces.';return;}
        for(const x of links)x.keys=x.keys.map(k=>k?.folder!==p.name?k:replacement.value==='remove'?null:{...k,folder:replacement.value.slice(6)});
        draft.panels.splice(index,1);dialog.close();jump('home');
      },'danger');
    }
    const current=group(panelName60(p),'Panel  ·  '+p.cols+' × '+p.rows+'  ·  '+p.keys.filter(Boolean).length+' teclas');
    const picker=node(current,'div','','choices60');picker.setAttribute('aria-label','Cambiar de panel');
    draft.panels.forEach(x=>{
      const b=button(picker,'',()=>jump(x.name));
      b.setAttribute('aria-pressed',x===p);miniature60(b,x,x===p?n:0);node(b,'span',panelName60(x));
    });
    const full=draft.panels.length>=32;
    menu(current,[
      ['＋ Crear panel',()=>request('Crear panel','',name=>{
        draft.panels.push({name,cols:p.cols,rows:p.rows,keys:[]});jump(name);
      }), 'accent60',full],
      ['Duplicar panel',()=>request('Duplicar panel',unique60(panelName60(p).slice(0,83)+' · Copia'),name=>{
        draft.panels.push({...clone(p),name});jump(name,n);
      }), '',full],
      ...(index>0?[
        ['Renombrar panel',()=>request('Renombrar panel',p.name,name=>{
          for(const x of draft.panels)for(const k of x.keys)if(k?.folder===p.name)k.folder=name;
          p.name=name;jump(name,n);
        })],
        ['Eliminar panel',remove,'danger']
      ]:[])
    ]);
    const section=group(pageTitle60(p,n),'Página '+(n+1)+' de '+total);
    const pages=node(section,'div','','choices60');
    for(let j=0;j<total;j++){
      const b=button(pages,'',()=>jump(p.name,j));
      b.setAttribute('aria-pressed',j===n);miniature60(b,p,j);node(b,'span',pageTitle60(p,j));
    }
    const error=node(section,'p');error.setAttribute('role','alert');
    menu(section,[
      ['Renombrar página',()=>request('Renombrar página',pageTitle60(p,n),name=>{
        const names=p.pageNames??=[];while(names.length<=n)names.push('');
        names[n]=name;jump(p.name,n);
      },true)],
      ['Duplicar página',()=>{
        try{
          const entry=panelPage60(clone(p),n);entry.title=pageTitle60(p,n).slice(0,38)+' · Copia';
          draft.panels[index]=appendPage60(p,entry);jump(p.name,total);
        }catch(e){error.textContent=e.message;}
      },'',total*count>=90],
      ['Exportar página',()=>download60('page',p,n)],
      ['Eliminar página',()=>{
        if(!confirm('¿Eliminar «'+pageTitle60(p,n)+'» y todas sus teclas?'))return;
        p.keys.splice(n*count,count);p.pageNames?.splice(n,1);jump(p.name,Math.min(n,total-2));
      },'danger',total===1]
    ]);
    for(const list of [picker,pages]){
      if(list.childElementCount===1){list.inert=true;continue;}
      const active=list.querySelector('[aria-pressed=true]');
      list.scrollLeft=Math.max(0,active.offsetLeft-list.offsetLeft-(list.clientWidth-active.offsetWidth)/2);
    }
    const io=group('Copias portátiles','Guarda el diseño y tus favoritos en JSON. Los permisos y las sesiones permanecen en la PC.');
    const report=node(io,'p');report.setAttribute('role','alert');
    const input=node(io,'input');input.type='file';input.accept='.json,application/json';input.hidden=true;
    input.onchange=async()=>{
      const file=input.files[0];if(!file)return;
      input.value='';try{await reviewImport60(file,d,p,report);}catch(e){report.textContent=e.message;}
    };
    menu(io,[
      ['Exportar panel',()=>download60('panel',p)],
      ['Exportar Deck',()=>download60('deck')],
      ['Importar archivo',()=>input.click(),'accent60']
    ]);
  }
  function pages60(p){
    return Math.max(1,Math.ceil(p.keys.length/(p.cols*p.rows)),p.pageNames?.length||0);
  }
  function pageTitle60(p,n){return p.pageNames?.[n]||'Página '+(n+1);}
  function pageNav60(root,p,total){
    const panel=node(root,'div','','pager strip60');
    panel.setAttribute('aria-label','Páginas del panel');
    panel.setAttribute('role','group');
    function turn(step){
      padPage+=step;renderDeck();
      const nav=el('deckBody').querySelector('.strip60');
      if(nav){
        nav.querySelector('.title60')?.focus({preventScroll:true});
        nav.scrollIntoView({block:'nearest'});
      }
    }
    const previous=button(panel,'‹',()=>turn(-1));
    previous.setAttribute('aria-label','Página anterior');previous.disabled=padPage===0;
    const title=node(panel,'div','','title60');title.tabIndex=-1;
    title.setAttribute('aria-live','polite');
    node(title,'strong',pageTitle60(p,padPage));
    node(title,'small',(padPage+1)+' / '+total);
    const next=button(panel,'›',()=>turn(1));
    next.setAttribute('aria-label','Página siguiente');next.disabled=padPage+1>=total;
    if(edit&&total<Math.ceil(90/(p.rows*p.cols))){
      const add=button(panel,'＋ Página',()=>{
        const names=p.pageNames??=[];
        while(names.length<=total)names.push('');
        turn(total-padPage);
      },'addPage60');
      add.setAttribute('aria-label','Añadir página');
    }
  }
  function templateMenu152(d,p,data){
    if(data.panels.length>=32)return;
    const showcase=node(d,'div','','templates152');
    node(showcase,'h3','Crear desde una plantilla');
    node(showcase,'small','Revisa el borrador antes de guardarlo en la PC.');
    const offerings=[
      ['Partida','time',['monitor','games','mix','mic','find','clip','capture','keyboard','screen','lights','tools'],[0,3,4,2,3,1,1,5]],
      ['En equipo','micStatus',['mic','discord','mute','deaf','mix','up','down','clip','keyboard','tools'],[3,1,1,2,4,4,4,0]],
      ['Cine','clock',['play','silent','previous','lights','next','down','mix','up','toggle','tools'],[4,5,0,3,0,1,1,1]]
    ];
    for(const [name,metric,possible,tones] of offerings){
      const ids=possible.filter(available).slice(0,8);
      if(ids.length<3||!ids.includes(possible[0])&&name!=='Partida')continue;
      const keys=ids.map((id,i)=>({id,title:actions[id][0],tone:tones[i]}));
      keys[0].wide=2;
      if(can(1)&&ids[0]===possible[0])keys[0].metric=metric;
      keys.splice(1,0,null);
      const template={name,cols:3,rows:3,keys};
      const b=button(showcase,'',()=>{
        if(!d.open||layout!==data||edit||paused)return;
        if(begin60(p,()=>{
          override=unique60(name);padPage=0;
          draft.panels.push({...template,name:override});
        }))d.close();
      },'template152');
      b.setAttribute('aria-label','Crear panel · '+name);
      miniature60(b,template,0);
      const text=node(b,'span');
      node(text,'strong',name);
      node(text,'small',ids.slice(0,3).map(id=>actions[id][0]).join(' · '));
      node(b,'span','＋').setAttribute('aria-hidden','true');
    }
    if(!showcase.querySelector('button'))showcase.remove();
  }
  async function gameLink152(){
    const d=sheet('Deck por juego');d.classList.add('link152');
    const status=node(d,'p','Consultando los juegos de Luma…');status.setAttribute('role','status');
    try{
      const data=await api('library','',undefined,10000);
      if(!d.open||paused||!can(2)||!layout)return;
      catalogue152(data);
      const games=data.apps.filter(g=>key152(g.id)&&/^pn[0-9a-f]{32}$/.test(g.session127)&&g.source!=='Aplicaciones');
      if(!games.length){status.textContent='Sin juegos de Luma. Actualiza tu biblioteca en la PC y vuelve a intentarlo.';return;}
      games.sort((a,b)=>a.name.localeCompare(b.name,'es',{numeric:true}));
      const playing=games.find(g=>data.playing127===g.session127||data.playing127===g.id);
      status.textContent='Cuando Luma detecte el juego, este dispositivo mostrará tu panel. Al salir, volverás al panel habitual.';
      node(d,'label','Juego de Luma');
      const game=select(d,{},'Juego de Luma');
      for(const g of games){
        const note=[g.source,g.platform,playing===g?'En juego':'',links152.has(g.id)?'Vinculado':''].filter(Boolean).join(' · ');
        game.add(new Option(g.name+(note?'  ·  '+note:''),g.id));
      }
      game.value=(playing||games.find(g=>links152.has(g.id))||games[0]).id;
      node(d,'label','Panel al jugar');
      const target=select(d,{'':'Sin vínculo',...Object.fromEntries(layout.panels.map(x=>[x.name,panelName60(x)]))},'Panel al jugar');
      const preview=node(d,'div','','linked152');
      function draw(){
        preview.replaceChildren();
        const p=layout.panels.find(x=>x.name===target.value);
        if(!p){node(preview,'small','Se usará tu selección habitual.');return;}
        miniature60(preview,p,0);
        const text=node(preview,'div');node(text,'strong',panelName60(p));
        node(text,'small',p.cols+' × '+p.rows+'   ·   '+p.keys.filter(Boolean).length+' teclas');
      }
      target.onchange=draw;
      game.onchange=()=>{
        target.value=links152.get(game.value)||'';
        if(target.selectedIndex===-1)target.value='';
        target.dispatchEvent(new Event('change',{bubbles:true}));
      };
      game.onchange();
      button(d,'Guardar en este dispositivo',()=>{
        if(paused||!can(2)||!d.open)return;
        if(!target.value)links152.delete(game.value);
        else{
          if(links152.size>=250&&!links152.has(game.value)){status.textContent='Ya tienes 250 juegos vinculados. Quita un vínculo para añadir otro.';return;}
          links152.set(game.value,target.value);
        }
        const saved=keep60('links152',links152.size?[...links152]:null);
        if(playing?.id===game.value||active152?.id===game.value){
          active152=playing||null;override='';padPage=0;trail.length=0;renderDeck();
        }
        d.close();toast(saved?(target.value?'Panel vinculado':'Vínculo eliminado'):'Cambio disponible solo durante esta sesión.');
      },'primary');
    }catch{if(d.open)status.textContent='No se pudo consultar la biblioteca. Vuelve a probar con Luma conectado.';}
  }
  function choosePanel100(p,data){
    const d=sheet('Mi Deck');d.classList.add('choosePanel100');
    node(d,'strong',p.name==='home'?'General':p.name);
    const section=node(d,'div','','deckSettings');
    const picker=select(section,{'':'Automático',...Object.fromEntries(data.panels.map(x=>[x.name,panelName60(x)]))},'Panel');
    picker.value=override||'';
    picker.onchange=()=>{
      override=picker.value;trail.length=0;padPage=0;d.close();renderDeck();
    };
    if(can(2)){
      const link=button(d,'',()=>{d.close();return gameLink152();},'autoPanel152');
      link.setAttribute('aria-label','Deck por juego');
      navigationIcon115(link,paths[3]);
      const label=node(link,'span');
      node(label,'strong','Deck por juego');
      node(label,'small',active152?.name||'Elige qué panel abrir en cada partida');
      node(link,'span','›').setAttribute('aria-hidden','true');
    }
    if(typeof navigator.vibrate==='function'){
      const pulse=button(d,'Vibración al pulsar',()=>{
        haptics152=!haptics152;pulse.setAttribute('aria-checked',haptics152);
        keep60('pulse152',haptics152||null);vibrate152();
      },'pulse152');
      pulse.setAttribute('role','switch');pulse.setAttribute('aria-checked',haptics152);
    }
    if(profile&&profile.trim()&&!['home','auto'].includes(profile.toLowerCase())&&profile.length<=96&&!data.panels.some(x=>x.name.toLowerCase()===profile.toLowerCase())&&data.panels.length<32)
      button(d,'Crear para '+profile,()=>{d.close();begin60(p,()=>{override=profile;draft.panels.push({...clone(p),name:profile});padPage=0;});});
    if(['draft','apartado','saved','conflict'].some(k=>recover60(k)))
      button(d,'Historial de copias',()=>{d.close();history60();});
    templateMenu152(d,p,data);
    if(p.keys.some(k=>k?.metric&&!k.hold))node(d,'p','Mantén pulsado un widget para ampliar la lectura.');
  }
  function renderDeck(){
    cancel59?.();
    const body=el('deckBody');if(!body||!layout)return;
    body.replaceChildren();
    const data=edit?draft:layout,p=panelFor(data),count=p.cols*p.rows;
    if(edit)snapshot60();
    const total=pages60(p);
    padPage=Math.max(0,Math.min(padPage,total-1));
    let buttons;
    const top=node(body,'div','','deckHeading'),header=node(top,'div');
    const name=p.name==='home'?'Mi Deck':p.name;
    if(edit){
      const title=node(header,'h2',name);title.title=name;
    }else{
      const chooser=button(header,'',()=>choosePanel100(p,data),'chooseDeck100');
      chooser.setAttribute('aria-haspopup','dialog');chooser.setAttribute('aria-label','Elegir panel · '+name);
      node(chooser,'strong',name);node(chooser,'span','⌄');
      if(recover60('draft'))chooser.classList.add('pending100');
    }
    if(edit){
      const manager=button(top,'Paneles',()=>manage60(p),'openPanels60');
      manager.setAttribute('aria-label','Paneles y páginas');manager.setAttribute('aria-haspopup','dialog');
      symbol(manager,'tools');
      buttons=node(body,'div','','saveBar60');
      button(buttons,'Cancelar',()=>{
        if(JSON.stringify(draft)!==JSON.stringify(layout)&&!confirm('¿Descartar los cambios de esta edición?'))return;
        keep60('draft',null);leaveEdit60();
      });
      button(buttons,'Guardar',async()=>{
        const copy=clone(draft);
        for(const item of copy.panels)while(item.keys.length&&!item.keys.at(-1))item.keys.pop();
        if(!await writeLayout(copy))return;
        keep60('draft',null);leaveEdit60();toast('Panel sincronizado');
      },'primary');
      const settings=node(body,'div','','deckSettings');
      const size=(key,a,b,title)=>{
        const options={};for(let i=a;i<=b;i++)options[i]=i+' '+title;
        const x=select(settings,options,title);x.value=p[key];
        x.onchange=()=>{
          const resized={...p,[key]:Number(x.value)},keys=arrange58(resized);
          if(!keys){toast('Reduce primero las teclas que no caben.');x.value=p[key];renderDeck();return;}
          if((p.pageNames?.length||0)>Math.ceil(90/(resized.rows*resized.cols))){
            toast('Reduce el número de páginas antes de ampliar la cuadrícula.');x.value=p[key];renderDeck();return;
          }
          Object.assign(p,resized,{keys});padPage=0;moving=-1;renderDeck();
        };
      };
      size('cols',2,5,'columnas');size('rows',2,6,'filas');
      if(moving>=0)button(body,'Elige el destino   ·   Cancelar movimiento',()=>{moving=-1;renderDeck();});
    }else{
      if(trail.length)button(top,'‹ Volver',()=>{[override,padPage]=trail.pop();renderDeck();});
      deckWake(top);
      button(top,'Editar',()=>begin60(p),'editDeck');
    }
    if(edit){
      const undo=body.querySelector('.deckSettings');
      for(const [back,label,cls] of [[true,'Deshacer','undo59'],[false,'Rehacer','redo60']]){
        const b=button(buttons,back?'↶':'↷',()=>travel60(back),cls);
        b.setAttribute('aria-label',label);b.title=label;
        b.disabled=!(back?past60:future60).length;
      }
      if(past60.length){
        if(!durable60)toast('Borrador temporal · Guarda antes de cerrar.');
      }
      button(undo,'Vista previa',()=>{
        const dialog=sheet(p.name==='home'?'Mi Deck':p.name);dialog.classList.add('fullPreview52');
        const copy=area.cloneNode(true);
        copy.classList.remove('design52');
        copy.querySelectorAll('.grip59').forEach(g=>g.remove());
        for(const tile of copy.children){tile.tabIndex=-1;tile.draggable=false;}
        copy.inert=true;dialog.append(copy);
        node(dialog,'small','Vista previa · página '+(padPage+1));
      });
    }
    if(total>1||edit)pageNav60(body,p,total);
    const stage=node(body,'div','','stage60');
    const area=node(stage,'div','','deckGrid');area.classList.toggle('design52',edit);
    area.style.setProperty('--cols',p.cols);area.dataset.cols=p.cols;
    if(edit){
      body.append(buttons);
    }
    const swap=(a,b)=>{
      const k=p.keys[a],keys=arrange58(p,a,anchor58(p,b,k.wide||1,k.tall||1),k);
      if(!keys)return toast('No hay espacio. Prueba otra posición.');
      p.keys=keys;moving=-1;renderDeck();
    };
    area.style.setProperty('--rows',p.rows);area.dataset.rows=p.rows;
    function draw59(matrix,focus){
      const covered=new Set();
      for(let j=0;j<count&&padPage*count+j<90;j++){
        const i=padPage*count+j,k=matrix[i],a=k&&(actions[k.id]||['Juego','open',k.id.slice(3),2]);
        if(covered.has(i))continue;
        if(k)for(const cell of slots58(p,i,k)||[])covered.add(cell);
        const slot=JSON.stringify([p.name,i,k]);
        const tile=button(area,'',async()=>{
          if(edit){if(moving>=0)swap(moving,i);else await editKey(p,i);return;}
          if(!k){if(begin60(p))return editKey(panelFor(draft),i);return;}
          return fire5(k,tile.long5,slot,body,tile);
        },'padKey');
        const w=k?.wide||1,h=k?.tall||1;
        tile.style.gridColumn=(j%p.cols+1)+' / span '+w;
        tile.style.gridRow=(Math.floor(j/p.cols)+1)+' / span '+h;
        tile.classList.toggle('wide58',w>1);tile.classList.toggle('tall58',h>1);
        tile.dataset.tone=k?.tone??6;
        tile.setAttribute('aria-label',k?.title||'Añadir botón '+(i+1));
        tile.classList.toggle('empty',!k);tile.classList.toggle('moving',moving===i);
        if(k){
          if(Object.prototype.hasOwnProperty.call(indicators57,k.metric))live57(tile,k.metric);
          else if(k.badge||k.folder)node(tile,'b',k.badge||'▤');else symbol(tile,k.id,a[1]);
          node(tile,'span',k.title);
          if(k.metric){
            node(tile,'small','','action58');tile.label60=()=>action60(tile,k,slot);tile.label60();
          }
          if(!edit&&(k.hold||k.metric))gestures5(tile,k);
          if(k.hold||k.steps?.length||k.alternate)node(tile,'em',[k.hold?'◷':'',k.steps?.length?'×'+(k.steps.length+1):'',k.alternate?'⇄':''].join(''));
          tile.classList.toggle('flipped',flipped.has(slot));
          tile.classList.toggle('restricted',!available(k.id));
          tile.title=k.title+(k.metric?' · '+(a[0]||''):'');
        }else node(tile,'span','＋');
        if(focus!==undefined){
          tile.classList.add('draw59');tile.tabIndex=-1;tile.setAttribute('aria-hidden','true');
          tile.classList.toggle('target59',i===focus);
        }
        if(edit&&k&&moving<0){
          tile.dataset.slot=i;
          if(focus===undefined)tile.draggable=false;
          for(const edge of ['nw','ne','sw','se']){
            const grip=node(tile,'i','','grip59');grip.dataset.edge=edge;grip.setAttribute('aria-hidden','true');
          }
        }
      }
    }
    draw59(p.keys);
    if(edit&&moving<0)direct59(area,p,draw59);
    if(total>1&&!edit){
      let x=0,y=0;
      area.ontouchstart=e=>{x=e.touches[0].clientX;y=e.touches[0].clientY;};
      area.ontouchend=e=>{
        if(edit||area.scrollWidth>area.clientWidth+2)return;
        const dx=e.changedTouches[0].clientX-x;
        if(Math.abs(dx)>65&&Math.abs(e.changedTouches[0].clientY-y)<35){
          if(e.cancelable)e.preventDefault();
          padPage+=dx>0?-1:1;renderDeck();
        }
      };
    }
  }
  function deck(){
    const box=node(view,'section','','wide');box.id='deckBody';
    if(!layout){node(box,'p','Sincronizando el panel…');loadLayout();return;}
    renderDeck();
  }
  function mixer(){
    if(!can(4)||paused)return;
    const mix=sheet('Mezclador');mix.classList.add('mixer100');
    const status=node(mix,'small','Buscando sesiones de Windows…');status.setAttribute('role','status');
    const sliders=node(mix,'div','','mix55');
    const active=()=>mix.open&&!paused&&can(4);
    function draw(rows){
      sliders.replaceChildren();
      if(!Array.isArray(rows)||!rows.length){
        status.textContent='Sin sesiones activas. Reproduce audio en la PC y actualiza.';return;
      }
      status.textContent='Salida predeterminada de Windows. Ajusta cada aplicación por separado.';
      const numbers=new Map();
      for(const x of rows){
        const count=1+(numbers.get(x.name)||0);numbers.set(x.name,count);
        const name=x.name+(count>1?' · '+count:'');
        const channel=node(sliders,'div','','channel55');mark55(channel,0);
        const label=node(channel,'label',name+' · '+x.level+' %');
        const range=node(channel,'input');range.type='range';range.max=100;range.value=x.level;range.setAttribute('aria-label',name);
        range.oninput=()=>label.textContent=name+' · '+range.value+' %';
        range.onchange=async()=>{
          if(!active())return;
          range.disabled=true;
          try{
            const next=await api('volume',x.id+':'+range.value,undefined,6500);
            const updated=Array.isArray(next)&&next.find(row=>row.id===x.id);
            if(!updated||!Number.isFinite(updated.level))throw Error();
            x.level=updated.level;status.textContent=name+' · '+x.level+' %';
          }catch{status.textContent='La sesión de audio cambió. Actualiza el mezclador.';}
          finally{range.value=x.level;range.oninput();range.disabled=false;}
        };
      }
    }
    const reload=button(mix,'Actualizar',async()=>{
      if(!active())return;
      try{const rows=await api('mix','',undefined,6500);if(active())draw(rows);}
      catch{status.textContent='No se pudo leer el volumen. Vuelve a intentarlo.';}
    });reload.click();
  }
  function afterMode(k){
    if(['gaming','competitive'].includes(k)&&can(1))go(1);
    else if(k==='cinema'||k==='night')go(0);
    else if(k==='console'&&can(2))go(3);
    else toast('Modo '+presets[k]+' activado');
  }
  function modes4(){
    const card=section('Modos inteligentes','El modo nocturno ajusta el volumen al 15 %.'+(available('console')?' Consola abre Luma.':''));
    const box=grid(card);box.classList.add('modes55');
    Object.entries(presets).forEach(([id,name],i)=>mark55(button(box,name,async()=>{await run('automation',id);afterMode(id);}),[6,2,4,1,7,0,8][i]));
    const signal=section('Luz reactiva','Temporales. Elige Normal para detener la reacción.');
    const choice=select(signal,signals,'Fuente de color');choice.value=stats.smart||'off';
    button(signal,'Aplicar',async()=>{await run('smart',choice.value);toast('Luz reactiva actualizada');});
    const rule=section('Al entrar en un juego','Se aplica la iluminación elegida al juego activo y se recupera la anterior al salir.');
    const choose=select(rule,{...presets,off:'Eliminar regla'},'Regla por juego');
    button(rule,'Guardar para '+(profile||'el juego activo'),async()=>{await run('rules',choose.value);toast('Regla guardada');});
  }
  // Retrieve thumbnails only when the row approaches the viewport. Two
  // requests at a time, checked against the current session, with no image URLs or personal cache on disk.
  let closeCovers71=null;
  function covers71(list){
    let stopped=false,busy=0,queue=[],observer;
    const lookup=new WeakMap(),cache=new Map();
    const visible=icon=>!stopped&&!paused&&can(2)&&list.isConnected&&icon.isConnected;
    function paint(icon,img){
      if(!visible(icon)||!img)return;
      const art=document.createElement('img');art.alt='';art.decoding='async';
      art.onload=()=>{
        if(!visible(icon))return;
        icon.replaceChildren(art);
        if(icon.classList.contains('poster127'))tint127(icon.parentElement,art);
      };
      art.src=img;
    }
    async function load({icon,id}){
      if(!visible(icon))return;
      if(cache.has(id))return paint(icon,cache.get(id));
      busy++;
      try{
        const {image}=await api('cover',id,undefined,7500);
        if(!visible(icon)||typeof image!=='string'||image.length>720000||!/^data:image\/jpeg;base64,[a-z0-9+/]+=*$/i.test(image))return;
        if(cache.size>=24)cache.delete(cache.keys().next().value);
        cache.set(id,image);paint(icon,image);
      }catch{}finally{setTimeout(()=>{busy--;drain();},190);}
    }
    function drain(){
      while(!stopped&&!paused&&busy<2&&queue.length)load(queue.shift());
    }
    if(window.IntersectionObserver)observer=new IntersectionObserver(items=>{
      for(const row of items)if(row.isIntersecting){
        observer.unobserve(row.target);
        const id=lookup.get(row.target);
        if(id&&row.target.isConnected)queue.push({id,icon:row.target});
      }
      drain();
    },{rootMargin:'180px'});
    function track(icon,id){
      lookup.set(icon,id);
      if(cache.has(id))paint(icon,cache.get(id));
      else if(observer)observer.observe(icon);
      else{queue.push({id,icon});drain();}
    }
    const resume=()=>{
      if(!list.isConnected)return;
      for(const icon of view.querySelectorAll('.art71:not(:has(img))')){
        const id=lookup.get(icon);
        if(id)track(icon,id);
      }
    };
    list.addEventListener('resume',resume);
    closeCovers71=()=>{stopped=true;observer?.disconnect();queue=[];cache.clear();list.removeEventListener('resume',resume);};
    return {track,reset(changedPlayer=false){observer?.disconnect();queue=[];if(changedPlayer)cache.clear();resume();}};
  }
  function playtime71(seconds){
    if(!(seconds>0))return '';
    const hours=Math.floor(seconds/3600),minutes=Math.floor(seconds%3600/60);
    return hours?hours+' h'+(minutes?' '+minutes+' min':''):Math.max(1,minutes)+' min';
  }
  function gameInfo71(host,item){
    const badges=[];
    const time=playtime71(item.seconds);
    if(time)badges.push(time);
    if(item.plays>0)badges.push(item.plays+(item.plays===1?' inicio':' inicios'));
    if(achievements100(item))badges.push(item.unlocked+'/'+item.total+' logros');
    if(item.favorite===true)badges.push('★ Luma');
    if(badges.length)node(host,'small',badges.join(' · '),'gameData71');
    if(achievements100(item)){
      const bar=node(host,'span','','bar71');
      bar.setAttribute('aria-hidden','true');
      bar.style.setProperty('--progress',Math.min(100,item.unlocked*100/item.total)+'%');
    }
    const date=Date.parse(item.last);
    if(item.installed===false||item.downloading)node(host,'small',item.offline189?'Sin conexión':item.downloading?'En descarga'+percent127(item):item.review127?'Ver instalación':'Sin instalar','install71');
    else if(Number.isFinite(date))node(host,'small','Última partida · '+new Date(date).toLocaleDateString('es',{day:'numeric',month:'short',year:'numeric'}),'last71');
  }
  // The event stream reports activity, never a roster or an active video session.
  let activity100=[],stream100=null,stale100=false;
  function updateConsole100(){
    document.querySelectorAll('.consoleBar100,dialog.console100[open]').forEach(n=>n.dispatchEvent(new Event('session100')));
  }
  function readEvents100(data){
    const recent=data.events.slice(0,180)
      .filter(e=>e&&['friend','achievement'].includes(e.kind)&&typeof e.title==='string'&&e.title.trim())
      .map(e=>({kind:e.kind,title:e.title.slice(0,230),time:Date.parse(e.utc)||0}))
      .sort((a,b)=>b.time-a.time);
    const s=data.stream;
    const host=s&&typeof s.host==='string'&&['Winpollo','Sunshine','Apollo',''].includes(s.host)?s.host:null;
    const stream=host!==null&&typeof s.active==='boolean'&&typeof s.installed==='boolean'?
      {host,active:!!host&&s.active,installed:!!host&&s.installed,help:typeof s.help==='string'?s.help.slice(0,240):''}:null;
    if(stale100||JSON.stringify(recent)!==JSON.stringify(activity100)||JSON.stringify(stream)!==JSON.stringify(stream100)){
      activity100=recent;stream100=stream;stale100=false;updateConsole100();
    }
  }
  function noticeLog100(root,kind){
    const rows=activity100.filter(e=>e.kind===kind).slice(0,12);
    root.replaceChildren();
    if(!rows.length){
      node(root,'p',supported71===false?'Actualiza Luma en la PC para recibir actividad.':
        kind==='friend'?'Aún no hay actividad. Revisa la vinculación de amigos en Luma.':'Todavía no hay avisos de logros.');
    }
    for(const e of rows){
      const article=node(root,'article','','pulse100');
      const date=e.time?new Date(e.time).toLocaleString('es',{day:'numeric',month:'short',hour:'2-digit',minute:'2-digit'}):'';
      node(article,'small',date||'Actividad recibida');
      node(article,'strong',e.title);
    }
  }
  function consoleSheet100(title){
    const d=sheet(title);d.classList.add('console100');return d;
  }
  function social100(apps){
    if(!can(2)||paused)return;
    const d=consoleSheet100('Social');
    const box=node(d,'div','','hero100');
    mark55(box,14);const info=node(box,'div');
    node(info,'strong','Actividad de amigos');
    node(info,'small','Avisos de Luma. Una conexión anterior no indica que siga en línea.');
    if(apps.some(x=>x.id==='discord')){
      const actions=node(d,'div','','actions100');
      const status=node(d,'small');status.setAttribute('role','status');
      button(actions,'Abrir Discord',async()=>{
        try{await api('open','discord');status.textContent='Solicitud enviada a la PC.';}
        catch{status.textContent='No se pudo abrir Discord en la PC.';}
      });
      if(can(4)){
        for(const [key,label] of [['mute','Micrófono'],['deaf','Ensordecer']]){
          button(actions,label,async()=>{
            if(!can(4))return;
            try{await api('discord',key);status.textContent='Atajo enviado a Discord. Comprueba el estado en la PC.';}
            catch{status.textContent='Abre Discord en primer plano para usar este atajo.';}
          });
        }
        status.textContent='Los atajos alternan el estado con Discord en primer plano.';
      }
    }
    const list=node(d,'div','','pulses100');
    const draw=()=>noticeLog100(list,'friend');
    d.addEventListener('session100',draw);draw();pollFeed71();
  }
  const achievements100=x=>Number.isSafeInteger(x.total)&&x.total>0&&Number.isSafeInteger(x.unlocked)&&x.unlocked>=0&&x.unlocked<=x.total;
  function trophy100(games,showGame){
    if(!can(2)||paused)return;
    const d=consoleSheet100('Logros');
    const hero=node(d,'div','','hero100');
    const ring=node(hero,'strong','','progress100');
    const summary=node(hero,'div');
    const count=node(summary,'strong'),note=node(summary,'small');
    const tabs=node(d,'div','','actions100'),list=node(d,'div','','pulses100');
    let mode='',limit=16,known=[];
    function draw(){
      for(const b of tabs.children)b.setAttribute('aria-pressed',b.textContent===mode);
      if(mode==='Actividad')return noticeLog100(list,'achievement');
      list.replaceChildren();
      const visible=known.filter(x=>mode==='Todos'||(mode==='Completos')===(x.total===x.unlocked))
        .sort((a,b)=>b.unlocked/b.total-a.unlocked/a.total);
      for(const g of visible.slice(0,limit)){
        const row=button(list,'',()=>{d.close();showGame(g);},'trophy100');
        row.dataset.game=g.id;
        row.setAttribute('aria-label','Ver en biblioteca · '+g.name);
        node(row,'strong',g.name);node(row,'strong',g.unlocked+'/'+g.total);
        node(row,'small',[g.platform,g.source].filter(Boolean).join(' · ')+'  ›');
        const bar=node(row,'span','','bar71');
        bar.style.setProperty('--progress',100*g.unlocked/g.total+'%');
      }
      if(!visible.length)node(list,'p','No hay juegos con este filtro.');
      if(visible.length>limit)button(list,'Mostrar más',()=>{limit+=16;draw();});
    }
    function update175(rows){
      const scroll=list.scrollTop,focus=list.contains(document.activeElement)?document.activeElement.dataset.game:null;
      const previous=known.length>0;
      known=rows.filter(achievements100);
      const total=known.reduce((n,x)=>n+x.total,0),unlocked=known.reduce((n,x)=>n+x.unlocked,0);
      ring.textContent=total?Math.floor(100*unlocked/total)+' %':'—';
      ring.style.setProperty('--progress',total?unlocked*100/total+'%':'0%');
      count.textContent=total?unlocked+' de '+total+' logros':'Sin progreso sincronizado';
      note.textContent=total?known.length+' de '+rows.length+' juegos con datos de Luma.':'Comprueba la sincronización de logros en Luma para ver tu progreso.';
      if(!mode||previous!==!!total){
        mode=total?'Todos':'Actividad';tabs.replaceChildren();
        if(total)for(const name of ['Todos','Pendientes','Completos','Actividad'])button(tabs,name,()=>{limit=16;mode=name;draw();});
        else node(tabs,'strong','Actividad reciente');
      }
      draw();list.scrollTop=scroll;
      if(focus)[...list.children].find(b=>b.dataset.game===focus)?.focus({preventScroll:true});
    }
    d.addEventListener('session100',()=>{if(mode==='Actividad')draw();});
    d.addEventListener('games175',e=>update175(e.detail));
    update175(games);pollFeed71();
  }
  function streamSheet100(){
    if(!can(2)||paused)return;
    const d=consoleSheet100('Streaming');
    d.classList.add('stream188');
    const hero=node(d,'div','','hero100');
    mark55(hero,16);const info=node(hero,'div');
    const title=node(info,'strong'),detail=node(info,'small');
    const state=node(d,'section','','status188');
    state.setAttribute('aria-live','polite');
    const badge=node(state,'strong'),hint=node(state,'p');
    let reading=false,probe='',host='',expiry;
    const retry=button(d,'Comprobar conexión',async()=>{
      if(reading||!can(2)||paused||!d.open)return;
      const version=feedVersion71,session=generation60;
      clearTimeout(expiry);reading=true;probe='';draw();
      try{
        const data=await api('events','stream188',undefined,6500);
        if(session!==generation60||version!==feedVersion71||paused||!can(2)||!d.open||document.hidden)return;
        if(!Array.isArray(data?.events))return;
        readEvents100(data);
        host=stream100?.host||'';
        const code=data.stream?.probe188;
        probe=['ready','busy','unknown'].includes(code)?code:'legacy';
        expiry=setTimeout(()=>{probe='';if(d.open)draw();},15000);
      }catch(e){
        if(d.open&&version===feedVersion71&&!paused&&can(2)){
          host=stream100?.host||'';probe='failed';
        }
      }finally{reading=false;if(d.open)draw();}
    },'check188');
    const steps=node(d,'ol','','stepsStream100');
    for(const text of ['Conecta la PC y el móvil a la misma red.','En Moonlight, elige tu PC y confirma el PIN si aparece.','Elige la biblioteca o un juego compartido.'])node(steps,'li',text);
    function draw(){
      const s=stream100;
      const unavailable=stale100||paused||!can(2);
      if(unavailable||host!==s?.host||!s?.active)probe='';
      const code=unavailable?'stale':reading?'reading':!s?'initial':!s.installed?'missing':!s.active?'stopped':probe||'active';
      const labels={
        initial:['Pendiente de lectura','Comprueba la conexión para consultar tu PC.'],
        active:['Servicio activo','Comprueba si el servidor está libre antes de abrir Moonlight.'],
        reading:['Consultando la PC…','La partida y los dispositivos vinculados siguen intactos.'],
        ready:['Disponible para jugar','El servidor respondió y está libre. Puedes abrir Moonlight.'],
        busy:['Sesión en curso','El servidor está ocupado. Reanuda la sesión desde el cliente que la inició.'],
        unknown:['Sin respuesta del servidor','El servicio está activo. Revisa el puerto y la configuración en la PC.'],
        legacy:['Servicio activo','Actualiza Luma en la PC para saber si está disponible.'],
        missing:['Sin servidor','Configura Winpollo, Sunshine o Apollo en el escritorio.'],
        stopped:['Servicio detenido','Inicia el servidor en tu PC y vuelve a comprobarlo.'],
        stale:['Sin conexión reciente','Vuelve a conectar el móvil a Luma.'],
        failed:['No se pudo comprobar','Revisa la conexión con la PC y vuelve a intentarlo.']
      };
      title.textContent=unavailable?'Streaming':s?.host||'Servidor de juegos';
      detail.textContent='Moonlight · Red local';
      state.dataset.state=code;
      badge.textContent=labels[code][0];hint.textContent=labels[code][1];
      steps.hidden=!['active','ready','legacy'].includes(code);
      retry.textContent=reading?'Comprobando…':'Comprobar conexión';
      retry.hidden=supported71===false;
    }
    d.addEventListener('close',()=>clearTimeout(expiry),{once:true});
    d.addEventListener('session100',draw);draw();pollFeed71();
  }
  function consoleBar100(bar,games,apps,showGame){
    bar.replaceChildren();
    const known=games.filter(achievements100);
    const entry=(name,icon,fn)=>{
      const b=button(bar,'',fn);
      b.setAttribute('aria-label',name);mark55(b,icon);
      node(b,'strong',name);return node(b,'small');
    };
    const friends=entry('Social',14,()=>social100(apps));
    const trophies=entry('Logros',15,()=>trophy100(games,showGame));
    const host=entry('Streaming',16,streamSheet100);
    trophies.textContent=known.length?known.reduce((n,x)=>n+x.unlocked,0)+' / '+known.reduce((n,x)=>n+x.total,0):'Progreso';
    const update=()=>{
      const count=activity100.filter(e=>e.kind==='friend').length;
      friends.textContent=count?count+(count===1?' aviso':' avisos'):'Actividad';
      host.textContent=stale100?'Revisar':stream100?.host||'Servicio';
      host.parentElement.classList.toggle('running100',!stale100&&!!stream100?.active);
    };
    if(bar.refresh100)bar.removeEventListener('session100',bar.refresh100);
    bar.refresh100=update;bar.addEventListener('session100',update);
    update();
  }
  // Match metadata, never a title or a remote logo. Keep the original source for filtering.
  function case120(x){
    const source=String(x.source||'').trim(),platform=String(x.platform||'').trim();
    if(/^(Aplicaciones|Mis accesos)$/i.test(source))return null;
    const brands=[
      [/^Steam(?:\s|$)/i,'Steam','steam'],
      [/^(Xbox|PC Game Pass|Game Pass|Microsoft Store|Windows Store)(?:\s|$)/i,'Xbox','xbox'],
      [/^Epic(?:\s|$)/i,'Epic Games','epic'],
      [/^GOG(?:\.com|\s|$)/i,'GOG','gog'],
      [/^Ubisoft(?:\s|$)|^Uplay$/i,'Ubisoft','ubi'],
      [/^(EA|Origin)(?:\s|$)/i,'EA','ea'],
      [/^(Battle\.net|Blizzard)(?:\s|$)/i,'Battle.net','battle'],
      [/^(Streaming|Juegos en streaming|Moonlight)(?:\s|$)/i,'Streaming','stream']
    ];
    for(const [re,name,brand] of brands)if(re.test(source))return {name,brand};
    const system=/^(Nintendo|Game Boy|GameBoy|GameCube|Wii|Super Nintendo|SNES|N64|NES|Sony |PlayStation|PS[1-5]|SEGA|Arcade|Dreamcast|Mega Drive|Genesis|Saturn|Master System|Game Gear)/i;
    const name=system.test(platform)?platform:source||platform||'Luma';
    let brand='local';
    if(/^(Sony |PlayStation|PS[1-5])/i.test(name))brand='sony';
    else if(/^(Sega|Dreamcast|Mega Drive|Genesis|Saturn|Master System|Game Gear)/i.test(name))brand='sega';
    else if(/^Arcade/i.test(name))brand='arcade';
    else if(system.test(name))brand='nintendo';
    return {brand,name:name.replace(/^Sony PlayStation/i,'PlayStation')};
  }
  function caseArt120(pair,launch,x){
    const brand=case120(x);
    if(!brand)return node(launch,'i');
    pair.dataset.brand=brand.brand;
    const box=node(launch,'span','','case120');
    const art=node(box,'i');
    // Keep a separate child for the image. Replacing its placeholder must not erase the strip.
    const short={'Nintendo Switch':'Switch','Epic Games':'Epic','Nintendo 64':'N64','Nintendo 3DS':'3DS',
      'Nintendo DS':'DS','Nintendo GameCube':'GameCube','Super Nintendo':'SNES','Game Boy Advance':'GBA',
      'Nintendo Game Boy Advance':'GBA','Nintendo Game Boy':'Game Boy','Super Nintendo Entertainment System':'SNES',
      'Nintendo Wii':'Wii','Nintendo Wii U':'Wii U','Nintendo Entertainment System':'NES','Nintendo Switch 2':'Switch 2'};
    const name=brand.name.replace(/^PlayStation\s*(\d+)/i,'PS$1');
    let label=Object.hasOwn(short,name)?short[name]:name;
    if(label.length>9)label=brand.brand==='sega'?'Sega':brand.brand==='sony'?'PS':brand.brand==='nintendo'?'Nintendo':'Local';
    const strip=node(box,'b',label,'ribbon120'+(label.length>6?' long120':''));
    strip.title=brand.name;
    strip.setAttribute('aria-hidden','true');
    return art;
  }
  // One small sample of the same in-memory thumbnail. Never store or upload pixels.
  function tint127(root,img){
    if(!reading129.art)return;
    try{
      const c=document.createElement('canvas');c.width=c.height=12;
      const ctx=c.getContext('2d');ctx.drawImage(img,0,0,12,12);
      const rgb=ctx.getImageData(0,0,12,12).data;
      let r=0,g=0,b=0,sum=0;
      for(let i=0;i<rgb.length;i+=4){
        const w=Math.max(rgb[i],rgb[i+1],rgb[i+2])-Math.min(rgb[i],rgb[i+1],rgb[i+2]);
        if(w<28)continue;
        sum+=w;r+=w*rgb[i];g+=w*rgb[i+1];b+=w*rgb[i+2];
      }
      if(sum>0)root.style.setProperty('--cover127','rgb('+[r,g,b].map(n=>Math.round(n/sum)).join(',')+')');
    }catch{}
  }
  function percent127(game){
    const n=game?.percent127;
    return Number.isInteger(n)&&n>=0&&n<=100?' · '+n+' %':'';
  }
  function details127(game){
    return [game.source,game.size>0?(game.size/1073741824).toLocaleString('es',{maximumFractionDigits:1})+' GB':'',
      playtime71(game.seconds),achievements100(game)?game.unlocked+'/'+game.total+' logros':''].filter(Boolean).join(' · ');
  }
  // The server rechecks the exact game key. Only a review is requested here.
  // Store, disk, destination and any agreements remain subject to local approval.
  function review127(game){
    if(!can(2)||paused)return;
    const activation=shelf175?.profile,session=shelf175?.command;
    const d=consoleSheet100(game.offline189?'Juego sin conexión':game.downloading?'Descarga':'Instalación');
    const hero=node(d,'div','','hero100');mark55(hero,9);
    const box=node(hero,'div');node(box,'strong',game.name);node(box,'small',details127(game));
    const detail=node(d,'p');
    const meter=node(d,'progress','','meter127');meter.max=100;meter.setAttribute('aria-label','Progreso de descarga');
    const note=node(d,'small');note.setAttribute('role','status');
    const review=button(d,'',async()=>{
      if(!d.open||!can(2)||paused||activation!==shelf175?.profile)return;
      if(session!==shelf175?.command){d.close();return toast('Cambió la partida. Revisa el juego de nuevo.');}
      if(game.review127===true){
        const result=await api('review127',game.id);
        note.textContent=result.note||'Revisa el juego en Luma.';
      }else await run('open','console');
    },'primary review127');
    function draw(){
      if(game.offline189){
        detail.textContent='Conecta la unidad del juego o revisa su ruta en Emuladores. Abre la ficha en tu PC y pulsa Reintentar.';
        meter.hidden=true;
        review.textContent='Ver ficha en Luma';
        review.hidden=!game.review127;
        return;
      }
      const percent=percent127(game);
      detail.textContent=game.downloading?'Descarga en curso'+percent+(percent?'':'. La tienda aún no informa del porcentaje.'):
        'Elige el destino y confirma en tu PC. Algunas tiendas necesitan una aprobación en su propio cliente.';
      meter.hidden=!game.downloading;
      if(percent)meter.value=game.percent127;else meter.removeAttribute('value');
      review.textContent=game.review127?(game.downloading?'Ver en Luma':'Revisar en Luma'):'Abrir '+actions.console[0];
      review.hidden=!game.review127&&!available('console');
      if(review.hidden&&!game.downloading)detail.textContent='La instalación requiere confirmación en la PC. Abre la ficha desde Luma.';
    }
    d.addEventListener('transfers127',e=>{
      const item=e.detail.find(x=>x.id===game.id||x.session127&&x.session127===game.session127);
      if(item){game={...game,...item,downloading:true};draw();}
      else if(game.downloading){detail.textContent='La PC ya no informa de esta descarga. Actualiza la biblioteca para comprobar la instalación.';meter.hidden=review.hidden=true;}
    });
    draw();
  }
  function games(){
    const title=node(view,'div','','row wide');title.classList.add('library55');mark55(title,6);
    node(title,'h2','Juegos','heading42');
    const launcher=button(title,actions.console[0],()=>run('open','console'),'primary');
    launcher.hidden=!available('console');
    const resume=node(view,'div','','wide resume127');resume.hidden=true;
    const transfers=node(view,'div','','wide transfers127');transfers.hidden=true;
    const bar=node(view,'div','','wide consoleBar100');
    const card=node(view,'section','','wide games42');
    const row=node(card,'div','','row');
    const search=node(row,'input');search.type='search';search.placeholder='Buscar juego o aplicación';search.setAttribute('aria-label',search.placeholder);
    const platformHost=node(card,'div','','platform100');
    const platform=select(platformHost,{},'Plataforma');platformHost.hidden=true;
    const rail=node(card,'div','','collection182');
    const filter=node(rail,'div','','filters42');
    const picker=node(rail,'div','','all182');
    const directory=select(picker,{},'Filtrar biblioteca');
    rail.hidden=true;
    const markCollection=()=>{
      directory.value=source;
      for(const pill of filter.children){
        const on=pill.dataset.collection===source;
        pill.setAttribute('aria-pressed',on);
        if(on){
          const a=filter.getBoundingClientRect(),b=pill.getBoundingClientRect();
          if(b.left<a.left||b.right>a.right)filter.scrollLeft+=b.left-a.left-(a.width-b.width)/2;
        }
      }
    };
    function chooseCollection(next){
      if(!apps.length||![...directory.options].some(o=>o.value===next))return;
      source=next;sorting=false;limit=36;markCollection();drawGames();
    }
    directory.onchange=()=>chooseCollection(directory.value);
    const totals=node(card,'div','','libStats71');totals.hidden=true;
    const list=node(card,'div','','library');
    const covers=covers71(list);
    const tabs=section('Cambiar de ventana');tabs.id='windowSwitch';
    const windows=grid(tabs);
    const controller=section('Mando');node(controller,'p',stats.pad||'Consultando…').id='padState';
    button(controller,'Buscar por vibración',()=>run('find'));
    if(!layout){loadLayout();return;}
    let fav=layout.favorites.slice(),sorting=false,source='Todos',apps=[],limit=36;
    let playing='',queue=[],sessionStamp='',transferStamp='',reading127=0,from127='',to127='';
    function queue127(items){
      const text=JSON.stringify(items);
      if(text===transferStamp)return;
      transferStamp=text;
      const removed=queue.some(x=>!items.some(y=>x.id===y.id||x.session127&&x.session127===y.session127));
      queue=items;
      transfers.hidden=!items.length;
      transfers.replaceChildren();
      for(const item of items){
        const b=button(transfers,'',()=>review127({...item,downloading:true}));
        const label=node(b,'span');node(label,'strong',item.name);
        node(label,'small',item.source+' · Descargando'+percent127(item));
        const meter=node(b,'progress','','meter127');meter.max=100;
        if(percent127(item))meter.value=item.percent127;
        meter.setAttribute('aria-label','Descarga de '+item.name);
      }
      document.querySelector('dialog.console100[open]')?.dispatchEvent(new CustomEvent('transfers127',{detail:items}));
      for(const launch of list.querySelectorAll('.launch42')){
        const item=items.find(x=>x.id===launch.dataset.game);
        const info=launch.querySelector('.install71');
        if(item&&info)info.textContent='En descarga'+percent127(item);
      }
      return removed;
    }
    const isRemote=x=>/^(Moonlight|Juegos en streaming|Streaming)$/i.test(x.source);
    function session127(){
      const active=playing&&apps.find(x=>x.session127===playing||x.id===playing);
      const ready=apps.filter(x=>x.installed===true&&!x.downloading&&!queue.some(y=>y.id===x.id)&&case120(x));
      const remote=incoming127&&ready.find(x=>isRemote(x)&&x.session127===incoming127);
      const recent=active||remote||ready.filter(x=>Number.isFinite(Date.parse(x.last))).sort((a,b)=>Date.parse(b.last)-Date.parse(a.last))[0];
      const stamp=JSON.stringify([playing,recent?.id,recent?.last,queue.map(x=>x.id),access]);
      if(stamp===sessionStamp)return;
      sessionStamp=stamp;
      resume.replaceChildren();resume.hidden=!recent;
      if(!recent)return;
      resume.classList.toggle('active127',!!active);
      const icon=node(resume,'div','','poster127');
      if(recent.cover){icon.classList.add('art71');covers.track(icon,recent.id);}
      const summary=node(resume,'div','','summary127');
      node(summary,'small',active?'EN PARTIDA':'CONTINUAR JUGANDO','kicker127');
      node(summary,'h3',recent.name);
      node(summary,'small',details127(recent));
      if(!active&&!remote){
        const date=new Date(recent.last);
        node(summary,'small','Última vez · '+date.toLocaleString('es',{day:'numeric',month:'short',hour:'2-digit',minute:'2-digit'}));
      }
      const buttons=node(resume,'div','','buttons127');
      const action=(label,fn,path)=>{
        const b=button(buttons,label,fn);
        navigationIcon115(b,path);return b;
      };
      if(active){
        action('Deck',()=>{active152=recent;override='';padPage=0;trail.length=0;go(2);},paths[2]);
        if(can(1))action('Monitor',()=>go(1),paths[1]);
        if(can(4))action('Audio',mixer,'M4 10v4h4l5 4V6l-5 4H4ZM17 8q4 4 0 8');
        if(can(64))action('Control',()=>go(5),paths[5]);
        action('Guardar clip',()=>run('clip'),'M5 6h10v12H5zM15 10l5-3v10l-5-3');
      }else{
        action(isRemote(recent)?'Jugar por Moonlight':'Jugar en PC',()=>launch127(recent),'M7 4l12 8-12 8Z').className='play127';
        const other=ready.filter(x=>isRemote(x)!==isRemote(recent)&&x.name.trim().toLowerCase()===recent.name.trim().toLowerCase());
        if(other.length===1)action(isRemote(other[0])?'Ver en streaming':'Ver copia local',()=>showGame(other[0]),paths[3]);
        else action('Ver ficha',()=>showGame(recent),'M6 4h12v16H6ZM10 9h4M10 13h4');
      }
      const footer=node(resume,'div','','footer127');
      const host=hostList71().find(x=>x.ip===location.hostname);
      const target=button(footer,host?.label||location.host,()=>hostSheet71(!active&&recent.id===from127?to127:''));
      target.setAttribute('aria-label','Cambiar de equipo');target.title='Cambiar de equipo';
      navigationIcon115(target,'M3 5h18v12H3ZM12 17v3M8 20h8M9 9l3 3 3-3');
      button(footer,'Avisos',openFeed71,'alertCount71');feedLabels71();
      if(isRemote(recent))node(resume,'small','Moonlight se abre en el equipo seleccionado. Las partidas quedan en el anfitrión.','hostNote127');
    }
    async function launch127(x){
      if(!card.isConnected||!apps.includes(x)||!can(2)||paused)return;
      if(playing&&(playing===x.id||playing===x.session127)){resume.scrollIntoView({block:'center'});return;}
      const downloading=queue.find(item=>item.id===x.id||item.session127&&item.session127===x.session127);
      if(x.installed===false||x.downloading||downloading){
        // Older hubs have no review operation.
        if(x.review127===undefined&&!downloading?.review127&&available('console'))return run('open','console');
        return review127(downloading?{...x,...downloading,downloading:true}:x);
      }
      await run('open',x.id);toast('Inicio solicitado · '+x.name);
    }
    let revision175=0,refreshing175=false,restore179=null;
    function background175(){
      if(refreshing175||sorting||!card.isConnected||paused||!can(2))return;
      const turn={};refreshing175=turn;
      reload(true).catch(e=>{
        if(refreshing175===turn&&!e.superseded175&&card.isConnected&&!apps.length)list.textContent=e.message;
      }).finally(()=>{if(refreshing175===turn)refreshing175=false;});
    }
    resume.addEventListener('player175',event=>{
      // A different player's recent titles, time and progress must disappear
      // even if the connection drops before the replacement catalogue arrives.
      const replacing=event.detail==='library',offline=event.detail==='pause';
      restore179=offline?{profile:shelf175?.profile,source,limit,platform:platform.value,query:search.value,
        focus:list.contains(document.activeElement)?document.activeElement?.dataset.game:null}:null;
      if(!replacing)++reading127;
      refreshing175=false;sessionStamp=transferStamp=from127=to127='';
      sorting=false;apps=[];playing='';queue=[];revision175=0;
      resume.hidden=transfers.hidden=totals.hidden=platformHost.hidden=true;
      rail.hidden=true;
      for(const area of [bar,filter,directory,totals,list,resume,transfers,windows])area.replaceChildren();
      picker.querySelector('button')?.setAttribute('aria-label','Filtrar biblioteca');
      covers.reset(true);search.value='';platform.replaceChildren();source='Todos';limit=36;
      node(list,'p','Cargando el perfil activo…');if(!replacing&&!offline)background175();
    });
    resume.addEventListener('activity127',e=>{
      const data=e.detail,prev=playing;
      playing=data.playing127;
      const removed=queue127(data.transfers);session127();
      if(prev!==playing||removed||data.revision175>revision175)background175();
    });
    resume.addEventListener('online179',background175);
    const emulator=x=>x.source==='Aplicaciones'&&/^(RetroArch|Dolphin|PCSX2|RPCS3|Cemu|Ryujinx|PPSSPP.*)$/i.test(x.name);
    platform.onchange=()=>{sorting=false;limit=36;drawGames();};
    function showGame(game){
      source='Todos';sorting=false;limit=36;
      markCollection();
      platform.value='';search.value=game.name;drawGames();
      const target=[...list.querySelectorAll('.launch42')].find(b=>b.dataset.game===String(game.id));
      const selected=target||search;
      selected.focus({preventScroll:true});selected.scrollIntoView({block:'center'});
    }
    async function persistFavorites(next){
      await writeLayout({...layout,favorites:next});fav=layout.favorites.slice();
    }
    function drawGames(){
      list.replaceChildren();covers.reset();
      const query=search.value.toLowerCase().trim();
      const ordered=fav.map(id=>apps.find(x=>x.id===id)).filter(Boolean);
      const matches=x=>(!platform.value||(platform.value==='emulators'?emulator(x):'p:'+x.platform===platform.value))&&[x.name,x.platform,x.source].some(text=>text&&text.toLowerCase().includes(query));
      let items=apps.filter(x=>matches(x)&&(source==='Todos'||x.source===source));
      if(source==='Favoritos')items=ordered.filter(matches);
      if(source==='Instalados')items=apps.filter(x=>x.installed===true&&x.source!=="Aplicaciones"&&matches(x));
      if(source==='Recientes')items=apps.filter(x=>Number.isFinite(Date.parse(x.last))&&matches(x)).sort((a,b)=>Date.parse(b.last)-Date.parse(a.last));
      if(source==='Favoritos de Luma')items=apps.filter(x=>x.favorite&&matches(x));
      if(source==='Todos'&&!query&&!platform.value)items=items.filter(x=>!fav.includes(x.id));
      function renderGroup(label,group,isFav){
        if(!group.length)return;
        const header=node(list,'div','','row');node(header,'h4',label+' · '+group.length);
        if(isFav&&ordered.length>1&&!platform.value&&!query)button(header,sorting?'Listo':'Ordenar',()=>{sorting=!sorting;search.value='';drawGames();});
        const area=grid(list);
        if(sorting&&isFav)area.classList.add('sortFav');
        for(const x of (isFav?group:group.slice(0,limit))){
          const pair=node(area,'div','','pair');
          if(sorting&&isFav){
            const pos=fav.indexOf(x.id);
            node(pair,'span',(group.indexOf(x)+1)+' · '+x.name);
            for(const delta of [-1,1]){
              const b=button(pair,delta===1?'↓':'↑',async()=>{
                const dest=group[group.indexOf(x)+delta];if(!dest)return;
                const next=fav.slice();next.splice(pos,1);next.splice(fav.indexOf(dest.id),0,x.id);
                await persistFavorites(next);drawGames();
              });
              b.disabled=!group[group.indexOf(x)+delta];
              b.setAttribute('aria-label',(delta===1?'Bajar ':'Subir ')+x.name);
            }
            continue;
          }
          const blocked=x.installed===false||x.downloading===true;
          const launch=button(pair,'',()=>launch127(x),'launch42');
          if(blocked)launch.setAttribute('aria-label',(x.offline189?'Juego sin conexión':x.review127||!available('console')?x.downloading?'Ver descarga':'Ver instalación':'Abrir Luma')+' · '+x.name);
          const icon=caseArt120(pair,launch,x);mark55(icon,x.source==='Aplicaciones'?8:x.source==='Epic'?1:6);
          launch.dataset.store=x.source;launch.dataset.game=x.id;
          if(x.icon102||['Aplicaciones','Mis accesos'].includes(x.source))includeArt102(icon,x.id);
          else if(x.cover===true){icon.classList.add('art71');covers.track(icon,x.id);}
          const info=node(launch,'span');node(info,'strong',x.name);
          node(info,'small',[x.source,x.platform&&x.platform!==x.source&&!/^PC(?:[ (]|$)/i.test(x.platform)?x.platform:''].filter(Boolean).join(' · '));
          gameInfo71(info,x);
          const star=button(pair,fav.includes(x.id)?'★':'☆',async()=>{
            await persistFavorites(fav.includes(x.id)?fav.filter(id=>id!==x.id):[...fav,x.id]);drawGames();
          });
          star.setAttribute('aria-pressed',fav.includes(x.id));
          star.setAttribute('aria-label','Favorito · '+x.name);
        }
      }
      if(source==='Todos'&&!query&&!platform.value)renderGroup('Favoritos',ordered,true);
      if(!sorting)renderGroup(source==='Todos'?(query?'Resultados':'Biblioteca'):source,items,source==='Favoritos');
      else if(source==='Favoritos')renderGroup('Favoritos',items,true);
      if(!sorting&&source!=='Favoritos'&&items.length>limit)button(list,'Mostrar más · '+(items.length-limit),()=>{limit+=36;drawGames();},'moreGames71');
      if(!list.children.length)node(list,'p',source==='Favoritos'?'Toca la estrella de un juego para tenerlo aquí.':'Sin coincidencias. Prueba con otro nombre.');
    }
    async function reload(passive=false){
      const reading=++reading127;
      const data=await api('library','',undefined,passive===true?10000:90000);if(!card.isConnected||!can(2)||reading!==reading127)return;
      if(!Array.isArray(data?.apps)||!Array.isArray(data?.windows))throw Error('La biblioteca no está disponible. Pulsa Actualizar para reintentar.');
      if(passive===true&&sorting)return;
      revision175=data.revision175||0;
      const saved=restore179?.profile===data.profile175?restore179:null;
      restore179=null;
      if(saved){source=saved.source;limit=saved.limit;if(!search.value)search.value=saved.query;}
      const restore=saved?.focus||(passive===true&&list.contains(document.activeElement)?document.activeElement?.dataset.game:null);
      catalogue152(data);fav=layout.favorites.slice();launcher.hidden=!available('console');
      apps=data.apps;filter.replaceChildren();sorting=false;
      from127=data.from127;to127=/^pn[0-9a-f]{32}$/.test(data.to127)?data.to127:'';
      if(incoming127&&!apps.some(x=>isRemote(x)&&x.session127===incoming127)){
        incoming127='';toast('Ese título aún no está en Moonlight. Actualiza la colección y revisa los juegos compartidos.');
      }
      playing=data.playing127||'';
      queue=[];sessionStamp='';transferStamp='';
      queue127(apps.filter(x=>x.downloading).slice(0,48));
      const enhanced=apps.some(x=>typeof x.installed==='boolean');
      const stores=['Todos',...(enhanced?['Instalados']:[]),...(apps.some(x=>Number.isFinite(Date.parse(x.last)))?['Recientes']:[]),'Favoritos',...(apps.some(x=>x.favorite)?['Favoritos de Luma']:[]),...new Set(apps.map(x=>x.source))];
      const games=apps.filter(x=>x.source!=='Aplicaciones');
      const systems=[...new Set(games.map(x=>x.platform).filter(Boolean))].sort((a,b)=>a.localeCompare(b,'es'));
      const previous=saved?.platform||platform.value;
      platform.replaceChildren(new Option('Todas las plataformas',''));
      if(apps.some(emulator))platform.add(new Option('Emuladores detectados','emulators'));
      for(const name of systems)platform.add(new Option(name,'p:'+name));
      platform.value=[...platform.options].some(opt=>opt.value===previous)?previous:'';
      platformHost.hidden=platform.options.length<3&&!apps.some(emulator);
      if(platformHost.hidden)platform.value='';
      consoleBar100(bar,games,apps,showGame);
      document.querySelector('dialog.console100[open]')?.dispatchEvent(new CustomEvent('games175',{detail:games}));
      totals.hidden=!enhanced||!games.length;totals.replaceChildren();
      if(!totals.hidden){
        for(const [label,n] of [['Juegos',games.length],['Instalados',games.filter(x=>x.installed===true).length],['Tiempo de juego',playtime71(games.reduce((v,x)=>v+Math.max(Number(x.seconds)||0,0),0))||'—']]){
          const item=node(totals,'div');node(item,'strong',n);node(item,'small',label);
        }
      }
      if(!stores.includes(source))source='Todos';
      directory.replaceChildren();
      for(const store of new Set(stores)){
        const label=store==='Favoritos'?'Favoritos del móvil':store==='Favoritos de Luma'?'Favoritos del perfil':store;
        directory.add(new Option(label,store));
        const b=button(filter,store,()=>chooseCollection(store));
        b.dataset.collection=store;b.setAttribute('aria-label',label);
      }
      rail.hidden=!apps.length;
      markCollection();
      search.oninput=()=>{limit=36;sorting=false;drawGames();};drawGames();windows.replaceChildren();
      session127();
      if(restore)[...list.querySelectorAll('.launch42')].find(b=>b.dataset.game===restore)?.focus({preventScroll:true});
      data.windows.forEach(x=>button(windows,x.name,()=>run('switch',x.id)));
      if(!data.windows.length)node(windows,'p','Sin otras ventanas disponibles.');
    }
    const reloadBtn=button(row,'↻',reload,'reload42');reloadBtn.setAttribute('aria-label','Actualizar biblioteca');
    node(list,'p','Cargando biblioteca…');
    reload().catch(e=>{if(!e.superseded175&&card.isConnected&&!apps.length)list.textContent=e.message;});
  }
  async function receive(card,route){
    toast('Confirma en la PC');
    const r=await api(route),raw=atob(r.data),bytes=new Uint8Array(raw.length);
    for(let i=0;i<raw.length;i++)bytes[i]=raw.charCodeAt(i);
    const url=URL.createObjectURL(new Blob([bytes],{type:route==='capture'?'image/jpeg':'application/octet-stream'}));
    if(route==='capture'){const image=node(card,'img');image.alt='Captura de la pantalla';image.src=url;}
    const a=node(card,'a','Guardar '+r.name);a.href=url;a.download=r.name;
    setTimeout(()=>{URL.revokeObjectURL(url);a.remove();},180000);toast('Archivo disponible durante tres minutos');
  }
  // Stored per web origin. A saved computer is a shortcut, not a paired session.
  const hostKey71='luma.hosts.71';
  function hostList71(){
    const saved=stored(hostKey71,[]);
    return Array.isArray(saved)?saved.filter(p=>p&&LinkHub.privateIp(p.ip)&&typeof p.label==='string').slice(0,12):[];
  }
  function hostSheet71(handoff=''){
    const d=sheet('Mis equipos');d.classList.add('host71');
    const hero=node(d,'div','','status71');
    mark55(hero,11);
    const now=node(hero,'div');
    node(now,'small',!paused?'EQUIPO ACTUAL':'ÚLTIMA DIRECCIÓN');
    node(now,'strong',location.host);
    node(d,'p','Cada equipo usa su propio certificado y su propia sesión. Aquí solo se guardan nombres y direcciones de tu red.');
    const list=node(d,'div','','hostList71');
    const form=node(d,'div','','hostForm71');
    const name=node(form,'input');name.type='text';name.maxLength=40;name.placeholder='Nombre del equipo';name.autocomplete='off';
    name.setAttribute('aria-label',name.placeholder);
    const ip=node(form,'input');ip.type='text';ip.placeholder='IP local · 192.168.1.20';ip.autocomplete='off';
    ip.setAttribute('aria-label','IP local del equipo');
    const hint=node(form,'small','HTTPS · Puerto 8787');hint.setAttribute('role','status');
    const keep=next=>{try{save(hostKey71,next);return true;}catch{hint.textContent='No se pudo guardar. Habilita el almacenamiento local.';return false;}};
    const draw=()=>{
      list.replaceChildren();
      for(const item of hostList71()){
        const row=node(list,'div','','hostRow71');
        const launch=button(row,'',()=>{
          if(!LinkHub.privateIp(item.ip))return;
          if(item.ip===location.hostname){d.close();return refresh();}
          confirmHost71(item.ip,'',handoff);
        });
        node(launch,'strong',item.label);
        node(launch,'small',item.ip===location.hostname?'Esta dirección':item.ip+' · Abrir');
        const remove=button(row,'Quitar',()=>{
          if(keep(hostList71().filter(p=>p.ip!==item.ip)))draw();
        });remove.setAttribute('aria-label','Quitar '+item.label);
      }
      list.hidden=!list.childElementCount;
    };
    button(form,'Guardar dirección',()=>{
      const host=ip.value.trim();
      if(!LinkHub.privateIp(host)){hint.textContent='Escribe solo una IPv4 de la red privada, sin puerto ni ruta.';return;}
      const rest=hostList71().filter(p=>p.ip!==host);
      if(rest.length>=12){hint.textContent='Quita un equipo antes de añadir otro.';return;}
      if(!keep([{ip:host,label:name.value.trim()||host},...rest]))return;
      ip.value='';name.value='';hint.textContent='Dirección guardada en este navegador.';draw();
    },'primary');
    if(LinkHub.privateIp(location.hostname))button(form,'Usar IP actual',()=>{ip.value=location.hostname;name.focus();});
    if(!el('pin').textContent)button(d,'Escanear otro equipo',()=>{
      d.close();notice('Conecta tu PC','Escanea el QR de Conectar móvil.');
      el('scan').click();
    });
    const guide=node(d,'details','','help71');
    node(guide,'summary','¿Cambió la dirección IP?');
    node(guide,'p','En la PC abre Conectar móvil. Si la dirección no coincide, vuelve a activar el acceso en la nueva IP y comprueba la regla del firewall. Verifica la huella del certificado en la PC antes de usar la nueva dirección. Si aparece una advertencia HTTPS, detente.');
    draw();
  }
  function confirmHost71(ip,ticket='',handoff=''){
    if(!LinkHub.privateIp(ip)||ticket&&!/^[\w-]{43}$/.test(ticket))return;
    const d=sheet('Cambiar de equipo');d.classList.add('host71');
    const top=node(d,'div','','status71');mark55(top,5);
    const address=node(top,'div');node(address,'small','DIRECCIÓN NUEVA');node(address,'strong',ip+':8787');
    node(d,'p','Comprueba que la dirección coincide con Conectar móvil en la PC y que confías en su certificado. Si aparece un aviso de seguridad, detente. Guarda tus ediciones antes de continuar.');
    if(ticket)node(d,'small','El código de este QR se usará solo en la dirección que lo generó. Comprueba el código de vinculación en la PC.');
    if(!ticket&&/^pn[0-9a-f]{32}$/.test(handoff)){
      node(d,'small','En una portátil vinculada puedes buscar el último juego compartido. Solo se envía su referencia de catálogo y tú decides cuándo iniciar Moonlight.');
      button(d,'Buscar en la portátil',()=>location.assign('https://'+ip+':8787/?tab=3#seguir-'+handoff),'primary');
    }
    button(d,'Abrir esta dirección',()=>location.assign('https://'+ip+':8787/'+(ticket?'#'+ticket:'')),'primary');
    if(ticket)d.addEventListener('close',()=>{LinkHub.stop();refresh();},{once:true});
  }
  const hostsGate71=button(el('gate'),'Mis equipos',hostSheet71,'gateHosts71');
  const wakeBtn=button(el('gate'),'Encender mi PC',()=>wakeSheet(Wake120.read(),true),'wakeGate120');
  el('gate').insertBefore(wakeBtn,el('scan'));
  function wakeShortcut(){
    const saved=Wake120.read();
    wakeBtn.hidden=!saved;
    wakeBtn.textContent=saved?'Encender mi PC · '+saved.address:'Encender mi PC';
  }
  wakeShortcut();
  window.addEventListener('storage',e=>{
    if(e.key!==null&&e.key!==Wake120.key)return;
    wakeShortcut();
    document.querySelector('dialog.wake55[open]')?.close();
  });
  function wakeSheet(w,offline=false){
    if(!w||!offline&&!can(32))return;
    const d=sheet('Encendido remoto');d.classList.add('wake55');
    if(offline)d.classList.add('wakeOffline120');
    const valid=Wake120.clean(w);
    if(!valid){node(d,'p',w.state||'Revisa Wake-on-LAN y la conexión Ethernet de la PC.');return;}
    const status=node(d,'div','','status71');
    mark55(status,12);
    const host=node(status,'div');
    node(host,'small',offline?'ÚLTIMA DIRECCIÓN':'ETHERNET · WAKE-ON-LAN');
    node(host,'strong',valid.address+':'+valid.port);
    const href=Wake120.link(valid);
    const panel=node(d,'div','','relayPanel121');
    const label=node(panel,'strong','Comprobando encendido…');
    const detail=node(panel,'p','','relayStatus121');
    detail.setAttribute('role','status');
    const retry=button(panel,'Volver a enviar',send,'primary');
    retry.hidden=true;
    let timer;
    d.addEventListener('close',()=>clearTimeout(timer));
    async function send(){
      if(!offline||!d.open||!paused)return;
      retry.hidden=true;
      label.textContent='Enviando la solicitud…';
      detail.textContent='Mantén el teléfono en la misma Wi-Fi que tu PC.';
      const result=await Relay121.send();
      if(!d.open)return;
      const accepted=result==='sent'||result==='requested';
      label.textContent=({sent:'Señal enviada',requested:'Solicitud recibida',wait:'Espera unos segundos',
        missing:'Vuelve a vincular el encendido',error:'No se pudo confirmar el envío'})[result];
      detail.textContent=accepted?'Esperando a que Luma responda en tu PC…':
        result==='wait'?'Ya se hizo un intento. Seguimos buscando tu PC.':
        result==='missing'?'El permiso ya no está disponible. Entra a Luma con la PC encendida.':
        'Comprueba la Wi-Fi, el certificado y el emisor. La señal podría haber salido. Seguimos buscando tu PC.';
      panel.classList.toggle('waiting121',accepted);
      timer=setTimeout(()=>{
        if(!d.open)return;
        panel.classList.remove('waiting121');
        if(accepted)detail.textContent='La PC aún no responde. Revisa Ethernet y que Luma arranque con Windows.';
        retry.hidden=result==='missing';
      },accepted?45000:10500);
    }
    if(Relay121.native&&href){
      label.textContent=offline?'Encender por Wi-Fi':'Deja listo tu encendido';
      detail.textContent=offline?'Confirma el envío en Luma Hub.':'Guarda esta PC para encenderla desde Luma Hub aunque esté apagada.';
      const link=node(panel,'a',offline?'Encender mi PC':'Preparar encendido','nativeWake71');
      link.href=href;
    }else{
      Relay121.load().then(g=>{
        if(!d.open)return;
        if(g&&offline){void send();return;}
        label.textContent=g?'Encendido web preparado':'Hace falta un emisor en tu red';
        detail.textContent=g?'Con la PC apagada, abre esta app en tu Wi-Fi y toca Encender mi PC.':
          'El navegador no envía la señal de red por sí solo. Si tienes Luma Relay o Home Assistant, añade su enlace en Luma para Windows → Conectar móvil → Permisos.';
      });
    }
    const details=node(d,'details','','wakeData120');
    details.open=!href;
    node(details,'summary','Datos de conexión');
    if(href&&!Relay121.native){
      const link=node(details,'a','Abrir Luma Hub para encender','nativeWake71');
      link.href=href;
      node(details,'p','Este enlace requiere la versión instalada de Luma Hub para móvil.');
    }
    for(const [label,v] of Object.entries({IP:valid.address,MAC:valid.mac,Difusión:valid.broadcast,UDP:'9'})){
      const row=node(details,'div','','row');
      node(row,'small',label);
      const copy=button(row,v,async()=>{
        try{await navigator.clipboard.writeText(v);feedback.textContent=label+' copiado';}
        catch{feedback.textContent='Copia manualmente '+v;}
      });
      copy.setAttribute('aria-label','Copiar '+label+' '+v);
    }
    const feedback=node(d,'p','');feedback.setAttribute('role','status');
    const persist=button(d,'Guardar para usar sin conexión',()=>{
      if(!can(32)||!Wake120.remember(valid,true)){
        feedback.textContent='No se pudo guardar. Revisa los permisos de la PC y el almacenamiento del navegador.';return;
      }
      wakeShortcut();savedState();wakeTime=0;d.close();void checkWake().then(t=>{if(t&&!paused)wakeSheet(t);});
    },'primary');
    const forget=button(d,'Olvidar estos datos',()=>{
      Wake120.forget(true);wakeShortcut();
      d.close();
    });
    function savedState(){
      const saved=Wake120.read();
      persist.hidden=offline||!!saved;
      forget.hidden=!saved;
      feedback.textContent=saved?'Destino guardado en este navegador, disponible sin conexión.':'El destino no está guardado en este navegador.';
    }
    savedState();
    node(d,'small','Prueba primero en suspensión. El encendido desde apagado depende de la placa, el adaptador y su alimentación. Cada app guarda sus propios datos.');
  }
  let wakeCache,wakeTime=0,wakePending=null,wakeEpoch=0;
  function checkWake(){
    if(!can(32)||paused)return Promise.resolve(null);
    if(wakePending)return wakePending;
    if(Date.now()<wakeTime)return Promise.resolve(wakeCache);
    const epoch=wakeEpoch;
    wakeTime=Date.now()+30000;
    wakePending=api('wake','',undefined,12000).then(w=>{
      if(epoch!==wakeEpoch||!can(32)||paused)return null;
      wakeTime=Date.now()+60000;wakeCache=Wake120.clean(w);
      if(wakeCache&&Wake120.remember(wakeCache))void Relay121.sync(w.relay121);
      else Wake120.forget();
      wakeShortcut();
      return wakeCache;
    }).catch(()=>null).finally(()=>{if(epoch===wakeEpoch)wakePending=null;});
    return wakePending;
  }
  async function deckWake(top){
    const target=await checkWake();
    if(!top.isConnected||!target||!can(32))return;
    const b=button(top,'Encender',()=>wakeSheet(wakeCache),'wake51');
    b.setAttribute('aria-label','Encender equipo · Wake-on-LAN');
    symbol(b,'wake','power');
  }
  function remote51(){
    if(!can(64))return locked('Control remoto · Activa Ratón y teclado en la PC');
    const root=node(view,'section','','remote51 wide');
    const tabs=node(root,'div','','switch51'),stage=node(root,'div','','stage51');
    const selectTab=i=>{
      if(stage.dataset.mode===String(i))return;
      stage.dataset.mode=i;
      [...tabs.children].forEach((b,j)=>b.setAttribute('aria-pressed',i===j));stage.replaceChildren();
      if(i===1)return keyboard(stage);
      if(i===2){
        const card=node(stage,'div','','compose51');
        const label=node(card,'div','','remoteTitle');node(label,'strong','Enviar texto');
        const counter=node(label,'small','0 / 300');
        const input=node(card,'textarea');input.placeholder='Escribe aquí con tu teléfono…';input.maxLength=300;
        input.autocomplete='off';input.setAttribute('aria-label','Texto para escribir en la PC');
        node(card,'p','Se escribirá en la ventana activa de la PC. Evita enviar contraseñas.');
        const row=node(card,'div','','switch51');
        button(row,'Borrar',()=>{input.value='';input.oninput();});
        const paste=button(row,'Enviar a PC',async()=>{
          const value=input.value.replace(/[\r\n\t]+/g,' ');
          if(!value.trim()||!can(64)||paused||document.hidden||!input.isConnected)return;
          const original=input.value;
          try{await api('type',value,undefined,8000);if(original===input.value)input.value='';toast('Texto enviado');}
          finally{setTimeout(input.oninput,0);}
        },'primary');
        input.oninput=()=>{counter.textContent=input.value.length+' / 300';paste.disabled=!input.value.trim();};
        input.oninput();return;
      }
      const pad=node(stage,'div','','surface51');
      const art=node(pad,'div','','target51');
      mark55(art,13);
      node(pad,'strong','Desliza para mover');
      node(pad,'small','Toca para hacer clic');
      const wheel=node(pad,'div','⌃  ⋮  ⌄','rail51');wheel.setAttribute('aria-label','Desplazamiento vertical');
      const buttons=node(stage,'div','','click51');
      const speed=node(stage,'div','','speed51');node(speed,'span','Sensibilidad');
      const range=node(speed,'input');range.type='range';range.min=5;range.max=35;range.value=stored('luma.speed',16);
      range.setAttribute('aria-label','Sensibilidad del ratón');
      const num=node(speed,'b');range.oninput=()=>num.textContent=(range.value/10).toFixed(1)+'×';range.oninput();
      range.onchange=()=>save('luma.speed',Number(range.value));
      const send=async value=>{
        if(paused||!can(64)||!pad.isConnected||document.hidden)return;
        try{await api('mouse',value,undefined,4500);}
        catch(e){if(pad.isConnected&&!paused)toast(e.message);}
      };
      for(const [id,name] of [['left','Izquierdo'],['middle','Central'],['right','Derecho']])button(buttons,name,()=>send(id));
      let pointer=null,x,y,dx=0,dy=0,scroll=0,rail=false,moved=false,busy=false,epoch=pauseId;
      const cancelTouch=()=>{pointer=null;dx=dy=scroll=0;pad.classList.remove("touching");};
      pad.onlostpointercapture=e=>{if(e.pointerId===pointer)cancelTouch();};
      async function flush(){
        if(paused||epoch!==pauseId||document.hidden||!pad.isConnected){cancelTouch();return;}
        if(busy)return;
        const clip=n=>Math.min(400,Math.max(-400,Math.round(n)));
        const a=clip(dx),b=clip(dy);
        if(Math.abs(scroll)<20&&!a&&!b)return;
        busy=true;
        if(Math.abs(scroll)>=20){const dir=Math.sign(scroll);scroll-=dir*20;await send(dir>0?'wheelDown':'wheelUp');}
        else{dx-=a;dy-=b;await send(a+','+b);}
        setTimeout(()=>{busy=false;flush();},48);
      }
      pad.onpointerdown=e=>{
        if(epoch!==pauseId){cancelTouch();epoch=pauseId;}
        if(pointer!==null||paused||document.hidden||!can(64))return;
        pointer=e.pointerId;try{pad.setPointerCapture(pointer);}catch{}x=e.clientX;y=e.clientY;
        rail=e.target===wheel;moved=false;pad.classList.add('touching');
      };
      pad.onpointermove=e=>{
        if(pointer!==e.pointerId)return;
        const a=e.clientX-x,b=e.clientY-y;
        if(!moved&&Math.hypot(a,b)<3)return;
        x=e.clientX;y=e.clientY;moved=true;
        if(rail)scroll=Math.max(-100,Math.min(100,scroll+b));
        else{dx+=a*range.value/10;dy+=b*range.value/10;}
        flush();
      };
      pad.onpointercancel=pad.onpointerup=e=>{
        if(pointer!==e.pointerId)return;
        if(e.type==='pointercancel'||epoch!==pauseId){cancelTouch();return;}
        if(e.type==='pointerup'&&!moved&&!rail)send('left');
        pointer=null;scroll=0;pad.classList.remove('touching');
      };
    };
    ['Mouse','Teclado','Texto'].forEach((name,i)=>button(tabs,name,()=>selectTab(i)));
    selectTab(0);
  }
  function keyboard(host){
    if(!can(64)||paused)return;
    const d=host?node(host,'div','','inline51'):sheet('Teclado');
    d.classList.add('kbd');
    const row=node(d,'div','','kbrow'),status=node(d,'small','Escribe en la ventana seleccionada de la PC.');
    if(host){row.hidden=true;status.hidden=true;}
    const send=async v=>{
      if(!can(64)||paused||document.hidden||!d.isConnected)return;
      try{await api('mouse',v,undefined,4500);status.textContent='Escribe en la ventana seleccionada de la PC.';}
      catch(e){status.textContent=e.message;throw e;}
    };
    button(row,'↑ Rueda',()=>send('wheelUp'));button(row,'↓ Rueda',()=>send('wheelDown'));
    const tabs=node(d,'div','','kbrow'),board=node(d,'div','','kbboard'),mods=node(d,'div','','kbrow');
    let flags=0,caps=false,mode=0,chain=Promise.resolve(),pending=0;
    const keys={'Esc':27,'Tab':9,'↵':13,'⌫':8,'Espacio':32,'←':37,'↑':38,'→':39,'↓':40,'Inicio':36,'Fin':35,'Re Pág':33,'Av Pág':34,'Insert':45,'Supr':46,'Impr':44,'Pausa':19,'Bloq Num':144,'Bloq Des':145,'Menú':93,'Win':91};
    for(let i=1;i<=12;i++)keys['F'+i]=111+i;
    const rows=[
      ['1234567890','qwertyuiop','asdfghjklñ',['⇧',...'zxcvbnm','⌫'],['Tab',',','Espacio','.','↵']],
      ['¡!¿?@#$%&*','()[]{}<>/\\',...["+-=_|~^:;´","áéíóúü°€"].map(s=>[...s]),['⇧','"',"'",'Espacio','`','⌫','↵']],
      [['Esc','Tab','Insert','Supr','⌫'],['Inicio','↑','Fin','Re Pág'],['←','↓','→','Av Pág'],['Impr','Pausa','Bloq Des','Menú'],['Win','Espacio','↵']],
      [0,4,8].map(n=>Array.from({length:4},(_,i)=>'F'+(n+i+1))).concat([['Esc','Tab','⌫','↵']]),
      [['Bloq Num','/','*','-'],['7','8','9','+'],['4','5','6','⌫'],['1','2','3','↵'],['0','.','←','→']]
    ];
    function draw(){
      board.replaceChildren();
      [...tabs.children].forEach((b,i)=>b.setAttribute('aria-pressed',mode===i));
      [...mods.children].forEach((b,i)=>b.setAttribute('aria-pressed',i===4?caps:!!(flags&(1<<i))));
      for(const group of rows[mode]){
        const line=node(board,'div','','kbrow');
        for(let key of group){
          // Shift and Caps change letters, never the lookup name of a virtual key.
          if(key.length===1&&!!(flags&1)!==caps)key=key.toUpperCase();
          const b=node(line,'button',key);
          if(key==='Espacio')b.style.flexGrow=4;
          if(key==='⇧')b.setAttribute('aria-pressed',!!(flags&1));
          b.onclick=()=>{
            if(key==='⇧'){flags^=1;draw();return;}
            if(paused||pending>=10||!d.isConnected)return;
            const num=mode===4?'0123456789*+,-./'.indexOf(key):-1;
            const vk=num>=0?96+num:keys[key];
            const cmd='key-'+flags+'-'+(vk?'v'+vk:'u'+key.charCodeAt(0));
            if(flags){flags=0;draw();}
            const epoch=pauseId;
            pending++;chain=chain.then(()=>epoch===pauseId&&d.isConnected&&!document.hidden&&send(cmd))
              .catch(e=>{if(host&&epoch===pauseId&&d.isConnected)toast(e.message);}).finally(()=>pending--);
          };
        }
      }
    }
    ['ABC','#+=','Navegar','F1–12','123'].forEach((name,i)=>button(tabs,name,()=>{mode=i;draw();}));
    ['Shift','Ctrl','Alt','Win','Mayús'].forEach((name,i)=>button(mods,name,()=>{if(i===4)caps=!caps;else flags^=1<<i;draw();}));
    draw();
  }
  function readingPanel129(){
    const area=section('Lectura y movimiento');area.classList.add('reading129');
    const example=node(area,'div','','preview129');
    const landscape=node(example,'i');landscape.setAttribute('aria-hidden','true');
    const caption=node(example,'div');
    node(caption,'small','VISTA PREVIA');node(caption,'strong','Luz de montaña');
    node(caption,'p','Tu biblioteca, a tu ritmo.');
    const sizes=node(area,'div','','sizes129');
    sizes.setAttribute('role','group');sizes.setAttribute('aria-label','Tamaño de lectura');
    for(const [value,label] of [['normal','Normal'],['large','Grande'],['extra','Extra']]){
      const b=button(sizes,'',()=>update('size',value));b.dataset.size129=value;
      node(b,'b','Aa').setAttribute('aria-hidden','true');node(b,'span',label);
    }
    const options=node(area,'div','','options129');
    const settings=[
      ['still','Reducir movimiento','Evita efectos de entrada y transiciones.'],
      ['contrast','Más contraste','Resalta textos, bordes y foco.'],
      ['art','Reflejo de portada','Colorea la tarjeta de la última partida.'],
      ['zoom','Zoom táctil','Permite ampliar la página con dos dedos.']
    ];
    const toggles=settings.map(([key,label,hint])=>{
      const b=button(options,'',()=>update(key,!reading129[key]));
      b.setAttribute('role','switch');b.setAttribute('aria-label',label);
      const info=node(b,'span');node(info,'strong',label);
      const detail=node(info,'small',hint);detail.id='hint129-'+key;b.setAttribute('aria-describedby',detail.id);
      node(b,'i').setAttribute('aria-hidden','true');
      return {b,key,detail,hint};
    });
    const end=node(area,'div','','note129');
    const status=node(end,'small','');status.setAttribute('role','status');
    button(end,'Restablecer',()=>update());
    function sync(){
      for(const b of sizes.children)b.setAttribute('aria-pressed',String(b.dataset.size129===reading129.size));
      for(const {b,key,detail,hint} of toggles){
        const system=key==='still'&&motion129.matches;
        b.disabled=system;
        b.setAttribute('aria-checked',String(system||reading129[key]));
        detail.textContent=system?'Activado por tu sistema.':hint;
      }
    }
    function update(key,value){
      if(key)reading129[key]=value;else Object.assign(reading129,defaults129());
      applyReading129();
      document.dispatchEvent(new CustomEvent('zoom129',{detail:reading129.zoom}));
      let saved=true;
      try{
        const {zoom,...prefs}=reading129;
        localStorage.setItem(readingKey129,JSON.stringify(prefs));
        localStorage.setItem('luma.zoom',zoom?'yes':'no');
      }catch{saved=false;}
      status.textContent=saved?(key?'Guardado en este navegador.':'Preferencias locales restablecidas.'):'Solo para esta sesión. El navegador no permite guardar.';
      sync();
    }
    status.textContent='Solo en este navegador. Deck y Control conservan su distribución.';
    area.addEventListener('motion129',sync);sync();
  }
  function tools(){
    if(can(8)){
      const files=section('Archivos y capturas','Hasta 16 MiB por archivo. Elige el destino en Windows. Los archivos recibidos en PC se guardan como .bin.');
      const input=node(files,'input');input.type='file';input.hidden=true;
      const choose=button(files,'Elegir archivo',()=>input.click(),'file55');mark55(choose,9);
      const selected=node(files,'small','','filename55');selected.setAttribute('aria-live','polite');
      input.onchange=()=>{selected.textContent=input.files[0]?.name||'';};
      button(files,'Enviar a la PC',async()=>{
        const f=input.files[0];if(!f||!f.size||f.size>16777216)throw Error('Selecciona un archivo de hasta 16 MiB.');
        toast('Elige dónde guardarlo en la PC');await api('upload',f.name,f);input.value='';selected.textContent='';toast('Archivo guardado');
      });
      button(files,'Recibir de la PC',()=>receive(files,'download'));button(files,'Capturar pantalla',()=>receive(files,'capture'));
      const shared=section('Texto y enlaces','Solicita permiso en Windows en cada intercambio.');
      const text=node(shared,'textarea');text.placeholder='Texto o enlace HTTPS';text.maxLength=1800;
      button(shared,'Copiar a Windows',()=>run('paste',text.value));
      button(shared,'Leer portapapeles',async()=>{text.value=(await api('copy')).text;text.select();});
      button(shared,'Abrir enlace',()=>run('link',text.value));
    }
    if(can(16)){
      const screen=section('Monitor principal','Confirma los cambios en la PC. La resolución se restaura si no la aceptas en 15 segundos.');
      const opts=node(screen,'div');
      button(screen,'Consultar pantalla',async()=>{
        const r=await api('displays');opts.replaceChildren();
        const choices=select(opts,Object.fromEntries(r.modes.map(k=>[k,k])),'Resolución y Hz');choices.value=r.current;
        button(opts,'Aplicar resolución',()=>run('display',choices.value));
        if(r.brightness>=0){
          const b=node(opts,'input');b.type='range';b.min=5;b.max=100;b.value=r.brightness;b.setAttribute('aria-label','Brillo del monitor');
          button(opts,'Aplicar brillo',()=>run('display','b:'+b.value));
        }else node(opts,'p','El monitor no comunica el brillo por DDC.');
      });
      const backup=section('Configuración','Guarda una copia local de los ajustes y perfiles de Windows.');
      button(backup,'Crear copia',()=>run('backup'));
    }
    if(can(32)){
      const power=section('Energía','Las acciones necesitan confirmación en Windows.');
      button(power,'Preparar encendido remoto',async()=>wakeSheet(await api('wake')));
      const box=grid(power);
      for(const [key,label] of Object.entries({sleep:'Suspender',restart:'Reiniciar',off:'Apagar'}))
        button(box,label,()=>{if(confirm(label+' la PC ahora?'))return run('energy',key);});
      const minutes=select(power,{15:'15 minutos',30:'30 minutos',60:'1 hora',120:'2 horas'},'Apagar en');
      button(power,'Programar apagado',async()=>{await run('energy',minutes.value);toast('Apagado programado');});
      button(power,'Cancelar apagado',async()=>{await run('energy','cancel');toast('Temporizador cancelado');});
    }
    readingPanel129();
    const info=section('Este dispositivo','Permisos asignados desde Luma en Windows.');
    const all=['Estadísticas','Juegos','Audio avanzado','Transferencias','Pantalla','Energía','Control remoto','Automatizaciones'];
    node(info,'p',[online.rgb?'Luces':'',online.media?'Multimedia':'',...all.filter((x,i)=>can(1<<i))].filter(Boolean).join(' · '));
    quick71(info,true);
    button(info,'Actualizar aplicación',()=>location.assign('/actualizar'));
      button(info,'Instalar Luma',async()=>{const msg=await LinkHub.install();if(msg)toast(msg);});
    button(info,'Desvincular teléfono',()=>el('logout').click(),'danger');
    node(info,'small','Luma Hub 16.0 · '+online.backend);
    const license=node(info,'a','Licencia del lector QR');license.href='/jsQR-license.txt';license.target='_blank';license.rel='noopener';
  }
  setInterval(()=>{if([1,3,4].includes(page))poll();},2500);
  setInterval(()=>{
    if(page!==2||document.hidden||el('controls').hidden)return;
    if(document.querySelector('.padKey[data-metric="clock"]'))updateTiles57();
    if(tick58++%2===0||document.querySelector('.padKey[data-metric]'))poll();
  },1000);
  let tick58=0;
  function forgetWake(){
    ++wakeEpoch;wakePending=null;Wake120.forget();
    wakeBtn.hidden=true;wakeTime=0;wakeCache=null;
    document.querySelector('dialog.wake55[open]')?.close();
  }
  return {confirmHost71,busy:()=>edit||saving||!!window.pending52?.()||Pad62.busy(),
  pause(){
    const first=!paused;
    paused=true;stale100=true;updateConsole100();alert71.hidden=true;pauseId++;stop5();cancel59?.();Pad62.pause();
    if(first&&can(2)){
      // An outstanding response may outlive the Wi-Fi link. It cannot
      // authorize a previous game card after the next /state response.
      ++feedVersion71;lastPoll71=0;polling71=false;
      if(shelf175?.profile){
        forgetNotices175();feedLabels71();
        clearTimeout(tick);el('message').textContent='';
        view.querySelector('.resume127')?.dispatchEvent(new CustomEvent('player175',{detail:'pause'}));
      }
    }
  },reset(){
    eraseArt102();generation60++;clearFeed71();reading=loading=saving=false;
    for(const key of ['draft','apartado','saved','conflict','links152','pulse152'])keep60(key,null);
    memory60.clear();scope60='';clearHistory60();resetContext152();
    forgetWake();
    document.querySelectorAll('dialog.sheet[open]').forEach(d=>d.close());
    activeGroup115=0;hardware511.hidden=true;Pad62.reset();
    stop5();trail.length=0;flipped.clear();
    cancel59?.();clearSamples60();layout=null;draft=null;edit=false;access=-1;profile='';override='';stats={};online={};page=destination175();padPage=0;
    closeCovers71?.();closeCovers71=null;view.replaceChildren();
  },update(s){
    // Another tab can replace the pairing cookie while this one is suspended.
    if(scope60&&scope60!==s.deckScope)this.reset();
    const resumed=paused;paused=false;if(resumed)queueMicrotask(drainArt102);
    hardware511.hidden=false;
    setScope60(s.deckScope);
    const previous66=online;
    const next=s.access||0,first=access===-1,changed=access^next;
    const rgbChanged=previous66.rgb!==s.rgb;
    const permissions66=first||!!changed||rgbChanged||previous66.media!==s.media;
    const changes66={
      lighting:previous66.lighting66!==s.lighting66,inventory:previous66.inventory66!==s.inventory66,
      scene:['game','mode','on','color'].some(k=>previous66[k]!==s[k]),resumed
    };
    online=s;access=next;
    if(resumed&&document.querySelector('dialog.wakeOffline120[open]')){
      document.querySelector('dialog.wakeOffline120[open]').close();toast('Tu PC está en línea');
    }
    if(can(32)&&(first||resumed||(changed&32)||Date.now()>=wakeTime))checkWake();
    if(resumed)drainArt102();
    actions.console[0]=s.consoleName==='Biblioteca'?'Biblioteca':'Luma';
    if(permissions66){
      stop5();
      if(!can(2)){clearFeed71();eraseArt102();active152=named152=null;aliases152.clear();}
      if(!can(4))document.querySelectorAll('dialog.mixer100[open],dialog.console100[open]').forEach(d=>d.close());
      if(!can(1)){document.querySelector('dialog.metric71[open]')?.close();document.querySelector('dialog.health71[open]')?.close();profile='';stats={};clearSamples60();}
      if(!can(32))forgetWake();
      if(!can(64))document.querySelectorAll('dialog.kbd[open]').forEach(d=>d.close());
      if(!first&&(changed&1))document.querySelector('dialog.inventory511[open]')?.close();
    }
    // Refresh only the screens affected by the permission change. In particular,
    // revoking media access must not discard an unfinished keyboard preview.
    const affected=[4|128,1,255,1|2|4|64,255,64,0,64,128][page];
    if(!first&&page===6&&(rgbChanged||(changed&(2|4|64))))
      view.querySelector(".hub52")?.dispatchEvent(new CustomEvent("permission71",{detail:{next:s,changed,rgbChanged}}));
    const rebuild=first||!!(changed&affected)||[2,4].includes(page)&&permissions66;
    if(rebuild){
      if(edit&&page===2){if(!saving)renderDeck();}
      else go(page,true);
    }else{
      if(changes66.lighting||changes66.inventory||resumed)
        document.querySelector('dialog.inventory511[open]')?.dispatchEvent(new Event('hardware66'));
      if(Object.values(changes66).some(Boolean))
        view.querySelector('.hub52')?.dispatchEvent(new CustomEvent('hardware66',{detail:changes66}));
      if(resumed){
        view.querySelector('.library')?.dispatchEvent(new Event('resume'));
        view.querySelector('.resume127')?.dispatchEvent(new Event('online179'));
        poll();
      }
    }
    Pad62.sync(s);pollFeed71();
    if(page===2)updateTiles57();
    el('lightActions').hidden=page!==0||!el('lightActions').childElementCount;
    if(!layout||layout.revision!==s.revision)loadLayout();
  }};
})();
