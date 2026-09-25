# Architecture

## Projects

- `Ontly.Domain` (`netstandard2.0`): the contract model, YAML loading, include resolution, and validation. Target-agnostic — it knows nothing about C#, Python, or any other backend. Exposes `ICodeGenerator` as the seam a backend plugs into.
- `Ontly.CSharp` (`netstandard2.0`): the C# code generation backend, implementing `ICodeGenerator`.
- `Ontly.Python` (`netstandard2.0`): the Python code generation backend, implementing `ICodeGenerator`.
- `Ontly.Generators` (`netstandard2.0`): a Roslyn incremental source generator that compiles `*.contract.yaml` files into C# at build time. Packaged as a NuGet analyzer that bundles `Ontly.Domain`, `Ontly.CSharp`, and `YamlDotNet` under `analyzers/dotnet/cs`, so referencing the package alone is enough — no project reference required.
- `Ontly.Tool` (`net10.0`): the `ontly` Spectre-based global tool (`init`, `build`, `validate`, `catalog`) and the distributed YAML catalogs.
- `Ontly.Tests` (`net10.0`): compiler and project tests.

`src/Directory.Build.props` applies to all five: it stamps `InformationalVersion` with a fresh UTC build timestamp on every build (see [_rules.md](_rules.md)), without touching `<Version>` or the NuGet package identity. `scripts/repack-local.ps1` clears each package's own NuGet cache slot and repacks all five into the local feed in one pass — the standing answer to the cache-staleness problem the rule above describes.

## Pipeline

`manifest/configuration -> root contract -> include graph -> merge -> validation -> target generator -> output`.

Duplicate definitions and include cycles are errors. Quantities use an SI dimensional vector, while units convert through canonical scale and offset values. See [SPEC.md](SPEC.md) for the full rule set and diagnostic reference.

## Two ways to generate code

1. **Design-time (IDE), via `Ontly.Generators`.** Reference the NuGet package, list your contract files as `AdditionalFiles`, and the generator regenerates C# in memory on every build — nothing is written to disk. This is how the MES sample works.
2. **CLI, via `ontly build`.** Drives the same `Ontly.Domain` + backend pipeline from a project manifest (`ontly.yaml`), and writes files to disk. Used for Python targets, since Python has no build-time source generator equivalent.

Both paths go through the same `Ontly.Domain` validation — a contract that's invalid for one is invalid for the other.

## MES sample (`examples/mes/Ontly.Mes`)

The contract lives under `Contracts/`, split into three modules: `common.yaml` (shared base types), `measures.yaml` (physical dimensions/units/quantities — domain-agnostic, reusable), and `mes.contract.yaml` / `telemetry.yaml` (the MES-specific and telemetry-specific shapes, respectively). See [SPEC.md](SPEC.md#includes--modularization) for the include and fragment-naming rules that make this split work with the Roslyn generator.

The application service (`IMesApplication`, generated interface `ManufacturingExecutionService`) accepts and returns only generated contract types. Browser controls necessarily edit strings and numeric values, so small form adapters in `Forms/MesForms.cs` validate transport input and construct domain types before crossing the application boundary.

Work orders, downtime, and quality data are held in memory. Equipment telemetry (status, alarms, settings, production, performance) is published to an embedded MQTT broker rather than stored directly — the dashboard reads the current value from an MQTT last-value cache, not from a request/response call. See the MQTT and API sections of [ROADMAP.md](ROADMAP.md) for what's implemented.

### JSON wire format

Generated types have no built-in opinion about JSON — `System.Text.Json`'s default reflection serializes any scalar or quantity as a nested object (`{"value":"CELL-01"}`), because it only sees a struct with a property. That's the consuming application's decision to make, not the generator's, since a type shouldn't be coupled to one wire format. The sample makes it in `Realtime/`:

- `ScalarJsonConverterFactory` — every scalar has the identical shape (a non-generic value type, one `Value` property, a matching constructor), so one reflection-based factory serializes all of them as their bare value: `"CELL-01"`, not `{"value":"CELL-01"}`.
- `QuantityJsonConverterFactory` — quantities keep their unit, but compactly: a two-element array, `[341.65,"K"]`, using the canonical unit's symbol that `CSharpGenerator` now emits as a `CanonicalUnitSymbol` constant on every generated quantity. Reading only accepts that exact symbol; a mismatched unit is a `400`, not a silent misinterpretation. Accepting any of the quantity's *other* declared units on the wire would need full unit-name resolution against the generated `{Name}Units` class — not implemented; see [PENDING.md](PENDING.md).

Both converters share one `JsonSerializerOptions` instance (`Realtime/TelemetryJson.cs`), used identically by the HTTP API, MQTT publish, and MQTT ingest — the same drift risk that motivated the local-feed rules in [_rules.md](_rules.md) applies to JSON options just as much as to NuGet packages.
