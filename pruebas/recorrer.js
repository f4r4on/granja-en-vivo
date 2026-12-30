// Se ejecuta en el navegador con una guía abierta: abre todas las pestañas y fichas y devuelve los errores.
window.recorrido=(async()=>{const er=new Set();addEventListener('error',e=>er.add(e.message+' :'+e.lineno));const pr=(n,f)=>{try{f()}catch(e){er.add(n+': '+e.message)}};
for(const[k]of TABS)pr('pestaña '+k,()=>{tab(k);R[k]()});D.items.forEach((o,i)=>pr('objeto '+o.q,()=>item(i)));
for(const v of D.vil)for(const t of['h','r','g'])pr('vecino '+v.id+' '+t,()=>vil(v.i,t));
for(const m of['now','home','build'])for(const r of[0,1])for(const t of[360,900,1500])pr('mapa '+m,()=>{mo.m=m;mo.r=r;st.t=t;mapv()});
for(const l in D.geo.loc)pr('plano '+l,()=>plan(l));for(let s=0;s<4;s++)for(const d of[1,16,28])pr('fecha',()=>{setD(s,d);for(const[k]of TABS)R[k]()});
pr('calendario',()=>$('#vcal').click());dlg.close();return{errores:[...er].slice(0,25),n:er.size,objetos:D.items.length,vecinos:D.vil.length}})()
