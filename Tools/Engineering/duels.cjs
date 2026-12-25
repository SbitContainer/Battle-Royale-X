// Run from the repository root, e.g. node Tools/Engineering/duels.cjs Logs/Duels024/rounds.csv
// The health difference is normalized by each fighter's own starting HP.
const fs = require('node:fs');
const assert = require('node:assert/strict');
const names = {Warrior:'Guerreiro', Assassin:'Assassino', Mage:'Mago', Archer:'Arqueiro'};
const health = Object.fromEntries(Object.keys(names).map(id => {
  const asset = fs.readFileSync('Assets/BattleRoyaleX/GeneratedData/Characters/' + id + '.asset','utf8');
  return [id, Number(asset.match(/maxHealth: ([0-9.]+)/)[1])];
}));
const rows = fs.readFileSync(process.argv[2],'utf8').trim().split(/\r?\n/).slice(1);
const seen = new Set();
const groups = new Map();
const mean = a => a.reduce((s,v)=>s+v,0) / a.length;
const format = x => x.toFixed(1).replace('.',',');
for (const row of rows) {
  const [a,b,ka,kb,d,side,time,h1,h2,n1,n2,outcome] = row.split(',');
  const key = [a,b,ka,kb,d,side].join('/');
  assert(!seen.has(key), key);
  seen.add(key);
  assert(Object.keys(names).indexOf(a)<Object.keys(names).indexOf(b) && health[a] && health[b]);
  assert([ka,kb].every(v => ['0','1','2'].includes(v)) && ['1.6','5','10'].includes(d) && ['-1','1'].includes(side));
  const x = +h1 / health[a], y = +h2 / health[b];
  assert(x>=0 && x<=1 && y>=0 && y<=1 && +time>0 && +n1>=0 && +n2>=0);
  const pair = names[a]+' × '+names[b];
  if (!groups.has(pair)) groups.set(pair,[]);
  const result = outcome==='draw' ? (+time>=25 ? 'timeout' : 'double') : outcome;
  assert(['first','second','double','timeout'].includes(result));
  if (result==='first') assert.equal(y,0);
  if (result==='second') assert.equal(x,0);
  if (result==='double') assert.equal(x+y,0);
  if (result==='timeout') assert(+time>=25);
  groups.get(pair).push({x,y,hp:+h1 + +h2,result,d,ka,kb});
}
assert.equal(groups.size,6);
assert([108,324].includes(rows.length));
console.log('| Duelo | Vitórias | Perda média 1 | Perda média 2 | HP restante | Margem média | Mediana | Até 15% | Duplos | Tempo |');
console.log('|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|');
function report(pair, fights) {
  const count = kind => fights.filter(f=>f.result===kind).length;
  const won = fights.filter(f=>['first','second'].includes(f.result));
  const pct = won.map(f=>100*Math.max(f.x,f.y)).sort((a,b)=>a-b);
  const m = (pct.length-1)/2;
  const lost = who => format(100*(1-mean(won.map(f=>f[who]))))+'%';
  const columns = [pair, count('first')+' × '+count('second'),lost('x'),lost('y'),
    format(mean(won.map(f=>f.hp))),format(mean(pct))+'%',format((pct[Math.floor(m)]+pct[Math.ceil(m)])/2)+'%',
    pct.filter(n=>n<=15).length+'/'+won.length,count('double'),count('timeout')];
  console.log('| '+columns.join(' | ')+' |');
}
for (const [pair, fights] of groups) {
  assert.equal(fights.length,rows.length/6);
  report(pair,fights);
}
report('Total',Array.from(groups.values()).flat());
