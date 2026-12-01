using Microsoft.AspNetCore.Mvc;
using Way2Pay.Common.Results;
using Way2Pay.Payments.Api.Authentication;
using Way2Pay.Payments.Api.Errors;
using Way2Pay.Payments.Application.Payments;
using Way2Pay.Payments.Application.Payments.StartPaymentOperation;
using Way2Pay.Payments.Domain.Payments.Operations;

namespace Way2Pay.Payments.Api.Endpoints;

internal static class StartAuthorizationEndpoint
{
    private const string IdempotencyHeader = "Idempotency-Key";

    internal static RouteHandlerBuilder MapStartAuthorization(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost("/payments/{paymentId:guid}/authorize", HandleAsync)
            .WithName("StartPaymentAuthorization")
            .WithGroupName("public-v1")
            .WithTags("Payments")
            .WithSummary("Creates a pending authorization operation for the payment.")
            .Produces<StartPaymentOperationResponse>(StatusCodes.Status201Created)
            .Produces<Error>(StatusCodes.Status400BadRequest)
            .Produces<Error>(StatusCodes.Status403Forbidden)
            .Produces<Error>(StatusCodes.Status404NotFound)
            .Produces<Error>(StatusCodes.Status409Conflict);

    private static async Task<IResult> HandleAsync(
        Guid paymentId, StartAuthorizationBody body, [FromHeader(Name = IdempotencyHeader)] string? idempotencyKey,
        HttpContext context, [FromServices] GatewayMerchantAccess merchantAccess,
        [FromServices] StartPaymentOperationUseCase useCase, CancellationToken cancellationToken)
    {
        if (merchantAccess.MerchantId is not { } merchantId)
            return PaymentErrors.MerchantUnavailable().ToHttpResult();
        if (idempotencyKey is null || context.Request.Headers[IdempotencyHeader].Count != 1)
            return PaymentErrors.InvalidIdempotencyKey().ToHttpResult();

        var request = new StartPaymentOperationRequest(merchantId, paymentId, PaymentOperationType.Authorize,
            body.Amount, body.Currency, idempotencyKey);
        var result = await useCase.ExecuteAsync(request, cancellationToken);
        return result.IsSuccess ? TypedResults.Created(uri: (string?)null, value: result.Value) : result.Error.ToHttpResult();
    }

    private sealed record StartAuthorizationBody(decimal Amount, string Currency);
}
