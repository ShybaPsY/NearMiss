# syntax=docker/dockerfile:1

# Build: restore first (cached while project files are unchanged), then publish.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY global.json Directory.Build.props Directory.Packages.props .editorconfig ./
COPY src/NearMiss.Domain/NearMiss.Domain.csproj src/NearMiss.Domain/
COPY src/NearMiss.Application/NearMiss.Application.csproj src/NearMiss.Application/
COPY src/NearMiss.Infrastructure/NearMiss.Infrastructure.csproj src/NearMiss.Infrastructure/
COPY src/NearMiss.Web/NearMiss.Web.csproj src/NearMiss.Web/
RUN dotnet restore src/NearMiss.Web/NearMiss.Web.csproj
COPY src/ src/
RUN dotnet publish src/NearMiss.Web/NearMiss.Web.csproj --configuration Release --no-restore --output /app

# Run: the ASP.NET Core runtime only (it includes tzdata for the site time zone), as a non-root user.
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "NearMiss.Web.dll"]
