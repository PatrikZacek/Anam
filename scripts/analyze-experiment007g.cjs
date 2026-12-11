const fs=require('fs'),path=require('path'),zlib=require('zlib');
const {sha,root}=require('./verify-experiment007g.cjs');
const eq=(x,y,label)=>{if(JSON.stringify(x)!==JSON.stringify(y))throw Error(label);};
const score=(values,mask)=>values.reduce((n,x,i)=>n+(x===((mask>>i)&1)),0);
function audit(trace){
 const v=trace.Variant,phases=trace.Phases,attempts=trace.Attempts;
 let queryIndex=0,rawQuery=new Map(),genomes=[new Set(),new Set()],behaviors=[new Set(),new Set()];
 let firstPerfect=[null,null],firstBoth=null,losses=[0,0],retained=[null,null],availability=[0,0],probes=0,invalid=0,validZero=0,exactChecks=0;
 let oldQuery=0,proposalRecords=[],finalValidations=0,finalAssembly=0;
 const labels=[trace.First,trace.Second];let ram=new Uint8Array(256),stages=[];
 for(const e of trace.Audit){
  if(e.Origin==='Core'&&e.Tick!==0)throw Error('Postfreeze core intervention');
  if(e.Actor===3&&e.Operation==='ram-write')ram[Number(e.Detail)]=parseInt(e.After,16);
  if(e.Actor===3&&e.Operation==='stage'){
   if(!e.Success||e.After!==Buffer.from(ram.slice(0,132)).toString('hex').toUpperCase())throw Error('VM construction provenance');stages.push(e.After);
  }
 }
 for(const a of attempts){
  if(a.LiveBeforeTrialSha256!==a.LiveAfterTrialSha256)throw Error('Live trial mutation');
  if(v!=='O'&&(a.ScoreContract!==undefined||a.RequestedEndpoint!==undefined))throw Error('Oracle label channel in J/P');
  eq(a.Programs.map(p=>p.CodeHex),stages.splice(0,2),'Exact stage provenance');
 }
 if(stages.length)throw Error('Unmatched stages');
 for(const p of phases){
  const b=Buffer.from(p.Before,'hex'),a=Buffer.from(p.After,'hex'),q=a[193]+256*a[194],id=b[135]+256*b[136],endpoint=b[153]/3;
  if(b[137]===1){
   const trial=attempts[queryIndex++];if(!trial)throw Error('Unaccounted evaluator attempt');rawQuery.set(q,trial);
   if(b[244]===1){finalValidations++;if(trial.Programs?.length===2)finalAssembly++;}
   else if(v==='P')probes++;
   if(v==='O'){
    eq(trial.ScoreContract,b[244]===1?'007G-direct-local-v1/final-joint':'007G-direct-local-v1/local','Diagnostic contract tag');
    if(b[244]===0)eq(trial.RequestedEndpoint,endpoint===0?1:4,'Explicit diagnostic endpoint');
   }
  }
  if(b[137]!==2||b[244]!==0||(v==='P'&&b[154]===0))continue;
  const trial=rawQuery.get(q),valid=b[145]===1&&(v!=='P'||b[159]===1);
  let local=null,genome=null,values=null;
  if(valid){
   genome=trial.Programs[endpoint].CodeHex;
   const rows=trial.Evaluations.filter((_,i)=>i%2===0);
   if(rows.length!==4||rows.some(x=>!x.Outputs?.every(o=>o.Ready&&o.Completed&&o.ExecutionValid)))throw Error('Invalid observation accepted');
   values=rows.map(x=>x.Outputs[endpoint].Value);local=score(values,labels[endpoint]);
   genomes[endpoint].add(genome);behaviors[endpoint].add(values.join(','));
   if(local===4&&firstPerfect[endpoint]===null)firstPerfect[endpoint]=q;
   if(v!=='J'){
    eq(a[158],local,'Exact local score mismatch');exactChecks++;
    if(v==='P'){
     const first=rawQuery.get(q-1);eq(first.Programs[endpoint].CodeHex,genome,'Probe identity mismatch');
     eq(first.ExposedScore+trial.ExposedScore,local,'Complementary score mismatch');
    }else eq(trial.ExposedScore,local,'Direct-local score mismatch');
   }
   if(local===0)validZero++;
  }else invalid++;
  for(let e=0;e<2;e++){
   if(retained[e])availability[e]+=q-oldQuery;
   const start=e===0?171:181,occupied=a[191+e]===1;
   const now=occupied&&score([...a.slice(start+3,start+7)],labels[e])===4?a.slice(start,start+3).toString('hex'):null;
   if(retained[e]&&retained[e]!==now){losses[e]++;if(v!=='J')throw Error('Lost certified perfect component');}
   retained[e]=now;
  }
  oldQuery=q;if(retained.every(Boolean)&&firstBoth===null)firstBoth=q;
  proposalRecords.push({Proposal:id,Query:q,Endpoint:endpoint,Valid:valid,ExactLocalScore:local,DerivedScore:v!=='J'&&valid?a[158]:null,
   ProbeQueries:v==='P'?[q-1,q]:null,CandidateSha256:trial?.Programs?.[endpoint]?.Sha256,RawScores:v==='P'?[rawQuery.get(q-1)?.ExposedScore,trial?.ExposedScore]:[trial?.ExposedScore],
   ArchiveBefore:b.slice(171,193).toString('hex'),ArchiveAfter:a.slice(171,193).toString('hex')});
 }
 eq(queryIndex,attempts.length,'Query count mapping');
 const committed=attempts.filter(x=>x.Committed);if(committed.some(x=>!x.ExecutionValid||x.ExposedScore!==4))throw Error('Unvalidated commit');
 if(committed.length&&(!finalValidations||trace.HeldOut!==16))throw Error('Incomplete installed synthesis');
 return {DistinctValidGenomes:genomes.map(x=>x.size),DistinctValidBehaviors:behaviors.map(x=>x.size),FirstPerfectQuery:firstPerfect,FirstBothAvailableQuery:firstBoth,
  PerfectComponentLosses:losses,PerfectAvailabilityQueryIntervals:availability,ProbeQueries:probes,FinalValidationQueries:finalValidations,VmFinalAssemblies:finalAssembly,
  InvalidProposals:invalid,ValidZeroProposals:validZero,ExactLocalChecks:exactChecks,Proposals:proposalRecords};
}
function stats(rows){
 const seeds=[...new Set(rows.map(x=>x.Seed))];
 const differences=seeds.map(s=>{
  const r=rows.filter(x=>x.Seed===s),a=r.filter(x=>x.Variant==='P'),b=r.filter(x=>x.Variant==='J');
  if(a.length!==3||b.length!==3)throw Error('Incomplete seed cluster');return (a.filter(x=>x.Solved).length-b.filter(x=>x.Solved).length)/3;
 });
 const effect=differences.reduce((a,b)=>a+b,0)/12;let extreme=0;
 for(let mask=0;mask<4096;mask++){const t=differences.reduce((s,x,i)=>s+((mask>>i)&1?x:-x),0)/12;if(Math.abs(t)>=Math.abs(effect)-1e-12)extreme++;}
 let state=0x00760071;function draw(){state^=state<<13;state^=state>>>17;state^=state<<5;return state>>>0;}
 const boot=[];for(let b=0;b<10000;b++){let total=0;for(let i=0;i<12;i++)total+=differences[draw()%12];boot.push(total/12);}boot.sort((a,b)=>a-b);
 const summary=['J','P','O'].map(v=>{const r=rows.filter(x=>x.Variant===v);return {Variant:v,Cases:r.length,Solved:r.filter(x=>x.Solved).length,
  Queries:r.reduce((s,x)=>s+x.Queries,0),Proposals:r.reduce((s,x)=>s+x.Proposals,0),VmInstructions:r.reduce((s,x)=>s+x.VmInstructions,0),
  TrialInstructions:r.reduce((s,x)=>s+x.TrialInstructions,0),CpuMilliseconds:r.reduce((s,x)=>s+x.CpuMilliseconds,0),
  FirstPerfectComponents:r.reduce((s,x)=>s+x.Mechanism.FirstPerfectQuery.filter(y=>y!==null).length,0),BothAvailable:r.filter(x=>x.Mechanism.FirstBothAvailableQuery!==null).length,
  PerfectLosses:r.reduce((s,x)=>s+x.Mechanism.PerfectComponentLosses.reduce((a,b)=>a+b,0),0)};});
 return {PrimaryContrast:'P-J',SeedClusters:12,ClusterDifferences:differences,PairedEffect:effect,ExactSignFlipP:extreme/4096,
  Bootstrap:{Replicates:10000,Algorithm:'xorshift32 initial 0x00760071; unsigned modulo 12; resample complete seed clusters; order-statistic indices 249 and 9749',Interval95:[boot[249],boot[9749]]},
  ZeroSuccessWarning:'A degenerate interval is not evidence of equivalence. Failed cases remain censored, not solutions at query 256.',Summary:summary,
  SecondaryOracle:'Descriptive only; no secondary hypothesis-test family or multiplicity claim.'};
}
if(require.main===module){
 const input=path.resolve(process.argv[2]),out=path.resolve(process.argv[3]);if(fs.existsSync(out))throw Error('Refusing existing output directory');fs.mkdirSync(out,{recursive:true});
 const results=JSON.parse(fs.readFileSync(path.join(input,'results.json')));const rows=[];
 for(const x of results.Cases){const trace=JSON.parse(zlib.gunzipSync(fs.readFileSync(path.join(root,x.Trace))));const mechanism=audit(trace);
  rows.push({...x,Mechanism:{...mechanism,Proposals:undefined}});fs.writeFileSync(path.join(out,x.Id+'.audit.json'),JSON.stringify(mechanism));}
 const result={...results,Cases:rows,Analysis:stats(rows)};fs.writeFileSync(path.join(out,'analysis.json'),JSON.stringify(result,null,2));console.log(JSON.stringify(result.Analysis,null,2));
}
module.exports={audit,stats};
