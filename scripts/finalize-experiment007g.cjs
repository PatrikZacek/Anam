const fs=require('fs'),path=require('path');
const {root,sha}=require('./verify-experiment007g-streaming.cjs');
const file=path.join(root,'docs/Experiment-007-G-manifest.json'),m=JSON.parse(fs.readFileSync(file));
if(m.Finalized)throw Error('Refusing already finalized manifest');let verified=0;
for(const value of Object.values(m))if(Array.isArray(value))for(const x of value)if(x?.Path&&x.Sha256){if(sha(path.join(root,x.Path))!==x.Sha256.toUpperCase())throw Error('Hash mismatch '+x.Path);verified++;}
const entry=p=>({Path:p,Sha256:sha(path.join(root,p))});
for(const name of ['analysis','report','delivery']){const x=JSON.parse(fs.readFileSync(path.join(root,`results/007g-${name}-resources.json`)));if(x.ExitCode!==0||x.ResourceFailure||x.PeakWorkingSetBytes>536870912)throw Error('Postprocessing guard '+name);}
m.ReportingSources.push(entry('scripts/check-experiment007g-delivery.cjs'),entry('scripts/finalize-experiment007g.cjs'));
m.FinalVerificationEvidence=['results/007g-delivery-check.json','results/007g-report-resources.json','results/007g-delivery-resources.json'].map(entry);
m.Finalized={ExistingEntriesVerified:verified,AddedEvidenceAndSourceEntries:5,FrozenStudyUnchanged:true,OriginalResourceViolationRetained:true};
fs.writeFileSync(file,JSON.stringify(m,null,2));console.log(JSON.stringify(m.Finalized));
