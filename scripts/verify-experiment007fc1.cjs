// Engineering-only validation. Refuses existing output directories. Never launches C2 or a sealed panel.
const fs=require('fs'),path=require('path'),cp=require('child_process'),crypto=require('crypto');
const root=path.resolve(__dirname,'..');
const out=path.resolve(process.argv[2]||path.join(root,'results','007fc1-validation'));
if(fs.existsSync(out))throw Error('Refusing existing output directory: '+out);
fs.mkdirSync(out,{recursive:true});
const sha=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex').toUpperCase();
const report={Version:'007FC1-engineering-v1',HistoricalManifests:[],Commands:[],ScientificCases:0};
function run(name,args,timeout=240000){
 const runtime=name==='Experiment006FTests'?{DOTNET_GCHeapHardLimit:'0x18000000',DOTNET_GCConserveMemory:'9'}:{};
 const p=cp.spawnSync('dotnet',args,{cwd:root,encoding:'utf8',windowsHide:true,timeout,maxBuffer:16*1024*1024,env:{...process.env,...runtime}});
 fs.writeFileSync(path.join(out,name+'.log'),(p.stdout||'')+'\n'+(p.stderr||''),{flag:'wx'});
 const row={Name:name,Arguments:args,Runtime:runtime,ExitCode:p.status,Error:p.error?.message};report.Commands.push(row);
 fs.writeFileSync(path.join(out,'validation.json'),JSON.stringify(report,null,2));
 if(p.status!==0)throw Error(name+' failed; retained '+path.join(out,name+'.log'));
 console.log('PASS '+name);
}
for(const name of ['007-E','007-F-A','007-F-B']){
 const manifest=JSON.parse(fs.readFileSync(path.join(root,'docs/Experiment-'+name+'-manifest.json')));let count=0;
 for(const [section,value] of Object.entries(manifest))if(section!=='SourcePreimages'&&Array.isArray(value))for(const row of value)if(row.Path&&row.Sha256){
   if(sha(path.join(root,row.Path))!==row.Sha256.toUpperCase())throw Error('Historical hash mismatch '+row.Path);count++;
 }
 report.HistoricalManifests.push({Name:name,Entries:count,Exact:true});console.log('PASS historical hashes '+name+' '+count);
}
run('build-historical',['build','tests/Anam.HistoricalReplay/Anam.HistoricalReplay.csproj']);
const historical='tests/Anam.HistoricalReplay/bin/Debug/net10.0/Anam.HistoricalReplay.dll';
for(const name of ['AnamTests','CoreTests','Experiment003Tests','Experiment003BTests','Experiment004Tests','Experiment004TeacherTests',
 'Experiment005Tests','Experiment006Tests','Experiment006CircuitTests','Experiment006SynthesisTests','Experiment006DTests','Experiment006ETests',
 'Experiment006FTests','Experiment007FeasibilityTests','Experiment007BTests','Experiment007CTests','Experiment007DTests','Experiment007ETests'])run(name,[historical,name]);
run('007FB-frozen-preflight',['tools/Anam.Experiment007FB/bin/Release/net10.0/Anam.Experiment007FB.dll','preflight']);
run('007FA-frozen-coverage',['tools/Anam.Coverage/bin/Release/net10.0/Anam.Coverage.dll',path.join(out,'historical-coverage')],600000);
const coverage=path.join(out,'historical-coverage/Experiment-007-F-A-coverage.json');
const rawCoverage=JSON.parse(fs.readFileSync(coverage)),frozenCoverage=JSON.parse(fs.readFileSync(path.join(root,'docs/Experiment-007-F-A-coverage.json')));
report.HistoricalCoverage={Sha256:sha(coverage),ExactCensus:JSON.stringify(rawCoverage.Census)===JSON.stringify(frozenCoverage.Census)&&rawCoverage.Version===frozenCoverage.Version,
 ReportOnlyFields:['ComparisonConvention','Differences'],TraceSha256:sha(path.join(out,'historical-coverage/Experiment-007-F-A-traces.json.gz'))};
report.HistoricalCoverage.ExactTrace=report.HistoricalCoverage.TraceSha256===sha(path.join(root,'docs/Experiment-007-F-A-traces.json.gz'));
if(!report.HistoricalCoverage.ExactCensus||!report.HistoricalCoverage.ExactTrace)throw Error('Historical coverage or trace mismatch');
run('build-glial',['build','tests/Anam.Glial.Tests/Anam.Glial.Tests.csproj']);
const glial='tests/Anam.Glial.Tests/bin/Debug/net10.0/Anam.Glial.Tests.dll';
run('glial-primary',[glial,path.join(out,'primary')]);run('glial-independent-replay',[glial,path.join(out,'replay')]);
report.TraceSha256=sha(path.join(out,'primary/traces.json.gz'));
report.IndependentReplay=report.TraceSha256===sha(path.join(out,'replay/traces.json.gz'));
if(!report.IndependentReplay)throw Error('Glial trace replay mismatch');
report.Status='ENGINEERING_VALIDATION_PASS';
fs.writeFileSync(path.join(out,'validation.json'),JSON.stringify(report,null,2));
console.log(report.Status+' '+report.TraceSha256);
