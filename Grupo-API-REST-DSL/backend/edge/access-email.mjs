export function accessEmail(code) {
  if (!/^\d{8}$/.test(code)) throw new TypeError("Invalid verification code");
  return {
    subject: "Tu código de acceso a Forja",
    text: `FORJA\n\nTu código de acceso es ${code}.\nVence en 10 minutos y es de un solo uso.\n\nSi no solicitaste este código, puedes ignorar el correo.\n\nhttps://forja-eight-mu.vercel.app/cuenta`,
    html: `<!doctype html><html lang="es"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Tu código de acceso a Forja</title></head>
<body style="margin:0;background:#f7f8fa;color:#25292e;font-family:Arial,sans-serif">
<div style="display:none;max-height:0;overflow:hidden;opacity:0">Usa el código para abrir tu espacio de trabajo en Forja.</div>
<table role="presentation" width="100%" cellspacing="0" cellpadding="0" style="background:#f7f8fa"><tr><td align="center" style="padding:26px 12px">
<table role="presentation" width="100%" cellspacing="0" cellpadding="0" style="max-width:540px;background:#fff;border:1px solid #e7e9ed;border-radius:12px">
<tr><td style="padding:24px 28px;background:#20252c;color:#fff;border-bottom:3px solid #e7734f;border-radius:11px 11px 0 0;font-size:23px;font-weight:bold"><span style="font-family:monospace;color:#ffab8b;margin-right:8px">{ }</span> forja</td></tr>
<tr><td style="padding:32px 28px">
<p style="margin:0 0 9px;color:#a84a30;font:700 11px Arial,sans-serif;letter-spacing:2px;text-transform:uppercase">Acceso al estudio</p>
<h1 style="margin:0 0 14px;font-size:29px;line-height:1.15">Tu código de acceso</h1>
<p style="margin:0 0 23px;color:#495360;font-size:15px;line-height:1.6">Introduce este código en la pantalla Cuenta para confirmar tu correo.</p>
<table role="presentation" width="100%" cellspacing="0" cellpadding="0"><tr><td align="center" style="padding:17px 6px;border:1px solid #f0c9b9;border-radius:7px;background:#fbede7;color:#25292e;font:700 26px monospace;letter-spacing:.14em">${code}</td></tr></table>
<p style="margin:14px 0 23px;color:#495360;font-size:14px;line-height:1.6">Vence en <strong>10 minutos</strong> y solo se puede usar una vez. Mantén el código en privado.</p>
<a href="https://forja-eight-mu.vercel.app/cuenta" style="color:#a84a30;font-size:14px;font-weight:bold;text-decoration:underline">Abrir Forja</a>
</td></tr>
<tr><td style="padding:17px 28px;border-top:1px solid #e7e9ed;color:#545e6b;font-size:13px;line-height:1.55">Si no solicitaste este código, puedes ignorar este correo.</td></tr>
</table></td></tr></table></body></html>`,
  };
}
