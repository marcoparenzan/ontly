# Pending points

Known, unresolved gaps found while building — not aspirational features (those live in [ROADMAP.md](ROADMAP.md)). Each entry says what's wrong, why it hasn't been fixed, and where it lives.

## 1. A JSON-binding-level rejection returns an empty `400` body

**Where:** `examples/mes/Ontly.Mes` HTTP API.

When a domain constructor rejects a value *during JSON deserialization* — a `ScalarJsonConverterFactory`/`QuantityJsonConverterFactory` read failing because the input was out of range or tagged with the wrong unit — the framework's own request-body-binding turns that into a clean `400`, but with an **empty body**. Tried `builder.Services.AddProblemDetails()` expecting it to populate a `ProblemDetails` body for this path automatically; it didn't. The `400` is still correct and safe (no `500`, no leaked exception detail) — it's just less informative than the `{"error": "..."}` body an `ArgumentException` thrown *outside* JSON binding gets from the middleware in `Program.cs`.

Not chased further because it's a DX nicety, not a correctness bug, and fixing it means understanding exactly which ASP.NET Core extensibility point intercepts a `JsonException` thrown from inside a custom `JsonConverter` during minimal API parameter binding — worth a focused pass on its own, not a five-minute fix.

## 2. Quantities only accept their canonical unit on the wire

**Where:** `examples/mes/Ontly.Mes/Realtime/QuantityJsonConverterFactory.cs`.

Reading `[300, "C"]` for a `TemperatureMeasure` whose canonical unit is Kelvin is rejected — not converted. The converter only knows the quantity's `CanonicalUnitSymbol` constant; it has no way to resolve an arbitrary unit name (`"C"`) back to a `MeasureUnit<TNumber>` without reflecting into the generated `{Name}Units` static class, finding the method matching that symbol, and invoking it generically. That's a real, boundable feature — not a design dead end — just not built yet. Until then: publishers must always send the canonical unit.

## Resolved, not pending

The NuGet package cache and `dotnet tool update` not noticing a content change at an unchanged version bit this session more than once — but it's a `dotnet`/NuGet tooling limitation, not something in Ontly's own control, and it now has a standing, scripted answer (`scripts/repack-local.ps1`, plus a build timestamp on every `InformationalVersion` so staleness is visible even without clearing anything). See [_rules.md](_rules.md#local-package-iteration-clear-the-cache-every-time) and [_rules.md](_rules.md#every-published-build-carries-its-own-version-and-timestamp) rather than treating it as open here.
