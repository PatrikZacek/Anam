const fs=require('fs'),path=require('path'),cp=require('child_process'),crypto=require('crypto');
const root=path.resolve(__dirname,'..');
const sha=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex').toUpperCase();
function historical(){
 const baseline=JSON.parse(fs.readFileSync(path.join(root,'docs/Experiment-007-G-preserved/before.json')));let count=0,relocated=[];
 for(const x of baseline.Files){let file=path.join(root,x.Path);if(sha(file)!==x.Sha256.toUpperCase()){
  file=path.join(root,'docs/Experiment-007-G-preserved',path.basename(x.Path));
  if(!x.Path.startsWith('src/Anam.Engine/')||!fs.existsSync(file)||sha(file)!==x.Sha256.toUpperCase())throw Error('Historical preservation mismatch '+x.Path);
  relocated.push({Path:x.Path,Preserved:path.relative(root,file).replaceAll('\\','/'),Sha256:x.Sha256});
 }count++;}
 // Verify all originally recorded historical artifact entries, using only the documented engine preimages when necessary.
 let entries=0;
 for(const tag of ['007-E','007-F-A','007-F-B','007-F-C1','007-F-C2']){
  const m=JSON.parse(fs.readFileSync(path.join(root,`docs/Experiment-${tag}-manifest.json`)));
  for(const [key,value]of Object.entries(m))if(key!=='SourcePreimages'&&Array.isArray(value))for(const x of value)if(x?.Path&&x.Sha256){
   let file=path.join(root,x.Path);if(sha(file)!==x.Sha256.toUpperCase()){
    const replacement=relocated.find(r=>r.Path===x.Path);if(!replacement||replacement.Sha256.toUpperCase()!==x.Sha256.toUpperCase())throw Error('Manifest mismatch '+x.Path);
   }entries++;
  }
 }
 return {BaselineFiles:count,HistoricalManifestEntries:entries,Relocated:relocated};
}
function run(label,args,out,extra={}){
 const r=cp.spawnSync('dotnet',args,{cwd:root,encoding:'utf8',windowsHide:true,timeout:180000,maxBuffer:16*1024*1024,env:{...process.env,...extra}});
 fs.writeFileSync(path.join(out,label+'.log'),(r.stdout||'')+'\n'+(r.stderr||''),{flag:'wx'});
 if(r.status!==0)throw Error(label+' failed '+(r.error?.message||r.status));console.log('PASS '+label);
}
if(require.main===module){
 const out=path.resolve(process.argv[2]);if(fs.existsSync(out))throw Error('Refusing existing output directory');fs.mkdirSync(out,{recursive:true});
 const preserved=historical();fs.writeFileSync(path.join(out,'preservation.json'),JSON.stringify(preserved,null,2));console.log('PASS historical preservation',preserved.HistoricalManifestEntries);
 run('build-historical',['build','tests/Anam.HistoricalReplay'],out);
 const dll='tests/Anam.HistoricalReplay/bin/Debug/net10.0/Anam.HistoricalReplay.dll';
 const groups=['AnamTests','CoreTests','Experiment003Tests','Experiment003BTests','Experiment004Tests','Experiment004TeacherTests','Experiment005Tests','Experiment006Tests','Experiment006CircuitTests','Experiment006SynthesisTests','Experiment006DTests','Experiment006ETests','Experiment006FTests','Experiment007FeasibilityTests','Experiment007BTests','Experiment007CTests','Experiment007DTests','Experiment007ETests','Experiment007FC2Tests'];
 for(const g of groups)run(g,[dll,g],out,g==='Experiment006FTests'?{DOTNET_GCHeapHardLimit:'0x18000000',DOTNET_GCConserveMemory:'9'}:{});
 fs.writeFileSync(path.join(out,'result.json'),JSON.stringify({Status:'PASS',Groups:groups,HistoricalMatricesReplayed:false,Preservation:preserved},null,2));
}
module.exports={root,sha,historical};
