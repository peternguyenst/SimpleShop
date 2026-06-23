# Multi-stage build for catalog-service. Build context = repo root (so shared SDK projects resolve).
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy only the project files first for restore-layer caching.
COPY apps/catalog-service/src/Catalog.Domain/Catalog.Domain.csproj          apps/catalog-service/src/Catalog.Domain/
COPY apps/catalog-service/src/Catalog.Application/Catalog.Application.csproj  apps/catalog-service/src/Catalog.Application/
COPY apps/catalog-service/src/Catalog.Infrastructure/Catalog.Infrastructure.csproj apps/catalog-service/src/Catalog.Infrastructure/
COPY apps/catalog-service/src/Catalog.Api/Catalog.Api.csproj                  apps/catalog-service/src/Catalog.Api/
RUN dotnet restore apps/catalog-service/src/Catalog.Api/Catalog.Api.csproj

# Copy the rest and publish.
COPY apps/catalog-service/ apps/catalog-service/
RUN dotnet publish apps/catalog-service/src/Catalog.Api/Catalog.Api.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENTRYPOINT ["dotnet", "Catalog.Api.dll"]
