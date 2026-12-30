const fs=require('fs');
exports.parse=n=>{const b=fs.readFileSync('tex/Maps__'+n+'.bin');let p=b.indexOf('tBIN10');if(p<0)throw Error('no tbin '+n);p+=6;
const i=()=>{const v=b.readInt32LE(p);p+=4;return v},s=()=>{const l=i(),v=b.toString('latin1',p,p+l);p+=l;return v},by=()=>b[p++];
const props=()=>{const o={};for(let c=i();c--;){const k=s(),t=by();o[k]=t===0?by():t===1?i():t===2?(p+=4,b.readFloatLE(p-4)):s()}return o};
s();s();const m={props:props(),sheets:{},layers:{}};
for(let c=i();c--;){const id=s();s();const img=s(),w=i(),h=i(),tw=i(),th=i();i();i();i();i();props();m.sheets[id]={img,w,h}}
for(let c=i();c--;){const id=s();by();s();const w=i(),h=i();i();i();props();const g=[];let sh='';m.w??=w;m.h??=h;
const st=()=>{const ix=i();by();const pr=props();return{sh,ix,pr}};
for(let y=0;y<h;y++)for(let x=0;x<w;){const c=String.fromCharCode(by());if(c==='N')x+=i();else if(c==='T'){sh=s()}else if(c==='S'){g[y*w+x]=st();x++}else if(c==='A'){i();let n=i(),f;const keep=sh;while(n){const d=String.fromCharCode(by());if(d==='T')sh=s();else{const t=st();f??=t;n--}}const pr=props();f.pr={...f.pr,...pr};g[y*w+x]=f;x++}else throw Error(n+' cmd '+c)}
m.layers[id]={w,h,g}}return m};
