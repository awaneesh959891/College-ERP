# CollegeERP — Multi-College SaaS Platform

Enterprise-grade Multi-College ERP and Education Management SaaS platform built with **.NET 10 LTS**, **ASP.NET Core Web API**, **Entity Framework Core (SQL Server)**, **.NET Aspire 13**, **Angular 21**, **PrimeNG 21**, and **Tailwind CSS v4**.

## Phase 1 Architecture (Modular Monolith + Clean Architecture)

```text
src/
├── CollegeERP.Domain/           # Entities, ValueObjects, Result/Error, ITenantEntity, ModuleDescriptor, Platform entities
├── CollegeERP.Application/      # Abstractions, PagedRequest/PagedResponse, FluentValidation, System DTOs & ModuleRegistry
├── CollegeERP.Infrastructure/   # EF Core DbContext (platform schema), SQL Server migrations, Tenant & Audit interceptors
├── CollegeERP.ServiceDefaults/  # OpenTelemetry (metrics, traces, logs), service discovery, HTTP resilience, health endpoints
├── CollegeERP.Api/              # Versioned REST controllers (/api/v1), OpenAPI + Scalar, ProblemDetails, Serilog, CORS
├── CollegeERP.Worker/           # Background host polling platform.OutboxMessages
└── CollegeERP.AppHost/          # .NET Aspire 13 orchestrator (SQL Server, Redis, API, Worker, Angular)

tests/
├── CollegeERP.Domain.UnitTests/
├── CollegeERP.Application.UnitTests/
├── CollegeERP.Api.IntegrationTests/
└── CollegeERP.ArchitectureTests/

web/college-erp-web/             # Angular 21 standalone app, SCSS design tokens, PrimeNG + Tailwind, AppShell
docker/                          # Multi-stage Dockerfiles and Nginx SPA/reverse-proxy configuration
```

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download) (or newer .NET SDK with `net10.0` runtime)
- [Node.js 24 LTS](https://nodejs.org/) and npm 11+
- SQL Server / LocalDB (or Docker Desktop for `.NET Aspire` / `docker compose`)

## Running Locally

### 1. One-Command Full Stack Launcher (No Docker Required)

Uses your local SQL Server (`APL-G7XWLM4`, Windows Authentication), applies EF Core migrations, and launches `CollegeERP.Api`, `CollegeERP.Worker`, and the Angular frontend together:

```powershell
.\scripts\run-all.ps1
```

Or orchestrate everything with the .NET Aspire Dashboard (`http://localhost:15080`, still using local SQL Server `APL-G7XWLM4`):

```powershell
.\scripts\run-all.ps1 -UseAspire
```

To use containerized SQL Server & Redis inside Aspire (requires Docker Desktop):

```powershell
$env:Aspire__UseContainers = "true"
dotnet run --project src/CollegeERP.AppHost
```

### 2. Run API + Angular CLI Manually

Backend API (`http://localhost:5080`, Scalar OpenAPI at `http://localhost:5080/scalar/v1`):

```bash
dotnet restore CollegeERP.sln
dotnet ef database update --project src/CollegeERP.Infrastructure --startup-project src/CollegeERP.Api
dotnet run --project src/CollegeERP.Api
```

Background Worker:

```bash
dotnet run --project src/CollegeERP.Worker
```

Frontend (`http://localhost:4200` with `/api` proxy to `http://127.0.0.1:5080`):

```bash
cd web/college-erp-web
npm install
npm start
```

### 3. Run via Docker Compose

```bash
cp .env.example .env
# Edit .env and set a strong SQL_SA_PASSWORD
docker compose up --build
```

## Verification Commands

```bash
# Backend build & tests
dotnet build CollegeERP.sln --configuration Release
dotnet test CollegeERP.sln --no-build --configuration Release

# Frontend lint, tests & build
cd web/college-erp-web
npm run lint
npm test
npm run build
```
