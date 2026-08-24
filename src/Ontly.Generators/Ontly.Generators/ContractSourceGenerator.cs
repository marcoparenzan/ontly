using System.Text;
using Ontly.Domain;
using Ontly.CSharp;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace Ontly.Generators;

[Generator(LanguageNames.CSharp)]
public sealed class ContractSourceGenerator : IIncrementalGenerator
{
    private static readonly DiagnosticDescriptor ContractError = new(
        "ONT001", "Ontly contract error", "{0}: {1}", "Ontly",
        DiagnosticSeverity.Error, isEnabledByDefault: true);

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var contracts = context.AdditionalTextsProvider
            .Where(static file => file.Path.EndsWith(".contract.yaml", StringComparison.OrdinalIgnoreCase))
            .Select(static (file, cancellationToken) => (file.Path, Text: file.GetText(cancellationToken)));

        context.RegisterSourceOutput(contracts, static (productionContext, contract) => Generate(productionContext, contract.Path, contract.Text));
    }

    private static void Generate(SourceProductionContext context, string path, SourceText? text)
    {
        if (text is null) return;

        var resolution = new ContractLoader().Load(path, text.ToString());
        if (!resolution.Success)
        {
            Report(context, path, resolution.Diagnostics);
            return;
        }

        var result = new ContractCompiler().Compile(resolution.Document!, new CSharpGenerator());
        if (!result.Success)
        {
            Report(context, path, result.Diagnostics);
            return;
        }

        var hintName = Path.GetFileNameWithoutExtension(path) + ".g.cs";
        context.AddSource(hintName, SourceText.From(result.Code!, Encoding.UTF8));
    }

    private static void Report(SourceProductionContext context, string path, IEnumerable<ContractDiagnostic> diagnostics)
    {
        foreach (var diagnostic in diagnostics)
            context.ReportDiagnostic(Diagnostic.Create(ContractError, Location.None, Path.GetFileName(path), diagnostic.Message));
    }
}
