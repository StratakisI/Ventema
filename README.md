# Ventema (Βεντέμα)

Olive grove management, harvest planning, olive mill pressing, and seasonal analytics platform.

## Architecture
* **Backend (`c:\Users\strat\source\repos\Ventema`)** — **.NET 10 Clean Architecture** (`Ventema.Domain`, `Ventema.Application`, `Ventema.Infrastructure`, `Ventema.Api`), CQRS with MediatR, FluentValidation, UUIDv7 (`Guid.CreateVersion7()`) primary keys, dual PostgreSQL databases (`ventema` + `ventema_identity`), stateless JWT + `HttpOnly` refresh cookies + Google Sign-In, and vendor-agnostic **OpenTelemetry (OTLP)** logs, traces, and metrics.
* **Frontend (`c:\Users\strat\source\repos\Ventema.Web`)** — **Angular 19 + Angular Material** standalone SPA with runtime Greek (`el`, default) and English (`en`) internationalization.

## Running Locally

### 1. Start Infrastructure (PostgreSQL + Grafana OpenTelemetry Stack)
Requires Docker Desktop:
```powershell
docker compose up -d ventema.db ventema.identity.db otel-lgtm
```
* **Main PostgreSQL (`ventema`):** `localhost:5432`
* **Identity PostgreSQL (`ventema_identity`):** `localhost:5433`
* **Grafana UI (Logs via Loki, Traces via Tempo, Metrics via Prometheus):** `http://localhost:3000` (`admin` / `admin`)

### 2. Run the .NET 10 API
```powershell
dotnet run --project src/Ventema.Api
```
* In `Development`, EF Core migrations (`InitialIdentity` and `InitialDomain`) run automatically on startup.
* **Scalar OpenAPI Reference:** `http://localhost:5000/scalar/v1`
* **Health Check:** `http://localhost:5000/health`

### 3. Run the Angular Material Frontend (`Ventema.Web`)
Requires Node.js LTS (`winget install OpenJS.NodeJS.LTS` if not installed):
```powershell
cd ..\Ventema.Web
npm install
npm start
```
* Opens on `http://localhost:4200` (Greek UI by default, switchable live to English).
* To enable the Google Sign-In button, set `Authentication:Google:ClientId` in `appsettings.Development.json` (or user secrets) and `googleClientId` in `Ventema.Web/src/environments/environment.development.ts`.
