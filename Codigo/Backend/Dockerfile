# API de SkyHelp (.NET 8). Se construye desde docker-compose (carpeta Codigo).

# ---------- Compilación ----------
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Primero solo el .csproj: si no cambian los paquetes, Docker reutiliza la capa del restore.
COPY SkyHelp.csproj ./
RUN dotnet restore SkyHelp.csproj

COPY . .
RUN dotnet publish SkyHelp.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

# ---------- Ejecución ----------
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final

# curl: comprobación de salud. tzdata: hora de Colombia (la app guarda fechas con DateTime.Now).
# fontconfig + fuentes: los reportes PDF (QuestPDF) y Excel (ClosedXML) necesitan fuentes del sistema.
RUN apt-get update \
 && apt-get install -y --no-install-recommends curl tzdata fontconfig fonts-dejavu-core \
 && rm -rf /var/lib/apt/lists/*

# La imagen oficial ya escucha en el puerto 8080 (HTTP_PORTS).
ENV TZ=America/Bogota \
    ASPNETCORE_ENVIRONMENT=Production

WORKDIR /app
COPY --from=build /app/publish .

# Usuario sin privilegios que ya trae la imagen oficial.
USER $APP_UID
EXPOSE 8080

HEALTHCHECK --interval=15s --timeout=5s --start-period=60s --retries=5 \
  CMD curl -fsS http://localhost:8080/salud || exit 1

ENTRYPOINT ["dotnet", "SkyHelp.dll"]
