### Run the Application

```bash
cd ~/Projects/DepositLedger

dotnet restore
dotnet build

DOTNET_ENVIRONMENT=Development ASPNETCORE_ENVIRONMENT=Development \
dotnet run --no-launch-profile \
--project src/DepositLedger.Api \
--urls http://localhost:5031
```

- API: http://localhost:5031
- Swagger UI: http://localhost:5031/swagger

### Run Tests

Run all tests:

```bash
dotnet test DepositLedger.sln
```

Run integration tests only:

```bash
dotnet test tests/DepositLedger.IntegrationTests
```
### Build Environment Note (macOS / VS Code)

If the build reports an error involving:

`Microsoft.NET.ProjectData.Tasks.WriteProjectDataSliceTask` and `System.Runtime, Version=10.0.0.0`

This may be caused by a compatibility issue with the VS Code C# Dev Kit MSBuild integration.

Run the build from a terminal using:

```bash
unset CustomAfterMicrosoftCommonTargets
unset CustomAfterMicrosoftCommonCrossTargetingTargets

dotnet restore
dotnet build DepositLedger.sln
```

Then start the API:

```bash
DOTNET_ENVIRONMENT=Development ASPNETCORE_ENVIRONMENT=Development \
dotnet run --no-launch-profile \
--project src/DepositLedger.Api \
--urls http://localhost:5031
```

This workaround removes the custom MSBuild target overrides from the current terminal session. It does not change the project configuration.

### Seeded Tenants and Demo Users

The application automatically seeds two tenants with sample accounts on startup.

| Tenant | Role | Email | Demo Password |
|---|---|---|---|
| Acme | Admin | admin@acme.test | AcmeAdmin!123 |
| Acme | Cashier | cashier@acme.test | AcmeCashier!123 |
| Globex | Admin | admin@globex.test | GlobexAdmin!123 |
| Globex | Cashier | cashier@globex.test | GlobexCashier!123 |

Additional cashier accounts are also seeded:

- Acme: `cashier2@acme.test`, `cashier3@acme.test`
- Globex: `cashier2@globex.test`, `cashier3@globex.test`

Their demo passwords follow the same naming pattern, for example `AcmeCashier2!123`.

**Demo data:** 2 tenants and 16 sample accounts (8 per tenant).

**Note:** These are fictional development credentials for demonstration and testing only. The database uses SQLite in-memory storage, so data resets when the application stops.


## Architecture Overview

The project follows a **Clean Architecture-inspired Modular Monolith** structure.

```text
DepositLedger/
├── src/
│   ├── DepositLedger.Api/
│   │   ├── Controllers/
│   │   │   ├── AccountsController.cs
│   │   │   ├── AuthController.cs
│   │   │   ├── TestAuthController.cs
│   │   │   └── TransactionsController.cs
│   │   ├── Middleware/
│   │   │   └── ExceptionHandlingMiddleware.cs
│   │   ├── Services/
│   │   │   ├── CurrentTenant.cs
│   │   │   └── CurrentUser.cs
│   │   ├── Properties/
│   │   │   └── launchSettings.json
│   │   ├── Program.cs
│   │   ├── appsettings.json
│   │   └── appsettings.Development.json
│   │
│   ├── DepositLedger.Application/
│   │   ├── Accounts/
│   │   │   ├── DTOs/
│   │   │   └── Interfaces/
│   │   ├── Authentication/
│   │   │   ├── DTOs/
│   │   │   └── Interfaces/
│   │   ├── Common/
│   │   │   ├── Exceptions/
│   │   │   ├── Interfaces/
│   │   │   └── Models/
│   │   └── Transactions/
│   │       ├── DTOs/
│   │       └── Interfaces/
│   │
│   ├── DepositLedger.Domain/
│   │   ├── Entities/
│   │   └── Enums/
│   │
│   └── DepositLedger.Infrastructure/
│       ├── Authentication/
│       ├── Data/
│       │   ├── Configurations/
│       │   └── Initialization/
│       └── Services/
│
├── tests/
│   ├── DepositLedger.UnitTests/
│   │   └── Authentication/
│   └── DepositLedger.IntegrationTests/
│
├── DepositLedger.sln
├── README.md
├── PROGRESS.md
├── AI_USAGE.md
└── .gitignore
```

- **API:** Handles HTTP requests, controllers, authentication, middleware, and dependency injection.
- **Application:** Contains business use cases, service interfaces, DTOs, and application workflows.
- **Domain:** Defines core entities, enums, and business rules.
- **Infrastructure:** Implements database access, EF Core configurations, authentication services, and persistence.
- **Unit Tests:** Validate individual components and business logic.
- **Integration Tests:** Verify API endpoints and interactions with the database.
- Dependencies are organized to keep business logic separate from infrastructure concerns.
- Entity Framework Core manages persistence using SQLite in-memory storage.
- JWT authentication and role-based authorization protect API operations.
- Tenant-aware data access helps isolate each organization's accounts and transactions.