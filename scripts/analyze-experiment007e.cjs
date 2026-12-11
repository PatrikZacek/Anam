const fs=require('fs'),path=require('path'),crypto=require('crypto'),zlib=require('zlib');
const root=path.resolve(__dirname,'..'),run=path.join(root,'results/007e-confirmatory'),docs=path.join(root,'docs');
const hash=b=>crypto.createHash('sha256').update(b).digest('hex').toUpperCase();
const freeze=JSON.parse(fs.readFileSync(path.join(docs,'Experiment-007-E-freeze.json')));
for(const s of freeze.Sources)if(hash(fs.readFileSync(path.join(root,s.Path)))!==s.Sha256)throw Error('Frozen source mismatch '+s.Path);
if(!fs.existsSync(path.join(run,'COMPLETE.json')))throw Error('Primary execution incomplete');
const rows=JSON.parse(fs.readFileSync(path.join(run,'public-results.json'))),sealed=JSON.parse(fs.readFileSync(path.join(run,'sealed-results.json')));
if(rows.length!==144||new Set(rows.map(r=>`${r.Seed}/${r.Policy}/${r.First}/${r.Second}`)).size!==144)throw Error('Registered primary matrix incomplete or duplicated');
const engineering=JSON.parse(fs.readFileSync(path.join(root,'results/007e-engineering.json'))).map(({LeftCandidates,RightCandidates,...rest})=>rest);
const policies=['Systematic','Recency','Fitness','Behavior'],tasks=[[6,8],[6,2],[14,9]],seeds=freeze.PublicSeeds.map(x=>x.Seed);
const result={Status:'COMPLETED_FROZEN_V1',PrimaryCases:144,PreregistrationCommit:'dc36c7f',FreshVmReplay:true,IndependentProcessReplay:true,Engineering:engineering,Primary:rows,Sealed:sealed,EngineeringControls:JSON.parse(fs.readFileSync(path.join(root,'results/007e-controls-v2/results.json')))};
result.Representation=JSON.parse(fs.readFileSync(path.join(root,'results/007e-representation.json')));
result.EngineeringFullBudget=JSON.parse(fs.readFileSync(path.join(root,'results/007e-engineering-independent/results.json')));
const baselineHash=hash(fs.readFileSync(path.join(docs,'Experiment-007-D-traces.json.gz')));
result.BaselineReproduction={OriginalTraceSha256:baselineHash,IndependentReplayHashes:['007e-baseline-first.json.gz','007e-baseline-second.json.gz'].map(p=>hash(fs.readFileSync(path.join(root,'results',p)))),Attempts:157,AcceptedScores:[1,2,3,4],Training:4,HeldOut:16};
if(result.BaselineReproduction.IndependentReplayHashes.some(h=>h!==baselineHash))throw Error('Original baseline mismatch');
let rng=126;function random(){rng^=rng<<13;rng^=rng>>>17;rng^=rng<<5;return(rng>>>0)/4294967296}
const mean=a=>a.reduce((s,x)=>s+x,0)/a.length;
const quantile=(a,p)=>a[Math.floor(p*(a.length-1))];
const get=(p,s,a,b)=>rows.find(r=>r.Policy===p&&r.Seed===s&&r.First===a&&r.Second===b);
const comparisons=[['Fitness','Recency'],['Behavior','Fitness'],['Behavior','Recency'],['Recency','Systematic'],['Fitness','Systematic'],['Behavior','Systematic']].map(([a,b])=>{
 const d=seeds.map(s=>mean(tasks.map(([x,y])=>Number(get(a,s,x,y).Solved)-Number(get(b,s,x,y).Solved))));
 const observed=mean(d),boot=[];for(let i=0;i<20000;i++)boot.push(mean(Array.from({length:12},()=>d[Math.floor(random()*12)])));boot.sort((a,b)=>a-b);
 let extreme=0;for(let mask=0;mask<4096;mask++){const perm=mean(d.map((x,i)=>x*((mask>>i&1)?1:-1)));if(Math.abs(perm)>=Math.abs(observed)-1e-12)extreme++}
 const work=seeds.map(s=>mean(tasks.map(([x,y])=>get(a,s,x,y).ChargedInstructions-get(b,s,x,y).ChargedInstructions)));
 const attempts=seeds.map(s=>mean(tasks.map(([x,y])=>get(a,s,x,y).Evaluations-get(b,s,x,y).Evaluations)));
 return{First:a,Second:b,PairedSuccessDifference:observed,ClusterBootstrap95:[quantile(boot,.025),quantile(boot,.975)],ExactClusterSignFlipP:extreme/4096,MeanChargedWorkDifference:mean(work),RestrictedMeanAttemptDifference:mean(attempts),SeedClusterDifferences:d};
});
let previous=0;comparisons.slice().sort((a,b)=>a.ExactClusterSignFlipP-b.ExactClusterSignFlipP).forEach((r,i)=>{r.HolmP=previous=Math.max(previous,Math.min(1,(6-i)*r.ExactClusterSignFlipP))});
function mc(b,c){const n=b+c;if(!n)return 1;let prob=2**-n,sum=prob;for(let k=1;k<=Math.min(b,c);k++){prob*=((n-k+1)/k);sum+=prob}return Math.min(1,2*sum)}
const perTask=tasks.flatMap(([x,y])=>comparisons.map(({First:a,Second:b})=>{let wins=0,losses=0;for(const s of seeds){const av=get(a,s,x,y).Solved,bv=get(b,s,x,y).Solved;if(av&&!bv)wins++;if(!av&&bv)losses++}return{Task:[x,y],First:a,Second:b,FirstOnly:wins,SecondOnly:losses,Difference:(wins-losses)/12,ExactMcNemarP:mc(wins,losses)}}));
const summaries=tasks.flatMap(([a,b])=>policies.map(p=>{const cases=rows.filter(r=>r.First===a&&r.Second===b&&r.Policy===p),solved=cases.filter(r=>r.Solved);return{Task:[a,b],Policy:p,Solved:solved.length,Seeds:12,SurvivalMedianEvaluations:solved.length>=6?solved.map(r=>r.Evaluations).sort((a,b)=>a-b)[5]:null,Evaluations:cases.map(r=>({Seed:r.Seed,Count:r.Evaluations,Censored:r.Censored})),RestrictedMeanAttempts:mean(cases.map(r=>r.Evaluations)),ChargedInstructions:cases.reduce((s,r)=>s+r.ChargedInstructions,0),TrialInstructions:cases.reduce((s,r)=>s+r.TrialInstructions,0),Invalid:cases.reduce((s,r)=>s+r.Invalid,0),Duplicates:cases.reduce((s,r)=>s+r.Duplicates,0),UniquePairs:cases.map(r=>r.UniquePairs),UniqueBehaviors:cases.map(r=>r.UniqueBehaviors)}}));
const streamInfo=[],fragments=[],successOrigins=[],files=[];
const signature=a=>JSON.stringify(a.Evaluations.filter((_,i)=>i%2===0).map(e=>e.Outputs?.map(o=>[o.Value,o.Ready])));
for(const group of ['public','sealed']){
 if(group==='sealed'&&sealed.Status!=='EXECUTED')continue;
 const groupRows=group==='public'?rows:sealed.Rows;
 for(const r of groupRows){
  const rel=`results/007e-confirmatory/${group}/${r.Seed}-first/${r.First}-${r.Second}-${r.Policy}.json.gz`,file=path.join(root,rel);files.push(rel);
  const t=JSON.parse(zlib.gunzipSync(fs.readFileSync(file)));const ids=t.Attempts.map(a=>a.Programs.map(p=>p.Sha256).join('/'));
  if(r.Policy!=='Systematic'){
   const draws=new Map();for(const w of t.Audit)if(w.Actor===3&&w.Operation==='ram-write'&&Number(w.Detail)>=160&&Number(w.Detail)<=170){const key=`${w.Tick}/${w.Detail}`;if(!draws.has(key))draws.set(key,parseInt(w.After,16))}
   for(const e of t.Episodes){for(let slot=0;slot<11;slot++){const w=(r.Seed+0x7e01+e.Candidate*0x9e37+slot*0x7f4b)&65535,expected=(((w&255)+(w>>>8))&255)%149;if(draws.get(`${1+3*(e.Candidate-1)}/${160+slot}`)!==expected)throw Error('Counter opportunity mismatch');}
    const ram=Buffer.from(e.After,'hex');for(let slot=0;slot<ram[156];slot++){const start=slot?188:171,id=slot?ram[247]+256*ram[248]:ram[186]+256*ram[187],source=t.Attempts[id-1];if(!source?.ExecutionValid)throw Error('Invalid archive identity');const prior=Buffer.from(t.Episodes[id-1].After,'hex');if(!ram.subarray(start,start+6).equals(prior.subarray(138,144)))throw Error('Archive genome mismatch');const values=source.Evaluations.filter((_,i)=>i%2===0).flatMap(x=>x.Outputs.map(o=>o.Value));const observed=slot?[...ram.subarray(194,200),...ram.subarray(244,246)]:[...ram.subarray(177,185)];if(String(values)!==String(observed)||ram[slot?246:185]!==source.ExposedScore)throw Error('Archive feedback mismatch');}
   }
  }
  const improving=op=>t.Episodes.filter((e,i)=>op.includes(e.Operator)&&e.Parent&&t.Attempts[i].ExecutionValid&&t.Attempts[i].ExposedScore>t.Attempts[e.Parent-1].ExposedScore).length;
  streamInfo.push({Group:group,Policy:r.Policy,Seed:r.Seed,Task:[r.First,r.Second],Ids:ids,MutationsImprovingParent:improving([1,2]),RecombinationsImprovingParent:improving([3]),CorrectMutations:t.Episodes.filter((e,i)=>[1,2].includes(e.Operator)&&t.Attempts[i].Committed&&t.Attempts[i].TrainingScore===4&&t.HeldOut===16).length,CorrectRecombinations:t.Episodes.filter((e,i)=>e.Operator===3&&t.Attempts[i].Committed&&t.Attempts[i].TrainingScore===4&&t.HeldOut===16).length,RandomStreamIdentity:hash(`ANAM-007E-v1|${r.Seed}|0x7e01|counter-v1|slots0..10`),EqualFitnessDistinctArchiveEpisodes:t.Episodes.filter(e=>{const ram=Buffer.from(e.After,'hex');return ram[156]===2&&ram[185]===ram[246]&&!Buffer.from([...ram.subarray(177,185)]).equals(Buffer.from([...ram.subarray(194,200),...ram.subarray(244,246)]))}).length});
  for(let i=0;i<t.Attempts.length;i++)if(t.Attempts[i].Committed&&t.Attempts[i].TrainingScore===4){
   const child=t.Attempts[i],e=t.Episodes[i];successOrigins.push({Group:group,Policy:r.Policy,Seed:r.Seed,Task:[r.First,r.Second],Candidate:i+1,Operator:e.Operator,HeldOut:t.HeldOut,Ablations:t.Ablations});
   if(e.Operator!==3||!e.Parent||!e.Donor)continue;
   const parent=t.Attempts[e.Parent-1],donor=t.Attempts[e.Donor-1];
   const childIds=child.Programs.map(p=>p.Sha256).join('/');
   const slot=e.SourceCell,endpoint=Math.floor(slot/3),offset=110+4*(slot%3),constructed=parent.Programs.map(p=>Buffer.from(p.CodeHex,'hex'));
   Buffer.from(donor.Programs[endpoint].CodeHex,'hex').copy(constructed[endpoint],offset,offset,offset+4);
   if(constructed.some((p,j)=>p.toString('hex').toUpperCase()!==child.Programs[j].CodeHex))throw Error('Fragment reconstruction failed');
   const writes=t.Audit.filter(a=>a.Tick===1+3*i&&a.Actor===3&&a.Operation==='ram-write'&&Number(a.Detail)>=110&&Number(a.Detail)<122).map(a=>({Tick:a.Tick,InstructionOffset:a.InstructionOffset,Address:a.Detail,Value:a.After}));
   fragments.push({Group:group,Policy:r.Policy,Seed:r.Seed,Task:[r.First,r.Second],Candidate:i+1,ParentId:e.Parent,DonorId:e.Donor,SourceCell:slot,DestinationCell:e.DestinationCell,Parent:parent.Programs,Donor:donor.Programs,Child:child.Programs,DifferentFromBoth:childIds!==ids[e.Parent-1]&&childIds!==ids[e.Donor-1],GloballyNovelBehavior:!t.Attempts.slice(0,i).some(a=>a.ExecutionValid&&signature(a)===signature(child)),Training:child.TrainingScore,HeldOut:t.HeldOut,ExactConstruction:true,ConstructionWrites:writes});
  }
 }
}
const overlap=[];for(const s of seeds)for(const task of tasks)for(const comp of comparisons){const a=streamInfo.find(r=>r.Group==='public'&&r.Seed===s&&String(r.Task)===String(task)&&r.Policy===comp.First),b=streamInfo.find(r=>r.Group==='public'&&r.Seed===s&&String(r.Task)===String(task)&&r.Policy===comp.Second);const n=Math.min(a.Ids.length,b.Ids.length);let first=null;for(let i=0;i<n;i++)if(a.Ids[i]!==b.Ids[i]){first=i+1;break}const bset=new Set(b.Ids);overlap.push({Seed:s,Task:task,First:comp.First,Second:comp.Second,FirstDivergence:first,ComparablePrefix:n,UniqueOverlap:[...new Set(a.Ids)].filter(x=>bset.has(x)).length})}
const analysis={Comparisons:comparisons,PerTaskPaired:perTask,PolicyTaskSummaries:summaries,SuccessOrigins:successOrigins,SuccessfulRecombinations:fragments,PairedStreams:overlap,Streams:streamInfo.map(({Ids,...rest})=>({...rest,CandidateStreamSha256:hash(JSON.stringify(Ids))})),Limitations:['Bootstrap intervals with zero successes can be degenerate; not evidence of equivalence.','Fixed task panel, twelve deterministic seed clusters; small sample.','Common counter opportunities are biased and correlated.','Candidate counts do not equal instruction costs.']};
fs.writeFileSync(path.join(docs,'Experiment-007-E-results.json'),JSON.stringify(result,null,2));
fs.writeFileSync(path.join(docs,'Experiment-007-E-postrun-analysis.json'),JSON.stringify(analysis,null,2));
async function consolidate(){const output=fs.createWriteStream(path.join(docs,'Experiment-007-E-traces.json.gz'),{flags:'wx'}),gzip=zlib.createGzip({level:9});gzip.pipe(output);const write=data=>new Promise(resolve=>gzip.write(data)?resolve():gzip.once('drain',resolve));await write('{"Cases":[');for(let i=0;i<files.length;i++){if(i)await write(',');await write(zlib.gunzipSync(fs.readFileSync(path.join(root,files[i]))))}await write('],"EngineeringCounterfactual":');await write(fs.readFileSync(path.join(root,'results/007e-engineering.json')));await write(',"EngineeringControls":[');const controls=fs.readdirSync(path.join(root,'results/007e-controls-v2')).filter(f=>f.endsWith('.json.gz'));for(let i=0;i<controls.length;i++){if(i)await write(',');await write(zlib.gunzipSync(fs.readFileSync(path.join(root,'results/007e-controls-v2',controls[i]))))}await write(']}');gzip.end();await new Promise((resolve,reject)=>{output.on('finish',resolve);output.on('error',reject);gzip.on('error',reject)});console.log('Analysis and bounded consolidated evidence complete');}
consolidate().catch(e=>{console.error(e);process.exitCode=1});
