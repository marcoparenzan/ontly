using MQTTnet.Server;

namespace Ontly.Mes.Realtime;

/// <summary>
/// Starts an embedded MQTT broker on port 1883 and feeds every published message - whether
/// injected by <see cref="MqttTelemetryPublisher"/> or sent by a real external MQTT client -
/// into the <see cref="TelemetryLastValueStore"/>. The broker is the only source the dashboard
/// trusts for telemetry; there is no other read path.
/// </summary>
public sealed class MqttBrokerHostedService(MqttServer server, TelemetryLastValueStore store, ILogger<MqttBrokerHostedService> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        server.InterceptingPublishAsync += OnInterceptingPublishAsync;
        await server.StartAsync();
        logger.LogInformation("Embedded MQTT broker listening on port 1883.");
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        server.InterceptingPublishAsync -= OnInterceptingPublishAsync;
        await server.StopAsync();
    }

    private Task OnInterceptingPublishAsync(InterceptingPublishEventArgs args)
    {
        store.Ingest(args.ApplicationMessage.Topic, System.Buffers.BuffersExtensions.ToArray(args.ApplicationMessage.Payload));
        return Task.CompletedTask;
    }
}
