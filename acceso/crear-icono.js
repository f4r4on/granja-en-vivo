// Icono propio (una casita), sin gráficos del juego. Uso: node crear-icono.js
const z=require('zlib'),fs=require('fs'),path=require('path');
const G16=`................
.......KK.......
......KRRK......
.....KRrRRK.KK..
....KRrRRRRKBK..
...KRrRRRRRRKK..
..KRrRRRRRRRRK..
.KRRRRRRRRRRRRK.
.KKKKKKKKKKKKKK.
..KWWWWWWWWWWK..
..KWYYWWBBBWWK..
..KWYYWWBbBWWK..
..KWWWWWBBBWWK..
.GKWWWWWBBBWWKG.
GGGGGGGGGGGGGGGG
.gggggggggggggg.`.split('\n');
const C={K:[74,36,16],R:[196,62,44],r:[232,112,82],W:[250,220,160],Y:[110,190,240],B:[140,80,36],b:[250,210,70],G:[96,176,60],g:[52,120,44]};
const crc=b=>{let c=~0;for(const x of b){c^=x;for(let k=0;k<8;k++)c=c&1?c>>>1^0xedb88320:c>>>1}return~c>>>0};
const trozo=(t,d)=>{const n=Buffer.alloc(4),c=Buffer.alloc(4),b=Buffer.concat([Buffer.from(t),d]);n.writeUInt32BE(d.length);c.writeUInt32BE(crc(b));return Buffer.concat([n,b,c])};
const Q=`....KK....
...KRRKKK.
..KRrRRKK.
.KRRRRRRK.
KKKKKKKKKK
.KWWWWWWK.
.KWYWBBWK.
.KWWWBBWK.
.KKKKKKKK.`.split('\n');
function png(t,P=G16,w=t,e=t/16){const f=Buffer.alloc((w*4+1)*t);for(let y=0;y<t;y++)for(let x=0;x<w;x++){const c=C[P[y/e|0][x/e|0]];if(c)f.set([...c,255],y*(w*4+1)+1+x*4)}
  const h=Buffer.alloc(13);h.writeUInt32BE(w,0);h.writeUInt32BE(t,4);h[8]=8;h[9]=6;return Buffer.concat([Buffer.from([137,80,78,71,13,10,26,10]),trozo('IHDR',h),trozo('IDAT',z.deflateSync(f)),trozo('IEND',Buffer.alloc(0))])}
const T=[16,32,48,256],I=T.map(t=>png(t)),cab=Buffer.alloc(6+16*T.length);cab.writeUInt16LE(1,2);cab.writeUInt16LE(T.length,4);let o=cab.length;
I.forEach((b,i)=>{const p=6+16*i;cab[p]=cab[p+1]=T[i]&255;cab.writeUInt16LE(1,p+4);cab.writeUInt16LE(32,p+6);cab.writeUInt32LE(b.length,p+8);cab.writeUInt32LE(o,p+12);o+=b.length});
fs.writeFileSync(path.join(__dirname,'icono.ico'),Buffer.concat([cab,...I]));fs.writeFileSync(path.join(__dirname,'icono.png'),I[0]);
// Para macOS: mismo dibujo en los tamaños que pide su formato
const M=[['ic07',128],['ic08',256],['ic09',512],['ic11',32],['ic12',64]].map(([n,t])=>{const p=png(t),c=Buffer.alloc(8);c.write(n,'latin1');c.writeUInt32BE(p.length+8,4);return Buffer.concat([c,p])}),mc=Buffer.alloc(8);mc.write('icns','latin1');mc.writeUInt32BE(8+M.reduce((s,b)=>s+b.length,0),4);fs.writeFileSync(path.join(__dirname,'icono.icns'),Buffer.concat([mc,...M]));
fs.writeFileSync(path.join(__dirname,'pestana.png'),png(9,Q,10,1));if(process.argv[2])fs.writeFileSync(process.argv[2],I[3]);
