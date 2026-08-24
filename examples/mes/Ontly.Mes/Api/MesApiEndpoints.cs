using Ontly.Mes.Contracts;
using Ontly.Mes.Domain;
using Ontly.Mes.Realtime;

namespace Ontly.Mes.Api;

/// <summary>
/// The HTTP surface over the same IMesApplication boundary the Blazor forms use. Every request
/// and response body is a generated contract type - the API cannot accept or return a bare
/// primitive any more than the Blazor forms can. Telemetry endpoints publish onto MQTT and return
/// immediately; they do not read back from the last-value store.
/// </summary>
public static class MesApiEndpoints
{
    public static void MapMesApi(this IEndpointRouteBuilder app)
    {
        var telemetry = app.MapGroup("/api/telemetry").WithTags("Telemetry");

        telemetry.MapPost("/status", async (EquipmentStatusTelemetry payload, IMesApplication mes, CancellationToken cancellationToken)
                => await mes.ReportEquipmentStatusAsync(payload, cancellationToken))
            .WithName("ReportEquipmentStatus")
            .WithSummary("Publish an equipment status reading (temperature, line speed) onto the broker.");

        telemetry.MapPost("/alarms", async (EquipmentAlarmTelemetry payload, IMesApplication mes, CancellationToken cancellationToken)
                => await mes.RaiseEquipmentAlarmAsync(payload, cancellationToken))
            .WithName("RaiseEquipmentAlarm")
            .WithSummary("Publish an equipment alarm (with a vibration reading) onto the broker.");

        telemetry.MapPost("/settings", async (EquipmentSettingsTelemetry payload, IMesApplication mes, CancellationToken cancellationToken)
                => await mes.UpdateEquipmentSettingsAsync(payload, cancellationToken))
            .WithName("UpdateEquipmentSettings")
            .WithSummary("Publish updated equipment setpoints onto the broker.");

        telemetry.MapPost("/production", async (ProductionTelemetry payload, IMesApplication mes, CancellationToken cancellationToken)
                => await mes.ReportProductionTelemetryAsync(payload, cancellationToken))
            .WithName("ReportProductionTelemetry")
            .WithSummary("Publish a production-rate reading (cycle time, line speed, good count) onto the broker.");

        telemetry.MapPost("/performance", async (PerformanceTelemetry payload, IMesApplication mes, CancellationToken cancellationToken)
                => await mes.ReportPerformanceTelemetryAsync(payload, cancellationToken))
            .WithName("ReportPerformanceTelemetry")
            .WithSummary("Publish an availability/performance/quality reading onto the broker.");

        telemetry.MapGet("/", (TelemetryLastValueStore store) => store.Snapshot())
            .WithName("GetTelemetrySnapshot")
            .WithSummary("Read the current MQTT last-value cache - the same data the dashboard renders.");

        var workOrders = app.MapGroup("/api/work-orders").WithTags("Work orders");

        workOrders.MapGet("/", (IMesApplication mes) => mes.GetDashboard().WorkOrders)
            .WithName("ListWorkOrders")
            .WithSummary("List all work orders.");

        workOrders.MapPost("/", async (CreateWorkOrder payload, IMesApplication mes, CancellationToken cancellationToken)
                => await mes.CreateWorkOrderAsync(payload, cancellationToken))
            .WithName("CreateWorkOrder")
            .WithSummary("Create a new work order.");

        workOrders.MapPost("/production", async (ProductionReport payload, IMesApplication mes, CancellationToken cancellationToken)
                => await mes.ReportProductionAsync(payload, cancellationToken))
            .WithName("ReportProduction")
            .WithSummary("Record good/scrap output against a work order.");

        workOrders.MapPost("/downtime", async (DowntimeReport payload, IMesApplication mes, CancellationToken cancellationToken)
                => await mes.ReportDowntimeAsync(payload, cancellationToken))
            .WithName("ReportDowntime")
            .WithSummary("Record a downtime event against a work order.");

        var inspections = app.MapGroup("/api/inspections").WithTags("Quality");

        inspections.MapGet("/", (IMesApplication mes) => mes.GetDashboard().Inspections)
            .WithName("ListInspections")
            .WithSummary("List all quality inspections.");

        inspections.MapPost("/", async (RecordInspection payload, IMesApplication mes, CancellationToken cancellationToken)
                => await mes.RecordInspectionAsync(payload, cancellationToken))
            .WithName("RecordInspection")
            .WithSummary("Record a quality inspection result.");

        app.MapGet("/api/dashboard", (IMesApplication mes) => mes.GetDashboard())
            .WithTags("Dashboard")
            .WithName("GetDashboard")
            .WithSummary("Work orders, downtime events, and inspections - the non-telemetry half of the dashboard.");
    }
}
