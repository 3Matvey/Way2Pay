using System.Globalization;
using Grpc.Core;
using Microsoft.Extensions.Options;
using Way2Pay.ProviderConnector.Protos.V1;
using Way2Pay.ProviderConnector.Providers.MockBank;
using ConnectorRpc = Way2Pay.ProviderConnector.Protos.V1.ProviderConnector;

namespace Way2Pay.ProviderConnector.Grpc;

internal sealed class ProviderConnectorService(MockBankClient bank, IOptions<MockBankOptions> options)
    : ConnectorRpc.ProviderConnectorBase
{
    public override async Task<AuthorizeResponse> Authorize(AuthorizeRequest request, ServerCallContext context)
    {
        var authorization = Parse(request);
        if (ParseId(request.ProviderAccountId, "provider_account_id") != options.Value.ProviderAccountId)
            throw new RpcException(new Status(StatusCode.NotFound, "The provider account is not configured."));

        var transactionId = await bank.AuthorizeAsync(authorization, context.CancellationToken);
        return transactionId is { } id
            ? new AuthorizeResponse { Outcome = AuthorizationOutcome.Succeeded, ProviderTransactionId = id.ToString("D") }
            : new AuthorizeResponse { Outcome = AuthorizationOutcome.Unknown };
    }

    private static MockBankAuthorizationRequest Parse(AuthorizeRequest request)
    {
        var attemptId = ParseId(request.AttemptId, "attempt_id");
        if (!decimal.TryParse(request.Amount, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var amount)
            || amount <= 0)
            throw InvalidArgument("amount must be a positive decimal with a dot separator.");
        if (request.Currency.Length != 3 || request.Currency.Any(character => character is < 'A' or > 'Z'))
            throw InvalidArgument("currency must be a three-letter uppercase code.");

        return new MockBankAuthorizationRequest(attemptId, amount, request.Currency);
    }

    private static Guid ParseId(string value, string field) =>
        Guid.TryParseExact(value, "D", out var id) && id != Guid.Empty
            ? id
            : throw InvalidArgument($"{field} must be a non-empty GUID in D format.");

    private static RpcException InvalidArgument(string detail) => new(new Status(StatusCode.InvalidArgument, detail));
}
