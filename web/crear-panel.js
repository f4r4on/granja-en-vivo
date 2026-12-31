// Uso: node crear-panel.js [guía] [es|en]. Sin idioma, hace los dos. Crea el panel a partir de una copia de la guía. La guía original solo se lee, nunca se modifica.
const fs=require('fs'),path=require('path');const raiz=path.join(__dirname,'..');
const EN=process.argv[3]==='en',T=(es,en)=>EN?en:es;
const guia=process.argv[2]||path.join(raiz,'generador-guia','trabajo',T('index.html','index-en.html'));
// En inglés, el código de la pestaña ya viene traducido: lo deja generador-guia/idiomas/traducir.js
const vivo=EN?path.join(raiz,'generador-guia','idiomas','en','web','vivo.js'):path.join(__dirname,'vivo.js');
let t=fs.readFileSync(guia,'utf8');const leer=f=>fs.readFileSync(path.join(__dirname,f),'utf8');
const cambiar=(a,b)=>{const n=t.split(a).length-1;if(n!==1)throw Error(`La guía ha cambiado: «${a.slice(0,60)}» aparece ${n} veces`);t=t.replace(a,()=>b)};
cambiar("const KEY='guia-stardew'","const KEY='granja-en-vivo'");
// Icono de la pestaña, dentro del propio archivo para que salga también con el juego cerrado
const icono=fs.readFileSync(path.join(raiz,'acceso','icono.ico')).toString('base64');
if(!/<meta name="juego" content="[\d.]+">/.test(t))throw Error('La guía no dice de qué versión del juego es: vuelve a crearla con generador-guia');
cambiar('</style>',leer('vivo.css')+'</style>\n<link rel="icon" href="data:image/x-icon;base64,'+icono+'">');
cambiar('<section id="s-precios"','<div id="v-ver" hidden></div>\n<section id="s-vivo" role="tabpanel" aria-labelledby="n-vivo" hidden><div class="sh"><h2 data-px="'+T('En vivo','Live')+'"></h2><p>'+T('Tu partida en este momento: qué toca hoy, tus cultivos y tu dinero.','Your save right now: what to do today, your crops and your money.')+'</p></div><div id="t-vivo"></div></section>\n<section id="s-precios"');
cambiar("const GR=[[","\n"+fs.readFileSync(vivo,'utf8')+"\nconst GR=[['"+T('Partida','Save')+"',[['vivo','"+T('En vivo','Live')+"','(T)WateringCan']]],[");
cambiar("const R={precios:prices","const R={vivo:enVivo.vivoP,precios:prices");
cambiar("if(!R[k])k='precios'","if(!R[k])k='vivo'");
cambiar("tab(location.hash.slice(1)||'precios');","tab(location.hash.slice(1)||'vivo');enVivo.pedir();");
// Estado del último guardado, para ver la partida con el juego cerrado
t=t.replace('<script>',()=>'<script src="otros.js"></script>\n<script src="guardado.js"></script>\n<script>');
const d=path.join(raiz,'dist','GranjaEnVivo');fs.mkdirSync(d,{recursive:true});fs.writeFileSync(path.join(d,T('panel.html','panel-en.html')),t);
console.log('Panel creado:',(t.length/1048576).toFixed(1),'MB');
// Los instaladores anteriores a la 1.0.0 solo piden el panel en español: aquí se crea también la guía inglesa, si hace falta. Si falla, queda la española
if(!process.argv[3])try{
  const {execFileSync}=require('child_process'),nodo=(...a)=>execFileSync(process.execPath,a,{cwd:tr,env:{...process.env,IDIOMA:'en'},stdio:'ignore',timeout:40000});
  const tr=path.dirname(path.resolve(guia)),en=path.join(tr,'index-en.html'),de=path.join(raiz,'generador-guia','idiomas','en','guia');
  if(!fs.existsSync(en)){for(const f of fs.readdirSync(de))fs.copyFileSync(path.join(de,f),path.join(tr,f));nodo('build.js');nodo('empaquetar.js',t.match(/<meta name="juego" content="([\d.]+)">/)[1],en)}
  execFileSync(process.execPath,[__filename,en,'en'],{stdio:'inherit',timeout:20000});
}catch(e){console.log('Sin panel en inglés:',e.message)}
