// Read-only hash verification; no historical regeneration or target execution.
const fs=require('fs'),path=require('path'),crypto=require('crypto');const root=path.resolve(__dirname,'..');
function hash(p){return crypto.createHash('sha256').update(fs.readFileSync(path.join(root,p))).digest('hex').toUpperCase();}
function verify(rows){for(const x of rows)if(hash(x.Path)!==x.Sha256.toUpperCase())throw Error('Hash mismatch '+x.Path);}
function history(){let n=0;for(const name of ['007-E','007-F-A','007-F-B','007-F-C1']){const m=JSON.parse(fs.readFileSync(path.join(root,'docs/Experiment-'+name+'-manifest.json')));for(const [k,v]of Object.entries(m))if(k!=='SourcePreimages'&&Array.isArray(v)){const rows=v.filter(x=>x?.Path&&x.Sha256);verify(rows);n+=rows.length;}}return n;}
module.exports={root,hash,verify,history};
if(require.main===module){console.log('Historical entries verified:',history());if(process.argv.includes('--frozen')){const f=JSON.parse(fs.readFileSync(path.join(root,'docs/Experiment-007-F-C2-freeze.json')));verify(f.Sources);verify(f.Binaries);verify(f.Preserved);console.log('Frozen inputs verified');}}
