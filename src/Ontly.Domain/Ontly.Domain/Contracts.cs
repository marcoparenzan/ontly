using YamlDotNet.Serialization;

namespace Ontly.Domain;

public sealed class ContractDocument
{
    public string Context { get; set; } = "";
    public string Namespace { get; set; } = "";
    public List<string> Includes { get; set; } = [];
    public Dictionary<string, ScalarDefinition> Scalars { get; set; } = [];
    public Dictionary<string, ObjectDefinition> Types { get; set; } = [];
    public Dictionary<string, InterfaceDefinition> Interfaces { get; set; } = [];
    public Dictionary<string, DimensionDefinition> Dimensions { get; set; } = [];
    public Dictionary<string, MeasureUnitDefinition> Units { get; set; } = [];
    public Dictionary<string, QuantityDefinition> Quantities { get; set; } = [];
}

public sealed class ScalarDefinition
{
    public string Base { get; set; } = "";
    public int? Min { get; set; }
    public int? Max { get; set; }
    public int? MinLength { get; set; }
    public int? MaxLength { get; set; }
    public string? Pattern { get; set; }
}

public sealed class DimensionDefinition
{
    public int Length { get; set; }
    public int Mass { get; set; }
    public int Time { get; set; }
    public int ElectricCurrent { get; set; }
    public int Temperature { get; set; }
    public int AmountOfSubstance { get; set; }
    public int LuminousIntensity { get; set; }
}

public sealed class MeasureUnitDefinition
{
    public string Symbol { get; set; } = "";
    public string Dimension { get; set; } = "";
    public double Scale { get; set; } = 1d;
    public double Offset { get; set; }
    public string System { get; set; } = "SI";
}

public sealed class QuantityDefinition
{
    public string Dimension { get; set; } = "";
    public string CanonicalUnit { get; set; } = "";
    public List<string> Units { get; set; } = [];
}

public sealed class ObjectDefinition
{
    public string Kind { get; set; } = "dto";
    public Dictionary<string, string> Attributes { get; set; } = [];

    [YamlMember(Alias = "fields")]
    public Dictionary<string, string> LegacyMembers { get; set; } = [];
}

public sealed class InterfaceDefinition
{
    public Dictionary<string, OperationDefinition> Operations { get; set; } = [];
}

public sealed class OperationDefinition
{
    public string Input { get; set; } = "";
    public string Output { get; set; } = "";
}

public sealed record ContractDiagnostic(string Code, string Message);
public sealed record CompilationResult(string? Code, IReadOnlyList<ContractDiagnostic> Diagnostics) { public bool Success => Diagnostics.Count == 0; }
public sealed record ContractResolution(ContractDocument? Document, IReadOnlyList<ContractDiagnostic> Diagnostics) { public bool Success => Document is not null && Diagnostics.Count == 0; }
