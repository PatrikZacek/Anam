// Postrun engineering repair: bounded-buffer preservation verification.
// The original preregistered verifier remains byte-for-byte unchanged.
const fs=require('fs'),path=require('path'),crypto=require('crypto');
const root=path.resolve(__dirname,'..'),buffer=Buffer.allocUnsafe(1024*1024);
function sha(file){const hash=crypto.createHash('sha256'),fd=fs.openSync(file,'r');try{let n;while((n=fs.readSync(fd,buffer,0,buffer.length,null))>0)hash.update(buffer.subarray(0,n));}finally{fs.closeSync(fd);}return hash.digest('hex').toUpperCase();}
function historical(){
 const baseline=JSON.parse(fs.readFileSync(path.join(root,'docs/Experiment-007-G-preserved/before.json')));let count=0,relocated=[];
 for(const x of baseline.Files){let file=path.join(root,x.Path);if(sha(file)!==x.Sha256.toUpperCase()){
  file=path.join(root,'docs/Experiment-007-G-preserved',path.basename(x.Path));
  if(!x.Path.startsWith('src/Anam.Engine/')||!fs.existsSync(file)||sha(file)!==x.Sha256.toUpperCase())throw Error('Historical preservation mismatch '+x.Path);
  relocated.push({Path:x.Path,Preserved:path.relative(root,file).replaceAll('\\','/'),Sha256:x.Sha256});
 }count++;}
 let entries=0;
 for(const tag of ['007-E','007-F-A','007-F-B','007-F-C1','007-F-C2']){
  const m=JSON.parse(fs.readFileSync(path.join(root,`docs/Experiment-${tag}-manifest.json`)));
  for(const [key,value]of Object.entries(m))if(key!=='SourcePreimages'&&Array.isArray(value))for(const x of value)if(x?.Path&&x.Sha256){
   if(sha(path.join(root,x.Path))!==x.Sha256.toUpperCase()){
    const replacement=relocated.find(r=>r.Path===x.Path);if(!replacement||replacement.Sha256.toUpperCase()!==x.Sha256.toUpperCase())throw Error('Manifest mismatch '+x.Path);
   }entries++;
  }
 }
 return {BaselineFiles:count,HistoricalManifestEntries:entries,Relocated:relocated};
}
module.exports={root,sha,historical};
if(require.main===module)console.log(JSON.stringify(historical(),null,2));
