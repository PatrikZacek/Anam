// Streaming gzip CRC and JSON-container framing check; never materializes the full trace.
const fs=require('fs'),zlib=require('zlib');
const result=JSON.parse(fs.readFileSync('docs/Experiment-006F-results.json'));
const stream=fs.createReadStream('docs/Experiment-006F-traces.json.gz').pipe(zlib.createGunzip());
const stack=[];let quoted=false,escape=false,batches=0,records=0,bytes=0;
stream.on('data',chunk=>{
 bytes+=chunk.length;
 for(const c of chunk){
  if(quoted){if(escape)escape=false;else if(c===92)escape=true;else if(c===34)quoted=false;continue;}
  if(c===34){quoted=true;continue;}
  if(c===123||c===91){
   if(c===123&&stack.length===1&&stack[0]===91)batches++;
   if(c===123&&stack.length===3&&stack[2]===91)records++;
   stack.push(c);
  }else if(c===125||c===93){if(stack.pop()!==(c===125?123:91))throw Error('JSON delimiter mismatch');}
 }
});
stream.on('error',e=>{console.error(e);process.exitCode=1;});
stream.on('end',()=>{
 if(quoted||escape||stack.length||batches!==result.Batches.length||records!==result.Cases.length)throw Error('Incomplete consolidated trace');
 console.log(JSON.stringify({GzipCrcVerified:true,JsonContainerFramingVerified:true,Batches:batches,Records:records,UncompressedBytes:bytes}));
});
