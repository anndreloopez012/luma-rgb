'use strict';
const LinkHub=(()=>{
  const get=id=>document.getElementById(id);
  let stream,run=0,open=false,loading,installPrompt,reading=false,requesting=false;
  const canvas=document.createElement('canvas'),ctx=canvas.getContext('2d',{willReadFrequently:true});
  function decoder(){
    if(window.jsQR)return Promise.resolve();
    if(!loading)loading=new Promise((resolve,reject)=>{
      const script=document.createElement('script');script.src='/jsQR.js';script.onload=()=>{
        if(window.jsQR)resolve();else{loading=null;reject(Error('QR'));}
      };
      script.onerror=()=>{loading=null;reject(Error('QR'));};document.head.append(script);
    });
    return loading;
  }
  function stop(){
    get('gate').classList.remove('scanning120');
    ++run;open=false;reading=false;requesting=false;
    if(stream)stream.getTracks().forEach(t=>t.stop());
    stream=null;get('camera').srcObject=null;get('scanner').hidden=get('alternatives').hidden=true;
    canvas.width=canvas.height=1;
  }
  function privateIp(ip){
    if(typeof ip!=='string'||!/^(?:\d{1,3}\.){3}\d{1,3}$/.test(ip))return false;
    const parts=ip.split('.').map(Number);
    if(parts.some(n=>n>255)||parts.join('.')!==ip)return false;
    const [a,b]=parts;
    return a===10||a===172&&b>=16&&b<=31||a===192&&b===168;
  }
  function newTarget(raw){
    // Do not follow an arbitrary URL or transfer any current-session token.
    const m=typeof raw==='string'&&/^https:\/\/([0-9.]+):8787\/#([A-Za-z0-9_-]{43})$/.exec(raw);
    return m&&privateIp(m[1])&&m[1]!==location.hostname?{ip:m[1],ticket:m[2]}:null;
  }
  function parse(raw){
    try{
      const u=new URL(raw);
      return u.origin===location.origin&&u.protocol==='https:'&&u.pathname==='/'&&!u.search&&!u.username&&!u.password&&
        /^#[a-zA-Z0-9_-]{43}$/.test(u.hash)?u.hash.slice(1):null;
    }catch{return null;}
  }
  async function accept(raw){
    if(reading||!open)return;
    raw=typeof raw==='string'?raw.trim():'';
    const code=parse(raw);
    if(!code){
      const target=newTarget(raw);
      if(!target){get('hint').textContent='Usa el QR de Conectar móvil con una dirección local segura.';return;}
      stop();open=true;Suite.confirmHost71(target.ip,target.ticket);return;
    }
    reading=true;stop();await connectTicket(code);
  }
  async function decode(source,w,h,current){
    if(!w||!h||current!==run)return false;
    if(!ctx)throw Error('canvas');
    await decoder();if(current!==run)return false;
    const scale=Math.min(1,1280/Math.max(w,h));
    canvas.width=Math.round(w*scale);canvas.height=Math.round(h*scale);
    ctx.drawImage(source,0,0,canvas.width,canvas.height);
    const data=ctx.getImageData(0,0,canvas.width,canvas.height);
    const qr=window.jsQR(data.data,data.width,data.height,{inversionAttempts:'dontInvert'});
    if(qr&&current===run){await accept(qr.data);return true;}
    return false;
  }
  async function scan(){
    stop();open=true;const current=run;
    clearTimeout(poll);serial++;
    get('title').textContent='Escanea el QR';
    get('hint').textContent='En la PC abre Luma → Conectar móvil. Centra el código en el recuadro.';
    get('gate').classList.add('scanning120');
    get('alternatives').hidden=false;get('retry').hidden=get('scan').hidden=true;
    try{
      requesting=true;
      const capture=await navigator.mediaDevices.getUserMedia({video:{facingMode:{ideal:'environment'},width:{ideal:1280}},audio:false});
      if(run!==current){capture.getTracks().forEach(t=>t.stop());return;}
      requesting=false;
      stream=capture;const video=get('camera');video.srcObject=stream;get('scanner').hidden=false;
      await video.play();
      const began=Date.now();let hint=false;
      async function frame(){
        if(run!==current)return;
        try{if(video.readyState>=2){
            const found=await decode(video,video.videoWidth,video.videoHeight,current);
            if(!found&&!hint&&Date.now()-began>4500&&current===run){
              hint=true;get('hint').textContent='Aún no leo el QR. Acércate, evita reflejos o elige una foto donde se vea el código completo.';
            }
          }}
        catch{get('hint').textContent='No se pudo leer la imagen. Puedes usar una foto del QR.';}
        if(run===current)setTimeout(frame,180);
      }
      frame();
    }catch{
      if(run===current){
        requesting=false;
        if(stream)stream.getTracks().forEach(t=>t.stop());
        stream=null;get('camera').srcObject=null;get('scanner').hidden=true;
        get('hint').textContent='Permite la cámara en los ajustes del navegador o elige una foto del QR.';
      }
    }
  }
  get('scan').onclick=scan;
  get('closeScan').onclick=()=>{stop();refresh();};
  // A phone can hide the browser while the OS image picker is foregrounded.
  // Release the camera but retain the pending photo scan during that transition.
  get('picture').onclick=()=>{
    if(!open||(!stream&&!requesting))return;
    stop();open=true;get('gate').classList.add('scanning120');get('alternatives').hidden=false;
  };
  get('picture').onchange=async e=>{
    const file=e.target.files[0];e.target.value='';if(!file||!open)return;
    const image=new Image(),url=URL.createObjectURL(file),current=run;
    try{
      image.src=url;await image.decode();const found=await decode(image,image.naturalWidth,image.naturalHeight,current);
      if(!found&&current===run)get('hint').textContent='No encontramos un QR válido para esta dirección. Prueba otra foto.';
    }catch{get('hint').textContent='Prueba con otra foto o con la cámara.';}
    finally{URL.revokeObjectURL(url);}
  };
  window.addEventListener('pagehide',stop);
  window.addEventListener('online',()=>{if(!open)refresh();});
  window.addEventListener('pageshow',e=>{if(e.persisted)refresh();});
  window.addEventListener('beforeinstallprompt',e=>{e.preventDefault();installPrompt=e;});
  window.addEventListener('appinstalled',()=>installPrompt=null);
  async function install(){
    if(matchMedia('(display-mode: standalone)').matches||navigator.standalone)return 'Luma ya está en modo aplicación.';
    if(installPrompt){const p=installPrompt;installPrompt=null;await p.prompt();await p.userChoice;return '';}
    return /iPhone|iPad|iPod/.test(navigator.userAgent)?'En Safari toca Compartir y Añadir a pantalla de inicio.':'En el menú del navegador elige Instalar aplicación o Añadir a pantalla de inicio.';
  }
  return {stop,install,parse,privateIp,newTarget,active:()=>open,background(){if(stream||requesting)stop();}};
})();
