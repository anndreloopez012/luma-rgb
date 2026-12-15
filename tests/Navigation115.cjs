// Offline fixtures. The test touches neither the paired PC nor the real network.
'use strict';
const assert=require('node:assert/strict'),fs=require('node:fs'),path=require('node:path');
const {chromium}=require(process.env.LUMA_TEST_PLAYWRIGHT||'playwright-core');
const dir=path.resolve(__dirname,'../src/Hub'),origin='https://luma.test',report=process.env.LUMA_TEST_OUTPUT;
if(report)fs.mkdirSync(report,{recursive:true});
async function review(browser,width,height,access=255){
  const ctx=await browser.newContext({viewport:{width,height},hasTouch:width<900,isMobile:width<900,serviceWorkers:'block',reducedMotion:'reduce'});
  try{
    const page=await ctx.newPage(),errors=[],writes=[];
    const theme={accent:'#B7A9FF',secondary:'#60E6BA',background:'#101117'};
    const state={access,theme,deckScope:'fixture_user_x',on:true,media:true,rgb:true,color:0x6844ff,
      brightness:80,leds:14,mode:2,revision:1,backend:'Prueba',consoleName:'Playnite'};
    const layout={revision:1,favorites:[],panels:[{name:'home',rows:4,cols:3,keys:[
      {id:'play',title:'Música',tone:0},{id:'toggle',title:'Luces',tone:1,metric:'brightness'},
      {id:'mix',title:'Mezclador',tone:5},{id:'monitor',title:'GPU',tone:4,metric:'gpu'},
      {id:'monitor',title:'CPU',tone:2,metric:'cpu'},{id:'monitor',title:'Memoria',tone:1,metric:'ram'},
      {id:'keyboard',title:'Teclado',tone:3},{id:'mute',title:'Silencio',tone:0},
      {id:'desktop',title:'Escritorio',tone:2},{id:'games',title:'Juegos',tone:4},
      {id:'console',title:'Playnite',tone:3},{id:'monitor',title:'Monitor',tone:1}
    ],pageNames:['Escritorio']} ]};
    page.setDefaultTimeout(5500);
    page.on('pageerror',e=>errors.push(e.message));
    await page.route('**/*',async route=>{
      const req=route.request(),url=new URL(req.url()),name=url.pathname.slice(1)||'index.html';
      if(url.origin!==origin)return route.abort();
      if(req.method()==='GET'){
        if(!/^[a-zA-Z0-9.-]+$/.test(name)||!fs.existsSync(path.join(dir,name)))return route.abort();
        return route.fulfill({path:path.join(dir,name)});
      }
      const data={state,layout,events:{events:[]},stats:{title:'Demo',sampleUtc:Date.now(),gpu:60,cpu:30,ram:7.5},
        wake:{ready:false},mix:[],mixer:[],theme62:{...theme,icons:'auto',effective:'xbox',palettes:[]}};
      if(name==='theme62'&&req.headers()['x-value'])writes.push('theme write');
      if(name==='icon')return route.fulfill({status:404,body:''});
      if(!(name in data))writes.push(name);
      return route.fulfill({json:data[name]||{}});
    });
    const check=async name=>{
      const issues=await page.evaluate(()=>{
        const problems=[];
        if(document.documentElement.scrollWidth>innerWidth+1)problems.push('document');
        for(const b of document.querySelectorAll('header button,#nav button,.equipment115 :is(button,input,summary,strong,h2,h4,small)')){
          const r=b.getBoundingClientRect();
          if(!r.width||!r.height)continue;
          if(r.left<-.5||r.right>innerWidth+.5||b.scrollWidth>b.clientWidth+1||b.scrollHeight>b.clientHeight+1)
            problems.push([b.className,b.textContent.slice(0,28),r.left,r.right,b.scrollWidth,b.clientWidth,b.scrollHeight,b.clientHeight]);
        }
        return problems;
      });
      assert.deepEqual(issues,[],name+' '+width+': '+JSON.stringify(issues.slice(0,5)));
    };
    const shot=async n=>{
      if(report)await page.screenshot({path:path.join(report,n+'-'+width+'x'+height+'.png')});
    };
    const search=page.locator('.more42 input');
    const go=async i=>page.locator('#nav [data-page="'+i+'"]').click();
    const group=page.locator('.group42:visible');
    await page.goto(origin+'/?tab=4');
    await search.waitFor();
    assert.deepEqual(await page.locator('#nav button').allTextContents(),['Deck','Juegos','Control','Luces','Monitor','Más']);
    await check('home');
    if(access===0){
      assert.equal(await page.locator('.filters115').isVisible(),false);
      assert.equal(await page.locator('.jumps62 [data-art=sound]').count(),0);
      assert.deepEqual(await group.locator('summary strong').allTextContents(),['Lectura y movimiento','Este dispositivo']);
      await group.locator('summary:has-text("Lectura y movimiento")').click();
      await page.getByRole('button',{name:'Grande',exact:true}).click();
      await check('local reading without Windows permissions');
      await search.fill('archivos');await page.locator('.empty115').waitFor();
      assert.deepEqual(errors,[]);assert.deepEqual(writes,[]);return;
    }
    await shot('menu');
    assert.equal(await page.locator('.jumps62 button').count(),4);
    const filters=page.locator('.filters115 button');
    assert.equal(await filters.count(),4);
    for(const i of [0,1,2,3]){
      await filters.nth(i).click();
      assert.equal(await group.count(),1);
      assert.equal(await filters.nth(i).getAttribute('aria-pressed'),'true');
      await group.locator('summary').first().click();
      await group.locator('details[open]').waitFor();
      await check('group '+i);
    }
    await search.fill('ninguna coincidencia');
    await page.locator('.empty115 button').click();
    assert.equal(await filters.nth(3).getAttribute('aria-pressed'),'true');
    await search.fill('energia');
    await page.locator('summary:visible strong:has-text("Energía")').waitFor();
    await search.fill('teclado');
    await page.locator('.quick115 button:has-text("Control")').waitFor();
    await search.fill('mando');
    assert.equal(await page.locator('.jumps62 button:visible').count(),1);
    await search.press('Escape');
    assert.equal(await search.inputValue(),'');
    await search.fill('accesibilidad');
    const reading=page.locator('.reading129');
    await group.locator('summary:has-text("Lectura y movimiento")').click();
    await reading.waitFor();
    const motion=page.getByRole('switch',{name:'Reducir movimiento'});
    assert.equal(await motion.isDisabled(),true);
    await page.emulateMedia({reducedMotion:'no-preference'});
    await page.waitForFunction(()=>!document.documentElement.classList.contains('still129'));
    await motion.click();
    await page.getByRole('switch',{name:'Más contraste'}).click();
    await page.getByRole('switch',{name:'Reflejo de portada'}).click();
    await page.getByRole('switch',{name:'Zoom táctil'}).click();
    await page.getByRole('button',{name:'Extra',exact:true}).click();
    assert.equal(await reading.locator('.preview129 p').evaluate(el=>getComputedStyle(el).fontSize),'18px');
    assert.equal(await page.locator('meta[name=viewport]').evaluate(el=>el.content.includes('user-scalable=no')),false);
    await check('local reading');
    await reading.evaluate(el=>el.scrollIntoView({block:'start'}));
    await shot('lectura');
    await page.reload();await search.waitFor();
    assert.equal(await page.locator('html.still129.contrast129.fixedArt129[data-reading129="extra"]:not(.touch52)').count(),1);
    await go(5);
    await page.waitForTimeout(170);
    assert.equal(await page.evaluate(()=>document.documentElement.scrollHeight<=innerHeight+1),true);
    assert.equal(await page.evaluate(()=>document.getAnimations().filter(a=>a.playState==='running').length),0);
    await go(0);
    await page.locator('#lightActions button:has-text("Luz reactiva")').click();
    await page.locator('details[open] summary:has-text("Luz reactiva")').waitFor();
    assert.equal(new URL(page.url()).search,'?tab=4');
    await go(2);
    await page.locator('#deckBody .padKey').first().waitFor();
    await page.waitForTimeout(200);
    assert.equal(await page.locator('#lightActions').isVisible(),false);
    await shot('deck');
    assert.equal(await page.evaluate(()=>document.documentElement.scrollHeight<=innerHeight+1),true);
    await go(4);
    await page.locator('.jumps62 [data-art=theme]').click();
    await page.locator('.readingLink129').click();
    await reading.waitFor();
    await group.locator('summary:has-text("Lectura y movimiento")').click();
    await search.fill('lectura');
    await group.locator('summary:has-text("Lectura y movimiento")').click();
    await page.getByRole('button',{name:'Restablecer',exact:true}).click();
    assert.equal(await page.locator('html.touch52[data-reading129="normal"]:not(.still129,.contrast129,.fixedArt129)').count(),1);
    await check('restore');
    assert.deepEqual(errors,[]);
    assert.deepEqual(writes,[]);
    console.log('PASS navigation '+width+'x'+height+' · groups, permissions, search, links, Deck');
  }finally{await ctx.close();}
}
(async()=>{
  const executablePath=process.env.LUMA_TEST_EDGE||path.join(process.env['ProgramFiles(x86)'],'Microsoft/Edge/Application/msedge.exe');
  const browser=await chromium.launch({headless:true,executablePath,args:['--no-first-run','--disable-gpu']});
  try{
    for(const [w,h] of [[390,844],[320,568],[740,540],[844,390],[1124,768]])await review(browser,w,h);
    await review(browser,320,568,0);
  }finally{await browser.close();}
})().catch(e=>{console.error(e);process.exitCode=1;});
