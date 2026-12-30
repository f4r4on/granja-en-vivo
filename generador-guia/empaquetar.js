// Une plantilla, datos e imágenes en un único HTML. Uso: node empaquetar.js <versión del juego> <archivo de salida>
const fs=require('fs'),path=require('path');const[,,version,salida]=process.argv;
const u=JSON.parse(fs.readFileSync('ui.json'));let t=fs.readFileSync('tpl.html','utf8');
if(!t.includes('<!--VERSION-->')||!t.includes('{VERSION}'))throw Error('La plantilla no tiene dónde poner la versión');
t=t.replace('<!--VERSION-->',()=>`<meta name="juego" content="${version}">`).replace('{VERSION}',()=>version);
/* literal en la regla: con var() cada icono copiaba los 600 KB */for(const k of['items','faces']){if(!t.includes(`var(--${k})`))throw k;t=t.split(`var(--${k})`).join(`url(${u[k]})`);delete u[k]}
const font=u.font;delete u.font;t=t.replace('/*UI*/',()=>':root{'+Object.entries(u).map(([k,v])=>`--${k}:url(${v})`).join(';')+'}').replace('/*DATA*/',()=>fs.readFileSync('data.json','utf8').replace(/</g,'\\u003c')).replace('/*FONT*/',()=>font);
fs.mkdirSync(path.dirname(salida),{recursive:true});fs.writeFileSync(salida,t);console.log('Guía creada:',(t.length/1048576).toFixed(1),'MB, juego',version);
