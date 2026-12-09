# Despliegue de BYTE WARS (Tema 6)

## URL pública

- **Juego/portal nuevo:** https://bytewars.zachrissondev.com
- **Documentación:** https://bytewars.zachrissondev.com/documentacion.html
- **Portal anterior (Temas 11 y 4):** https://compiladores.zachrissondev.com — **no se modifica**.

## Servidor

- Host: `devserver` (`192.168.3.5`), SSH en el puerto `2222`.
- Directorio del nuevo servicio: `/opt/containers/bytewars-tema6`.
- Contenedor: `bytewars-tema6`, red `traefik_net`, sin puertos publicados.
- Proxy: Traefik v3.1 con Let's Encrypt.
- Imagen de runtime: `node:22-alpine` + WASM ya compilado (≈170 MB).
- El servidor arranca con `BYTEWARS_ONLY=1`: solo sirve archivos estáticos; las APIs antiguas de la calculadora quedan desactivadas.

## Estructura en el servidor

```
/opt/containers/bytewars-tema6/
├── docker-compose.yml
└── app/
    ├── Dockerfile
    ├── package.json
    ├── server/
    └── public/          # incluye wasm/ y downloads/ ya compilados
```

## Actualizar el despliegue

En local:

```bash
npm run build:bytewars
rm -rf /tmp/bytewars-deploy && mkdir -p /tmp/bytewars-deploy/app
cp package.json /tmp/bytewars-deploy/app/
cp -a server /tmp/bytewars-deploy/app/
cp -a public /tmp/bytewars-deploy/app/
cp deploy/Dockerfile.runtime /tmp/bytewars-deploy/app/Dockerfile
cp deploy/docker-compose.bytewars.yml /tmp/bytewars-deploy/docker-compose.yml
rm -f /tmp/bytewars-deploy/app/public/tema4.html /tmp/bytewars-deploy/app/public/tema11.html
```

Subir y reconstruir:

```bash
rsync -az --delete -e "ssh -p 2222" /tmp/bytewars-deploy/ root@192.168.3.5:/opt/containers/bytewars-tema6/
ssh -p 2222 root@192.168.3.5 'cd /opt/containers/bytewars-tema6 && docker compose up -d --build'
```

## Comprobar

```bash
curl -I https://bytewars.zachrissondev.com/          # 301/200 y TLS válido
curl -s https://bytewars.zachrissondev.com/ | grep Tema
curl -s https://compiladores.zachrissondev.com/ | grep "Portal de Mini-Compiladores"
```

El contenedor antiguo `compiladores` y su compose en `/opt/containers/compiladores/` no se tocan.
