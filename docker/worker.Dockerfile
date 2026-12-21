FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY global.json Directory.Build.props Directory.Packages.props ./
COPY src/CollegeERP.Domain/CollegeERP.Domain.csproj src/CollegeERP.Domain/
COPY src/CollegeERP.Application/CollegeERP.Application.csproj src/CollegeERP.Application/
COPY src/CollegeERP.Infrastructure/CollegeERP.Infrastructure.csproj src/CollegeERP.Infrastructure/
COPY src/CollegeERP.ServiceDefaults/CollegeERP.ServiceDefaults.csproj src/CollegeERP.ServiceDefaults/
COPY src/CollegeERP.Worker/CollegeERP.Worker.csproj src/CollegeERP.Worker/

RUN dotnet restore src/CollegeERP.Worker/CollegeERP.Worker.csproj

COPY src/ src/
RUN dotnet publish src/CollegeERP.Worker/CollegeERP.Worker.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/runtime:10.0 AS runtime
WORKDIR /app

RUN groupadd --system appgroup && useradd --system --gid appgroup appuser
COPY --from=build /app/publish .
RUN chown -R appuser:appgroup /app

USER appuser
ENTRYPOINT ["dotnet", "CollegeERP.Worker.dll"]
