# NASIJ Backend

ASP.NET Core 10 backend for NASIJ, a custom clothing platform.

## Current slice

Authentication only:

- Register `Customer`, `Designer`, or `Factory`
- Login with ASP.NET Identity password hashing
- JWT role claims using Identity roles
- Get current user from the read database
- Seeded `Admin` account

## Projects

```text
src/Core/NasijGradProject.Domain
src/Core/NasijGradProject.Application
src/Infrastructure/NasijGradProject.Infrastructure
src/Presentation/NasijGradProject.API
tests/NasijGradProject.Tests
```

## Databases

Two SQL Server databases are used with EF Core:

| Database | Purpose | Context |
|---|---|---|
| `NasijWriteDb` | Source of truth. Accounts, profile tables, Identity roles, password hashes. | `WriteDbContext` |
| `NasijReadDb` | Query model for list/detail endpoints. Currently `UserSummaries`. | `ReadDbContext` |

Rules:

- Commands use `WriteDbContext`.
- Queries use `ReadDbContext`.
- No Dapper.
- No domain events, outbox, or projection worker in this slice.

### Read DB sync trade-off

After register and login, the handler explicitly upserts the user into `UserSummaries` in the read database.

This keeps the slice simple, but it is a dual write:

- Write DB is the source of truth.
- If the read DB write fails, the request still succeeds and the error is logged.
- The summary is repaired on the next successful login.
- An outbox can replace this later when more read models are added.

## Enums

```text
AccountStatus: PendingVerification, Active, Suspended, Deactivated
Role: Admin, Customer, Designer, Factory
CustomerType: Individual, Business
AdminRole: Owner, Manager, Support
```

Public registration allows only `Customer`, `Designer`, and `Factory`. `Admin` is seeded.

## Role-specific profile fields

- `Customer`: `CustomerType`, `Preferences`
- `Designer`: `Specialization`, `Bio`, `ExperienceYears`
- `Factory`: `FactoryName`, `Country`, `City`, `Address`, `ProductionCapacityPerMonth`
- `Admin`: `AdminRole`

Common fields live in `BaseEntity` and `UserAccount`.

## Endpoints

| Method | Route | Auth | Purpose |
|---|---|---|---|
| `POST` | `/api/v1/auth/register` | Anonymous | Register customer, designer, or factory |
| `POST` | `/api/v1/auth/login` | Anonymous | Login and get JWT |
| `GET` | `/api/v1/auth/me` | Bearer | Get current user from read DB |

### Register example

```json
{
  "name": "Factory One",
  "email": "factory@nasij.local",
  "phoneNumber": "+1000000003",
  "password": "Str0ng!Pass",
  "confirmPassword": "Str0ng!Pass",
  "role": "Factory",
  "factoryName": "Cairo Textiles",
  "country": "Egypt",
  "city": "Cairo",
  "address": "15 Industrial Street",
  "productionCapacityPerMonth": 500
}
```

## Configuration

Copy `.env.example` to `.env` and adjust values.

Important variables:

```text
DB_CONNECTION_WRITE
DB_CONNECTION_READ
JWT_SECRET_KEY
JWT_ISSUER
JWT_AUDIENCE
JWT_DURATION_DAYS
ADMIN_NAME
ADMIN_EMAIL
ADMIN_PASSWORD
```

If `ADMIN_EMAIL` and `ADMIN_PASSWORD` are set, the admin account is seeded on startup. Identity roles are always seeded.

## Migrations

```powershell
dotnet tool restore

dotnet ef migrations add MigrationName --context WriteDbContext --project src\Infrastructure\NasijGradProject.Infrastructure --startup-project src\Presentation\NasijGradProject.API --output-dir Persistence\Write\Migrations

dotnet ef migrations add MigrationName --context ReadDbContext --project src\Infrastructure\NasijGradProject.Infrastructure --startup-project src\Presentation\NasijGradProject.API --output-dir Persistence\Read\Migrations

dotnet ef database update --context WriteDbContext --project src\Infrastructure\NasijGradProject.Infrastructure --startup-project src\Presentation\NasijGradProject.API

dotnet ef database update --context ReadDbContext --project src\Infrastructure\NasijGradProject.Infrastructure --startup-project src\Presentation\NasijGradProject.API
```

The API also applies pending migrations and seeds roles/admin at startup via `DatabaseInitializer`.

## Build, test, run

```powershell
dotnet build NasijGradProject.slnx
dotnet test NasijGradProject.slnx
dotnet run --project src\Presentation\NasijGradProject.API
```

Swagger UI is available at `/scalar/v1`.

Health checks:

- `/healthz`
- `/readyz`
