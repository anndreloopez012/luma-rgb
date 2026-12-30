// Build integrations/native/build.ps1 -HubLoop, then run this file with Node.
// The browser, ephemeral pairing, HTTPS server and WPF session are disposable.
// Never print process stdout, browser errors, QR, cookies or request data.
'use strict';
const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto');
const {spawn}=require('node:child_process'),{createInterface}=require('node:readline');
const {chromium}=require(process.env.LUMA_TEST_PLAYWRIGHT||'playwright-core');
const root=path.resolve(__dirname,'../../build/hub-loop');
const target=path.join(root,'HubLoop175.exe');
let step='fixture';
function check(value,label){step=label;if(!value)throw new Error('failed');}
function pass(label){console.log('PASS '+label);}
function deadline(p,timeout=10000){
  let timer;
  return Promise.race([p,new Promise((_,fail)=>{timer=setTimeout(()=>fail(Error('timeout')),timeout);})]).finally(()=>clearTimeout(timer));
}
async function run(){
  check(fs.existsSync(target)&&fs.realpathSync(root)===root,'dedicated fixture path');
  const temp=fs.mkdtempSync(path.join(root,'browser-'));
  const env={...process.env,TEMP:temp,TMP:temp,TMPDIR:temp};
  const child=spawn(target,[],{stdio:['pipe','pipe','pipe'],windowsHide:true,cwd:root,env});
  const replies=createInterface({input:child.stdout})[Symbol.asyncIterator]();
  const done=new Promise(resolve=>{child.once('error',()=>resolve(2));child.once('exit',resolve);});
  child.stderr.resume();child.stdin.on('error',()=>{});
  const read=async command=>{
    if(command)child.stdin.write(command+'\n');
    const reply=await deadline(replies.next());
    if(reply.done)throw Error('closed');
    return reply.value;
  };
  const command=async key=>check(await read(key)==='ok',key);
  let browser;
  try{
    step='start local HTTPS';
    const [origin,der]=String(await read()).split(' ');
    check(/^https:\/\/127\.0\.0\.1:\d{4,5}$/.test(origin)&&!origin.endsWith(':8787'),'loopback only');
    const leaf=new crypto.X509Certificate(Buffer.from(der,'base64'));
    check(leaf.checkIP('127.0.0.1')==='127.0.0.1','local certificate identity');
    // Trust exactly the test leaf's public key inside this fresh process.
    // No CA installation or global ignoreHTTPSErrors.
    const pin=crypto.createHash('sha256').update(leaf.publicKey.export({type:'spki',format:'der'})).digest('base64');
    const executablePath=process.env.LUMA_TEST_EDGE||path.join(process.env['ProgramFiles(x86)'],'Microsoft/Edge/Application/msedge.exe');
    step='start private browser';
    browser=await chromium.launch({headless:true,executablePath,env,args:['--no-first-run','--disable-gpu',
      '--disable-background-networking','--disable-sync','--disable-component-update','--no-proxy-server',
      '--host-resolver-rules=MAP * ~NOTFOUND, EXCLUDE 127.0.0.1','--ignore-certificate-errors-spki-list='+pin]});
    const context=await browser.newContext({viewport:{width:393,height:852},hasTouch:true,isMobile:true,
      reducedMotion:'reduce',locale:'es-ES',serviceWorkers:'allow'});
    let external=0,errors=0;
    await context.route('**/*',route=>{
      if(new URL(route.request().url()).origin===origin)return route.continue();
      external++;return route.abort();
    });
    const page=await context.newPage();
    page.on('pageerror',()=>errors++);
    page.setDefaultTimeout(11000);
    const post=(url,value='')=>page.evaluate(async ([url,value])=>{
      const r=await fetch('/'+url,{method:'POST',credentials:'same-origin',redirect:'error',
        headers:{'X-Luma':'3','X-Value':value}});
      return {status:r.status,data:await r.json()};
    },[url,value]);
    step='load embedded PWA';
    await page.goto(origin+'/?tab=3',{waitUntil:'load'});
    step='registered PWA on the HTTPS fixture';
    await page.waitForFunction(()=>navigator.serviceWorker?.controller!=null);
    check((await post('library')).status===403,'anonymous catalog denied');
    check((await post('events','stream188')).status===403,'anonymous host probe denied');
    step='QR delivered to temporary window';
    const ticket=await read('pair');
    await page.evaluate(code=>{location.hash=code;},ticket);
    await page.waitForFunction(()=>document.querySelector('#pin')?.textContent.length===6);
    check((await post('library')).status===403,'pending pair denied');
    check((await post('pair',ticket)).status===403,'one-use ticket');
    const cookies=await context.cookies(origin);
    check(cookies.length===1&&cookies[0].secure&&cookies[0].httpOnly&&cookies[0].sameSite==='Strict','session cookie');
    check(!page.url().includes('#')&&!await page.evaluate(()=>document.cookie),'ticket and cookie hidden');
    await command('approve');
    pass('isolated HTTPS, QR, one-use cookie, waiting for authorization');
    const card=name=>page.locator('.launch42').filter({hasText:name}).first();
    const modal=page.locator('dialog.console100[open]');
    const close=()=>modal.locator('button').filter({hasText:'Cerrar'}).first().click();
    const score=(part,points)=>page.waitForFunction(([part,points])=>{
      const box=document.querySelector(part);return box?.textContent.includes(points);
    },[part,points]);
    step='load real mobile cards';
    await card('Nebulosa').waitFor();await card('Aurora').waitFor();
    step='searchable mobile library and reachable filters';
    const trigger=page.locator('.collection182 .pick52');
    await trigger.waitFor();
    for(const [width,height] of [[320,568],[568,320],[852,393],[1024,768],[393,852]]){
      await page.setViewportSize({width,height});
      await page.evaluate(()=>new Promise(done=>requestAnimationFrame(()=>requestAnimationFrame(done))));
      const safe=await page.evaluate(()=>{
        const nav=document.querySelector('#nav'),button=document.querySelector('.collection182 .pick52');
        const n=nav.getBoundingClientRect(),b=button.getBoundingClientRect(),r=document.querySelector('.filters42').getBoundingClientRect();
        return b.width>=42&&b.height>=42&&b.left>=r.right&&Math.abs(b.top-r.top)<5&&
          (innerWidth>innerHeight? n.height>n.width&&b.right<=n.left:n.width>n.height&&b.bottom<=n.top)&&
          document.documentElement.scrollWidth<=innerWidth+1;
      });
      check(safe,'filter layout '+width);
    }
    await trigger.click();
    const pick=page.getByRole('dialog',{name:'Filtrar biblioteca'});
    await pick.getByRole('searchbox').fill('perfil');
    await pick.getByRole('button',{name:'Favoritos del perfil'}).click();
    await page.locator('.filters42 button[data-collection="Favoritos de Luma"][aria-pressed=true]').waitFor();
    await page.locator('.filters42 button[data-collection="Todos"]').click();
    await card('Aurora').waitFor();
    pass('phone portrait and landscape, filter lookup and return to full shelf');
    const data=(await post('library')).data;
    check(data.apps.length===4&&!JSON.stringify(data).includes('LocalPrivate')&&data.apps.some(x=>x.favorite),'public library');
    check(!JSON.stringify(data).includes('4000000050'),'opaque store IDs');
    check(data.command179?.length===32&&data.command179!==data.profile175,'activation distinct from game selection');
    const launchID=data.apps.find(x=>x.installed).id,ownerKey=data.command179+'.'+launchID;
    check((await post('open',data.command179+'.missing')).status===400,'unknown item refused');
    check((await post('open',launchID)).status===409,'bare game key refused');
    step='check host on request only';
    const stream=page.locator('.consoleBar100 [aria-label=Streaming]');
    await stream.click();
    const retry=modal.locator('.check188');
    await retry.click();
    await score('.stream188 .status188','Disponible para jugar');
    for(const [width,height] of [[320,568],[568,320],[852,393],[393,852]]){
      await page.setViewportSize({width,height});
      await page.evaluate(()=>new Promise(done=>requestAnimationFrame(()=>requestAnimationFrame(done))));
      check(await modal.evaluate(node=>{
        const r=node.querySelector('.check188').getBoundingClientRect();
        return node.scrollHeight<=node.clientHeight+1&&node.scrollWidth<=node.clientWidth+1&&r.height>=44&&r.width>=110&&r.left>=0&&r.right<=innerWidth+1;
      }),'stream sheet responsive geometry '+width);
      if([320,568,393,852].includes(width))await page.screenshot({path:path.join(__dirname,'../../build/hub-loop/stream188-'+width+'.png')});
    }
    await close();
    pass('explicit streaming check, four mobile sizes, reachable button');
    step='disconnected emulator';
    const removed=data.apps.find(x=>x.offline189);
    check(removed?.name==='Horizonte'&&removed.installed===false&&removed.review127,'preserved game metadata');
    check((await post('open',data.command179+'.'+removed.id)).status===400,'offline game has no launch intent');
    await card('Horizonte').click();
    await score('dialog.console100[open]','Juego sin conexión');
    check(!/instala|descarga/i.test(await modal.innerText())&&!await modal.locator('progress').isVisible(),'offline state does not offer an installation');
    await modal.locator('.review127').click();
    await score('dialog.console100[open]','Revisa la ficha');
    await command('disconnected');await close();
    pass('offline console visible, detail only, no download or launch');
    step='installation review';
    await card('Aurora').click();
    await modal.locator('.review127').click();
    await score('dialog.console100[open]','Revisa la ficha');
    await command('reviewed');await close();
    pass('mobile library, uninstalled title reviewed by native WPF, no install');
    step='play from phone';
    await card('Nebulosa').click();
    await score('.resume127','EN PARTIDA');
    await command('in-game');
    const playing=(await post('events','games')).data;
    check(playing.profile175===data.profile175&&playing.command179!==data.command179&&playing.game152?.id===launchID,
      'game notices and overlay share the same active player and game');
    check((await post('open',ownerKey)).status===400,'second launch refused');
    await command('ended');
    step='return to library';
    await score('.resume127','CONTINUAR JUGANDO');
    check((await post('open',ownerKey)).status===409,'finished session cannot be launched again by an old tap');
    check((await post('open',playing.command179+'.'+launchID)).status===409,'in-game tap invalid after exit');
    await command('idle');
    pass('opaque launch request in WPF, in-memory game session, return and recent title');
    const trophies=page.locator('.consoleBar100 [aria-label=Logros]');
    step='open trophy panel';await trophies.click();
    await score('dialog.console100[open]','1 de 8');
    await command('award');
    step='delayed achievement while panel open';
    await score('dialog.console100[open]','3 de 8');
    await score('.library','3/8');
    pass('late trophy count in open dialog and card');
    await close();
    // Delay a real tap on a title shared by both players, changing profiles
    // at the launcher before the HTTPS request is allowed to reach it.
    async function afterSwitch(route,click,switchTo){
      step='delay '+route;
      let held;
      const pending=new Promise(resolve=>{held=resolve;});
      await page.route(origin+'/'+route,r=>held(r),{times:1});
      const response=page.waitForResponse(r=>r.url()===origin+'/'+route);
      await click();
      const delayed=await deadline(pending);
      if(route==='open'){await trophies.click();await score('dialog.console100[open]','3 de 8');}
      await command(switchTo);
      await delayed.continue();
      const result=await response;
      check(result.status()===409,'stale '+route+' refused before dispatch');
      await command('idle');
    }
    await afterSwitch('open',()=>card('Nebulosa').click(),'guest');
    step='guest profile replacement';
    await modal.waitFor({state:'detached'});
    await page.waitForFunction(()=>document.querySelector('.library')?.innerText.includes('Nebulosa')&&
      !document.querySelector('.library')?.innerText.includes('3/8')&&document.querySelector('.resume127')?.hidden);
    check(!await page.locator('.library').innerText().then(s=>s.includes('★ Luma')),'guest list has no owner favorites');
    const guest=(await post('library')).data;
    check(guest.profile175!==data.profile175&&guest.apps.length===2&&!guest.apps.some(x=>x.favorite||x.last||x.seconds||x.total>0),
      'guest payload omits owner history, favorites and awards');
    check(!JSON.stringify(guest).includes('Solsticio')&&!JSON.stringify(guest).includes(data.profile175)&&
      !await page.locator('body').textContent().then(s=>s.includes('Solsticio')),'owner-only title absent from guest catalog and DOM');
    check((await post('events','games')).data.events.length===0,'guest has no owner events');
    await command('guest-progress');step='guest receives own progress';
    await score('.library','2/8');
    pass('native header, overlay, guest progress and dropped late owner event');
    await card('Aurora').click();
    await afterSwitch('review127',()=>modal.locator('.review127').click(),'owner');
    step='owner profile restored';
    await modal.waitFor({state:'detached'});
    await score('.library','3/8');
    await card('Solsticio').waitFor();
    const returned=(await post('library')).data;
    check(returned.profile175!==data.profile175&&returned.profile175!==guest.profile175&&returned.apps.some(x=>x.favorite),
      'returning owner has a new activation with previous favorites');
    check((await post('open',ownerKey)).status===409,'stale action remains invalid after returning');
    await command('idle');
    check(await page.evaluate(ids=>{
      const local=JSON.stringify([localStorage,sessionStorage,location.href,document.documentElement.outerHTML]);
      return ids.every(id=>!local.includes(id));
    },[data.profile175,guest.profile175,returned.profile175,data.command179,guest.command179,returned.command179,playing.command179]),
      'activation ids absent from storage, URL and markup');
    pass('held launch and review denied across player changes, including return to original player');
    await card('Nebulosa').focus();
    await page.setViewportSize({width:852,height:393});
    await card('Nebulosa').waitFor();
    check(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth+1&&
      document.activeElement?.textContent.includes('Nebulosa')),'landscape fits and keeps selected title');
    pass('guest change clears notices, resume and badges, returning owner restores data');
    await command('unstar');
    step='first simulated controller gesture';
    await page.waitForFunction(()=>document.querySelector('.library')?.innerText.includes('3/8')&&
      !document.querySelector('.library')?.innerText.includes('★ Luma'));
    await command('star');step='second simulated controller gesture';
    await page.setViewportSize({width:393,height:852});
    await score('.library','★ Luma');
    check(await page.evaluate(()=>document.activeElement?.textContent.includes('Nebulosa')),'live favorite retains focus');
    pass('two simulated pad slots update the real mobile favorite, preserving focus during rotation');
    // Keep one fully received HTTPS response in transit across the link loss.
    // While the phone is offline, exit the game and hand the PC to the guest.
    // The first online /state may arrive before the new catalog and activity.
    step='restart via continue playing';
    await page.locator('.play127').click();
    await score('.resume127','EN PARTIDA');
    await command('in-game');
    const inGame=(await post('library')).data;
    check(inGame.playing127&&inGame.command179!==returned.command179,'delayed in-game response');
    let capture;
    const oldResponse=new Promise(resolve=>{capture=resolve;});
    await page.route(origin+'/library',route=>capture(route),{times:1});
    step='hold previous library snapshot';
    await page.locator('.reload42').click();
    const old=await deadline(oldResponse);
    await context.setOffline(true);step='offline during game';
    await page.locator('#net152').waitFor();
    check(await page.locator('#controls').isHidden(),'offline controls disabled');
    await command('ended');await command('guest-return');
    let resumeNetwork;
    const heldNetwork=new Promise(done=>{resumeNetwork=done;});
    const delay=async route=>{await heldNetwork;await route.continue();};
    await page.route(origin+'/library',delay);await page.route(origin+'/events',delay);
    await context.setOffline(false);
    step='retry after restoring link';
    await page.evaluate(()=>{const b=document.getElementById('retry');if(!b.hidden)b.click();});
    step='paired state restored before fresh player data';
    await page.waitForFunction(()=>!document.querySelector('#controls').hidden);
    step='deliver pre-disconnect response';
    await old.fulfill({json:inGame});
    await page.evaluate(()=>new Promise(done=>requestAnimationFrame(()=>requestAnimationFrame(()=>done(true)))));
    const waiting=await page.evaluate(()=>!document.querySelector('.launch42')&&
      !/EN PARTIDA|Solsticio|3\/8|★ Luma/.test(document.querySelector('#controls').textContent));
    resumeNetwork();
    check(waiting,'no private flash during reconnect or after delayed library response');
    await page.unroute(origin+'/library',delay);await page.unroute(origin+'/events',delay);
    step='verified guest after reconnect';
    await score('.library','2/8');
    check(await page.locator('.resume127').isHidden()&&await card('Solsticio').count()===0,'offline exit respected');
    await command('idle');
    pass('real HTTPS response held across network failure, game exit and guest switch, no replay or stale cards');
    step='same guest, same query and focus after reconnect';
    const search=page.locator('.games42 input[type=search]');
    await search.fill('Nebu');
    await card('Nebulosa').focus();
    await context.setOffline(true);
    await page.locator('#net152').waitFor();
    await context.setOffline(false);
    await page.waitForFunction(()=>!document.querySelector('#controls').hidden&&document.querySelector('.launch42'));
    check(await search.inputValue()==='Nebu'&&await card('Aurora').count()===0&&
      await page.evaluate(()=>document.activeElement?.textContent.includes('Nebulosa')),'same player search and focus restored');
    await command('idle');
    pass('automatic same-player reconnect restores the filtered library and focus');
    await command('revoke');step='permission loss';
    check((await post('library')).status===403&&(await post('events')).status===403,'revoked game access');
    await page.locator('.games42').waitFor({state:'detached'});
    check((await post('logout')).status===200&&(await post('state')).status===401,'pairing removed');
    pass('permission withdrawal and logout');
    step='offline PWA';
    await context.setOffline(true);
    const offline=await page.evaluate(async()=>{
      const routes=['/?tab=3','/suite.js?v=1600','/wake120.js?v=1600','/app.webmanifest?v=1600'];
      for(const path of routes){
        const reply=await fetch(path,{cache:'no-store'});
        if(!reply.ok)return false;
        if(path.startsWith('/suite')&&!(await reply.text()).includes('destination175'))return false;
      }
      for(const path of ['/state','/library','/events','/pair','/layout']){
        if(await caches.match(path))return false;
        if(await fetch(path,{method:'POST'}).then(()=>true,()=>false))return false;
      }
      return true;
    });
    check(offline,'offline navigation and session boundaries');
    check(!external&&!errors,'no external requests or script errors');
    pass('offline route, current script and manifest without session or game cache');
  }finally{
    if(browser)await browser.close().catch(()=>{});
    if(child.exitCode===null)child.stdin.end('exit\n');
    const result=await deadline(done,8000).catch(()=>{child.kill();return 2;});
    if(fs.readdirSync(temp).length===0)fs.rmdirSync(temp);
    if(result!==0)throw Error('host');
  }
  pass('native process stopped without Playnite');
}
run().catch(error=>{console.error('FAIL '+step+' ('+error.name+')');process.exitCode=1;});
