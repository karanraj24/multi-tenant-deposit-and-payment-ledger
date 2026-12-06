# Multi-Tenant Deposit and Payment Ledger API

A secure, multi-tenant REST API built with ASP.NET Core and C# to manage customer accounts, deposits, payments, and inter-account transfers.

The system is designed to support multiple organizations while ensuring tenant data isolation, transaction consistency, and reliable handling of concurrent requests.

## Project Overview

| Detail | Description |
|---|---|
| Project Type | ASP.NET Core Web API |
| Framework | .NET 8 |
| Architecture | Clean Architecture-inspired Modular Monolith |
| Database | SQLite In-Memory |
| ORM | Entity Framework Core |
| Authentication | JWT + Refresh Tokens |
| Testing | xUnit |

## Project Status

**Current milestone:** Initial project setup and GitHub synchronization.

- [x] Create .NET solution and project structure
- [x] Configure project references
- [x] Initialize local Git repository
- [x] Configure `.gitignore`
- [x] Configure GitHub remote repository
- [x] Fetch and merge the initial GitHub repository commit
- [ ] Commit and push the initial application structure
- [ ] Configure Entity Framework Core and SQLite in-memory database
- [ ] Implement authentication and refresh token rotation
- [ ] Implement role-based authorization
- [ ] Implement centralized tenant isolation
- [ ] Implement account management
- [ ] Implement deposits and payments
- [ ] Implement idempotency
- [ ] Implement atomic account transfers
- [ ] Implement optimistic concurrency handling
- [ ] Add unit and integration tests
- [ ] Complete security and documentation review

## Architecture

The solution follows a Clean Architecture-inspired structure to maintain separation of concerns.

```text
DepositLedger/
├── src/
│   ├── DepositLedger.Api/
│   ├── DepositLedger.Application/
│   ├── DepositLedger.Domain/
│   └── DepositLedger.Infrastructure/
├── tests/
│   ├── DepositLedger.UnitTests/
│   └── DepositLedger.IntegrationTests/
├── docs/
│   └── decisions/
├── README.md
├── AI_USAGE.md
└── DepositLedger.sln
```

### Project Responsibilities

- **API:** HTTP endpoints, middleware, authentication configuration, and dependency injection.
- **Application:** Use cases, business workflows, validation, and application contracts.
- **Domain:** Core entities, business rules, and domain logic.
- **Infrastructure:** Entity Framework Core, database configuration, and persistence implementations.
- **Unit Tests:** Domain and application logic testing.
- **Integration Tests:** API, database, authentication, and tenant isolation testing.

## Technology Stack

- C#
- ASP.NET Core Web API
- .NET 8
- Entity Framework Core
- SQLite In-Memory Database
- JWT Authentication and Refresh Tokens
- xUnit
- Swagger / OpenAPI

## GitHub Repository

Repository: https://github.com/karanraj24/multi-tenant-deposit-and-payment-ledger

Development will follow an incremental Git workflow:

- `main` will contain stable, integrated code.
- Features will be developed using short-lived feature branches.
- Changes will be reviewed and merged through pull requests.
- Commits will follow Conventional Commits naming conventions.

Example:

```text
feature/project-setup
feature/auth
feature/tenancy
feature/accounts
feature/ledger
feature/transfers
feature/concurrency
```

## Getting Started

Prerequisites:

- .NET 8 SDK or later
- Visual Studio Code or another C# IDE
- Git

Build the solution:

```bash
dotnet build
```

Run the API:

```bash
dotnet run --project src/DepositLedger.Api
```

Run automated tests:

```bash
dotnet test
```

Detailed setup instructions and seeded test credentials will be added as the corresponding features are implemented.

## Security and Engineering Considerations

The implementation will address:

- JWT validation and refresh token rotation.
- Secure password hashing.
- Role- and permission-based authorization.
- Centralized tenant isolation.
- Parameterized database queries.
- Idempotent deposit and payment operations.
- Atomic transfers and optimistic concurrency.
- Centralized exception handling and structured logging.

Implementation details and verified security decisions will be documented as development progresses.

### Day 1 – December 3, 2026

Completed Work

1. Project Setup

Created the .NET solution using a layered architecture (API, Application, Domain, Infrastructure).

Created separate Unit Test and Integration Test projects.

Configured project references and GitHub repository.

Established a feature-branch and pull-request workflow.

2. Database Setup

Integrated Entity Framework Core with SQLite in-memory.

Configured a shared-cache connection to keep the database alive during application execution.

Created initial domain entities: Tenant, User, and Account.

Added Fluent API configurations for relationships, constraints, and indexes.

3. Database Initialization and Seeding

Implemented database initialization during application startup.

Seeded two sample tenants: Acme and Globex.

Created Admin and Cashier users for each tenant.

Added sample accounts for both tenants.

Implemented PBKDF2 password hashing with individual salts for seeded users.

4. Verification

Successfully built and ran the API.

Verified automatic database and table creation.

Confirmed successful insertion of initial tenant, user, and account records.

### Day 2 – December 4, 2026

- Implemented secure password hashing using PBKDF2 with unique salts.
- Added login functionality with JWT access-token generation and validation.
- Implemented failed-login tracking and temporary account lockout.
- Added role-based authorization for Admin and Cashier roles.
- Implemented refresh-token generation, hashing, rotation, and reuse detection.
- Added token-family revocation and logout functionality.
- Added unit tests for password hashing.
- Fixed Swagger UI compatibility by upgrading Swashbuckle to 7.3.0.
- Configured Swagger Bearer authentication support and verified authentication and authorization endpoints.
- Implemented Deposit and Payment transactions with automatic account balance updates.
- Added validation for positive amounts and insufficient account balances.
- Implemented transaction history with optional account filtering.
- Added tenant-level transaction isolation.
- Recorded account holder name, performing user ID, and balance before/after each transaction.
- Restricted transaction endpoints to Admin and Cashier roles.
- Verified transaction creation, balance updates, history retrieval, and tenant isolation.
-   Implemented Transaction Concurrency and Transfer money from one accoubnt to another

## Day 3 & 4 – December 5–6, 2026

- Completed deposit, payment, and inter-account transfer workflows.
- Implemented optimistic concurrency using account version tokens.
- Added atomic transfers with paired ledger entries.
- Implemented idempotency keys to prevent duplicate deposits and payments.
- Added request validation, duplicate detection, and 24-hour key expiration.
- Handled concurrent requests and improved database exception handling.
- Strengthened tenant isolation and transaction consistency.
- Added tests for 50 concurrent payments and simultaneous transfers.
- Expanded idempotency integration tests.
- Improved SQLite test database isolation and initialization.
- Updated integration tests and verified the complete solution test suite successfully.

**Outcome:** Completed core ledger functionality with concurrency protection, idempotency, and improved reliability.

## Logging and Exception Handling

- Implemented structured logging using Serilog.
- Configured console and daily rolling file logging.
- Added HTTP request logging.
- Added authentication and transaction activity logs.
- Added global exception handling middleware.
- Unexpected exceptions return standardized ProblemDetails responses.
- Log files are retained for 14 days.

### Log Location

`src/DepositLedger.Api/logs/`

Log files follow the naming convention:

`deposit-ledger-yyyyMMdd.log`

## AI Assistance

AI-assisted development is documented in [AI_USAGE.md](AI_USAGE.md), including tasks, corrections, and verification performed throughout the project.
