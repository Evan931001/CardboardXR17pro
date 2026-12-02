import fs from 'node:fs';
import vm from 'node:vm';
import * as THREE from '../docs/door-generator/vendor/three.core.js';
const html=fs.readFileSync(new URL('../Reference/Flight/original.html',import.meta.url),'utf8');
const physics=html.slice(html.indexOf('const FS ='),html.indexOf('</script>',html.indexOf('const FS =')));
const pilot=html.slice(html.indexOf('const AP ='),html.indexOf('</script>',html.indexOf('const AP =')));
const context=vm.createContext({THREE,Math});
vm.runInContext(physics+pilot+';globalThis.FS=FS;globalThis.AP=AP',context);
for(const mode of ['runway','air','auto','route']) {
 const {FS,AP}=context,s=FS.create(),ap=AP.create();
 const env={ground:()=>30,wind:(_,v)=>v.set(0,0,0)};
 const cfg={A:{x:0,z:0,half:1000},B:{x:2500,z:-9500,half:1000},gy:30};
 mode==='air'?FS.placeAir(s,0,944,700,0,90):FS.placeRunway(s,0,30,905,0);
 if(mode==='auto'||mode==='route')AP.engageAuto(ap,s,env,cfg);
 else if(mode==='runway'){s.ctl.brake=0;s.ctl.thr=1;s.ctl.flapTarget=1/3;}
 for(let i=0;i<(mode==='route'?120*900:mode==='auto'?7200:1200);i++){if((mode==='auto'||mode==='route')&&i%4===3)AP.update(ap,s,1/30,env,cfg);FS.step(s,1/120,env);if(s.crashed||ap.done)break;}
 console.log(JSON.stringify({mode,p:s.p.toArray(),v:s.v.toArray(),q:s.q.toArray(),fuel:s.fuel,crashed:s.crashed,phase:ap.phase}));
}
