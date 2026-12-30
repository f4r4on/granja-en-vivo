// Simula versiones del juego más antiguas (faltan datos) y más nuevas (sobran datos) y comprueba que la guía se sigue creando.
// Uso, tras generar.ps1:  node pruebas/versiones.js [filtro]   (con IDIOMA=en en el entorno, la guía inglesa)      Deja las dos guías de ejemplo en pruebas/salida/versiones
const fs=require('fs'),path=require('path'),{execFile}=require('child_process');
const gen=path.join(__dirname,'..','generador-guia'),base=path.join(gen,'trabajo'),sal=path.join(__dirname,'salida','versiones');
fs.mkdirSync(sal,{recursive:true});
const leer=(d,n)=>JSON.parse(fs.readFileSync(path.join(d,'json',n+'.json'),'utf8')),poner=(d,n,v)=>{const f=path.join(d,'json',n+'.json');fs.rmSync(f,{force:true});fs.writeFileSync(f,JSON.stringify(v))};let num=0,limite=6;const cola=[];
async function caso(nombre,cambiar,conservar){
  const d=path.join(sal,'caso'+(++num));for(const s of['json','tex','view'])fs.mkdirSync(path.join(d,s),{recursive:true});
  /* enlaces, no copias; poner() borra antes de escribir para no tocar el original */for(const s of['json','tex'])for(const f of fs.readdirSync(path.join(base,s)))fs.linkSync(path.join(base,s,f),path.join(d,s,f));
  for(const f of fs.readdirSync(gen))if(/\.js$|^tpl\.html$/.test(f))fs.copyFileSync(path.join(gen,f),path.join(d,f));
  if(process.env.IDIOMA==='en'){const g=path.join(gen,'idiomas','en','guia');for(const f of fs.readdirSync(g))fs.copyFileSync(path.join(g,f),path.join(d,f))}
  cambiar(d);let mal='',det='';
  for(const p of[['medidas.js'],['build.js'],['empaquetar.js','1.6.99',path.join(conservar?sal:d,(conservar||'guia')+'.html')]]){const r=await new Promise(si=>execFile(process.execPath,p,{cwd:d,encoding:'utf8',maxBuffer:1e8},(e,stdout,stderr)=>si({status:e?1:0,stdout,stderr})));if(r.status){mal=p[0]+': '+(r.stderr.match(/^\S*Error.*$/m)||[r.stderr.slice(0,300)])[0]+' '+(r.stderr.match(/\w+\.js:\d+:\d+/)||[''])[0];break}if(p[0]==='build.js'){const m=r.stdout.match(/OMITIDO.*/g);if(m)det=` (${m.length} omitidos, p. ej. ${m.slice(0,3).join(' | ').slice(0,200)})`}}
  console.log(mal?'FALLA':'bien ',nombre,mal||det);fs.rmSync(d,{recursive:true,force:true});return!mal}
const filtro=process.argv[2];let malos=0;const va=(n,f,c)=>{if(!filtro||n.includes(filtro))cola.push([n,f,c])};
const datos=fs.readdirSync(path.join(base,'json')).filter(f=>/^Data__[A-Za-z]+\.json$/.test(f)).map(f=>f.slice(0,-5));
// Un azar que siempre sale igual, para poder repetir un fallo
const azar=s=>()=>(s=(s*16807)%2147483647)/2147483647;
const quitar=(d,p,r)=>{for(const n of datos){const v=leer(d,n);if(Array.isArray(v))poner(d,n,v.filter(()=>r()>p));else{for(const k in v)if(r()<p&&!/^Universal/.test(k))delete v[k];poner(d,n,v)}}};
va('antigua: falta un 3 %',d=>quitar(d,.03,azar(7)),'antigua');
va('antigua: falta un 15 %',d=>quitar(d,.15,azar(11)));
va('antigua: falta un 40 %',d=>quitar(d,.4,azar(5)),'muy-antigua');
va('antigua: faltan imágenes',d=>{const r=azar(3);for(const f of fs.readdirSync(path.join(d,'tex')))if(r()<.2&&!/springobjects|Cursors|font_bold/.test(f))fs.unlinkSync(path.join(d,'tex',f))});
va('nueva: contenido nuevo',d=>{
  const O=leer(d,'Data__Objects');O.NuevaBaya={...O['400'],Name:'New Berry',DisplayName:'Baya de prueba',Description:'Solo existe en esta prueba',ContextTags:['color_red']};O.NuevoPez={...O['128'],Name:'New Fish',DisplayName:'Pez de prueba'};O.SinImagen={...O['24'],Name:'NoTex',DisplayName:'Objeto con imagen nueva',Texture:'TileSheets\\NoExiste'};poner(d,'Data__Objects',O);
  const C=leer(d,'Data__Crops');C['999x']={...C['472'],HarvestItemId:'NuevaBaya'};C['473b']={...C['472'],HarvestItemId:'NoExiste'};poner(d,'Data__Crops',C);
  const F=leer(d,'Data__Fish');F.NuevoPez=F['128'];poner(d,'Data__Fish',F);
  const H=leer(d,'Data__Characters');H.Vecina={...H.Haley,DisplayName:'Vecina',Home:[{...H.Haley.Home[0],Location:'CasaNueva'}]};H.SinCasa={...H.Haley,DisplayName:'Sin casa',Home:null};poner(d,'Data__Characters',H);
  const G=leer(d,'Data__NPCGiftTastes');G.Vecina=G.Haley;G.SinCasa=G.Haley;poner(d,'Data__NPCGiftTastes',G);
  const A=leer(d,'Data__Achievements');A['99']='Logro nuevo^Haz algo nuevo^true^-1^-1';poner(d,'Data__Achievements',A);
  const S=leer(d,'Characters__schedules__Haley');poner(d,'Characters__schedules__Vecina',S);
  const E=leer(d,'Data__Events__HaleyHouse');E['777777/f Vecina 500']='x';poner(d,'Data__Events__HaleyHouse',E)},'nueva');
const usados=fs.readdirSync(gen).filter(f=>f.endsWith('.js')).map(f=>fs.readFileSync(path.join(gen,f),'utf8')).join();
for(const n of datos)if(usados.includes(n))va('sin '+n,d=>fs.unlinkSync(path.join(d,'json',n+'.json')));
Promise.all(Array.from({length:limite},async()=>{while(cola.length)if(!await caso(...cola.shift()))malos++})).then(()=>{console.log(malos?malos+' casos fallan':'TODO BIEN');process.exit(malos?1:0)});
