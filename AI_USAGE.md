# AI Usage

**Tool:** ChatGPT

## 1. What I Asked AI to Do

- Help configure Git/GitHub, synchronize the local repository, and establish a feature-branch workflow.
- Troubleshoot .NET SDK and MSBuild issues in VS Code on macOS.
- Explain the layered architecture and help organize the initial solution structure.
- Discuss the initial domain model, including Tenant, User, and Account entities.
- Help configure EF Core with SQLite in-memory and establish database initialization.
- Assist with creating sample tenant, user, and account seed data.
- Explain authentication concepts and guide the implementation of password hashing,     login, and JWT generation.
- Troubleshoot Swagger UI compatibility with OpenAPI 3.0.4.
- Explain implementation decisions and recommend an incremental development workflow.
- Guide JWT authentication, password hashing, and role-based authorization.
- Implement refresh-token rotation, reuse detection, account lockout, and logout.
- Troubleshoot authentication and Swagger configuration.
- Explain the implementation of Deposit and Payment transactions.
- Help troubleshoot transaction processing and account balance updates.
- Explain transaction history, tenant isolation, and audit fields.
- Assist with EF Core configuration and API response handling.

## 2. What AI Got Wrong / What I Changed

- The VS Code C# Dev Kit injected MSBuild environment variables that caused a runtime loading issue. AI helped identify the variables, and I tested unsetting them as a workaround.
- During domain modeling, some properties and entities were initially considered too early. I reviewed the design and simplified the initial model, keeping only the properties required at this stage.
- I chose to introduce additional entities and properties incrementally as new features require them.
- Initial Swagger troubleshooting focused on configuration, but the actual compatibility issue was resolved by upgrading Swashbuckle.AspNetCore from 6.9.0 to 7.3.0.
- Reviewed and refined the refresh-token concurrency approach using atomic database updates.
- Reviewed and corrected compilation issues in transaction API responses.
- Fixed dependency injection and nullable-reference issues.
- Reviewed the suggested implementation and adjusted it to fit the existing project structure.

## 3. How I Verified the Output

- Verified Git synchronization, branches, and repository structure.
- Checked the .NET SDK version and resolved the MSBuild issue.
- Successfully built the solution.
- Ran the API and verified SQLite database and table creation.
- Confirmed that two tenants, four users, and four accounts were seeded.
- Reviewed the entity relationships, indexes, and generated database commands.
- Tested password hashing through unit tests.
- Verified the login endpoint documentation and confirmed Swagger UI successfully displays the OpenAPI document.
- Tested login, authorization, refresh-token rotation, and token reuse rejection.
- Successfully built the solution and ran password-hashing unit tests.
- Built and tested the transaction functionality.
- Verified deposits, payments, and account balance updates.
- Tested insufficient-balance validation and transaction history.
- Verified tenant isolation and Admin/Cashier authorization.

## 4. Development Approach

AI was used as a development assistant for explanations, troubleshooting, and implementation guidance. I reviewed the suggested changes, made design decisions, and verified the implementation through builds, application execution, and testing.