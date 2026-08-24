using System.Collections.Concurrent;
using System.Text.Json;
using Ontly.Mes.Contracts;

namespace Ontly.Mes.Realtime;

/// <summary>
/// The dashboard's read model for telemetry. Populated only by MQTT messages arriving at the
/// embedded broker (see <see cref="MqttBrokerHostedService"/>) - never by a direct method call
/// from the UI or API. "Last value" per work center, not an ever-growing log, except for alarms.
/// </summary>
public sealed class TelemetryLastValueStore
{
    private const int MaxAlarms = 30;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly ConcurrentDictionary<string, EquipmentStatusTelemetry> _status = new();
    private readonly ConcurrentDictionary<string, EquipmentSettingsTelemetry> _settings = new();
    private readonly ConcurrentDictionary<string, ProductionTelemetry> _production = new();
    private readonly ConcurrentDictionary<string, PerformanceTelemetry> _performance = new();
    private readonly ConcurrentQueue<EquipmentAlarmTelemetry> _alarms = new();

    public void Ingest(string topic, ReadOnlyMemory<byte> payload)
    {
        var segments = topic.Split('/');
        if (segments.Length != 4 || segments[0] != "ontly" || segments[1] != "mes") return;
        var kind = segments[3];

        try
        {
            switch (kind)
            {
                case "status":
                    if (JsonSerializer.Deserialize<EquipmentStatusTelemetry>(payload.Span, JsonOptions) is { } status)
                        _status[status.WorkCenter.Value] = status;
                    break;
                case "settings":
                    if (JsonSerializer.Deserialize<EquipmentSettingsTelemetry>(payload.Span, JsonOptions) is { } settings)
                        _settings[settings.WorkCenter.Value] = settings;
                    break;
                case "production":
                    if (JsonSerializer.Deserialize<ProductionTelemetry>(payload.Span, JsonOptions) is { } production)
                        _production[production.WorkCenter.Value] = production;
                    break;
                case "performance":
                    if (JsonSerializer.Deserialize<PerformanceTelemetry>(payload.Span, JsonOptions) is { } performance)
                        _performance[performance.WorkCenter.Value] = performance;
                    break;
                case "alarm":
                    if (JsonSerializer.Deserialize<EquipmentAlarmTelemetry>(payload.Span, JsonOptions) is { } alarm)
                    {
                        _alarms.Enqueue(alarm);
                        while (_alarms.Count > MaxAlarms) _alarms.TryDequeue(out _);
                    }
                    break;
            }
        }
        catch (JsonException)
        {
            // A malformed external publish should not take the broker down; it is simply dropped.
        }
    }

    public TelemetrySnapshot Snapshot() => new(
        [.. _status.Values.OrderBy(item => item.WorkCenter.Value, StringComparer.Ordinal)],
        [.. _alarms.Reverse()],
        [.. _settings.Values.OrderBy(item => item.WorkCenter.Value, StringComparer.Ordinal)],
        [.. _production.Values.OrderBy(item => item.WorkCenter.Value, StringComparer.Ordinal)],
        [.. _performance.Values.OrderBy(item => item.WorkCenter.Value, StringComparer.Ordinal)]);
}

public sealed record TelemetrySnapshot(
    IReadOnlyList<EquipmentStatusTelemetry> Statuses,
    IReadOnlyList<EquipmentAlarmTelemetry> Alarms,
    IReadOnlyList<EquipmentSettingsTelemetry> Settings,
    IReadOnlyList<ProductionTelemetry> ProductionReadings,
    IReadOnlyList<PerformanceTelemetry> PerformanceReadings)
{
    public double? Availability => PerformanceReadings.Count == 0 ? null : PerformanceReadings.Average(item => item.Availability.Value);
    public double? Performance => PerformanceReadings.Count == 0 ? null : PerformanceReadings.Average(item => item.Performance.Value);
    public double? Quality => PerformanceReadings.Count == 0 ? null : PerformanceReadings.Average(item => item.Quality.Value);
    public double? Oee => Availability is null || Performance is null || Quality is null ? null : Availability * Performance * Quality;

    public double? AverageTemperatureCelsius => Statuses.Count == 0 ? null : Statuses.Average(item => item.Temperature.In(TemperatureMeasureUnits.Celsius<double>()));
    public double? AverageLineSpeed => Statuses.Count == 0 ? null : Statuses.Average(item => item.LineSpeed.Value);
    public int ActiveAlarmCount => Alarms.Count;
}
