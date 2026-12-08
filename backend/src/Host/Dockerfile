FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY global.json Directory.Build.props ./
COPY src/Host/WhiteLabel.Host.csproj src/Host/
COPY src/SharedKernel/WhiteLabel.SharedKernel.csproj src/SharedKernel/
COPY src/Modules/Identity/WhiteLabel.Modules.Identity.csproj src/Modules/Identity/
RUN dotnet restore src/Host/WhiteLabel.Host.csproj

COPY src/ src/
RUN dotnet publish src/Host/WhiteLabel.Host.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

COPY --from=build /app .
USER $APP_UID

ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "WhiteLabel.Host.dll"]
