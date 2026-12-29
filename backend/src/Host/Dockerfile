FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY global.json Directory.Build.props ./
COPY src/Host/WhiteLabel.Host.csproj src/Host/
COPY src/SharedKernel/WhiteLabel.SharedKernel.csproj src/SharedKernel/
COPY src/Modules/Identity/WhiteLabel.Modules.Identity.csproj src/Modules/Identity/
COPY src/Modules/Menu/WhiteLabel.Modules.Menu.csproj src/Modules/Menu/
COPY src/Modules/Ordering/WhiteLabel.Modules.Ordering.csproj src/Modules/Ordering/
RUN dotnet restore src/Host/WhiteLabel.Host.csproj

COPY src/ src/
RUN dotnet publish src/Host/WhiteLabel.Host.csproj -c Release -o /app --no-restore

# Local-dev-only target: no COPY of source here on purpose — docker-compose.override.yml bind-mounts
# backend/ over /src at container start, and `dotnet watch run` restores/builds/reruns on every save.
# Means this stage can never go stale the way `build` above did (it forgot Menu's .csproj once).
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS dev
WORKDIR /src
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "watch", "run", "--project", "src/Host/WhiteLabel.Host.csproj", "--no-launch-profile"]

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

COPY --from=build /app .
USER $APP_UID

ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "WhiteLabel.Host.dll"]
