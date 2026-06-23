# Multi-stage build for basket-service Worker. Build context = repo root (so shared SDK projects resolve).
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy only the project files first for restore-layer caching. Basket.Infrastructure references Catalog.Sdk
# (the catalog gateway), so that project is needed too even though the Worker doesn't call catalog.
COPY apps/basket-service/src/Basket.Domain/Basket.Domain.csproj                              apps/basket-service/src/Basket.Domain/
COPY apps/basket-service/src/Basket.Application.Contracts/Basket.Application.Contracts.csproj apps/basket-service/src/Basket.Application.Contracts/
COPY apps/basket-service/src/Basket.Application/Basket.Application.csproj                     apps/basket-service/src/Basket.Application/
COPY apps/basket-service/src/Basket.Infrastructure/Basket.Infrastructure.csproj              apps/basket-service/src/Basket.Infrastructure/
COPY apps/basket-service/src/Basket.Worker/Basket.Worker.csproj                              apps/basket-service/src/Basket.Worker/
COPY apps/catalog-service/src/Catalog.Sdk/Catalog.Sdk.csproj                                 apps/catalog-service/src/Catalog.Sdk/
COPY nuget.config nuget.config
COPY nuget-local/ nuget-local/
RUN dotnet restore apps/basket-service/src/Basket.Worker/Basket.Worker.csproj

# Copy the rest and publish.
COPY apps/basket-service/ apps/basket-service/
COPY apps/catalog-service/src/Catalog.Sdk/ apps/catalog-service/src/Catalog.Sdk/
RUN dotnet publish apps/basket-service/src/Basket.Worker/Basket.Worker.csproj -c Release -o /app/publish /p:UseAppHost=false

# aspnet (not runtime) base: the worker references Microsoft.AspNetCore.App transitively via Shared.Telemetry.
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Basket.Worker.dll"]
