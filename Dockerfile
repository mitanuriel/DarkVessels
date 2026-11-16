# syntax=docker/dockerfile:1.7

ARG DOTNET_SDK_IMAGE=mcr.microsoft.com/dotnet/sdk:10.0.402-noble
ARG DOTNET_ASPNET_IMAGE=mcr.microsoft.com/dotnet/aspnet:10.0.13-noble-chiseled-extra
ARG DOTNET_RUNTIME_IMAGE=mcr.microsoft.com/dotnet/runtime:10.0.13-noble-chiseled-extra

FROM ${DOTNET_SDK_IMAGE} AS restore
WORKDIR /source

COPY global.json ./
COPY src/DarkVessels.Domain/DarkVessels.Domain.csproj src/DarkVessels.Domain/
COPY src/DarkVessels.Infrastructure/DarkVessels.Infrastructure.csproj src/DarkVessels.Infrastructure/
COPY src/DarkVessels.Web/DarkVessels.Web.csproj src/DarkVessels.Web/
COPY src/DarkVessels.Worker/DarkVessels.Worker.csproj src/DarkVessels.Worker/
COPY src/DarkVessels.Migrator/DarkVessels.Migrator.csproj src/DarkVessels.Migrator/

RUN dotnet restore src/DarkVessels.Web/DarkVessels.Web.csproj
RUN dotnet restore src/DarkVessels.Worker/DarkVessels.Worker.csproj
RUN dotnet restore src/DarkVessels.Migrator/DarkVessels.Migrator.csproj

FROM restore AS source
COPY src/ src/
COPY fixtures/ fixtures/

FROM source AS web-publish
RUN dotnet publish src/DarkVessels.Web/DarkVessels.Web.csproj \
    --configuration Release \
    --no-restore \
    --output /publish/web \
    /p:UseAppHost=false
RUN mkdir -p /publish/web-data-protection-keys

FROM source AS worker-publish
RUN dotnet publish src/DarkVessels.Worker/DarkVessels.Worker.csproj \
    --configuration Release \
    --no-restore \
    --output /publish/worker \
    /p:UseAppHost=false

FROM source AS migrator-publish
RUN dotnet publish src/DarkVessels.Migrator/DarkVessels.Migrator.csproj \
    --configuration Release \
    --no-restore \
    --output /publish/migrator \
    /p:UseAppHost=false

FROM ${DOTNET_ASPNET_IMAGE} AS web
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080 \
    DOTNET_EnableDiagnostics=0 \
    DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=false
COPY --from=web-publish --chown=$APP_UID:$APP_UID /publish/web/ ./
COPY --from=web-publish --chown=$APP_UID:$APP_UID /publish/web-data-protection-keys/ /home/app/.aspnet/DataProtection-Keys/
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "DarkVessels.Web.dll"]

FROM ${DOTNET_RUNTIME_IMAGE} AS worker
WORKDIR /app
ENV DOTNET_EnableDiagnostics=0 \
    DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=false
COPY --from=worker-publish --chown=$APP_UID:$APP_UID /publish/worker/ ./
USER $APP_UID
ENTRYPOINT ["dotnet", "DarkVessels.Worker.dll"]

FROM ${DOTNET_RUNTIME_IMAGE} AS migrator
WORKDIR /app
ENV DOTNET_EnableDiagnostics=0 \
    DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=false
COPY --from=migrator-publish --chown=$APP_UID:$APP_UID /publish/migrator/ ./
USER $APP_UID
ENTRYPOINT ["dotnet", "DarkVessels.Migrator.dll"]
