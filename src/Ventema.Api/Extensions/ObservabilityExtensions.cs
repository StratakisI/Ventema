using OpenTelemetry;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace Ventema.Api.Extensions;

public static class ObservabilityExtensions
{
    public const string ActivitySourceName = "Ventema";
    public const string MeterName = "Ventema";

    /// <summary>
    /// Configures 100% vendor-neutral OpenTelemetry for Logs, Traces, and Metrics.
    /// Exports over standard OTLP whenever OTEL_EXPORTER_OTLP_ENDPOINT (or Observability:OtlpEndpoint) is set,
    /// feeding Grafana (Loki/Tempo/Prometheus), Azure Monitor, Datadog, or any OTLP collector without code changes.
    /// </summary>
    public static WebApplicationBuilder AddVentemaObservability(this WebApplicationBuilder builder)
    {
        var serviceName = builder.Configuration["OTEL_SERVICE_NAME"]
                          ?? builder.Configuration["Observability:ServiceName"]
                          ?? "Ventema.Api";

        var otlpEndpoint = builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]
                           ?? builder.Configuration["Observability:OtlpEndpoint"];

        builder.Logging.AddOpenTelemetry(logging =>
        {
            logging.IncludeFormattedMessage = true;
            logging.IncludeScopes = true;
            logging.ParseStateValues = true;
        });

        var otel = builder.Services.AddOpenTelemetry()
            .ConfigureResource(resource => resource.AddService(
                serviceName: serviceName,
                serviceVersion: typeof(ObservabilityExtensions).Assembly.GetName().Version?.ToString() ?? "1.0.0"))
            .WithTracing(tracing =>
            {
                tracing
                    .AddSource(ActivitySourceName)
                    .AddAspNetCoreInstrumentation(opts => opts.RecordException = true)
                    .AddHttpClientInstrumentation(opts => opts.RecordException = true);
            })
            .WithMetrics(metrics =>
            {
                metrics
                    .AddMeter(MeterName)
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddRuntimeInstrumentation();
            });

        if (!string.IsNullOrWhiteSpace(otlpEndpoint))
        {
            if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("OTEL_EXPORTER_OTLP_ENDPOINT")))
            {
                Environment.SetEnvironmentVariable("OTEL_EXPORTER_OTLP_ENDPOINT", otlpEndpoint);
            }

            otel.UseOtlpExporter();
        }

        return builder;
    }
}
