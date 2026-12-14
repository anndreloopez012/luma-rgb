'use strict';
// No listeners, adapters or UDP datagrams. All addresses and requests are fixtures.
const assert = require('node:assert/strict');
const {EventEmitter} = require('node:events');
const {randomBytes} = require('node:crypto');
const {config, handler, sendMagic, validAdapter} = require('./relay.cjs');
const sample = {address:'192.168.8.2',origin:'https://192.168.8.7:8787',mac:'02:AB:34:00:11:67'};
const secret = randomBytes(32).toString('base64url');
const settings = config(sample,secret);
const adapter = {internal:false,address:sample.address,netmask:'255.255.255.0'};
const interfaces = () => ({ethernet:[adapter]});
const url = '/luma/wake/' + secret;
const base = {
  method:'POST',url,
  socket:{encrypted:true,localAddress:sample.address,remoteAddress:'192.168.8.15'},
  headers:{host:'192.168.8.2:8790',origin:sample.origin,'content-length':'0'},
  headersDistinct:{host:['192.168.8.2:8790'],origin:[sample.origin]}
};
let checks = 0;
function rejected(input,key=secret) {
  assert.throws(() => config({...sample,...input},key)); checks++;
}
for (const ip of ['127.0.0.1','0.0.0.0','2001:db8::1','8.8.8.8','192.168.8.255','192.168.8.0','192.168.8.7','192.168.9.2','192.168.08.1'])
  rejected({address:ip});
for (const origin of ['*','https://192.168.8.2:8787','https://192.168.8.7:8787/','http://192.168.8.1:8787','https://192.168.8.7:8790','https://user@192.168.8.7:8787'])
  rejected({origin});
for (const mac of ['00:00:00:00:00:00','FF:FF:FF:FF:FF:FF','01:00:00:00:00:00','12:34:56','01-02-03-04-01-04'])
  rejected({mac});
for (const key of ['','x'.repeat(43),secret.slice(1),secret+'=',secret.slice(0,42)+'/']) rejected({},key);
for (const network of ['10.7.5','172.16.5','172.31.40','192.168.3']) {
  const c = config({...sample,address:network+'.2',origin:'https://'+network+'.7:8787'},secret);
  assert.equal(c.broadcast,network+'.255');checks++;
}
for (const entry of [{internal:true},{netmask:'255.255.0.0'},{address:'192.168.9.1'}]) {
  assert.equal(validAdapter(sample.address,{x:[{...adapter,...entry}]}),false);checks++;
}

async function run() {
  let time=0, sends=0, online=true, result=true;
  const route = handler(settings,async c => {
    assert.equal(c,settings); sends++;
    if (result === 'error') throw Error('internal failure');
    return result;
  },()=>time,()=>online ? interfaces() : {});
  async function check(expected,changes={},headers={},expose=true) {
    const request={...base,...changes,headers:{...base.headers,...headers}};
    let status,output,body;
    await route(request,{writeHead(code,h){status=code;output=h;},end(b){body=b;}});
    assert.equal(status,expected);
    assert.equal(output['Access-Control-Allow-Origin'],expose ? sample.origin : undefined);
    assert.equal(output['Access-Control-Allow-Credentials'],undefined);
    assert.equal(output['Referrer-Policy'],'no-referrer');
    assert.equal(output['Cache-Control'],'no-store');
    assert.equal(JSON.stringify(output).includes(secret),false);
    assert.equal(body,expected===204 ? undefined : JSON.stringify({sent:expected===200}));
    if (expected===429) assert.equal(output['Retry-After'],'10');
    checks++;
    return output;
  }
  for(const origin of [null,'null','https://example.com','http://192.168.8.7:8787'])
    await check(403,{},{origin},false);
  await check(403,{},{host:'localhost:8790'},false);
  await check(403,{headersDistinct:{...base.headersDistinct,host:['one','two']}},{},false);
  await check(403,{headersDistinct:{...base.headersDistinct,origin:['one','two']}},{},false);
  for(const diff of [{encrypted:false},{localAddress:'0.0.0.0'},{remoteAddress:'192.168.9.2'},{remoteAddress:'10.2.1.8'}])
    await check(403,{socket:{...base.socket,...diff}},{},false);
  for (const method of ['GET','PUT','HEAD','DELETE']) await check(405,{method});
  for (const header of ['authorization','cookie','proxy-authorization','referer','content-length','transfer-encoding','expect','upgrade'])
    await check(400,{},{[header]:'1'});
  for (const value of [url+'?q=1',url+'/',url.slice(1),url.slice(0,-1)+'!',url.slice(0,-2)+'**','/'])
    await check(404,{url:value});
  const opts={'access-control-request-method':'POST','access-control-request-private-network':'true'};
  const cors=await check(204,{method:'OPTIONS'},opts);
  assert.equal(cors['Access-Control-Allow-Private-Network'],'true');
  assert.equal(cors['Access-Control-Allow-Methods'],'POST');
  await check(403,{method:'OPTIONS'},{...opts,'access-control-request-headers':'authorization'});
  await check(403,{method:'OPTIONS'},{...opts,'access-control-request-method':'DELETE'});
  assert.equal(sends,0);
  await Promise.all([check(200),check(429)]);
  assert.equal(sends,1);
  time+=10000;
  online=false;
  await check(503);
  assert.equal(sends,1);
  time+=10000;
  online=true;
  result=false;
  await check(503);
  time+=10000;
  result='error';
  await check(503);
  assert.equal(sends,3);
  for (const mode of ['ok','bind','adapter','rejected','short']) {
    const sock=new EventEmitter();
    let closed=0, flag=false, attempted=0, bound, args;
    sock.close=()=>closed++;
    sock.bind=(options,done)=>{
      bound=options;
      if(mode==='bind') return sock.emit('error',Error('bind failed'));
      done();
    };
    sock.setBroadcast=v=>{if(mode==='adapter')throw Error('adapter unavailable');flag=v;};
    sock.send=(message,port,address,done)=>{
      args={message,port,address};attempted++;
      done(mode==='rejected'?Error('rejected'):null,mode==='short'?1:message.length);
    };
    const ok=await sendMagic(settings,type=>{assert.equal(type,'udp4');return sock;});
    assert.equal(ok,mode==='ok'); assert.equal(closed,1);
    assert.deepEqual(bound,{address:sample.address,port:0,exclusive:true});
    assert.equal(attempted,['bind','adapter'].includes(mode)?0:1);
    if (attempted) {
      assert.equal(flag,true);assert.equal(args.port,9);
      assert.equal(args.address,'192.168.8.255');
      assert.equal(args.message.toString('hex'),'ff'.repeat(6)+'02ab34001167'.repeat(16));
    }
    checks++;
  }
  console.log('PASS Luma Relay · '+checks+' isolated cases · HTTPS policy, CORS, cooldown, packet and OS errors');
}
run().catch(e=>{console.error(e.message);process.exitCode=1;});
