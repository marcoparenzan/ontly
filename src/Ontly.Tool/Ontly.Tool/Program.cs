using System.Reflection;
using Ontly.Domain;
using Ontly.CSharp;
using Ontly.Python;
using Ontly.Tool;
using Microsoft.Extensions.DependencyInjection;
using Spectre.Console.Cli;

var services = new ServiceCollection()
    .AddSingleton<ContractProject>()
    .AddSingleton<CatalogProvider>()
    .AddSingleton<IReadOnlyDictionary<GenerationTarget, ICodeGenerator>>(new Dictionary<GenerationTarget, ICodeGenerator>
    {
        [GenerationTarget.CSharp] = new CSharpGenerator(),
        [GenerationTarget.Python] = new PythonGenerator(),
    });
var app = new CommandApp(new TypeRegistrar(services));
app.Configure(config =>
{
    config.SetApplicationName("ontly");
    // InformationalVersion carries "0.1.0+2026-09-17T14:32:00Z" (see Directory.Build.props) -
    // the build timestamp, not just the package version, so staleness is visible at a glance
    // without needing a version bump.
    config.SetApplicationVersion(Assembly.GetExecutingAssembly().GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
        ?? Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "0.0.0");
    config.AddCommand<InitCommand>("init").WithDescription("Create a manifest and contracts directory.");
    config.AddCommand<CatalogCommand>("catalog").WithDescription("Copy a distributed YAML catalog: scalars, si, or imperial.");
    config.AddCommand<BuildCommand>("build").WithDescription("Validate and generate a project or contract.");
    config.AddCommand<ValidateCommand>("validate").WithDescription("Validate a project or contract without generating files.");
});
return app.Run(args);
