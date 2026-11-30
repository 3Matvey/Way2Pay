using System.Text.Json;

namespace Way2Pay.ProviderConnector.Providers.MockBank;

internal sealed class MockBankClient(HttpClient client)
{
    internal async Task<Guid?> AuthorizeAsync(MockBankAuthorizationRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return await SendAsync(request, cancellationToken);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return null;
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException)
        {
            return null;
        }
    }

    private async Task<Guid?> SendAsync(MockBankAuthorizationRequest request, CancellationToken cancellationToken)
    {
        using var response = await client.PostAsJsonAsync("/authorizations", request, cancellationToken);
        if (!response.IsSuccessStatusCode)
            return null;

        var authorization = await response.Content.ReadFromJsonAsync<AuthorizationResponse>(cancellationToken);
        return authorization is { Status: "approved", TransactionId: var id } && id != Guid.Empty ? id : null;
    }

    private sealed record AuthorizationResponse(string Status, Guid TransactionId);
}

internal sealed record MockBankAuthorizationRequest(Guid AttemptId, decimal Amount, string Currency);
