'use strict';
const $ = id => document.getElementById(id);
const ticket = location.hash.slice(1);
if (ticket) history.replaceState(null, '', '/');
const modes = ['Fijo','Pantalla','Solo en juegos'];
const effects = ['Sin efecto','Arcoíris','Respiración','Onda','Fuego','Audio'];
const colors = ['6755ff','237bff','00dcff','22efaa','aff34e','ffb243','ff593e','ff489e','cc79ff','ffffff'];
let state, poll, editing = false, sends = Promise.resolve(), serial = 0;
async function post(path, value='') {
  const ctrl = new AbortController();
  const timeout = setTimeout(()=>ctrl.abort(), 6500);
  try {
    const res=await fetch('/'+path, {method:'POST', credentials:'same-origin', cache:'no-store',
      signal:ctrl.signal, headers:{'X-Luma':'3','X-Value':String(value)}});
    if(!res.ok) throw new Error(String(res.status));
    return await res.json();
  } finally { clearTimeout(timeout); }
}
function notice(title, hint, pin='') {
  $('controls').hidden=true; $('gate').hidden=false;
  $('status').className=''; $('status').textContent=pin?'Vinculando':'Sin conexión';
  $('title').textContent=title; $('hint').textContent=hint;
  $('pin').textContent=pin; $('retry').hidden=!!pin;
}
function show(s) {
  if(s.pending) {
    notice('Confirma en la PC','Comprueba que el código coincide en Luma y pulsa Autorizar.',s.pending);return;
  }
  state=s;
  Suite.update(s);
  $('status').className='online'; $('status').textContent='En línea';
  $('gate').hidden=true; $('controls').hidden=false;
  $('rgb').hidden=$('paint').hidden=!s.rgb;
  $('controls').classList.toggle('both',s.rgb && s.media);
  $('controls').classList.toggle('off',!s.on); $('media').hidden=!s.media;
  $('power').setAttribute('aria-pressed',s.on);
  $('tag').textContent=s.leds+' LED  ·  '+(s.on?'ACTIVOS':'APAGADOS');
  $('scene').textContent=!s.on?'Luces apagadas':s.signal&&s.signal!=='off'?({heat:'Temperatura',mic:'Micrófono',download:'Descarga',battery:'Mando',events:'Juego',music:'Música'})[s.signal]:s.activeEffect?effects[s.activeEffect]:s.game?'Juego activo':s.mode===0?'Color fijo':s.mode===2?'Solo en juegos':'Pantalla';
  [...$('modes').children].forEach((el,i)=>el.setAttribute('aria-pressed',(!s.signal||s.signal==='off') && s.mode===i && (i!==0||s.effect===0)));
  const hex='#'+s.color.toString(16).padStart(6,'0');
  $('hex').textContent=hex.toUpperCase();if(document.activeElement!==$('color'))$('color').value=hex;
  document.documentElement.style.setProperty('--scene',hex);
  [...$('palette').children].forEach((el,i)=>el.setAttribute('aria-pressed',parseInt(colors[i],16)===s.color));
  if(!editing){$('brightness').value=s.brightness;$('level').textContent=s.brightness+' %';}
  if(document.activeElement!==$('effect'))$('effect').value=s.mode===0?s.effect:0; $('stats').textContent='Luma 4.0  ·  '+s.backend;
}
async function refresh() {
  clearTimeout(poll); const version=++serial;
  try {
    const next=await post('state');
    if(version!==serial)return;
    show(next);poll=setTimeout(refresh,next.pending?1100:2800);
  } catch(e) {
    if(version!==serial)return;
    if(e.message==='401') notice('Vincula tu teléfono','Abre Conectar móvil en Luma y escanea un QR nuevo.');
    else {notice('PC sin conexión','Comprueba que Luma esté activo y que ambos equipos usen la misma red.');poll=setTimeout(refresh,5000);}
  }
}
function send(path,value) {
  serial++;clearTimeout(poll);
  sends=sends.then(async()=>{
    try {await post(path,value);$('message').textContent='';}
    catch(e){$('message').textContent=e.message==='403'?'Este teléfono no tiene ese permiso.':'No se confirmó el cambio.';}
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
document.addEventListener('visibilitychange',()=>{if(document.hidden){clearTimeout(poll);serial++;}else refresh();});
async function start(){
  if(ticket && /^[A-Za-z0-9_-]{43}$/.test(ticket)){
    try {show(await post('pair',ticket));}
    catch(e){notice('QR no disponible','Genera otro QR en la computadora. Cada código es temporal y solo sirve una vez.');return;}
  }
  refresh();
  if('serviceWorker' in navigator)navigator.serviceWorker.register('/sw.js').catch(()=>{});
}
start();
