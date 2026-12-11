const fs=require('fs'),path=require('path'),zlib=require('zlib'),crypto=require('crypto');
const root=path.resolve(__dirname,'..'),run=path.join(root,'results/007e-confirmatory');
const publicRows=JSON.parse(fs.readFileSync(path.join(run,'public-results.json'))),sealed=JSON.parse(fs.readFileSync(path.join(run,'sealed-results.json')));
const files=[...publicRows.map(r=>({r,group:'public'})),...sealed.Rows.map(r=>({r,group:'sealed'}))].map(({r,group})=>path.join(run,group,`${r.Seed}-independent`,`${r.First}-${r.Second}-${r.Policy}.json.gz`));
async function main(){
 const out=path.join(root,'results/007e-consolidated-independent.json.gz'),output=fs.createWriteStream(out,{flags:'wx'}),gzip=zlib.createGzip({level:9});gzip.pipe(output);
 const write=b=>new Promise(resolve=>gzip.write(b)?resolve():gzip.once('drain',resolve));
 await write('{"Cases":[');for(let i=0;i<files.length;i++){if(i)await write(',');await write(zlib.gunzipSync(fs.readFileSync(files[i])))}
 await write('],"EngineeringCounterfactual":');await write(fs.readFileSync(path.join(root,'results/007e-engineering.json')));await write(',"EngineeringControls":[');
 const dir=path.join(root,'results/007e-controls-v2'),controls=fs.readdirSync(dir).filter(f=>f.endsWith('.json.gz'));
 for(let i=0;i<controls.length;i++){if(i)await write(',');await write(zlib.gunzipSync(fs.readFileSync(path.join(dir,controls[i]))))}
 await write(']}');gzip.end();await new Promise((resolve,reject)=>{output.on('finish',resolve);output.on('error',reject);gzip.on('error',reject)});
 const sha=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex').toUpperCase(),actual=sha(out),expected=sha(path.join(root,'docs/Experiment-007-E-traces.json.gz'));
 if(actual!==expected)throw Error('Consolidated replay mismatch');
 fs.writeFileSync(path.join(root,'results/007e-consolidation-verification.json'),JSON.stringify({Exact:true,Sha256:actual,ScientificCases:files.length,Source:'Independent-process scientific case traces; shared pre-scientific engineering evidence'}));console.log('PASS exact independent scientific consolidation',actual);
}
main().catch(e=>{console.error(e);process.exitCode=1});
