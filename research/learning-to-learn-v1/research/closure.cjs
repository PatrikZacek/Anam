const fs = require('node:fs');
const path = require('node:path');
const crypto = require('node:crypto');
const {pipeline} = require('node:stream/promises');
const zlib = require('node:zlib');
const {Readable} = require('node:stream');
const {save} = require('./plans.cjs');

function walk(dir, omit = new Set()) {
  const files = [];
  for (const item of fs.readdirSync(dir,{withFileTypes:true})) {
    if (omit.has(item.name)) continue;
    const file = path.join(dir,item.name);
    if (item.isDirectory()) files.push(...walk(file,omit));
    if (item.isFile()) files.push(file);
  }
  return files.sort();
}
async function digest(file) {
  const hash = crypto.createHash('sha256');
  for await (const chunk of fs.createReadStream(file)) hash.update(chunk);
  return hash.digest('hex');
}
async function entry(root,file) {
  return {path:path.relative(root,file).split(path.sep).join('/'), bytes:fs.statSync(file).size,
    sha256:await digest(file)};
}
async function verify(root, entries) {
  for (const wanted of entries) {
    const file = path.resolve(root,wanted.path);
    if (!file.startsWith(path.resolve(root)+path.sep) || fs.statSync(file).size !== wanted.bytes ||
        await digest(file) !== wanted.sha256) throw Error('Integrity failure '+wanted.path);
  }
}
async function main() {
  const [mode,rootArg,output] = process.argv.slice(2);
  const root = path.resolve(rootArg);
  if (mode === 'historical') {
    // Record existing evidence, including ignored results and untracked source.
    const files = walk(root,new Set(['.git','.idea','obj','bin','research']));
    const records = [];
    for (const file of files) records.push(await entry(root,file));
    save(output,{head:'f86627fa9000e21847aec6277be60d32141c3735',files:records});
  } else if (mode === 'verify') {
    const obj = JSON.parse(fs.readFileSync(output));
    await verify(root,obj.files);
    console.log('Verified '+obj.files.length+' entries');
  } else if (mode === 'freeze') {
    const grouped = {
      source:['deps','src','tools','research','plans','docs'],
      binaries:['src/Anam.L2L/bin/Release/net10.0']
    };
    const manifest = {files:[], bundles:[]};
    const omit = new Set(['obj','bin','__pycache__']);
    fs.mkdirSync(output,{recursive:true});
    for (const [name,dirs] of Object.entries(grouped)) {
      const files = dirs.flatMap(d=>walk(path.join(root,d),omit));
      if (name === 'source') {
        files.push(path.join(root,'NuGet.Config'));
        if (fs.existsSync(path.join(root,'plans/confirmation-v1.json'))) {
          for (const evidence of ['evidence/round1-selection.json','engineering/mechanics01.json',
            'evidence/selected-eng-load.json','evidence/numeric-load96.json','evidence/stress01-verified.json',
            'engineering/watchdog/fixtures-02/checks.json','evidence/development-build03/manifest.json',
            'runs/round1/manifest.json','runs/round1/histories.jsonl','evidence/historical-preimages.json']) {
            files.push(path.join(root,evidence));
          }
        }
      }
      const artifact = path.join(output,name+'.jsonl.gz');
      async function* rows() {
        for (const file of files.sort()) {
          const info = await entry(root,file);
          manifest.files.push(info);
          yield JSON.stringify({...info,base64:fs.readFileSync(file).toString('base64')})+'\n';
        }
      }
      await pipeline(Readable.from(rows()),zlib.createGzip(),fs.createWriteStream(artifact,{flags:'wx'}));
      manifest.bundles.push(await entry(root,artifact));
    }
    save(path.join(output,'manifest.json'),manifest);
  } else throw Error('Unknown closure operation');
}
if (require.main === module) main().catch(e=>{console.error(e);process.exitCode=1});
module.exports={walk,digest,entry,verify};
