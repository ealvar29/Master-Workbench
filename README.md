# Master-Workbench

Personal gamified planner: Blazor WebAssembly PWA + ASP.NET Core API (.NET 10), Postgres on Railway. See [docs/PLAN.md](docs/PLAN.md).

## Configuration

| Key | Where | Example |
|---|---|---|
| `DATABASE_URL` | Railway variable (or `ConnectionStrings:Workbench` locally) | `postgresql://user:pass@host:5432/railway` |
| `Auth:AllowedEmail` | user-secrets / Railway `Auth__AllowedEmail` | the one Google account allowed to sign in |
| `Auth:Google:ClientId` | user-secrets / Railway `Auth__Google__ClientId` | from Google Cloud Console |
| `Auth:Google:ClientSecret` | user-secrets / Railway `Auth__Google__ClientSecret` | from Google Cloud Console |
| `App:TimeZone` | `appsettings.json` / Railway `App__TimeZone` | IANA id, e.g. `America/Chicago`. Decides when "today" starts for streaks |
| `Study:ExamDate` | `appsettings.json` | `2027-01-04` |

Tests: `dotnet test`

Google OAuth redirect URIs: `https://localhost:7187/signin-google` (local) and `https://<railway-domain>/signin-google`.

## Run locally

```bash
dotnet tool restore
dotnet user-secrets set "ConnectionStrings:Workbench" "<postgres url>" --project src/Workbench.Api
dotnet user-secrets set "Auth:AllowedEmail" "<you@gmail.com>" --project src/Workbench.Api
dotnet user-secrets set "Auth:Google:ClientId" "<id>" --project src/Workbench.Api
dotnet user-secrets set "Auth:Google:ClientSecret" "<secret>" --project src/Workbench.Api
dotnet run --project src/Workbench.Api --launch-profile https
```

Migrations apply automatically on startup. New migration:

```bash
dotnet ef migrations add <Name> --project src/Workbench.Api --output-dir Data/Migrations
```
