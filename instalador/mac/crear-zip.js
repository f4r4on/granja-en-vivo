// Uso: node crear-zip.js <salida.zip>. A mano porque el .command necesita el permiso de ejecución de Unix, que PowerShell no sabe guardar en un zip.
const fs=require('fs'),path=require('path'),z=require('zlib');
const lf=f=>Buffer.from(fs.readFileSync(path.join(__dirname,f),'utf8').replace(/\r\n/g,'\n'));
const F=[['Instalar Granja en vivo.command',lf('Instalar.command'),0o100755],['Desinstalar Granja en vivo.command',lf('Desinstalar.command'),0o100755],['LEEME - README.txt',lf('LEEME.txt'),0o100644]],l=[],c=[];let o=0;
for(const[n,d,modo]of F){const N=Buffer.from(n),k=z.deflateRawSync(d),h=Buffer.alloc(30),e=Buffer.alloc(46);
  h.writeUInt32LE(0x04034b50,0);h.writeUInt16LE(20,4);h.writeUInt16LE(0x800,6);h.writeUInt16LE(8,8);h.writeUInt16LE(0x5c21,12);h.writeUInt32LE(z.crc32(d),14);h.writeUInt32LE(k.length,18);h.writeUInt32LE(d.length,22);h.writeUInt16LE(N.length,26);
  e.writeUInt32LE(0x02014b50,0);e.writeUInt16LE(3<<8|20,4);h.copy(e,6,4,30);e.writeUInt32LE(modo*65536,38);e.writeUInt32LE(o,42);
  l.push(h,N,k);c.push(e,N);o+=30+N.length+k.length}
const C=Buffer.concat(c),f=Buffer.alloc(22);f.writeUInt32LE(0x06054b50,0);f.writeUInt16LE(F.length,8);f.writeUInt16LE(F.length,10);f.writeUInt32LE(C.length,12);f.writeUInt32LE(o,16);
fs.writeFileSync(process.argv[2],Buffer.concat([...l,C,f]));
