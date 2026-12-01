using Microsoft.EntityFrameworkCore;
using Way2Pay.Payments.Application.Payments.StartPaymentOperation;
using Way2Pay.Payments.Domain.ValueObjects;

namespace Way2Pay.Payments.Infrastructure.Persistence.Repositories;

internal sealed class PaymentOperationStartStore(PaymentsDbContext dbContext) : IPaymentOperationStartStore
{
    public async Task<PaymentOperationStartRecord?> FindAsync(
        Guid merchantId, string key, CancellationToken cancellationToken = default)
    {
        var entry = await dbContext.Set<PaymentOperationStartEntry>().AsNoTracking()
            .SingleOrDefaultAsync(entry => entry.MerchantId == merchantId && entry.Key == key, cancellationToken);
        return entry is null ? null : new PaymentOperationStartRecord(
            entry.MerchantId, entry.Key, entry.PaymentId, entry.Type,
            new Money(entry.Amount, new CurrencyCode(entry.Currency)), entry.OperationId);
    }

    public void Add(PaymentOperationStartRecord record) =>
        dbContext.Add(new PaymentOperationStartEntry
        {
            MerchantId = record.MerchantId,
            Key = record.Key,
            PaymentId = record.PaymentId,
            Type = record.Type,
            Amount = record.Amount.Amount,
            Currency = record.Amount.Currency.Value,
            OperationId = record.OperationId
        });
}
