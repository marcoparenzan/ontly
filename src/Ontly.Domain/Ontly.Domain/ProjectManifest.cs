using YamlDotNet.RepresentationModel;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace Ontly.Domain;

public enum GenerationTarget { CSharp, Python }
public sealed class ProjectManifest { public int Version { get; set; } = 1; public string Source { get; set; } = "contracts"; public string Output { get; set; } = "generated"; public string Target { get; set; } = "csharp"; }
public sealed record ProjectBuildItem(string SourcePath, string OutputPath);
public sealed record ProjectBuildResult(IReadOnlyList<ProjectBuildItem> Items, IReadOnlyList<ContractDiagnostic> Diagnostics) { public bool Success => Diagnostics.Count == 0; }

public sealed class ContractProject
{
    public const string DefaultManifestName = "ontly.yaml";
    private readonly IDeserializer _deserializer = new DeserializerBuilder().WithNamingConvention(CamelCaseNamingConvention.Instance).IgnoreUnmatchedProperties().Build();
    public ProjectManifest Load(string projectDirectory, string manifestName = DefaultManifestName) => LoadManifest(Path.Combine(Path.GetFullPath(projectDirectory), manifestName));

    public ProjectBuildResult Build(string projectPath, IReadOnlyDictionary<GenerationTarget, ICodeGenerator> generators, bool writeFiles = true, string manifestName = DefaultManifestName)
    {
        try { var fullPath = Path.GetFullPath(projectPath); return File.Exists(fullPath) ? BuildContract(fullPath, generators, writeFiles) : BuildDirectory(fullPath, generators, writeFiles, manifestName); }
        catch (Exception exception) { return new([], [new("BCP001", exception.Message)]); }
    }

    private ProjectBuildResult BuildDirectory(string root, IReadOnlyDictionary<GenerationTarget, ICodeGenerator> generators, bool writeFiles, string manifestName)
    {
        var manifest = Load(root, manifestName);
        var source = Path.GetFullPath(Path.Combine(root, manifest.Source));
        var files = File.Exists(source) ? new[] { source } : Directory.Exists(source) ? Directory.GetFiles(source, "*.yaml", SearchOption.AllDirectories).Where(path => !string.Equals(Path.GetFileName(path), manifestName, StringComparison.OrdinalIgnoreCase)).ToArray() : [];
        if (files.Length == 0) return new([], [new("BCP002", $"No YAML contracts were found in '{source}'.")]);
        var roots = File.Exists(source) ? files : RemoveIncludedFiles(files);
        if (roots.Length == 0) return new([], [new("BCP003", "No root contract was found; every file is included by another file.")]);
        return CompileFiles(roots, source, Path.GetFullPath(Path.Combine(root, manifest.Output)), ParseTarget(manifest.Target), ResolveGenerator(generators, ParseTarget(manifest.Target)), writeFiles);
    }

    private ProjectBuildResult BuildContract(string contractPath, IReadOnlyDictionary<GenerationTarget, ICodeGenerator> generators, bool writeFiles)
    {
        var configuration = ResolveContractManifest(contractPath);
        var target = ParseTarget(configuration.Manifest.Target);
        return CompileFiles([contractPath], contractPath, Path.GetFullPath(Path.Combine(configuration.BaseDirectory, configuration.Manifest.Output)), target, ResolveGenerator(generators, target), writeFiles);
    }

    private static ICodeGenerator ResolveGenerator(IReadOnlyDictionary<GenerationTarget, ICodeGenerator> generators, GenerationTarget target) =>
        generators.TryGetValue(target, out var generator) ? generator : throw new InvalidDataException($"No generator was supplied for target '{target}'.");

    private string[] RemoveIncludedFiles(string[] files)
    {
        var included = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var file in files) try { var document = _deserializer.Deserialize<ContractDocument>(File.ReadAllText(file)); foreach (var include in document?.Includes ?? []) included.Add(Path.GetFullPath(Path.Combine(Path.GetDirectoryName(file)!, include))); } catch { }
        return files.Where(file => !included.Contains(Path.GetFullPath(file))).ToArray();
    }

    private (ProjectManifest Manifest, string BaseDirectory) ResolveContractManifest(string contractPath)
    {
        using var reader = File.OpenText(contractPath); var yaml = new YamlStream(); yaml.Load(reader);
        if (yaml.Documents.Count == 0 || yaml.Documents[0].RootNode is not YamlMappingNode root || !root.Children.TryGetValue(new YamlScalarNode("ontly"), out var settings)) throw new InvalidDataException($"Contract '{contractPath}' does not contain an 'ontly' section.");
        var directory = Path.GetDirectoryName(contractPath)!;
        if (settings is YamlScalarNode reference && !string.IsNullOrWhiteSpace(reference.Value)) { var path = Path.GetFullPath(Path.Combine(directory, reference.Value)); return (LoadManifest(path), Path.GetDirectoryName(path)!); }
        if (settings is YamlMappingNode mapping) { var manifest = _deserializer.Deserialize<ProjectManifest>(new SerializerBuilder().Build().Serialize(mapping)) ?? throw new InvalidDataException("The embedded ontly configuration is empty."); ValidateManifest(manifest); return (manifest, directory); }
        throw new InvalidDataException("'ontly' must be either a manifest path or a configuration mapping.");
    }

    private static ProjectBuildResult CompileFiles(string[] files, string source, string output, GenerationTarget target, ICodeGenerator generator, bool writeFiles)
    {
        List<ProjectBuildItem> items = []; List<ContractDiagnostic> diagnostics = [];
        foreach (var file in files)
        {
            var resolution = new ContractLoader().Load(file);
            if (!resolution.Success) { diagnostics.AddRange(resolution.Diagnostics); continue; }
            var result = new ContractCompiler().Compile(resolution.Document!, generator);
            if (!result.Success) { diagnostics.AddRange(result.Diagnostics.Select(d => d with { Message = $"{file}: {d.Message}" })); continue; }
            var relative = File.Exists(source) ? Path.GetFileNameWithoutExtension(file) : MakeRelativePath(source, file);
            if (!File.Exists(source)) relative = relative.Substring(0, relative.Length - Path.GetExtension(relative).Length);
            var destination = Path.Combine(output, relative + (target == GenerationTarget.CSharp ? ".g.cs" : ".py"));
            if (writeFiles) { Directory.CreateDirectory(Path.GetDirectoryName(destination)!); File.WriteAllText(destination, result.Code); }
            items.Add(new(file, destination));
        }
        return new(items, diagnostics);
    }

    private static string MakeRelativePath(string basePath, string path)
    {
        var baseUri = new Uri(AppendSeparator(Path.GetFullPath(basePath))); var pathUri = new Uri(Path.GetFullPath(path));
        return Uri.UnescapeDataString(baseUri.MakeRelativeUri(pathUri).ToString()).Replace('/', Path.DirectorySeparatorChar);
    }
    private static string AppendSeparator(string path) => path.EndsWith(Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal) ? path : path + Path.DirectorySeparatorChar;
    private ProjectManifest LoadManifest(string path) { if (!File.Exists(path)) throw new FileNotFoundException($"Manifest not found: {path}", path); var manifest = _deserializer.Deserialize<ProjectManifest>(File.ReadAllText(path)) ?? throw new InvalidDataException("The manifest is empty."); ValidateManifest(manifest); return manifest; }
    private static void ValidateManifest(ProjectManifest manifest) { if (manifest.Version != 1) throw new InvalidDataException($"Unsupported manifest version: {manifest.Version}."); if (string.IsNullOrWhiteSpace(manifest.Output)) throw new InvalidDataException("The 'output' directory is required."); _ = ParseTarget(manifest.Target); }
    public static GenerationTarget ParseTarget(string target) => target.ToLowerInvariant() switch { "csharp" or "c#" or "cs" => GenerationTarget.CSharp, "python" or "py" => GenerationTarget.Python, _ => throw new InvalidDataException($"Unsupported target '{target}'. Use 'csharp' or 'python'.") };
}
