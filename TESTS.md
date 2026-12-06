# Automated Test Documentation

## 1. Overview

The project includes unit tests and integration tests covering account operations, authentication and authorization, tenant isolation, transaction processing, idempotency, concurrency, and exception handling.

## 2. Test Projects

| Project | Purpose |
|---|---|
| `DepositLedger.UnitTests` | Tests individual components and business logic |
| `DepositLedger.IntegrationTests` | Tests API endpoints, authorization, database operations, and transaction workflows |

## 3. Running Tests

Run the complete test suite:

```bash
dotnet test DepositLedger.sln
```

Run unit tests:

```bash
dotnet test tests/DepositLedger.UnitTests
```

Run integration tests:

```bash
dotnet test tests/DepositLedger.IntegrationTests
```

## 4. Unit Tests

### Password Hasher Tests

File: `PasswordHasherTests.cs`

- Verifies that passwords are stored as hashes rather than plain text.
- Verifies successful password verification.
- Verifies rejection of incorrect passwords.
- Ensures the same password generates different hashes using individual salts.
- Verifies handling of invalid password hashes.

## 5. Integration Tests

### 5.1 Account Management

File: `AccountEndpointsTests.cs`

- Admin can create an account.
- Cashier cannot create an account.
- Duplicate account numbers are rejected.
- Invalid account details are rejected.
- Admin can search accounts by name (case-insensitive).
- Empty account search requests return Bad Request.
- Cashier cannot search accounts.
- Admin can retrieve paginated account transaction history.
- Invalid pagination parameters return Bad Request.
- Cashier cannot access account transaction history.

### 5.2 Deposits and Payments

File: `AccountEndpointsTests.cs`

- Cashier can deposit money.
- Cashier can make a payment.
- Payments with insufficient balance are rejected.
- Deposits with invalid amounts are rejected.
- Deposits to nonexistent accounts return Not Found.

### 5.3 Authentication and Authorization

File: `AuthenticationAuthorizationTests.cs`

- Protected endpoints reject requests without an authentication token.
- Protected endpoints reject invalid tokens.
- Cashier can access transaction endpoints.
- Cashier cannot access admin-only endpoints.
- Admin can access admin-only endpoints.

### 5.4 Tenant Isolation

File: `TenantIsolationTests.cs`

- Accounts are restricted to the current tenant.
- No account records are returned when the tenant is missing.
- Transactions are restricted to the current tenant.
- Users cannot create transactions against another tenant's account.
- Transfers are rejected when the destination account belongs to another tenant.
- Transfers are rejected when the source account belongs to another tenant.

### 5.5 Idempotency

File: `IdempotencyTests.cs`

- Deposit requests without an idempotency key are rejected.
- Repeating a deposit with the same key and request processes the transaction only once.
- Concurrent deposit requests using the same key process the transaction only once.
- Reusing a deposit key with a different request returns Conflict.
- Repeating a payment with the same key and request processes the transaction only once.

### 5.6 Concurrency Testing

**50 Concurrent Payments**

File: `ConcurrentPaymentTests.cs`

Test method: `FiftyConcurrentPayments_ShouldPreserveBalanceAndDetectConflicts`

- Executes 50 concurrent payment requests against the same account.
- Uses separate database contexts to simulate concurrent operations.
- Verifies successful and rejected requests.
- Confirms concurrency conflicts are detected.
- Ensures the account balance never becomes negative.
- Verifies the final balance matches the successful payments.

**Concurrent Opposite-Direction Transfers**

File: `ConcurrentTransferTests.cs`

Test method: `OppositeDirectionTransfers_ShouldPreserveCombinedBalance`

- Executes simultaneous transfers between two accounts in opposite directions.
- Verifies both transfer operations complete successfully.
- Confirms the combined account balance remains unchanged.
- Verifies paired ledger entries are created for both transfers.

### 5.7 Exception Handling

File: `ExceptionHandlingMiddlewareTests.cs`

- Verifies that exceptions are handled by the centralized middleware.
- Confirms that safe ProblemDetails responses are returned instead of exposing internal exception details.

## 6. Test Infrastructure

- **xUnit:** Testing framework for unit and integration tests.
- **WebApplicationFactory:** Hosts the ASP.NET Core application for integration testing.
- **SQLite In-Memory:** Provides isolated database execution for tests.
- **Separate Database Instances:** Prevents test database state from leaking between test factories.
- **Custom EF Core Interceptors:** Help simulate and coordinate concurrent database operations.

## 7. Test Coverage Notes

The current automated tests focus on the core account, transaction, security, tenant isolation, idempotency, and concurrency requirements.

The following areas are not currently covered by dedicated tests:

- Login and refresh-token workflows.
- Logout and refresh-token revocation.
- Account lockout after repeated failed login attempts.
- Account update endpoint.
- Expiration and reuse of idempotency keys after 24 hours.
- Dedicated successful single-transfer scenario outside the concurrent transfer test.

These can be considered for additional test coverage in future improvements.

## 8. Final Test Execution

Before submission, run the complete test suite:

```bash
dotnet test DepositLedger.sln
```

All automated tests should pass before submitting the project.