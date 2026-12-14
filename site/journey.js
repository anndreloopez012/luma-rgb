'use strict';
(() => {
  const html = document.documentElement;
  const studio = $('#estudio'), frame = $('.studio-pin'), bench = $('.bench');
  const system = [
    ['Tu equipo, ', 'tu luz.', 'Sincroniza el gabinete con el juego o elige un color para cada zona compatible. También puedes seguir el ritmo de la música.', 'Ver iluminación', 14, '#74f7dc','#6277ff', 'Desliza para cambiar el color'],
    ['Tu mezcla, ', 'a tu gusto.', 'Envía el juego al televisor y el chat a los auriculares. Duplica la mezcla en varias salidas, ajusta el retardo y guarda un perfil.', 'Ver audio', 10, '#ffbc94','#eb648f','Prueba los niveles sin reproducir sonido'],
    ['Juega ', 'a tu manera.', 'Ajusta sensibilidad, zonas muertas, vibración y giroscopio por juego. La compatibilidad depende del mando y de los controladores instalados.', 'Ver mandos', 3, '#b8afff','#815ae7','Cambia los símbolos del mando de ejemplo'],
    ['Un toque, ', 'una acción.', 'Asigna atajos al teclado y al mouse. Crea macros para tareas frecuentes y configura las luces de los dispositivos compatibles.', 'Ver periféricos', 15, '#89e1ff','#4382ec','Prueba el botón lateral del mouse de ejemplo']
  ];
  const scenes = $$('.worktop .sim');
  let motion = !reduced.matches, stage = -1, fromScroll = -1, frameSize = 0, road = 0, queued = false;
  let override = false;
  const limit = n => Math.min(1,Math.max(0,n));
  const nudge = (el,keyframes,ms=500) => {
    if (!motion || !el.animate) return;
    el.getAnimations().forEach(a=>a.cancel());
    el.animate(keyframes,{duration:ms,easing:'cubic-bezier(.17,.74,.26,1)'});
  };
  // Todos los ejemplos usan datos de la página. No hay acceso al equipo ni al sonido.
  const range = $('#hue');
  const changeHue = () => {
    const hue = range.value;
    studio.style.setProperty('--tone','hsl('+hue+' 93% 72%)');
    $('output[for="hue"]').textContent = hue + '°';
  };
  range.oninput = changeHue;
  function selectPanel(request,manual=false) {
    const n = (request+system.length) % system.length;
    if (stage === n) return;
    const [pre, accent, desc, label, topic, tone, shade, hint] = system[n];
    const hadFocus = stage >= 0 && scenes[stage].contains(document.activeElement);
    if(manual && road){
      fromScroll=n;
      const to = studio.getBoundingClientRect().top - offset + road*(n+.5)/4;
      scrollBy({top:to,behavior:'instant'});
    }
    stage = n;
    studio.dataset.panel = String(n);
    $('#lab-title').replaceChildren(pre,text('em',accent));
    $('#lab-copy').textContent = desc;
    $('#studio-guide').replaceChildren(label+' ',text('span','↗'));
    $('#studio-guide').dataset.guide = topic;
    $('#try-hint').textContent = hint;
    $('#lab-count').textContent = '0'+(n+1)+' / 04';
    studio.style.setProperty('--shade',shade);
    if (n === 0) changeHue(); else studio.style.setProperty('--tone',tone);
    $$('.segments b').forEach((bar,i) => bar.classList.toggle('current',i === n));
    scenes.forEach((s,i) => s.hidden = i !== n);
    if (hadFocus) $('#forward').focus({preventScroll:true});
    if (manual || motion) {
      nudge($('.studio-copy'),[{opacity:.3,transform:'translateY(10px)'},{opacity:1,transform:'none'}],420);
      nudge(scenes[n].firstElementChild,[{opacity:.12,transform:'translateY(18px) scale(.93)'},{opacity:1,transform:'none'}],610);
    }
  }
  $('#forward').onclick = () => selectPanel(stage+1,true);
  $('#rewind').onclick = () => selectPanel(stage-1,true);
  $('.lab-links').addEventListener('keydown',e=>{
    if (!['ArrowLeft','ArrowRight'].includes(e.key)) return;
    e.preventDefault();
    selectPanel(stage+(e.key==='ArrowLeft'?-1:1),true);
  });
  const symbols = [['Xbox','Y','B','A','X'],['PlayStation','△','○','×','□'],['Nintendo','X','A','B','Y']];
  let model=0;
  $('#switch-pad').onclick=()=>{
    const [name,...buttons]=symbols[++model % symbols.length];
    $('#switch-pad b').textContent=name;
    $('#switch-pad').setAttribute('aria-label','Distribución '+name+'. Cambiar de mando');
    $$('#legend text').forEach((el,i)=>el.textContent=buttons[i]);
    nudge($('.gamepad'),[{transform:'rotate(-3deg) scale(.95)'},{transform:'none'}]);
  };
  for(let i=0;i<32;i++){
    const b=document.createElement('b');
    b.style.setProperty('--delay',(-.25*i)+'s');
    $('.equalizer').append(b);
  }
  function mix() {
    const levels = $$('.channel input').map(r=>{
      $('output[for="'+r.id+'"]').textContent=r.value+' %';
      return Number(r.value);
    });
    $$('.equalizer b').forEach((bar,i)=>{
      const peak=levels[i%2]*(.31+.65*Math.pow(Math.cos(i*.34),2));
      bar.style.setProperty('--peak',peak+'%');
    });
  }
  $$('.channel input').forEach(r=>r.oninput=mix);
  mix();
  let headset=true;
  $('#route').onclick = () => {
    headset=!headset;
    $('#route').replaceChildren(headset?'Chat en auriculares':'Chat en TV',text('span','⇄'));
  };
  const keys = ['1234567890-=','QWERTYUIOP[]','ASDFGHJKLÑ↵↵','⇧ZXCVBNM,./↑','⌃◆⌥ • ⌥←↓→'];
  for(const [row,str] of keys.entries()){
    for(const [i,char] of Array.from(str).entries()){
      const k=text('b',char==='•'?'':char);
      if(char==='•') k.style.gridColumn='span 3';
      if(row===0 && i===3) k.className='lit';
      k.style.setProperty('--offset',-(3.5-(i+row/3)*.17)+'s');
      $('.key-grid').append(k);
    }
  }
  $('.desk-kit').onclick=()=>$('#remap').click();
  const actions=['Silenciar micrófono','Abrir el Deck','Cambiar de aplicación','Pausar la música'];
  let shortcut=0;
  $('#remap').onclick=()=>{
    $('.key-readout span').textContent=actions[++shortcut % actions.length];
    nudge($('.demo-mouse'),[{filter:'brightness(1.95)'},{filter:'none'}]);
  };
  // La galería también funciona con deslizamiento nativo y con el teclado.
  const rail=$('#reel');
  function railEnds(){
    $('#back-shelf').disabled = rail.scrollLeft < 1;
    $('#next-shelf').disabled = rail.scrollLeft+rail.clientWidth >= rail.scrollWidth-2;
  }
  function moveRail(by){
    const [a,b]=rail.children;
    rail.scrollBy({left:by*(b.offsetLeft-a.offsetLeft),behavior:motion?'smooth':'instant'});
  }
  $('#back-shelf').onclick=()=>moveRail(-1);
  $('#next-shelf').onclick=()=>moveRail(1);
  rail.addEventListener('scroll',railEnds,{passive:true});
  rail.addEventListener('keydown',e=>{
    if(e.target===rail && ['ArrowLeft','ArrowRight'].includes(e.key)){
      e.preventDefault();moveRail(e.key==='ArrowRight'?1:-1);
    }
  });
  for(let i=1;i<49;i++){
    const star=document.createElement('b');
    star.style.cssText='--size:'+(1+i%3*.55)+'px;--left:'+(i*76.3%100)+'%;--top:'+(i*i*11.27%93)+'%;--delay:-'+i*.74+'s';
    $('.sky').append(star);
  }

  const links=$$('#links a'), sections=$$('main > section'), chapters=$$('.chapter');
  const header=$('header'), cinema=$('.vista'), reading=$('#reading'), tower=$('.tower');
  const aliases={perfiles:'recorrido',biblioteca:'guia'};
  let active='', offset=76, oldWidth=0;
  function render(){
    queued=false;
    if(document.hidden) return;
    const vh=innerHeight;
    const stops=sections.map(el=>[el,el.getBoundingClientRect()]);
    const chosen=stops.filter(([,r])=>r.top<vh*.42).pop();
    const id = chosen?.[0].id || '';
    if(active!==id){
      active=id;
      for(const link of links){
        if(link.hash==='#'+(aliases[id]||id))link.setAttribute('aria-current','location');
        else link.removeAttribute('aria-current');
      }
    }
    const rects=chapters.map(el=>el.getBoundingClientRect());
    const scene=stops.find(([el])=>el===cinema)[1];
    const bounds=stops.find(([el])=>el===studio)[1];
    reading.style.transform='scaleX('+limit(scrollY/Math.max(1,html.scrollHeight-vh))+')';
    if(!motion) return;
    if(scene.bottom>=0 && scene.top<vh) {
      const p=limit((vh-scene.top)/(vh+scene.height));
      const q=p*p*(3-2*p);
      cinema.style.setProperty('--far',1+q*.06);
      cinema.style.setProperty('--middle',1+q*.16);
      cinema.style.setProperty('--near',1+q*.29);
    }
    if(bounds.bottom>=0 && bounds.top<vh){
      const p=road ? limit((offset-bounds.top)/road) : 0;
      const ix=Math.min(3,Math.floor(p*4));
      if(road && ix!==fromScroll && !document.querySelector('dialog[open]')){
        fromScroll=ix;
        selectPanel(ix);
      }
      const turn=limit((vh-bounds.top)/(vh+(road?road*.25:bounds.height)));
      tower.style.setProperty('--tilt',(-16-turn*22)+'deg');
    }
    rects.forEach((r,i)=>{
      if(r.bottom<0 || r.top>vh) return;
      const p=limit((vh-r.top)/(vh+r.height))-.5;
      chapters[i].style.setProperty('--drift',(-p*55)+'px');
      chapters[i].style.setProperty('--swivel',(p*37)+'deg');
      chapters[i].style.setProperty('--travel',(p*75)+'px');
    });
  }
  const request = () => {if(!queued){queued=true;requestAnimationFrame(render)}};
  const fit = () => {
    railEnds();
    offset=header.offsetHeight;
    oldWidth=innerWidth;
    frameSize=innerHeight-offset;
    const pin=motion && ((innerWidth>=961 && frameSize>=595) ||
      (innerWidth<=660 && frameSize>=Math.max(725,innerWidth*1.1+309)));
    studio.style.setProperty('--frame',frameSize+'px');
    studio.classList.toggle('pinned',pin);
    road=pin?Math.round(frameSize*2.25):0;
    studio.style.setProperty('--road',road+'px');
    if(pin && bench.getBoundingClientRect().height>frameSize-15){
      studio.classList.remove('pinned');
      road=0;
    }
    if (!road) fromScroll=-1;
    request();
  };
  function changeMotion(on) {
    const visible = sections.find(el=>el.getBoundingClientRect().bottom>innerHeight*.42);
    const before=visible?.getBoundingClientRect().top;
    const wasInside=visible===studio && before<offset;
    motion=on;
    html.dataset.motion=motion?'on':'off';
    $('#motion').setAttribute('aria-pressed',String(motion));
    $('#motion').title=motion?'Pausar animaciones':'Activar animaciones';
    $('#motion path').setAttribute('d',motion?'M5 3h3v14H5zm7 0h3v14h-3z':'M5 2l12 8-12 8Z');
    window.dispatchEvent(new CustomEvent('luma:motion',{detail:motion}));
    if(!motion) {
      for(const a of document.getAnimations()) a.cancel();
      for(const el of chapters) for(const prop of ['drift','swivel','travel'])el.style.removeProperty('--'+prop);
      for(const prop of ['far','middle','near'])cinema.style.removeProperty('--'+prop);
      tower.style.removeProperty('--tilt');
    }
    fit();
    if(visible && before!=null && scrollY>0) {
      const goal=wasInside ? offset-road*(stage+.5)/4 : before;
      scrollBy({top:visible.getBoundingClientRect().top-goal,behavior:'instant'});
    }
  }
  selectPanel(0);
  changeMotion(motion);
  $('#motion').onclick=()=>{override=true;changeMotion(!motion)};
  reduced.addEventListener('change',e=>{if(e.matches || !override)changeMotion(!e.matches)});
  addEventListener('scroll',request,{passive:true});
  addEventListener('resize',()=>{if(oldWidth===innerWidth && matchMedia('(pointer:coarse)').matches)request();else fit()});
  addEventListener('pageshow',fit);
  document.addEventListener('visibilitychange',request);
  if('IntersectionObserver' in window){
    const io=new IntersectionObserver(entries=>{
      for(const entry of entries){
        const el=entry.target;
        el.classList.toggle('offstage',!entry.isIntersecting);
        if(!entry.isIntersecting || el.dataset.seen)continue;
        el.dataset.seen='1';
        if(!motion || el.matches('.hero,.vista,#estudio'))continue;
        [...el.children].forEach((node,i)=>{
          if(node.matches('.script,.visual,.hub-tour > div,.shelf-heading,.credits > div')){
            node.animate([{opacity:0,transform:'translateY(18px)'},{opacity:1,transform:'none'}],
              {duration:630,delay:i*65,fill:'backwards',easing:'cubic-bezier(.21,.72,.2,1)'});
          }
        });
      }
    },{rootMargin:'10px'});
    $$('.hero,.vista,.chapter,.hub-tour,.credits,.shelf,#estudio').forEach(el=>io.observe(el));
  }
})();
