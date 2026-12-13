// Run with node tests/Deck58.cjs. No browser, network or paired device needed.
const fs=require('node:fs');
const assert=require('node:assert/strict');
const vm=require('node:vm');
const path=require('node:path');
const src=fs.readFileSync(path.join(__dirname,'../src/Hub/suite.js'),'utf8');
const fn=src.slice(src.indexOf('  function slots58('),src.indexOf('  async function editKey'));
const {slots58,anchor58,arrange58,project59}=vm.runInNewContext(fn+';({slots58,anchor58,arrange58,project59})');
let tests=0;
for(let cols=2;cols<=5;cols++)for(let rows=2;rows<=6;rows++){
  const count=cols*rows;
  const keys=Array.from({length:count},(_,i)=>({id:'key'+i,badge:'XX',steps:['abc','def']}));
  const p={cols,rows,keys};
  const reference=JSON.stringify(p);
  for(let w=1;w<=cols;w++)for(let h=1;h<=rows;h++)for(let i=0;i<count;i++){
    const widget={...keys[i],wide:w,tall:h,metric:'gpu'};
    const anchor=anchor58(p,i,w,h);
    const packed=arrange58(p,i,anchor,widget);
    assert.equal(packed[anchor],widget);
    assert.equal(packed.length,count+w*h-1);
    const rearranged=arrange58({...p,keys:packed},anchor,0,widget);
    assert.equal(rearranged[0],widget);
    const occupied=new Set();
    for(const [j,key] of rearranged.entries()){
      if(!key)continue;
      for(const q of slots58(p,j,key)){assert(!occupied.has(q));occupied.add(q);}
    }
    assert.equal(occupied.size,count+w*h-1);
    assert.equal(new Set(rearranged.filter(Boolean).map(k=>k.id)).size,count);
    assert.equal(JSON.stringify(p),reference);
    tests++;
  }
}
const p={cols:3,rows:4,keys:Array.from({length:90},(_,id)=>({id}))};
assert.equal(arrange58(p,3,1,{wide:2,tall:2}),null);
assert.equal(slots58(p,89,{tall:2}),null);
assert.equal(arrange58({...p,keys:[{wide:4}]}),null);
console.log(tests+' resize and move scenarios passed, including page borders.');

let edges=0;
for(let cols=2;cols<=5;cols++)for(let rows=2;rows<=6;rows++){
  const n=cols*rows;
  const keys=Array.from({length:2*n},(_,i)=>({id:'id'+i,hold:'play',metric:'cpu',steps:['mic','mute']}));
  const grid={cols,rows,keys};
  const before=JSON.stringify(grid);
  for(const edge of ['nw','ne','sw','se',''])for(let i=n;i<2*n;i++){
    for(const [dx,dy] of [[-6,-6],[6,-6],[-6,6],[6,6],[0,0]]){
      const plan=project59(grid,i,edge,dx,dy);
      assert.ok(plan.keys);
      assert.equal(Math.floor(plan.at/n),1);
      assert.equal(plan.keys[plan.at].id,keys[i].id);
      assert.equal(plan.keys[plan.at].hold,'play');
      assert.equal(plan.keys.filter(Boolean).length,keys.length);
      if(edge){
        const x=i%cols,y=Math.floor((i-n)/cols);
        assert.equal(edge.includes('w')?plan.x+plan.w-1:plan.x,x);
        assert.equal(edge.includes('n')?plan.y+plan.h-1:plan.y,y);
      }else assert.equal(plan.w*plan.h,1);
      assert.equal(JSON.stringify(grid),before);
      edges++;
    }
  }
}
assert.equal(project59(p,0,'se',1,1).keys,null);
console.log(edges+' pointer projections verified on secondary pages.');
