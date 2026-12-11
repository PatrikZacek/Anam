function mean(a){return a.reduce((x,y)=>x+y,0)/a.length}
function metrics(rows){let tp=0,tn=0,fp=0,fn=0;for(const r of rows){if(r.Expected){if(r.Predicted)tp++;else fn++;}else if(r.Predicted)fp++;else tn++;}return {tp,tn,fp,fn,ba:tp+fn&&tn+fp?0.5*(tp/(tp+fn)+tn/(tn+fp)):null,fpr:tn+fp?fp/(tn+fp):null,recall:tp+fn?tp/(tp+fn):null};}
let rng=800199;function next(){rng^=rng<<13;rng^=rng>>>17;rng^=rng<<5;return rng>>>0}function interval(a){const samples=[];for(let b=0;b<10000;b++){let sum=0;for(let j=0;j<a.length;j++)sum+=a[next()%a.length];samples.push(sum/a.length);}samples.sort((a,b)=>a-b);return [samples[Math.floor(.025*(samples.length-1))],samples[Math.floor(.975*(samples.length-1))]];}

module.exports={mean,metrics,interval};
