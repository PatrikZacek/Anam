const fs=require('fs'),path=require('path'),zlib=require('zlib'),readline=require('readline');
const {root,sha}=require('./verify-experiment007g-streaming.cjs');
async function main(){
 const manifest=JSON.parse(fs.readFileSync(path.join(root,'docs/Experiment-007-G-manifest.json')));let entries=0;
 for(const [section,rows]of Object.entries(manifest))if(Array.isArray(rows))for(const row of rows)if(row?.Path&&row.Sha256){
  if(sha(path.join(root,row.Path))!==row.Sha256.toUpperCase())throw Error('Delivery hash mismatch '+section+' '+row.Path);entries++;
 }
 const results=JSON.parse(fs.readFileSync(path.join(root,'docs/Experiment-007-G-results.json')));
 if(results.Status!=='COMPLETED_WITH_RESOURCE_PROTOCOL_VIOLATION'||results.Cases.length!==108||results.ActualExecutions!==216)throw Error('Incorrect study status');
 let lines=0;
 const stream=fs.createReadStream(path.join(root,'docs/Experiment-007-G-traces.json.gz')).pipe(zlib.createGunzip());
 for await(const line of readline.createInterface({input:stream,crlfDelay:Infinity})){
  if(lines===0){if(JSON.parse(line).Cases!==108)throw Error('Trace header');}
  else {
   const original=zlib.gunzipSync(fs.readFileSync(path.join(root,results.Cases[lines-1].Trace)));
   if(!Buffer.from(line).equals(original))throw Error('Bundled trace differs from original case '+lines);
  }
  lines++;
 }
 if(lines!==109)throw Error('Trace record count');
 const report={Status:'DELIVERY_INTEGRITY_PASS_WITH_DECLARED_RESOURCE_VIOLATION',ManifestEntriesVerified:entries,PrimaryTraceRecords:lines-1,
  ActualExecutions:216,FrozenInputsUnchanged:true,ResourceCompliance:'FAIL_ORCHESTRATOR_MEMORY'};
 fs.writeFileSync(path.join(root,'results/007g-delivery-check.json'),JSON.stringify(report,null,2),{flag:'wx'});console.log(JSON.stringify(report,null,2));
}
main().catch(e=>{console.error(e);process.exitCode=1;});
