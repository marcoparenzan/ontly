using System.ComponentModel.DataAnnotations;
using Ontly.Mes.Contracts;

namespace Ontly.Mes.Forms;

public sealed class CreateWorkOrderForm
{
    [Required, StringLength(30)] public string Number { get; set; } = "";
    [Required, StringLength(30)] public string ProductCode { get; set; } = "";
    [Required, StringLength(100)] public string ProductName { get; set; } = "";
    [Required, StringLength(20)] public string WorkCenter { get; set; } = "";
    [Range(1, int.MaxValue)] public int PlannedQuantity { get; set; } = 100;

    public CreateWorkOrder ToContract() => new(new(Number), new(ProductCode), new(ProductName), new(WorkCenter), new(PlannedQuantity));
}

public sealed class ProductionReportForm
{
    [Required] public string WorkOrderId { get; set; } = "";
    [Required, StringLength(80)] public string OperatorName { get; set; } = "";
    [Range(0, int.MaxValue)] public int GoodQuantity { get; set; }
    [Range(0, int.MaxValue)] public int ScrapQuantity { get; set; }

    public ProductionReport ToContract() => new(new(Guid.Parse(WorkOrderId)), new(OperatorName), new(GoodQuantity), new(ScrapQuantity), new(DateTime.UtcNow));
}

public sealed class DowntimeReportForm
{
    [Required] public string WorkOrderId { get; set; } = "";
    [Required] public string WorkCenter { get; set; } = "";
    [Range(1, 1440)] public int DurationMinutes { get; set; } = 5;
    [Required, StringLength(120)] public string Reason { get; set; } = "";

    public DowntimeReport ToContract() => new(new(Guid.Parse(WorkOrderId)), new(WorkCenter), new(DurationMinutes), new(Reason), new(DateTime.UtcNow));
}

public sealed class InspectionForm
{
    [Required] public string WorkOrderId { get; set; } = "";
    [Required, StringLength(80)] public string Inspector { get; set; } = "";
    [Required] public string Result { get; set; } = "Passed";
    [StringLength(500)] public string Notes { get; set; } = "";

    public RecordInspection ToContract() => new(new(Guid.Parse(WorkOrderId)), new(Inspector), new(Result), new(Notes));
}

public sealed class EquipmentStatusForm
{
    [Required, StringLength(20)] public string WorkCenter { get; set; } = "CELL-01";
    [Required] public string State { get; set; } = "Running";
    [Range(-50, 300)] public double TemperatureCelsius { get; set; } = 65;
    [Range(0, 500)] public double LineSpeedMetresPerMinute { get; set; } = 45;

    public EquipmentStatusTelemetry ToContract() => new(new(WorkCenter), new(State),
        TemperatureMeasure<double>.From(TemperatureCelsius, TemperatureMeasureUnits.Celsius<double>()),
        new(LineSpeedMetresPerMinute), new(DateTime.UtcNow));
}

public sealed class EquipmentAlarmForm
{
    [Required, StringLength(20)] public string WorkCenter { get; set; } = "CELL-01";
    [Required, StringLength(20)] public string Code { get; set; } = "";
    [Required] public string Severity { get; set; } = "Warning";
    [Required, StringLength(200)] public string Message { get; set; } = "";
    [Range(0, 100)] public double VibrationMetresPerSecondSquared { get; set; } = 1;

    public EquipmentAlarmTelemetry ToContract() => new(new(WorkCenter), new(Code), new(Severity), new(Message),
        new(VibrationMetresPerSecondSquared), new(DateTime.UtcNow));
}

public sealed class EquipmentSettingsForm
{
    [Required, StringLength(20)] public string WorkCenter { get; set; } = "CELL-01";
    [Range(-50, 300)] public double TargetTemperatureCelsius { get; set; } = 70;
    [Range(0, 500)] public double TargetLineSpeedMetresPerMinute { get; set; } = 45;
    [Range(1, 3600)] public double TargetCycleTimeSeconds { get; set; } = 38;

    public EquipmentSettingsTelemetry ToContract() => new(new(WorkCenter),
        TemperatureMeasure<double>.From(TargetTemperatureCelsius, TemperatureMeasureUnits.Celsius<double>()),
        new(TargetLineSpeedMetresPerMinute), new(TargetCycleTimeSeconds), new(DateTime.UtcNow));
}

public sealed class ProductionTelemetryForm
{
    [Required, StringLength(20)] public string WorkCenter { get; set; } = "CELL-01";
    [Range(1, 3600)] public double CycleTimeSeconds { get; set; } = 38;
    [Range(0, 500)] public double LineSpeedMetresPerMinute { get; set; } = 45;
    [Range(0, int.MaxValue)] public int GoodCount { get; set; } = 1;

    public ProductionTelemetry ToContract() => new(new(WorkCenter), new(CycleTimeSeconds),
        new(LineSpeedMetresPerMinute), new(GoodCount), new(DateTime.UtcNow));
}

public sealed class PerformanceTelemetryForm
{
    [Required, StringLength(20)] public string WorkCenter { get; set; } = "CELL-01";
    [Range(0, 1)] public double Availability { get; set; } = 0.9;
    [Range(0, 1)] public double Performance { get; set; } = 0.85;
    [Range(0, 1)] public double Quality { get; set; } = 0.95;

    public PerformanceTelemetry ToContract() => new(new(WorkCenter), new(Availability), new(Performance), new(Quality), new(DateTime.UtcNow));
}
