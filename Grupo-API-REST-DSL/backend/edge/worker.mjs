import {compile,DslError,identifier,openApi,routeFor} from "./compiler.mjs";
import {accountRequest,accountsReady,AuthError,limitAccount,principal,windowLimit} from "./accounts.mjs";
import {zipFiles} from "./zip.mjs";
import {collectionQuery} from "./collection-query.mjs";

const encoder=new TextEncoder();
const noCache={"Cache-Control":"private, no-store","X-Content-Type-Options":"nosniff"};
const definitionFields="id,substr(name,instr(name,'|')+1) AS name,substr(route,instr(route,'|')+1) AS route,source,version,status,published_compilation_id AS publishedCompilationId,updated_at AS updatedAt";
const scoped=(owner,value)=>owner ? owner+"|"+value : value;
const resourceName="[a-z][a-z0-9_]{0,65}";
const numericId="[1-9][0-9]{0,9}";
const apiPath=new RegExp("^/api/("+resourceName+")(?:/("+numericId+"))?$");
const compilePath=new RegExp("^/admin/resources/"+numericId+"/compile$");
const downloadPath=new RegExp("^/admin/compilations/"+numericId+"/download$");
const requestLimits={read:[180,2400],write:[30,300],compile:[5,40],download:[10,60]};

class Failure extends Error {
  constructor(status,message,errors){super(message);this.status=status;this.errors=errors;}
}

function json(data,status=200,headers={}) {
  return Response.json(data,{status,headers:{...noCache,...headers}});
}
function problem(status,detail,errors,retryAfter){
  const headers=status===401?{"WWW-Authenticate":"ApiKey"}:{};
  if(retryAfter)headers["Retry-After"]=String(retryAfter);
  return json({status,title:detail,detail,...(errors?{errors}:{})},status,headers);
}
function noContent(){return new Response(null,{status:204,headers:noCache});}
function statement(db,sql,...args){const s=db.prepare(sql);return args.length?s.bind(...args):s;}
async function first(db,sql,...args){return statement(db,sql,...args).first();}
async function list(db,sql,...args){return (await statement(db,sql,...args).all()).results;}

async function authorized(secret,value){
  if(typeof secret!=="string"||secret.length<32||!value||value.length>512||value.includes(","))return false;
  const key=await crypto.subtle.importKey("raw",encoder.encode(secret),{name:"HMAC",hash:"SHA-256"},false,["sign","verify"]);
  const signature=await crypto.subtle.sign("HMAC",key,encoder.encode(secret));
  return crypto.subtle.verify("HMAC",key,signature,encoder.encode(value));
}
async function body(req,maxBytes=65536){
  if(req.headers.get("content-type")?.split(";",1)[0].trim().toLowerCase()!=="application/json") throw new Failure(415,"Se requiere JSON.");
  const reader=req.body?.getReader();
  if(!reader)throw new Failure(400,"Falta el cuerpo JSON.");
  const buffer=new Uint8Array(maxBytes);let size=0;
  try {
    for(;;){
      const {done,value}=await reader.read();if(done)break;
      if(size+value.length>buffer.length){await reader.cancel();throw new Failure(413,"Solicitud demasiado grande.");}
      buffer.set(value,size);size+=value.length;
    }
  } finally {reader.releaseLock();}
  let data;
  try{data=JSON.parse(new TextDecoder("utf-8",{fatal:true}).decode(buffer.subarray(0,size)));}catch{throw new Failure(400,"JSON inválido.");}
  if(!data||typeof data!=="object"||Array.isArray(data))throw new Failure(400,"Se requiere un objeto JSON.");
  return data;
}

async function definition(db,id,owner){
  const row=await first(db,"SELECT "+definitionFields+" FROM definitions WHERE id=? AND owner_id=?",id,owner);
  if(!row)throw new Failure(404,"Definición no encontrada.");
  return row;
}
async function published(db,id,owner){
  const row=await first(db,"SELECT c.result FROM definitions d JOIN compilations c ON c.id=d.published_compilation_id WHERE d.id=? AND d.owner_id=?",id,owner);
  return row?JSON.parse(row.result):null;
}
function endpoints(ast){
  if(!ast)return [];
  return ast.operations.flatMap(method=>method==="GET"?[{method,path:ast.route},{method,path:ast.route+"/{id}"}]:[{method,path:ast.route+(["PUT","DELETE"].includes(method)?"/{id}":"")}]);
}
function validateDefinition(input,updating){
  if(!identifier(input.name)||typeof input.source!=="string"||!input.source.trim()||input.source.length>24000)throw new Failure(400,"Nombre o fuente no válidos.");
  if(updating&&!Number.isSafeInteger(input.version))throw new Failure(400,"Se requiere la versión de la definición.");
}
function validateRecord(input,ast){
  const fields=ast.fields.filter(f=>f.name!=="id");
  const errors=Object.create(null);
  for(const key of Object.keys(input))if(!fields.some(f=>f.name===key))throw new Failure(400,"La solicitud contiene campos fuera del modelo.");
  for(const f of fields){
    const v=Object.hasOwn(input,f.name)?input[f.name]:undefined;
    let valid=false;
    switch(f.type){
      case "texto": valid=typeof v==="string"&&v.trim().length>0&&v.length<=255;break;
      case "entero": valid=Number.isInteger(v)&&v>=-2147483648&&v<=2147483647;break;
      case "decimal": valid=typeof v==="number"&&Number.isFinite(v)&&Math.abs(v)<=9999999999999.99&&/^-?\d+(?:\.\d{1,2})?$/.test(String(v));break;
      case "booleano": valid=typeof v==="boolean";break;
      case "fecha": valid=typeof v==="string"&&/^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}(?::\d{2}(?:\.\d{1,7})?)?(?:Z|[+-]\d{2}:\d{2})?$/.test(v)&& !Number.isNaN(Date.parse(v)) && new Date(v.slice(0,10)+"T00:00:00Z").toISOString().slice(0,10)===v.slice(0,10);break;
    }
    if(!valid)errors[f.name]=["Se requiere un valor de tipo "+f.type+"."];
  }
  if(Object.keys(errors).length)throw new Failure(400,"Revisa los datos del registro.",errors);
  return JSON.stringify(Object.fromEntries(fields.map(f=>[f.name,input[f.name]])));
}
function record(row,ast){
  const data=JSON.parse(row.data);
  const defaults={entero:0,texto:"",decimal:0,booleano:false,fecha:"0001-01-01T00:00:00"};
  return Object.fromEntries([["id",row.id],...ast.fields.filter(f=>f.name!=="id").map(f=>[f.name,Object.hasOwn(data,f.name)?data[f.name]:defaults[f.type]])]);
}
function checkConfirmation(url){
  if(url.searchParams.size!==1||url.searchParams.get("confirm")!=="true") throw new Failure(400,"Confirma la eliminación.");
}
async function compilation(db,id,owner){
  const row=await first(db,"SELECT id,resource_id AS resourceDefinitionId,source_version AS sourceVersion,source,state,diagnostics,result,created_at AS createdAt FROM compilations WHERE id=? AND resource_id IN (SELECT id FROM definitions WHERE owner_id=?)",id,owner);
  if(!row)throw new Failure(404,"Compilación no encontrada.");
  const result=row.result?JSON.parse(row.result):null;
  return {...row,result,artifacts:Object.entries(result?.files??{}).map(([name,content])=>({name,content}))};
}
async function build(db,d,owner){
  let result;
  try{
    result=compile(d.source);
    if(result.ast.name!==d.name)throw new DslError("El nombre del DSL debe coincidir con la definición.");
    if(d.publishedCompilationId){
      const prev=await published(db,d.id,owner);
      if(prev?.ast.fields.some(old=>!result.ast.fields.some(f=>f.name===old.name&&f.type===old.type)))throw new DslError("No se pueden retirar campos publicados ni cambiar su tipo.");
    }
  }catch(e){
    if(!(e instanceof DslError))throw e;
    await statement(db,"INSERT INTO compilations(resource_id,source_version,source,state,diagnostics) SELECT id,version,source,'Error',? FROM definitions WHERE id=? AND version=?",e.message,d.id,d.version).run();
    throw new Failure(422,e.message);
  }
  const saved=await first(db,"INSERT INTO compilations(resource_id,source_version,source,state,diagnostics,result) SELECT id,version,source,'Completada',?,? FROM definitions WHERE id=? AND version=? RETURNING id","Análisis léxico, sintáctico y semántico completado. Modelo ejecutable publicado en el runtime.",JSON.stringify(result),d.id,d.version);
  if(!saved)throw new Failure(409,"La fuente cambió durante la compilación.");
  return result;
}
async function throttleCompile(db){
  const bucket="compile:"+Math.floor(Date.now()/60000);
  await statement(db,"DELETE FROM write_limits WHERE bucket<>?",bucket).run();
  const row=await first(db,"INSERT INTO write_limits(bucket,hits) VALUES (?,1) ON CONFLICT(bucket) DO UPDATE SET hits=hits+1 WHERE hits<15 RETURNING hits",bucket);
  if(!row)throw new AuthError(429,"Límite de solicitudes alcanzado. Intenta más tarde.",60-Math.floor(Date.now()/1000)%60);
}

async function business(req,db,url,match,owner,page){
  const method=req.method==="HEAD"?"GET":req.method;
  const d=await first(db,"SELECT id FROM definitions WHERE route=? AND owner_id=?",scoped(owner,"/api/"+match[1]),owner);
  if(!d)throw new Failure(404,"Recurso no encontrado.");
  const result=await published(db,d.id,owner);
  if(!result)throw new Failure(409,"Compila el recurso antes de usar la API.");
  const ast=result.ast,id=Number(match[2]||0);
  if(!ast.operations.includes(method))throw new Failure(405,"La operación no fue declarada en el DSL.");
  if(method==="GET"){
    if(!id)return json((await list(db,"SELECT id,data FROM records WHERE resource_id=? AND id>? ORDER BY id LIMIT ?",d.id,page.after,page.limit)).map(row=>record(row,ast)));
    const row=await first(db,"SELECT id,data FROM records WHERE resource_id=? AND id=?",d.id,id);
    if(!row)throw new Failure(404,"Registro no encontrado.");
    return json(record(row,ast));
  }
  if(method==="POST"&&!id){
    const data=validateRecord(await body(req),ast);
    const row=await first(db,"INSERT INTO records(resource_id,data) SELECT ?,? WHERE ?=0 OR ((SELECT count(*) FROM records WHERE resource_id=?)<1000 AND (SELECT count(*) FROM definitions JOIN records ON records.resource_id=definitions.id WHERE definitions.owner_id=?)<4000) RETURNING id,data",d.id,data,owner,d.id,owner);
    if(!row)throw new Failure(409,"No hay espacio para más registros. Elimina los que ya no necesites.");
    return json(record(row,ast),201,{Location:ast.route+"/"+row.id});
  }
  if(method==="PUT"&&id){
    const data=validateRecord(await body(req),ast);
    const row=await first(db,"UPDATE records SET data=? WHERE resource_id=? AND id=? RETURNING id,data",data,d.id,id);
    if(!row)throw new Failure(404,"Registro no encontrado.");
    return json(record(row,ast));
  }
  if(method==="DELETE"&&id){
    checkConfirmation(url);
    const row=await first(db,"DELETE FROM records WHERE resource_id=? AND id=? RETURNING id",d.id,id);
    if(!row)throw new Failure(404,"Registro no encontrado.");
    return noContent();
  }
  throw new Failure(404,"Ruta no encontrada.");
}

function swagger(file,spec){
  if(file==="v1/swagger.json")return json(spec);
  if(file==="index.html")return new Response('<!doctype html><html lang="es"><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><title>Forja · Swagger</title><link rel="stylesheet" href="/forja-swagger/swagger-ui.css"><div id="swagger-ui"></div><script src="/forja-swagger/swagger-ui-bundle.js" defer></script><script src="index.js" defer></script></html>',{headers:{...noCache,"Content-Type":"text/html; charset=utf-8","Content-Security-Policy":"default-src 'none'; script-src 'self'; style-src 'self' 'unsafe-inline'; connect-src 'self'; img-src 'self' data:; frame-ancestors 'none'; base-uri 'none'"}});
  if(file==="index.js")return new Response('SwaggerUIBundle({url:"v1/swagger.json",dom_id:"#swagger-ui",validatorUrl:null,persistAuthorization:false});',{headers:{...noCache,"Content-Type":"text/javascript; charset=utf-8"}});
  throw new Failure(404,"Documento no encontrado.");
}

async function handle(req,env){
  if(!await authorized(env.ORIGIN_KEY,req.headers.get("X-Forja-Origin-Key")))return problem(403,"Origen no autorizado.");
  if(env.REQUEST_LIMITER){
    const client=req.headers.get("X-Forja-Client-IP")??"unknown";
    const {success}=await env.REQUEST_LIMITER.limit({key:client});
    if(!success)return problem(429,"Límite de solicitudes alcanzado.",null,60);
  }
  const url=new URL(req.url),path=url.pathname,db=env.DB,method=req.method==="HEAD"?"GET":req.method;
  const writes=["POST","PUT","DELETE"].includes(method);
  const page=collectionQuery(method,path.slice(1),url.searchParams);
  if(!writes&&method!=="GET")throw new Failure(405,"Método no admitido.");
  if(method==="DELETE")checkConfirmation(url);
  else if(url.searchParams.size&&!page)throw new Failure(400,"Parámetros de solicitud no válidos.");
  const accountMode=env.ACCOUNT_MODE==="enabled";
  if(path==="/health"&&method==="GET"){
    return json({status:"ready",database:true,accounts:accountMode,artifactLanguage:"javascript"});
  }
  if(path==="/swagger"||path.startsWith("/swagger/")|| (accountMode&&path==="/admin/auth/verify"))throw new Failure(404,"Ruta no encontrada.");
  if(path.startsWith("/auth/"))return accountRequest(req,env,path,(request)=>body(request,4096));
  let owner=0;
  if(accountMode){
    if(!accountsReady(env))throw new Failure(503,"El acceso no está disponible en este momento.");
    const account=await principal(req,env,!apiPath.test(path));
    if(!account)return problem(401,"Inicia sesión o utiliza una API key personal.");
    owner=account.id;
    const kind=method==="POST"&&compilePath.test(path)?"compile":method==="GET"&&downloadPath.test(path)?"download":writes?"write":"read";
    const [burst,daily]=requestLimits[kind];
    await limitAccount(env,account,kind,burst);
    await limitAccount(env,account,kind,daily,86400);
    if(page&&!page.paginated){
      await limitAccount(env,account,"collection-full",24);
      await limitAccount(env,account,"collection-full",240,86400);
    }
  }else if(writes&&!await authorized(env.WRITE_KEY,req.headers.get("X-Api-Key"))){
    return problem(401,"Se requiere una credencial de escritura válida.");
  }
  if(path==="/admin/auth/verify"&&method==="POST")return accountMode?problem(404,"Usa el acceso por correo."):json({authorized:true});
  if(path==="/admin/resources"){
    if(method==="GET")return json(await list(db,"SELECT "+definitionFields+" FROM definitions WHERE owner_id=? ORDER BY id LIMIT 200",owner));
    if(method==="POST"){
      const input=await body(req);validateDefinition(input,false);
      const row=await first(db,"INSERT INTO definitions(name,route,source,owner_id) SELECT ?,?,?,? WHERE ?=0 OR (SELECT count(*) FROM definitions WHERE owner_id=?)<20 ON CONFLICT DO NOTHING RETURNING "+definitionFields,scoped(owner,input.name),scoped(owner,routeFor(input.name)),input.source,owner,owner,owner);
      if(!row)throw new Failure(409,"Ya existe un recurso con ese nombre o ruta, o tu espacio está lleno.");
      return json(row,201,{Location:"/admin/resources/"+row.id});
    }
  }
  let match=path.match(new RegExp("^/admin/resources/("+numericId+")(?:/(sources|result|compile|runtime))?$"));
  if(match){
    const id=Number(match[1]),operation=match[2],d=await definition(db,id,owner);
    if(operation==="compile"&&method==="POST"){
      if(accountMode)await windowLimit(db,"compile:total",60,15);
      else await throttleCompile(db);
      return json(await build(db,d,owner));
    }
    if(operation==="sources"&&method==="GET")return json(await list(db,"SELECT version AS id,version,source,created_at AS createdAt FROM sources WHERE resource_id=? ORDER BY version DESC LIMIT 200",id));
    if(operation==="result"&&method==="GET"){const r=await published(db,id,owner);return r?json(r):noContent();}
    if(operation==="runtime"&&method==="GET")return json({running:!!d.publishedCompilationId,compilationId:d.publishedCompilationId});
    if(!operation&&method==="GET"){const r=await published(db,id,owner);return json({...d,fields:r?.ast.fields??[],endpoints:endpoints(r?.ast),runtime:{running:!!r}});}
    if(!operation&&method==="PUT"){
      const input=await body(req);validateDefinition(input,true);
      if(d.publishedCompilationId&&d.name!==input.name)throw new Failure(409,"El nombre de un recurso publicado es fijo.");
      const route=scoped(owner,routeFor(input.name));
      const name=scoped(owner,input.name);
      if(await first(db,"SELECT id FROM definitions WHERE id<>? AND owner_id=? AND (name=? OR route=?)",id,owner,name,route))throw new Failure(409,"El nombre o la ruta ya existen.");
      const updated=await first(db,"UPDATE OR IGNORE definitions SET name=?,route=?,source=?,version=version+1,status='Borrador',updated_at=strftime('%Y-%m-%dT%H:%M:%fZ','now') WHERE id=? AND version=? AND owner_id=? AND (published_compilation_id IS NULL OR name=? COLLATE BINARY) RETURNING "+definitionFields,name,route,input.source,id,input.version,owner,name);
      if(!updated)throw new Failure(409,"La versión o la definición cambiaron. Recarga antes de guardar.");
      return json(updated);
    }
    if(!operation&&method==="DELETE"){
      if(!await first(db,"DELETE FROM definitions WHERE id=? AND owner_id=? AND status='Borrador' AND published_compilation_id IS NULL RETURNING id",id,owner))throw new Failure(409,"Solo se eliminan borradores sin publicar.");
      return noContent();
    }
  }
  if(path==="/admin/endpoints"&&method==="GET"){
    const rows=await list(db,"SELECT d.id,c.result FROM definitions d JOIN compilations c ON c.id=d.published_compilation_id WHERE d.owner_id=? ORDER BY d.id LIMIT 200",owner);
    return json(rows.flatMap(row=>endpoints(JSON.parse(row.result).ast).map(e=>({...e,resourceDefinitionId:row.id}))));
  }
  if(path==="/admin/compilations"&&method==="GET")return json(await list(db,"SELECT c.id,c.resource_id AS resourceDefinitionId,substr(d.name,instr(d.name,'|')+1) AS name,c.source_version AS sourceVersion,c.state,c.diagnostics,c.created_at AS createdAt,CASE WHEN c.result IS NULL THEN 0 ELSE (SELECT count(*) FROM json_each(c.result,'$.files')) END AS artifactCount FROM compilations c JOIN definitions d ON d.id=c.resource_id WHERE d.owner_id=? ORDER BY c.id DESC LIMIT 200",owner));
  match=path.match(new RegExp("^/admin/compilations/("+numericId+")(/download)?$"));
  if(match&&method==="GET"){
    const c=await compilation(db,Number(match[1]),owner);
    if(!match[2])return json(c);
    if(!c.result)throw new Failure(404,"No hay artefactos para esta compilación.");
    if(accountMode)await windowLimit(db,"download:total",60,45);
    return new Response(zipFiles(c.result.files),{headers:{...noCache,"Content-Type":"application/zip","Content-Disposition":'attachment; filename="Forja-'+c.id+'.zip"'}});
  }
  match=path.match(apiPath);
  if(match)return business(req,db,url,match,owner,page);
  match=path.match(new RegExp("^/runtime/("+numericId+")/swagger/(.+)$"));
  if(match&&method==="GET"){
    const r=await published(db,Number(match[1]),owner);
    if(!r)throw new Failure(404,"Publica el recurso para abrir Swagger.");
    return swagger(match[2],openApi(r.ast));
  }
  throw new Failure(404,"Ruta no encontrada.");
}

export default {async fetch(req,env){
  try{
    const response=await handle(req,env);
    return req.method==="HEAD"?new Response(null,{status:response.status,headers:response.headers}):response;
  }catch(e){
    if(e instanceof Failure || e instanceof AuthError)return problem(e.status,e.message,e.errors,e.retryAfter);
    console.error(JSON.stringify({event:"forja_request_error",type:e?.name??"Error"}));
    return problem(503,"El servicio no está disponible en este momento.");
  }
}};
