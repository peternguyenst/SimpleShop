# Multi-stage build for inventory-service Worker. Build context = repo root (so shared SDK projects resolve).
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy only the project files first for restore-layer caching.
COPY apps/inventory-service/src/Inventory.Domain/Inventory.Domain.csproj                            apps/inventory-service/src/Inventory.Domain/
COPY apps/inventory-service/src/Inventory.Application.Contracts/Inventory.Application.Contracts.csproj apps/inventory-service/src/Inventory.Application.Contracts/
COPY apps/inventory-service/src/Inventory.Application/Inventory.Application.csproj                    apps/inventory-service/src/Inventory.Application/
COPY apps/inventory-service/src/Inventory.Infrastructure/Inventory.Infrastructure.csproj            apps/inventory-service/src/Inventory.Infrastructure/
COPY apps/inventory-service/src/Inventory.Worker/Inventory.Worker.csproj                            apps/inventory-service/src/Inventory.Worker/
COPY nuget.config nuget.config
COPY nuget-local/ nuget-local/
RUN dotnet restore apps/inventory-service/src/Inventory.Worker/Inventory.Worker.csproj

# Copy the rest and publish.
COPY apps/inventory-service/ apps/inventory-service/
RUN dotnet publish apps/inventory-service/src/Inventory.Worker/Inventory.Worker.csproj -c Release -o /app/publish /p:UseAppHost=false

# aspnet (not runtime) base: the worker references Microsoft.AspNetCore.App transitively via Shared.Telemetry.
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Inventory.Worker.dll"]
