// node tests/native/Hub175.cjs. Exercise the shipped consumers and worker
// without sockets, a real pairing, browser cache or native app.
'use strict';
const fs=require('node:fs'),path=require('node:path'),vm=require('node:vm');
const assert=require('node:assert/strict');
const read=file=>fs.readFileSync(path.join(__dirname,'../../src/Hub',file),'utf8');
const suite=read('suite.js');
function snippet(a,b){
  const start=suite.indexOf(a),end=suite.indexOf(b,start);
  assert.ok(start>=0&&end>start);
  return suite.slice(start,end);
}
function controls(){
  const changed=[],known71=new Set(['before']),aliases152=new Map([['key','value']]);
  const alert71={hidden:false,replaceChildren(){this.cleaned=true;}};
  const speaker={textContent:'Avisos · 1',classList:{toggle(){}}};
  const context={known71,aliases152,alert71,page:3,clearTimeout,
    tick:null,el:()=>({textContent:''}),active152:{name:'Owner'},eraseArt102(){context.cleared=true;},stop5(){context.stopped=true;},
    view:{querySelector:()=>({dispatchEvent:e=>changed.push(e.detail)})},
    document:{querySelectorAll:key=>key.includes('alertCount71')?[speaker]:[],querySelector:()=>null},
    CustomEvent:class {constructor(type,options){this.type=type;this.detail=options.detail;}},
    feed71:[{title:'Player one'}],hideAlert71:null,named152:[],unread71:1,eventBase71:true,
    activity100:['old'],stream100:{},stale100:false,silence71:true};
  const sync=vm.runInNewContext(snippet('  let issued175','  function feedButton71')+';syncShelf175',context);
  const snapshot=(id,v)=>({profile175:id.repeat(32),revision175:v});
  assert.ok(sync(snapshot('a',2),1,'library'));
  assert.ok(sync(snapshot('a',3),3,'events'));
  assert.equal(sync(snapshot('a',2),2,'library'),false);
  assert.equal(context.unread71,1);
  assert.deepEqual(changed,[]);
  assert.ok(sync(snapshot('b',4),5,'events'));
  assert.equal(context.feed71.length,0);assert.equal(context.unread71,0);
  assert.equal(speaker.textContent,'Avisos');
  assert.equal(context.activity100.length,0);assert.ok(alert71.cleaned&&alert71.hidden);
  assert.equal(aliases152.size,0);assert.equal(known71.size,0);
  assert.equal(context.active152,null);assert.ok(context.cleared&&context.stopped);
  assert.ok(context.silence71);assert.equal(context.eventBase71,false);
  assert.ok(sync(snapshot('c',5),7,'library'));
  assert.equal(sync(snapshot('a',3),4,'events'),false);
  assert.equal(sync(snapshot('b',4),6,'library'),false);
  assert.deepEqual(changed,['events','library']);
  assert.ok(sync(snapshot('c',6),8,'events'));
  assert.ok(sync(snapshot('c',6),9,'library'));
  assert.equal(sync({},10,'events'),false);
  assert.equal(sync(snapshot('z',7),11,'events'),false);
  assert.equal(sync(snapshot('d',0),12,'events'),false);
  assert.deepEqual(changed,['events','library']);
  const receive=vm.runInNewContext(snippet('  function receive175','  function syncShelf175')+';receive175');
  assert.equal(receive(null,{events:[]},1).revision,0);
  const idle={...snapshot('a',9),command179:'b'.repeat(32)};
  const ingame={...idle,command179:'c'.repeat(32)};
  const live=receive(receive(null,idle,1),ingame,3);
  assert.equal(live.command,ingame.command179);
  assert.equal(receive(live,idle,2),null);
  assert.equal(receive(live,snapshot('a',10),4),null);
  assert.equal(receive(live,{...idle,command179:'bad'},5),null);
  assert.equal(receive(live,{...ingame,revision175:10},6).command,ingame.command179);
  assert.ok(receive(live,{...idle,command179:'d'.repeat(32)},7));
  console.log('PASS paired session rotation, stale responses, mute preservation, legacy Hub');
}
async function background(){
  const resume=new EventEmitter(),calls=[];
  function EventEmitter(){this.addEventListener=(name,cb)=>this[name]=cb;}
  const ctx={resume,card:{isConnected:true},sorting:false,paused:false,can:()=>true,playing:'',
    queue127:()=>false,session127:()=>{},reload:async x=>calls.push(x)};
  const a=snippet('    let revision175=0','    const emulator=x=>');
  const update=vm.runInNewContext(a+';(value=>revision175=value)',ctx);
  update(43);
  const poll=async revision175=>{
    resume.activity127({detail:{playing127:'',revision175,transfers:[]}});
    await new Promise(resolve=>setImmediate(resolve));
  };
  await poll(43);assert.equal(calls.length,0);
  await poll(44);assert.deepEqual(calls,[true]);update(44);
  ctx.sorting=true;await poll(45);assert.equal(calls.length,1);
  ctx.sorting=false;await poll(45);assert.equal(calls.length,2);
  ctx.card.isConnected=false;await poll(46);assert.equal(calls.length,2);
  console.log('PASS delayed progress, no idle reload, active sorting and detached view protected');
}
function modal(){
  const document={activeElement:null};
  function node(parent,tag,textContent='',kind=''){
    const element={kind,tag,textContent,children:[],style:{setProperty(){}},dataset:{},
      contains:x=>element.children.includes(x),focus(){document.activeElement=element;},
      replaceChildren(){element.children=[];},setAttribute(k,v){element[k]=v;},
      addEventListener(k,fn){element[k]=fn;}};
    parent?.children.push(element);return element;
  }
  const dialog=node(null,'dialog');
  const context={can:()=>true,paused:false,pollFeed71(){},noticeLog100(){},node,document,
    consoleSheet100:()=>dialog,button(parent,text,fn,kind){
      const item=node(parent,'button',text,kind);item.click=fn;return item;
    }};
  const show=vm.runInNewContext(snippet('  const achievements100=','  function streamSheet100')+';trophy100',context);
  const item=unlocked=>({name:'Anillo',id:'one',unlocked,total:8});
  show([item(1)],()=>{});
  const [hero,tabs,list]=dialog.children;
  assert.equal(hero.children[0].textContent,'12 %');
  tabs.children[1].click();list.children[0].focus();list.scrollTop=29;
  dialog.games175({detail:[item(3)]});
  assert.equal(hero.children[0].textContent,'37 %');
  assert.equal(list.children[0].children[1].textContent,'3/8');
  assert.equal(list.scrollTop,29);assert.equal(document.activeElement,list.children[0]);
  dialog.games175({detail:[item(8)]});
  assert.equal(hero.children[0].textContent,'100 %');
  assert.equal(list.children[0].tag,'p');
  tabs.children[2].click();assert.equal(list.children[0].kind,'trophy100');
  console.log('PASS open trophy panel, live totals, filter, scroll and keyboard focus');
}
async function worker(){
  const handlers={},origin='https://example.invalid';
  const shell=read('sw.js'),cacheName=/const cacheName='([^']+)'/.exec(shell)[1];
  assert.ok(read('wake120.js').includes("'"+cacheName+"'"));
  const data=new Map([['luma-shell-1600',new Map()],['other-app',new Map()]]);
  const self={location:{origin},addEventListener:(name,fn)=>handlers[name]=fn,
    skipWaiting:async()=>{},clients:{claim:async()=>{}}};
  const caches={keys:async()=>Array.from(data.keys()),delete:async key=>data.delete(key),
    open:async name=>{
      if(!data.has(name))data.set(name,new Map());
      const slots=data.get(name);
      return {match:async url=>slots.get(url),add:async req=>{
        assert.equal(req.options.credentials,'omit');assert.equal(req.options.cache,'reload');
        const name=req.url.split('?')[0];
        assert.ok(!['/events','/library','/session','/state'].includes(name));
        slots.set(req.url,name==='/jsQR.js'?'test':read(name==='/'?'index.html':name.slice(1)));
      }};
    }};
  vm.runInNewContext(shell,{self,caches,URL,Request:class {constructor(url,options){Object.assign(this,{url,options});}}});
  for(const phase of ['install','activate'])await handlers[phase]({waitUntil:p=>p});
  assert.ok(data.has('other-app'));assert.ok(!data.has('luma-shell-1600'));
  const files=data.get(cacheName);
  for(const [,asset] of files.get('/').matchAll(/(?:href|src)="(\/[^"]+\?v=\d+)"/g))assert.ok(files.has(asset),asset);
  const scripted=files.get('/suite.js?v=1600');
  assert.equal(scripted,suite);
  for(const url of ['/events','/library','/state','/pad','/?ticket=demo']){
    handlers.fetch({request:{method:'GET',url:origin+url},respondWith:()=>assert.fail(url)});
  }
  console.log('PASS cache upgrade, '+files.size+' public assets, no paired data cached, wake policy aligned');
}
(async()=>{controls();await background();modal();await worker();})().catch(e=>{console.error(e);process.exitCode=1;});
