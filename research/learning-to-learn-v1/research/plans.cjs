// Development schedules are domain-separated from the post-selection random panel.
const fs = require('node:fs');
const path = require('node:path');
const crypto = require('node:crypto');

function histories(domain, perAxis, mismatch, key = 'ANAM-L2L-01/development') {
  return Array.from({length: perAxis * 2}, (_, i) => {
    const id = domain + '-' + String(i + 1).padStart(3, '0');
    const seed = crypto.createHmac('sha256', key).update(id).digest('hex');
    return {id, seed, axis: i % 2, mismatch};
  });
}

function configuration(id, mode, bound, branches = [id]) {
  return {id, mode, bound, branches: branches.map(name => ({
    id: name, retainRegulator: !name.endsWith('-reset') && name !== 'B'
  }))};
}
function plan(panel, hs, configurations) {
  return {panel, histories: hs, configurations, instructionCap: 2000000,
    deliveryCap: 8192, traceCap: 320000, vmAuditCap: 160000};
}
function save(file, value) {
  fs.mkdirSync(path.dirname(file), {recursive: true});
  fs.writeFileSync(file, JSON.stringify(value, null, 2) + '\n', {flag: 'wx'});
}
module.exports = {histories, configuration, plan, save};
