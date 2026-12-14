'use strict';
// Edge with an intercepted fixture. No installed applications or private assets are needed.
const assert=require('node:assert/strict'),fs=require('node:fs'),path=require('node:path');
const {chromium}=require(process.env.LUMA_TEST_PLAYWRIGHT||'playwright-core');
const dir=path.resolve(__dirname,'../src/Hub'),origin='https://luma.test',out=process.env.LUMA_TEST_OUTPUT;
if(out)fs.mkdirSync(out,{recursive:true});
async function review(browser,width,height){
  const ctx=await browser.newContext({viewport:{width,height},hasTouch:true,isMobile:true,serviceWorkers:'block',reducedMotion:'reduce'});
  try{
    const page=await ctx.newPage(),errors=[],calls=[];
    page.on('pageerror',e=>errors.push(e.message));page.setDefaultTimeout(6000);
    const apps=['Steam','Discord','Xbox','Playnite','Spotify','Epic Games Launcher'].map((name,i)=>({
      name,id:['steam','discord','xbox','console','spotify','other5'][i],source:'Aplicaciones',installed:true,icon102:true,web102:i===4
    }));
    const keys=apps.map((a,i)=>({id:i===5?'appother5':a.id,title:a.name,tone:i}));
    keys.push({id:'appsteam',title:'Mi tecla',badge:'XX',tone:2});
    for(let i=0;i<836;i++)apps.push({name:'Juego '+i,id:'demo'+i,source:i%2?'Steam':'Epic',installed:i<24});
    const state={access:255,deckScope:'deck_fixture',on:true,rgb:true,media:true,color:0x228855,brightness:65,
      mode:2,revision:1,backend:'Prueba',consoleName:'Playnite',mic60:1,sound60:0};
    const layout={revision:1,favorites:[],panels:[{name:'home',rows:4,cols:3,keys,pageNames:['Inicio']}]};
    await page.route('**/*',async route=>{
      const req=route.request(),url=new URL(req.url()),name=url.pathname.slice(1)||'index.html';
      if(url.origin!==origin)return route.abort();
      if(req.method()==='GET'){
        if(!/^[a-zA-Z0-9.-]+$/.test(name)||!fs.existsSync(path.join(dir,name)))return route.abort();
        return route.fulfill({path:path.join(dir,name)});
      }
      const val=decodeURIComponent(req.headers()['x-value']||'');calls.push([name,val]);
      if(name==='icon'){
        const file=process.env.LUMA_FIXTURE_ICONS&&path.join(process.env.LUMA_FIXTURE_ICONS,'testapp-'+val+'.png');
        const png=fs.readFileSync(file&&fs.existsSync(file)?file:path.join(dir,'icon5-180.png'));
        return route.fulfill({json:{image:'data:image/png;base64,'+png.toString('base64')}});
      }
      return route.fulfill({json:({state,layout,events:{events:[]},stats:{sampleUtc:Date.now()},library:{apps,windows:[]}})[name]||{}});
    });
    const press=name=>page.getByRole('button',{name,exact:true}).last().click();
    const save=async stage=>{if(out)await page.screenshot({path:path.join(out,'apps102-'+stage+'-'+width+'x'+height+'.png')});};
    await page.goto(origin+'/?tab=2');
    await page.waitForFunction(()=>document.querySelectorAll('#deckBody .padKey>img.artApp102').length===6);
    assert.equal(await page.locator('#deckBody .padKey b').getByText('XX').count(),1);
    assert.equal(calls.filter(([type])=>type==='icon').length,6);
    await save('deck');
    await press('Editar');
    await page.locator('.design52 .padKey[data-slot="0"]').click();
    await press('Aplicaciones');
    const dialog=page.locator('dialog.deckPick102[open]');
    await dialog.locator('.appChoice102 img').last().waitFor({state:'attached'});
    assert.equal(await dialog.locator('.appChoice102').count(),6);
    await save('selector');
    assert.equal(await dialog.evaluate(n=>n.scrollWidth>n.clientWidth+1||n.getBoundingClientRect().bottom>innerHeight+1),false);
    await dialog.getByRole('button',{name:'Juegos',exact:true}).click();
    assert.equal(await dialog.locator('.appChoice102').count(),36);
    assert.equal(await dialog.locator('.appChoice102:disabled').count(),12);
    await dialog.locator('input').fill('Juego 11');
    await dialog.locator('.appChoice102[aria-label="Juego 11 · Steam"]').first().click();
    assert.equal(await page.locator('select[aria-label="Acción"]').last().inputValue(),'appdemo11');
    await press('Aplicaciones');
    await dialog.locator('input').fill('épIc');
    assert.equal(await dialog.locator('.appChoice102').count(),1);
    await dialog.locator('.appChoice102').first().click();
    await page.locator('.sheet .padKey img').last().waitFor();
    await save('preview');
    await press('Aplicar al Deck');
    await page.locator('.design52 .padKey[data-slot="0"] img').waitFor();
    assert.equal(calls.filter(([name])=>name==='open').length,0);
    assert.ok(calls.filter(([name])=>name==='icon').length<30,'only visible rows fetch an icon');
    await page.locator('.design52 .padKey[data-slot="0"]').click();
    await press('Aplicaciones');
    await dialog.waitFor();
    state.access=1;await page.evaluate(s=>Suite.update(s),state);
    await page.waitForFunction(()=>!document.querySelector('img.artApp102,dialog.deckPick102[open],dialog.actionEditor102[open]'));
    assert.deepEqual(errors,[]);
    console.log('PASS apps',width,height,'842 entries, 6 apps, custom badge, filters, preview, revocation');
  }finally{await ctx.close();}
}
(async()=>{
  const executablePath=process.env.LUMA_TEST_EDGE||path.join(process.env['ProgramFiles(x86)'],'Microsoft/Edge/Application/msedge.exe');
  const browser=await chromium.launch({headless:true,executablePath,args:['--no-first-run','--disable-gpu']});
  try{for(const [w,h] of [[390,844],[320,568],[844,390],[1040,768]])await review(browser,w,h);}
  finally{await browser.close();}
})().catch(e=>{console.error(e);process.exitCode=1;});
