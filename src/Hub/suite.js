'use strict';
const Suite=(()=>{
  const el=id=>document.getElementById(id), view=el('suite'), nav=el('nav');
  const pages=['Luces','Monitor','Botones','Juegos','Más'];
  const paths=['M12 3a7 7 0 0 0-4 13v2h8v-2a7 7 0 0 0-4-13ZM9 22h6','M3 12h4l3-8 4 16 3-8h4','M3 3h7v7H3ZM14 3h7v7h-7ZM3 14h7v7H3ZM14 14h7v7h-7Z','M8 6h8q4 0 5 8l1 4q-1 4-6-2H8q-5 6-6 2l1-4q1-8 5-8ZM6 11h4M8 9v4M15 12h.2M18 10h.2','M4 6h16M4 12h16M4 18h16M9 4v4M14 10v4M8 16v4'];
  const presets={gaming:'Gaming',competitive:'Competitivo',code:'Programación',cinema:'Cine',night:'Nocturno',stream:'Streaming',console:'Consola'};
  const signals={off:'Normal',heat:'Temperatura GPU',mic:'Micrófono',download:'Descarga',battery:'Batería',events:'Eventos del juego',music:'Graves · medios · agudos'};
  let page=0,access=-1,online={},tick=0,version=0,profile='',stats={},reading=false,edit=false;
  const can=bit=>(access&bit)===bit;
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
  async function api(route,value='',body){
    const ctrl=new AbortController(),timeout=setTimeout(()=>ctrl.abort(),90000);
    try{
      const r=await fetch('/'+route,{method:'POST',signal:ctrl.signal,body,
        headers:{'X-Luma':'3','X-Value':encodeURIComponent(value)},credentials:'same-origin',cache:'no-store'});
      if(!r.ok)throw Error(r.status===403?'Revisa los permisos en la PC.':r.status===429?'Espera un momento.':'Acción cancelada o función no disponible en esta PC.');
      return await r.json();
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
  function go(i){
    page=i;version++;edit=false;
    [...nav.children].forEach((b,j)=>b.setAttribute('aria-current',i===j?'page':'false'));
    el('controls').classList.toggle('sub',i!==0);view.hidden=i===0;view.replaceChildren();
    if(i===1){if(can(1))monitor();else locked('Activa Estadísticas');}
    if(i===2)deck();
    if(i===3){if(can(2))games();else locked('Activa Juegos y ventanas');}
    if(i===4)tools();
    window.scrollTo(0,0);
    poll();
  }
  pages.forEach((label,i)=>{
    const b=button(nav,label,()=>go(i));
    const ns='http://www.w3.org/2000/svg',s=document.createElementNS(ns,'svg'),p=document.createElementNS(ns,'path');
    s.setAttribute('viewBox','0 0 24 24');p.setAttribute('d',paths[i]);s.append(p);b.prepend(s);
  });
  const metrics={fps:['FPS',''],low:['1 % low',' FPS'],cpu:['CPU',' %'],gpu:['GPU',' %'],cpuTemp:['CPU',' °C'],gpuTemp:['GPU',' °C'],ram:['RAM',' GB'],vram:['VRAM',' GB'],watts:['Potencia GPU',' W'],cpuPower:['Potencia CPU',' W'],fan:['Ventilador GPU',' %'],rpm:['Ventilador',' RPM'],pump:['Bomba',' RPM'],ping:['Red del juego',' ms'],rtt:['Móvil ↔ PC',' ms'],down:['Bajada',' Mbps'],up:['Subida',' Mbps'],download:['Descarga',' %']};
  function monitor(){
    const top=section('Sesión','',true);top.id='gameInfo';node(top,'strong','','big');node(top,'p');
    const area=node(view,'div','','tiles wide');
    for(const [id,v] of Object.entries(metrics)){
      const box=node(area,'div','','card meter');box.id='metric-'+id;
      node(box,'small',v[0]);node(box,'strong','—');node(box,'i');
    }
    section('Diagnóstico').id='advice';
    section('Últimas sesiones').id='history';draw();
  }
  function draw(){
    if(!el('gameInfo'))return;
    const s=stats;
    el('gameInfo').querySelector('strong').textContent=s.title?s.title+' · '+s.time:'Escritorio';
    el('gameInfo').querySelector('p').textContent='Mando · '+(s.pad||'Consultando…')+(s.timer?' · Apagado en '+Math.ceil(s.timer/60)+' min':'');
    for(const [id,v] of Object.entries(metrics)){
      const card=el('metric-'+id),n=s[id],cap=s[id+'Max'];
      card.querySelector('strong').textContent=n==null?'Sin datos':n+(cap?' / '+cap:'')+v[1];
      card.classList.toggle('dim',n==null);
      card.querySelector('i').style.width=n==null?'0%':Math.min(100,n*100/(cap||100))+'%';
    }
    const tips=[];
    if(s.ram>s.ramMax*.9)tips.push('RAM casi llena. Revisa aplicaciones en segundo plano.');
    if(s.vram>s.vramMax*.92)tips.push('VRAM casi llena. Prueba texturas de menor resolución.');
    if(s.gpu>95)tips.push('GPU al máximo. Para reducir su carga prueba limitar los FPS.');
    if(s.rtt>100)tips.push('Respuesta lenta entre el teléfono y la PC. Revisa la señal Wi-Fi.');
    if(!tips.length)tips.push('Sin avisos de memoria, carga gráfica o conexión local.');
    if(s.fps==null)tips.push('Los FPS requieren un juego compatible con RivaTuner o un complemento.');
    if(s.cpuTemp==null)tips.push('Las temperaturas y RPM adicionales dependen de los sensores publicados.');
    for(const [id,items] of [['advice',tips],['history',s.history?.length?s.history:['Las partidas aparecerán aquí al salir del juego.']]]){
      const area=el(id);area.querySelectorAll('p').forEach(x=>x.remove());items.forEach(t=>node(area,'p',t));
    }
  }
  async function poll(){
    if(reading||document.hidden||el('controls').hidden||!can(1))return;
    reading=true;
    try{
      const start=performance.now(),s=await api('stats');
      s.rtt=Math.round(performance.now()-start);
      const different=profile!==(s.title||'');stats=s;profile=s.title||'';
      if(page===1)draw();
      if(page===2&&different&&!edit)go(2);
      if(el('padState'))el('padState').textContent=s.pad||'Buscando mando…';
    }catch{}finally{reading=false;}
  }
  const actions={
    mic:['Micrófono','microphone','',4],mute:['Mute Discord','discord','mute',4],deaf:['Ensordecer','discord','deaf',4],
    capture:['Captura','capture','',8],clip:['Últimos segundos','clip','',2],record:['Grabar / parar','record','',2],
    spotify:['Spotify','open','spotify',2],next:['Siguiente','media','next',0],play:['Play / pausa','media','play',0],
    down:['Volumen −','media','down',0],up:['Volumen +','media','up',0],lights:['Iluminación','tab','',0],
    discord:['Discord','open','discord',2],console:['Winhanced','open','console',2],xbox:['Xbox','open','xbox',2],desktop:['Escritorio','desktop','',2],
    obs:['OBS','open','obs',2],code:['VS Code','open','code',2],steam:['Steam','open','steam',2],
    find:['Buscar mando','find','',2],monitor:['Estadísticas','tab','1',1]
  };
  for(let i=1;i<=4;i++)actions['obs'+i]=['Escena '+i,'obs',i,2];
  Object.entries(presets).forEach(([k,label])=>actions['mode'+k]=[label,'automation',k,128]);
  function stored(k,fallback){try{return JSON.parse(localStorage.getItem(k))??fallback;}catch{return fallback;}}
  function save(k,v){localStorage.setItem(k,JSON.stringify(v));}
  function deck(){
    const key='deck4.'+(profile||'home');
    const card=section('Botones · '+(profile||'General'),'',true);
    const a=node(card,'div','','row');node(a,'small','Personaliza cada juego desde aquí');
    let keys=stored(key,['lights','play','next','down','up','mic','discord','xbox','console','capture','clip','monitor']);
    const labels=stored('labels4.'+key,{});
    const custom=stored('custom4',[]);
    for(const app of custom)actions['app'+app.id]=[app.name,'open',app.id,2];
    const available=k=>actions[k]&&can(actions[k][3])&&(actions[k][1]!=='media'||online.media);
    const render=()=>{
      container.replaceChildren();toggle.textContent=edit?'Listo':'Editar';
      keys.forEach((k,i)=>{
        if(!actions[k]||!edit&&!available(k))return;
        const [,route,value]=actions[k],label=labels[k]||actions[k][0];
        if(edit){
          const row=node(container,'div','','deckEdit');const field=node(row,'input');field.value=label;field.maxLength=30;field.setAttribute('aria-label','Nombre del botón');
          field.onchange=()=>{labels[k]=field.value.trim();save('labels4.'+key,labels);};
          button(row,'↑',()=>{if(i>0){[keys[i],keys[i-1]]=[keys[i-1],keys[i]];persist();}}).setAttribute('aria-label','Subir '+label);
          button(row,'×',()=>{keys.splice(i,1);persist();}).setAttribute('aria-label','Quitar '+label);
        }else {const tile=button(container,label,async()=>{
          if(route==='tab')return go(Number(value));
          if(route==='capture')return receive(card,'capture');
          await run(route,value);
          if(route==='automation')afterMode(value);
        });
        const glyph={media:'▶',microphone:'◉',open:'↗',capture:'▣',record:'●',automation:'✦',tab:'◌',clip:'↶',obs:'▤',desktop:'▱',discord:'◉',find:'⌖'};
        const icon=document.createElement('span');icon.className='tileIcon';icon.textContent=({up:'＋',down:'−',next:'▶▏'})[k]||glyph[route]||'✦';
        icon.setAttribute('aria-hidden','true');tile.prepend(icon);}
      });
      if(edit){
        if(can(2))button(container,'Añadir juego o app',async()=>{
          const apps=(await api('library')).apps;
          const row=node(container,'div','','deckEdit');
          const pick=select(row,Object.fromEntries(apps.map(x=>[x.id,x.name])),'Aplicación');
          button(row,'Añadir',()=>{
            const app=apps.find(x=>x.id===pick.value);
            if(!app)return;
            if(!custom.some(x=>x.id===app.id)){custom.push(app);save('custom4',custom);}
            const id='app'+app.id;actions[id]=[app.name,'open',app.id,2];
            if(!keys.includes(id))keys.push(id);
            persist();
          });
        });
        const list=Object.keys(actions).filter(k=>available(k)&&!keys.includes(k));
        if(list.length){
          const row=node(container,'div','','deckEdit');const picker=select(row,Object.fromEntries(list.map(k=>[k,actions[k][0]])),'Nuevo botón');
          button(row,'Añadir',()=>{keys.push(picker.value);persist();});
        }
        button(container,'Restablecer',()=>{localStorage.removeItem(key);go(2);});
      }
      container.classList.toggle('editing',edit);
    };
    function persist(){save(key,keys);render();}
    const toggle=button(a,'Editar',()=>{edit=!edit;render();});
    const container=grid(card);render();
    if(can(4)){
      const mix=section('Mezclador','Volumen de las sesiones de audio de Windows.');
      const sliders=node(mix,'div');
      const reload=async()=>{
        const rows=await api('mix');sliders.replaceChildren();
        rows.forEach(x=>{
          const label=node(sliders,'label',x.name+' · '+x.level+' %');
          const range=node(sliders,'input');range.type='range';range.max=100;range.value=x.level;range.setAttribute('aria-label',x.name);
          range.oninput=()=>label.textContent=x.name+' · '+range.value+' %';
          range.onchange=()=>run('volume',x.id+':'+range.value).catch(e=>toast(e.message));
        });
      };
      button(mix,'Actualizar',reload);reload().catch(e=>toast(e.message));
    }
    if(can(128))modes4();
    if(!can(4)||!can(2))locked('Más botones disponibles');
    if(can(2))node(section('Integraciones'),'p','Game Bar gestiona las grabaciones. En OBS asigna Ctrl + Alt + F1 a F4 a las escenas. Los atajos de Discord requieren su ventana disponible.');
  }
  function afterMode(k){
    if(['gaming','competitive'].includes(k)&&can(1))go(1);
    else if(k==='cinema'||k==='night')go(0);
    else if(k==='console'&&can(2))go(3);
    else toast('Modo '+presets[k]+' activado');
  }
  function modes4(){
    const card=section('Modos inteligentes','El modo nocturno ajusta el volumen al 15 %. Consola abre Winhanced.');
    const box=grid(card);
    for(const [id,name] of Object.entries(presets))button(box,name,async()=>{await run('automation',id);afterMode(id);});
    const signal=section('Luz reactiva','Temporales. Elige Normal para detener la reacción.');
    const choice=select(signal,signals,'Fuente de color');choice.value=stats.smart||'off';
    button(signal,'Aplicar',async()=>{await run('smart',choice.value);toast('Luz reactiva actualizada');});
    const rule=section('Al entrar en un juego','Se aplica la iluminación elegida al juego activo y se recupera la anterior al salir.');
    const choose=select(rule,{...presets,off:'Eliminar regla'},'Regla por juego');
    button(rule,'Guardar para '+(profile||'el juego activo'),async()=>{await run('rules',choose.value);toast('Regla guardada');});
  }
  function games(){
    const card=section('Biblioteca','',true);
    const row=node(card,'div','','row');
    const search=node(row,'input');search.type='search';search.placeholder='Buscar juego o aplicación';search.setAttribute('aria-label',search.placeholder);
    const list=node(card,'div','','library');
    const tabs=section('Cambiar de ventana','Windows puede pedir un clic para enfocar algunas aplicaciones.');
    const windows=grid(tabs);
    const controller=section('Mando','');node(controller,'p',stats.pad||'Usa XInput si está disponible.').id='padState';
    button(controller,'Buscar por vibración',()=>run('find'));
    button(controller,'Modo consola',()=>run('open','console'));
    let fav=stored('fav4',[]);
    async function reload(){
      const data=await api('library');
      function drawGames(){
        list.replaceChildren();
        const items=data.apps.filter(x=>x.name.toLowerCase().includes(search.value.toLowerCase()));
        for(const source of ['Favoritos',...new Set(items.map(x=>x.source))]){
          const subset=items.filter(x=>source==='Favoritos'?fav.includes(x.id):x.source===source);
          if(!subset.length)continue;
          node(list,'h4',source);const area=grid(list);
          for(const x of subset){
            const group=node(area,'div','','pair');
            button(group,x.name,()=>run('open',x.id));
            const star=button(group,fav.includes(x.id)?'★':'☆',()=>{
              fav=fav.includes(x.id)?fav.filter(id=>id!==x.id):[...fav,x.id];save('fav4',fav);drawGames();
            });
            star.setAttribute('aria-label','Favorito · '+x.name);
          }
        }
        if(!items.length)node(list,'p','Sin coincidencias.');
      }
      search.oninput=drawGames;drawGames();windows.replaceChildren();
      data.windows.forEach(x=>button(windows,x.name,()=>run('switch',x.id)));
    }
    button(row,'Actualizar',reload);reload().catch(e=>toast(e.message));
    node(card,'p','Para añadir títulos de Xbox o emuladores, coloca sus accesos directos en la carpeta de accesos de Luma en la PC.');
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
  function tools(){
    if(!can(8)&&!can(16)&&!can(32)&&!can(64))locked('Utilidades del equipo');
    if(can(64)){
      const card=section('Touchpad','Autoriza cinco minutos en la PC. Un toque hace clic.');
      const pad=node(card,'div','Desliza para mover el cursor','pad');
      const box=grid(card);
      button(box,'Activar',async()=>{await run('arm','on');toast('Ratón habilitado durante cinco minutos');});
      button(box,'Detener',()=>run('arm','off'));
      button(box,'Clic izquierdo',()=>run('mouse','left'));button(box,'Clic derecho',()=>run('mouse','right'));
      let x,y,dx=0,dy=0,moving=false,moved=false,active=false;
      async function move(){
        if(moving||(!dx&&!dy))return;
        moving=true;const val=[dx,dy].map(v=>Math.max(-400,Math.min(400,Math.round(v)))).join(',');dx=dy=0;
        try{await api('mouse',val);}catch{active=false;toast('Activa el ratón y cierra el diálogo de Luma.');}
        finally{moving=false;if(active||dx||dy)setTimeout(move,55);}
      }
      pad.onpointerdown=e=>{pad.setPointerCapture(e.pointerId);x=e.clientX;y=e.clientY;active=true;moved=false;};
      pad.onpointermove=e=>{if(!active)return;dx+=(e.clientX-x)*1.6;dy+=(e.clientY-y)*1.6;x=e.clientX;y=e.clientY;moved=true;move();};
      pad.onpointerup=()=>{if(active&&!moved)run('mouse','left').catch(e=>toast(e.message));active=false;};
      pad.onpointercancel=()=>active=false;
      const text=node(card,'input');text.placeholder='Texto para la ventana activa';text.maxLength=300;
      button(card,'Pegar con confirmación',async()=>{await run('type',text.value);text.value='';});
    }
    if(can(8)){
      const files=section('Archivos y capturas','Hasta 16 MiB por archivo. Elige el destino en Windows. Los archivos recibidos en PC se guardan como .bin.');
      const input=node(files,'input');input.type='file';
      button(files,'Enviar a la PC',async()=>{
        const f=input.files[0];if(!f||!f.size||f.size>16777216)throw Error('Selecciona un archivo de hasta 16 MiB.');
        toast('Elige dónde guardarlo en la PC');await api('upload',f.name,f);input.value='';toast('Archivo guardado');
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
      const box=grid(power);
      for(const [key,label] of Object.entries({sleep:'Suspender',restart:'Reiniciar',off:'Apagar'}))
        button(box,label,()=>{if(confirm(label+' la PC ahora?'))return run('energy',key);});
      const minutes=select(power,{15:'15 minutos',30:'30 minutos',60:'1 hora',120:'2 horas'},'Apagar en');
      button(power,'Programar apagado',async()=>{await run('energy',minutes.value);toast('Apagado programado');});
      button(power,'Cancelar apagado',async()=>{await run('energy','cancel');toast('Temporizador cancelado');});
    }
    const info=section('Este dispositivo','Permisos asignados desde Luma en Windows.');
    const all=['Estadísticas','Juegos','Audio avanzado','Transferencias','Pantalla','Energía','Control remoto','Automatizaciones'];
    node(info,'p',[online.rgb?'Luces':'',online.media?'Multimedia':'',...all.filter((x,i)=>can(1<<i))].filter(Boolean).join(' · '));
    button(info,'Borrar personalización local',()=>{if(!confirm('¿Borrar favoritos y botones de este navegador?'))return;
      Object.keys(localStorage).filter(k=>k.startsWith('deck4.')||k.startsWith('labels4.')||k==='custom4'||k==='fav4').forEach(k=>localStorage.removeItem(k));toast('Personalización restablecida');});
  }
  setInterval(()=>{if([1,2,3,4].includes(page))poll();},2500);
  return {update(s){
    online=s;
    if(access!==s.access){access=s.access||0;go(page);}
  }};
})();
