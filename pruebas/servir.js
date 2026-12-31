// Sirve el panel con los datos de ejemplo del banco de pruebas, para verlo sin abrir el juego.
const http=require('http'),fs=require('fs'),path=require('path');const s=path.join(__dirname,'salida');let modo='antojo-ejemplo';
http.createServer((q,r)=>{const u=new URL(q.url,'http://x');if(u.pathname==='/modo'){modo=u.searchParams.get('m');return r.end(modo)}
if(u.pathname==='/estado'){if(modo==='caido'){r.statusCode=500;return r.end()}r.setHeader('content-type','application/json');return r.end(modo==='titulo'?'{"listo":false}':fs.readFileSync(path.join(s,path.basename(modo)+'.json')))}
if(u.pathname==='/otros.js'){r.setHeader('content-type','text/javascript; charset=utf-8');return r.end(modo==='antojo-ejemplo'?fs.readFileSync(path.join(s,'antojo-otros.js')):'')}
if(u.pathname==='/guardado.js'){r.setHeader('content-type','text/javascript; charset=utf-8');return r.end(fs.readFileSync(path.join(s,'mod','guardado.js')))}
if(/^\/(panel(-en)?\.html)?$/.test(u.pathname)){r.setHeader('content-type','text/html; charset=utf-8');return r.end(fs.readFileSync(path.join(__dirname,'..','dist','GranjaEnVivo',u.pathname.slice(1)||'panel.html')))}r.statusCode=404;r.end()}).listen(8733,'127.0.0.1',()=>console.log('http://localhost:8733'));
