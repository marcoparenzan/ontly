namespace Ontly.Mes.Data;

// Plain, mutable shapes for YamlDotNet to bind into. Never crosses the application boundary -
// SeedDataHostedService converts each entry into a generated domain type before it touches
// IMesApplication, exactly like a Blazor form's ToContract() does.

public sealed class WorkOrderSeedFile
{
    public List<WorkOrderSeed> WorkOrders { get; set; } = [];
}

public sealed class WorkOrderSeed
{
    public string Number { get; set; } = "";
    public string ProductCode { get; set; } = "";
    public string ProductName { get; set; } = "";
    public string WorkCenter { get; set; } = "";
    public int PlannedQuantity { get; set; }
    public int CompletedQuantity { get; set; }
    public int ScrapQuantity { get; set; }
    public string Status { get; set; } = "Planned";
}

public sealed class TelemetrySeedFile
{
    public List<StatusSeed> Status { get; set; } = [];
    public List<SettingsSeed> Settings { get; set; } = [];
    public List<ProductionSeed> Production { get; set; } = [];
    public List<PerformanceSeed> Performance { get; set; } = [];
    public List<AlarmSeed> Alarms { get; set; } = [];
}

public sealed class StatusSeed
{
    public string WorkCenter { get; set; } = "";
    public string State { get; set; } = "";
    public double TemperatureCelsius { get; set; }
    public double LineSpeed { get; set; }
}

public sealed class SettingsSeed
{
    public string WorkCenter { get; set; } = "";
    public double TargetTemperatureCelsius { get; set; }
    public double TargetLineSpeed { get; set; }
    public double TargetCycleTime { get; set; }
}

public sealed class ProductionSeed
{
    public string WorkCenter { get; set; } = "";
    public double CycleTime { get; set; }
    public double LineSpeed { get; set; }
    public int GoodCount { get; set; }
}

public sealed class PerformanceSeed
{
    public string WorkCenter { get; set; } = "";
    public double Availability { get; set; }
    public double Performance { get; set; }
    public double Quality { get; set; }
}

public sealed class AlarmSeed
{
    public string WorkCenter { get; set; } = "";
    public string Code { get; set; } = "";
    public string Severity { get; set; } = "";
    public string Message { get; set; } = "";
    public double Vibration { get; set; }
}
