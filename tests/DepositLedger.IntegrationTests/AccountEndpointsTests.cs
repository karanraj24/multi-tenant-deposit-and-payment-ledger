
using System.Net;
using System.Net.Http.Json;
using DepositLedger.Application.Accounts.DTOs;
using Xunit;

namespace DepositLedger.IntegrationTests;

public class AccountEndpointsTests
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public AccountEndpointsTests(
        CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Admin_CanCreateAccount()
    {
        using var client = _factory.CreateClient();

        await TestAuthenticationHelper.SetBearerTokenAsync(
            client,
            _factory,
            "admin@acme.test");

        var request = new CreateAccountRequest
        {
            AccountNumber = $"TEST-{Guid.NewGuid():N}",
            AccountHolderName = "Integration Test Account"
        };

        var response = await client.PostAsJsonAsync(
            "/api/accounts",
            request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<AccountResponse>();

        Assert.NotNull(result);
        Assert.NotEqual(Guid.Empty, result.Id);
        Assert.Equal(request.AccountNumber, result.AccountNumber);
        Assert.Equal(request.AccountHolderName, result.AccountHolderName);
        Assert.Equal(0m, result.Balance);
    }

    [Fact]
    public async Task Cashier_CannotCreateAccount()
    {
        using var client = _factory.CreateClient();

        await TestAuthenticationHelper.SetBearerTokenAsync(
            client,
            _factory,
            "cashier@acme.test");

        var request = new CreateAccountRequest
        {
            AccountNumber = $"TEST-{Guid.NewGuid():N}",
            AccountHolderName = "Cashier Test Account"
        };

        var response = await client.PostAsJsonAsync(
            "/api/accounts",
            request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Admin_CannotCreateAccountWithDuplicateAccountNumber()
    {
        using var client = _factory.CreateClient();

        await TestAuthenticationHelper.SetBearerTokenAsync(
            client,
            _factory,
            "admin@acme.test");

        var accountNumber = $"DUP-{Guid.NewGuid():N}";

        var request = new CreateAccountRequest
        {
            AccountNumber = accountNumber,
            AccountHolderName = "Duplicate Test Account"
        };

        var firstResponse = await client.PostAsJsonAsync(
            "/api/accounts",
            request);

        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);

        var secondResponse = await client.PostAsJsonAsync(
            "/api/accounts",
            request);

        Assert.Equal(HttpStatusCode.Conflict, secondResponse.StatusCode);
    }

    [Fact]
    public async Task Admin_CannotCreateAccountWithInvalidDetails()
    {
        using var client = _factory.CreateClient();

        await TestAuthenticationHelper.SetBearerTokenAsync(
            client,
            _factory,
            "admin@acme.test");

        var request = new CreateAccountRequest
        {
            AccountNumber = "AB",
            AccountHolderName = "A"
        };

        var response = await client.PostAsJsonAsync(
            "/api/accounts",
            request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private sealed class AccountResponse
    {
        public Guid Id { get; set; }
        public string AccountNumber { get; set; } = string.Empty;
        public string AccountHolderName { get; set; } = string.Empty;
        public decimal Balance { get; set; }
    }

    [Fact]
    public async Task Cashier_CanDepositMoney()
    {
        using var client = _factory.CreateClient();

        await TestAuthenticationHelper.SetBearerTokenAsync(
            client,
            _factory,
            "admin@acme.test");

        var account = await CreateTestAccountAsync(client);

        await TestAuthenticationHelper.SetBearerTokenAsync(
            client,
            _factory,
            "cashier@acme.test");

        const decimal depositAmount = 500m;

        var response = await PostAsJsonWithIdempotencyKeyAsync(
            client,
            $"/api/accounts/{account.Id}/deposits",
            new
            {
                Amount = depositAmount,
                Description = "Integration test deposit"
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var transaction =
            await response.Content.ReadFromJsonAsync<TransactionResponse>();

        Assert.NotNull(transaction);
        Assert.Equal(account.Id, transaction.AccountId);
        Assert.Equal("Integration Test Account", transaction.AccountHolderName);
        Assert.Equal(depositAmount, transaction.Amount);
        Assert.Equal(0m, transaction.BalanceBefore);
        Assert.Equal(500m, transaction.BalanceAfter);
        Assert.Equal("Integration test deposit", transaction.Description);
        Assert.NotEqual(Guid.Empty, transaction.CreatedByUserId);
        Assert.NotEqual(Guid.Empty, transaction.Id);
        Assert.NotEqual(default, transaction.CreatedAt);

        await TestAuthenticationHelper.SetBearerTokenAsync(
            client,
            _factory,
            "admin@acme.test");

        var updatedAccount = await GetAccountAsync(client, account.Id);

        Assert.Equal(500m, updatedAccount.Balance);
    }

    [Fact]
    public async Task Cashier_CanMakePayment()
    {
        using var client = _factory.CreateClient();

        await TestAuthenticationHelper.SetBearerTokenAsync(
            client,
            _factory,
            "admin@acme.test");

        var account = await CreateTestAccountAsync(client);

        // Step 1: Admin deposits 500 to fund the account.
        var depositResponse = await PostAsJsonWithIdempotencyKeyAsync(
            client,
            $"/api/accounts/{account.Id}/deposits",
            new
            {
                Amount = 500m,
                Description = "Initial test funding"
            });

        Assert.Equal(HttpStatusCode.OK, depositResponse.StatusCode);

        // Step 2: Switch to Cashier.
        await TestAuthenticationHelper.SetBearerTokenAsync(
            client,
            _factory,
            "cashier@acme.test");

        const decimal paymentAmount = 200m;

        // Step 3: Cashier makes a payment of 200.
        var response = await PostAsJsonWithIdempotencyKeyAsync(
            client,
            $"/api/accounts/{account.Id}/payments",
            new
            {
                Amount = paymentAmount,
                Description = "Integration test payment"
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var transaction =
            await response.Content.ReadFromJsonAsync<TransactionResponse>();

        Assert.NotNull(transaction);
        Assert.Equal(account.Id, transaction.AccountId);
        Assert.Equal(paymentAmount, transaction.Amount);
        Assert.Equal(500m, transaction.BalanceBefore);
        Assert.Equal(300m, transaction.BalanceAfter);
        Assert.Equal("Integration test payment", transaction.Description);

        // Step 4: Verify the final balance as Admin.
        await TestAuthenticationHelper.SetBearerTokenAsync(
            client,
            _factory,
            "admin@acme.test");

        var updatedAccount = await GetAccountAsync(client, account.Id);

        Assert.Equal(300m, updatedAccount.Balance);
    }

    [Fact]
    public async Task Payment_WithInsufficientBalance_IsRejected()
    {
        using var client = _factory.CreateClient();

        await TestAuthenticationHelper.SetBearerTokenAsync(
            client,
            _factory,
            "admin@acme.test");

        var account = await CreateTestAccountAsync(client);

        await TestAuthenticationHelper.SetBearerTokenAsync(
            client,
            _factory,
            "cashier@acme.test");

        var response = await PostAsJsonWithIdempotencyKeyAsync(
            client,
            $"/api/accounts/{account.Id}/payments",
            new
            {
                Amount = 100m,
                Description = "Payment exceeding balance"
            });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        await TestAuthenticationHelper.SetBearerTokenAsync(
            client,
            _factory,
            "admin@acme.test");

        var updatedAccount = await GetAccountAsync(client, account.Id);

        Assert.Equal(0m, updatedAccount.Balance);
    }

    [Fact]
    public async Task Deposit_WithInvalidAmount_IsRejected()
    {
        using var client = _factory.CreateClient();

        await TestAuthenticationHelper.SetBearerTokenAsync(
            client,
            _factory,
            "admin@acme.test");

        var account = await CreateTestAccountAsync(client);

        await TestAuthenticationHelper.SetBearerTokenAsync(
            client,
            _factory,
            "cashier@acme.test");

        var response = await PostAsJsonWithIdempotencyKeyAsync(
            client,
            $"/api/accounts/{account.Id}/deposits",
            new
            {
                Amount = -100m,
                Description = "Invalid deposit"
            });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        await TestAuthenticationHelper.SetBearerTokenAsync(
            client,
            _factory,
            "admin@acme.test");

        var updatedAccount = await GetAccountAsync(client, account.Id);

        Assert.Equal(0m, updatedAccount.Balance);
    }

    [Fact]
    public async Task Deposit_ToNonexistentAccount_ReturnsNotFound()
    {
        using var client = _factory.CreateClient();

        await TestAuthenticationHelper.SetBearerTokenAsync(
            client,
            _factory,
            "cashier@acme.test");

        var response = await PostAsJsonWithIdempotencyKeyAsync(
            client,
            $"/api/accounts/{Guid.NewGuid()}/deposits",
            new
            {
                Amount = 100m,
                Description = "Nonexistent account"
            });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static async Task<HttpResponseMessage>
        PostAsJsonWithIdempotencyKeyAsync(
            HttpClient client,
            string url,
            object body)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            url);

        request.Headers.Add(
            "Idempotency-Key",
            Guid.NewGuid().ToString());

        request.Content = JsonContent.Create(body);

        return await client.SendAsync(request);
    }

    private async Task<AccountResponse> CreateTestAccountAsync(
        HttpClient client)
    {
        var request = new CreateAccountRequest
        {
            AccountNumber = $"TEST-{Guid.NewGuid():N}",
            AccountHolderName = "Integration Test Account"
        };

        var response = await client.PostAsJsonAsync(
            "/api/accounts",
            request);

        response.EnsureSuccessStatusCode();

        var account =
            await response.Content.ReadFromJsonAsync<AccountResponse>();

        return account
            ?? throw new InvalidOperationException(
                "Account creation returned an empty response.");
    }

    private async Task<AccountResponse> GetAccountAsync(
        HttpClient client,
        Guid accountId)
    {
        var response = await client.GetAsync(
            $"/api/accounts/{accountId}");

        response.EnsureSuccessStatusCode();

        var account =
            await response.Content.ReadFromJsonAsync<AccountResponse>();

        return account
            ?? throw new InvalidOperationException(
                "Account lookup returned an empty response.");
    }

    private sealed class TransactionResponse
    {
        public Guid Id { get; set; }
        public Guid AccountId { get; set; }
        public Guid CreatedByUserId { get; set; }
        public string AccountHolderName { get; set; } = string.Empty;
        public int Type { get; set; }
        public decimal Amount { get; set; }
        public decimal BalanceBefore { get; set; }
        public decimal BalanceAfter { get; set; }
        public string? Description { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    [Fact]
    public async Task Admin_CanSearchAccountsByName_CaseInsensitive()
    {
        using var client = _factory.CreateClient();

        await TestAuthenticationHelper.SetBearerTokenAsync(
            client,
            _factory,
            "admin@acme.test");

        var response = await client.GetAsync(
            "/api/accounts/search?name=john");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var accounts =
            await response.Content.ReadFromJsonAsync<List<AccountResponse>>();

        Assert.NotNull(accounts);
        Assert.Contains(accounts, account =>
            account.AccountHolderName == "John Smith");
    }

    [Fact]
    public async Task Admin_SearchWithEmptyName_ReturnsBadRequest()
    {
        using var client = _factory.CreateClient();

        await TestAuthenticationHelper.SetBearerTokenAsync(
            client,
            _factory,
            "admin@acme.test");

        var response = await client.GetAsync(
            "/api/accounts/search?name=");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Cashier_CannotSearchAccounts()
    {
        using var client = _factory.CreateClient();

        await TestAuthenticationHelper.SetBearerTokenAsync(
            client,
            _factory,
            "cashier@acme.test");

        var response = await client.GetAsync(
            "/api/accounts/search?name=John");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Admin_CanGetAccountTransactions_WithPagination()
    {
        using var client = _factory.CreateClient();

        await TestAuthenticationHelper.SetBearerTokenAsync(
            client,
            _factory,
            "admin@acme.test");

        var account = await CreateTestAccountAsync(client);

        // Create three transactions.
        foreach (var amount in new[] { 100m, 200m, 300m })
        {
            var response = await PostAsJsonWithIdempotencyKeyAsync(
                client,
                $"/api/accounts/{account.Id}/deposits",
                new
                {
                    Amount = amount,
                    Description = "Pagination test"
                });

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        var historyResponse = await client.GetAsync(
            $"/api/accounts/{account.Id}/transactions?page=1&pageSize=2");

        Assert.Equal(HttpStatusCode.OK, historyResponse.StatusCode);

        var result =
            await historyResponse.Content.ReadFromJsonAsync<PagedTransactionResponse>();

        Assert.NotNull(result);
        Assert.Equal(1, result.Page);
        Assert.Equal(2, result.PageSize);
        Assert.Equal(3, result.TotalCount);
        Assert.Equal(2, result.TotalPages);
        Assert.Equal(2, result.Items.Count);
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    public async Task Admin_InvalidPagination_ReturnsBadRequest(
        int page,
        int pageSize)
    {
        using var client = _factory.CreateClient();

        await TestAuthenticationHelper.SetBearerTokenAsync(
            client,
            _factory,
            "admin@acme.test");

        var account = await CreateTestAccountAsync(client);

        var response = await client.GetAsync(
            $"/api/accounts/{account.Id}/transactions?page={page}&pageSize={pageSize}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Cashier_CannotGetAccountTransactions()
    {
        using var client = _factory.CreateClient();

        await TestAuthenticationHelper.SetBearerTokenAsync(
            client,
            _factory,
            "admin@acme.test");

        var account = await CreateTestAccountAsync(client);

        await TestAuthenticationHelper.SetBearerTokenAsync(
            client,
            _factory,
            "cashier@acme.test");

        var response = await client.GetAsync(
            $"/api/accounts/{account.Id}/transactions");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    private sealed class PagedTransactionResponse
    {
        public List<TransactionResponse> Items { get; set; } = [];
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalCount { get; set; }
        public int TotalPages { get; set; }
    }
}
