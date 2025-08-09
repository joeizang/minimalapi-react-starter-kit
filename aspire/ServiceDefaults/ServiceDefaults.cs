using Aspire;
using Microsoft.Extensions.DependencyInjection;

public static class ServiceDefaults
{
    public static void AddServiceDefaults(this IHostApplicationBuilder builder)
    {
        builder.Services.AddServiceDiscovery();
        builder.AddOpenTelemetry();
    }

    public static void UseServiceDefaults(this WebApplication app)
    {
        app.UseOpenTelemetryPrometheusScrapingEndpoint();
    }
}
