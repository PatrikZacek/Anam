const fs=require('fs'),path=require('path'),zlib=require('zlib'),crypto=require('crypto');
const root=path.resolve(__dirname,'..'),out=path.resolve(process.argv[2]);
if(fs.existsSync(out))throw Error('Refusing existing output directory');
const freeze=JSON.parse(fs.readFileSync(path.join(root,'docs/Experiment-007-G-freeze.json')));
const packed=fs.readFileSync(path.join(root,freeze.SourceBundle.Path));
const hash=b=>crypto.createHash('sha256').update(b).digest('hex').toUpperCase();
if(hash(packed)!==freeze.SourceBundle.Sha256)throw Error('Source/runtime bundle hash mismatch');
const bundle=JSON.parse(zlib.gunzipSync(packed));fs.mkdirSync(out,{recursive:true});
for(const x of bundle.Files){
 const target=path.resolve(out,x.Path);if(!target.startsWith(out+path.sep))throw Error('Invalid bundle path');
 const bytes=Buffer.from(x.Base64,'base64');if(hash(bytes)!==x.Sha256)throw Error('Invalid bundle entry hash');
 fs.mkdirSync(path.dirname(target),{recursive:true});fs.writeFileSync(target,bytes,{flag:'wx'});
}
fs.writeFileSync(path.join(out,'docs/Experiment-007-G-freeze.json'),JSON.stringify(freeze,null,2),{flag:'wx'});
console.log('Restored frozen sources and exact binaries. Run scripts/run-experiment007g.cjs with a fresh output directory and --detached. Historical artifacts are not copied or reverified by detached reproduction.');
