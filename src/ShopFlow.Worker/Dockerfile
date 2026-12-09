# syntax=docker/dockerfile:1

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# .editorconfig is part of the build: analyzer severities (TreatWarningsAsErrors) come from it.
COPY global.json Directory.Build.props Directory.Packages.props .editorconfig ./
COPY src/ShopFlow.Contracts/ShopFlow.Contracts.csproj src/ShopFlow.Contracts/
COPY src/ShopFlow.Worker/ShopFlow.Worker.csproj src/ShopFlow.Worker/
RUN dotnet restore src/ShopFlow.Worker/ShopFlow.Worker.csproj

COPY src/ShopFlow.Contracts/ src/ShopFlow.Contracts/
COPY src/ShopFlow.Worker/ src/ShopFlow.Worker/
RUN dotnet publish src/ShopFlow.Worker/ShopFlow.Worker.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

# The worker is not a web app, so the smaller runtime image (no ASP.NET Core) is enough.
FROM mcr.microsoft.com/dotnet/runtime:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
USER $APP_UID
ENTRYPOINT ["dotnet", "ShopFlow.Worker.dll"]
