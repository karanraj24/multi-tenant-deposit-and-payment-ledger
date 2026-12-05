using System.Net;
using System.Net.Http.Json;
using DepositLedger.Application.Accounts.DTOs;
using Xunit;

namespace DepositLedger.IntegrationTests;

public class IdempotencyTests
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public IdempotencyTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Deposit_WithoutIdempotencyKey_ReturnsBadRequest()
    {
        using var client = _factory.CreateClient();

        await TestAuthenticationHelper.SetBearerTokenAsync(
            client, _factory, "admin@acme.test");

        var account = await CreateTestAccountAsync(client);

        await TestAuthenticationHelper.SetBearerTokenAsync(
            client, _factory, "cashier@acme.test");

        var response = await client.PostAsJsonAsync(
            $"/api/accounts/{account.Id}/deposits",
            new
            {
                Amount = 100m,
                Description = "Missing key test"
            });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Deposit_SameKeyAndSameRequest_ProcessesOnlyOnce()
    {
        using var client = _factory.CreateClient();

        await TestAuthenticationHelper.SetBearerTokenAsync(
            client, _factory, "admin@acme.test");

        var account = await CreateTestAccountAsync(client);

        await TestAuthenticationHelper.SetBearerTokenAsync(
            client, _factory, "cashier@acme.test");

        const string key = "deposit-idempotency-test-001";

        var firstResponse = await SendTransactionAsync(
            client,
            $"/api/accounts/{account.Id}/deposits",
            key,
            100m,
            "Idempotency deposit test");

        var secondResponse = await SendTransactionAsync(
            client,
            $"/api/accounts/{account.Id}/deposits",
            key,
            100m,
            "Idempotency deposit test");

        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, secondResponse.StatusCode);

        var firstTransaction =
            await firstResponse.Content.ReadFromJsonAsync<TransactionResponse>();

        var secondTransaction =
            await secondResponse.Content.ReadFromJsonAsync<TransactionResponse>();

        Assert.NotNull(firstTransaction);
        Assert.NotNull(secondTransaction);

        Assert.Equal(firstTransaction.Id, secondTransaction.Id);
        Assert.Equal(100m, firstTransaction.BalanceAfter);
        Assert.Equal(100m, secondTransaction.BalanceAfter);

        await VerifyAccountBalanceAsync(client, account.Id, 100m, 1);
    }

    [Fact]
    public async Task Deposit_ConcurrentRequestsWithSameKey_ProcessesOnlyOnce()
    {
        using var firstClient = _factory.CreateClient();
        using var secondClient = _factory.CreateClient();

        await TestAuthenticationHelper.SetBearerTokenAsync(
            firstClient, _factory, "admin@acme.test");

        var account = await CreateTestAccountAsync(firstClient);

        await TestAuthenticationHelper.SetBearerTokenAsync(
            firstClient, _factory, "cashier@acme.test");

        await TestAuthenticationHelper.SetBearerTokenAsync(
            secondClient, _factory, "cashier@acme.test");

        const string key = "concurrent-deposit-idempotency-001";
        var endpoint = $"/api/accounts/{account.Id}/deposits";

        var firstTask = SendTransactionAsync(
            firstClient, endpoint, key, 100m, "Concurrent idempotency test");

        var secondTask = SendTransactionAsync(
            secondClient, endpoint, key, 100m, "Concurrent idempotency test");

        var responses = await Task.WhenAll(firstTask, secondTask);

        Assert.All(responses, response =>
            Assert.Equal(HttpStatusCode.OK, response.StatusCode));

        var firstTransaction =
            await responses[0].Content.ReadFromJsonAsync<TransactionResponse>();

        var secondTransaction =
            await responses[1].Content.ReadFromJsonAsync<TransactionResponse>();

        Assert.NotNull(firstTransaction);
        Assert.NotNull(secondTransaction);
        Assert.Equal(firstTransaction.Id, secondTransaction.Id);

        await VerifyAccountBalanceAsync(
            firstClient, account.Id, 100m, 1);
    }

    [Fact]
    public async Task Deposit_SameKeyWithDifferentRequest_ReturnsConflict()
    {
        using var client = _factory.CreateClient();

        await TestAuthenticationHelper.SetBearerTokenAsync(
            client, _factory, "admin@acme.test");

        var account = await CreateTestAccountAsync(client);

        await TestAuthenticationHelper.SetBearerTokenAsync(
            client, _factory, "cashier@acme.test");

        const string key = "deposit-idempotency-test-002";

        var firstResponse = await SendTransactionAsync(
            client,
            $"/api/accounts/{account.Id}/deposits",
            key,
            100m,
            "Original deposit");

        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);

        var secondResponse = await SendTransactionAsync(
            client,
            $"/api/accounts/{account.Id}/deposits",
            key,
            200m,
            "Changed deposit");

        Assert.Equal(HttpStatusCode.Conflict, secondResponse.StatusCode);

        await VerifyAccountBalanceAsync(client, account.Id, 100m, 1);
    }

    [Fact]
    public async Task Payment_SameKeyAndSameRequest_ProcessesOnlyOnce()
    {
        using var client = _factory.CreateClient();

        await TestAuthenticationHelper.SetBearerTokenAsync(
            client, _factory, "admin@acme.test");

        var account = await CreateTestAccountAsync(client);

        // Fund the account first.
        var fundingResponse = await SendTransactionAsync(
            client,
            $"/api/accounts/{account.Id}/deposits",
            $"funding-{Guid.NewGuid():N}",
            500m,
            "Initial funding");

        Assert.Equal(HttpStatusCode.OK, fundingResponse.StatusCode);

        await TestAuthenticationHelper.SetBearerTokenAsync(
            client, _factory, "cashier@acme.test");

        const string key = "payment-idempotency-test-001";

        var firstResponse = await SendTransactionAsync(
            client,
            $"/api/accounts/{account.Id}/payments",
            key,
            200m,
            "Idempotency payment test");

        var secondResponse = await SendTransactionAsync(
            client,
            $"/api/accounts/{account.Id}/payments",
            key,
            200m,
            "Idempotency payment test");

        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, secondResponse.StatusCode);

        var firstTransaction =
            await firstResponse.Content.ReadFromJsonAsync<TransactionResponse>();

        var secondTransaction =
            await secondResponse.Content.ReadFromJsonAsync<TransactionResponse>();

        Assert.NotNull(firstTransaction);
        Assert.NotNull(secondTransaction);

        Assert.Equal(firstTransaction.Id, secondTransaction.Id);
        Assert.Equal(300m, firstTransaction.BalanceAfter);
        Assert.Equal(300m, secondTransaction.BalanceAfter);

        await VerifyAccountBalanceAsync(client, account.Id, 300m, 2);
    }

    private async Task<AccountResponse> CreateTestAccountAsync(
        HttpClient client)
    {
        var request = new CreateAccountRequest
        {
            AccountNumber = $"IDEM-{Guid.NewGuid():N}",
            AccountHolderName = "Idempotency Test Account"
        };

        var response = await client.PostAsJsonAsync(
            "/api/accounts",
            request);

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<AccountResponse>()
            ?? throw new InvalidOperationException(
                "Account creation returned an empty response.");
    }

    private static async Task<HttpResponseMessage> SendTransactionAsync(
        HttpClient client,
        string endpoint,
        string idempotencyKey,
        decimal amount,
        string description)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            endpoint);

        request.Headers.TryAddWithoutValidation(
            "Idempotency-Key",
            idempotencyKey);

        request.Content = JsonContent.Create(new
        {
            Amount = amount,
            Description = description
        });

        return await client.SendAsync(request);
    }

    
    private async Task VerifyAccountBalanceAsync(
        HttpClient client,
        Guid accountId,
        decimal expectedBalance,
        int expectedTransactionCount)
    {
        await TestAuthenticationHelper.SetBearerTokenAsync(
            client,
            _factory,
            "admin@acme.test");

        var accountResponse = await client.GetAsync(
            $"/api/accounts/{accountId}");

        accountResponse.EnsureSuccessStatusCode();

        var account =
            await accountResponse.Content.ReadFromJsonAsync<AccountResponse>();

        Assert.NotNull(account);
        Assert.Equal(expectedBalance, account.Balance);

        var historyResponse = await client.GetAsync(
            $"/api/accounts/{accountId}/transactions?page=1&pageSize=100");

        historyResponse.EnsureSuccessStatusCode();

        var history =
            await historyResponse.Content.ReadFromJsonAsync<PagedTransactionResponse>();

        Assert.NotNull(history);
        Assert.Equal(expectedTransactionCount, history.TotalCount);
    }


    private sealed class AccountResponse
    {
        public Guid Id { get; set; }
        public string AccountNumber { get; set; } = string.Empty;
        public string AccountHolderName { get; set; } = string.Empty;
        public decimal Balance { get; set; }
    }

    private sealed class TransactionResponse
    {
        public Guid Id { get; set; }
        public Guid AccountId { get; set; }
        public decimal Amount { get; set; }
        public decimal BalanceBefore { get; set; }
        public decimal BalanceAfter { get; set; }
    }
    private sealed class PagedTransactionResponse
    {
        public int TotalCount { get; set; }
    }
}
