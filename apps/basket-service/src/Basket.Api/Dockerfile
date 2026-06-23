# Multi-stage build for basket-service. Build context = repo root (so shared SDK projects resolve).
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy only the project files first for restore-layer caching.
COPY apps/basket-service/src/Basket.Domain/Basket.Domain.csproj                       apps/basket-service/src/Basket.Domain/
COPY apps/basket-service/src/Basket.Application.Contracts/Basket.Application.Contracts.csproj apps/basket-service/src/Basket.Application.Contracts/
COPY apps/basket-service/src/Basket.Application/Basket.Application.csproj              apps/basket-service/src/Basket.Application/
COPY apps/basket-service/src/Basket.Infrastructure/Basket.Infrastructure.csproj       apps/basket-service/src/Basket.Infrastructure/
COPY apps/basket-service/src/Basket.Api/Basket.Api.csproj                             apps/basket-service/src/Basket.Api/
# basket-service's Infrastructure references catalog-service's Sdk by path.
COPY apps/catalog-service/src/Catalog.Sdk/Catalog.Sdk.csproj                          apps/catalog-service/src/Catalog.Sdk/
COPY nuget.config nuget.config
COPY nuget-local/ nuget-local/
RUN dotnet restore apps/basket-service/src/Basket.Api/Basket.Api.csproj

# Copy the rest and publish.
COPY apps/basket-service/ apps/basket-service/
COPY apps/catalog-service/src/Catalog.Sdk/ apps/catalog-service/src/Catalog.Sdk/
RUN dotnet publish apps/basket-service/src/Basket.Api/Basket.Api.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENTRYPOINT ["dotnet", "Basket.Api.dll"]
