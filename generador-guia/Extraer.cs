using System;using System.Collections.Generic;using System.IO;using System.Reflection;using System.Text.Json;using Microsoft.Xna.Framework.Content;
class Sp:IServiceProvider{public object GetService(Type t){return null;}}
class X{
// La lista, más los archivos que haya en esas mismas carpetas y no conozca: vecinos, imágenes o textos de una versión más nueva
static List<string> Lista(string root,string[] fija){var r=new List<string>();var hay=new HashSet<string>(StringComparer.OrdinalIgnoreCase);var dirs=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
foreach(var l in fija){var n=l.Trim();if(n=="")continue;r.Add(n);hay.Add(n);bool t=n.StartsWith("T:");var d=(t?n.Substring(2):n);int i=d.LastIndexOf('/');if(i>0)d=d.Substring(0,i);if(t?(d=="Portraits"||d=="TileSheets"):(d=="Characters/Dialogue"||d=="Characters/schedules"||d=="Strings"||d=="Strings/schedules"||d=="Data/Events"))dirs.Add((t?"T:":"")+d);}
foreach(var k in dirs){bool t=k.StartsWith("T:");var d=t?k.Substring(2):k;var c=Path.Combine(root,d);if(!Directory.Exists(c))continue;foreach(var f in Directory.GetFiles(c,"*.xnb")){var b=Path.GetFileNameWithoutExtension(f);int p=b.LastIndexOf('.');if(p>0&&(t||b.Substring(p)!=".es-ES"))continue;var n=(t?"T:":"")+d+"/"+b;if(hay.Add(n))r.Add(n);}}
return r;}
static void Main(string[] a){string root=a[0],o=a[1];
var cm=new ContentManager(new Sp(),root);
var op=new JsonSerializerOptions();op.IncludeFields=true;op.Encoder=System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping;
var mg=typeof(ContentManager).Assembly;Type lz=null;foreach(var t in mg.GetTypes())if(t.Name=="LzxDecoderStream")lz=t;
foreach(var line in Lista(root,File.ReadAllLines(a[2]))){var n=line.Trim();if(n=="")continue;var fn=n.Replace("/","__").Replace(" ","_");
try{ if(n.StartsWith("T:")){n=n.Substring(2);fn=fn.Substring(2);using(var f=File.OpenRead(Path.Combine(root,n+".xnb"))){var r=new BinaryReader(f);r.ReadBytes(5);int fl=r.ReadByte();int cs=r.ReadInt32();Stream s=f;
if((fl&0x80)!=0){int ds=r.ReadInt32();s=(Stream)Activator.CreateInstance(lz,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic,null,new object[]{f,ds,cs-14},null);}
using(var w=File.Create(Path.Combine(o,"tex",fn+".bin")))s.CopyTo(w);}}
else{object v=cm.Load<object>(n);File.WriteAllText(Path.Combine(o,"json",fn+".json"),JsonSerializer.Serialize(v,v.GetType(),op));}
}catch(Exception e){Console.WriteLine("ERR "+n+" "+e.GetType().Name+" "+e.Message+" "+(e.InnerException==null?"":e.InnerException.Message));}}}}
