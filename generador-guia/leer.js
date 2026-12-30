// Lee los datos extraídos. Lo que no exista en esta versión del juego, o no se entienda, se salta y se anota: nunca detiene la guía.
const fs=require('fs'),avisado=new Set();
const anotar=m=>{if(!avisado.has(m)){avisado.add(m);console.log('OMITIDO '+m)}};
exports.omitir=(que,e)=>anotar((typeof que==='string'?que:JSON.stringify(que)||'').slice(0,60)+': '+e.message);
const LISTAS=new Set(['Data__RandomBundles','Data__TailoringRecipes','Data__FishPondData']);
/* La segunda pasada es en inglés: los textos originales del juego */const EN=process.env.IDIOMA==='en';
exports.J=n=>{if(EN)n=n.replace('.es-ES','');try{return JSON.parse(fs.readFileSync(__dirname+'/json/'+n+'.json','utf8'))}catch(e){if(e.code!=='ENOENT')throw e;anotar('archivo '+n);return LISTAS.has(n)?[]:{}}};
/* Un paso entero: si falla, devuelve lo que se indique en su lugar */
exports.paso=(que,f,si)=>{try{return f()}catch(e){exports.omitir(que,e);return si}};
