// Offline smoke test. Run node tests/mobile62.cjs with playwright-core and Edge available.
// The fixture intercepts every request and never contacts Luma or a paired device.
'use strict';
const assert=require('node:assert/strict'),fs=require('node:fs'),path=require('node:path');
const {chromium}=require(process.env.LUMA_TEST_PLAYWRIGHT||'playwright-core');
const dir=path.resolve(__dirname,'../src/Hub');
const report=process.env.LUMA_TEST_OUTPUT;
if(report)fs.mkdirSync(report,{recursive:true});
const themes=[
  ['aurora','Aurora','#B7A9FF','#60E6BA','#101117'],
  ['ocean','Abisal','#72BFFF','#5AF2ED','#081521'],
  ['ember','Brasa','#FF956A','#FFD687','#1B1012'],
  ['orchid','Orquídea','#FF94D0','#ADABFF','#1A0E20'],
  ['forest','Bosque','#7CE6A1','#D7F87C','#0B1918'],
  ['solar','Eclipse','#FFDA60','#FF9475','#171513']
].map(([id,name,accent,secondary,background])=>({id,name,accent,secondary,background}));
const bindings=[];
function add(row,names){for(const text of names.split(' '))bindings.push({index:bindings.length,row,title:(row<0?'Mouse · ':'Ctrl + Alt + ')+text,label:text,active:false,steps:[],hint:'Se conserva la función original.'});}
['F1 F2 F3 F4 F5 F6 F7 F8 F9 F10 F11','G5 G6 Izq Der Clic ↑ ↓ ← → G7 G8 G9 DPI+ DPI− G4','Esc F12','1 2 3 4 5 6 7 8 9 0 - = ⌫','Tab Q W E R T Y U I O P [ ]','Caps A S D F G H J K L ; Enter','Shift Z X C V B N M , . / Shift','Ctrl Alt Espacio Alt Ctrl','Inicio Fin','1 2 3','↑ ↓ ← →','F1 F2 F3'].forEach((v,i)=>add(i===1?-1:Math.max(0,i-2),v));
const input={receiver:true,mouseProfile:'g604',keyboard:'Teclado RGB',bindings,actions:{play:'Play / pausa',mic:'Micrófono',switch:'Cambiar app',shot:'Captura'}};
function extras(kind,name,labels){return {id:kind,kind,name,manual:false,labels,colors:labels.map(()=>0x55ffaa),level:95,color:0x55ffaa,paired:true};}
const lights={parts:[],normal:0x55ffaa,extras:[extras(5,'Teclado RGB','Q W E R T Y U I O P A S D F G H J K L'.split(' ')),extras(6,'Mouse RGB',['Logo']),extras(12,'Auriculares',['A'])]};
const files=fs.readFileSync(path.join(dir,'index.html'),'utf8');
for(const m of files.matchAll(/(?:href|src)="(.*?\?v=\d+)"/g)){
  assert.ok(m[1].endsWith('?v=1310'));
  assert.ok(fs.existsSync(path.join(dir,m[1].split('?')[0])));
}
async function run(browser,width,height,access=255){
  const ctx=await browser.newContext({viewport:{width,height},hasTouch:width<760,isMobile:width<760,serviceWorkers:'block',reducedMotion:'reduce'});
  try{
    const page=await ctx.newPage(),errors=[],calls=[];
    let mock66=0;
    page.on('pageerror',e=>errors.push(e.message));page.on('dialog',d=>d.accept());page.setDefaultTimeout(3200);
    const pad={provider:'vigem',identity:'auto',output:'auto',activeOutput:'switch',outputStatus:'ready',family:'switch',canFollow:true,mode:'xbox',override:'auto',profile:'auto',profiles:[{id:'aa88',name:'Carreras'},{id:'ff22',name:'Aventura fantástica con un nombre realmente largo'}],active:'Carreras',connected:true,device:'Manba · Switch',gyro:true,rumble:true,virtualOn:false,triggerL:12,triggerR:15,lt:100,rt:100,left:102,right:112,gyroGain:95};
    let theme={...themes[0],icons:'auto',effective:'xbox'};
    let version=0;
    await page.route('**/*',async r=>{
      const req=r.request(),url=new URL(req.url()),name=url.pathname.slice(1)||'index.html';
      if(url.origin!=='https://luma.test')return r.abort();
      if(req.method()==='GET'){
        if(!/^[a-zA-Z0-9.-]+$/.test(name)||!fs.existsSync(path.join(dir,name)))return r.abort();
        return r.fulfill({path:path.join(dir,name)});
      }
      const value=decodeURIComponent(req.headers()['x-value']||'');
      calls.push([name,value]);let data={};
      if(name==='state')data={inventory66:mock66,lighting66:mock66,access,theme,on:true,rgb:true,media:true,color:0xff88aa,brightness:80,leds:14,mode:1,revision:1,backend:'Local'};
      if(name==='layout')data={revision:1,favorites:[],panels:[]};
      if(name==='pad62'){
        if(value.startsWith('mode:')){pad.override=value.slice(5);pad.mode=pad.override==='auto'?'xbox':pad.override;}
        if(value.startsWith('profile:'))pad.profile=value.slice(8);
        if(value.startsWith('output:'))pad.identity=value.slice(7);
        pad.output=pad.identity==='auto'?'auto':pad.identity==='native'?'switch':pad.mode;
        pad.activeOutput=!pad.connected?'none':pad.xboxForced?'xbox':pad.output==='auto'?'none':pad.output;
        data=pad;
      }
      if(name==='theme62'){
        if(value.startsWith('palette:'))Object.assign(theme,themes.find(s=>s.id===value.slice(8)));
        if(value.startsWith('custom:')){
          const [,a,b]=value.split(':');Object.assign(theme,{id:'custom',accent:'#'+a,secondary:'#'+b});
        }
        if(value.startsWith('icons:'))theme.icons=value.slice(6);
        theme.effective=theme.icons==='auto'?pad.mode:theme.icons;
        data={...theme,palettes:themes};
      }
      if(name==='input52')data=input;
      if(name==='lights52')data=mock66?{...lights,extras:lights.extras.filter(x=>x.kind!==6)}:lights;
      if(name==='inventory')data=[{group:'Entrada',name:'Mando de prueba '+mock66,detail:'Configuración en Windows'}];
      if(name==='stats')data={sampleUtc:++version};
      await r.fulfill({json:data});
    });
    const see=s=>page.locator(s).first().waitFor();
    const click=async t=>page.getByRole('button',{name:t,exact:true}).last().click();
    const check=async name=>{
      await page.evaluate(()=>document.fonts.ready);
      if(report)await page.screenshot({path:path.join(report,name+'-'+width+'.png'),fullPage:true});
      assert.deepEqual(errors,[],name);
      const extra=await page.evaluate(()=>document.documentElement.scrollWidth-innerWidth);
      assert.ok(extra<=1,name+' overflow '+extra);
    };
    await page.goto('https://luma.test/?tab=7');
    if(!access){
      await see('#suite h3');assert.match(await page.locator('#suite').textContent(),/Control remoto/);
      assert.equal(calls.some(([p])=>p==='pad62'),false);
      await page.goto('https://luma.test/?tab=8');await see('#suite h3');
      assert.equal(calls.some(([p])=>p==='theme62'),false);
      assert.deepEqual(errors,[]);return;
    }
    await see('.padArt62');await check('mando');
    assert.equal(await page.locator('.route63 strong').last().textContent(),'Switch físico');
    assert.ok(await page.locator('.pressure62').evaluate(n=>n.scrollWidth<=n.clientWidth));
    pad.mode='custom';pad.order='BYAX';
    await page.waitForFunction(()=>document.querySelector('[data-key="0"]').textContent==='B');
    assert.equal(await page.locator('[data-key="1"]').first().textContent(),'Y');
    pad.connected=false;await see('.illustration62.off62');assert.equal(await page.locator('.pressure62').isVisible(),false);
    await see('.output63[data-state=disconnected]');
    pad.connected=true;
    pad.canFollow=false;
    await click('PlayStation');
    const policy=page.locator('.policy63');
    await see('.policy63 button:disabled');
    assert.equal(await policy.getByText('Seguir modo').isDisabled(),true);
    await see('.permit63:has-text("habilita primero")');
    pad.canFollow=true;
    pad.outputStatus='shared';
    await click('Xbox');
    await see('.output63[data-state=shared]');
    await page.locator('.jumpOutput63').click();
    await see('.policy63 button:enabled:has-text("Seguir modo")');
    await click('Seguir modo');await see('.policy63 button[aria-pressed=true]:has-text("Seguir modo")');
    assert.equal(pad.identity,'follow');
    await click('PlayStation');await see('.route63 strong:has-text("DualShock 4")');
    assert.match(await page.locator('.warn63').textContent(),/Original/);
    assert.match(await page.locator('.dist62 p').textContent(),/entre juegos hasta elegir Auto o cerrar Luma/);
    await check('salida');
    const roster=page.locator('.players64');
    assert.equal(await roster.isVisible(),false);
    pad.players=[
      {slot:2,selected:false,provider:'none',outputStatus:'driver',activeOutput:'none',family:'generic'},
      {slot:1,selected:true,provider:'vibeshine',outputStatus:'shared',activeOutput:'ps',family:'switch',id:'PRIVATE_TEST_ID'},
      {slot:3,selected:false,provider:'vigem',outputStatus:'ready',activeOutput:'xbox',outputNeutral:true,family:'ps'},
      {slot:4,selected:false,provider:'none',outputStatus:'ready',activeOutput:'switch',family:'switch'}
    ];
    await see('.players64 li');
    const entries=roster.locator('li');
    await see('.device62:has-text("Jugador 1")');
    assert.equal(await entries.locator('b').first().textContent(),'J1');
    assert.deepEqual(await entries.locator('strong').allTextContents(),['DualShock 4','Sin confirmar','Xbox 360','Switch físico']);
    assert.deepEqual(await entries.locator('span').allTextContents(),['Dos entradas','Sin controlador','En pausa','Física']);
    assert.equal(await entries.locator('small').count(),1);
    assert.doesNotMatch(await roster.textContent(),/PRIVATE_TEST_ID/);
    assert.match(await roster.textContent(),/calibración/);
    await roster.evaluate(el=>el.scrollIntoView({block:'center',behavior:'instant'}));
    await check('jugadores');
    if(report)await page.screenshot({path:path.join(report,'equipo-'+width+'.png')});
    assert.equal(await page.locator('.filter65').isVisible(),false);
    pad.hideStatus='restart';pad.hidden=false;pad.compatibleHide=true;
    await see('.filter65[data-confirmed=no] :has-text("Reinicia Windows")');
    await check('reinicio');
    pad.hideStatus='ready';
    await see('.filter65[data-confirmed=no] :has-text("puede estar visible")');
    pad.outputStatus='ready';pad.hidden=true;
    Object.assign(pad.players[1],{hidden:true,compatibleHide:true,outputStatus:'ready'});
    Object.assign(pad.players[2],{hidden:true,compatibleHide:true});
    await see('.filter65[data-confirmed=yes] :has-text("HidHide")');
    await see('.outputTop63 span:has-text("Entrada única")');
    assert.deepEqual(await entries.locator('span').allTextContents(),['Entrada única','Sin controlador','En pausa','Física']);
    assert.equal(await entries.locator('small:has-text("Entrada única")').count(),1);
    assert.equal(await page.locator('.warn63').isVisible(),false);
    await page.locator('.route63').evaluate(el=>el.scrollIntoView({block:'start',behavior:'instant'}));
    await check('filtro');
    if(report)await page.screenshot({path:path.join(report,'individual-'+width+'.png')});
    pad.hideStatus='steam';
    await see('.filter65[data-confirmed=no] small:has-text("steam.exe")');
    assert.equal(await page.locator('.outputTop63 span').textContent(),'Revisa Steam');
    assert.doesNotMatch(await roster.textContent(),/Entrada única/);
    assert.equal(await entries.locator('span').first().textContent(),'Revisa Steam');
    await check('excepcion-steam');
    pad.hideStatus='ready';
    await see('.filter65[data-confirmed=yes]');
    // The PC supplies stable player numbers, including gaps left by other players.
    const originalPlayers=pad.players;
    pad.players=[{...originalPlayers[3],selected:true},originalPlayers[0]];
    await see('.device62:has-text("Jugador 4")');
    assert.deepEqual(await entries.locator('b').allTextContents(),['J2','J4']);
    assert.equal(await roster.locator('li[aria-current=true] b').textContent(),'J4');
    pad.players=pad.players.slice(0,1);
    await roster.waitFor({state:'hidden'});
    assert.match(await page.locator('.device62').textContent(),/Jugador 4/);
    pad.players=[...originalPlayers,{slot:7,provider:'vigem',outputStatus:'ready',activeOutput:'ps',hidden:true}];
    await see('.players64 li:has-text("J7")');
    assert.equal(await page.locator('.capacity132').isVisible(),false);
    await click('Xbox');
    await see('.capacity132:has-text("DualShock 4")');
    assert.equal(await entries.locator('strong').last().textContent(),'DualShock 4');
    await check('cinco-mandos');
    pad.xboxForced=true;
    await see('.capacity132:has-text("La app Xbox")');
    assert.doesNotMatch(await page.locator('.capacity132').textContent(),/DualShock/);
    pad.xboxForced=false;pad.players=originalPlayers;
    await click('PlayStation');await see('.route63 strong:has-text("DualShock 4")');
    assert.equal(await page.locator('.capacity132').isVisible(),false);
    pad.outputStatus='shared';
    await see('.filter65[data-confirmed=no]');
    pad.hidden=false;
    for(const [code,message] of [['waiting','comprobando'],['missing','no está disponible'],['off','desactivado'],['error','no pudo'],['conflict','reglas']]){
      pad.hideStatus=code;
      await see('.filter65 small:has-text("'+message+'")');
    }
    pad.players[0]={...pad.players[0],provider:'vibeshine',outputStatus:'ready',activeOutput:'xbox'};
    await see('.players64 li:has-text("Xbox Series")');
    pad.players=pad.players.slice(0,1);
    await roster.waitFor({state:'hidden'});
    assert.equal(await entries.count(),0);
    assert.deepEqual(await page.locator('.route63 strong').allTextContents(),['DualShock 4','DualShock 4']);
    pad.xboxForced=true;
    await click('Original');await see('.forced63');
    await see('.policy63 button[aria-pressed=true]:has-text("Original")');
    assert.equal(pad.identity,'native');
    assert.deepEqual(await page.locator('.route63 strong').allTextContents(),['Xbox 360','Xbox 360']);
    assert.match(await page.locator('.warn63').textContent(),/sal de la app Xbox/);
    await click('Seguir modo');await see('.policy63 button[aria-pressed=true]:has-text("Seguir modo")');
    assert.equal(pad.identity,'follow');
    assert.match(await page.locator('.forced63').textContent(),/al salir/);
    for(const [provider,title] of [['vibeshine','Xbox Series'],['none','Xbox · XInput'],['vigem','Xbox 360']]){
      pad.provider=provider;
      await page.waitForFunction(name=>document.querySelector('.forced63').textContent.includes(name),title);
      assert.deepEqual(await page.locator('.route63 strong').allTextContents(),[title,title]);
      assert.doesNotMatch(await page.locator('.route63').textContent(),/HidHide|ViGEm|VibeShine/i);
      assert.doesNotMatch(await page.locator('.forced63').textContent(),/HidHide|ViGEm|VibeShine/i);
    }
    await check('xbox-app');
    pad.xboxForced=false;pad.provider='vibeshine';pad.outputNeutral=true;
    await page.locator('.forced63').waitFor({state:'hidden'});
    await see('.output63 .permit63:has-text("virtual en pausa")');
    pad.outputNeutral=false;
    assert.deepEqual(await page.locator('.route63 strong').allTextContents(),['DualShock 4','DualShock 4']);
    pad.outputStatus='ready';
    pad.family='ps';pad.provider='none';
    await see('.route63 strong:has-text("PlayStation físico")');
    pad.provider='vibeshine';
    pad.family='generic';
    await click('Original');await see('.policy63 button[aria-pressed=true]:has-text("Original")');
    await see('.route63 strong:has-text("Genérico físico")');
    assert.match(await page.locator('.hint63').textContent(),/Nintendo/);
    await click('Auto');await see('.policy63 button[aria-pressed=true]:has-text("Auto")');
    assert.equal(pad.identity,'auto');
    for(const status of ['hide-required','missing','driver','unavailable','waiting']){
      pad.outputStatus=status;
      await click(status==='missing'||status==='unavailable'?'PlayStation':'Xbox');
      await see('.output63[data-state="'+status+'"]');
      assert.ok((await page.locator('.warn63').textContent()).length>0);
    }
    pad.outputStatus='ready';
    pad.family='switch';
    await click('Original');await see('.route63 strong:has-text("Switch físico")');
    assert.equal(await page.locator('.filter65').isVisible(),false);
    assert.ok(!(await page.locator('.hint63').textContent()).includes('Nintendo'));
    await click('Auto');await see('.policy63 button[aria-pressed=true]:has-text("Auto")');
    for(const [name,mode] of [['Nintendo','switch'],['PlayStation','ps'],['Xbox','xbox'],['Auto · Usar el perfil','auto']]){
      await click(name);await see('.space62 button[aria-pressed=true]:has-text("'+name+'")');
      assert.equal(pad.override,mode);
    }
    await page.locator('.space62 button.pick52').click();
    await page.locator('.query52').fill('fantastica');
    await page.locator('.result52').first().click();
    await see('.space62 button.pick52:has-text("Aventura")');assert.equal(pad.profile,'ff22');
    assert.match(await page.locator('.profile62 p').first().textContent(),/entre juegos hasta elegir Auto o cerrar Luma/);
    await check('perfil');
    await click('Apariencia');await see('.palettes62 button');
    await click('Abisal');await see('.palettes62 [data-id="ocean"][aria-pressed=true]');
    await click('PlayStation');await see('.space62 button[aria-pressed=true]:has-text("PlayStation")');
    assert.equal(await page.locator('.sample62 b').first().textContent(),'✕');
    await check('tema');
    assert.ok(await page.locator('.custom62 input').first().evaluate(el=>el.getBoundingClientRect().width>=24&&getComputedStyle(el).padding==='0px'));
    await page.locator('.custom62 input').first().fill('#ffaa11');await click('Aplicar');
    await see('.preview62 small:has-text("Personalizada")');assert.equal(theme.accent,'#ffaa11');
    await click('Sincronizar con el mando');await see('.auto62[aria-pressed=true]');assert.equal(theme.icons,'auto');
    await page.locator('.device511').click();await click('Teclado');
    await see('.board53');await check('teclado');
    await page.locator('.stage53 button').first().click();await click('Captura');
    await click('＋ Añadir paso');await click('Quitar paso 2');
    assert.equal(await page.locator('.step62').count(),1);
    await click('Iluminación');await see('.keyboard52');await check('teclado-rgb');
    await click('Mouse');await see('.mouse58');await check('mouse');
    await click('Iluminación');await see('.map52 svg');
    if(width===390){
      await click('Inventario');await see('dialog.inventory511 strong:has-text("Mando de prueba 0")');
      await page.locator('dialog.inventory511 summary').click();mock66++;
      await page.waitForFunction(()=>document.querySelector('dialog.inventory511 strong')?.textContent==='Mando de prueba 1',null,{timeout:7000});
      assert.equal(await page.locator('dialog.inventory511 details[open]').count(),0);
      await click('Cerrar');await see('.mouse58');
      assert.equal(await page.locator('.sub62 button:has-text("Iluminación")').count(),0);
      await see('.hub52 [role=status]:has-text("Solo configuración")');
      await check('configuracion-sin-rgb');
    }
    await click('Gabinete');await click('Otras luces');await see('.leds52');
    await click('Más');await see('.jumps62');
    await page.locator('.more42 input').fill('mando');await see('.jumps62 button:visible');
    await page.locator('.jumps62 button:visible').first().click();await see('.padArt62');
    await check('final');
    console.log('PASS',width+'x'+height,'Mando, salidas, selector, colores, símbolos, Teclado, Mouse, otras luces, búsqueda');
  }finally{await ctx.close();}
}
(async()=>{
  const executablePath=process.env.LUMA_TEST_EDGE||path.join(process.env['ProgramFiles(x86)'],'Microsoft/Edge/Application/msedge.exe');
  const browser=await chromium.launch({headless:true,executablePath,args:['--no-first-run','--disable-gpu']});
  try{
    await run(browser,390,844,0);console.log('PASS permisos');
    for(const [w,h] of [[390,844],[320,680],[1040,768]])await run(browser,w,h);
  }finally{await browser.close();}
})().catch(e=>{console.error(e);process.exitCode=1;});
