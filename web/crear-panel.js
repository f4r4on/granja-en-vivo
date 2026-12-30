// Crea el panel a partir de una copia de la guía. La guía original solo se lee, nunca se modifica.
const fs=require('fs'),path=require('path');const raiz=path.join(__dirname,'..');
const guia=process.argv[2]||path.join(raiz,'generador-guia','trabajo','index.html');
let t=fs.readFileSync(guia,'utf8');const leer=f=>fs.readFileSync(path.join(__dirname,f),'utf8');
const cambiar=(a,b)=>{const n=t.split(a).length-1;if(n!==1)throw Error(`La guía ha cambiado: «${a.slice(0,60)}» aparece ${n} veces`);t=t.replace(a,()=>b)};
cambiar("const KEY='guia-stardew'","const KEY='granja-en-vivo'");
// Icono de la pestaña, dentro del propio archivo para que salga también con el juego cerrado
const icono=fs.readFileSync(path.join(raiz,'acceso','icono.ico')).toString('base64');
if(!/<meta name="juego" content="[\d.]+">/.test(t))throw Error('La guía no dice de qué versión del juego es: vuelve a crearla con generador-guia');
cambiar('</style>',leer('vivo.css')+'</style>\n<link rel="icon" href="data:image/x-icon;base64,'+icono+'">');
cambiar('<section id="s-precios"','<div id="v-ver" hidden></div>\n<section id="s-vivo" role="tabpanel" aria-labelledby="n-vivo" hidden><div class="sh"><h2 data-px="En vivo"></h2><p>Tu partida en este momento: qué toca hoy, tus cultivos y tu dinero.</p></div><div id="t-vivo"></div></section>\n<section id="s-precios"');
cambiar("const GR=[[","\n"+leer('vivo.js')+"\nconst GR=[['Partida',[['vivo','En vivo','(T)WateringCan']]],[");
cambiar("const R={precios:prices","const R={vivo:enVivo.vivoP,precios:prices");
cambiar("if(!R[k])k='precios'","if(!R[k])k='vivo'");
cambiar("tab(location.hash.slice(1)||'precios');","tab(location.hash.slice(1)||'vivo');enVivo.pedir();");
// Estado del último guardado, para ver la partida con el juego cerrado
t=t.replace('<script>',()=>'<script src="guardado.js"></script>\n<script>');
const d=path.join(raiz,'dist','GranjaEnVivo');fs.mkdirSync(d,{recursive:true});fs.writeFileSync(path.join(d,'panel.html'),t);
console.log('Panel creado:',(t.length/1048576).toFixed(1),'MB');
