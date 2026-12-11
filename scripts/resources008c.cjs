'use strict';
// Separate additive correction: never rewrites historical 008-B reports or sidecars.
const fs = require('fs'), path = require('path'), crypto = require('crypto');
function hash(file) {
  const h = crypto.createHash('sha256'), b = Buffer.alloc(65536), fd = fs.openSync(file, 'r');
  try { let n; while ((n = fs.readSync(fd, b, 0, b.length, null))) h.update(b.subarray(0, n)); }
  finally { fs.closeSync(fd); } return h.digest('hex');
}
function summarize(directory) {
  const records = fs.readdirSync(directory).filter(n => /^build.*\.resources\.json$/.test(n)).sort().map(name => {
    const file = path.join(directory, name), r = JSON.parse(fs.readFileSync(file));
    const valid = r.status === 'PASS' && r.exitCode === 0 && r.trackChildren === true && r.samples > 0 && Number.isFinite(r.sumPeakSampledBytes) && r.sumPeakSampledBytes > 0;
    return { path: file.replaceAll('\\', '/'), sha256: hash(file), valid, status: r.status, samples: r.samples, sampledPeakBytes: valid ? r.sumPeakSampledBytes : null,
      conservativePeakBytes: Number.isFinite(r.conservativeSumWithWatchdogLifetimePeakBytes) && r.conservativeSumWithWatchdogLifetimePeakBytes > 0 ? r.conservativeSumWithWatchdogLifetimePeakBytes : null };
  });
  const valid = records.filter(r => r.valid);
  return { status: valid.length ? 'MEASURED' : 'NOT_MEASURED', maximumSampledBytes: valid.length ? Math.max(...valid.map(r => r.sampledPeakBytes)) : null, records,
    limitation: 'Sampled process-tree plus watchdog sum, not an OS-enforced allocation ceiling. Missing conservative fields remain null; no fabricated zero or Infinity.',
    exportDefect: '008-B packaging searched top-level results for build sidecars, but measured builds reside in results/experiment-008-b-validation. Math.max of the empty selection produced -Infinity. Historical report is unchanged.' };
}
if (require.main === module) {
  const [directory, output] = process.argv.slice(2); if (!directory || !output) throw Error('directory and new output required');
  fs.writeFileSync(output, JSON.stringify(summarize(directory), null, 2), { flag: 'wx' });
}
module.exports = { summarize, hash };
