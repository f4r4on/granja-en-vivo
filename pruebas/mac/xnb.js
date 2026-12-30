// Escribe un archivo de datos con el formato del juego y textos inventados, para comprobar que el extractor funciona.
const fs=require('fs'),path=require('path');const d=path.join(process.argv[2],'Data');fs.mkdirSync(d,{recursive:true});
const n7=n=>{const r=[];do{r.push(n>127?n&127|128:n);n>>>=7}while(n);return Buffer.from(r)},s=t=>{const b=Buffer.from(t);return Buffer.concat([n7(b.length),b])},i=n=>{const b=Buffer.alloc(4);b.writeInt32LE(n);return b};
const S='System.String',L=['Microsoft.Xna.Framework.Content.DictionaryReader`2[[System.Int32],[System.String]]','Microsoft.Xna.Framework.Content.Int32Reader','Microsoft.Xna.Framework.Content.StringReader'];
const c=Buffer.concat([n7(3),...L.flatMap(l=>[s(l),i(0)]),n7(0),n7(1),i(1),i(7),n7(3),s('Prueba ñ^Texto inventado^true^-1^-1')]);
fs.writeFileSync(path.join(d,'Achievements.xnb'),Buffer.concat([Buffer.from('XNBw'),Buffer.from([5,0]),i(c.length+10),c]));
