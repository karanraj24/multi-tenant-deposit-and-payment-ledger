## API Reference

**Base URL:** `http://localhost:5031`

### 1. Authentication APIs

| Method | Endpoint | Description | Access |
|---|---|---|---|
| POST | `/auth/login` | Authenticate user and generate access and refresh tokens | Public |
| POST | `/auth/refresh` | Generate new tokens using a refresh token | Public |
| POST | `/auth/logout` | Revoke the supplied refresh token | Public |

### 2. Account APIs

| Method | Endpoint | Description | Access |
|---|---|---|---|
| GET | `/api/accounts` | Retrieve all accounts belonging to the tenant | Admin / Cashier|
| GET | `/api/accounts/{id}` | Retrieve account details | Admin / Cashier |
| POST | `/api/accounts` | Create a new account | Admin |
| PUT | `/api/accounts/{id}` | Update account details | Admin |
| GET | `/api/accounts/search?name={name}` | Search accounts by account holder name | Admin / Cashier|
| GET | `/api/accounts/{id}/transactions` | Retrieve paginated account transaction history | Admin / Cashier|

### 3. Deposit and Payment APIs

| Method | Endpoint | Description | Access |
|---|---|---|---|
| POST | `/api/accounts/{id}/deposits` | Deposit money into an account | Admin / Cashier |
| POST | `/api/accounts/{id}/payments` | Make a payment from an account | Admin / Cashier |

Both endpoints require an `Idempotency-Key` header to prevent duplicate processing.

### 4. Transfer API

| Method | Endpoint | Description | Access |
|---|---|---|---|
| POST | `/api/transactions/transfer` | Transfer funds between two accounts | Admin / Cashier |

Transfers are atomic: both the debit and credit operations succeed or fail together.

### Common Request Headers

For secured endpoints:

```http
Authorization: Bearer <access_token>
Content-Type: application/json
```

For deposits and payments, also include:

```http
Idempotency-Key: unique-request-key
```

### API Documentation

Interactive API documentation is available through Swagger:

`http://localhost:5031/swagger`

**Note:** These are internal testing and verification endpoints, included only to help test authentication and authorization behaviour during development. They are not part of the project review requirements or intended for reviewers to evaluate as functional business APIs. They should be disabled or removed before production deployment.
### 5. Authentication Testing APIs

These endpoints help verify authentication and authorization behaviour.

| Method | Endpoint | Description | Access |
|---|---|---|---|
| GET | `/api/test-auth` | Retrieve authenticated user and tenant claims | Authenticated |
| GET | `/api/test-auth/admin` | Verify administrator access | Admin |
| GET | `/api/test-auth/transactions` | Verify transaction permissions | Admin / Cashier |