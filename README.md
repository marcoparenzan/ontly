# Ontly

Ontly is a **domain-first** YAML contract compiler for C# and Python. You describe scalars, composite types, interfaces, and physical quantities once; Ontly validates the graph and compiles it to strongly typed C# and Python, so both sides of a boundary share the same rules by construction. See [VISION.md](VISION.md) for why, and [SPEC.md](SPEC.md) for the full format reference.

## Distributed catalogs

Catalogs are YAML files installed alongside the executable under `Catalogs/`: `scalars.yaml`, `si.yaml`, and `imperial.yaml`.

```shell
ontly catalog si --output ./contracts/common
ontly catalog imperial --output ./contracts/common
```

## Install the CLI

```shell
dotnet pack src/Ontly.Tool/Ontly.Tool -c Release -o artifacts
dotnet tool install --global --add-source artifacts Ontly.Tool --version 0.1.0
```

## Build and test

```shell
dotnet build src/Ontly.slnx
dotnet test src/Ontly.slnx
```

## Blazor MES demo

The interactive MES sample demonstrates that work orders, production reports, downtime events, quality inspections, equipment telemetry, and service signatures all cross the application boundary as Ontly-generated domain types — including physical quantities (temperature, line speed, vibration) with real units of measure.

The sample consumes Ontly's Roslyn source generator as an ordinary NuGet package (`Ontly.Generators`), not a project reference — it regenerates C# from `Contracts/*.yaml` on every build.

```shell
dotnet run --project examples/mes/Ontly.Mes
```

Open the URL printed by ASP.NET Core.

## More examples

Each example under [examples/](examples/) is self-contained with its own README — the smallest complete contract, dimensional quantities, the Python backend, and a telemetry domain with a real test suite. See [examples/README.md](examples/README.md) for the full list.

## Further reading

- [Vision](VISION.md) — what Ontly is for, and why the format is shaped the way it is
- [Spec](SPEC.md) — the full contract format reference
- [Usage](USAGE.md)
- [Architecture](ARCHITECTURE.md)
- [Philosophy](PHILOSOPHY.md)
- [Roadmap](ROADMAP.md)
