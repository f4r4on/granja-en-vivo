/* ===== En vivo: datos que envía el mod ===== */
const enVivo=(()=>{
const PERIODO=1000,QI={};IT.forEach((o,i)=>{if(!(o.q in QI))QI[o.q]=i});
const ARCHIVO=!location.protocol.startsWith('http'),VIVO='http://localhost:8732/';
const GUIA=document.querySelector('meta[name=juego]').content;
let tipoG=null,V=null,G=null,averia=false,conectado=false,elegida='',seguir=true,firma='',diaVisto='',tope={},fallosRed=0;
/* Compatibilidad: si una versión del juego rompe la lectura de algo, ese dato llega vacío y su nombre en «fallos» */
const F=(...k)=>k.some(x=>V.fallos.includes(x)),ND='<p class="bad"><b>No se ha podido leer en esta versión del juego.</b></p><p class="note">El resto del panel sigue funcionando.</p>';
function normal(j){j.fallos??=[];for(const k of'cultivos,maquinas,animales,cofres,encargos,bufos'.split(','))j[k]??=[];for(const k of['total','listas','porRegar','muertas'])j[k]??=0;j.vecinos??={};j.progreso??={};j.granja??='';j.jugador??='';
  /* el juego está en otro idioma: los nombres que la guía conoce, en el de esta página */if(((j.idioma||'es')==='es')===EN){const t=x=>{if(x&&x.q in QI)x.n=IT[QI[x.q]].n;if(x&&x.mq in QI)x.mn=IT[QI[x.mq]].n};for(const k of['cultivos','maquinas','cofres'])j[k].forEach(t);j.caja?.cosas?.forEach(t);t(j.progreso.mejorando);{const r=j.riego;if(r&&r.q in QI)r.nombre=IT[QI[r.q]].n}
    const LU=Object.fromEntries('Mochila=Backpack|Cofre=Chest|Nevera=Fridge|Granja=Farm|Invernadero=Greenhouse|Casa=House|Sótano=Cellar|Cueva de la granja=Farm cave|Granja de la isla=Island farm|Casa de la isla=Island house'.split('|').map(x=>EN?x.split('='):x.split('=').reverse()));for(const k of['cultivos','maquinas','cofres'])for(const x of j[k])if(x.ln)x.ln=x.ln.split(' · ').map(p=>LU[p]||p).join(' · ')}
  return j}
const num3=v=>(String(v||'').match(/\d+/g)||[]).slice(0,3).map(Number),compara=(a,b)=>{a=num3(a);b=num3(b);for(let i=0;i<3;i++)if((a[i]||0)!==(b[i]||0))return(a[i]||0)-(b[i]||0);return 0};
const nuevos=()=>[...new Map([...V.cultivos,...V.caja?.cosas||[],...V.maquinas,...V.cofres].filter(x=>x.q&&!(x.q in QI)).map(x=>[x.q,x.n])).values()];
function versiones(){const e=$('#v-ver'),c=V&&V.juego?compara(V.juego,GUIA):0,clave='granja-aviso-'+(V&&V.juego);let visto=false;try{visto=localStorage[clave]}catch{}
  if(!c||visto){e.hidden=true;return}e.hidden=false;const n=nuevos();
  poner('v-ver',`<div class="vst off"><span>Juegas a la ${esc(V.juego)} y la guía es de la ${esc(GUIA)}</span><span class="sub" style="font-weight:400">${c>0?'Puede faltar lo nuevo y haber cambiado algún precio.':'Puede salir algo que tu versión aún no tiene.'} «En vivo» lee los datos de tu juego.${n.length?` La guía no conoce: ${n.slice(0,12).map(esc).join(', ')}${n.length>12?` y ${n.length-12} más`:''}.`:''}</span><button class="btn" style="margin-left:auto">Entendido</button></div>`);
  e.querySelector('button').onclick=()=>{try{localStorage[clave]=1}catch{}e.hidden=true}}

/* V: partida que se ve. G: su guardado, si no llega en directo del juego */
const guardadas=()=>(window.GUARDADAS||[]).slice().sort((a,b)=>a.guardado<b.guardado?1:-1);
const cuandoG=()=>new Date(G.guardado).toLocaleString('es-ES',{day:'numeric',month:'long',year:'numeric',hour:'2-digit',minute:'2-digit'});
function usarGuardada(){const L=guardadas();G=L.find(x=>x.estado.partida===elegida)||L[0]||null;V=G&&normal(G.estado);versiones();document.title='Granja en vivo';if(V)sincronizar();if(cur==='vivo')vivoP()}
function recargarGuardadas(){const s=document.createElement('script');s.src='guardado.js?'+Date.now();s.onload=s.onerror=()=>s.remove();document.head.append(s)}
const ico=(q,n=32)=>q in QI?ic(QI[q],n):`<span class="vq" style="width:${n}px;height:${n}px" title="No está en la guía" aria-hidden="true">?</span>`;
const pl=(n,a,b)=>`${fmt(n)} ${n===1?a:b}`;
const poner=(id,h)=>{const e=$('#'+id);if(e&&e._h!==h){e._h=h;e.innerHTML=h}};
const fecha=n=>{const x=V.d+n;const d=(d,s)=>EN?SN[s]+' '+d:d+' de '+low(SN[s]);return x>28?d(x-28,(V.s+1)%4):d(x,V.s)};
const cuando=n=>n<0?'Muerta':n===0?'Lista':n===1?'Mañana':`En ${n} días`;
const WT={Sun:'Soleado',Rain:'Lluvia',GreenRain:'Lluvia verde',Storm:'Tormenta',Snow:'Nieve',Wind:'Viento',Festival:'Festival',Wedding:'Boda'};
const suerte=x=>x>.07?'Muy buena':x>.02?'Buena':x>=-.02?'Normal':x>=-.07?'Mala':'Muy mala';
const esperaMin=m=>m<60?`${m} min`:m<1600?`${Math.floor(m/60)} h${m%60?` ${m%60} min`:''}`:`unos ${pl(Math.round(m/1600),'día','días')}`;

$('#t-vivo').innerHTML=`<div id="v-est"></div><div id="v-cuerpo" hidden><div id="v-hoy"></div>
<div class="vg"><article class="card" id="v-riego"></article><article class="card" id="v-dinero"></article></div>
<h2 data-px="Qué pide la gente"></h2><div class="vg"><article class="card" id="v-ayu"></article><article class="card" id="v-ped"></article><article class="card" id="v-enc"></article></div>
<h2 data-px="Efectos y estatuas"></h2><div class="vg"><article class="card" id="v-buf"></article><article class="card" id="v-mar"></article></div>
<h2 data-px="Cultivos"></h2><div id="v-cult"></div>
<div class="vg" style="margin-top:16px"><article class="card" id="v-maq"></article><article class="card" id="v-ani"></article></div>
<h2 data-px="Buscar en tus cofres"></h2><div class="bar"><input type="search" id="v-q" placeholder="¿Dónde guardé…?" aria-label="Buscar en tus cofres y mochila"></div><div id="v-cof"></div></div>`;
$('#v-q').oninput=()=>cofres();

function estado(){
  const ayuda=averia?'<b>El juego está abierto, pero el mod no puede leer la partida en esta versión.</b> Hace falta actualizar el mod.':conectado?'El juego está abierto: carga tu partida para verla en directo.':ARCHIVO?`Si estás jugando, abre el <a href="${VIVO}">panel en directo</a>.`:'El juego está cerrado. Al abrirlo, esta página se conecta sola.';
  if(!V)return`<div class="vst off"><span>${conectado?'Conectado':'Sin partida guardada'}</span><span class="sub" style="font-weight:400">${ayuda}${conectado?'':' Tras jugar una vez con el mod, aquí verás tu último guardado.'}</span></div>`;
  const L=guardadas();
  return(G?`<div class="vst off"><span>Último guardado</span><span class="sub" style="font-weight:400">${cuandoG()}. ${ayuda}</span>${L.length>1?`<label class="ck">Partida <select id="v-par">${L.map(x=>`<option value="${esc(x.estado.partida)}"${x===G?' selected':''}>${esc(x.estado.granja)} (${esc(x.estado.jugador)})</option>`).join('')}</select></label>`:''}</div>`:'')+`<div class="vst"><span>Granja ${esc(V.granja)}</span><span>${sea(V.s)} ${cap(DN[(V.d-1)%7])}, ${V.d} de ${low(SN[V.s])}, año ${V.ano}</span><span class="num">${hm(V.t)}</span>${V.tiempo?`<span>${WT[V.tiempo]||esc(V.tiempo)}</span>`:''}${V.suerte==null?'':`<span class="sub">Suerte: ${suerte(V.suerte).toLowerCase()}</span>`}<label class="ck"><input type="checkbox" id="v-seg"${seguir?' checked':''}>La guía sigue mi partida</label></div>`}

const cumple=n=>{const d=(V.d-1+n)%28+1,s=V.d+n>28?(V.s+1)%4:V.s;return D.vil.filter(v=>v.bs===s&&v.bd===d&&!falta(v))};
const tengo=v=>[...new Map(V.cofres.filter(c=>c.q in QI&&(v.own.includes(QI[c.q])||v.u.includes(QI[c.q]))).map(c=>[c.q,c])).values()].slice(0,3);
function tareas(){
  const L=[],t=(ok,h,ay='')=>L.push([ok,h,ay]);const max=tope[claveDia()]||0;
  if(F('total'))t(0,'<b>No se ha podido contar qué hay que regar o recoger:</b> míralo en el juego');
  if(V.porRegar)t(0,`<b>Riega ${pl(V.porRegar,'planta','plantas')}</b>`,max>V.porRegar?`llevas ${max-V.porRegar} de ${max}`:'');else if(V.total)t(1,'Todo regado');
  if(V.listas)t(0,`<b>Recoge ${pl(V.listas,'planta lista','plantas listas')}</b>`);
  const mq=V.maquinas.filter(m=>!m.min).reduce((a,m)=>a+m.num,0);if(mq)t(0,`Vacía ${pl(mq,'máquina terminada','máquinas terminadas')}`);
  const an=V.animales.filter(a=>!a.acariciado).length;if(an)t(0,`Acaricia a ${pl(an,'animal','animales ')}`);
  for(const v of cumple(0)){const f=V.vecinos[v.id],d=f&&f.regalosHoy>0,r=tengo(v);t(d,`Es el cumpleaños de <button class="link" style="padding:0" data-v="${v.i}" data-tb="g">${v.n}</button>`,d?'regalo entregado':r.length?`tienes ${r.map(c=>`${esc(c.n)} (${esc(c.ln.toLowerCase())})`).join(', ')}`:`le encanta: ${v.top.slice(0,3).map(i=>esc(IT[i].n)).join(', ')}`)}
  for(const v of cumple(1))t(2,`Mañana es el cumpleaños de ${v.n}`);
  const f=FE.find(f=>f[0]===V.s&&V.d>=f[1]&&V.d<=f[2]);if(f)t(2,`Hoy: ${f[3]}`,`${f[4]}, ${f[5]}`);
  const mj=V.progreso.mejorando;if(mj)t(mj.dias>0?2:0,mj.dias>0?`Clint tiene tu ${esc(mj.n.toLowerCase())}: ${mj.dias===1?'lista mañana':`faltan ${mj.dias} días`}`:`Recoge tu ${esc(mj.n.toLowerCase())} en la herrería`);
  if(V.mariposa)t(0,`Hay una mariposa prismática en ${esc(lname(V.mariposa.l))}`,'mira la tarjeta de efectos');
  if(V.ayuda?.hoy&&!V.ayuda.aceptada)t(2,'Hay una petición nueva en el tablón de Pierre',V.ayuda.hoy.quien?`de ${esc(quienN(V.ayuda.hoy.quien))}`:'');
  if(/Rain|Storm/.test(V.manana||''))t(2,'Mañana llueve: no tendrás que regar lo que esté al aire libre');
  const tarde=V.t>=1080&&V.porRegar>0;
  return`<div class="vd"><h3>${G?'Cuando vuelvas a jugar':'Hoy toca'}</h3>${tarde?`<p class="bad" style="margin:0 0 6px"><b>Son las ${hm(V.t)} y aún quedan ${pl(V.porRegar,'planta','plantas')} sin regar.</b></p>`:''}<ul>${L.map(([ok,h,a])=>`<li class="${ok===1?'ok':''}"><span class="m">${ok===1?'✓':ok===2?'·':'•'}</span><span>${h}${a?` <span class="sub" style="display:inline">${a}</span>`:''}</span></li>`).join('')||'<li>Nada pendiente.</li>'}</ul></div>`}

function riego(){if(F('riego','energia','energiaMax'))return'<h3>Riego y energía</h3>'+ND;const r=V.riego,p=Math.max(0,V.energia/V.energiaMax*100),b=`<h3>Riego y energía</h3><div class="ve" role="progressbar" aria-label="Energía" aria-valuenow="${Math.round(V.energia)}" aria-valuemax="${V.energiaMax}"><i class="${p<15?'c':p<40?'b':''}" style="width:${p}%"></i></div>`;
  const en=`<p class="sub" style="margin:-6px 0 10px">Energía: ${Math.round(V.energia)} de ${V.energiaMax}${V.salud==null?'':` · Salud: ${V.salud} de ${V.saludMax}`}</p>`;
  if(!r)return b+en+'<p>No llevas la regadera en la mochila.</p>';
  const M=r.modos,mejor=M.reduce((a,m)=>a.plantas<0?a:m.plantas<0||m.plantas>=a.plantas?m:a),inf=mejor.plantas<0;
  const una=M[0].plantas,falta=V.porRegar-(inf?1/0:mejor.plantas),justo=falta<=0&&una>=0&&una<V.porRegar;
  const golpes=r.sinFondo?1/0:r.agua;
  return b+en+`<div class="vk">${inf?'Sin límite':fmt(mejor.plantas)}</div><p>${inf?V.bufos.some(b=>b.id==='statue_of_blessings_2')?'Hoy tienes energía infinita por la Estatua de las Bendiciones.':'Tu regadera no gasta energía.':`plantas como máximo podrías regar con tu energía actual`}</p>
${V.porRegar?`<p class="${falta>0?'bad':'good'}"><b>${falta>0?`No te llega para todas: te faltarían ${pl(Math.ceil(falta),'planta','plantas')}. Come algo antes.`:`Te llega para ${V.porRegar===1?'la planta que falta':`las ${fmt(V.porRegar)} que faltan`}${justo?', pero solo cargando la regadera':''}.`}</b></p>`:''}
<ul class="vl dos">${M.map(m=>`<li><div>${m.casillas===1?'Una a una':`Cargada, ${m.casillas} casillas a la vez`}<span class="sub">${m.coste?`${fmt(Math.round(m.coste*10)/10)} de energía por uso`:'sin gasto de energía'}</span></div><span class="r">${m.plantas<0?'Sin límite':pl(m.plantas,'planta','plantas')}</span></li>`).join('')}
<li><div>${esc(r.nombre)}<span class="sub">${r.sinFondo?'agua infinita':`el agua que queda da para ${pl(golpes,'uso','usos')} sin cargar`}</span></div><span class="r">${r.sinFondo?'':`${r.agua} de ${r.aguaMax}`}</span></li></ul>
<p class="note">Cuenta hasta justo antes de agotarte${M.length>1?'. Cargada, solo si todas las casillas tienen plantas':''}. Tendrás que rellenar agua por el camino.</p>`}

function dinero(){if(F('dinero'))return'<h3>Dinero</h3>'+ND;const c=V.caja||{total:0,cosas:[]},vl=V.cultivos.filter(x=>x.dias===0).reduce((a,x)=>a+x.num*x.precio,0);
  if(F('caja'))return`<h3>Dinero</h3><div class="vk">${g(V.dinero)}</div><p>${G?'tenías al guardar':'tienes ahora'}</p><div class="vh2">Caja de ventas</div>${ND}`;
  return`<h3>Dinero</h3><div class="vk">${g(V.dinero)}</div><p>${G?'tenías al guardar':'tienes ahora'}</p><ul class="vl dos"><li><div>En la caja de ventas<span class="sub">lo cobras al dormir</span></div><span class="r good">+${g(c.total)}</span></li><li><div><b>Mañana tendrás</b><span class="sub">si no gastas nada más</span></div><span class="r">${g(V.dinero+c.total)}</span></li>${vl?`<li><div>Cultivos listos sin recoger<span class="sub">a calidad normal, una pieza por planta</span></div><span class="r">${g(vl)}</span></li>`:''}</ul>
<div class="vh2">Dentro de la caja</div>${c.cosas.length?`<ul class="vl">${c.cosas.map(x=>`<li>${ico(x.q)}<div>${esc(x.n)} ×${fmt(x.num)}<span class="sub">${CAL[x.c]?CAL[x.c]+' · ':''}${fmt(x.cada)} cada uno</span></div><span class="r">${g(x.total)}</span></li>`).join('')}</ul>`:'<p class="note">Está vacía.</p>'}`}
const CAL={1:'Plata',2:'Oro',4:'Iridio'};

function cultivos(){if(F('cultivos'))return ND;const P={};for(const c of V.cultivos)(P[c.ln]??=[]).push(c);const L=Object.entries(P);if(!L.length)return'<p class="note">No tienes nada plantado.</p>';
  return`<div class="today"><span><b>${pl(V.total,'planta','plantas')}</b></span><span class="${V.listas?'good':''}"><b>${pl(V.listas,'lista ','listas ')}</b> para recoger</span><span class="${V.porRegar?'bad':''}"><b>${fmt(V.porRegar)}</b> sin regar</span>${V.muertas?`<span class="bad"><b>${pl(V.muertas,'muerta','muertas ')}</b></span>`:''}</div>
<div class="vg">${L.map(([l,a])=>`<article class="card"><h3>${esc(l)}</h3><ul class="vl">${a.map(c=>`<li>${c.q in QI?`<button data-o="${QI[c.q]}" style="border:0;background:none;padding:0;cursor:pointer" aria-label="Ficha de ${esc(c.n)}">${ico(c.q)}</button>`:ico(c.q)}<div>${esc(c.n)} ×${fmt(c.num)}${c.seco?`<span class="sub bad">${c.seco===c.num?'Sin regar':`${c.seco} sin regar`}</span>`:''}${c.marchita?'<span class="sub bad">No le da tiempo antes del cambio de estación</span>':''}${c.rebrota&&c.dias>=0?'<span class="sub">Vuelve a dar fruto</span>':''}</div><span class="r ${c.dias===0?'good':c.dias<0?'bad':''}">${cuando(c.dias)}${c.dias>0?`<span class="sub">${fecha(c.dias)}</span>`:''}</span></li>`).join('')}</ul></article>`).join('')}</div><p class="note">Los días cuentan si riegas todos los días: cada día sin agua es un día más.</p>`}

function maquinas(){if(F('maquinas'))return'<h3>Máquinas</h3>'+ND;const M=V.maquinas;return`<h3>Máquinas</h3>${M.length?`<ul class="vl">${M.slice(0,30).map(m=>`<li>${ico(m.q)}<div>${esc(m.n)}${m.num>1?` ×${m.num}`:''}<span class="sub">${esc(m.mn)} · ${esc(m.ln)}</span></div><span class="r ${m.min?'':'good'}">${m.min?esperaMin(m.min):'Lista'}</span></li>`).join('')}</ul>${M.length>30?`<p class="note">Y ${M.length-30} grupos más.</p>`:''}`:'<p class="note">Ninguna en marcha.</p>'}`}
function animales(){if(F('animales'))return'<h3>Animales</h3>'+ND;const G={};for(const a of V.animales)(G[a.casa]??=[]).push(a);return`<h3>Animales</h3>${V.animales.length?Object.entries(G).map(([c,a])=>`<div class="vh2">${esc(c)}</div><ul class="vl dos">${a.map(x=>`<li><div>${esc(x.n)}<span class="sub">${esc(x.tipo)}${x.producto?` · tiene ${esc(x.producto.toLowerCase())}`:''}</span></div><span class="r ${x.acariciado?'good':'bad'}">${x.acariciado?'Acariciado':'Sin acariciar'}</span></li>`).join('')}</ul>`).join(''):'<p class="note">Todavía no tienes.</p>'}`}
function encargos(){if(F('encargos'))return'<h3>Diario de misiones</h3>'+ND;return`<h3>Diario de misiones</h3>${V.encargos.length?`<ul class="vl dos">${V.encargos.map(e=>`<li><div>${esc(e.n)}<span class="sub">${esc(e.o)}</span></div><span class="r ${e.hecho?'good':''}">${e.hecho?'Hecha':e.dias>=0?pl(e.dias,'día','días'):''}</span></li>`).join('')}</ul>`:'<p class="note">No tienes misiones activas.</p>'}`}
/* tablones */
const quienN=q=>byV[q]?.n||q,quienH=q=>byV[q]?`<button class="fc" data-v="${byV[q].i}" data-tb="r" aria-label="Rutina de ${byV[q].n}">${face(byV[q].i)}</button>`:'<span class="vq" style="width:40px;height:40px" aria-hidden="true">!</span>';
const tienes=q=>V.cofres.filter(c=>c.q===q).reduce((a,c)=>a+c.num,0);
const PLA={Week:'7 días',TwoWeeks:'14 días',Month:'28 días',TwoDays:'2 días',ThreeDays:'3 días',OneDay:'1 día'};
const pide=(q,x)=>`<li>${quienH(q.quien)}<div><b>${esc(q.n)}</b><span class="sub">${q.quien?`Lo pide ${esc(quienN(q.quien))}`:''}</span><span style="display:block">${esc(q.o||q.d||'')}</span>${q.q?`<span class="chips" style="margin:4px 0">${q.q in QI?chip(QI[q.q],q.num>1?` ×${q.num}`:''):`<span class="tag">${esc(q.q)}</span>`}${tienes(q.q)?`<span class="good">Tienes ${fmt(tienes(q.q))}</span>`:''}</span>`:''}</div><span class="r">${q.premio?g(q.premio):''}${x}</span></li>`;
function ayudaP(){const H='<h3>Necesito ayuda</h3>';if(F('ayuda'))return H+ND;const a=V.ayuda;if(!a)return H+'<p class="note">Se verá cuando guardes una partida con esta versión del mod.</p>';
  const hoy=a.hoy&&!a.aceptada?`<div class="vh2">En el tablón, hoy</div><ul class="vl qui">${pide(a.hoy,'<span class="sub">2 días para hacerlo</span>')}</ul>`:'';
  return H+(hoy||`<p class="note">${a.aceptada?'Ya has cogido la petición de hoy.':'Hoy no hay ninguna petición en el tablón de Pierre.'}</p>`)+(a.activas.length?`<div class="vh2">Aceptadas</div><ul class="vl qui">${a.activas.map(q=>pide(q,`<span class="sub ${q.hecho?'good':''}">${q.hecho?'Hecha':q.dias>=0?pl(q.dias,'día','días'):''}${q.num>1&&q.llevas?` · ${q.llevas} de ${q.num}`:''}</span>`)).join('')}</ul>`:'')}
function pedidosP(){const H='<h3>Tablón de pedidos especiales</h3>';if(F('pedidos'))return H+ND;const p=V.pedidos;if(!p)return H+'<p class="note">Se verá cuando guardes una partida con esta versión del mod.</p>';
  const li=(o,x)=>`<li>${quienH(o.quien)}<div><b>${esc(o.n)}</b><span class="sub">${o.quien&&byV[o.quien]?`Lo pide ${esc(quienN(o.quien))}`:o.tipo==='Qi'?'Sr. Qi':''}</span>${o.ob.map(b=>`<span style="display:block" class="${b.hecho?'good':''}">${esc(b.t)} <span class="sub" style="display:inline">${b.total>1?`${fmt(b.llevas)} de ${fmt(b.total)}`:b.hecho?'hecho':''}</span></span>`).join('')}</div><span class="r">${o.premio?g(o.premio):''}<span class="sub">${x}</span></span></li>`;
  const G=[['','Pueblo, cambia cada lunes'],['Qi','Cuarto de nueces del Sr. Qi'],['DesertFestivalMarlon','Festival del Desierto']].map(([t,n])=>{const L=p.hay.filter(o=>o.tipo===t);if(!L.length||p.aceptados.includes(t))return'';return`<div class="vh2">Disponibles: ${n}</div><ul class="vl qui">${L.map(o=>li(o,PLA[o.plazo]?`${PLA[o.plazo]} de plazo`:'')).join('')}</ul>`}).join('');
  const A=p.activos.length?`<div class="vh2">En marcha</div><ul class="vl qui">${p.activos.map(o=>li(o,o.hecho?'Hecho':o.dias>=0?`quedan ${pl(o.dias,'día','días')}`:'')).join('')}</ul>`:'';
  return H+(A+G||`<p class="note">${p.abierto?'Ahora mismo no hay ninguno por elegir.':'El tablón se abre el 2 de otoño del primer año, junto a la casa del alcalde.'}</p>`)}
/* efectos: los nombres y las descripciones los da el juego */
const EFN={FarmingLevel:'Agricultura',FishingLevel:'Pesca',MiningLevel:'Minería',LuckLevel:'Suerte',ForagingLevel:'Recolección',CombatLevel:'Combate',MaxStamina:'Energía máxima',MagneticRadius:'Magnetismo',Speed:'Velocidad',Defense:'Defensa',Attack:'Ataque',Immunity:'Inmunidad',AttackMultiplier:'Daño',KnockbackMultiplier:'Empuje',WeaponSpeedMultiplier:'Velocidad de ataque',CriticalChanceMultiplier:'Probabilidad de crítico',CriticalPowerMultiplier:'Daño crítico',WeaponPrecisionMultiplier:'Precisión'};
const efT=(k,v)=>`${v>0?'+':'−'}${/Multiplier/.test(k)?dec(String(Math.round(Math.abs(v)*100)))+' %':dec(String(Math.round(Math.abs(v)*10)/10))} ${EFN[k]||k}`;
const BEN=[['Velocidad','caminas más deprisa'],['Suerte','+1 de suerte'],['Energía','energía infinita: riega y pica sin límite'],['Aguas','los tres primeros peces son mucho más fáciles'],['Amistad','ganas más amistad al hablar con la gente'],['Garras','+10 % de probabilidad de golpe crítico'],['Mariposa','aparece una mariposa prismática en el valle: atrápala']],REY=['+1 mineral en cada nodo','más escaleras y pozos en la mina','más carbón','las bombas no te hacen daño','más geodas'];
function bufosP(){const H='<h3>Efectos activos</h3>';if(F('bufos'))return H+ND;const L=V.bufos;
  return H+(L.length?`<ul class="vl">${L.map(b=>{const e=Object.entries(b.ef||{}).map(([k,v])=>efT(k,v)).join(' · '),q=/^statue_of/.test(b.id)?'(BC)StatueOfBlessings':/^dwarfStatue/.test(b.id)?'(BC)StatueOfTheDwarfKing':'';return`<li>${q in QI?ic(QI[q],32):'<span class="vq" style="width:32px;height:32px" aria-hidden="true">+</span>'}<div>${esc(b.n)}${b.d?`<span class="sub">${esc(b.d)}</span>`:''}${e?`<span class="sub good">${esc(e)}</span>`:''}</div><span class="r">${b.s<0?'Todo el día':b.s>=60?`${Math.floor(b.s/60)} min ${b.s%60} s`:`${b.s} s`}</span></li>`}).join('')}</ul>`:'<p class="note">Ninguno. La comida, la bebida y las estatuas dan efectos, y aquí verás cuáles tienes y qué suman.</p>')
  +`<details class="prof"><summary>Qué hace cada estatua</summary><div class="esb"><b>Estatua de las Bendiciones</b><span class="sub">Tócala una vez al día: el efecto es al azar y dura hasta que duermes.</span><ul class="l">${BEN.map(([n,d],i)=>`<li class="${L.some(b=>b.id==='statue_of_blessings_'+i)?'good':''}"><b>${n}:</b> ${d}</li>`).join('')}</ul><b>Estatua del Rey Enano</b><span class="sub">Cada día te deja elegir entre dos de estos efectos.</span><ul class="l">${REY.map((d,i)=>`<li class="${L.some(b=>b.id==='dwarfStatue_'+i)?'good':''}">${cap(d)}</li>`).join('')}</ul></div></details>`}
function mariposaP(){const H='<h3>Mariposa prismática</h3>';if(F('mariposa'))return H+ND;const m=V.mariposa;
  if(!m)return H+'<p class="note">Aparece cuando la Estatua de las Bendiciones te da la Bendición de la Mariposa. Ese día, aquí verás dónde está.</p>';
  const p=m.x!=null&&GE.loc[m.l];return H+`<div class="vk">${esc(lname(m.l))}</div><p>${m.vista?'<b class="good">La tienes cerca:</b> esta es su posición ahora mismo.':'Aparecerá en este punto cuando entres en la zona, y desde ahí empezará a volar.'}</p>${p?`<p><button class="btn" data-pl="${m.l}||${m.x}|${m.y}|${m.vista?'La mariposa está aquí':'La mariposa aparecerá aquí'}">Ver en el plano</button></p>`:''}<p class="note">Acércate a menos de dos casillas y quédate a su lado un par de segundos. Te da una esquirla prismática y algo de dinero. Solo está hoy.</p>`}
function cofres(){if(!V)return;if(F('cofres')){poner('v-cof',ND);return}const q=$('#v-q').value;if(!q){poner('v-cof',`<p class="note">Escribe el nombre de un objeto para saber en qué cofre está. Tienes ${pl(V.cofres.length,'montón guardado','montones guardados')}.</p>`);return}
  const L=V.cofres.filter(c=>match(nrm(c.n),q));poner('v-cof',L.length?`<div class="card"><ul class="vl">${L.slice(0,40).map(c=>`<li>${ico(c.q)}<div>${esc(c.n)}${CAL[c.c]?` <span class="sub" style="display:inline">${CAL[c.c]}</span>`:''}<span class="sub">${esc(c.ln)}</span></div><span class="r">×${fmt(c.num)}</span></li>`).join('')}</ul></div>`:'<p class="empty">No tienes ninguno guardado.</p>')}

function vivoP(){poner('v-est',estado());const s=$('#v-seg');if(s)s.onchange=e=>{seguir=e.target.checked;firma='';if(V)sincronizar()};const p=$('#v-par');if(p)p.onchange=e=>{elegida=e.target.value;firma='';usarGuardada()};
  $('#v-cuerpo').hidden=!V;if(!V)return;for(const[id,f]of[['v-hoy',tareas],['v-riego',riego],['v-dinero',dinero],['v-cult',cultivos],['v-maq',maquinas],['v-ani',animales],['v-enc',encargos],['v-ayu',ayudaP],['v-ped',pedidosP],['v-buf',bufosP],['v-mar',mariposaP]]){let h;try{h=f()}catch(e){console.error(e);h=ND}poner(id,h)}cofres()}

/* La guía copia tu partida: fecha, corazones, escenas, peces, museo, lotes, herramientas y profesiones */
const PROF={0:'rancher',1:'tiller',4:'artisan',6:'fisher',8:'angler',15:'tapper',20:'smith',23:'gem'};
function sincronizar(){if(!seguir)return;const p=V.progreso,n={s:V.s,d:V.d,y:V.ano,t:Math.min(1560,Math.max(360,V.t)),wx:V.tiempo==='GreenRain'?'green':/Rain|Storm/.test(V.tiempo)?'rain':'sun'};
  /* lo que no se haya podido leer no se toca: queda lo que hubiera marcado */
  for(const[a,b]of[['bus','bus'],['cc','cc'],['puente','br'],['leo','leo'],['isla','isla'],['alcantarillas','alc'],['enano','ena']])if(p[a]!=null)n[b]=+p[a];
  for(const[a,b]of[['profesiones','prof'],['peces','got'],['museo','mus'],['herramientas','tool'],['escenas','esc']])if(p[a])n[b]={};
  for(const x of p.profesiones||[])if(PROF[x])n.prof[PROF[x]]=true;
  for(const q of p.peces||[])if(q in QI)n.got[QI[q]]=1;for(const q of p.museo||[])if(q in QI)n.mus[QI[q]]=1;
  if(p.herramientas)Object.assign(n.tool,p.herramientas);
  if(p.amistad){n.h={};n.rel={};for(const v of D.vil){const f=V.vecinos[v.id],pt=p.amistad[v.id]??0;if(pt>=250)n.h[v.id]=Math.min(14,Math.floor(pt/250));const r=f&&f.rel;if(r==='Dating'||r==='Engaged')n.rel[v.id]='s';if(r==='Married'||r==='Roommate')n.rel[v.id]='c'}}
  /* a quien ya conoces, lo conoces: vale también si la comprobación de arriba ha fallado */if(p.amistad)for(const[a,b]of[['Dwarf','ena'],['Krobus','alc'],['Leo','isla'],['Sandy','bus']])if(p.amistad[a]!=null)n[b]=1;
  if(p.maestrias){n.mae={};p.maestrias.hechas.forEach((h,i)=>{if(h)n.mae[i]=1});n.mx={exp:p.maestrias.exp,hab:p.maestrias.habilidades}}
  if(V.granjaTipo!=null&&V.granjaTipo!==tipoG){tipoG=V.granjaTipo;n.gt=tipoG}
  for(const e of p.escenas||[])if(GE.ev[e])n.esc[e]=1;
  if(p.logros){n.log={};for(const k of p.logros.hechos||[])n.log[k]=1;n.logc=p.logros.cuentas||{};n.logf={};for(const k in p.logros.faltan||{})n.logf[k]=p.logros.faltan[k].map(x=>QI[x.q]??x.n)}
  if(p.lotesNormales&&p.lotes){n.bun={};for(const r of D.bun)for(const b of r.b){const a=p.lotes[b.k];if(a)b.i.forEach((_,x)=>{if(a[x])n.bun[b.k+'-'+x]=1})}}
  const {t,...resto}=n,f=JSON.stringify(resto);Object.assign(st,n);
  if(f!==firma){firma=f;save();date();const y=scrollY;all();scrollTo(0,y);
    /* la ficha de un vecino abierta también cambia, salvo que se esté usando su lista */if(dlg.open&&$('#vtb')&&!/SELECT|INPUT/.test(document.activeElement.tagName)){const c=dlg.firstElementChild,z=c.scrollTop,w=dlg.classList.contains('wide'),a=document.activeElement.dataset?.h;vil(vt.i);c.scrollTop=z;if(w)dlg.classList.add('wide');if(a)$(`#vhs [data-h="${a}"]`)?.focus({preventScroll:true})}}
  if(cur==='mapa'&&!$('#s-mapa').contains(document.activeElement))mapv()}
/* En el mapa, la posición real de cada vecino en lugar de la prevista */
const LG={Farm:'Granja',FarmHouse:'Granja',Trailer_Big:'Trailer'},preve=at;
at=function(v,m=st.t){const n=V&&!G&&seguir&&V.vecinos[v.id];if(!n||m!==st.t||st.s!==V.s||st.d!==V.d||!n.l)return preve(v,m);
  const l=LG[n.l]||n.l;if(l==='Granja')return{l,x:0,y:0,a:''};if(!GE.loc[l])return preve(v,m);const p=preve(v,m);return{l,x:n.x,y:n.y,a:!n.andando&&!p.mv&&p.l===l?p.a:''}};

const claveDia=()=>`${V.partida}-${V.ano}-${V.s}-${V.d}`;
function aviso(t,h){let e=$('#vt');if(!e){e=document.createElement('div');e.id='vt';e.setAttribute('role','status');document.body.append(e)}e.innerHTML=`<h3>${t}</h3><p>${h}</p><button class="btn">Vale</button>`;e.lastElementChild.onclick=()=>e.remove()}
function nuevoDia(){const a=[];if(F('total'))a.push('No se ha podido contar qué hay que regar o recoger.');if(V.porRegar)a.push(`Tienes que regar <b>${pl(V.porRegar,'planta','plantas')}</b>.`);if(V.listas)a.push(`Hay <b>${pl(V.listas,'planta lista','plantas listas')}</b> para recoger.`);for(const v of cumple(0))a.push(`Es el cumpleaños de ${v.n}.`);if(!a.length)a.push(V.total?'Hoy no hace falta regar.':'No tienes nada plantado.');aviso(`${cap(DN[(V.d-1)%7])}, ${V.d} de ${low(SN[V.s])}`,a.join('<br>'))}
function recibir(j){conectado=true;fallosRed=0;averia=!!j.error;if(!j.listo){diaVisto='';if(!G||!V)usarGuardada();else if(cur==='vivo')vivoP();return}
  V=normal(j);G=null;
  /* otros mods han añadido algo desde que se abrió la página: se recarga una vez para sumarlo */if(V.otros&&V.otros!==(window.OTROS?.sello||''))try{if(sessionStorage.otros!==V.otros){sessionStorage.otros=V.otros;location.reload();return}}catch{}
  versiones();elegida=V.partida;const k=claveDia();tope={[k]:Math.max(tope[k]||0,V.porRegar)};if(k!==diaVisto){diaVisto=k;recargarGuardadas();nuevoDia()}
  document.title=(V.porRegar?`(${V.porRegar} por regar) `:'')+'Granja en vivo';sincronizar();if(cur==='vivo')vivoP()}
async function pedir(){if(ARCHIVO)return usarGuardada();try{const r=await fetch('estado',{cache:'no-store',signal:AbortSignal.timeout(4000)});if(!r.ok)throw 0;const j=await r.json();recibir(j)}catch(e){if(e instanceof Error&&!/fetch|abort|timed?/i.test(e.name+e.message))console.error(e);if(++fallosRed>2&&conectado){conectado=false;diaVisto='';usarGuardada()}else if(!conectado&&!V)usarGuardada()}setTimeout(pedir,conectado?PERIODO:3000)}
return{vivoP,pedir,recibir,datos:()=>V};
})();
