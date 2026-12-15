// Local Edge fixture. No remote site, app, pairing session, controller, user files or camera.
'use strict';
const assert=require('node:assert/strict'),fs=require('node:fs'),path=require('node:path');
const {chromium}=require(process.env.LUMA_TEST_PLAYWRIGHT||'playwright-core');
const dir=path.resolve(__dirname,'../src/Hub'),origin='https://luma.test',report=process.env.LUMA_TEST_OUTPUT;
if(report)fs.mkdirSync(report,{recursive:true});
async function test(browser,width,height){
  const ctx=await browser.newContext({viewport:{width,height},hasTouch:width<760,isMobile:width<760,serviceWorkers:'block',reducedMotion:'reduce'});
  try{
    const page=await ctx.newPage(),errors=[],calls=[];
    page.setDefaultTimeout(4900);
    page.on('pageerror',e=>errors.push(e.message));
    const state={access:255,inventory66:1,lighting66:1,deckScope:'fixture_user_x',on:true,rgb:true,media:true,color:0x228855,brightness:65,leds:14,mode:2,game:true,revision:1,backend:'Prueba',consoleName:'Playnite'};
    const layout={revision:1,favorites:[],panels:[{name:'home',rows:2,cols:2,keys:[
      {id:'play',title:'Música',tone:0},{id:'toggle',title:'Luces',tone:1,metric:'brightness'},
      {id:'monitor',title:'GPU',tone:4,metric:'gpu'},{id:'monitor',title:'CPU',tone:2,metric:'cpu'}
    ]}]};
    const events=[{id:1,kind:'install',title:'Antes de entrar',utc:'2026-05-11T15:05:00Z'}];
    const stream={host:'Winpollo',active:true,installed:true,service:'WinpolloService',help:'Usa Moonlight en esta red.'};
    events.push({id:10,kind:'friend',title:'Ari · En el juego de pelea <img>',utc:'2026-12-09T15:05:00Z'},{id:11,kind:'achievement',title:'Primer fragmento',utc:'2026-12-08T15:05:00Z'});
    const checks=[{id:'a',name:'Iluminación',detail:'Motor principal y memoria disponibles.',state:'ok'},
      {id:'b',name:'Salida del mando',detail:'Revisa la entrada virtual en Mando.',state:'attention'},
      {id:'c',name:'Biblioteca',detail:'Playnite está listo.',state:'ok'},
      {id:'d',name:'Estadísticas',detail:'Abre un juego para ver los FPS.',state:'idle'}];
    const pad={identity:'follow',canFollow:true,provider:'none',output:'xbox',activeOutput:'switch',outputStatus:'fallback',mode:'xbox',connected:true,family:'ps',profiles:[],device:'Mando de prueba',players:[{slot:1,family:'ps',activeOutput:'switch',outputStatus:'fallback'},{slot:2,family:'switch',activeOutput:'switch',outputStatus:'ready'}]};
    const apps=[{id:'arc',name:'El arco de Orión',source:'Steam',platform:'PC',installed:true,seconds:18307,plays:13,last:'2026-12-05T12:00:00Z',unlocked:12,total:32,cover:true},
      {id:'c',name:'La ciudad tras la lluvia',source:'Epic',platform:'PC',installed:false,favorite:true,cover:true},
      {id:'f',name:'Sin gravedad',source:'GOG',installed:true,downloading:true,cover:true},
      {id:'x',name:'Horizonte',source:'Xbox',installed:true,cover:false}];
    apps[3].platform='Nintendo Switch';
    apps.push({id:'sw',source:'Nintendo Switch',platform:'Nintendo Switch',installed:true,name:'Viaje a un planeta lejano',cover:false});
    apps.push({id:'discord',name:'Discord',source:'Aplicaciones'},{id:'mock-emu',name:'Dolphin',source:'Aplicaciones'});
    apps[0].session127='pn123';apps[1].review127=true;apps[1].size=6442450944;
    apps[2].review127=true;apps[2].percent127=33;
    let sample=0,legacy=false,network=true,covers=[],playing127='';
    await page.route('**/*',async route=>{
      const req=route.request(),url=new URL(req.url()),name=url.pathname.slice(1)||'index.html';
      if(url.origin!==origin){errors.push('foreign origin request');return route.abort();}
      if(req.method()==='GET'){
        if(!/^[a-zA-Z0-9.-]+$/.test(name)||!fs.existsSync(path.join(dir,name)))return route.abort();
        return route.fulfill({path:path.join(dir,name)});
      }
      const v=decodeURIComponent(req.headers()['x-value']||'');calls.push([name,v]);
      if(!network||legacy&&['events','health'].includes(name))return route.fulfill({status:network?404:503,json:{}});
      const data={state,layout,events:{events,stream,...(v==='games'?{playing127,transfers:apps.filter(x=>x.downloading)}:{})},health:{version:'8.0',checks},pad62:pad,
        stats:{sampleUtc:Date.now(),title:'El arco de Orión',time:'00:24:17',gpu:62+sample++%8,cpu:24+sample%6,ram:16.3,ramMax:32,fps:120,frameMs:8.3,batteryPc:67,acPc:false,minutesPc:52,low:89,gpuTemp:65,pad:'1 mando'},
        wake:{ready:true,state:'Ethernet disponible',address:'192.168.1.8',mac:'02:01:02:03:04:05',broadcast:'192.168.1.255'},
        library:{apps:legacy?[{id:'arc',source:'Demo',name:'Juego de prueba'}]:apps,windows:[],playing127},
        cover:{image:covers[apps.findIndex(x=>x.id===v)]||''}};
      return route.fulfill({json:data[name]||{}});
    });
    const see=css=>page.locator(css).first().waitFor();
    const press=text=>page.getByRole('button',{name:text,exact:true}).last().click();
    const shot=async name=>{
      if(report)await page.screenshot({path:path.join(report,name+'-'+width+'.png')});
      const extra=await page.evaluate(()=>document.documentElement.scrollWidth-innerWidth);
      assert.ok(extra<=1,name+' overflow '+extra);
    };
    const refresh=()=>page.evaluate(()=>refresh());
    const count=name=>calls.filter(([r])=>name===r).length;
    await page.goto(origin+'/?tab=2');await see('.editDeck');await see('.wake51');
    covers=await page.evaluate(()=>['#824fce','#4544a3','#005374'].map((color,i)=>{
      const canvas=document.createElement('canvas');canvas.width=128;canvas.height=192;
      const c=canvas.getContext('2d'),g=c.createLinearGradient(0,0,50,195);
      g.addColorStop(0,color);g.addColorStop(.5,['#fc9c70','#b1cedd','#73c9c2'][i]);g.addColorStop(1,'#292440');
      c.fillStyle=g;c.fillRect(0,0,128,192);c.fillStyle='#fff6d9';c.beginPath();c.arc(64,77,29,0,Math.PI*2);c.fill();
      for(let j=0;j<3;j++){c.fillStyle=['#613b66','#2a2d50','#151528'][j];c.beginPath();c.moveTo(0,97+j*20);
        for(let x=0;x<=128;x++)c.lineTo(x,100+j*22+Math.sin(x/17+i+j*4)*16);
        c.lineTo(128,192);c.lineTo(0,192);c.fill();}
      return canvas.toDataURL('image/jpeg');
    }));
    assert.equal(await page.locator('.eventPopup71').isVisible(),false);
    await shot('deck');
    await page.locator('.wake51').click();await page.locator('.wakeData120 summary').click();await see('.nativeWake71');
    assert.equal(await page.locator('.nativeWake71').getAttribute('href'),'luma://wake?mac=02%3A01%3A02%3A03%3A04%3A05&broadcast=192.168.1.255');
    await press('Cerrar');
    await press('Juegos');await see('.art71 img');await see('.libStats71');
    assert.equal(await page.locator('.filters42 button').evaluateAll(items=>items.every(b=>b.scrollWidth<=b.clientWidth+1)),true);
    await page.waitForTimeout(350);await shot('biblioteca');
    for(const [id,brand,title] of [['arc','steam','Steam'],['c','epic','Epic Games'],['f','gog','GOG'],['x','xbox','Xbox'],['sw','nintendo','Nintendo Switch']]){
      const strip=page.locator('[data-brand='+brand+'] [data-game='+id+'] .ribbon120');
      assert.equal(await strip.getAttribute('title'),title);
      assert.ok(await strip.evaluate(b=>{
        const ribbon=b.getBoundingClientRect(),cover=b.parentElement.querySelector('i').getBoundingClientRect(),text=b.closest('button').querySelector('strong').getBoundingClientRect();
        return b.clientWidth>=b.scrollWidth-1&&b.clientHeight>=b.scrollHeight-1&&Math.abs(ribbon.width-cover.width)<1&&Math.abs(ribbon.left-cover.left)<1&&Math.abs(ribbon.bottom-cover.top)<1&&ribbon.right<text.left;
      }),'cover ribbon bounds '+brand);
    }
    assert.equal(await page.locator('.launch42[data-store=Aplicaciones] .ribbon120').count(),0);
    if(report)await page.locator('.library .keys').first().screenshot({path:path.join(report,'cintas-'+width+'.png')});
    await see('.resume127:has-text("El arco de Orión")');await see('.poster127 img');
    assert.equal(await page.locator('.poster127 img').evaluate(el=>el.clientHeight===el.parentElement.clientHeight&&el.getBoundingClientRect().top===el.parentElement.getBoundingClientRect().top),true);
    await press('Jugar en PC');
    await press('Ver instalación · La ciudad tras la lluvia');
    await see('.console100:has-text("6 GB")');assert.equal(count('review127'),0);
    await shot('review127');await press('Revisar en Playnite');await press('Cerrar');
    await press('Ver descarga · Sin gravedad');await see('.console100:has-text("33 %")');
    await press('Ver en Playnite');await press('Cerrar');
    assert.deepEqual(calls.filter(([r])=>r==='review127').map(([,v])=>v),['c','f']);
    assert.deepEqual(calls.filter(([r])=>r==='open').map(([,v])=>v),['arc']);
    playing127='pn123';apps[2].percent127=71;
    const advance127=()=>page.evaluate(()=>{const now=Date.now();Date.now=()=>now+8000;return refresh();});
    await advance127();await see('.resume127:has-text("EN PARTIDA")');await see('.transfers127:has-text("71 %")');
    await page.evaluate(()=>window.scrollTo(0,0));await shot('playing127');await press('Guardar clip');assert.equal(count('clip'),1);
    await page.locator('.launch42[data-game=arc]').click();assert.equal(count('open'),1);
    playing127='';apps[2].downloading=false;
    await advance127();await see('.resume127:has-text("CONTINUAR JUGANDO")');
    await page.locator('.transfers127').waitFor({state:'hidden'});
    await press('Cambiar de equipo');await see('dialog.host71');await press('Cerrar');
    await page.evaluate(()=>localStorage.setItem('luma.reading.129',JSON.stringify({size:'extra',still:true,contrast:true,art:false})));
    await page.reload();await see('.poster127 img');
    assert.equal(await page.locator('.resume127').evaluate(el=>el.style.getPropertyValue('--cover127')),'');
    await shot('juegos-lectura');
    await press('Logros');await see('.progress100:has-text("37 %")');
    await shot('logros');
    await press('Completos');await see('.pulses100:has-text("No hay juegos")');
    await press('Actividad');await see('.pulse100:has-text("Primer fragmento")');
    await press('Pendientes');await press('Ver en biblioteca · El arco de Orión');
    assert.equal(await page.locator('.launch42').count(),1);
    await page.locator('input[type=search]:visible').first().fill('');
    await press('Social');await see('.pulse100:has-text("pelea")');
    assert.equal(await page.locator('.pulse100 img').count(),0);
    await shot('social');await press('Abrir Discord');
    await page.locator('.console100 .actions100 button:has-text("Micrófono")').click();
    assert.equal(calls.some(([k,v])=>k==='discord'&&v==='mute'),true);
    await press('Cerrar');
    await press('Streaming');await see('.hero100:has-text("Servicio activo")');
    await shot('streaming');
    stream.active=false;await press('Comprobar servicio');await see('.hero100:has-text("Servicio detenido")');
    assert.equal(await page.locator('.stepsStream100').isVisible(),false);
    await press('Cerrar');
    await page.locator('.platform100 .pick52').click();await press('Nintendo Switch');
    assert.equal(await page.locator('.launch42').count(),2);
    await see('.launch42:has-text("Horizonte")');
    await page.locator('.platform100 .pick52').click();await press('Emuladores detectados');
    assert.equal(await page.locator('.launch42').count(),1);
    await see('.launch42:has-text("Dolphin")');
    await page.locator('.platform100 .pick52').click();await press('Todas las plataformas');
    await press('Recientes');await see('.launch42:has-text("12/32 logros")');
    await press('Monitor');await see('#metric-cpu');await see('.healthBtn71');
    await see('#metric-frameMs:has-text("8.3 ms")');await see('#padLine:has-text("67 %")');
    await shot('monitor');
    await press('Diagnóstico');await see('.healthRow71');
    assert.equal(await page.locator('.healthRow71').first().getAttribute('data-state'),'attention');
    await shot('diagnostico');await press('Reanalizar');await see('.ring71:has-text("2/4")');assert.equal(count('health'),2);
    await press('Cerrar');await page.locator('#metric-gpu').click();await see('.chart71 .trend57');
    await press('Cerrar');
    events.push({id:2,kind:'friend',title:'Una amistad se conectó',utc:'2026-12-13T00:00:00Z'});
    await page.evaluate(()=>{const now=Date.now();Date.now=()=>now+6000;});
    await refresh();await see('.eventPopup71');
    await page.locator('.eventPopup71').click();await see('.eventRow71');assert.equal(await page.locator('.eventRow71').count(),1);
    await press('Cerrar');
    await press('Mando');await see('.output63[data-state=fallback]');
    assert.match(await page.locator('.route63').innerText(),/PlayStation físico/);
    assert.match(await page.locator('.players64').innerText(),/Físico por seguridad/);
    pad.outputStatus='release';await see('.output63[data-state=release]');await shot('mando-espera');
    network=false;await refresh();await see('#gate');await press('Mis equipos');
    await page.getByLabel('Nombre del equipo').fill('Sala');
    await page.getByLabel('IP local del equipo').fill('192.168.1.5');await press('Guardar dirección');await see('.hostRow71');
    await shot('equipos');
    await page.locator('.hostRow71 button').first().click();await see('h2:has-text("Cambiar de equipo")');
    const scan=await page.evaluate(()=>{
      const t='a'.repeat(43);
      return ['https://192.168.1.8:8787/#'+t,'http://192.168.1.8:8787/#'+t,'https://example.org:8787/#'+t,
        'https://127.0.0.1:8787/#'+t,'https://10.1.1.1:8888/#'+t,'https://10.001.01.1:8787/#'+t,'https://10.0.0.1:8787/#'+t+'?'].map(x=>!!LinkHub.newTarget(x));
    });
    assert.deepEqual(scan,[true,false,false,false,false,false,false]);
    assert.deepEqual(errors,[]);
    if(width===390){
      const link='pn'+'b'.repeat(32);
      network=true;
      apps.push({id:'handheld',session127:link,name:'Origen estelar',source:'Moonlight',installed:true});
      const launched=count('open');
      await page.goto(origin+'/?tab=3#seguir-'+link);await see('.resume127:has-text("Origen estelar")');
      assert.equal(new URL(page.url()).hash,'');
      assert.equal(count('open'),launched);await press('Jugar por Moonlight');
      assert.deepEqual(calls.filter(([r])=>r==='open').at(-1),['open','handheld']);
      legacy=true;network=true;
      await page.goto(origin+'/?tab=3');await see('.launch42:has-text("Juego de prueba")');
      await press('Streaming');await see('.hero100:has-text("Actualiza Luma")');await press('Cerrar');
      await press('Monitor');await press('Diagnóstico');await see('.health71:has-text("Actualiza Luma")');
      await press('Cerrar');await press('Avisos');await see('.feed71:has-text("requieren una versión compatible")');
    }
    assert.deepEqual(errors,[]);
    console.log('PASS '+width+'x'+height+' · monitor, diagnóstico, portadas, avisos, mando, WoL y cambio de IP');
  }finally{await ctx.close();}
}
(async()=>{
  const executablePath=process.env.LUMA_TEST_EDGE||path.join(process.env['ProgramFiles(x86)'],'Microsoft/Edge/Application/msedge.exe');
  const browser=await chromium.launch({headless:true,executablePath,args:['--no-first-run','--disable-gpu']});
  try{for(const [w,h] of [[390,844],[320,680],[1040,768]])await test(browser,w,h);}
  finally{await browser.close();}
})().catch(e=>{console.error(e);process.exitCode=1;});
