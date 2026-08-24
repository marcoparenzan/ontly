using System.Text.Json;
using MQTTnet;
using MQTTnet.Protocol;
using MQTTnet.Server;

namespace Ontly.Mes.Realtime;

/// <summary>
/// Publishes telemetry into the embedded broker as a retained message - "last value" semantics,
/// so a subscriber connecting after the fact still sees current state. Used both by the HTTP
/// telemetry API and by the application's own seed data at startup; a real device on the network
/// publishing to the same topic shape would be indistinguishable from either.
/// </summary>
public sealed class MqttTelemetryPublisher(MqttServer server)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task PublishAsync<T>(string workCenter, string kind, T payload, CancellationToken cancellationToken = default)
    {
        var message = new MqttApplicationMessageBuilder()
            .WithTopic($"ontly/mes/{workCenter}/{kind}")
            .WithPayload(JsonSerializer.SerializeToUtf8Bytes(payload, JsonOptions))
            .WithRetainFlag(true)
            .WithQualityOfServiceLevel(MqttQualityOfServiceLevel.AtLeastOnce)
            .Build();

        await server.InjectApplicationMessage(new InjectedMqttApplicationMessage(message), cancellationToken);
    }
}
