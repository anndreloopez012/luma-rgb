// Fully offline. Dispatch real touch events into a browser, never to a paired PC.
'use strict';
const assert=require('node:assert/strict'),fs=require('node:fs'),path=require('node:path');
const {chromium}=require(process.env.LUMA_TEST_PLAYWRIGHT||'playwright-core');
const dir=path.resolve(__dirname,'../src/Hub'),origin='https://luma.test';
async function run(browser){
  const ctx=await browser.newContext({isMobile:true,hasTouch:true,viewport:{width:390,height:844},serviceWorkers:'block'});
  const page=await ctx.newPage(),errors=[],commands=[];
  const state={access:255,deckScope:'demo',on:true,media:true,rgb:true,color:0x6844ff,brightness:80,leds:14,mode:2,revision:1,backend:'Demo'};
  const panel={name:'home',rows:3,cols:3,keys:Array.from({length:18},(_,i)=>({id:'play',title:'Tecla '+(i+1),tone:0})),pageNames:['Uno','Dos']};
  const apps=['Epic','Steam','Xbox Game Pass','GOG','Nintendo Switch'].map((source,i)=>({id:'game'+i,name:'Juego '+i,source,installed:true}));
  const fixtures={state,layout:{revision:1,favorites:[],panels:[panel]},events:{events:[]},stats:{title:'Demo',cpu:32,ram:3},
    wake:{ready:false},library:{apps,windows:[]},mix:[],mixer:[]};
  page.setDefaultTimeout(3000);
  page.on('pageerror',e=>errors.push(e.message));
  await page.route('**/*',async route=>{
    const req=route.request(),url=new URL(req.url()),name=url.pathname.slice(1)||'index.html';
    if(url.origin!==origin)return route.abort();
    if(req.method()==='GET'){
      if(!/^[a-zA-Z0-9.-]+$/.test(name)||!fs.existsSync(path.join(dir,name)))return route.abort();
      return route.fulfill({path:path.join(dir,name)});
    }
    if(!(name in fixtures))commands.push(name);
    return route.fulfill({json:fixtures[name]||{}});
  });
  const cdp=await ctx.newCDPSession(page);
  const touch=(type,...touchPoints)=>cdp.send('Input.dispatchTouchEvent',{type,touchPoints});
  async function swipe(from,to,abort=false){
    await touch('touchStart',from);
    for(let i=1;i<=7;i++){
      await touch('touchMove',{x:from.x+(to.x-from.x)*i/7,y:from.y+(to.y-from.y)*i/7});
    }
    await touch(abort?'touchCancel':'touchEnd');
  }
  const tab=i=>'#nav button[data-page="'+i+'"]';
  const pos=(sel,x=.5,y=.5)=>page.locator(sel).first().evaluate((el,[x,y])=>{
    const b=el.getBoundingClientRect();return {x:b.x+x*b.width,y:b.y+y*b.height};
  },[x,y]);
  const check=async expected=>{
    assert.equal(await page.locator('body').getAttribute('data-page'),String(expected));
    assert.equal(await page.locator('.aim156').count(),0);
    assert.deepEqual(errors,[]);
  };
  await page.goto(origin+'/?tab=0');
  await page.waitForSelector('#nav.scrub156');
  const scrub=async(from,to,cancel=false)=>swipe(await pos(tab(from)),await pos(tab(to)),cancel);
  const horizontal=async(sel,dx,abort=false)=>{
    const p=await pos(sel,dx<0 ? .68 : .32);
    await swipe(p,{x:p.x+dx,y:p.y},abort);
  };
  // Dead zones, cancelled touches, form controls and diagonal drags stay put.
  await horizontal('#rgb .info',-25);
  await horizontal('#rgb .info',-115,true);
  await horizontal('#brightness',-62);
  const start=await pos('#rgb .info');
  await swipe(start,{x:start.x-55,y:start.y+64});
  await check(0);
  await page.evaluate(()=>scrollTo(0,0));
  const p=await pos('#rgb .info');
  await touch('touchStart',{...p,id:1});
  await touch('touchStart',{...p,id:1},{x:p.x+40,y:p.y,id:2});
  await touch('touchMove',{x:p.x-110,y:p.y,id:1},{x:p.x+48,y:p.y,id:2});
  await touch('touchEnd');
  await check(0);
  await horizontal('#rgb .info',-115);
  await check(1);
  // Wait until the title has settled before reading its on-screen coordinates.
  await page.waitForFunction(()=>!document.getElementById('suite').getAnimations().length);
  await horizontal('.monitorHeading71 h2',125);
  await check(0);
  await scrub(1,3,true);
  await check(0);
  // A drag across icons commits only the release target, not the start or intermediate buttons.
  await scrub(1,5);
  await check(5);
  await page.waitForSelector('.surface51');
  await horizontal('.surface51',-137);
  await check(5);
  assert.ok(commands.includes('mouse'));
  await page.locator('.switch51 button').nth(2).click();
  await page.locator('.compose51 textarea').fill('Pendiente');
  await page.locator('.compose51 textarea').blur();
  await scrub(5,3);
  await check(5);
  assert.equal(await page.locator('.compose51 textarea').inputValue(),'Pendiente');
  await page.locator('.compose51 textarea').fill('');
  await page.locator('.compose51 textarea').blur();
  await scrub(5,2);
  await page.waitForSelector('.deckGrid');
  await horizontal('.deckGrid',-116);
  await check(2);
  await page.setViewportSize({width:844,height:390});
  await page.waitForFunction(()=>getComputedStyle(document.querySelector('#nav')).flexDirection==='column');
  await scrub(3,0);
  await check(0);
  await page.setViewportSize({width:390,height:844});
  await page.waitForFunction(()=>getComputedStyle(document.querySelector('#nav')).flexDirection==='row');
  await page.locator('#lightActions button:has-text("Mezclador")').click();
  const handle='.mixer100 .dialog55 h2';
  await page.waitForSelector(handle);
  const down=async dy=>{const s=await pos(handle);await swipe(s,{x:s.x,y:s.y+dy});};
  await down(18);
  await page.waitForTimeout(230);
  assert.ok(await page.locator(handle).isVisible());
  await down(99);
  await page.waitForSelector(handle,{state:'detached'});
  await check(0);
  await page.emulateMedia({reducedMotion:'reduce'});
  await page.waitForSelector('html.still129');
  await scrub(0,3);
  await check(3);
  const filters=page.locator('.filters42');
  await filters.locator('button').first().waitFor();
  await filters.scrollIntoViewIfNeeded();
  await horizontal('.filters42',-112);
  await page.waitForFunction(()=>document.querySelector('.filters42').scrollLeft>0);
  await check(3);
  assert.equal(await page.evaluate(()=>document.getAnimations().some(a=>a.playState==='running'&&a.effect.target.id==='suite')),false);
  assert.deepEqual(commands.filter(s=>!['brightness','mouse'].includes(s)),[]);
  await ctx.close();
  console.log('PASS gestures 16.0 · swipes, cancellation, vertical rail, sheet dismissal, reduced motion, remote pad, Deck and draft protection');
}
(async()=>{
  const executablePath=process.env.LUMA_TEST_EDGE||path.join(process.env['ProgramFiles(x86)'],'Microsoft/Edge/Application/msedge.exe');
  const browser=await chromium.launch({executablePath});
  try{await run(browser);}finally{await browser.close();}
})().catch(e=>{console.error(e);process.exitCode=1;});
