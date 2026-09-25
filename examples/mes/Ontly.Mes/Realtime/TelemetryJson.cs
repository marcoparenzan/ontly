using System.Text.Json;

namespace Ontly.Mes.Realtime;

/// <summary>
/// The one JsonSerializerOptions instance used everywhere telemetry crosses a wire: the HTTP API
/// (wired in Program.cs via ConfigureHttpJsonOptions), MQTT publish (MqttTelemetryPublisher), and
/// MQTT ingest (TelemetryLastValueStore). All three must agree, or a payload written by one and
/// read by another silently stops round-tripping - which is exactly the kind of drift a single
/// shared instance exists to rule out.
/// </summary>
public static class TelemetryJson
{
    public static readonly JsonSerializerOptions Options = CreateOptions();

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new ScalarJsonConverterFactory());
        options.Converters.Add(new QuantityJsonConverterFactory());
        return options;
    }
}
