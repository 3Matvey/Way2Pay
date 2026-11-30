namespace Way2Pay.ProviderConnector.Providers.MockBank;

internal sealed class MockBankOptions
{
    public Guid ProviderAccountId { get; init; }
    public string BaseAddress { get; init; } = string.Empty;
}
