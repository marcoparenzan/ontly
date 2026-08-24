using Ontly.Mes.Contracts;
using Ontly.Mes.Domain;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace Ontly.Mes.Data;

/// <summary>
/// Loads demo data from Data/*.yaml at startup - never compiled into the application. Work orders
/// are seeded directly; telemetry is seeded by calling the same IMesApplication methods a Blazor
/// form or the HTTP API would call, so it reaches the dashboard the same way: through MQTT.
/// Registered after MqttBrokerHostedService so the broker is already listening.
/// </summary>
public sealed class SeedDataHostedService(InMemoryMesApplication mes, IWebHostEnvironment environment, ILogger<SeedDataHostedService> logger) : IHostedService
{
    private static readonly IDeserializer Deserializer = new DeserializerBuilder().WithNamingConvention(CamelCaseNamingConvention.Instance).Build();

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var dataPath = Path.Combine(environment.ContentRootPath, "Data");

        var workOrders = Deserializer.Deserialize<WorkOrderSeedFile>(await File.ReadAllTextAsync(Path.Combine(dataPath, "work-orders.yaml"), cancellationToken));
        foreach (var seed in workOrders.WorkOrders)
        {
            mes.SeedWorkOrder(new WorkOrder(new(Guid.NewGuid()), new(seed.Number), new(seed.ProductCode), new(seed.ProductName), new(seed.WorkCenter),
                new(seed.PlannedQuantity), new(seed.CompletedQuantity), new(seed.ScrapQuantity), new(seed.Status)));
        }

        var telemetry = Deserializer.Deserialize<TelemetrySeedFile>(await File.ReadAllTextAsync(Path.Combine(dataPath, "telemetry-seed.yaml"), cancellationToken));

        foreach (var seed in telemetry.Status)
            await mes.ReportEquipmentStatusAsync(new(new(seed.WorkCenter), new(seed.State),
                TemperatureMeasure<double>.From(seed.TemperatureCelsius, TemperatureMeasureUnits.Celsius<double>()),
                new(seed.LineSpeed), new(DateTime.UtcNow)), cancellationToken);

        foreach (var seed in telemetry.Settings)
            await mes.UpdateEquipmentSettingsAsync(new(new(seed.WorkCenter),
                TemperatureMeasure<double>.From(seed.TargetTemperatureCelsius, TemperatureMeasureUnits.Celsius<double>()),
                new(seed.TargetLineSpeed), new(seed.TargetCycleTime), new(DateTime.UtcNow)), cancellationToken);

        foreach (var seed in telemetry.Production)
            await mes.ReportProductionTelemetryAsync(new(new(seed.WorkCenter), new(seed.CycleTime), new(seed.LineSpeed), new(seed.GoodCount), new(DateTime.UtcNow)), cancellationToken);

        foreach (var seed in telemetry.Performance)
            await mes.ReportPerformanceTelemetryAsync(new(new(seed.WorkCenter), new(seed.Availability), new(seed.Performance), new(seed.Quality), new(DateTime.UtcNow)), cancellationToken);

        foreach (var seed in telemetry.Alarms)
            await mes.RaiseEquipmentAlarmAsync(new(new(seed.WorkCenter), new(seed.Code), new(seed.Severity), new(seed.Message), new(seed.Vibration), new(DateTime.UtcNow)), cancellationToken);

        logger.LogInformation("Seeded {WorkOrders} work orders and telemetry from Data/*.yaml.", workOrders.WorkOrders.Count);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
