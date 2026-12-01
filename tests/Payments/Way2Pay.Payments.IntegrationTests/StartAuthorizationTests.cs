using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Way2Pay.Common.Results;
using Way2Pay.Payments.Application.Common;
using Way2Pay.Payments.Application.Payments;
using Way2Pay.Payments.Application.Payments.StartPaymentOperation;
using Way2Pay.Payments.Domain.Payments;
using Way2Pay.Payments.Domain.Payments.Operations;
using Way2Pay.Payments.Domain.ValueObjects;
using Way2Pay.Payments.Infrastructure.Persistence;

namespace Way2Pay.Payments.IntegrationTests;

[Collection(PaymentsSqlCollection.Name)]
public sealed class StartAuthorizationTests(SqlServerFixture database)
{
    [Fact]
    public async Task Start_WithSameKey_ReplaysPendingAuthorizationAndRejectsChangedAmount()
    {
        var request = await SeedPaymentAsync();
        var first = await StartAsync(request);
        var replay = await StartAsync(request);
        var conflict = await StartAsync(request with { Amount = request.Amount + 1 });

        Assert.True(first.IsSuccess);
        Assert.True(replay.IsSuccess);
        Assert.Equal(first.Value, replay.Value);
        Assert.False(conflict.IsSuccess);
        Assert.Equal("Payments.IdempotencyConflict", conflict.Error.Code);
        await AssertSavedOnceAsync(request, first.Value);
    }

    [Fact]
    public async Task Start_WhenBothRequestsReachSave_ReturnsSameOperationId()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var request = await SeedPaymentAsync();
        var gate = new SaveGate();
        var results = await Task.WhenAll(StartAsync(request, gate, timeout.Token), StartAsync(request, gate, timeout.Token));

        Assert.All(results, result => Assert.True(result.IsSuccess));
        Assert.Equal(results[0].Value, results[1].Value);
        await AssertSavedOnceAsync(request, results[0].Value);
    }

    private async Task<StartPaymentOperationRequest> SeedPaymentAsync()
    {
        await using var scope = database.CreateScope();
        var services = scope.ServiceProvider;
        var payment = new Payment(Guid.NewGuid(), new Money(12.50m, new CurrencyCode("USD")),
            PaymentMethod.FromVaultCard(Guid.NewGuid()));
        services.GetRequiredService<IPaymentRepository>().Add(payment);
        await services.GetRequiredService<IUnitOfWork>().SaveChangesAsync();

        return new StartPaymentOperationRequest(payment.MerchantId, payment.Id, PaymentOperationType.Authorize,
            payment.Amount.Amount, payment.Currency.Value, "authorize-order-42");
    }

    private async Task<Result<StartPaymentOperationResponse>> StartAsync(StartPaymentOperationRequest request,
        SaveGate? gate = null, CancellationToken cancellationToken = default)
    {
        await using var scope = database.CreateScope();
        var services = scope.ServiceProvider;
        var unitOfWork = services.GetRequiredService<IUnitOfWork>();
        var useCase = new StartPaymentOperationUseCase(services.GetRequiredService<IPaymentRepository>(),
            new MerchantAccess(), services.GetRequiredService<IPaymentOperationStartStore>(),
            gate is null ? unitOfWork : new SynchronizedUnitOfWork(unitOfWork, gate));
        return await useCase.ExecuteAsync(request, cancellationToken);
    }

    private async Task AssertSavedOnceAsync(StartPaymentOperationRequest request, StartPaymentOperationResponse response)
    {
        await using var scope = database.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
        var operation = await db.PaymentOperations.SingleAsync(operation => operation.PaymentId == request.PaymentId);
        var entry = await db.Set<PaymentOperationStartEntry>().SingleAsync(entry => entry.MerchantId == request.MerchantId);
        Assert.Equal(PaymentOperationStatus.Pending, response.Status);
        Assert.Equal(PaymentOperationStatus.Pending, operation.Status);
        Assert.Equal(PaymentOperationType.Authorize, operation.Type);
        Assert.Equal(response.OperationId, operation.Id);
        Assert.Equal(response.OperationId, entry.OperationId);
    }

    private sealed class MerchantAccess : IMerchantPaymentAccess
    {
        public Task<bool> CanAcceptPaymentsAsync(Guid merchantId, CancellationToken cancellationToken = default) =>
            Task.FromResult(true);
    }

    private sealed class SynchronizedUnitOfWork(IUnitOfWork inner, SaveGate gate) : IUnitOfWork
    {
        public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            await gate.WaitForBothSavesAsync(cancellationToken);
            return await inner.SaveChangesAsync(cancellationToken);
        }

        public Task DiscardChangesAsync(CancellationToken cancellationToken = default) =>
            inner.DiscardChangesAsync(cancellationToken);
    }

    private sealed class SaveGate
    {
        private readonly TaskCompletionSource _bothReady = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _arrivals;

        // Both use cases must stage an operation before either saves to SQL Server.
        internal Task WaitForBothSavesAsync(CancellationToken cancellationToken)
        {
            if (Interlocked.Increment(ref _arrivals) == 2)
                _bothReady.SetResult();
            return _bothReady.Task.WaitAsync(cancellationToken);
        }
    }
}
