using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace Ontly.Domain;

public sealed class ContractCompiler
{
    private static readonly HashSet<string> PrimitiveNames = new(StringComparer.OrdinalIgnoreCase)
    { "string", "int", "integer", "long", "short", "decimal", "double", "float", "bool", "boolean", "guid", "uuid", "datetime", "date", "byte" };
    private readonly IDeserializer _deserializer = new DeserializerBuilder().WithNamingConvention(CamelCaseNamingConvention.Instance).IgnoreUnmatchedProperties().Build();

    public CompilationResult Compile(string yaml, ICodeGenerator generator)
    {
        try { return Compile(_deserializer.Deserialize<ContractDocument>(yaml) ?? new ContractDocument(), generator); }
        catch (Exception exception) { return new(null, [new("BCS001", $"Invalid YAML: {exception.Message}")]); }
    }

    public CompilationResult Compile(ContractDocument document, ICodeGenerator generator)
    {
        var diagnostics = Validate(document);
        if (diagnostics.Count > 0) return new(null, diagnostics);
        return new(generator.Generate(document), diagnostics);
    }

    public IReadOnlyList<ContractDiagnostic> Validate(ContractDocument document)
    {
        List<ContractDiagnostic> errors = [];
        if (string.IsNullOrWhiteSpace(document.Context)) errors.Add(new("BCS002", "The 'context' bounded context is required."));
        if (string.IsNullOrWhiteSpace(document.Namespace)) errors.Add(new("BCS003", "The target namespace/module is required."));
        foreach (var duplicate in document.Scalars.Keys.Concat(document.Quantities.Keys).Intersect(document.Types.Keys, StringComparer.Ordinal)) errors.Add(new("BCS008", $"'{duplicate}' has incompatible type declarations."));
        foreach (var item in document.Scalars)
        {
            var name = item.Key; var scalar = item.Value;
            if (!PrimitiveNames.Contains(scalar.Base)) errors.Add(new("BCS004", $"Scalar '{name}' has unsupported base type '{scalar.Base}'."));
            if (scalar.Min is not null && scalar.Max is not null && scalar.Min > scalar.Max) errors.Add(new("BCS005", $"Scalar '{name}' has a minimum greater than its maximum."));
            if (scalar.MinLength is not null && scalar.MaxLength is not null && scalar.MinLength > scalar.MaxLength) errors.Add(new("BCS006", $"Scalar '{name}' has minLength greater than maxLength."));
        }
        ValidateMeasures(document, errors);
        var domainTypes = new HashSet<string>(document.Scalars.Keys.Concat(document.Quantities.Keys).Concat(document.Types.Keys), StringComparer.Ordinal);
        foreach (var item in document.Types)
        {
            if (item.Value.Kind is not ("dto" or "model")) errors.Add(new("BCS007", $"Type '{item.Key}' must have kind 'dto' or 'model'."));
            if (item.Value.LegacyMembers.Count > 0) errors.Add(new("BCS009", $"Type '{item.Key}' uses the deprecated 'fields' keyword; rename it to 'attributes'."));
            foreach (var attribute in item.Value.Attributes) ValidateReference(attribute.Value, $"{item.Key}.{attribute.Key}", domainTypes, errors);
        }
        foreach (var item in document.Interfaces)
        foreach (var operation in item.Value.Operations)
        {
            ValidateReference(operation.Value.Input, $"{item.Key}.{operation.Key}.input", domainTypes, errors);
            ValidateReference(operation.Value.Output, $"{item.Key}.{operation.Key}.output", domainTypes, errors);
        }
        return errors;
    }

    private static void ValidateMeasures(ContractDocument document, List<ContractDiagnostic> errors)
    {
        foreach (var unit in document.Units)
        {
            if (!document.Dimensions.ContainsKey(unit.Value.Dimension)) errors.Add(new("BCM001", $"Unit '{unit.Key}' uses unknown dimension '{unit.Value.Dimension}'."));
            if (unit.Value.Scale == 0 || double.IsNaN(unit.Value.Scale) || double.IsInfinity(unit.Value.Scale)) errors.Add(new("BCM002", $"Unit '{unit.Key}' must have a finite, non-zero scale."));
        }
        foreach (var quantity in document.Quantities)
        {
            if (!document.Dimensions.ContainsKey(quantity.Value.Dimension)) errors.Add(new("BCM003", $"Quantity '{quantity.Key}' uses unknown dimension '{quantity.Value.Dimension}'."));
            if (!document.Units.TryGetValue(quantity.Value.CanonicalUnit, out var canonical)) errors.Add(new("BCM004", $"Quantity '{quantity.Key}' uses unknown canonical unit '{quantity.Value.CanonicalUnit}'."));
            else if (canonical.Dimension != quantity.Value.Dimension) errors.Add(new("BCM005", $"The canonical unit of quantity '{quantity.Key}' has an incompatible dimension."));
            foreach (var unitName in quantity.Value.Units)
            {
                if (!document.Units.TryGetValue(unitName, out var unit)) errors.Add(new("BCM006", $"Quantity '{quantity.Key}' uses unknown unit '{unitName}'."));
                else if (unit.Dimension != quantity.Value.Dimension) errors.Add(new("BCM007", $"Unit '{unitName}' is incompatible with quantity '{quantity.Key}'."));
            }
        }
    }

    private static void ValidateReference(string reference, string location, HashSet<string> domainTypes, List<ContractDiagnostic> errors)
    {
        var itemType = TryUnwrapList(reference, out var item) ? item : reference;
        if (PrimitiveNames.Contains(itemType)) errors.Add(new("BCS100", $"'{location}' uses forbidden primitive '{itemType}'; define a domain type instead."));
        else if (!domainTypes.Contains(itemType)) errors.Add(new("BCS101", $"'{location}' references unknown domain type '{itemType}'."));
    }

    public static bool TryUnwrapList(string value, out string item)
    {
        const string prefix = "list<";
        if (value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) && value.EndsWith(">", StringComparison.Ordinal)) { item = value.Substring(prefix.Length, value.Length - prefix.Length - 1).Trim(); return true; }
        item = value; return false;
    }
}
