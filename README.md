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

## API References and Functionality of all APIs

Detailed API documentation, including available endpoints, authentication requirements, request headers, and JSON request examples, is available in [API Reference](API_REFERENCE.md).

## Key Technical Decisions

### 1. JWT vs. Opaque Tokens
- Chose JWT access tokens for stateless authentication and API authorization.
- Tokens contain user identity, tenant ID, and role claims.
- Refresh tokens are generated separately, stored securely as hashes, and rotated during renewal.
- This avoids requiring a database lookup for every access-token validation.

### 2. Tenant Isolation
- Each user and account belongs to a specific tenant.
- Tenant identity is obtained from the authenticated user's claims.
- Tenant-aware database queries restrict access to records belonging to the current tenant.
- Services validate tenant ownership before performing account and transaction operations.
- This prevents users from accessing another organization's data through API requests.

### 3. Concurrency Handling
- Implemented optimistic concurrency using a version token on each account.
- Account versions are checked during updates to detect conflicting changes.
- Database concurrency exceptions are handled and returned as HTTP 409 Conflict.
- Deposits and payments use idempotency keys to prevent duplicate processing during retries.
- Transfers use database transactions to ensure debit and credit operations succeed or fail together.
- Integration tests cover concurrent payments and simultaneous transfers.

### 4. Database Choice
- Chose EF Core with SQLite in-memory storage.
- Used a named shared in-memory database with `Cache=Shared` and a persistent open connection to keep the database available while the application runs.
- SQLite executes real SQL statements, making database behaviour and SQL injection risks more representative than EF Core InMemory.
- EF Core LINQ queries and parameterized operations are used for database access.
- Before production deployment, SQL injection testing should also be performed against the intended production database engine.

### 5. Concurrency Strategy: Optimistic vs. Pessimistic Locking

- Chose optimistic concurrency because account conflicts are expected to be relatively infrequent, avoiding the overhead of holding database locks during normal operations.
- Account version tokens detect conflicting updates. Conflicts are handled with HTTP 409 Conflict rather than silently overwriting balances.
- Pessimistic locking was not selected because it can increase lock contention and reduce throughput when transactions compete for the same accounts.
- With PostgreSQL, the application could retain optimistic concurrency using version tokens or use row-level locking with `SELECT ... FOR UPDATE` for critical operations such as transfers.
- The choice would depend on transaction contention and performance testing under realistic workloads.

## Exception Handling, Logging and Security

### Exception Handling
- Implemented centralized exception handling using custom middleware.
- Returns consistent error responses using ProblemDetails.
- Handles validation errors, missing resources, and concurrency conflicts with appropriate HTTP status codes.
- Avoids exposing internal exception details to API consumers.

### Logging - /Projects/DepositLedger/src/DepositLedger.Api/logs
- Implemented structured logging using Serilog.
- Logs are written to the console and daily rolling files.
- Added HTTP request logging and application-level logs for authentication and transaction activities.
- Log files are retained for 14 days.

### Security Implemented
- JWT-based authentication and role-based authorization.
- Password hashing using PBKDF2-SHA256 with individual salts.
- Tenant-aware data isolation.
- Account lockout after 5 consecutive failed login attempts for 15 minutes.
- Idempotency protection for deposits and payments.
- Optimistic concurrency to prevent silent balance overwrites.
- EF Core parameterized database operations to reduce SQL injection risks.

### Known Limitations / Out of Scope
- Multi-factor authentication (MFA).
- IP-based and distributed rate limiting.
- Production secrets management and automated key rotation.
- Database encryption at rest.
- Centralized security monitoring and external penetration testing.
- Production infrastructure hardening and deployment configuration.

## Assumptions and Edge Cases

### Assumptions
- Each user belongs to exactly one tenant.
- Each account belongs to one tenant, and account numbers are unique within that tenant.
- Only Admin and Cashier roles are required for this assignment.
- Deposits and payments must have a positive amount.
- Transfers require two different accounts belonging to the same tenant.
- Demo users and sample accounts are seeded automatically at startup.

### Edge Cases Handled
- Reject payments when the account has insufficient funds.
- Reject transactions with zero or negative amounts.
- Prevent users from accessing accounts or transactions belonging to another tenant.
- Reject transfers between the same account or across different tenants.
- Return HTTP 409 when concurrent account updates conflict.
- Prevent duplicate deposits and payments using idempotency keys.
- Return HTTP 409 when an existing idempotency key is reused with different request data.
- Allow expired idempotency keys to be reused after the 24-hour retention period.
- Ensure transfers are atomic so debit and credit operations cannot complete independently.
- Handle invalid credentials and temporarily lock accounts after five consecutive failed login attempts.

## Future Improvements

With more time, I would focus on:

- **Code Quality and Maintainability:** Further separate responsibilities across services and components, refactor large classes, and organize test cases into smaller, focused test classes by feature and scenario. Improve consistency and reduce code duplication to make the codebase easier to maintain and extend.
- **PostgreSQL:** Migrate from SQLite in-memory to PostgreSQL for production-like persistence.
- **Performance:** Add caching and optimize database queries for larger datasets.
- **Security:** Introduce MFA, distributed rate limiting, and production secrets management.
- **Testing:** Expand unit and integration tests, including security and load testing.
- **Monitoring:** Add centralized logging, health checks, and application performance monitoring.
- **Deployment:** Containerize the application using Docker and set up a CI/CD pipeline.

## Automated Tests Added In The Project

For details about the automated test suites, test scenarios, and execution commands, see [Test Documentation](TESTS.md).

## AI Assistance

AI-assisted development is documented in [AI_USAGE.md](AI_USAGE.md), including tasks, corrections, and verification performed throughout the project.
