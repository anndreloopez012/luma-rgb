// Edge regressions for reconnection, device changes and remote controls.
// No real Luma instance, controller, camera, credentials or network required.
'use strict';
const assert=require('node:assert/strict'),fs=require('node:fs'),path=require('node:path');
const {chromium}=require(process.env.LUMA_TEST_PLAYWRIGHT||'playwright-core');
const dir=path.resolve(__dirname,'../src/Hub'),origin='https://luma.test';
async function run(browser,width,height){
  const ctx=await browser.newContext({viewport:{width,height},hasTouch:true,isMobile:true,serviceWorkers:'block',reducedMotion:'reduce'});
  try{
    const page=await ctx.newPage(),errors=[],calls=[];
    const state={access:255,inventory66:1,lighting66:1,deckScope:'fixture_user_a',on:true,rgb:true,media:true,color:0x228855,brightness:65,leds:14,mode:2,game:false,revision:1,backend:'Prueba',consoleName:'Playnite'};
    const zone={id:0,category:0,name:'GPU de prueba',level:70,color:-1,regional:0,off:false,grouped:false};
    const pad={provider:'vigem',mode:'switch',connected:true,family:'switch',profiles:[],device:'Mando de prueba'};
    let layout={revision:1,favorites:[],panels:[{name:'home',rows:2,cols:2,keys:[
      {id:'play',title:'Música',tone:0},{id:'toggle',title:'Iluminación',tone:1},
      {id:'next',title:'Secuencia',tone:2,steps:['wait500','up']},{id:'monitor',title:'GPU',tone:2,metric:'gpu'}
    ]}]};
    const accessory=(id,name)=>({id,name,kind:12,labels:['Logo'],colors:[-1],color:-1,level:50,paired:true,manual:false});
    const extras=[accessory('a','Auriculares'),accessory('b','Alfombrilla')];
    let status=200,padStatus=200,sounds=[],sample=0,seconds=60;
    page.on('pageerror',e=>errors.push(e.message));
    page.on('dialog',d=>d.accept());
    page.setDefaultTimeout(4500);
    await page.route('**/*',async route=>{
      const req=route.request(),url=new URL(req.url()),name=url.pathname.slice(1)||'index.html';
      if(url.origin!==origin)return route.abort();
      if(req.method()==='GET'){
        if(!/^[a-zA-Z0-9.-]+$/.test(name)||!fs.existsSync(path.join(dir,name)))return route.abort();
        return route.fulfill({path:path.join(dir,name)});
      }
      const v=decodeURIComponent(req.headers()['x-value']||'');
      calls.push([name,v]);
      if(req.headers()['x-luma']!=='3')errors.push('Wrong Hub header');
      if(name==='sound52'&&v){
        const [action,id,n]=v.split(':'),row=sounds.find(x=>x.id===id);
        if(action==='level')row.level=Number(n);
        if(action==='mute')row.muted=n==='1';
        return route.fulfill({json:row});
      }
      if(['mix','volume'].includes(name))return route.fulfill({json:[{id:'master',name:'Windows',level:v?Number(v.split(':')[1]):55}]});
      if(name==='state')return route.fulfill({status,json:state});
      if(name==='pad62')return route.fulfill({status:padStatus,json:pad});
      if(name==='layout'&&req.postData()){
        layout=JSON.parse(req.postData());layout.revision=++state.revision;
      }
      if(name==="type")seconds=0;
      const data={layout,stats:{sampleUtc:++sample,gpu:22,title:''},wake:{ready:true,state:'Disponible',mac:'00:00:00:00:00:00'},
        library:{apps:[{id:'fixture',name:'Juego de prueba',source:'Demo'}],windows:[]},
        mouse:{seconds},lights52:{parts:[zone],extras,normal:state.color,scene:state.game,enabled:true},sound52:sounds};
      return route.fulfill({json:data[name]||{}});
    });
    const see=s=>page.locator(s).first().waitFor();
    const press=text=>page.getByRole('button',{name:text,exact:true}).last().click();
    const count=(route,value)=>calls.filter(([r,v])=>r===route&&(value===undefined||value===v)).length;
    const refresh=()=>page.evaluate(()=>refresh());
    const hidden=flag=>page.evaluate(value=>{
      Object.defineProperty(document,'hidden',{configurable:true,value});
      document.dispatchEvent(new Event('visibilitychange'));
    },flag);
    await page.goto(origin+'/?tab=2');
    await see('.editDeck');
    assert.equal(await page.locator('.padKey.restricted').count(),0);
    state.media=state.rgb=false;await refresh();
    assert.equal(await page.locator('.padKey.restricted').count(),3);
    await press('Música');assert.equal(count('media'),0);
    state.media=state.rgb=true;await refresh();
    assert.equal(await page.locator('.padKey.restricted').count(),0);
    await page.locator('.padKey:has-text("Secuencia")').click();
    status=503;await refresh();await see('#gate');
    await page.waitForTimeout(650);
    assert.equal(count('media','next'),1);assert.equal(count('media','up'),0);
    status=200;await refresh();await see('.editDeck');
    await press('Editar');
    await page.locator('select[aria-label=columnas]').evaluate(s=>{s.value='3';s.dispatchEvent(new Event('change'));});
    const draft='luma.deck6.'+state.deckScope+'.draft';
    assert.ok(await page.evaluate(k=>localStorage.getItem(k),draft));
    status=503;await refresh();status=200;await refresh();
    assert.equal(await page.locator('select[aria-label=columnas]').inputValue(),'3');
    await press('Guardar');await see('.editDeck');
    assert.equal(layout.panels[0].cols,3);
    assert.equal(await page.evaluate(k=>localStorage.getItem(k),draft),null);
    await press('Juegos');await see('.launch42');await press('Playnite');
    assert.equal(count('open','console'),1);
    await press('Favorito · Juego de prueba');
    await see('.library [aria-pressed=true]');assert.deepEqual(layout.favorites,['fixture']);
    await page.locator('.device511').click();await see('.tower52');
    await page.locator('.colors52 button').first().click();
    const color=await page.locator('.colors52 input').inputValue();
    state.access&=~4;await refresh();await page.waitForTimeout(130);
    assert.equal(await page.locator(".colors52 input").inputValue(),color);
    state.access|=4;await refresh();
    state.game=true;state.media=false;await refresh();
    await see('.controls52 button:disabled:has-text("Aplicar zona")');
    state.game=false;await refresh();
    await see('.controls52 button:enabled:has-text("Aplicar zona")');
    assert.equal(await page.locator('.colors52 input').inputValue(),color);
    await press('Otras luces');
    await see('.chooser52 .pick52:has-text("Auriculares")');
    extras.reverse();state.lighting66++;await refresh();
    await page.waitForFunction(()=>document.querySelector('.chooser52 select')?.value==='1');
    assert.equal(await page.locator('.chooser52 .pick52').textContent(),'Auriculares');
    await press('Audio');await see('.area52:has-text("Sin salidas")');
    sounds=[{id:'speaker',name:'Altavoz de prueba',primary:true,level:50,muted:false,mic:false,kind:'Altavoz',peak:73}];
    sounds.push({...sounds[0],primary:false});
    state.inventory66++;await refresh();await see('.sound52');
    assert.equal(await page.locator('.sound52').count(),1);
    await see('.meter100:has-text("73 %")');
    await press('Fijar nivel en 40 %');await see('.steps100 button[aria-pressed=true]:has-text("40 %")');
    if(process.env.LUMA_TEST_OUTPUT)await page.screenshot({path:path.join(process.env.LUMA_TEST_OUTPUT,'audio-'+width+'.png')});
    await press('Silenciar Altavoz de prueba');await see('.meter100:has-text("Silencio")');
    await press('Activar Altavoz de prueba');await see('.meter100:has-text("73 %")');
    await press('Mezclador');await see('.channel55');
    await page.locator('.mixer100 input').first().fill('42');await see('.mixer100 small:has-text("Windows · 42 %")');
    assert.equal(count('volume','master:42'),1);
    await press('Cerrar');
    assert.equal(count('sound52','level:speaker:40'),1);
    assert.equal(count('sound52','mute:speaker:1'),1);
    status=503;await refresh();
    const soundReads=count('sound52');
    await page.waitForTimeout(3620);
    assert.equal(count('sound52'),soundReads);
    status=200;await refresh();await see('.sound52');
    await press('Control');await see('.remote51 .surface51');await press('Teclado');
    await press('Shift');await press('Tab');
    await press('Mayús');await press('Espacio');
    await press('Navegar');
    await Promise.all([page.waitForRequest(r=>r.headers()['x-value']==='key-0-v36'),press('Inicio')]);
    await press('Texto');await page.locator('.compose51 textarea').fill('Prueba');await press('Enviar a PC');
    assert.equal(count('type'),1);
    await press('Teclado');await hidden(true);await hidden(false);
    assert.equal(count('arm'),0);assert.equal(count('mouse','status'),0);
    await see('.inline51');
    assert.deepEqual(calls.filter(([r,v])=>r==='mouse'&&v.startsWith('key-')).map(x=>x[1]),['key-1-v9','key-0-v32','key-0-v36']);
    await page.locator('.device511').click();await press('Mando');await see('.padArt62');
    await hidden(true);
    const reads=count('pad62');
    state.access&=~64;
    await hidden(false);await see('#suite h3:has-text("Control remoto")');
    assert.equal(count('pad62'),reads);
    state.access|=64;await refresh();await see('.padArt62');
    await press('Deck');await press('Editar');
    await page.locator('select[aria-label=columnas]').evaluate(s=>{s.value='4';s.dispatchEvent(new Event('change'));});
    state.deckScope='fixture_user_b';layout.panels[0].keys[0].title='Nueva cuenta';
    await refresh();await see('.padKey:has-text("Nueva cuenta")');
    assert.equal(await page.locator('.saveBar60').count(),0);
    assert.equal(await page.evaluate(k=>localStorage.getItem(k),draft),null);
    padStatus=401;await page.locator('.device511').click();await press('Mando');
    await see('#gate:has-text("Conecta tu PC")');
    assert.equal(await page.locator('.padArt62').count(),0);
    status=401;
    await page.evaluate(()=>{
      navigator.mediaDevices.getUserMedia=()=>new Promise(resolve=>{
        window.complete=()=>resolve({getTracks:()=>[{stop(){window.stopped=true;}}]});
      });
    });
    await press('Conectar con QR');await hidden(true);
    await page.evaluate(()=>window.complete());
    await page.waitForFunction(()=>window.stopped===true);
    await hidden(false);await see('#scan');
    const qr=await page.evaluate(()=>{
      const s='a'.repeat(43);
      return [location.origin+'/#'+s,'https://otro.test/#'+s,location.origin+'/?x#'+s,location.origin+'/#'+s.slice(1)].map(x=>!!LinkHub.parse(x));
    });
    assert.deepEqual(qr,[true,false,false,false]);
    assert.deepEqual(errors,[]);
    console.log('PASS',width+'x'+height,'sesión, permisos, Deck, favoritos, Playnite, audio, RGB, teclado, Mando y QR');
  }finally{await ctx.close();}
}
(async()=>{
  const executablePath=process.env.LUMA_TEST_EDGE||path.join(process.env['ProgramFiles(x86)'],'Microsoft/Edge/Application/msedge.exe');
  const browser=await chromium.launch({headless:true,executablePath,args:['--no-first-run','--disable-gpu']});
  try{for(const [w,h] of [[390,844],[320,680]])await run(browser,w,h);}
  finally{await browser.close();}
})().catch(e=>{console.error(e);process.exitCode=1;});
