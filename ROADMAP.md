# Roadmap

## Completed

- Independent `netstandard2.0` domain model (`Ontly.Domain`), separate C#/Python backends (`Ontly.CSharp`, `Ontly.Python`), and a `.NET` global tool (`Ontly.Tool`).
- Physical `scalars`, `si`, and `imperial` YAML catalogs distributed with the executable.
- Physical dimensions represented by the seven SI base exponents.
- SI/Imperial conversions and generic C# quantities using `INumber<TNumber>`.
- C# and Python targets, flexible manifests, and recursive includes.
- A Roslyn incremental source generator (`Ontly.Generators`), packaged as a self-contained NuGet analyzer — no project reference needed to regenerate code at build time.
- Interactive Blazor MES sample with Ontly-modeled work orders, production, downtime, quality, and equipment telemetry (with real units of measure) workflows.
- Modularized MES contract: shared base types, a domain-agnostic physical-measures module, and MES/telemetry-specific modules, composed via `includes`.
- Tested in-memory MES application service using generated contracts at every boundary.
- Embedded MQTT broker; telemetry values reach the dashboard as an MQTT last-value cache, not a request/response call.
- HTTP API surface over the MES application boundary, documented with OpenAPI and Scalar.
- Ergonomic JSON wire format for generated types: scalars as bare values, quantities as compact `[value, "unit"]` pairs tagged with the canonical unit — not the default reflection-based `{"value": ...}` shape. See [ARCHITECTURE.md](ARCHITECTURE.md#json-wire-format).
- A globally-installed `ontly` CLI that reports its own real version and build timestamp (`0.1.0+2026-09-17T08:47:30Z`, via `src/Directory.Build.props`), not a hand-maintained string — see [_rules.md](_rules.md).

## Planned

- Accepting a quantity's non-canonical units on the wire (not just the canonical one), which needs unit-name resolution against the generated `{Name}Units` class. See [PENDING.md](PENDING.md).
- Declarative quantity algebra such as `Length / Time -> Speed`.
- Logarithmic units and non-affine conversions.
- IDE diagnostics with line and column information, plus a published NuGet feed.
- Extended scientific catalogs verified against official standards.
- Enums, unions, optionality, and compatibility checks.
- Additional code generation targets beyond C# and Python (`ICodeGenerator` is the intended seam).
- OPC UA information model interop, given how closely its `EUInformation` engineering-unit model maps to Ontly's `dimensions`/`units`/`quantities`.

## Open questions, not commitments

- Whether the ubiquitous language a contract expresses should extend to behavior — functions, invariants, transitions — not just structure. See [VISION.md](VISION.md#open-directions).

## Out of scope for now

- Production-ready MES scheduling and regulatory compliance.
- Full behavioral/executable semantics in the contract format.
