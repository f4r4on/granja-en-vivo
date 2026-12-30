// Segunda parte del instalador de macOS: la abre Instalar.command con el mod ya descomprimido en GRANJA_TMP/mod.
// Hace lo mismo que instalador/Motor.cs en Windows. Se puede probar en Windows con GRANJA_DOTNET y --sin-ventanas.
const fs=require('fs'),path=require('path'),os=require('os'),crypto=require('crypto'),{spawnSync}=require('child_process');
const REFERENCIA='1.6.15',MINIMA='1.6.0',SMAPI='4.5.2',NET='8.0.34';
const NET_SHA512={arm64:'7f0eef5544daafc6e7674f86b2ac5291f59f1a060e5540c74be5f7fe8e76654297e8164e6cdc98e0c7a6bb76d9577578ec5452667077515380e5d45d9214d9d1',x64:'09572f5f37a2b69f9dbaa1a01baa370ee74c6ac353ca451bde0fdd795c40c0081266a9990636d07dc518021a272ff097b0878dfa9da8a6ec4e49274a9eee5ac4'};
const a=process.argv.slice(2),hay=n=>a.includes(n),valor=n=>hay(n)?a[a.indexOf(n)+1]:undefined;
const {GRANJA_TMP:TMP,GRANJA_RESERVA:RESERVA,GRANJA_ARQ:ARQ,GRANJA_IDIOMA:IDIOMA}=process.env;
const adaptando=hay('--adaptar'),ventanas=!adaptando&&!hay('--sin-ventanas'),T=(es,en)=>IDIOMA==='es'?es:en;
const obra=path.join(TMP,'mod'),gen=path.join(obra,'generador-guia'),dist=path.join(obra,'dist','GranjaEnVivo'),notas=[];
class Aviso extends Error{}
const paso=m=>console.log('→ '+m);

// ---------- Ventanas ----------
const osa=(guion,...args)=>{const r=spawnSync('osascript',['-e','on run a',...guion.flatMap(l=>['-e',l]),'-e','end run',...args],{encoding:'utf8'});return r.status?null:r.stdout.trim()};
/* Devuelve el botón pulsado, o null si se cancela. El último es el que se elige con Intro */
const TITULO=T('Granja en vivo','Live farm');
const preguntar=(texto,...botones)=>osa(['tell me to activate',`display dialog (item 1 of a) with title (item 2 of a) buttons (items 3 thru -1 of a) default button ${botones.length}`,'return button returned of result'],texto,TITULO,...botones);
const avisar=m=>{if(ventanas)preguntar(m,'OK')};

// ---------- Versiones ----------
const partes=v=>{const n=(String(v||'').match(/\d+/g)||[]).slice(0,3).map(Number);while(n.length<3)n.push(0);return n};
const comparar=(x,y)=>{const p=partes(x),q=partes(y);for(let i=0;i<3;i++)if(p[i]!==q[i])return p[i]-q[i];return 0};
/* La versión está en los recursos del .dll, en UTF-16 */
const deArchivo=f=>{const b=fs.readFileSync(f),k=Buffer.from('FileVersion\0','utf16le'),i=b.lastIndexOf(k);if(i<0)throw Error('FileVersion: '+f);
  const m=/\d+(\.\d+)+/.exec(b.subarray(i+k.length,i+k.length+60).toString('utf16le'));if(!m)throw Error('FileVersion: '+f);return partes(m[0]).join('.')};

// ---------- El juego ----------
const contenido=c=>[path.join(c,'Content'),path.join(c,'..','Resources','Content')].find(d=>fs.existsSync(d));
/* Vale la carpeta del juego, la aplicación o la que tiene el programa dentro */
const juegoEn=c=>[c,path.join(c,'Contents','MacOS'),path.join(c,'Stardew Valley.app','Contents','MacOS')].find(d=>fs.existsSync(path.join(d,'Stardew Valley.dll'))&&contenido(d));
function buscar(tienda){
  const casa=os.homedir(),r=[];
  if(tienda==='Steam'){const s=path.join(casa,'Library','Application Support','Steam');r.push(s);
    try{for(const m of fs.readFileSync(path.join(s,'steamapps','libraryfolders.vdf'),'utf8').matchAll(/"path"\s+"([^"]+)"/g))r.push(m[1].replace(/\\\\/g,'\\'))}catch{}
    return r.map(x=>juegoEn(path.join(x,'steamapps','common','Stardew Valley'))).find(Boolean)}
  return['/Applications',path.join(casa,'Applications'),'/Applications/GOG Games',path.join(casa,'GOG Games')].flatMap(x=>[path.join(x,'Stardew Valley.app'),path.join(x,'Stardew Valley')]).map(juegoEn).find(Boolean)}
function elegirJuego(){
  const dado=valor('--juego');
  if(dado){const j=juegoEn(dado);if(!j)throw new Aviso(T('No encuentro Stardew Valley en ','Stardew Valley was not found in ')+dado);return j}
  if(!ventanas){const j=buscar('Steam')||buscar('GOG');if(!j)throw new Aviso(T('No encuentro el juego. Usa --juego <carpeta>.','The game was not found. Use --juego <folder>.'));return j}
  const otra=T('Elegir carpeta','Choose folder');
  const t=preguntar(T('Voy a instalar Granja en vivo.\n\n¿De qué tienda es tu Stardew Valley?\n\nLas versiones de la App Store y de Apple Arcade no admiten mods.','I am going to install Live farm.\n\nWhich store is your Stardew Valley from?\n\nThe App Store and Apple Arcade versions do not support mods.'),otra,'GOG','Steam');
  if(!t)process.exit(0);
  let j=t===otra?null:buscar(t);
  for(let aviso=t===otra?'':T('No encuentro el juego. ','The game was not found. ');!j;){
    const c=osa(['tell me to activate','POSIX path of (choose folder with prompt (item 1 of a) with showing package contents)'],aviso+T('Elige la carpeta de Stardew Valley o su aplicación.','Choose the Stardew Valley folder or its app.'));
    if(!c)process.exit(0);
    j=juegoEn(c);aviso=T('Ahí no está el juego. ','The game is not there. ')}
  return j}

// ---------- Descargas ----------
const huella=(f,h)=>crypto.createHash(h).update(fs.readFileSync(f)).digest('hex');
function bajar(url,f){const r=spawnSync('curl',['-fsSL','--retry','3','--connect-timeout','30','-A','GranjaEnVivo-Instalador','-o',f,url],{encoding:'utf8'});
  if(r.status)throw new Aviso(T('No se ha podido descargar de ','Could not download from ')+new URL(url).host+T('. Comprueba tu conexión a internet.\n\n','. Check your internet connection.\n\n')+(r.stderr||''))}
function dotnet(){
  if(process.env.GRANJA_DOTNET)return process.env.GRANJA_DOTNET;
  const n=`dotnet-runtime-${NET}-osx-${ARQ}.tar.gz`,f=path.join(RESERVA,n),d=path.join(TMP,'net');
  if(!fs.existsSync(f)||huella(f,'sha512')!==NET_SHA512[ARQ]){
    const t=path.join(TMP,n);bajar(`https://builds.dotnet.microsoft.com/dotnet/Runtime/${NET}/${n}`,t);
    if(huella(t,'sha512')!==NET_SHA512[ARQ])throw new Aviso(T('La descarga de .NET no coincide con la original.','The .NET download does not match the original.'));
    for(const v of fs.readdirSync(RESERVA))if(/^dotnet-runtime-/.test(v))fs.rmSync(path.join(RESERVA,v));
    fs.copyFileSync(t,f)}
  fs.mkdirSync(d);ejecutar('tar',['-xzf',f,'-C',d],TMP);return path.join(d,'dotnet')}

function ejecutar(exe,args,cwd,env){
  const r=spawnSync(exe,args,{cwd,encoding:'utf8',maxBuffer:1e8,timeout:240000,input:'',env:{...process.env,DOTNET_CLI_TELEMETRY_OPTOUT:'1',...env}}),s=(r.stdout||'')+(r.stderr||'');
  if(r.error||r.status){console.log(s.slice(-3000));throw Error(path.basename(exe)+' '+path.basename(args[0]||'')+': '+(r.error?r.error.message:s.slice(-400)))}return s}

// ---------- SMAPI ----------
const smapiPara=v=>comparar(v,'1.6.14')>=0?SMAPI:comparar(v,'1.6.10')>=0?'4.1.6':comparar(v,'1.6.9')>=0?'4.1.1':comparar(v,'1.6.4')>=0?'4.0.8':'4.0.6';
const smapiSirve=(s,v)=>comparar(s,'4.0.0')>=0&&(comparar(v,'1.6.14')>=0?comparar(s,'4.1.7')>=0:comparar(s,smapiPara(v))<=0);
/* En macOS, SMAPI sustituye el programa que abre el juego. Si el juego se actualiza o se repara, vuelve el original y hay que ponerlo otra vez */
const lanzadorSmapi=j=>{try{return fs.readFileSync(path.join(j,'StardewValley')).includes('SMAPI')}catch{return false}};
function queSmapi(j,v){
  const f=path.join(j,'StardewModdingAPI.dll'),hay=fs.existsSync(f)&&lanzadorSmapi(j)?deArchivo(f):null;let hace=smapiPara(v);
  if(comparar(v,REFERENCIA)<=0&&hay&&smapiSirve(hay,v))return null;
  if(comparar(v,REFERENCIA)>0){try{const t=path.join(TMP,'smapi.json');bajar('https://api.github.com/repos/Pathoschild/SMAPI/releases/latest',t);hace=(/"tag_name"\s*:\s*"(\d+\.\d+\.\d+)"/.exec(fs.readFileSync(t,'utf8'))||[0,hace])[1]}catch{}
    if(hay&&comparar(hay,hace)>=0)return null}
  return hace}
function instalarSmapi(j,v){
  paso(T('Descargando e instalando SMAPI ','Downloading and installing SMAPI ')+v+'…');
  if(ARQ==='arm64'&&spawnSync('arch',['-x86_64','/usr/bin/true']).status)throw new Aviso(T('SMAPI necesita Rosetta, el programa de Apple para usar aplicaciones de Intel. Abre Terminal, escribe esto y vuelve a abrir el instalador:\n\nsoftwareupdate --install-rosetta','SMAPI needs Rosetta, Apple\'s program for running Intel apps. Open Terminal, type this and open the installer again:\n\nsoftwareupdate --install-rosetta'));
  const z=path.join(TMP,'smapi.zip'),d=path.join(TMP,'smapi');bajar(`https://github.com/Pathoschild/SMAPI/releases/download/${v}/SMAPI-${v}-installer.zip`,z);ejecutar('unzip',['-qo',z,'-d',d],TMP);
  const raiz=fs.readdirSync(d).map(n=>path.join(d,n,'internal','macOS')).find(p=>fs.existsSync(path.join(p,'SMAPI.Installer')));
  if(!raiz)throw new Aviso(T('El instalador de SMAPI no contiene lo esperado. Instálalo desde https://smapi.io y vuelve a abrir este instalador.','The SMAPI installer does not contain what was expected. Install it from https://smapi.io and open this installer again.'));
  const exe=path.join(raiz,'SMAPI.Installer');fs.chmodSync(exe,0o755);
  const r=spawnSync(exe,['--install','--no-prompt','--game-path',j],{cwd:raiz,encoding:'utf8',timeout:180000,input:'\n',env:{...process.env,TERM:process.env.TERM||'xterm'}});
  if(!fs.existsSync(path.join(j,'StardewModdingAPI.dll'))||!lanzadorSmapi(j)){console.log(r.stdout,r.stderr,r.error||'');throw new Aviso(T('No se ha podido instalar SMAPI. Instálalo desde https://smapi.io y vuelve a abrir este instalador.','SMAPI could not be installed. Install it from https://smapi.io and open this installer again.'))}}

// ---------- La guía ----------
function extraer(j){
  const t=path.join(gen,'trabajo');for(const d of['json','tex','view'])fs.mkdirSync(path.join(t,d),{recursive:true});
  for(const f of['MonoGame.Framework.dll','StardewValley.GameData.dll'])fs.copyFileSync(path.join(j,f),path.join(t,f));
  for(const f of fs.readdirSync(gen))if(f!=='lista.txt'&&fs.statSync(path.join(gen,f)).isFile())fs.copyFileSync(path.join(gen,f),path.join(t,f));
  const s=ejecutar(dotnet(),['Extraer.dll',contenido(j),t,path.join(gen,'lista.txt')],t);if(s.trim())console.log(s.trim().split('\n').slice(0,20).join('\n'));
  ejecutar(process.execPath,['medidas.js'],t)}
function guia(version,idioma){
  const t=path.join(gen,'trabajo'),en=idioma==='en',html=path.join(t,en?'index-en.html':'index.html'),env={IDIOMA:idioma};
  if(en){const g=path.join(gen,'idiomas','en','guia');for(const f of fs.readdirSync(g))fs.copyFileSync(path.join(g,f),path.join(t,f))}
  ejecutar(process.execPath,['build.js'],t,env);ejecutar(process.execPath,['empaquetar.js',version,html],t,env);
  ejecutar(process.execPath,[path.join(obra,'web','crear-panel.js'),html,idioma],obra,env)}

/* Cambia cada archivo de golpe: escribir encima de uno que el juego tiene abierto podría cerrarlo */
function copiar(de,a){const t=a+'.nuevo';fs.copyFileSync(de,t);if(/\.(sh|command)$/.test(a))fs.chmodSync(t,0o755);fs.renameSync(t,a)}

function instalar(){
  const j=elegirJuego(),version=deArchivo(path.join(j,'Stardew Valley.dll')),mod=path.join(j,'Mods','GranjaEnVivo');
  console.log('  Stardew Valley '+version+' · '+j);
  if(comparar(version,MINIMA)<0)throw new Aviso(T(`Tienes Stardew Valley ${version}. El mod necesita la ${MINIMA} o posterior: actualiza el juego y vuelve a abrir el instalador.`,`You have Stardew Valley ${version}. The mod needs ${MINIMA} or later: update the game and open the installer again.`));
  if(!adaptando){
    while(ventanas&&!spawnSync('pgrep',['-f','MacOS/(StardewModdingAPI|Stardew Valley)']).status)if(!preguntar(T('Stardew Valley está abierto. Guarda, ciérralo y pulsa Continuar.','Stardew Valley is open. Save, close it and click Continue.'),T('Cancelar','Cancel'),T('Continuar','Continue'))?.startsWith('Cont'))process.exit(0);
    const s=queSmapi(j,version);if(s)instalarSmapi(j,s)}
  paso(T('Creando la guía con los datos de tu juego (un minuto)…','Creating the guide from your game\'s data (one minute)…'));
  let fallo;try{extraer(j)}catch(e){fallo=e;console.log(e.message)}
  for(const idioma of['es','en'])try{if(fallo)throw fallo;guia(version,idioma)}catch(e){
    fallo=e;console.log(e.message);const n=idioma==='es'?'panel.html':'panel-en.html',antes=path.join(mod,n),que=idioma==='es'?'Español: ':'English: ';
    if(fs.existsSync(antes)){fs.copyFileSync(antes,path.join(dist,n));notas.push(que+T('no se ha podido rehacer la guía. Conservas la que tenías; el panel en directo funciona.','the guide could not be rebuilt. You keep the one you had; the live panel works.'))}
    else{fs.writeFileSync(path.join(dist,n),fs.readFileSync(path.join(idioma==='es'?path.join(obra,'web'):path.join(gen,'idiomas','en','web'),'basico.html'),'utf8').replace(/Actualizar\.exe/g,'Actualizar.command'));notas.push(que+T('no se ha podido crear la guía. Tienes un panel básico con tu partida en directo.','the guide could not be created. You have a basic panel with your live save.'))}}
  if(fallo&&adaptando)throw fallo; // se volverá a intentar en el próximo arranque
  paso(T('Copiando el mod…','Copying the mod…'));fs.mkdirSync(mod,{recursive:true});
  for(const f of fs.readdirSync(dist))if(!f.endsWith('.exe'))copiar(path.join(dist,f),path.join(mod,f));
  const m=path.join(obra,'instalador','mac');copiar(path.join(m,'mi-granja.sh'),path.join(mod,'mi-granja.sh'));copiar(path.join(m,'Instalar.command'),path.join(mod,'Actualizar.command'));copiar(path.join(obra,'acceso','icono.icns'),path.join(mod,'icono.icns'));
  // Lo último: si algo se corta antes, el mod sabe que tiene que repetirlo
  fs.writeFileSync(path.join(mod,'version.txt'),version);
  if(comparar(version,REFERENCIA))notas.push(T(`El mod está hecho para la ${REFERENCIA}: con la ${version}, si algún dato no se puede leer, el panel lo dirá.`,`The mod is made for ${REFERENCIA}: with ${version}, if something cannot be read, the panel will say so.`));
  const v=JSON.parse(fs.readFileSync(path.join(mod,'manifest.json'),'utf8').replace(/^\uFEFF/,'')).Version;
  const fin=T(`Granja en vivo ${v} está instalado.\n\nAbre el juego como siempre: no hay que cambiar nada en tu tienda. Se abrirá también una ventana de Terminal; no la cierres mientras juegas.`,`Live farm ${v} is installed.\n\nOpen the game as usual: nothing needs to change in your store. A Terminal window will also open; keep it open while you play.`)+notas.map(n=>'\n\n• '+n).join('');
  console.log('\n✔ '+fin);avisar(fin)}

try{instalar()}catch(e){console.log('\n✖ '+(e instanceof Aviso?e.message:e.stack));
  avisar(e instanceof Aviso?e.message:e.code==='EPERM'||e.code==='EACCES'?T('macOS no deja escribir en la carpeta del juego. En Ajustes del Sistema → Privacidad y seguridad → Gestión de apps, activa Terminal y vuelve a abrir el instalador.','macOS does not allow writing to the game folder. In System Settings → Privacy & Security → App Management, turn on Terminal and open the installer again.'):T('Algo ha fallado: ','Something went wrong: ')+e.message);process.exitCode=1}
