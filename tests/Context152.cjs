// Mocked HTTPS only, no pairing, real shortcuts, sound, contacts or hardware.
'use strict';
const assert=require('node:assert/strict'),fs=require('node:fs'),path=require('node:path');
const {chromium}=require(process.env.LUMA_TEST_PLAYWRIGHT||'playwright-core');
const dir=path.resolve(__dirname,'../src/Hub'),origin='https://luma.test',report=process.env.LUMA_TEST_OUTPUT;
if(report)fs.mkdirSync(report,{recursive:true});
async function test(browser,width,height){
  const ctx=await browser.newContext({viewport:{width,height},hasTouch:true,isMobile:width<760,serviceWorkers:'block',reducedMotion:'reduce'});
  try{
    const page=await ctx.newPage(),errors=[],calls=[];
    page.setDefaultTimeout(5000);
    page.on('pageerror',e=>errors.push(e.message));
    const id='1A5BC7112200EEA4',prior='pn'+'c'.repeat(32);
    const game={id,session127:prior,source:'Steam',platform:'PC',name:'El faro del Norte',installed:true};
    const names=['steam','discord'];
    const apps=[game,{...game,id:'other',source:'Epic',session127:'pn'+'4'.repeat(32)},
      {id:'missing',source:'GOG',name:'Sin instalar',installed:false,review127:false},
      ...names.map(id=>({id,name:id,source:'Aplicaciones',installed:true}))];
    const state={access:79,on:true,rgb:true,media:true,color:0x228855,brightness:65,leds:14,mode:2,game:false,
      deckScope:'fixture_user_152',revision:2,backend:'Prueba',consoleName:'Biblioteca'};
    let layout={revision:2,favorites:[prior,'absent',id],panels:[{name:'home',rows:2,cols:2,keys:[
      {id:'app'+prior,hold:'app'+prior,steps:['wait250','app'+prior],title:'Juego',tone:1},
      {id:'xbox',title:'Xbox',tone:0},{id:'steam',title:'Steam',tone:1},
      {id:'play',title:'Pausa',tone:2}
    ]}]};
    let playing127='',network=true,writes=0;
    await ctx.addInitScript(()=>{
      window.pulses=[];
      Object.defineProperty(navigator,'vibrate',{value:n=>window.pulses.push(n)});
    });
    await page.route('**/*',async route=>{
      const req=route.request(),url=new URL(req.url()),name=url.pathname.slice(1)||'index.html';
      if(url.origin!==origin){errors.push('red externa');return route.abort();}
      if(req.method()==='GET'){
        if(!/^[a-zA-Z0-9.-]+$/.test(name)||!fs.existsSync(path.join(dir,name)))return route.abort();
        return route.fulfill({path:path.join(dir,name)});
      }
      const v=decodeURIComponent(req.headers()['x-value']||'');
      calls.push(name);
      if(!network)return route.fulfill({status:503,json:{}});
      if(name==='layout'&&req.postData()){
        layout=req.postDataJSON();layout.revision=++state.revision;writes++;
      }
      const data={state,layout,stats:{sampleUtc:Date.now(),title:'',time:'00:11:57'},
        library:{apps,playing127,aliases152:{[prior]:id},windows:[]},
        events:{events:[],...(v==='games'?{named152:names,playing127,game152:apps.find(x=>x.session127===playing127)||null,transfers:[]}:{})}};
      return route.fulfill({json:data[name]||{}});
    });
    const see=css=>page.locator(css).first().waitFor();
    const shot=async tag=>{
      if(report)await page.screenshot({path:path.join(report,'deck152-'+tag+'-'+width+'.png')});
      const delta=await page.evaluate(()=>Math.max(...[document.documentElement,...document.querySelectorAll('dialog[open]')].map(x=>x.scrollWidth-x.clientWidth)));
      assert.ok(delta<=2,tag+' desborde de '+delta+'px');
    };
    const advance=()=>page.evaluate(()=>{const n=Date.now();Date.now=()=>n+8000;return refresh();});
    await page.goto(origin+'/?tab=3');
    await see('.launch42[data-game="'+id+'"]');
    assert.equal(await page.locator('.library55 .primary:visible').count(),0);
    assert.equal(await page.locator('.library [aria-pressed=true][aria-label="Favorito · El faro del Norte"]').count()>0,true);
    await page.locator('.launch42[data-game="missing"]').click();
    await see('dialog.console100:has-text("requiere confirmación")');
    assert.equal(await page.locator('dialog .review127:visible').count(),0);
    await page.locator('dialog.console100 .dialog55 button').click();
    assert.equal(writes,0);
    await page.locator('#nav [data-page="2"]').click();
    await see('.padKey.restricted:has-text("Xbox")');
    assert.equal(await page.locator('.padKey.restricted:has-text("Steam")').count(),0);
    await page.locator('.chooseDeck100').click();
    await see('.template152');await shot('templates');
    assert.equal(await page.locator('.template152').count(),3);
    await page.getByRole('switch',{name:'Vibración al pulsar'}).click();
    assert.deepEqual(await page.evaluate(()=>window.pulses),[12]);
    await page.getByRole('button',{name:'Crear panel · Partida'}).click();
    await see('.saveBar60');assert.equal(writes,0);
    await page.locator('.saveBar60 .primary').click();
    await see('.chooseDeck100');assert.equal(writes,1);
    assert.equal(layout.panels.length,2);
    assert.deepEqual(layout.favorites,[id,'absent']);
    const k=layout.panels[0].keys[0];
    assert.deepEqual([k.id,k.hold,k.steps[1]],Array(3).fill('app'+id));
    await page.locator('.chooseDeck100').click();
    await page.locator('.autoPanel152').click();
    await see('.link152 .primary');
    await page.locator('.link152 [aria-label="Juego de Luma"]').selectOption(id,{force:true});
    await page.locator('.link152 [aria-label="Panel al jugar"]').selectOption('Partida',{force:true});
    await shot('binding');
    await page.locator('.link152 .primary').click();
    assert.equal(writes,1);
    playing127=apps[1].session127;
    await advance();await see('.chooseDeck100:has-text("Mi Deck")');
    playing127=prior;
    await page.reload();await see('.chooseDeck100:has-text("Partida")');
    assert.equal(calls.filter(s=>['open','clip','media','mouse','find'].includes(s)).length,0);
    await shot('active');
    await page.locator('#nav [data-page="3"]').click();
    await page.locator('.active127 .buttons127 button:has-text("Deck")').click();
    await see('.chooseDeck100:has-text("Partida")');
    playing127='';
    await advance();await see('.chooseDeck100:has-text("Mi Deck")');
    await page.locator('.padKey:has-text("Pausa")').click();
    assert.deepEqual(await page.evaluate(()=>window.pulses),[12]);
    network=false;await advance();await see('#net152');
    await page.locator('#net152 summary').click();
    await shot('offline');assert.equal(await page.locator('#host152').textContent(),'luma.test');
    network=true;await page.locator('#retry').click();await see('.chooseDeck100');
    state.access=1;await advance();await page.locator('.chooseDeck100').click();
    assert.equal(await page.locator('.autoPanel152').count(),0);
    assert.deepEqual(errors,[]);
    console.log('PASS Hub 15.6',width,height,'alias, favoritos, permisos, plantillas, vínculo por juego, vibración y reconexión');
  }finally{await ctx.close();}
}
(async()=>{
  const browser=await chromium.launch({channel:'msedge',headless:true});
  try{for(const [w,h] of [[390,844],[320,568],[844,390],[1040,768]])await test(browser,w,h);}
  finally{await browser.close();}
})().catch(e=>{console.error(e);process.exitCode=1;});
