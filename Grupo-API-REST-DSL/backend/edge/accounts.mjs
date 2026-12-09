import { accessEmail } from "./access-email.mjs";

const encoder = new TextEncoder();
export const sessionCookie = "__Host-forja_session";
const tokenPattern = /^[a-f0-9]{64}$/;
const sessionIdPattern = /^[a-f0-9]{32}$/;
const sessionLifetime = 86400;
const idleTimeout = 1800;
const mailCooldown = 60;
const security = {"Cache-Control":"private, no-store","X-Content-Type-Options":"nosniff"};

export class AuthError extends Error {
  constructor(status, message, retryAfter) { super(message); this.status=status; this.retryAfter=retryAfter; }
}
const now = () => Math.floor(Date.now()/1000);
const hex = bytes => Array.from(new Uint8Array(bytes), x=>x.toString(16).padStart(2,"0")).join("");
const randomToken = () => hex(crypto.getRandomValues(new Uint8Array(32)));
const digest = async value => hex(await crypto.subtle.digest("SHA-256",encoder.encode(value)));
const stmt = (db,sql,...args) => db.prepare(sql).bind(...args);
function response(body,status=200,headers={}) {return Response.json(body,{status,headers:{...security,...headers}});}
function cookie(value,seconds) {return sessionCookie+"="+value+"; Secure; HttpOnly; SameSite=Strict; Path=/; Max-Age="+seconds;}
function suppliedSession(req) {
  const entries=(req.headers.get("Cookie")??"").split(";").map(x=>x.trim()).filter(x=>x.startsWith(sessionCookie+"="));
  return entries.length===1?entries[0].slice(sessionCookie.length+1):"";
}
export function accountsReady(env) {
  const mailReady = env.MAIL_PROVIDER === "brevo"
    ? env.BREVO_SMTP_LOGIN && env.BREVO_SMTP_PASSWORD
    : (!env.MAIL_PROVIDER || env.MAIL_PROVIDER === "resend") && env.RESEND_API_KEY;
  return env.ACCOUNT_MODE==="enabled" && !!(env.TURNSTILE_SITE_KEY && env.TURNSTILE_SECRET && env.AUTH_HOST && mailReady && env.MAIL_FROM && env.AUTH_SECRET?.length>=32);
}
export async function principal(req,env,requireSession=false) {
  const api=req.headers.get("X-Api-Key");
  const kind=!requireSession&&api!==null?"api":"session";
  const token=kind==="session"?suppliedSession(req):(/^forja_[a-f0-9]{64}$/.test(api)?api.slice(6):"");
  if(!tokenPattern.test(token))return null;
  const hash=await digest(token);
  const timestamp=now();
  const found=await stmt(env.DB,"SELECT a.id,a.email,c.session_id AS sessionId,c.last_seen_at AS lastSeenAt FROM credentials c JOIN accounts a ON a.id=c.account_id WHERE c.token_hash=? AND c.kind=? AND c.expires_at>? AND (c.kind='api' OR c.last_seen_at>?)",hash,kind,timestamp,timestamp-idleTimeout).first();
  if(!found)return null;
  if(kind==="session"&&found.lastSeenAt<timestamp-60){
    const updated=await stmt(env.DB,"UPDATE credentials SET last_seen_at=max(last_seen_at,?) WHERE token_hash=? AND expires_at>? AND last_seen_at>? RETURNING last_seen_at AS lastSeenAt",timestamp,hash,timestamp,timestamp-idleTimeout).first();
    if(!updated)return null;
    found.lastSeenAt=updated.lastSeenAt;
  }
  return {...found,kind,hash};
}
async function keyedCode(env,challenge,code) {
  const key=await crypto.subtle.importKey("raw",encoder.encode(env.AUTH_SECRET),{name:"HMAC",hash:"SHA-256"},false,["sign"]);
  return hex(await crypto.subtle.sign("HMAC",key,encoder.encode(challenge+":"+code)));
}
export async function windowLimit(db,scope,seconds,max) {
  const timestamp=now();
  const retryAfter=seconds-timestamp%seconds;
  const expires=timestamp+retryAfter;
  const key="window:"+seconds+":"+scope;
  const row=await stmt(db,"INSERT INTO account_limits(bucket,hits,expires_at) VALUES (?,1,?) ON CONFLICT(bucket) DO UPDATE SET hits=CASE WHEN account_limits.expires_at<excluded.expires_at THEN 1 ELSE account_limits.hits+1 END,expires_at=excluded.expires_at WHERE account_limits.expires_at<excluded.expires_at OR (account_limits.expires_at=excluded.expires_at AND account_limits.hits<?) RETURNING hits",key,expires,max).first();
  if(!row)throw new AuthError(429,"Límite de solicitudes alcanzado. Intenta más tarde.",retryAfter);
}
export function limitAccount(env,account,kind,max,seconds=60) {
  return windowLimit(env.DB,"account:"+account.id+":"+kind,seconds,max);
}
async function reserveMailCooldown(db,recipient) {
  const bucket="mail:cooldown:"+recipient;
  const timestamp=now();
  const reserved=await stmt(db,"INSERT INTO account_limits(bucket,hits,expires_at) VALUES (?,1,?) ON CONFLICT(bucket) DO UPDATE SET expires_at=excluded.expires_at WHERE account_limits.expires_at<=? RETURNING expires_at",bucket,timestamp+mailCooldown,timestamp).first();
  if(reserved)return;
  const existing=await stmt(db,"SELECT expires_at FROM account_limits WHERE bucket=?",bucket).first();
  throw new AuthError(429,"Espera antes de pedir otro código.",Math.max(1,(existing?.expires_at??timestamp)-now()));
}
async function captcha(env,token,ip) {
  const data=new FormData();
  data.set("secret",env.TURNSTILE_SECRET);
  data.set("response",token);
  if(ip)data.set("remoteip",ip);
  const res=await fetch("https://challenges.cloudflare.com/turnstile/v0/siteverify",{method:"POST",body:data,signal:AbortSignal.timeout(7000)});
  if(!res.ok)throw new AuthError(503,"La verificación CAPTCHA no está disponible.");
  const result=await res.json();
  if(!result.success||result.hostname!==env.AUTH_HOST||result.action!=="forja_email")throw new AuthError(400,"No se pudo verificar el CAPTCHA. Intenta otra vez.");
}
function emailAddress(value){
  if(typeof value!=="string")throw new AuthError(400,"Introduce un correo válido.");
  const email=value.trim().toLowerCase();
  if(email.length>254||!/^[a-z0-9!#$%&'*+\/=?^_`{|}~-]+(?:\.[a-z0-9!#$%&'*+\/=?^_`{|}~-]+)*@[a-z0-9](?:[a-z0-9-]{0,61}[a-z0-9])?(?:\.[a-z0-9](?:[a-z0-9-]{0,61}[a-z0-9])?)+$/.test(email))throw new AuthError(400,"Introduce un correo válido.");
  return email;
}
function verificationCode(){
  let n;
  do {n=crypto.getRandomValues(new Uint32Array(1))[0];}while(n>=4200000000);
  return (n%100000000).toString().padStart(8,"0");
}
async function sendCode(env,email,code,challenge){
  const message=accessEmail(code);
  if(env.MAIL_PROVIDER==="brevo"){
    try {
      const {sendBrevo}=await import("./mail-smtp.mjs");
      await sendBrevo(env,email,message);
      return;
    } catch {
      throw new AuthError(503,"El servicio de correo no pudo procesar el envío.");
    }
  }
  const res=await fetch("https://api.resend.com/emails",{
    method:"POST",
    headers:{Authorization:"Bearer "+env.RESEND_API_KEY,"Content-Type":"application/json","Idempotency-Key":"forja-code-"+challenge},
    body:JSON.stringify({from:env.MAIL_FROM,to:[email],...message}),
    signal:AbortSignal.timeout(8000),
  });
  if(!res.ok)throw new AuthError(503,"El servicio de correo no pudo procesar el envío.");
}
export async function accountRequest(req,env,path,readBody) {
  const db=env.DB,method=req.method==="HEAD"?"GET":req.method;
  if(path==="/auth/config"&&method==="GET")return response({enabled:accountsReady(env),siteKey:env.TURNSTILE_SITE_KEY??null});
  if(!accountsReady(env))throw new AuthError(503,"El acceso no está disponible en este momento.");
  if(path==="/auth/request"&&method==="POST"){
    const input=await readBody(req),email=emailAddress(input.email);
    const token=input.captcha;
    if(typeof token!=="string"||!token||token.length>2048)throw new AuthError(400,"Completa la verificación CAPTCHA.");
    const ip=req.headers.get("X-Forja-Client-IP");
    if(ip){
      const scope="request-ip:"+await keyedCode(env,"client",ip);
      await windowLimit(db,scope,60,8);
      await windowLimit(db,scope,86400,45);
    }
    await windowLimit(db,"captcha",60,40);
    await captcha(env,token,ip);
    const use=await stmt(db,"INSERT INTO account_limits(bucket,hits,expires_at) VALUES (?,1,?) ON CONFLICT(bucket) DO NOTHING RETURNING hits","captcha-token:"+await digest(token),now()+300).first();
    if(!use)throw new AuthError(400,"No se pudo verificar el CAPTCHA. Intenta otra vez.");
    const recipient=await keyedCode(env,"mail",email);
    await reserveMailCooldown(db,recipient);
    await windowLimit(db,"mail:"+recipient,900,3);
    await windowLimit(db,"mail:"+recipient,86400,6);
    await windowLimit(db,"mail:total",86400,80);
    const expires=now()+600,challenge=randomToken(),code=verificationCode();
    await db.batch([
      stmt(db,"DELETE FROM mail_challenges WHERE expires_at<=?",now()),
      stmt(db,"DELETE FROM account_limits WHERE expires_at<=?",now()),
      stmt(db,"INSERT INTO mail_challenges(id,email,code_hash,expires_at) VALUES (?,?,?,?)",challenge,email,await keyedCode(env,challenge,code),expires),
    ]);
    try {await sendCode(env,email,code,challenge);}
    catch (err) {await stmt(db,"DELETE FROM mail_challenges WHERE id=?",challenge).run();throw err;}
    return response({challenge,expiresIn:600,resendAfter:mailCooldown},202);
  }
  if(path==="/auth/confirm"&&method==="POST"){
    const input=await readBody(req);
    if(typeof input.challenge!=="string"||!tokenPattern.test(input.challenge)||typeof input.code!=="string"||!/^\d{8}$/.test(input.code))throw new AuthError(400,"El código no es válido.");
    const ip=req.headers.get("X-Forja-Client-IP");
    if(ip){
      const scope="confirm-ip:"+await keyedCode(env,"client",ip);
      await windowLimit(db,scope,60,20);
      await windowLimit(db,scope,86400,150);
    }
    await windowLimit(db,"confirm",60,100);
    const expected=await keyedCode(env,input.challenge,input.code);
    const challenge=await stmt(db,"DELETE FROM mail_challenges WHERE id=? AND attempts<5 AND expires_at>? AND code_hash=? RETURNING email",input.challenge,now(),expected).first();
    if(!challenge){
      await stmt(db,"UPDATE mail_challenges SET attempts=attempts+1 WHERE id=? AND attempts<5 AND expires_at>?",input.challenge,now()).run();
      throw new AuthError(400,"El código no es válido o ya venció. Si no puedes entrar, pide uno nuevo.");
    }
    const account=await stmt(db,"INSERT INTO accounts(email,verified_at) VALUES (?,?) ON CONFLICT(email) DO UPDATE SET verified_at=excluded.verified_at RETURNING id,email",challenge.email,now()).first();
    const session=randomToken(), timestamp=now();
    await db.batch([
      stmt(db,"DELETE FROM credentials WHERE account_id=? AND (expires_at<=? OR (kind='session' AND last_seen_at<=?))",account.id,timestamp,timestamp-idleTimeout),
      stmt(db,"INSERT INTO credentials(token_hash,account_id,kind,expires_at,session_id,last_seen_at) VALUES (?,?,'session',?,?,?)",await digest(session),account.id,timestamp+sessionLifetime,hex(crypto.getRandomValues(new Uint8Array(16))),timestamp),
      stmt(db,"DELETE FROM credentials WHERE account_id=? AND kind='session' AND token_hash IN (SELECT token_hash FROM credentials WHERE account_id=? AND kind='session' ORDER BY rowid DESC LIMIT -1 OFFSET 8)",account.id,account.id),
    ]);
    return response({email:account.email},200,{"Set-Cookie":cookie(session,sessionLifetime)});
  }
  const account=await principal(req,env,true);
  if(!account)throw new AuthError(401,"Inicia sesión para continuar.");
  if(method==="GET")await limitAccount(env,account,"security-read",45);
  if(path==="/auth/session"&&method==="GET")return response({email:account.email});
  if(path==="/auth/sessions"&&method==="GET"){
    const timestamp=now();
    const rows=await stmt(db,"SELECT session_id AS id, expires_at-? AS createdAt, last_seen_at AS lastSeenAt FROM credentials WHERE account_id=? AND kind='session' AND expires_at>? AND last_seen_at>? ORDER BY last_seen_at DESC LIMIT 8",sessionLifetime,account.id,timestamp,timestamp-idleTimeout).all();
    return response(rows.results.map(row=>({...row,current:row.id===account.sessionId})));
  }
  if(path==="/auth/sessions/others"&&method==="DELETE"){
    await limitAccount(env,account,"session-revoke",12);
    await stmt(db,"DELETE FROM credentials WHERE account_id=? AND kind='session' AND token_hash<>?",account.id,account.hash).run();
    return response({ok:true});
  }
  if(method==="DELETE"&&path.startsWith("/auth/sessions/")){
    const id=path.slice("/auth/sessions/".length);
    if(!sessionIdPattern.test(id))throw new AuthError(404,"Sesión no encontrada.");
    if(id===account.sessionId)throw new AuthError(400,"Usa Cerrar sesión para terminar la sesión actual.");
    await limitAccount(env,account,"session-revoke",12);
    const revoked=await stmt(db,"DELETE FROM credentials WHERE account_id=? AND kind='session' AND session_id=? RETURNING session_id",account.id,id).first();
    if(!revoked)throw new AuthError(404,"Sesión no encontrada.");
    return response({ok:true});
  }
  if(path==="/auth/api-key"&&method==="GET"){
    const key=await stmt(db,"SELECT expires_at AS expiresAt FROM credentials WHERE account_id=? AND kind='api' AND expires_at>?",account.id,now()).first();
    return response({expiresAt:key?.expiresAt??null});
  }
  if(path==="/auth/logout"&&method==="POST"){
    await stmt(db,"DELETE FROM credentials WHERE token_hash=?",account.hash).run();
    return response({ok:true},200,{"Set-Cookie":cookie("",0)});
  }
  if(path==="/auth/api-key"&&method==="POST"){
    await limitAccount(env,account,"key",3);
    await limitAccount(env,account,"key",10,86400);
    const key=randomToken(),expiresAt=now()+30*86400;
    await stmt(db,"INSERT INTO credentials(token_hash,account_id,kind,expires_at) VALUES (?,?,'api',?) ON CONFLICT(account_id) WHERE kind='api' DO UPDATE SET token_hash=excluded.token_hash,expires_at=excluded.expires_at",await digest(key),account.id,expiresAt).run();
    return response({key:"forja_"+key,expiresAt});
  }
  if(path==="/auth/api-key"&&method==="DELETE"){
    await stmt(db,"DELETE FROM credentials WHERE account_id=? AND kind='api'",account.id).run();
    return response({ok:true});
  }
  throw new AuthError(404,"Ruta de cuenta no encontrada.");
}
