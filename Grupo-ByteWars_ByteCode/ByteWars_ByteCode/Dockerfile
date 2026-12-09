# Mismas herramientas con las que se probó el proyecto (Ubuntu 24.04):
# Node (servidor), gcc (ejecutar expresiones), mingw-w64 (.exe de Windows) y Emscripten (navegador).
FROM ubuntu:24.04

ENV DEBIAN_FRONTEND=noninteractive
RUN apt-get update \
 && apt-get install -y --no-install-recommends nodejs gcc libc6-dev mingw-w64 emscripten ca-certificates \
 && rm -rf /var/lib/apt/lists/*

WORKDIR /app
COPY package.json ./
COPY server ./server
COPY public ./public
COPY bytewars ./bytewars
COPY scripts ./scripts

# Compila el compilador, la VM y el juego a WebAssembly y a binarios nativos.
RUN bash scripts/build-bytewars.sh

RUN mkdir -p builds && chown -R ubuntu:ubuntu /app

# No se ejecuta como root: los compiladores solo corren con el usuario "ubuntu"
USER ubuntu
ENV NODE_ENV=production PORT=3000
EXPOSE 3000

HEALTHCHECK --interval=30s --timeout=5s --start-period=10s \
  CMD node -e "require('http').get('http://127.0.0.1:'+process.env.PORT+'/',r=>process.exit(r.statusCode===200?0:1)).on('error',()=>process.exit(1))"

CMD ["node", "server/index.js"]
