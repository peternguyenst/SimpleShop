# Multi-stage build for catalog-service. Build context = repo ROOT.
# catalog consumes Threadly.Shared.* from the local NuGet feed (./nuget-local), so we copy the feed
# + nuget.config before restore. (catalog has no cross-service project references.)
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY nuget.config ./
COPY nuget-local/ ./nuget-local/
COPY apps/catalog-service/ ./apps/catalog-service/

RUN dotnet restore apps/catalog-service/src/Catalog.Api/Catalog.Api.csproj
RUN dotnet publish apps/catalog-service/src/Catalog.Api/Catalog.Api.csproj \
    -c Release -o /app/publish --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENTRYPOINT ["dotnet", "Catalog.Api.dll"]
