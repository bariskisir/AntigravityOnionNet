# AntigravityOnionNet

.NET 10 Web API built with **Onion Architecture** — featuring JWT auth, gRPC, WebSocket, and SQLite.

## Architecture

```
src/
├── AntigravityOnionNet.Domain            # Entities, Interfaces
├── AntigravityOnionNet.Application       # DTOs, Services, Settings
├── AntigravityOnionNet.Infrastructure    # EF Core, Repositories, UoW, Logger
├── AntigravityOnionNet.API               # Controllers, gRPC, WebSocket, DI
└── AntigravityOnionNet.Tests             # xUnit + Moq
```

## Features

- **JWT Auth** — Register/Login with salted+hashed passwords, refresh tokens
- **Notes CRUD** — User-scoped create/read/update/delete with soft delete
- **gRPC + WebSocket** — Full Auth & Notes operations on all three protocols
- **SQLite** — Auto-migration on startup, logs written to DB via custom ILoggerProvider
- **IOptions, UnitOfWork, Repository Pattern, Dependency Injection**

## Run

```bash
cd src
dotnet run --project AntigravityOnionNet.API
# Swagger UI → http://localhost:5000/swagger
```

### Docker

```bash
docker-compose up --build
# API → http://localhost:8080
```

### Tests

```bash
cd src
dotnet test
```

## API Endpoints

| Method | Endpoint | Auth |
|--------|----------|------|
| POST | `/api/auth/register` | ❌ |
| POST | `/api/auth/login` | ❌ |
| POST | `/api/auth/refresh` | ❌ |
| GET | `/api/notes` | ✅ |
| GET | `/api/notes/{id}` | ✅ |
| POST | `/api/notes` | ✅ |
| PUT | `/api/notes/{id}` | ✅ |
| DELETE | `/api/notes/{id}` | ✅ |

**WebSocket:** `ws://localhost:5000/ws/notifications` — JSON actions: `auth.login`, `auth.register`, `auth.refresh`, `notes.getall`, `notes.getbyid`, `notes.create`, `notes.update`, `notes.delete`

**gRPC:** Proto files in `src/AntigravityOnionNet.API/Protos/`

## Tech Stack

.NET 10 · EF Core (SQLite) · Swashbuckle · gRPC · JWT · xUnit · Moq · Docker
