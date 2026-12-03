# Collectbl.WebApi — accounts, the IGDB catalog, the collections and the eBay price guide. Not published on any port: only the website reaches it.
# Build context: the solution folder.

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Directory.Build.props Directory.Packages.props ./
COPY Collectbl.Library/Collectbl.Library.csproj Collectbl.Library/
COPY Collectbl.WebApi/Collectbl.WebApi.csproj Collectbl.WebApi/
RUN dotnet restore Collectbl.WebApi/Collectbl.WebApi.csproj
COPY Collectbl.Library/ Collectbl.Library/
COPY Collectbl.WebApi/ Collectbl.WebApi/
# Files copied from a NAS share can keep owner-only permissions; the app runs as the non-root "app" user.
RUN dotnet publish Collectbl.WebApi/Collectbl.WebApi.csproj -c Release -o /app --no-restore \
    && chmod -R a+rX /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .

ENV ASPNETCORE_ENVIRONMENT=Production \
    ASPNETCORE_HTTP_PORTS=8080 \
    TZ=Europe/Lisbon

EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "Collectbl.WebApi.dll"]
