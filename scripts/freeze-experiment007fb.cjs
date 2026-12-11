const fs=require('fs'),path=require('path'),crypto=require('crypto');
const root=path.resolve(__dirname,'..'),hash=p=>crypto.createHash('sha256').update(fs.readFileSync(path.join(root,p))).digest('hex').toUpperCase(),read=p=>JSON.parse(fs.readFileSync(path.join(root,p)));
const freezePath='docs/Experiment-007-F-B-freeze.json';if(fs.existsSync(path.join(root,freezePath)))throw Error('Already frozen');
const old=read('docs/Experiment-007-E-manifest.json'),fa=read('docs/Experiment-007-F-A-manifest.json'),ef=read('docs/Experiment-007-E-freeze.json');
const preserved=[...old.SourceFiles,...old.Artifacts,...old.PreservedEvidence,...fa.Files];
for(const f of preserved)if(hash(f.Path)!==f.Sha256)throw Error('Historical hash mismatch '+f.Path);
const excluded=new Set([0,1,12345,65535,...ef.PublicSeeds.map(x=>x.Seed),...ef.SealedSeeds.map(x=>x.Seed)]);
const six=read('docs/Experiment-006F-seeds.json');for(const a of Object.values(six))for(const n of a)excluded.add(n);
const seeds=[],rejected=[];for(let i=0;seeds.length<12;i++){
 const input=`ANAM-007FB-v1/confirmatory/${i}`,digest=crypto.createHash('sha256').update(input,'ascii').digest(),seed=digest.readUInt16LE(0),entry={Index:i,Input:input,Sha256:digest.toString('hex').toUpperCase(),Seed:seed};
 if(excluded.has(seed))rejected.push(entry);else{seeds.push(entry);excluded.add(seed);}
}
fs.writeFileSync(path.join(root,'docs/Experiment-007-F-B-seeds.json'),JSON.stringify({Domain:'ANAM-007FB-v1',Seeds:seeds,RejectedCollisions:rejected},null,2),{flag:'wx'});
const extra=['docs/Experiment-007-F-B-preregistration.md','docs/Experiment-007-F-B-seeds.json','docs/Experiment-007-E-manifest.json','docs/Experiment-007-E-freeze.json','docs/Experiment-007-F-A-manifest.json',
 'tools/Anam.Experiment007FB/Anam.Experiment007FB.csproj','tools/Anam.Experiment007FB/Program.cs','tools/Anam.Experiment007FB/Experiment007FBCaseRunner.cs',
 'scripts/freeze-experiment007fb.cjs','scripts/run-experiment007fb.cjs','scripts/analyze-experiment007fb.cjs',...['Anam.Engine.dll','Anam.Core.dll','Anam.Experiments.dll','Anam.Experiment007FB.dll','Anam.Experiment007FB.runtimeconfig.json','Anam.Experiment007FB.deps.json'].map(n=>'tools/Anam.Experiment007FB/bin/Release/net10.0/'+n)];
const sources=[...new Set([...ef.Sources.map(x=>x.Path),...fa.Files.filter(x=>x.Path.startsWith('src/')).map(x=>x.Path),...extra])].map(p=>({Path:p,Sha256:hash(p)}));
const frozen={Version:1,Domain:'ANAM-007FB-v1',Stage:'FROZEN_BEFORE_SCIENTIFIC_EXECUTION',FrozenAt:new Date().toISOString(),Seeds:seeds,Tasks:[{Name:'half-adder',First:6,Second:8},{Name:'half-subtractor',First:6,Second:2},{Name:'OR+XNOR',First:14,Second:9}],Policies:['Recency','Fitness','Behavior'],Generators:['Original','Revised'],PrimaryCases:216,Attempts:256,InstructionCap:8192,TrialInstructionCap:4096,MemoryLimitBytes:536870912,CaseTimeoutSeconds:45,ProcessTimeoutSeconds:60,Sources:sources,PreservedEvidence:preserved};
fs.writeFileSync(path.join(root,freezePath),JSON.stringify(frozen,null,2),{flag:'wx'});console.log('FROZEN',seeds.map(s=>s.Seed).join(','),'sources',sources.length);
