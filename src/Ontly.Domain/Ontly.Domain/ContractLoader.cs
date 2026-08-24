using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace Ontly.Domain;

public sealed class ContractLoader
{
    private readonly IDeserializer _deserializer = new DeserializerBuilder().WithNamingConvention(CamelCaseNamingConvention.Instance).IgnoreUnmatchedProperties().Build();

    public ContractResolution Load(string path, string? rootContent = null)
    {
        var diagnostics = new List<ContractDiagnostic>(); var aggregate = new ContractDocument();
        LoadRecursive(Path.GetFullPath(path), rootContent, aggregate, new HashSet<string>(StringComparer.OrdinalIgnoreCase), new HashSet<string>(StringComparer.OrdinalIgnoreCase), diagnostics, true);
        return diagnostics.Count == 0 ? new(aggregate, diagnostics) : new(null, diagnostics);
    }

    private void LoadRecursive(string path, string? suppliedContent, ContractDocument aggregate, HashSet<string> loaded, HashSet<string> stack, List<ContractDiagnostic> diagnostics, bool root)
    {
        if (stack.Contains(path)) { diagnostics.Add(new("BCI001", $"Include cycle detected at '{path}'.")); return; }
        if (loaded.Contains(path)) return;
        if (suppliedContent is null && !File.Exists(path)) { diagnostics.Add(new("BCI002", $"Included file not found: '{path}'.")); return; }
        ContractDocument document;
        try { document = _deserializer.Deserialize<ContractDocument>(suppliedContent ?? File.ReadAllText(path)) ?? new ContractDocument(); }
        catch (Exception exception) { diagnostics.Add(new("BCS001", $"Invalid YAML in '{path}': {exception.Message}")); return; }
        stack.Add(path);
        foreach (var include in document.Includes)
        {
            if (string.IsNullOrWhiteSpace(include)) { diagnostics.Add(new("BCI003", $"Empty include in '{path}'.")); continue; }
            LoadRecursive(Path.GetFullPath(Path.Combine(Path.GetDirectoryName(path)!, include)), null, aggregate, loaded, stack, diagnostics, false);
        }
        stack.Remove(path); loaded.Add(path);
        MergeMetadata(aggregate, document, path, diagnostics, root);
        MergeDefinitions(aggregate.Scalars, document.Scalars, "scalar", path, diagnostics);
        MergeDefinitions(aggregate.Dimensions, document.Dimensions, "dimension", path, diagnostics);
        MergeDefinitions(aggregate.Units, document.Units, "unit", path, diagnostics);
        MergeDefinitions(aggregate.Quantities, document.Quantities, "quantity", path, diagnostics);
        MergeDefinitions(aggregate.Types, document.Types, "type", path, diagnostics);
        MergeDefinitions(aggregate.Interfaces, document.Interfaces, "interface", path, diagnostics);
    }

    private static void MergeMetadata(ContractDocument aggregate, ContractDocument document, string path, List<ContractDiagnostic> diagnostics, bool root)
    {
        if (root) { if (!string.IsNullOrWhiteSpace(document.Context)) aggregate.Context = document.Context; if (!string.IsNullOrWhiteSpace(document.Namespace)) aggregate.Namespace = document.Namespace; return; }
        if (!string.IsNullOrWhiteSpace(document.Context) && !string.IsNullOrWhiteSpace(aggregate.Context) && document.Context != aggregate.Context) diagnostics.Add(new("BCI005", $"Context '{document.Context}' in '{path}' is incompatible with '{aggregate.Context}'."));
        if (string.IsNullOrWhiteSpace(aggregate.Context) && !string.IsNullOrWhiteSpace(document.Context)) aggregate.Context = document.Context;
        if (string.IsNullOrWhiteSpace(aggregate.Namespace) && !string.IsNullOrWhiteSpace(document.Namespace)) aggregate.Namespace = document.Namespace;
    }

    private static void MergeDefinitions<T>(Dictionary<string, T> target, Dictionary<string, T> source, string kind, string path, List<ContractDiagnostic> diagnostics)
    {
        foreach (var item in source) if (!target.TryAdd(item.Key, item.Value)) diagnostics.Add(new("BCI004", $"Duplicate {kind} definition '{item.Key}' while including '{path}'."));
    }
}
