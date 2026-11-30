using Microsoft.Extensions.Options;
using Way2Pay.ProviderConnector.Grpc;
using Way2Pay.ProviderConnector.Providers.MockBank;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddGrpc();
builder.Services.AddOptions<MockBankOptions>()
    .BindConfiguration("MockBank")
    .Validate(options => options.ProviderAccountId != Guid.Empty, "MockBank provider account ID is required.")
    .Validate(options => Uri.TryCreate(options.BaseAddress, UriKind.Absolute, out var uri)
        && uri.Scheme is "http" or "https", "MockBank base address must be an absolute HTTP(S) URL.")
    .ValidateOnStart();
builder.Services.AddHttpClient<MockBankClient>((services, client) =>
{
    var options = services.GetRequiredService<IOptions<MockBankOptions>>().Value;
    client.BaseAddress = new Uri(options.BaseAddress);
    client.Timeout = TimeSpan.FromSeconds(5);
}).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });

var app = builder.Build();

app.MapGrpcService<ProviderConnectorService>();

app.Run();
