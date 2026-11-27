# syntax=docker/dockerfile:1

# ---------- Build stage ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore first, as a separate layer, so package restore is cached independently of source edits.
COPY global.json ./
COPY Directory.Build.props ./
COPY NasijGradProject.slnx ./
COPY src/Core/NasijGradProject.Domain/NasijGradProject.Domain.csproj src/Core/NasijGradProject.Domain/
COPY src/Core/NasijGradProject.Application/NasijGradProject.Application.csproj src/Core/NasijGradProject.Application/
COPY src/Infrastructure/NasijGradProject.Infrastructure/NasijGradProject.Infrastructure.csproj src/Infrastructure/NasijGradProject.Infrastructure/
COPY src/Presentation/NasijGradProject.API/NasijGradProject.API.csproj src/Presentation/NasijGradProject.API/

RUN dotnet restore src/Presentation/NasijGradProject.API/NasijGradProject.API.csproj

COPY . .

RUN dotnet publish src/Presentation/NasijGradProject.API/NasijGradProject.API.csproj \
    -c Release \
    -o /app/publish \
    --no-restore \
    /p:UseAppHost=false

# ---------- Runtime stage ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# curl is needed by the container HEALTHCHECK below; the base image does not ship it.
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

# Logs are mounted as a volume in compose/CI, so the runtime user needs write access to it.
RUN mkdir -p /app/logs && chown -R app:app /app

ENV ASPNETCORE_ENVIRONMENT=Production \
    ASPNETCORE_URLS=http://+:8080 \
    DOTNET_RUNNING_IN_CONTAINER=true \
    DOTNET_gcServer=1 \
    DOTNET_TieredPGO=1

EXPOSE 8080

COPY --from=build --chown=app:app /app/publish .

USER app

HEALTHCHECK --interval=30s --timeout=5s --start-period=45s --retries=3 \
    CMD curl -fsS http://localhost:8080/healthz || exit 1

ENTRYPOINT ["dotnet", "NasijGradProject.API.dll"]
