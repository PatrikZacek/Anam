'use strict';
const crypto=require('crypto');
const word=s=>crypto.createHash('sha256').update(s,'utf8').digest().readUInt32LE(0);
function spec(index,development){const domain='ANAM-008D-v3/'+(development?'engineering/':'confirmatory/')+index,seed=word(domain),family=development?index%4:Math.floor(index/10);return{index,development,domain,seed,family,strength:family<2?.85:.75,changeOffset:family===3?4:0};}
function majority(s,round,cell){const q=cell%2,context=Math.floor(cell/2)+1,orientation=s.seed&1,m=q===(context===1?orientation:1-orientation);return context===2&&round>=24+s.changeOffset?!m:m;}
const probability=(s,r,c)=>majority(s,r,c)?s.strength:1-s.strength;
const draw=(s,stream,r,c,n=0)=>word(s.domain+'/'+stream+'/'+r+'/'+c+'/'+n)/4294967296<probability(s,r,c);
function outcome(s,r,c){if(!s.development)return draw(s,'training',r,c);switch(s.index){case 0:return true;case 1:return false;case 2:return(r+c)%2===0;case 3:return r<20;case 4:return r%8<4;case 5:return draw(s,'stress-mixed',r,c);case 6:return(r+c)%3!==0;case 7:return true;case 8:return r%2===0;case 9:return true;case 10:return false;default:return draw(s,'stress-mixed',r,c);}}
const order=(s,r)=>s.family===0?[0,1,2,3]:s.family===1?[0,2,1,3]:[0,1,2,3].map(i=>(i+r+s.seed%4)%4);
function events(s,start,r,c,positive,shuffled){const phase=word(s.domain+'/timing/'+r+'/'+c)%4,gap=s.family>=2?7:3,ct=start+1+phase,qt=ct+gap,reveal=[1,3].includes(s.family)?7:4;const es=[{Tick:ct,Port:6,Value:Math.floor(c/2)+1},{Tick:qt,Port:c%2,Value:3}];if(positive)es.push({Tick:shuffled?start+32+phase:qt+reveal,Port:2,Value:1});return es.sort((a,b)=>a.Tick-b.Tick);}
function histories(){return Array.from({length:40},(_,i)=>{const s=spec(i,false);let tick=0;return{...s,episodes:Array.from({length:40},(_,round)=>order(s,round).map(cell=>{const positive=outcome(s,round,cell),e={round,cell,outcome:positive,probability:probability(s,round,cell),paired:events(s,tick,round,cell,positive,false),shuffled:events(s,tick,round,cell,positive,true)};tick+=40;return e;})).flat()};});}
module.exports={word,spec,majority,probability,draw,outcome,order,events,histories};

