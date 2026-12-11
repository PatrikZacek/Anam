const path = require('node:path');
const {histories, configuration:c, plan, save} = require('./plans.cjs');
const directory = path.resolve(process.argv[2]);
const adaptive = bound => c('adapt'+bound, 'adaptive', bound, ['adapt'+bound,'adapt'+bound+'-reset']);
const configurations = [c('last','last',1),c('historical3','accumulator',3),
  c('axis0','axis0',12),c('axis1','axis1',12),c('pooled','symmetric',12),
  c('prior0-1','fixed0',1),c('prior1-1','fixed1',1),
  c('prior0-4','fixed0',4),c('prior1-4','fixed1',4),
  adaptive(1),adaptive(4)];
save(path.join(directory,'stress.json'), plan('development-stress',
  histories('stress',1,false), configurations));
save(path.join(directory,'round1.json'), plan('development-round1',
  [...histories('r1-matched',12,false),...histories('r1-mismatch',6,true)], configurations));
