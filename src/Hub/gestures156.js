'use strict';
// Gestures only route through existing section buttons. Deck, remote input
// and device editors keep their own pointer streams and unsaved state.
(()=>{
  const nav=document.getElementById('nav'),controls=document.getElementById('controls');
  if(!nav||!controls||!navigator.maxTouchPoints)return;
  const interactive='button,a,input,select,textarea,label,summary,[contenteditable],[draggable=true],[tabindex],[role=button],[role=slider],[role=tab],[role=switch],audio,video,canvas';
  const handles='dialog:is(.feed71,.inventory511,.console100,.health71,.metric71,.mixer100)>.dialog55,dialog.pickDialog52>.row:first-child';
  const still=()=>document.documentElement.classList.contains('still129');
  const allowed=()=>!controls.hidden&&!controls.inert&&!document.hidden&&
    (window.visualViewport?.scale??1)<=1.01;
  const busy=()=>Suite.busy()||document.activeElement?.matches('input,textarea,select,[contenteditable]')||
    [...controls.querySelectorAll('textarea,input[type=file]')].some(n=>n.value);
  let track=null;
  const vertical=()=>getComputedStyle(nav).flexDirection==='column';
  // Keep native scrolling if accessibility text sizing overflows the rail.
  function measure(){
    const fits=nav.clientHeight>0&&nav.clientWidth>0&&
      nav.scrollHeight<=nav.clientHeight+1&&nav.scrollWidth<=nav.clientWidth+1;
    nav.classList.toggle('scrub156',fits);
  }
  if(window.ResizeObserver)new ResizeObserver(measure).observe(nav);
  measure();
  function free(target){
    if(!target.closest('main')||target.closest(interactive))return false;
    if(target.closest('main>header'))return true;
    if(!['0','1','3','4'].includes(document.body.dataset.page))return false;
    for(let el=target;el&&el!==controls;el=el.parentElement){
      const style=getComputedStyle(el);
      if(el.onclick||style.touchAction==='none'||/auto|scroll/.test(style.overflowX))return false;
    }
    return true;
  }
  function aim(item){
    if(track.aim===item)return;
    track.aim?.classList.remove('aim156');
    track.aim=item;
    item?.classList.add('aim156');
  }
  function settle(sheet,close){
    const origin=sheet.style.translate;
    sheet.style.removeProperty('translate');
    const finish=()=>{if(close&&sheet.open)sheet.close();};
    if(!sheet.open||!origin||still()||!sheet.animate){finish();return;}
    sheet.animate([{translate:origin,opacity:1},{translate:close?'0 100%':'0 0',opacity:close?0:1}],
      {duration:close?160:190,easing:'cubic-bezier(.2,.74,.24,1)'}).finished.then(finish,finish);
  }
  function cancel(){
    if(!track)return;
    aim(null);
    if(track.sheet)settle(track.sheet,false);
    track=null;
  }
  function begin(event){
    cancel();
    if(event.touches.length!==1||!allowed()||event.defaultPrevented)return;
    const target=event.target,point=event.touches[0];
    if(!(target instanceof Element))return;
    const page=document.body.dataset.page;
    const base={page,x:point.clientX,y:point.clientY,id:point.identifier};
    const sheet=target.closest('dialog[open]');
    if(sheet){
      // Only read-only sheets and native pickers, never editors, authorizations
      // or confirmations. Dragging inside the list still scrolls normally.
      if(!target.closest(interactive)&&target.closest(handles)&&sheet.scrollTop<=0)
        track={...base,sheet};
      return;
    }
    const onNav=nav.contains(target);
    if(onNav){
      if(!nav.classList.contains('scrub156'))return;
    }else if(point.clientX<22||innerWidth-point.clientX<22||!free(target))return;
    if(document.querySelector('dialog[open]')||busy())return;
    const tabs=[...nav.querySelectorAll('button[data-page]')].filter(n=>!n.hidden&&n.getClientRects().length);
    const index=tabs.findIndex(n=>n.matches('[aria-current=page],.child115'));
    if(index<0)return;
    track={...base,tabs,index,onNav,rail:onNav&&vertical()};
  }
  function move(event){
    if(!track)return;
    const p=event.touches[0];
    if(event.touches.length!==1||p.identifier!==track.id||track.page!==document.body.dataset.page||
       !allowed()||event.defaultPrevented)return cancel();
    const dx=p.clientX-track.x,dy=p.clientY-track.y;
    const t=track;
    if(!t.drag&&Math.hypot(dx,dy)<10)return;
    if(t.sheet){
      if(!t.sheet.open||t.sheet.scrollTop>0||dy<0||dy<Math.abs(dx)*1.5)return cancel();
      t.drag=true;
      if(!still())t.sheet.style.translate='0 '+Math.round(dy*.78)+'px';
      return;
    }
    if(t.onNav){
      const along=t.rail?dy:dx,across=t.rail?dx:dy;
      if(!t.drag&&Math.abs(along)<Math.abs(across))return cancel();
      t.drag=true;
      const item=document.elementFromPoint(p.clientX,p.clientY)?.closest('button');
      aim(t.tabs.includes(item)&&!item.disabled?item:null);
    }else{
      if(Math.abs(dx)<Math.abs(dy)*1.75)return cancel();
      t.drag=true;
      // Preview only. No fetch or action is triggered until release.
      const item=t.tabs[t.index-Math.sign(dx)];
      aim(Math.abs(dx)>26&&item&&!item.disabled?item:null);
    }
  }
  function finish(event){
    const t=track;
    if(!t?.drag||event.touches.length||!allowed()||t.page!==document.body.dataset.page)return cancel();
    const p=event.changedTouches[0];
    if(!p||p.identifier!==t.id||event.defaultPrevented)return cancel();
    const dx=p.clientX-t.x,dy=p.clientY-t.y;
    if(event.cancelable)event.preventDefault(); // do not also tap the origin
    if(t.sheet){
      track=null;
      settle(t.sheet,dy>=Math.max(42,Math.min(88,.22*t.sheet.offsetHeight))&&dy>Math.abs(dx)*1.5);
      return;
    }
    const item=t.aim;
    cancel();
    if(!item||item.dataset.page===t.page||item.disabled||!nav.contains(item)||
       busy()||document.querySelector('dialog[open]'))return;
    if(t.onNav){
      if(!item.contains(document.elementFromPoint(p.clientX,p.clientY)))return;
    }else if(Math.abs(dx)<Math.min(96,Math.max(innerWidth*.14,46))||
        Math.abs(dx)<Math.abs(dy)*1.75||item!==t.tabs[t.index-Math.sign(dx)])return;
    item.click();
    if(still()||document.body.dataset.page!==item.dataset.page)return;
    const nodes=item.dataset.page==='0'?controls.querySelectorAll(':scope > :is(#rgb,#paint,#lightActions,#media):not([hidden])'):[document.getElementById('suite')];
    const offset=t.tabs.indexOf(item)>t.index?22:-22;
    const start=t.rail?'0 '+offset+'px':offset+'px 0';
    for(const node of nodes)node.animate?.([{translate:start},{translate:'0 0'}],
      {duration:230,easing:'cubic-bezier(.16,.78,.24,1)'});
  }
  // Observe, never cancel touchmove. Only a completed gesture consumes touchend.
  document.addEventListener('touchstart',begin,{passive:true});
  document.addEventListener('touchmove',move,{passive:true});
  document.addEventListener('touchend',finish,{passive:false});
  document.addEventListener('touchcancel',cancel,{passive:true});
  document.addEventListener('scroll',cancel,{capture:true,passive:true});
  document.addEventListener('visibilitychange',cancel);
  window.addEventListener('resize',()=>{cancel();measure();});
  window.addEventListener('pagehide',cancel);
})();
