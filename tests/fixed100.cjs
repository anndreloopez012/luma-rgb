// Tests a paired Hub fixture against an intercepted origin, never the PC.
'use strict';
const assert=require('node:assert/strict'),fs=require('node:fs'),path=require('node:path');
const {chromium}=require(process.env.LUMA_TEST_PLAYWRIGHT||'playwright-core');
const dir=path.resolve(__dirname,'../src/Hub'),origin='https://luma.test',report=process.env.LUMA_TEST_OUTPUT;
if(report)fs.mkdirSync(report,{recursive:true});
async function review(browser,width,height){
  const ctx=await browser.newContext({viewport:{width,height},hasTouch:true,isMobile:true,serviceWorkers:'block',reducedMotion:'reduce'});
  try{
    const page=await ctx.newPage(),errors=[],calls=[];
    const large=width===320||width>500;
    const panels=[{name:'home',rows:large?6:3,cols:large?5:3,keys:[
      {id:'play',title:'Música',tone:0},{id:'toggle',title:'Luces',tone:1,metric:'brightness'},
      {id:'monitor',title:'GPU',tone:4,metric:'gpu'},{id:'monitor',title:'CPU',tone:2,metric:'cpu'},
      {id:'keyboard',title:'Teclado',tone:4},{id:'mute',title:'Discord',tone:0},{id:'desktop',title:'Escritorio',tone:2},
      {id:'mix',title:'Mezclador',tone:1},{id:'games',title:'Juegos',tone:5}
    ],pageNames:['Escritorio','Juego']},{name:'Simulador',rows:2,cols:2,keys:[]}];
    const state={access:255,inventory66:1,lighting66:1,deckScope:'fixture_user_x',on:true,rgb:true,media:true,color:0x228855,brightness:65,leds:14,mode:2,game:true,revision:1,backend:'Prueba',consoleName:'Playnite'};
    const layout={revision:1,favorites:[],panels};
    page.setDefaultTimeout(4000);page.on('pageerror',e=>errors.push(e.message));
    await page.route('**/*',async route=>{
      const req=route.request(),url=new URL(req.url()),name=url.pathname.slice(1)||'index.html';
      if(url.origin!==origin)return route.abort();
      if(req.method()==='GET'){
        if(!/^[a-zA-Z0-9.-]+$/.test(name)||!fs.existsSync(path.join(dir,name)))return route.abort();
        return route.fulfill({path:path.join(dir,name)});
      }
      const v=decodeURIComponent(req.headers()['x-value']||'');calls.push([name,v]);
      const data={state,layout,events:{events:[]},stats:{title:'Demo',sampleUtc:Date.now(),gpu:60,cpu:30},
        wake:{ready:true,state:'Disponible',address:'192.168.1.8',mac:'02:01:02:03:04:05',broadcast:'192.168.1.255'}};
      return route.fulfill({json:data[name]||{}});
    });
    const press=text=>page.getByRole('button',{name:text,exact:true}).last().tap();
    const check=async name=>{
      await page.waitForTimeout(120);
      if(report)await page.screenshot({path:path.join(report,name+'-'+width+'x'+height+'.png')});
      const problems=await page.evaluate(()=>{
        const w=innerWidth,h=innerHeight,doc=document.documentElement;
        const issues=doc.scrollHeight>h+1||doc.scrollWidth>w+1?['document '+doc.scrollWidth+'x'+doc.scrollHeight]:[];
        for(const b of document.querySelectorAll('#suite button,#nav button,#suite textarea,.surface51,#suite input,#suite .speed51')){
          const {top,left,bottom,right,width,height}=b.getBoundingClientRect();
          if(!width||!height)continue;
          if(b.closest('.saveBar60,.kbrow,.click51,.switch51,.deckSettings')&&(b.scrollWidth>b.clientWidth+1||b.scrollHeight>b.clientHeight+1))issues.push(['cut',b.textContent]);
          const middle=document.elementFromPoint(left+width/2,top+height/2);
          if(top<-.5||left<-.5||bottom>h+.5||right>w+.5||(!b.contains(middle)&&!middle?.contains(b)))
            issues.push([b.className,b.textContent.slice(0,18),Math.round(top),Math.round(left),Math.round(bottom),Math.round(right)]);
        }
        return issues;
      });
      if(problems.length)errors.push([name,problems.slice(0,6)]);
    };
    await page.goto(origin+'/?tab=2');
    await page.locator('.wake51').waitFor();
    assert.equal(await page.locator('.deckBar,.historyLink60').count(),0);
    await check('panel');
    await press('Página siguiente');await check('segunda');await press('Página anterior');
    await press('Elegir panel · Mi Deck');await press('Cerrar');await press('Editar');await check('editar');
    if(width===390||width===844){
      const key=page.locator('.design52 .padKey[data-slot="0"]');
      const grip=await key.locator('[data-edge=se]').boundingBox();
      const rect=await key.boundingBox();
      await page.mouse.move(grip.x+grip.width/2,grip.y+grip.height/2);
      await page.mouse.down();await page.mouse.move(grip.x+grip.width/2+rect.width,grip.y+grip.height/2,{steps:4});
      await page.locator('.draw59.target59').waitFor();await page.mouse.up();
      await page.locator('.design52 .padKey[data-slot="0"].wide58').waitFor();
      await check('redimensionado');await press('Deshacer');
      const x=rect.x+rect.width/2,y=rect.y+rect.height/2;
      await page.mouse.move(x,y);await page.mouse.down();await page.mouse.move(x+rect.width,y,{steps:4});
      await page.locator('.draw59.target59').waitFor();await page.mouse.up();
      await page.locator('.design52 .padKey[data-slot="1"]:has-text("Música")').waitFor();
      await press('Deshacer');
    }
    await press('Cancelar');
    await press('Control');await check('mouse');
    assert.equal(await page.locator('.remote51 button:has-text("Activar"),.remote51 button:has-text("Detener")').count(),0);
    await press('Izquierdo');await press('Derecho');await press('Central');
    await page.locator('.surface51').tap();
    const pad=await page.locator('.surface51').boundingBox();
    await page.mouse.move(pad.x+45,pad.y+50);await page.mouse.down();
    await page.mouse.move(pad.x+72,pad.y+42);await page.mouse.up();
    await press('Teclado');await check('teclado-directo');await press('a');
    await press('Navegar');await check('navegar');await press('Inicio');
    await press('Texto');await page.locator('.compose51 textarea').fill('Luma ñ');await check('texto');
    // Chromium can resize the layout viewport when the system keyboard opens.
    // Check the remaining space, especially on small landscape phones.
    if(width===568||width===844||width===320){
      const usableHeight=width===568?158:width===844?190:230;
      await page.setViewportSize({width,height:usableHeight});
      await check('texto-con-teclado');
      const editor=await page.locator('.compose51 textarea').boundingBox();
      const hint=await page.locator('.compose51 p').boundingBox();
      assert.ok(editor.y+editor.height<=hint.y,'El área de texto tapa la ayuda');
      assert.ok(editor.height>=32,'Área de texto demasiado baja con el teclado visible');
    }
    await press('Enviar a PC');await page.waitForTimeout(100);
    await page.setViewportSize({width,height});
    const sent=calls.filter(([name])=>name==='mouse').map(([,v])=>v);
    assert.equal(calls.some(([name,v])=>name==='type'&&v==='Luma ñ'),true);
    assert.equal(calls.some(([name])=>name==='arm'),false);
    for(const command of ['right','middle','key-0-u97','key-0-v36'])assert.ok(sent.includes(command),sent.join('/'));
    assert.equal(sent.filter(x=>x==='left').length,2);
    assert.equal(sent.some(x=>/^\d+,-\d+$/.test(x)),true);
    state.access&=~64;await page.evaluate(()=>refresh());
    await page.locator('#suite h3:has-text("Control remoto")').waitFor();
    assert.equal(await page.locator('.surface51,.inline51,.compose51').count(),0);
    assert.deepEqual(errors,[],width+'x'+height+' '+JSON.stringify(errors));
    console.log('PASS',width+'x'+height,'Deck, editor, Control directo, toques, revocación y pantallas fijas');
  }finally{await ctx.close();}
}
(async()=>{
  const executablePath=process.env.LUMA_TEST_EDGE||path.join(process.env['ProgramFiles(x86)'],'Microsoft/Edge/Application/msedge.exe');
  const browser=await chromium.launch({headless:true,executablePath,args:['--no-first-run','--disable-gpu']});
  try{for(const [w,h] of [[390,844],[320,568],[844,390],[1040,768],[568,320]])await review(browser,w,h);}
  finally{await browser.close();}
})().catch(e=>{console.error(e);process.exitCode=1;});
