using Ontly.Domain;
using Ontly.CSharp;
using Ontly.Python;

namespace Ontly.Tests;

public sealed class ProjectTests : IDisposable
{
    private static readonly IReadOnlyDictionary<GenerationTarget, ICodeGenerator> Generators = new Dictionary<GenerationTarget, ICodeGenerator>
    {
        [GenerationTarget.CSharp] = new CSharpGenerator(),
        [GenerationTarget.Python] = new PythonGenerator(),
    };

    private readonly string _root = Path.Combine(Path.GetTempPath(), $"ontly-{Guid.NewGuid():N}");

    [Fact]
    public void Build_FromDirectoryManifest_GeneratesCSharp()
    {
        CreateProject("csharp");
        var result = new ContractProject().Build(_root, Generators);
        Assert.True(result.Success);
        var output = Path.Combine(_root, "generated", "sales.contract.g.cs");
        Assert.True(File.Exists(output));
        Assert.Contains("record struct CustomerName", File.ReadAllText(output));
    }

    [Fact]
    public void Build_FromDirectoryManifest_GeneratesPython()
    {
        CreateProject("python");
        var result = new ContractProject().Build(_root, Generators);
        Assert.True(result.Success);
        var output = Path.Combine(_root, "generated", "sales.contract.py");
        Assert.True(File.Exists(output));
        Assert.Contains("class CustomerReader(Protocol):", File.ReadAllText(output));
    }

    [Fact]
    public void Build_ContractWithEmbeddedManifest_GeneratesPython()
    {
        Directory.CreateDirectory(_root);
        var contract = Path.Combine(_root, "sales.yaml");
        File.WriteAllText(contract, """
            ontly:
              version: 1
              output: python-generated
              target: python

            """ + Contract);

        var result = new ContractProject().Build(contract, Generators);

        Assert.True(result.Success, string.Join(Environment.NewLine, result.Diagnostics));
        Assert.True(File.Exists(Path.Combine(_root, "python-generated", "sales.py")));
    }

    [Fact]
    public void Build_ContractReferencingManifest_ResolvesPathsFromManifest()
    {
        var configuration = Path.Combine(_root, "configuration");
        var contracts = Path.Combine(_root, "contracts");
        Directory.CreateDirectory(configuration);
        Directory.CreateDirectory(contracts);
        File.WriteAllText(Path.Combine(configuration, "project.yaml"), "version: 1\noutput: ../generated\ntarget: csharp\n");
        var contract = Path.Combine(contracts, "sales.yaml");
        File.WriteAllText(contract, "ontly: ../configuration/project.yaml\n" + Contract);

        var result = new ContractProject().Build(contract, Generators);

        Assert.True(result.Success, string.Join(Environment.NewLine, result.Diagnostics));
        Assert.True(File.Exists(Path.Combine(_root, "generated", "sales.g.cs")));
    }

    [Fact]
    public void Build_ReportsMissingManifest()
    {
        Directory.CreateDirectory(_root);
        var result = new ContractProject().Build(_root, Generators);
        Assert.False(result.Success);
        Assert.Contains(result.Diagnostics, item => item.Code == "BCP001");
    }

    private void CreateProject(string target)
    {
        Directory.CreateDirectory(Path.Combine(_root, "contracts"));
        File.WriteAllText(Path.Combine(_root, "ontly.yaml"), $"version: 1\nsource: contracts\noutput: generated\ntarget: {target}\n");
        File.WriteAllText(Path.Combine(_root, "contracts", "sales.contract.yaml"), Contract);
    }

    public void Dispose()
    {
        if (Directory.Exists(_root)) Directory.Delete(_root, true);
        GC.SuppressFinalize(this);
    }

    private const string Contract = """
        context: Sales
        namespace: Acme.Sales.Contracts
        scalars:
          CustomerId:
            base: guid
          CustomerName:
            base: string
            minLength: 1
        types:
          Customer:
            kind: model
            attributes:
              name: CustomerName
        interfaces:
          CustomerReader:
            operations:
              Get:
                input: CustomerId
                output: Customer
        """;
}
