# syntax=docker/dockerfile:1

# ---- build stage: restore and publish with the full SDK ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# .editorconfig is part of the build: analyzer severities (TreatWarningsAsErrors) come from it.
# Copy only project files first so `dotnet restore` is cached until dependencies change.
COPY global.json Directory.Build.props Directory.Packages.props .editorconfig ./
COPY src/ShopFlow.Domain/ShopFlow.Domain.csproj src/ShopFlow.Domain/
COPY src/ShopFlow.Contracts/ShopFlow.Contracts.csproj src/ShopFlow.Contracts/
COPY src/ShopFlow.Application/ShopFlow.Application.csproj src/ShopFlow.Application/
COPY src/ShopFlow.Infrastructure/ShopFlow.Infrastructure.csproj src/ShopFlow.Infrastructure/
COPY src/ShopFlow.Api/ShopFlow.Api.csproj src/ShopFlow.Api/
RUN dotnet restore src/ShopFlow.Api/ShopFlow.Api.csproj

COPY src/ src/
RUN dotnet publish src/ShopFlow.Api/ShopFlow.Api.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

# ---- runtime stage: small ASP.NET image, non-root user ----
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
COPY --from=build /app/publish .
USER $APP_UID
ENTRYPOINT ["dotnet", "ShopFlow.Api.dll"]
