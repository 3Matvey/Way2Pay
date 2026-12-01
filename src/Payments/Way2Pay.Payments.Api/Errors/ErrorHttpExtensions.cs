using Way2Pay.Common.Results;

namespace Way2Pay.Payments.Api.Errors;

internal static class ErrorHttpExtensions
{
    internal static IResult ToHttpResult(this Error error) => error.ErrorType switch
    {
        ErrorType.BadRequest => TypedResults.BadRequest(error),
        ErrorType.NotFound => TypedResults.NotFound(error),
        ErrorType.AccessForbidden => TypedResults.Json(error, statusCode: StatusCodes.Status403Forbidden),
        ErrorType.Conflict => TypedResults.Conflict(error),
        _ => TypedResults.Problem(statusCode: StatusCodes.Status500InternalServerError)
    };
}
