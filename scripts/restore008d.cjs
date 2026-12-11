const fs=require('fs'),path=require('path'),zlib=require('zlib'),crypto=require('crypto'),readline=require('readline');
(async()=>{
 const [bundle,destination]=process.argv.slice(2);if(!bundle||!destination||fs.existsSync(destination))throw Error('Bundle and NEW destination required');
 const root=path.resolve(destination);fs.mkdirSync(root);
 const lines=readline.createInterface({input:fs.createReadStream(bundle).pipe(zlib.createGunzip()),crlfDelay:Infinity});let count=0;
 for await(const line of lines){if(!line)continue;const r=JSON.parse(line),target=path.resolve(root,r.path);if(!target.startsWith(root+path.sep))throw Error('Path traversal');const bytes=Buffer.from(r.base64,'base64');if(crypto.createHash('sha256').update(bytes).digest('hex')!==r.sha256)throw Error('Hash mismatch');fs.mkdirSync(path.dirname(target),{recursive:true});fs.writeFileSync(target,bytes,{flag:'wx'});count++;}
 console.log(JSON.stringify({restored:count}));
})().catch(e=>{console.error(e);process.exitCode=1;});
