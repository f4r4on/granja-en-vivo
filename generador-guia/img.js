const fs=require('fs'),z=require('zlib'),path=require('path');
exports.load=n=>{const b=fs.readFileSync(path.join(__dirname,'tex',n.replace(/[\\/]/g,'__').replace(/ /g,'_')+'.bin'));let p=0;const v=()=>{let r=0,s=0,c;do{c=b[p++];r|=(c&127)<<s;s+=7}while(c&128);return r};
const n2=v();for(let i=0;i<n2;i++){const l=v();p+=l+4}v();v();const f=b.readInt32LE(p),w=b.readInt32LE(p+4),h=b.readInt32LE(p+8);p+=16;const sz=b.readInt32LE(p);p+=4;if(f!==0)throw Error('fmt '+f);const d=Buffer.from(b.subarray(p,p+sz));
for(let i=0;i<d.length;i+=4){const a=d[i+3];if(a&&a<255)for(let k=0;k<3;k++)d[i+k]=Math.min(255,Math.round(d[i+k]*255/a))}return{w,h,d}};
exports.make=(w,h)=>({w,h,d:Buffer.alloc(w*h*4)});
exports.blit=(s,sx,sy,w,h,t,tx,ty)=>{if(!s||!t)return;/* imagen que no está en esta versión */for(let y=0;y<h;y++)for(let x=0;x<w;x++){const X=sx+x,Y=sy+y;if(X<0||Y<0||X>=s.w||Y>=s.h)continue;const i=(Y*s.w+X)*4;if(!s.d[i+3])continue;s.d.copy(t.d,((ty+y)*t.w+tx+x)*4,i,i+4)}};
exports.crop=(s,x,y,w,h)=>{const t=exports.make(w,h);exports.blit(s,x,y,w,h,t,0,0);return t};
exports.scale=(s,k)=>{const t=exports.make(s.w*k,s.h*k);for(let y=0;y<t.h;y++)for(let x=0;x<t.w;x++)s.d.copy(t.d,(y*t.w+x)*4,((y/k|0)*s.w+(x/k|0))*4,((y/k|0)*s.w+(x/k|0))*4+4);return t};
const T=[];for(let i=0;i<256;i++){let c=i;for(let k=0;k<8;k++)c=c&1?0xedb88320^(c>>>1):c>>>1;T[i]=c>>>0}
const crc=b=>{let c=~0>>>0;for(const x of b)c=T[(c^x)&255]^(c>>>8);return(~c)>>>0};
const ch=(t,d)=>{const b=Buffer.alloc(12+d.length);b.writeUInt32BE(d.length);b.write(t,4,'latin1');d.copy(b,8);b.writeUInt32BE(crc(b.subarray(4,8+d.length)),8+d.length);return b};
exports.png=s=>{const r=Buffer.alloc((s.w*4+1)*s.h);for(let y=0;y<s.h;y++)s.d.copy(r,y*(s.w*4+1)+1,y*s.w*4,(y+1)*s.w*4);const h=Buffer.alloc(13);h.writeUInt32BE(s.w);h.writeUInt32BE(s.h,4);h[8]=8;h[9]=6;return Buffer.concat([Buffer.from([137,80,78,71,13,10,26,10]),ch('IHDR',h),ch('IDAT',z.deflateSync(r,{level:9})),ch('IEND',Buffer.alloc(0))])};
