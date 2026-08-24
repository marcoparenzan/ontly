using Ontly.Mes.Contracts;
using Ontly.Mes.Realtime;

namespace Ontly.Mes.Domain;

public sealed class InMemoryMesApplication(MqttTelemetryPublisher mqtt) : IMesApplication
{
    private readonly List<WorkOrder> _workOrders = [];
    private readonly List<DowntimeReport> _downtimeEvents = [];
    private readonly List<QualityInspection> _inspections = [];
    private readonly object _gate = new();

    public MesDashboard GetDashboard()
    {
        lock (_gate) return new([.. _workOrders], [.. _downtimeEvents], [.. _inspections]);
    }

    public void SeedWorkOrder(WorkOrder order)
    {
        lock (_gate) _workOrders.Add(order);
    }

    public Task<WorkOrder> CreateWorkOrderAsync(CreateWorkOrder input, CancellationToken cancellationToken = default)
    {
        var order = new WorkOrder(new(Guid.NewGuid()), input.Number, input.ProductCode, input.ProductName,
            input.WorkCenter, input.PlannedQuantity, new(0), new(0), new("Planned"));
        lock (_gate) _workOrders.Add(order);
        return Task.FromResult(order);
    }

    public Task<WorkOrder> ReportProductionAsync(ProductionReport input, CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            var index = Find(input.WorkOrderId);
            var current = _workOrders[index];
            var completed = new ProductionQuantity(current.CompletedQuantity.Value + input.GoodQuantity.Value);
            var scrap = new ScrapQuantity(current.ScrapQuantity.Value + input.ScrapQuantity.Value);
            var status = completed.Value >= current.PlannedQuantity.Value ? new WorkOrderStatus("Completed") : new WorkOrderStatus("Running");
            var updated = current with { CompletedQuantity = completed, ScrapQuantity = scrap, Status = status };
            _workOrders[index] = updated;
            return Task.FromResult(updated);
        }
    }

    public Task<WorkOrder> ReportDowntimeAsync(DowntimeReport input, CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            var index = Find(input.WorkOrderId);
            _downtimeEvents.Add(input);
            var updated = _workOrders[index] with { Status = new("Stopped") };
            _workOrders[index] = updated;
            return Task.FromResult(updated);
        }
    }

    public Task<QualityInspection> RecordInspectionAsync(RecordInspection input, CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            _ = Find(input.WorkOrderId);
            var inspection = new QualityInspection(new(Guid.NewGuid()), input.WorkOrderId, input.Inspector,
                input.Result, input.Notes, new(DateTime.UtcNow));
            _inspections.Add(inspection);
            return Task.FromResult(inspection);
        }
    }

    // The five telemetry operations never touch application state: they publish onto the embedded
    // MQTT broker (as a retained "last value" message) and the dashboard reads it back from there.
    // A Blazor form and the HTTP API both call the same method below, so both are indistinguishable
    // from an external MQTT publisher's point of view.

    public async Task<EquipmentStatusTelemetry> ReportEquipmentStatusAsync(EquipmentStatusTelemetry input, CancellationToken cancellationToken = default)
    {
        await mqtt.PublishAsync(input.WorkCenter.Value, "status", input, cancellationToken);
        return input;
    }

    public async Task<EquipmentAlarmTelemetry> RaiseEquipmentAlarmAsync(EquipmentAlarmTelemetry input, CancellationToken cancellationToken = default)
    {
        await mqtt.PublishAsync(input.WorkCenter.Value, "alarm", input, cancellationToken);
        return input;
    }

    public async Task<EquipmentSettingsTelemetry> UpdateEquipmentSettingsAsync(EquipmentSettingsTelemetry input, CancellationToken cancellationToken = default)
    {
        await mqtt.PublishAsync(input.WorkCenter.Value, "settings", input, cancellationToken);
        return input;
    }

    public async Task<ProductionTelemetry> ReportProductionTelemetryAsync(ProductionTelemetry input, CancellationToken cancellationToken = default)
    {
        await mqtt.PublishAsync(input.WorkCenter.Value, "production", input, cancellationToken);
        return input;
    }

    public async Task<PerformanceTelemetry> ReportPerformanceTelemetryAsync(PerformanceTelemetry input, CancellationToken cancellationToken = default)
    {
        await mqtt.PublishAsync(input.WorkCenter.Value, "performance", input, cancellationToken);
        return input;
    }

    private int Find(WorkOrderId id)
    {
        var index = _workOrders.FindIndex(order => order.Id == id);
        return index >= 0 ? index : throw new KeyNotFoundException($"Work order '{id}' was not found.");
    }
}
