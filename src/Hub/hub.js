'use strict';
const $ = id => document.getElementById(id);
function readQr120(){
  const code=location.hash.slice(1);
  if(code)history.replaceState(null,'',location.pathname+location.search);
  return code;
}
let ticket=readQr120();
const modes = ['Fijo','Pantalla','Solo en juegos'];
const effects = ['Sin efecto','Arcoíris','Respiración','Onda','Fuego','Audio'];
const colors = ['6755ff','237bff','00dcff','22efaa','aff34e','ffb243','ff593e','ff489e','cc79ff','ffffff'];
let state, poll, editing = false, sends = Promise.resolve(), serial = 0, commandSession=0;
async function post(path, value='') {
  const ctrl = new AbortController();
  const timeout = setTimeout(()=>ctrl.abort(), 6500);
  try {
    const res=await fetch('/'+path, {method:'POST', credentials:'same-origin', cache:'no-store',
      redirect:'error', signal:ctrl.signal, headers:{'X-Luma':'3','X-Value':String(value)}});
    if(!res.ok) throw new Error(String(res.status));
    return await res.json();
  } finally { clearTimeout(timeout); }
}
let attempts152=0,lastSeen152=0;
function offline152(error,fromQr=false){
  notice('PC sin conexión',fromQr?'No se pudo verificar el QR en '+location.host+'. Revisa la red local y vuelve a escanear.':
    'Buscando '+location.host+'. Comprueba tu Wi-Fi y que Luma esté abierto. Si ves una alerta de certificado, detente.');
  const net=$('net152');
  if(net){
    net.hidden=false;attempts152++;
    $('host152').textContent=location.host;
    $('retry152').textContent='Intento '+attempts152+' · Nuevo intento en 5 s'+(lastSeen152?' · Última conexión '+new Date(lastSeen152).toLocaleTimeString([], {hour:'2-digit',minute:'2-digit'}):'');
    $('reason152').textContent=navigator.onLine===false?'El teléfono indica que está sin conexión. Conéctalo a la misma red que la PC.':
      error?.message==='429'?'La PC recibió demasiadas solicitudes. Espera unos segundos.':
      error?.name==='AbortError'?'La PC tardó en responder. Si cambió de red, escanea un nuevo QR desde Luma.':
      'Sin respuesta de Luma. Revisa que la PC esté encendida y que su dirección coincida. Si cambió, escanea un nuevo QR. No aceptes advertencias de certificado.';
  }
  poll=setTimeout(refresh,5000);
}
function notice(title, hint, pin='') {
  commandSession++;editing=false;state=null;Suite.pause();
  // Keep the offline Wake-on-LAN instructions open across retry attempts.
  if(!$('controls').hidden||pairing||pin)document.querySelectorAll('dialog.sheet').forEach(d=>d.close());
  document.querySelector('.device511').hidden=true;Pad62.close();
  $('controls').hidden=true; $('gate').hidden=false;
  $('status').className=''; $('status').textContent=pin?'Vinculando':'Sin conexión';
  $('title').textContent=title; $('hint').textContent=hint;
  if($('net152'))$('net152').hidden=true;
  $('pin').textContent=pin; $('scan').hidden=!!pin; $('retry').hidden=!!pin;
}
function unpaired(){
  attempts152=lastSeen152=0;
  serial++;clearTimeout(poll);Suite.reset();
  notice('Conecta tu PC','Abre Conectar móvil en Luma y escanea el QR para vincular este dispositivo.');
}
function show(s) {
  if(s.pending) {
    notice('Confirma en la PC','Comprueba que el código coincide en Luma y pulsa Autorizar.',s.pending);return;
  }
  state=s;waiting120=false;
  attempts152=0;lastSeen152=Date.now();
  if($('net152')){$('net152').hidden=true;$('net152').open=false;}
  $('pin').textContent='';$('controls').inert=false;
  $('status').className='online'; $('status').textContent='En línea';
  $('gate').hidden=true; $('controls').hidden=false;Suite.update(s);
  $('rgb').hidden=$('paint').hidden=!s.rgb;
  $('controls').classList.toggle('both',s.rgb && s.media);
  $('controls').classList.toggle('off',!s.on); $('media').hidden=!s.media;
  $('power').setAttribute('aria-pressed',s.on);
  [...$('levelPresets').children].forEach(b=>b.setAttribute('aria-pressed',parseInt(b.textContent,10)===s.brightness));
  $('tag').textContent=s.leds+' LED  ·  '+(s.on?'ACTIVOS':'APAGADOS');
  $('scene').textContent=!s.on?'Luces apagadas':s.signal&&s.signal!=='off'?({heat:'Temperatura',mic:'Micrófono',download:'Descarga',battery:'Mando',events:'Juego',music:'Música'})[s.signal]:s.activeEffect?effects[s.activeEffect]:s.game?'Juego activo':s.mode===0?'Color fijo':s.mode===2?'Solo en juegos':'Pantalla';
  [...$('modes').children].forEach((el,i)=>el.setAttribute('aria-pressed',(!s.signal||s.signal==='off') && s.mode===i && (i!==0||s.effect===0)));
  const hex='#'+s.color.toString(16).padStart(6,'0');
  $('hex').textContent=hex.toUpperCase();if(document.activeElement!==$('color'))$('color').value=hex;
  document.documentElement.style.setProperty('--scene',hex);
  [...$('palette').children].forEach((el,i)=>el.setAttribute('aria-pressed',parseInt(colors[i],16)===s.color));
  if(!editing){$('brightness').value=s.brightness;$('level').textContent=s.brightness+' %';}
  if(document.activeElement!==$('effect'))$('effect').value=s.mode===0?s.effect:0; $('stats').textContent='Luma 15.4  ·  '+s.backend;
}
async function refresh() {
  if(LinkHub.active()||pairing||document.hidden)return;
  clearTimeout(poll); const version=++serial;
  try {
    const next=await post('state');
    if(version!==serial)return;
    show(next);poll=setTimeout(refresh,next.pending?1100:2800);
  } catch(e) {
    if(version!==serial)return;
    if(e.message==='401'){
      const wasPending=waiting120;waiting120=false;unpaired();
      if(wasPending)notice('Vinculación interrumpida','El código caducó, se rechazó o el navegador bloqueó la sesión. Genera otro QR y ábrelo en Safari o Chrome.');
    }
    else offline152(e);
  }
}
function send(path,value) {
  if(document.hidden||!state||$('controls').inert)return;
  const session=commandSession,scope=state?.deckScope;
  serial++;clearTimeout(poll);
  sends=sends.then(async()=>{
    if(session!==commandSession||!state||scope!==state.deckScope)return;
    try {
      await post(path,value);
      if(session!==commandSession||scope!==state?.deckScope)return;
      if(path==='logout')return unpaired();
      $('message').textContent='';
    }catch(e){
      if(session!==commandSession||scope!==state?.deckScope)return;
      if(e.message==='401')return unpaired();
      $('message').textContent=e.message==='403'?'Este teléfono no tiene ese permiso.':'No se confirmó el cambio.';
    }
    setTimeout(refresh,180);
  });
}
function btn(parent,label,action){
  const b=document.createElement('button');b.setAttribute('aria-label',label);b.title=label;b.onclick=action;
  $(parent).appendChild(b);return b;
}
modes.forEach((name,i)=>btn('modes',name,()=>send('mode',i)).textContent=name);
effects.forEach((name,i)=>$('effect').add(new Option(name,i)));
const names=['Violeta','Azul','Cian','Menta','Lima','Ámbar','Coral','Rosa','Lila','Blanco'];
colors.forEach((c,i)=>btn('palette',names[i],()=>send('color',parseInt(c,16))).style.setProperty('--swatch','#'+c));
$('effect').onchange=e=>send('effect',e.target.value);
$('color').onchange=e=>send('color',parseInt(e.target.value.slice(1),16));
$('brightness').oninput=e=>{editing=true;$('level').textContent=e.target.value+' %';};
$('brightness').onchange=e=>{editing=false;send('brightness',e.target.value);};
$('brightness').onblur=()=>editing=false;
$('power').onclick=()=>send('power',state.on?0:1);
const media=[
  ['prev','Anterior','M6 5v14M18 5L8 12l10 7Z'],
  ['play','Reproducir o pausar','M4 5v14l10-7ZM17 5v14M21 5v14'],
  ['next','Siguiente','M18 5v14M6 5l10 7-10 7Z'],
  ['down','Bajar volumen','M3 9h4l5-4v14l-5-4H3ZM16 12h6'],
  ['mute','Silenciar o activar sonido','M3 9h4l5-4v14l-5-4H3ZM16 9l6 6m0-6l-6 6'],
  ['up','Subir volumen','M3 9h4l5-4v14l-5-4H3ZM16 12h6m-3-3v6']
];
media.forEach(([id,label,d],i)=>{
  const b=btn(i<3?'transport':'volume',label,()=>send('media',id));b.id=id;b.title=label;
  const ns='http://www.w3.org/2000/svg',svg=document.createElementNS(ns,'svg'),p=document.createElementNS(ns,'path');
  svg.setAttribute('viewBox','0 0 24 24');p.setAttribute('d',d);svg.appendChild(p);b.appendChild(svg);
  const caption=document.createElement('span');caption.textContent=['Anterior','Play / pausa','Siguiente','Bajar','Silencio','Subir'][i];b.appendChild(caption);
});
$('logout').onclick=()=>{if(confirm('¿Desvincular este teléfono?'))send('logout','');};
$('retry').onclick=refresh;
let pairing=false,waiting120=false;
function sync120(){
  if(document.hidden||pairing)return;
  if(ticket){
    const code=ticket;ticket='';
    if(!/^[A-Za-z0-9_-]{43}$/.test(code)){
      if(!state)notice('QR incompleto','Genera un QR en la PC y léelo desde Conectar con QR.');
      return;
    }
    LinkHub.stop();connectTicket(code);
  }else refresh();
}
window.addEventListener('hashchange',()=>{ticket=readQr120();if(ticket)sync120();});
document.addEventListener('visibilitychange',()=>{
  if(document.hidden){clearTimeout(poll);serial++;commandSession++;$('controls').inert=true;Suite.pause();LinkHub.background();}
  else sync120();
});
async function connectTicket(code){
  if(pairing)return;pairing=true;clearTimeout(poll);serial++;
  notice('Conectando…','Comprobando la conexión con Luma.');$('scan').hidden=$('retry').hidden=true;
  try{
    let current;
    try{current=await post('state');}catch(e){if(e.message!=='401')throw e;}
    if(!current||current.pending){
      Suite.reset();current=await post('pair',code);waiting120=true;
    }else{
      // The phone already has a valid session. Acknowledge this QR without replacing that session.
      post('linked',code).catch(()=>{});
    }
    if(document.hidden)return;
    show(current);
    poll=setTimeout(refresh,current.pending?1100:2800);
  }catch(e){
    if(e.message==='429')notice('Demasiados intentos','Espera cinco segundos y vuelve a escanear el QR de tu PC.');
    else if(e.message==='403')notice('QR vencido o ya usado','Pulsa Generar otro QR en Luma y vuelve a escanear.');
    else offline152(e,true);
  }finally{pairing=false;if(ticket)sync120();}
}
if('serviceWorker' in navigator){
  const hadController=!!navigator.serviceWorker.controller;
  navigator.serviceWorker.addEventListener('controllerchange',()=>{
    if(!hadController||location.pathname==='/actualizar')return;
    if(LinkHub.active()||pairing||$('pin').textContent||Suite.busy()||document.querySelector('dialog[open]')||
       document.querySelector('textarea:not(:placeholder-shown)')||document.activeElement?.matches('input,textarea,select')){
      $('message').textContent='Actualización lista. Abre Luma de nuevo cuando termines.';
      return;
    }
    location.reload();
  });
  navigator.serviceWorker.register('/sw.js',{updateViaCache:'none'}).then(reg=>{
    if(!reg?.update)return;
    const check=()=>reg.update().catch(()=>{});
    document.addEventListener('visibilitychange',()=>{if(!document.hidden)check();});
    window.addEventListener('online',check);
    if(location.pathname==='/actualizar')check();
  }).catch(()=>{});
}
sync120();
