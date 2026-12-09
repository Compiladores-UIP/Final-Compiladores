import {pageLimit} from "./collection-query.mjs";

export class DslError extends Error {}
const types = new Set(["entero", "texto", "decimal", "booleano", "fecha"]);
const methods = new Set(["GET", "POST", "PUT", "DELETE"]);
const reserved = new Set(["recurso","operaciones","get","post","put","delete","constructor","prototype","__proto__"]);
export function identifier(name) {
  return typeof name === "string" && /^[A-Za-z][A-Za-z0-9_]{0,63}$/.test(name) && !reserved.has(name.toLowerCase());
}
export function routeFor(name) {
  const lower = name.toLowerCase();
  return "/api/" + (lower.endsWith("s") ? lower : lower.endsWith("z") ? lower.slice(0,-1)+"ces" : lower+(/[aeiou]$/.test(lower)?"s":"es"));
}
export function tokenize(source) {
  const pattern = /\/\/[^\r\n]*|\s+|[A-Za-z][A-Za-z0-9_]*|[{}:]/y;
  const tokens = []; let index = 0, line = 1, column = 1;
  while (index < source.length) {
    pattern.lastIndex = index;
    const match = pattern.exec(source);
    if (!match) throw new DslError("Línea "+line+", columna "+column+": carácter inesperado.");
    const value = match[0];
    if (!/^\s|^\/\//.test(value)) tokens.push({value,line,column,kind:methods.has(value)||["RECURSO","OPERACIONES"].includes(value)?"PALABRA_RESERVADA":types.has(value)?"TIPO":/^[{}:]$/.test(value)?"SÍMBOLO":"IDENTIFICADOR"});
    for (const c of value) { if (c === "\n") { line++; column=1; } else { column++; } }
    index = pattern.lastIndex;
  }
  return tokens;
}
export function parse(tokens) {
  let i = 0;
  function take(expected) {
    const t = tokens[i++];
    if (!t || (expected && expected !== t.value)) throw new DslError("Línea "+(t?.line ?? tokens.at(-1)?.line ?? 1)+": se esperaba "+(expected ?? "un valor")+".");
    return t.value;
  }
  take("RECURSO"); const name=take(); take("{");
  const fields=[];
  while (tokens[i]?.value && tokens[i].value !== "}") {
    const name=take(); take(":"); fields.push({name,type:take()});
  }
  take("}"); take("OPERACIONES"); take("{");
  const operations=[];
  while (tokens[i]?.value && tokens[i].value !== "}") operations.push(take());
  take("}");
  if(i!==tokens.length) throw new DslError("Contenido inesperado después de OPERACIONES.");
  return {name,fields,operations,route:routeFor(name)};
}
export function validate(ast) {
  if(!identifier(ast.name)) throw new DslError("Nombre de recurso no válido.");
  if(!ast.fields.length || ast.fields.length>40) throw new DslError("Declara entre 1 y 40 campos.");
  const names=new Set();
  for(const field of ast.fields) {
    if(!identifier(field.name) || !types.has(field.type)) throw new DslError("Nombre o tipo no válido en "+field.name+".");
    const name=field.name.toLowerCase();
    if(names.has(name)) throw new DslError("Campo duplicado: "+field.name+".");
    names.add(name);
  }
  if(!ast.fields.some(f=>f.name==="id"&&f.type==="entero")) throw new DslError("Se requiere id: entero.");
  if(!ast.operations.length || ast.operations.some(op=>!methods.has(op))) throw new DslError("Declara operaciones GET, POST, PUT o DELETE.");
  if(new Set(ast.operations).size!==ast.operations.length) throw new DslError("Operación HTTP duplicada.");
  return ast;
}
export function compile(source) {
  if(typeof source!=="string"||!source.trim()||source.length>24000) throw new DslError("La fuente debe tener entre 1 y 24 000 caracteres.");
  const tokens=tokenize(source);
  const ast=validate(parse(tokens));
  const serialized=JSON.stringify(ast,null,2);
  const files={
    [ast.name+".mjs"]:"export default "+serialized+";\n",
    "modelo.json":serialized+"\n",
    "openapi.json":JSON.stringify(openApi(ast),null,2)+"\n",
    "README.md":"# "+ast.name+"\n\nAPI: "+ast.route+". El runtime de Forja ejecuta las operaciones del modelo publicado y persiste registros en D1. El módulo .mjs exporta la definición compilada.\n",
  };
  return {tokens,ast,files};
}
export function openApi(ast) {
  const jsonType={entero:{type:"integer",format:"int32"},texto:{type:"string",maxLength:255},decimal:{type:"number",multipleOf:0.01},booleano:{type:"boolean"},fecha:{type:"string",format:"date-time"}};
  const fields=ast.fields.filter(f=>f.name!=="id");
  const shape={type:"object",additionalProperties:false,required:fields.map(f=>f.name),properties:Object.fromEntries(fields.map(f=>[f.name,jsonType[f.type]]))};
  const paths={};
  const routeId=ast.route+"/{id}";
  const id={name:"id",in:"path",required:true,schema:{type:"integer",minimum:1}};
  const throttled={description:"Límite de solicitudes alcanzado",headers:{"Retry-After":{description:"Segundos antes de reintentar",schema:{type:"integer",minimum:1}}}};
  for(const method of ast.operations){
    const path=["PUT","DELETE"].includes(method)?routeId:ast.route;
    const op={summary:{GET:"Listar registros",POST:"Crear registro",PUT:"Actualizar registro",DELETE:"Eliminar registro"}[method],responses:{[method==="POST"?201:method==="DELETE"?204:200]:{description:"Operación realizada"},400:{description:"Datos inválidos"},404:{description:"No encontrado"}}};
    op.responses[401]={description:"Credencial requerida"};
    op.responses[429]=throttled;
    if(method==="GET") op.parameters=[
      {name:"limit",in:"query",description:"Tamaño de página",schema:{type:"integer",minimum:1,maximum:pageLimit}},
      {name:"after",in:"query",description:"ID del último registro de la página anterior",schema:{type:"integer",minimum:0,maximum:9999999999}},
    ];
    if(path===routeId) op.parameters=[id];
    if(method==="DELETE") op.parameters.push({name:"confirm",in:"query",required:true,schema:{type:"boolean",enum:[true]}});
    if(method==="POST"||method==="PUT") op.requestBody={required:true,content:{"application/json":{schema:shape}}};
    (paths[path]??={})[method.toLowerCase()]=op;
  }
  if(ast.operations.includes("GET")) (paths[routeId]??={}).get={summary:"Consultar por ID",parameters:[id],responses:{200:{description:"Registro encontrado"},401:{description:"Credencial requerida"},404:{description:"No encontrado"},429:throttled}};
  return {openapi:"3.0.3",info:{title:"API de "+ast.name,version:"1.0.0"},servers:[{url:"/backend"}],security:[{ApiKey:[]}],paths,components:{securitySchemes:{ApiKey:{type:"apiKey",in:"header",name:"X-Api-Key"}}}};
}
