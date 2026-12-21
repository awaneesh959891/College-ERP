FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY global.json Directory.Build.props Directory.Packages.props ./
COPY src/CollegeERP.Domain/CollegeERP.Domain.csproj src/CollegeERP.Domain/
COPY src/CollegeERP.Application/CollegeERP.Application.csproj src/CollegeERP.Application/
COPY src/CollegeERP.Infrastructure/CollegeERP.Infrastructure.csproj src/CollegeERP.Infrastructure/
COPY src/CollegeERP.ServiceDefaults/CollegeERP.ServiceDefaults.csproj src/CollegeERP.ServiceDefaults/
COPY src/CollegeERP.Api/CollegeERP.Api.csproj src/CollegeERP.Api/

RUN dotnet restore src/CollegeERP.Api/CollegeERP.Api.csproj

COPY src/ src/
RUN dotnet publish src/CollegeERP.Api/CollegeERP.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

RUN groupadd --system appgroup && useradd --system --gid appgroup appuser
COPY --from=build /app/publish .
RUN chown -R appuser:appgroup /app

USER appuser
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

HEALTHCHECK --interval=30s --timeout=5s --start-period=15s --retries=3 \
  CMD curl -fsS http://localhost:8080/alive || exit 1

ENTRYPOINT ["dotnet", "CollegeERP.Api.dll"]
