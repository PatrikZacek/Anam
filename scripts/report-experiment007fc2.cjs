// Read-only reporting audit: separates actual archive changes from advice bytes in learner RAM.
// Adds no tests to the confirmatory family and does not modify frozen sources or analysis outputs.
const fs=require('fs'),path=require('path'),zlib=require('zlib'),crypto=require('crypto');const {root,hash,verify,history}=require('./verify-experiment007fc2.cjs');
const read=p=>JSON.parse(fs.readFileSync(path.join(root,p))),f=read('docs/Experiment-007-F-C2-freeze.json');
const results=read('docs/Experiment-007-F-C2-results.json'),analysis=read('docs/Experiment-007-F-C2-postrun-analysis.json');verify(f.Sources);verify(f.Binaries);verify(f.Preserved);
const audit=[],credit=[];function digest(x){return crypto.createHash('sha256').update(JSON.stringify(x)).digest('hex');}
for(const r of results.Primary){const tr=JSON.parse(zlib.gunzipSync(fs.readFileSync(path.join(root,r.TracePath))));const diag=analysis.Diagnostics.find(d=>d.Index===r.Index);let correctObservations=0,correctWithoutCredit=0,creditedCorrect=0,creditedIncorrect=0,protectedCorrect=0,protectedIncorrect=0;
for(const g of tr.Glial){const e=g.Endpoint===1?0:1,p=diag.Progression.find(p=>p.Candidate===g.Input.Candidate),isCorrect=!!p?.CorrectComponents[e],earned=g.Reason==='conditional-joint-improvement-not-individual-correctness';if(isCorrect){correctObservations++;if(!earned)correctWithoutCredit++;}if(earned){if(isCorrect)creditedCorrect++;else creditedIncorrect++;}if(g.Signal.Protect){const retained=diag.Progression.find(p=>p.Candidate===g.Signal.Candidate);if(retained?.CorrectComponents[e])protectedCorrect++;else protectedIncorrect++;}}
credit.push({Index:r.Index,Configuration:r.Configuration,CorrectObservations:correctObservations,CorrectWithoutConditionalCredit:correctWithoutCredit,ConditionalCreditCorrect:creditedCorrect,ConditionalCreditIncorrect:creditedIncorrect,ProtectedCorrect:protectedCorrect,ProtectedIncorrect:protectedIncorrect});
const episodes=tr.Episodes.map(e=>{const ram=Buffer.from(e.After,'hex');return{Genome:ram.subarray(138,144).toString('hex'),Archive:Buffer.concat([ram.subarray(156,157),ram.subarray(171,200),ram.subarray(244,249)]).toString('hex')};});audit.push({Index:r.Index,Configuration:r.Configuration,Seed:r.Seed,Task:r.Task,Policy:r.Policy,ArchiveHash:digest(episodes.map(x=>x.Archive)),ProposalHash:digest(episodes.map(x=>x.Genome))});}
const differences={};for(const [a,b]of [['B','A'],['C','B'],['C','D'],['D','B']]){const aa=audit.filter(x=>x.Configuration===a);differences[a+'-'+b]={ArchiveDivergentCases:aa.filter(x=>x.ArchiveHash!==audit.find(y=>y.Configuration===b&&y.Seed===x.Seed&&y.Task===x.Task&&y.Policy===x.Policy).ArchiveHash).length,ProposalDivergentCases:aa.filter(x=>x.ProposalHash!==audit.find(y=>y.Configuration===b&&y.Seed===x.Seed&&y.Task===x.Task&&y.Policy===x.Policy).ProposalHash).length};}
const quantiles=a=>{a=a.slice().sort((x,y)=>x-y);return{Min:a[0],P25:a[Math.floor((a.length-1)*.25)],Median:a[Math.floor((a.length-1)*.5)],P75:a[Math.floor((a.length-1)*.75)],P95:a[Math.floor((a.length-1)*.95)],Max:a.at(-1)};};
const distributions=f.Configurations.map(c=>{const rows=results.Primary.filter(r=>r.Configuration===c);return{Configuration:c,Evaluations:quantiles(rows.map(r=>r.Evaluations)),VmInstructions:quantiles(rows.map(r=>r.VmInstructions)),TrialInstructions:quantiles(rows.map(r=>r.TrialInstructions)),GlialUpdates:quantiles(rows.map(r=>r.GlialUpdates)),CpuMilliseconds:quantiles(rows.map(r=>r.CpuMilliseconds)),ClrAllocatedBytes:quantiles(rows.map(r=>r.ClrAllocatedBytes)),PeakWorkingSetBytes:quantiles(rows.map(r=>r.PeakWorkingSetBytes))};});
const secondaryPaired=[['B','A'],['C','B'],['C','D'],['D','B']].map(([a,b])=>({Comparison:a+'-'+b,SeedDifferences:f.Seeds.map(seed=>{const arm=c=>analysis.Diagnostics.filter(d=>d.Configuration===c&&d.Seed===seed.Seed);const total=(c,k)=>arm(c).reduce((v,d)=>v+(Array.isArray(d[k])?d[k].reduce((x,y)=>x+y,0):d[k]),0)/9;return{Seed:seed.Seed,CorrectAvailability:total(a,'RetainedComponentEpisodes')-total(b,'RetainedComponentEpisodes'),CorrectLoss:total(a,'CorrectComponentLoss')-total(b,'CorrectComponentLoss'),Discovery:total(a,'Discovered')-total(b,'Discovered'),Complement:total(a,'ComplementaryEpisodes')-total(b,'ComplementaryEpisodes')};})}));
const review={Purpose:'Archive/proposal-only comparisons exclude advice bookkeeping. Frozen full-RAM hash measures broader state divergence, not necessarily retention.',Differences:differences,Distributions:distributions,Hashes:audit,CreditDiagnostics:credit,SecondaryPairedDescriptive:secondaryPaired};
fs.writeFileSync(path.join(root,'docs/Experiment-007-F-C2-report-audit.json'),JSON.stringify(review,null,2),{flag:'wx'});
const solved=results.Primary.filter(r=>r.Solved).length,mechanisms=analysis.Mechanisms;
const table=analysis.Summaries.map(s=>`| ${s.Configuration} | ${s.Policy} | ${s.Task} | ${s.Solved}/${s.Cases} | ${s.RestrictedMeanEvaluations.toFixed(2)} | ${s.VmInstructions} | ${s.GlialUpdates} |`).join('\n');
const mt=mechanisms.map(m=>`| ${m.Configuration} | ${m.Discovered} | ${m.CasesWithDiscovery} | ${m.RetainedComponentEpisodes} | ${m.CorrectLoss} | ${m.CasesWithComplement} | ${m.Recombinations} | ${m.CorrectRecombinations} | ${m.ConditionalCredit} |`).join('\n');
const ct=analysis.Comparisons.map(c=>`| ${c.Name} | ${c.Effect} | ${c.Bootstrap95.join(' to ')} | ${c.ExactP} | ${c.HolmP} |`).join('\n');
const classes={...results.Classifications,ENDPOINT_PRESERVATION_ADVANTAGE:'NOT_ESTABLISHED',GLIAL_RETENTION_EFFECT:differences['C-B'].ArchiveDivergentCases&&differences['C-D'].ArchiveDivergentCases?'OBSERVED_ARCHIVE_RETENTION_EFFECT':'NO_ARCHIVE_RETENTION_EFFECT_OBSERVED'};
const report=`# Experiment 007-F-C2 — Glial modulation and component preservation

432/432 registered cases completed. ${solved}/432 installed complete circuits passed training, held-out validation and exact fresh-instance/independent-process replay. ${solved===0?'All configurations and policies failed to install a correct complete circuit. This is not evidence of equivalence.':''}

Freeze commit: 8ee8046. Branch: experiment/007fc2-glial-learning-validation. Historical work remains unmodified. The 1855 C1 engineering assertions and independent historical trace reproduction are engineering evidence only. C2 adds matched whole-endpoint operators and two-phase scheduling to A; B/C/D retain the C1 primary rules. No post-outcome learner changes, seed replacement, budget extension or sealed transfer.

## Registered outcomes

| Configuration | Policy | Task | Solved | Restricted mean evaluations | VM instructions | Glial updates |
|---|---|---|---:|---:|---:|---:|
${table}

All unsuccessful cases are right-censored at 256. Raw per-case counts, censor flags, held-out results, process resources and replay costs remain in results.json. The report-audit artifact gives work distributions by configuration and twelve paired seed-level secondary differences; these are descriptive, not extra confirmatory tests. Trial instructions are included in VM totals; regulatory updates are separate host work, not equivalent-cost VM instructions.

## Components and attribution

| Configuration | Distinct correct components (sum per case) | Cases discovering any | Correct component availability summed across boundaries | Correct component losses | Cases with complementary retention | All recombinations | Correct recombinations | Conditional credit events |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
${mt}

Counts use private postrun classification of valid candidates on all four logical rows. They were never learner inputs. Availability counts sum correct endpoint triples present after each attempt, so both discovery opportunities and retention duration matter; they are not independent observations or a controlled estimate of lifetime conditional on the same discovery. Unsuccessful and unchanged recombinations remain in postrun-analysis.json. Two full joint records remain the only executable archive; extra protected activity is not automatically useful retention.

Archive/proposal comparisons exclude RAM advice bytes: ${JSON.stringify(differences)}. The frozen analyzer's full-RAM decision hash also includes inert advice bookkeeping. The additional read-only reporting audit makes this distinction explicit without modifying frozen outputs or adding confirmatory tests.

## Paired uncertainty

| Comparison | Solved-fraction difference | 95% seed-cluster bootstrap | Exact sign-flip p | Holm p |
|---|---:|---|---:|---:|
${ct}

The twelve seed clusters, with all nine task/policy cells retained together, determine uncertainty. Exact replay repetitions are not samples. Degenerate zero-success bootstrap intervals do not establish equivalence or bound performance on other tasks. Component counts are secondary descriptive evidence; no unregistered significance claim is made.

## Resources

Primary VM instructions: ${results.Resources.PrimaryVmInstructions}; included trial instructions: ${results.Resources.TrialInstructions}; host glial updates: ${results.Resources.GlialUpdates}. Primary CPU: ${(results.Resources.PrimaryCpuMilliseconds/1000).toFixed(3)} seconds; CPU across all four executions per case: ${(results.Resources.AllExecutionsCpuMilliseconds/1000).toFixed(3)} seconds. Peak measured process working set: ${results.Resources.PeakWorkingSetBytes} bytes. Primary cumulative CLR allocation: ${results.Resources.PrimaryClrAllocatedBytes} bytes, including evidence serialization; this is not peak live memory.

All arms reserve the same 2112 bytes of neuron/glial/session persistent data, 65536 additional diagnostic bytes and unchanged 262144-byte legacy snapshot/fork admission ceiling. Combined admission categories reserve 327744 bytes, with program capacity 8×4096 reported separately because baseline categories overlap. Full primary code sizes are A: Recency 3535, Fitness 3559, Behavior 3828; B/C/D: 3758, 3782, 4051 bytes. Synthetic maximum-charge preflight tested four development seeds, with first activation at most 7632/8192 and retention at most 386/8192 instructions; this is fixture coverage, not exhaustive proof for every possible archive. The exact legacy admission calculation is PublicationStorageBudget + twice replacement code + twice communication storage + twice (neuron RAM + circuit code + count×266 + pending-event capacity×40 + link capacity×24 + candidate bytes) + live fabric×24 + neuron count×8. No admission ceiling was raised. Same capacity does not mean equal work.

## Independent hypothesis conclusions

H1: not established. B discovered 32 correct components and recorded 165 component-attempts of correct availability, versus 33 and 177 in A. The matched endpoint-aware control did not improve these aggregate descriptive outcomes. Lower loss counts (17 versus 18) occur alongside fewer discoveries and do not by themselves show better preservation.

H2: active regulation changes actual archive retention in ${differences['C-B'].ArchiveDivergentCases}/108 paired C/B cases and ${differences['C-D'].ArchiveDivergentCases}/108 C/D cases. C discovered 38 correct components versus 32 in B/D and recorded 226 correct component-attempts of availability versus 165. These are descriptive increases of 6 discoveries and 61 component-attempts, accompanied by 23 loss events versus 17. They support an observed change in useful-component trajectories, but do not isolate improved survival from changed discovery opportunities or establish a reliable preservation advantage.

H3: ${solved?'See the four registered paired comparisons; an observed success alone is insufficient for superiority.':'Not demonstrated: no complete installed solution in any configuration.'}

H4: ${mechanisms.some(m=>m.FunctionalReuse)?'Candidate reuse requires additional donor restoration/removal evidence before causal acceptance.':'Not demonstrated: no correct installed circuit from independently retained components.'}

H5: resource capacities were matched and actual costs measured. ${solved?'Any benefit must be judged jointly with work distributions.':'With no installed successes, there is no demonstrated functional efficiency benefit; lower cost of failure is not work-to-solution improvement.'}

## Required questions

Q1. No endpoint-preservation advantage was established: B had slightly fewer discoveries and correct-component availability than matched A (32/165 versus 33/177).

Q2. Active modulation: ${differences['C-B'].ArchiveDivergentCases} C/B and ${differences['C-D'].ArchiveDivergentCases} C/D archive trajectories differ. B/D archive and proposal differences are ${differences['D-B'].ArchiveDivergentCases}/${differences['D-B'].ProposalDivergentCases}. This separates active influence from sham overhead.

Q3. Individually correct components are discovered in ${mechanisms.map(m=>m.Configuration+': '+m.CasesWithDiscovery+'/108 cases').join('; ')}. Discoveries were sparse and highly uneven: across A/B/C/D, half-adder endpoint counts were [3,6]/[2,7]/[2,7]/[2,7]; half-subtractor [1,23]/[0,23]/[0,28]/[0,23]; OR+XNOR [0,0]/[0,0]/[1,0]/[0,0]. Preservation could matter for individual discoveries, but the components were not discovered and retained together often enough for joint assembly.

Q4. Complementary components are simultaneously available in ${mechanisms.map(m=>m.Configuration+': '+m.CasesWithComplement+'/108 cases').join('; ')}. This is availability, not proof of successful selection or publication.

Q5. Correct endpoint recombinations: ${mechanisms.map(m=>m.Configuration+': '+m.CorrectRecombinations).join('; ')}; complete installed successes: ${solved}. All failed recombinations are counted.

Q6. Active glial synthesis advantage: ${classes.GLIAL_SYNTHESIS_ADVANTAGE}. A versus C alone is not an astrocyte-specific test.

Q7. Matched modeled resources and separate cost distributions support fair accounting. ${solved?'Assess the registered functional contrasts alongside CPU and work distributions.':'No functional gain remains to establish after accounting for work.'}

Q8. Aggregate conditional credit events total ${mechanisms.reduce((s,m)=>s+m.ConditionalCredit,0)} across active/sham bookkeeping. Such credit is not individual correctness. The report-audit artifact separately counts correct endpoint observations without conditional credit, credit attached to incorrect components, and protected correct/incorrect identities. Sparse-credit mechanics and any missed useful components make reward sparsity a plausible limitation, but this experiment does not isolate reward informativeness from search and capacity.

Q9. A future richer-local-credit study would be justified by repeatable private evidence of useful local components receiving no eligible credit, or useful components lost despite discovery, plus a preregistered information-matched intervention. Use observable local activity, controlled one-endpoint interventions and aggregate outcome differences; do not expose expected labels, held-out outcomes or private per-output correctness. Compare against simpler equally resourced retention and retain separate functional, mechanistic and cost outcomes.

## Classifications

${Object.entries(classes).map(([k,v])=>'- '+k+': '+v).join('\n')}

The neutral scaffold control is redundant with the primary HALT-only initialization. Other prepared ablations were engineering-only, not extra confirmatory samples. No persistent cross-task memory, meta-learning or topology discovery was tested.

## Reproduction

Use the commands in preregistration with this binary-reproduction detail: .NET embeds the Git source revision in assembly metadata. The frozen binaries were built at dc36c7f74093d92ed2add755907e6184114b73cc, before the freeze commit. For byte-identical rebuilds, run dotnet build tools/Anam.Experiment007FC2 -c Release -p:SourceRevisionId=dc36c7f74093d92ed2add755907e6184114b73cc (same .NET SDK, source paths and frozen source files), then verify binary hashes. Rebuilding without this property after a later commit changes metadata and should correctly fail the hash guard. Build the solution, run historical/C2 preflight, verify frozen hashes, then execute the matrix in a new directory. Every case process writes a primary and fresh trace; a second process must reproduce both. Analysis reads completed outputs and creates new files; create its destination directory first. To reproduce this report, run scripts/report-experiment007fc2.cjs only where report artifacts do not already exist. Complete artifact and trace hashes are recorded in the manifest; use scripts/check-experiment007fc2-manifest.cjs to verify them. Historical and C1 evidence are neither regenerated in place nor overwritten.
`;
fs.writeFileSync(path.join(root,'docs/Experiment-007-F-C2.md'),report,{flag:'wx'});
const artifactPaths=fs.readdirSync(path.join(root,'docs')).filter(n=>n.startsWith('Experiment-007-F-C2')&&n!=='Experiment-007-F-C2-manifest.json').map(n=>'docs/'+n);
const manifest={Version:f.Version,Status:results.Status,FreezeCommit:'8ee8046',Artifacts:artifactPaths.map(p=>({Path:p,Sha256:hash(p),Bytes:fs.statSync(path.join(root,p)).size})),Sources:f.Sources,Binaries:f.Binaries,Preserved:f.Preserved,EngineeringEvidence:f.EngineeringEvidence,ReportingSources:['scripts/report-experiment007fc2.cjs','scripts/check-experiment007fc2-manifest.cjs'].map(p=>({Path:p,Sha256:hash(p)})),CaseTraces:results.Primary.flatMap(r=>[r.TracePath,r.TracePath.replace('trace.json.gz','fresh.json.gz'),r.ReplayTracePath,r.ReplayTracePath.replace('trace.json.gz','fresh.json.gz')].map(p=>({Path:p,Sha256:r.TraceSha256}))),HistoricalEntriesVerified:history(),Classifications:classes};
fs.writeFileSync(path.join(root,'docs/Experiment-007-F-C2-manifest.json'),JSON.stringify(manifest,null,2),{flag:'wx'});console.log(JSON.stringify({Classifications:classes,Differences:differences},null,2));
