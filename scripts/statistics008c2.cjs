'use strict';
function mean(x){return x.reduce((a,b)=>a+b,0)/x.length;}
function signP(values){const nz=values.filter(x=>x!==0),n=nz.length,k=nz.filter(x=>x>0).length;if(!n)return 1;let term=1n,sum=0n;for(let j=0;j<=n;j++){if(j>=k)sum+=term;term=term*BigInt(n-j)/BigInt(j+1);}return Math.min(1,Number(sum)/2**n);}
function holm(p){const ranked=p.map((p,i)=>({p,i})).sort((a,b)=>a.p-b.p||a.i-b.i);const out=new Array(p.length);let last=0;ranked.forEach((r,j)=>{last=Math.max(last,Math.min(1,r.p*(p.length-j)));out[r.i]=last;});return out;}
function bootstrap(rows){let state=800301;function random(){state^=state<<13;state^=state>>>17;state^=state<<5;return(state>>>0)/4294967296;}const samples=[[],[],[],[]];for(let b=0;b<10000;b++){const sums=[0,0,0,0];for(let f=0;f<4;f++)for(let i=0;i<10;i++){const r=rows[f*10+Math.floor(random()*10)];for(let c=0;c<4;c++)sums[c]+=r[c];}for(let c=0;c<4;c++)samples[c].push(sums[c]/40);}return samples.map(x=>{x.sort((a,b)=>a-b);return[x[Math.floor(.025*(x.length-1))],x[Math.floor(.975*(x.length-1))]];});}
function score(observations,stage,context=null){const x=observations.filter(o=>o.category==='endpoint'&&o.intervention==='none'&&o.stage===stage&&(context===null||o.context===context));if(x.length!==(context===null?4:2))throw Error('Incomplete endpoint '+stage);const positive=x.filter(o=>o.expected),negative=x.filter(o=>!o.expected),tp=positive.filter(o=>o.response==='positive').length,tn=negative.filter(o=>o.response==='none').length;return{balancedAccuracy:(tp/positive.length+tn/negative.length)/2,sensitivity:tp/positive.length,specificity:tn/negative.length,truePositives:tp,trueNegatives:tn,misses:positive.length-tp,falseAlarms:negative.filter(o=>o.response==='positive').length,late:x.filter(o=>o.response==='late').length,invalid:x.filter(o=>o.response==='invalid').length,latencies:x.filter(o=>o.latency!==null).map(o=>o.latency)};}
function analyze(cases){
 const rows=[],perHistory=[];
 for(let index=0;index<40;index++){
  const get=c=>cases.find(x=>x.index===index&&x.condition===c);const sc=get('SC'),s0=get('S0'),sh=get('SHUFFLED');
  const a0=sc.endpoints.A.A.balancedAccuracy,a1=sc.endpoints.B.A.balancedAccuracy,b1=sc.endpoints.B.B.balancedAccuracy,ae=sc.endpoints.E.A.balancedAccuracy,be=sc.endpoints.E.B.balancedAccuracy;
  const effect=[sc.endpoints.C.all.balancedAccuracy-s0.endpoints.C.all.balancedAccuracy,sc.endpoints.C.all.balancedAccuracy-sh.endpoints.C.all.balancedAccuracy,a1-a0,Math.min(ae,be)];rows.push(effect);perHistory.push({index,family:Math.floor(index/10),effects:effect,A_before_B:a0,A_after_B:a1,B_after_B:b1,A_after_reversal:ae,B_reversed:be});
 }
 const ci=bootstrap(rows),p=[signP(rows.map(r=>r[0])),signP(rows.map(r=>r[1])),signP(rows.map(r=>r[2]+.05)),signP(rows.map(r=>r[3]-.75))],adjusted=holm(p);
 const means=[0,1,2,3].map(i=>mean(rows.map(r=>r[i])));
 const functionalPass=means[0]>=.15&&ci[0][0]>0&&means[1]>=.15&&ci[1][0]>0&&ci[2][0]>-.05&&ci[3][0]>.75&&adjusted.every(x=>x<=.05)&&mean(perHistory.map(x=>x.A_before_B))>=.75&&mean(perHistory.map(x=>x.A_after_B))>=.75&&mean(perHistory.map(x=>x.B_after_B))>=.75&&mean(perHistory.map(x=>x.A_after_reversal-x.A_after_B))>=-.05;
 return{functionalPass,contrasts:['SC-S0 post-C BA','SC-SHUFFLED post-C BA','A after B minus A before B','min(A-original,B-reversed) after E'],means,confidence95:ci,oneSidedExactSignP:p,holmAdjustedP:adjusted,perHistory,
 families:Array.from({length:4},(_,family)=>({family,means:[0,1,2,3].map(i=>mean(rows.slice(family*10,family*10+10).map(r=>r[i])))})),
 degenerateIntervals:ci.map(x=>x[0]===x[1]),limitation:'Exact sign tests concern paired medians; bootstrap intervals concern stratified history means. Degenerate intervals do not quantify uncertainty beyond this generator.'};
}
module.exports={mean,signP,holm,bootstrap,score,analyze};
