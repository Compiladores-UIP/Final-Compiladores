# Imagen de la aplicación web CompiladorEsquemasBD (para Render, Railway, Fly.io o cualquier host con Docker)
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY src/CompiladorEsquemasBD.Core/CompiladorEsquemasBD.Core.csproj src/CompiladorEsquemasBD.Core/
COPY src/CompiladorEsquemasBD.Web/CompiladorEsquemasBD.Web.csproj src/CompiladorEsquemasBD.Web/
RUN dotnet restore src/CompiladorEsquemasBD.Web/CompiladorEsquemasBD.Web.csproj
COPY src/ src/
# El núcleo incrusta los ejemplos válidos como recursos
COPY ejemplos/validos/ ejemplos/validos/
RUN dotnet publish src/CompiladorEsquemasBD.Web/CompiladorEsquemasBD.Web.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app .
# La carpeta /app no admite escritura para el usuario del contenedor: la base SQLite va en /tmp
ENV ConnectionStrings__Sqlite="Data Source=/tmp/compilador_esquemas.db"
EXPOSE 8080
# Los hosts como Render indican el puerto en la variable PORT
CMD ["sh", "-c", "ASPNETCORE_URLS=http://0.0.0.0:${PORT:-8080} dotnet CompiladorEsquemasBD.Web.dll"]
