'use strict'
// Compare the same (poll rate, shape, duration, hand, frame phase).
// Fuzz is an independent test. No mobile-user data is read by this script.
const fs = require('fs'), path = require('path'), assert = require('assert/strict')
const [root, prior, current, move] = process.argv.slice(2)
if (!root || !move) throw Error('Usage: node Tools/ArcSummary.cjs QA/KB08 paths4 arc7 move7')
const load = (name, file) => fs.readFileSync(path.join(root, name, file+'.csv'), 'utf8').trim()
  .split(/\r?\n/).slice(1).map(row => {
    const numbers = row.split(',').map(Number)
    assert(numbers.every(Number.isFinite), 'invalid input columns')
    return numbers
  })
const table = [load(prior,'arcs'),load(current,'arcs')]
const id = a => a.slice(0,5).join('/')
const keys = new Set(table[0].map(id))
assert.equal(keys.size,4480)
for(const t of table) {
  assert.equal(t.length,4480)
  assert.deepEqual(new Set(t.map(id)),keys)
  assert(t.every(a=>a.length===13))
}
const out=(name,...x)=>console.log([name,...x].join(' '))
const delta = a => Math.max(...a)-Math.min(...a)
const max = arr => Math.max(...arr).toFixed(4)
out('Unity Windows player. Synthetic input. Exact matches', keys.size, 'per build. Angles in degrees.')
for (const [i,rows] of table.entries()) {
  out('BUILD', i ? current : prior)
  out('shape count acrossRates withinOneRate worstHoldChange worstRestLift worstSpinLift')
  const rates = [...new Set(rows.map(a=>a[0]))]
  for (let s=0;s<=3;s++){
    const part = rows.filter(a=>a[1]===s)
    const kicks = t => t.map(a=>a[5])
    const spread = delta(kicks(part))
    out(s,part.length,spread.toFixed(4),max(rates.map(h=>delta(kicks(part.filter(a=>a[0]===h))))),
        max(part.map(a=>Math.abs(a[7]-a[5]))),max(part.map(a=>Math.abs(a[8]-a[5]))),
        max(part.map(a=>Math.abs(a[9]-a[10]))))
    if(i)assert(spread<2.5 && part.every(a=>Math.abs(a[7]-a[5])<.05 && Math.abs(a[8]-a[5])<3 && Math.abs(a[9]-a[10])<3))
  }
}
const motion=load(move,'motion')
assert.equal(motion.length,1440)
assert(motion.every(a=>a.length===12))
out('Moving fingertip',move,'sample error per axis in 1/540 screen widths.')
out('noise count wrongSide worstAngle kickClassChange foulChange pitchZoneChange')
for(const fuzz of [0,2]){
  const rows=motion.filter(a=>a[2]===fuzz)
  const sum=i=>rows.reduce((s,a)=>s+a[i],0)
  assert.equal(sum(5),11520)
  out(fuzz,sum(5),sum(6),max(rows.map(a=>a[8])),sum(9),sum(10),sum(11))
  if(!fuzz)assert.equal(sum(6)+sum(9)+sum(10)+sum(11),0)
}
const [restA,restB]=process.argv.slice(6)
if(restA&&restB){
  const prev=load(restA,'rest'), next=load(restB,'rest')
  assert.equal(prev.length,300)
  assert.equal(next.length,prev.length)
  for(let z=0;z<next.length;++z)assert.deepEqual(prev[z].slice(0,5),next[z].slice(0,5))
  out('Resting contact with continuous bounded noise +/-1.45 per axis for at least .33s')
  out('build count finalChange worstDegrees zoneChange maxSpeed')
  for(const [key,rows] of [[restA,prev],[restB,next]]){
    const sum=i=>rows.reduce((s,a)=>s+a[i],0)
    out(key,sum(4),sum(5),max(rows.map(a=>a[6])),sum(7),max(rows.map(a=>a[8])))
    assert.equal(sum(4),2400)
  }
  assert(next.every(a=>a[5]===0&&a[6]<1.5&&a[7]===0&&a[8]<290))
}
out('PASS matched path pairs. Motion noise data is descriptive, not an estimate of player performance.')
