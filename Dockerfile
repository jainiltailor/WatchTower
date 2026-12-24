# Build stage: has the full .NET SDK, which is only needed to compile.
FROM mcr.microsoft.com/dotnet/sdk:10.0.405-noble AS build
WORKDIR /source

# Restore first, so packages are only downloaded again when a project file changes.
COPY global.json Directory.Build.props ./
COPY src/WatchTower/WatchTower.csproj src/WatchTower/
RUN dotnet restore src/WatchTower/WatchTower.csproj

COPY src/WatchTower/ src/WatchTower/
RUN dotnet publish src/WatchTower/WatchTower.csproj -c Release -o /app --no-restore

# Final stage (JK's part): only the ASP.NET runtime. "Chiseled" means Ubuntu with everything the app
# does not need removed: no shell, no package manager, no root login. Smaller image, fewer CVEs, and
# an attacker who gets in has no tools to use.
FROM mcr.microsoft.com/dotnet/aspnet:10.0.16-noble-chiseled
WORKDIR /app
COPY --from=build /app .

# The image has a built-in non-root user; $APP_UID is its numeric id, so Kubernetes can check runAsNonRoot.
USER $APP_UID

# .NET images listen on 8080 by default (ASPNETCORE_HTTP_PORTS), a port that needs no root.
EXPOSE 8080

# JSON array form, because there is no shell to run a plain command line.
ENTRYPOINT ["dotnet", "watchtower.dll"]
