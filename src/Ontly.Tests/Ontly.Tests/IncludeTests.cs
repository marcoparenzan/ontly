using Ontly.Domain;
using Ontly.CSharp;
using Ontly.Python;

namespace Ontly.Tests;

public sealed class IncludeTests : IDisposable
{
    private static readonly IReadOnlyDictionary<GenerationTarget, ICodeGenerator> Generators = new Dictionary<GenerationTarget, ICodeGenerator>
    {
        [GenerationTarget.CSharp] = new CSharpGenerator(),
        [GenerationTarget.Python] = new PythonGenerator(),
    };

    private readonly string _root = Path.Combine(Path.GetTempPath(), $"ontly-includes-{Guid.NewGuid():N}");

    [Fact]
    public void Build_MergesIncludedDefinitions()
    {
        Directory.CreateDirectory(Path.Combine(_root, "common"));
        File.WriteAllText(Path.Combine(_root, "common", "identity.yaml"), "scalars:\n  CustomerId:\n    base: guid\n  CustomerName:\n    base: string\n");
        var contract = Path.Combine(_root, "sales.yaml");
        File.WriteAllText(contract, "ontly:\n  output: generated\n  target: csharp\nincludes:\n  - common/identity.yaml\ncontext: Sales\nnamespace: Acme.Sales\ntypes:\n  Customer:\n    attributes:\n      id: CustomerId\n      name: CustomerName\n");

        var result = new ContractProject().Build(contract, Generators);

        Assert.True(result.Success, string.Join(Environment.NewLine, result.Diagnostics));
        var code = File.ReadAllText(Path.Combine(_root, "generated", "sales.g.cs"));
        Assert.Contains("record struct CustomerId", code);
        Assert.Contains("record Customer(CustomerId Id, CustomerName Name)", code);
    }

    [Fact]
    public void Load_UsesSuppliedRootContentAndResolvesIncludesFromFileLocation()
    {
        Directory.CreateDirectory(_root);
        File.WriteAllText(Path.Combine(_root, "common.yaml"), "scalars:\n  Name:\n    base: string\n");
        var unsavedEditorContent = "includes:\n  - common.yaml\ncontext: People\nnamespace: Acme.People\ntypes:\n  Person:\n    attributes:\n      name: Name\n";

        var result = new ContractLoader().Load(Path.Combine(_root, "person.yaml"), unsavedEditorContent);

        Assert.True(result.Success);
        Assert.Contains("Name", result.Document!.Scalars.Keys);
        Assert.Contains("Person", result.Document.Types.Keys);
    }

    [Fact]
    public void Load_SupportsRecursiveIncludes()
    {
        Directory.CreateDirectory(_root);
        File.WriteAllText(Path.Combine(_root, "base.yaml"), "scalars:\n  Name:\n    base: string\n");
        File.WriteAllText(Path.Combine(_root, "common.yaml"), "includes:\n  - base.yaml\ntypes:\n  Person:\n    attributes:\n      name: Name\n");
        File.WriteAllText(Path.Combine(_root, "root.yaml"), "includes:\n  - common.yaml\ncontext: People\nnamespace: Acme.People\n");
        var result = new ContractLoader().Load(Path.Combine(_root, "root.yaml"));
        Assert.True(result.Success);
        Assert.Contains("Name", result.Document!.Scalars.Keys);
        Assert.Contains("Person", result.Document.Types.Keys);
    }

    [Fact]
    public void Load_RejectsIncludeCycles()
    {
        Directory.CreateDirectory(_root);
        File.WriteAllText(Path.Combine(_root, "a.yaml"), "includes:\n  - b.yaml\ncontext: Test\nnamespace: Test\n");
        File.WriteAllText(Path.Combine(_root, "b.yaml"), "includes:\n  - a.yaml\n");
        var result = new ContractLoader().Load(Path.Combine(_root, "a.yaml"));
        Assert.False(result.Success);
        Assert.Contains(result.Diagnostics, diagnostic => diagnostic.Code == "BCI001");
    }

    [Fact]
    public void Load_RejectsDuplicateDefinitions()
    {
        Directory.CreateDirectory(_root);
        File.WriteAllText(Path.Combine(_root, "common.yaml"), "scalars:\n  Name:\n    base: string\n");
        File.WriteAllText(Path.Combine(_root, "root.yaml"), "includes:\n  - common.yaml\ncontext: Test\nnamespace: Test\nscalars:\n  Name:\n    base: string\n");
        var result = new ContractLoader().Load(Path.Combine(_root, "root.yaml"));
        Assert.False(result.Success);
        Assert.Contains(result.Diagnostics, diagnostic => diagnostic.Code == "BCI004");
    }

    public void Dispose()
    {
        if (Directory.Exists(_root)) Directory.Delete(_root, true);
        GC.SuppressFinalize(this);
    }
}
