# ASP.NET Core Minimal API + React Starter Kit (Advanced)

**What’s included**
- Cookie-based auth (HttpOnly) with refresh tokens, CSRF double-submit
- OutputCache + ETag for authenticated GETs (custom policy)
- FusionCache (L1 memory + optional Redis L2 + backplane)
- React + Vite + TS + Tailwind + React Router + TanStack Query
- TUnit for API tests, Vitest + Playwright for web tests
- Optional .NET Aspire AppHost to orchestrate API + Postgres + Redis

## Quickstart

### DB (optional)
```bash
docker run --name starterdb -e POSTGRES_PASSWORD=postgres -p 5432:5432 -d postgres:16
```

### Server
```bash
cd src/Server
dotnet tool install --global dotnet-ef
dotnet ef migrations add Initial
dotnet ef database update
dotnet run
```

### Web
```bash
cd ../Web
npm i
npm run dev
```

### Tests
```bash
# API
cd tests/Server.Tests
dotnet test

# Web
cd ../../src/Web
npm run test
npx playwright install  # once
npm run e2e
```

### Aspire (optional)
```bash
dotnet run --project aspire/AppHost/AppHost.csproj
```

The API will use `ConnectionStrings:postgresdb` and `ConnectionStrings:cache` when launched via Aspire.
