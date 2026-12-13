using Nytka.Server.Settings;

namespace Nytka.Server.Usage;

/// <summary>The transcription ledger hook (docs/specs/usage.md): its settings, the ledger and the backfill of earlier batches.</summary>
public static class UsageExtensions
{
    public static IServiceCollection AddNytkaUsage(this IServiceCollection services)
    {
        services.AddSingleton<ISettingsGroup, UsageSettings>();
        // The key travels as a bearer token: no redirect may carry it elsewhere, and the default loggers would log every URL.
        services.AddHttpClient(PriceSource.ClientName, client => client.Timeout = PriceSource.Timeout)
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false })
            .RemoveAllLoggers();
        services.AddSingleton<PriceSource>();
        services.AddSingleton<PriceBook>();
        services.AddSingleton<UsageLedger>();
        services.AddHostedService<UsageBackfill>();
        return services;
    }
}
