using Way2Pay.Payments.Domain.Payments.Operations;

namespace Way2Pay.Payments.Infrastructure.Persistence;

internal sealed class PaymentOperationStartEntry
{
    public Guid MerchantId { get; init; }
    public required string Key { get; init; }
    public Guid PaymentId { get; init; }
    public PaymentOperationType Type { get; init; }
    public decimal Amount { get; init; }
    public required string Currency { get; init; }
    public Guid OperationId { get; init; }
}
