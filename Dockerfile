# syntax=docker/dockerfile:1

# ---------- Build ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore first so Docker can cache the package layer.
COPY InventoryTrackerApi.csproj ./
RUN dotnet restore InventoryTrackerApi.csproj

COPY . ./
RUN dotnet publish InventoryTrackerApi.csproj \
    --configuration Release \
    --output /app/publish \
    --no-restore \
    /p:UseAppHost=false

# ---------- Runtime ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080 \
    Database__MigrateOnStartup=true \
    ConnectionStrings__InventoryTrackerApi="Data Source=/data/inventorytracker.db"

EXPOSE 8080

# SQLite lives on a volume so data survives container replacement.
RUN mkdir -p /data && chown -R $APP_UID /data
USER $APP_UID

COPY --from=build /app/publish ./

ENTRYPOINT ["dotnet", "InventoryTrackerApi.dll"]
