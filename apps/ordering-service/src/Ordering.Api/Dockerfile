# Multi-stage build for ordering-service Api. Build context = repo root (so shared SDK projects + the
# local NuGet feed resolve). Ordering references the sibling Catalog.Sdk / Basket.Sdk by path, so their
# project trees and the Threadly.Shared.* local feed must be present at restore time.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Local NuGet feed (Threadly.Shared.*) + feed config, needed for restore.
COPY nuget.config ./
COPY nuget-local/ nuget-local/

# Copy only the project files first for restore-layer caching.
COPY apps/ordering-service/src/Ordering.Domain/Ordering.Domain.csproj                         apps/ordering-service/src/Ordering.Domain/
COPY apps/ordering-service/src/Ordering.Application.Contracts/Ordering.Application.Contracts.csproj apps/ordering-service/src/Ordering.Application.Contracts/
COPY apps/ordering-service/src/Ordering.Application/Ordering.Application.csproj                 apps/ordering-service/src/Ordering.Application/
COPY apps/ordering-service/src/Ordering.Infrastructure/Ordering.Infrastructure.csproj          apps/ordering-service/src/Ordering.Infrastructure/
COPY apps/ordering-service/src/Ordering.Api/Ordering.Api.csproj                                apps/ordering-service/src/Ordering.Api/
# Sibling SDKs consumed by ordering (referenced by path).
COPY apps/catalog-service/src/Catalog.Sdk/Catalog.Sdk.csproj apps/catalog-service/src/Catalog.Sdk/
COPY apps/basket-service/src/Basket.Sdk/Basket.Sdk.csproj    apps/basket-service/src/Basket.Sdk/
RUN dotnet restore apps/ordering-service/src/Ordering.Api/Ordering.Api.csproj

# Copy the rest and publish.
COPY apps/ordering-service/ apps/ordering-service/
COPY apps/catalog-service/src/Catalog.Sdk/ apps/catalog-service/src/Catalog.Sdk/
COPY apps/basket-service/src/Basket.Sdk/   apps/basket-service/src/Basket.Sdk/
RUN dotnet publish apps/ordering-service/src/Ordering.Api/Ordering.Api.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENTRYPOINT ["dotnet", "Ordering.Api.dll"]
