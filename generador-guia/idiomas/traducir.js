// Pasa a otro idioma el código de la guía y del panel: cambia cada texto por el del diccionario y deja igual todo lo demás.
// Uso: node --expose-internals traducir.js en <carpeta de salida>      Con --lista en lugar de la carpeta, escribe los textos que no están en el diccionario.
// Las claves llevan {0}, {1}… donde el código mete un valor. «archivo.js|texto» solo vale en ese archivo.
const fs=require('fs'),path=require('path'),acorn=require('internal/deps/acorn/acorn/dist/acorn');
const LETRA=/\p{L}{2}|(^|\s)[yeoa](\s|$)/u,ATR=/\b(title|aria-label|placeholder|data-px|alt|content)="([^"<>]*)"/g;
exports.crear=(dic,lengua)=>{
  const faltan=new Map(),usadas=new Set();
  const una=(s,ar)=>{for(const k of[ar+'|'+s,s])if(Object.hasOwn(dic,k)){usadas.add(k);return dic[k]}return null};
  /* s lleva {n} en lugar de cada valor. Se busca entero; si no, por trozos entre etiquetas y en los atributos visibles */
  function texto(s,ar){
    const e=una(s,ar);if(e!=null)return e;
    if(!LETRA.test(s.replace(/\{\d+\}/g,'')))return s;
    if(/<[a-z!/]|[\w"]>|<\/?$/i.test(s)){let r='',p=0;for(const m of s.matchAll(/<[^>]*>|^[^<]*>|<[^>]*$/g)){r+=trozo(s.slice(p,m.index),ar)+m[0].replace(ATR,(x,a,v)=>`${a}="${trozo(v,ar)}"`);p=m.index+m[0].length}return r+trozo(s.slice(p),ar)}
    return trozo(s,ar)}
  function trozo(s,ar){const v=s.replace(/\{\d+\}/g,'');if(!LETRA.test(v))return s;
    const n=[],k=s.replace(/\{(\d+)\}/g,(x,i)=>'{'+(n.push(i)-1)+'}'),q=k.trim();let t=una(k,ar);
    if(t==null){t=una(q,ar);if(t!=null)t=k.slice(0,k.indexOf(q))+t+k.slice(k.indexOf(q)+q.length)}
    if(t==null){(faltan.get(q)||faltan.set(q,new Set()).get(q)).add(ar);return s}
    return t.replace(/\{(\d+)\}/g,(x,i)=>'{'+n[i]+'}')}
  function js(src,ar){
    const cortes=[];const ver=n=>{if(!n||typeof n!=='object')return;if(Array.isArray(n))return n.forEach(ver);if(typeof n.type!=='string')return;
      if(n.type==='Literal'){if(n.regex){const t=una(n.raw,ar);if(t!=null)cortes.push([n.start,n.end,t])}else if(typeof n.value==='string'){const t=texto(n.value,ar);if(t!==n.value)cortes.push([n.start,n.end,JSON.stringify(t).replace(/<\/script/gi,'<\\/script')])}return}
      if(n.type==='TemplateLiteral'){let s='';n.quasis.forEach((q,i)=>{s+=q.value.cooked+(i<n.expressions.length?`{${i}}`:'')});const t=texto(s,ar);
        if(t!==s){const ex=n.expressions.map(e=>js.trozo(src,e,ar));cortes.push([n.start,n.end,'`'+t.split(/(\{\d+\})/).map(x=>/^\{\d+\}$/.test(x)?'${'+ex[x.slice(1,-1)]+'}':x.replace(/[\\`]|\$\{/g,'\\$&')).join('')+'`']);return}}
      for(const k in n)if(k!=='type'&&!((n.type==='Property'&&k==='key'&&!n.computed)||(n.type==='MemberExpression'&&k==='property'&&!n.computed)))ver(n[k])};
    js.trozo=(s,e,a)=>{const antes=cortes.length;ver(e);const mios=cortes.splice(antes);return aplicar(s,mios,e.start,e.end)};
    const aplicar=(s,c,a,b)=>{let r='',p=a;for(const[x,y,t]of c.sort((x,y)=>x[0]-y[0])){r+=s.slice(p,x)+t;p=y}return r+s.slice(p,b)};
    ver(acorn.parse(src,{ecmaVersion:'latest',sourceType:'script',allowReturnOutsideFunction:true,allowHashBang:true}));return aplicar(src,cortes,0,src.length)}
  function html(src,ar){return src.replace('<html lang="es">',`<html lang="${lengua}">`).replace(/(<script>)([\s\S]*?)(<\/script>)|(<style>[\s\S]*?<\/style>)|(<!--[\s\S]*?-->)|(<[^>]*>)|([^<]+)/g,(m,a,c,z,st,co,et,tx)=>a?a+js(c.replace('/*DATA*/','/*DATA*/0'),ar).replace('/*DATA*/0','/*DATA*/')+z:st||co||(et?et.replace(ATR,(x,k,v)=>`${k}="${trozo(v,ar)}"`):trozo(tx,ar)))}
  return{js,html,faltan,usadas}};
exports.diccionario=l=>JSON.parse(fs.readFileSync(path.join(__dirname,l+'.json'),'utf8'));
/* Deja en <salida> todo lo que se crea en otro idioma: la guía en guia/ y el panel en web/ */
if(require.main===module){const[,,l,a]=process.argv,g=path.join(__dirname,'..'),w=path.join(g,'..','web');
  if(!a||a==='--lista'){const T=exports.crear({},l);hacer(T);for(const k of T.faltan.keys())if(!Object.keys(exports.diccionario(l)).some(x=>x===k||x.endsWith('|'+k)))console.log(JSON.stringify(k))}
  else{const d=exports.diccionario(l),T=exports.crear(d,l);hacer(T,a);const sobran=Object.keys(d).filter(k=>!T.usadas.has(k));
    /* un texto con tilde o signos españoles que no esté en el diccionario saldría en español */
    const mal=[...T.faltan.keys()].filter(k=>/[áéíóúñ¿¡«]/i.test(k)&&!/[\u0300]/.test(k));if(mal.length){console.error('Faltan en '+l+'.json:\n'+mal.join('\n'));process.exitCode=1}
    if(sobran.length)console.log('Ya no se usan: '+sobran.join(' | '));console.log('Traducido:',T.usadas.size,'textos')}
  function hacer(T,a){for(const [de,sub,fs2] of[[g,'guia',['build.js','how.js','geo.js','quests.js','logros.js','easter.js','tpl.html']],[w,'web',['vivo.js','basico.html']]]){if(a)fs.mkdirSync(path.join(a,sub),{recursive:true});
    for(const f of fs2){const t=T[/html$/.test(f)?'html':'js'](fs.readFileSync(path.join(de,f),'utf8'),f);if(a)fs.writeFileSync(path.join(a,sub,f),t)}}}}
