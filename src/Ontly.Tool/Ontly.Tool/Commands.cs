using System.ComponentModel;
using Ontly.Domain;
using Spectre.Console;
using Spectre.Console.Cli;

namespace Ontly.Tool;

public class ProjectSettings : CommandSettings
{
    [CommandOption("-p|--project <PATH>")]
    [Description("Directory containing ontly.yaml, or a contract file.")]
    [DefaultValue(".")]
    public string ProjectPath { get; init; } = ".";
}

public sealed class InitSettings : ProjectSettings
{
    [CommandOption("-t|--target <TARGET>")]
    [Description("Generation target: csharp or python.")]
    [DefaultValue("csharp")]
    public string Target { get; init; } = "csharp";
}

public sealed class CatalogSettings : CommandSettings
{
    [CommandArgument(0, "<NAME>")]
    [Description("Catalog name: scalars, si, or imperial.")]
    public string Name { get; init; } = "";

    [CommandOption("-o|--output <PATH>")]
    [Description("Output file or directory.")]
    [DefaultValue(".")]
    public string Output { get; init; } = ".";
}

public sealed class InitCommand : Command<InitSettings>
{
    protected override int Execute(CommandContext context, InitSettings settings, CancellationToken cancellationToken)
    {
        try
        {
            var target = ContractProject.ParseTarget(settings.Target); var root = Path.GetFullPath(settings.ProjectPath); Directory.CreateDirectory(root);
            var manifest = Path.Combine(root, ContractProject.DefaultManifestName);
            if (File.Exists(manifest)) { AnsiConsole.MarkupLine($"[red]Manifest already exists:[/] {Markup.Escape(manifest)}"); return 1; }
            Directory.CreateDirectory(Path.Combine(root, "contracts"));
            File.WriteAllText(manifest, $"version: 1\nsource: contracts\noutput: generated\ntarget: {(target == GenerationTarget.CSharp ? "csharp" : "python")}\n");
            AnsiConsole.MarkupLine($"[green]Created:[/] {Markup.Escape(manifest)}"); return 0;
        }
        catch (Exception exception) { AnsiConsole.MarkupLine($"[red]Error:[/] {Markup.Escape(exception.Message)}"); return 1; }
    }
}

public sealed class CatalogCommand(CatalogProvider catalogs) : Command<CatalogSettings>
{
    protected override int Execute(CommandContext context, CatalogSettings settings, CancellationToken cancellationToken)
    {
        try
        {
            var output = Path.GetFullPath(settings.Output);
            if (Path.GetExtension(output).Length == 0) output = Path.Combine(output, $"ontly.{settings.Name.ToLowerInvariant()}.yaml");
            Directory.CreateDirectory(Path.GetDirectoryName(output)!);
            File.Copy(catalogs.GetPath(settings.Name), output, overwrite: true);
            AnsiConsole.MarkupLine($"[green]Catalog copied:[/] {Markup.Escape(output)}"); return 0;
        }
        catch (Exception exception) { AnsiConsole.MarkupLine($"[red]Error:[/] {Markup.Escape(exception.Message)}"); return 1; }
    }
}

public sealed class BuildCommand(ContractProject project, IReadOnlyDictionary<GenerationTarget, ICodeGenerator> generators) : Command<ProjectSettings>
{
    protected override int Execute(CommandContext context, ProjectSettings settings, CancellationToken cancellationToken) => Run(project, generators, settings, true);
    internal static int Run(ContractProject project, IReadOnlyDictionary<GenerationTarget, ICodeGenerator> generators, ProjectSettings settings, bool writeFiles)
    {
        var result = project.Build(settings.ProjectPath, generators, writeFiles);
        foreach (var diagnostic in result.Diagnostics) AnsiConsole.MarkupLine($"[red]{diagnostic.Code}:[/] {Markup.Escape(diagnostic.Message)}");
        if (!result.Success) return 1;
        foreach (var item in result.Items) AnsiConsole.MarkupLine(writeFiles ? $"[green]Generated:[/] {Markup.Escape(item.OutputPath)}" : $"[green]Valid:[/] {Markup.Escape(item.SourcePath)}");
        return 0;
    }
}

public sealed class ValidateCommand(ContractProject project, IReadOnlyDictionary<GenerationTarget, ICodeGenerator> generators) : Command<ProjectSettings>
{
    protected override int Execute(CommandContext context, ProjectSettings settings, CancellationToken cancellationToken) => BuildCommand.Run(project, generators, settings, false);
}
