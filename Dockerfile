
# ETAPA 1: COMPILAR
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

# Copiar el proyecto y restaurar dependencias
COPY CatalogoGalacticoApi.csproj ./
RUN dotnet restore

# Copiar el resto del código
COPY . ./

# Publicar la API
RUN dotnet publish CatalogoGalacticoApi.csproj \
    -c Release \
    -o /app/publish \
    --no-restore \
    /p:UseAppHost=false


# ETAPA 2: EJECUTAR
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final

WORKDIR /app

COPY --from=build /app/publish ./

# Crear carpeta de logs y dar permisos al usuario no administrador
RUN mkdir -p /app/logs && chown $APP_UID /app/logs

ENV ASPNETCORE_HTTP_PORTS=8080

EXPOSE 8080

# Comprobar que la API responde en /health
HEALTHCHECK --interval=15s --timeout=5s --start-period=30s --retries=3 \
    CMD bash -c 'exec 3<>/dev/tcp/127.0.0.1/8080 && printf "GET /health HTTP/1.0\r\nHost: localhost\r\n\r\n" >&3 && grep -q Healthy <&3'

# Ejecutar como usuario no administrador
USER $APP_UID

ENTRYPOINT ["dotnet", "CatalogoGalacticoApi.dll"]
