'use strict';
const crypto=require('crypto');
const conditions=['S0','SC','SSC','DATA','SHUFFLED','FSM'];
function spec(index,development=false){const domain=`ANAM-008C2-v1/${development?'engineering':'confirmatory'}/${index}`,digest=crypto.createHash('sha256').update(domain,'utf8').digest();return{index,development,domain,digest:digest.toString('hex'),seed:digest.readUInt32LE(0),family:development?index%4:Math.floor(index/10)};}
function events(s,start,stage,i,shuffled=false,swap=false,removed=false){
 const context=stage==='A'?1:stage==='C'?(s.family===0?1+Math.floor(i/4):1+i%2):2;
 let cue=stage==='C'?(s.family===0?i%2:Math.floor(i/2)%2):(s.family===0?Math.floor(i/4):i%2);cue^=s.seed&1;
 const phase=s.family>=2?(s.seed>>>(i%8*2))&3:0,gap=s.family===2?[3,7,11][(s.seed>>>(i%8*2))%3]:3,ct=start+1+phase,qt=ct+gap;
 const result=[{Tick:ct,Port:6,Value:context},{Tick:qt,Port:swap?1-cue:cue,Value:3}];
 const expected=cue===((s.seed>>>31)^(context===2&&stage!=='E'?1:0));
 const outcome=s.development?(s.index===3||(Math.floor(i/4)+(stage==='E'?1:0))%2===0):expected;
 if(outcome&&!removed)result.push({Tick:shuffled?start+32+phase:qt+4,Port:2,Value:1});
 if(s.family===3)result.push({Tick:start+2,Port:7,Value:9});return result.sort((a,b)=>a.Tick-b.Tick);
}
function histories(){return Array.from({length:40},(_,index)=>{const s=spec(index);let tick=0;const blocks=[];for(const stage of ['A','B','C','E','F']){const opportunities=[];for(let i=0;i<8;i++){opportunities.push({i,start:tick,paired:events(s,tick,stage,i),shuffled:events(s,tick,stage,i,true)});tick+=40;}blocks.push({stage,opportunities});if(stage==='C'){blocks.push({stage:'D',start:tick,end:tick+32});tick+=32;}}return{...s,blocks};});}
module.exports={conditions,spec,events,histories};
