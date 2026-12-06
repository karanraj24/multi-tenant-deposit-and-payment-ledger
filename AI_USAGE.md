# AI Usage

## AI Tools Used

- Majorly **Claude** and **ChatGPT**  


## 1. What I Asked AI to Help With

AI assistance was taken at different stages of development whenever additional guidance was useful.

- Discussing the solution architecture, project structure, domain entities, and Entity Framework Core configuration.
- Troubleshooting .NET SDK, MSBuild, and VS Code development environment issues.
- Discussing implementation approaches for JWT authentication, refresh tokens, authorization policies, and account lockout.
- Getting guidance on tenant isolation, account management, deposits, payments, and transaction processing.
- Reviewing optimistic concurrency, atomic transfers, and idempotency implementation.
- Identifying potential edge cases and improving error handling.
- **Automated testing:** Significant assistance was taken in designing and writing unit and integration test cases for authentication, authorization, account management, tenant isolation, deposits, payments, transfers, and idempotency.
- Designing concurrency test scenarios, including 50 simultaneous payment requests and opposite-direction transfers.
- Troubleshooting failing tests and improving SQLite in-memory test database isolation.
- Preparing and refining the final README, API reference, testing documentation, progress report, and AI usage document.

## 2. What AI Got Wrong / What I Changed

Some suggestions required further investigation, modification, or correction during development.

- **Domain model:** Initial suggestions were simplified to avoid unnecessary entities and complexity.
- **Swagger:** Compatibility issues were resolved by upgrading Swashbuckle from version 6.9.0 to 7.3.0.
- **Refresh-token handling:** Additional concurrency protection was required to prevent simultaneous use of the same refresh token.
- **Idempotency:** Initial concurrent requests exposed a race condition. The implementation was refined to handle database concurrency exceptions and distinguish duplicate requests from conflicting payloads.
- **Test database:** SQLite test initialization and isolation required improvements. Separate named in-memory databases and a semaphore were introduced for reliable integration-test execution.
- **Test documentation:** Some suggested scenarios were not implemented as dedicated automated tests. The final testing documentation was adjusted to reflect the actual implemented test coverage.

## 3. How I Verified the Output

AI suggestions and code changes were reviewed and verified through the following activities:

- Reviewed the generated code and made necessary changes based on the project requirements.
- Restored dependencies and built the complete solution.
- Ran the API locally and verified database initialization and seeded data.
- Tested authentication, authorization, account management, deposits, payments, and transaction history.
- Verified tenant isolation, including rejection of cross-tenant account access and transfers.
- Executed unit and integration test suites.
- Verified idempotency scenarios, including duplicate requests, missing keys, and conflicting payloads.
- Executed the 50-concurrent-payment test and opposite-direction transfer test to verify balance consistency.
- Reviewed the final API and testing documentation against the actual controllers, DTOs, and implemented test methods.

## 4. Development Approach

AI tools were used as supporting assistants throughout development, not as replacements for implementation or technical decision-making.

I worked through the requirements incrementally, made architectural and implementation decisions, reviewed suggestions, and made corrections wherever necessary. Significant AI assistance was taken in automated test design and implementation, particularly for integration testing, concurrency, idempotency, tenant isolation, and edge cases.

The final application was verified through builds, automated tests, and manual API execution. Documentation was also reviewed to ensure it accurately represented the implemented functionality.