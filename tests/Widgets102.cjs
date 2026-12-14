'use strict';
// Fully intercepted local origin. Never contact a user's Luma instance.
const assert=require('node:assert/strict'),fs=require('node:fs'),path=require('node:path');
const {chromium}=require(process.env.LUMA_TEST_PLAYWRIGHT||'playwright-core');
const dir=path.resolve(__dirname,'../src/Hub'),origin='https://luma.test',output=process.env.LUMA_TEST_OUTPUT;
if(output)fs.mkdirSync(output,{recursive:true});
async function review(browser,width,height,reduced){
  const context=await browser.newContext({viewport:{width,height},hasTouch:true,isMobile:true,
    serviceWorkers:'block',reducedMotion:reduced?'reduce':'no-preference'});
  try{
    const page=await context.newPage(),errors=[];
    page.on('pageerror',e=>errors.push(e.message));page.setDefaultTimeout(6500);
    const ids=['frameMs','stability','ramFree','vramFree','networkTotal','micStatus','soundStatus','sleepLeft','cpuPower','padsConnected','padMode'];
    const names=['Cuadro medio','1 % low / FPS','RAM libre','VRAM libre','Subida + bajada','Micrófono','Audio','Apagado en','Potencia CPU','Mandos','Modo mando'];
    const keys=ids.map((metric,i)=>({metric,id:i===5?'mic':i===6?'silent':'monitor',tone:i%6,title:names[i]}));
    const state={access:255,deckScope:'widget_fixture',on:true,rgb:true,media:true,color:0x228855,brightness:65,leds:14,
      mode:2,game:true,revision:1,backend:'Prueba',consoleName:'Playnite',mic60:1,sound60:0};
    const panel={name:'home',rows:4,cols:3,keys,pageNames:['Widgets']};
    const layout={revision:1,favorites:[],panels:[panel]};
    const stats={fps:100,low:75,ram:8,ramMax:32,vram:1,vramMax:12,down:16,up:5,timer:3671,cpuPower:48,
      padsConnected:2,padMode:'mixed',title:'Demo'};
    await page.route('**/*',async route=>{
      const req=route.request(),url=new URL(req.url()),name=url.pathname.slice(1)||'index.html';
      if(url.origin!==origin)return route.abort();
      if(req.method()==='GET'){
        if(!/^[a-zA-Z0-9.-]+$/.test(name)||!fs.existsSync(path.join(dir,name)))return route.abort();
        return route.fulfill({path:path.join(dir,name)});
      }
      const data={state,layout,events:{events:[]},stats:{...stats,sampleUtc:Date.now()},library:{apps:[]}};
      return route.fulfill({json:data[name]||{}});
    });
    const save=async name=>{
      if(output)await page.screenshot({path:path.join(output,'widgets102-'+name+'-'+width+'x'+height+'.png')});
    };
    const values=()=>page.locator('#deckBody .padKey[data-metric]>.value57').allTextContents();
    const waitMetric=(key,text)=>page.waitForFunction(([key,text])=>document.querySelector('#deckBody [data-metric="'+key+'"]>.value57')?.textContent===text,[key,text]);
    const press=name=>page.getByRole('button',{name,exact:true}).last().click();
    await page.goto(origin+'/?tab=2');
    await waitMetric('frameMs','10 ms');
    assert.deepEqual(await values(),['10 ms','75 %','24 GB','11 GB','21 Mbps','Silenciado','Activo','01:01:11','48 W','2','Mixto']);
    if(output){await page.waitForTimeout(420);await save('live');}
    const overflows=await page.locator('#deckBody .padKey[data-metric]').evaluateAll(tiles=>tiles.filter(t=>
      [...t.querySelectorAll(':scope>.value57,:scope>span')].some(el=>{
        const a=t.getBoundingClientRect(),b=el.getBoundingClientRect();
        return b.left<a.left-.5||b.top<a.top-.5||b.right>a.right+.5||b.bottom>a.bottom+.5||el.scrollWidth>el.clientWidth+1;
      })).map(t=>t.dataset.metric));
    assert.deepEqual(overflows,[],width+'x'+height+' clipping '+overflows);
    stats.fps=0;stats.padsConnected=-1;stats.padMode='unknown';stats.timer=0;delete stats.up;
    await waitMetric('frameMs','Sin señal');
    const missing=await values();
    for(const i of [1,4,9,10])assert.equal(missing[i],'Sin señal');
    assert.equal(missing[7],'Inactivo');
    if(reduced)assert.equal(await page.locator('#deckBody .value57').evaluateAll(v=>v.reduce((sum,n)=>sum+n.getAnimations().length,0)),0);
    state.access=4;await page.evaluate(value=>Suite.update(value),state);
    await waitMetric('ramFree','Sin acceso');assert.equal((await values())[5],'Silenciado');
    state.access=1;await page.evaluate(value=>Suite.update(value),state);
    await waitMetric('micStatus','Sin acceso');assert.equal((await values())[6],'Sin acceso');
    state.access=255;await page.evaluate(value=>Suite.update(value),state);
    await waitMetric('micStatus','Silenciado');
    await press('Editar');
    await page.locator('.design52 .padKey[data-slot="0"]').click();
    await press('Ver widgets');
    const catalog=page.locator('dialog.catalog57[open]'),cards=catalog.locator('.catalogGrid57 .padKey');
    const all=[];
    for(const title of ['Rendimiento','Partida','Sensores','Red','Iluminación','Equipo']){
      await catalog.getByRole('button',{name:title,exact:true}).click();
      const group=await cards.evaluateAll(nodes=>nodes.map(n=>n.dataset.metric));all.push(...group);
      assert.equal(await cards.locator('.dial57').count(),group.length);
    }
    await save('picker');
    assert.ok(new Set(all).size>=32&&new Set(all).size===all.length);
    for(const id of ids)assert.ok(all.includes(id));
    await catalog.locator('[data-metric="micStatus"]').click();
    assert.equal(await page.locator('select[aria-label="Icono o widget"]').last().inputValue(),'micStatus');
    assert.deepEqual(errors,[]);
    console.log('PASS widgets',width,height,all.length,'live catalog, readings, permissions, no data, resize');
  }finally{await context.close();}
}
(async()=>{
  const executablePath=process.env.LUMA_TEST_EDGE||path.join(process.env['ProgramFiles(x86)'],'Microsoft/Edge/Application/msedge.exe');
  const browser=await chromium.launch({headless:true,executablePath,args:['--no-first-run','--disable-gpu']});
  try{for(const [w,h,reduced] of [[390,844,true],[320,568,true],[844,390,false],[1040,768,false]])await review(browser,w,h,reduced);}
  finally{await browser.close();}
})().catch(e=>{console.error(e);process.exitCode=1;});
