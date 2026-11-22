using System.Collections.Concurrent;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

var authorizations = new ConcurrentDictionary<Guid, Authorization>();

app.MapPost("/authorizations", Authorize);

app.Run();

IResult Authorize(AuthorizationRequest request)
{
    if (request.AttemptId == Guid.Empty || request.Amount <= 0 || !IsCurrencyCode(request.Currency))
        return TypedResults.BadRequest("A non-empty attemptId, positive amount and three-letter uppercase currency are required.");

    var authorization = authorizations.GetOrAdd(request.AttemptId,
        _ => new Authorization(request, Guid.NewGuid()));
    if (authorization.Request != request)
        return TypedResults.Conflict("This attemptId was already used with different authorization parameters.");

    return TypedResults.Ok(new AuthorizationResponse("approved", authorization.TransactionId));
}

static bool IsCurrencyCode(string? currency) =>
    currency is { Length: 3 } && currency.All(character => character is >= 'A' and <= 'Z');

internal sealed record AuthorizationRequest(Guid AttemptId, decimal Amount, string Currency);
internal sealed record Authorization(AuthorizationRequest Request, Guid TransactionId);
internal sealed record AuthorizationResponse(string Status, Guid TransactionId);
