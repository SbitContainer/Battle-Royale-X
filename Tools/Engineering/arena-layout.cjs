// Verify the serialized sockets before entering Play Mode. No simulation of Unity physics.
const fs = require('node:fs');
const assert = require('node:assert/strict');
const scene = fs.readFileSync('Assets/BattleRoyaleX/GeneratedScenes/Prototype01_Arena.unity','utf8');
const source = fs.readFileSync('Assets/BattleRoyaleX/Runtime/World/ArcaneArena.cs','utf8');
const blocks = scene.split(/^--- !u!/m);
const ids = new Map();
for(const block of blocks) {
    const id = /^1 &(\d+)/.exec(block)?.[1];
    const name = /m_Name: ((?:Pickup_|Arcane_|Arena_Obstacle)[^\r\n]*)/.exec(block)?.[1];
    if(id && name) ids.set(id,name);
}
const objects = [];
for(const block of blocks) {
    if(!block.startsWith('4 &')) continue;
    const name = ids.get(/m_GameObject: \{fileID: (\d+)/.exec(block)?.[1]);
    if(!name) continue;
    const pair = key => {
        const row = block.split(key+': {')[1].split('}')[0];
        const [x,,z] = row.split(',').map(s=>Number(s.split(':')[1]));
        return [x,z];
    };
    const [x,z]=pair('m_LocalPosition'), [width,depth]=pair('m_LocalScale');
    objects.push({name,x,z,width,depth});
}
const plans = [...source.split('int[][] Layouts =')[1].split('};')[0]
    .matchAll(/\{([0-3],[0-3],[0-3],[0-3])\}/g)].map(m=>m[1].split(',').map(Number));
assert.equal(plans.length,4);
const rotate = (x,z,turns)=>[[x,z],[z,-x],[-x,-z],[-z,x]][(turns+4)%4];
const layouts=plans.map((plan,k)=>{
    assert.deepEqual([...plan].sort(),[0,1,2,3]);
    const arranged=objects.map(o=>{
        let {x,z,width,depth}=o;
        const q=x>0?(z>0?0:1):(z>0?3:2);
        const turns=o.name==='Arena_Obstacle'?0:Math.min(Math.abs(x),Math.abs(z))<6?k:plan[q]-q;
        [x,z]=rotate(x,z,turns);
        if(turns%2) [width,depth]=[depth,width];
        return {name:o.name,x,z,width,depth};
    });
    const loot=arranged.filter(o=>o.name.startsWith('Pickup_'));
    const props=arranged.filter(o=>o.name.startsWith('Arcane_'));
    const walls=arranged.filter(o=>o.name==='Arena_Obstacle');
    assert.equal(loot.length,22);
    assert.equal(walls.length,8);
    assert.equal(new Set(props.map(p=>p.name)).size,6);
    const gap=(p,o)=>Math.hypot(Math.max(0,Math.abs(p.x-o.x)-o.width/2),Math.max(0,Math.abs(p.z-o.z)-o.depth/2));
    const dist=(a,b)=>Math.hypot(a.x-b.x,a.z-b.z);
    assert(loot.every(p=>walls.every(o=>gap(p,o)>.15)), 'loot inside wall '+k);
    assert(loot.every(p=>loot.every(o=>p===o||dist(p,o)>2.5)), 'overlapping pickups '+k);
    assert(props.every(p=>walls.every(o=>gap(p,o)>.5)), 'terrain inside wall '+k);
    const free=p=>Math.max(Math.abs(p.x),Math.abs(p.z))<=20 &&
        [...walls,...props].every(o=>gap(p,o)>.71) && loot.every(o=>dist(p,o)>1.96);
    const offset=(p,n,r)=>({x:p.x+r*Math.sin(n*Math.PI/4),z:p.z+r*Math.cos(n*Math.PI/4)});
    const entries=[];
    for(let c=0;c<9;c++) {
        const center={x:13*(c%3-1),z:13*(1-Math.floor(c/3))};
        let pair;
        for(let s=0;s<=24 && !pair;s++) {
            const a=offset(center,s+k,2*Math.ceil(s/8));
            if(!free(a)) continue;
            for(let i=0;i<8;i++) {
                const b=offset(a,i+c+k,8);
                if(free(b)) {pair=[a,b]; break;}
            }
        }
        assert(pair,'no spawn at '+k+'/'+c);
        assert(dist(...pair)>7.99 && dist(...pair)<8.01);
        entries.push(pair);
    }
    return {plan,arranged,entries};
});
if(process.argv.includes('--json')) console.log(JSON.stringify(layouts));
else console.log('PASS: 4 layouts, 36 pairs of entry points, 8 covers, 22 pickups, 6 arcane objects. Static XZ only.');
