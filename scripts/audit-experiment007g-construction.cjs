// Independent postrun reconstruction of already registered generator/operator/retention rules.
// No target labels or correctness classifications are used here.
function check(ok,label){if(!ok)throw Error('007G construction audit: '+label);}
function draw(seed,counter,domain){
 let l=((counter&255)+(seed&255)+37*domain)&255,r=((counter>>8)+(seed>>8)+73*domain)&255,k=((seed&255)+29*domain)&255;
 for(let i=0;i<6;i++){let z=(17*r+k)&255,f=((z<<4)|(z>>4))&255;[l,r]=[r,(l+f)&255];k=(k+29)&255;}
 return r%149;
}
function auditConstruction(trace){
 let proposals=0,draws=0,retentions=0,forcedRestarts=0;const operations={Restart:0,Substitution:0,Reorder:0};
 for(const phase of trace.Phases){
  const b=Buffer.from(phase.Before,'hex'),a=Buffer.from(phase.After,'hex'),prior=b[135]+256*b[136],id=a[135]+256*a[136];
  if(id===prior+1){
   proposals++;const random=Array.from({length:11},(_,d)=>draw(trace.Seed,id,d));
   check(a.subarray(160,171).equals(Buffer.from(random)),`eleven generator domains proposal ${id}`);draws+=11;
   let endpoint=b[133];if(trace.Variant!=='J'){if(b[178]===4)endpoint=3;else if(b[188]===4)endpoint=0;}
   check(a[153]===endpoint&&a[133]===3-b[133],`endpoint selection ${id}`);
   const tokens=b[132]===0?[121,0,0,121,0,0]:[...b.subarray(171,174),...b.subarray(181,184)];
   const occupied=b[191+endpoint/3]===1,nominal=random[6]%4,op=occupied?nominal:0;
   check(a[152]===nominal,`nominal operation provenance ${id}`);
   if(!occupied&&nominal!==0)forcedRestarts++;
   if(op===0){operations.Restart++;tokens.splice(endpoint,3,...random.slice(0,3));}
   else if(op===3){operations.Reorder++;const p=endpoint+random[8]%3;[tokens[endpoint],tokens[p]]=[tokens[p],tokens[endpoint]];}
   else {operations.Substitution++;tokens[endpoint+random[8]%3]=random[9];}
   check(a.subarray(138,144).equals(Buffer.from(tokens)),`selected operator bytes ${id}`);
  }
  if(b[137]!==2||b[244]!==0)continue;
  const expected=Buffer.from(b.subarray(171,193));
  if(trace.Variant==='P'&&b[154]===0){check(a.subarray(171,193).equals(expected),'First probe cannot retain');continue;}
  const endpoint=b[153]/3,slot=endpoint*10,valid=b[145]===1&&(trace.Variant!=='P'||b[159]===1);
  const reward=trace.Variant==='P'?b[158]+b[144]:b[144];
  const accept=valid&&(trace.Variant==='J'?b[156]===0||reward>b[246]:b[191+endpoint]===0||reward>b[178+10*endpoint]);
  if(accept){
   for(let i=0;i<3;i++)expected[slot+i]=b[138+3*endpoint+i];
   for(let row=0;row<4;row++)expected[slot+3+row]=b[207+5*endpoint+10*row];
   expected[slot+7]=reward;expected[slot+8]=b[135];expected[slot+9]=b[136];expected[20+endpoint]=1;
  }
  check(a.subarray(171,193).equals(expected),`retention at proposal ${prior}`);retentions++;
 }
 return {Proposals:proposals,VerifiedGeneratorDraws:draws,VerifiedRetentionDecisions:retentions,ActualOperations:operations,EmptySlotForcedRestarts:forcedRestarts,
  Note:'RAM[152] records the nominal sampled operator. Empty-slot restart override is reconstructed from occupancy; all actual constructed tokens are checked.'};
}
module.exports={auditConstruction};
