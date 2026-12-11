'use strict';
const assert=require('assert'),s=require('./statistics008c2.cjs');
assert.equal(s.signP([0,0]),1);assert.equal(s.signP([1,1,1,1]),1/16);assert.equal(s.signP([-1,-1]),1);assert.deepEqual(s.holm([.01,.03,.04,.2]),[.04,.09,.09,.2]);
const o=[{context:1,expected:true,response:'positive',latency:2},{context:1,expected:false,response:'none',latency:null},{context:2,expected:true,response:'late',latency:4},{context:2,expected:false,response:'invalid',latency:null}].map(x=>({...x,stage:'C',category:'endpoint',intervention:'none'}));
assert.equal(s.score(o,'C').balancedAccuracy,.5);assert.equal(s.score(o,'C').late,1);assert.equal(s.score(o,'C').invalid,1);
const rows=Array.from({length:40},()=>[.5,.5,0,1]);assert.deepEqual(s.bootstrap(rows),[[.5,.5],[.5,.5],[0,0],[1,1]]);
const synthetic=[];for(let index=0;index<40;index++)for(const condition of ['S0','SC','SSC','DATA','SHUFFLED','FSM']){const ba=['S0','SHUFFLED'].includes(condition)?.5:1;synthetic.push({index,condition,endpoints:Object.fromEntries(['A','B','C','D','E','F'].map(stage=>[stage,{all:{balancedAccuracy:ba},A:{balancedAccuracy:ba},B:{balancedAccuracy:ba}}]))});}
assert.equal(s.analyze(synthetic).functionalPass,true);for(const c of synthetic.filter(c=>c.condition==='SC'))c.endpoints.E.A.balancedAccuracy=.5;assert.equal(s.analyze(synthetic).functionalPass,false);
console.log('PASS: exact sign, Holm, strict late/invalid scoring, degenerate stratified bootstrap');
