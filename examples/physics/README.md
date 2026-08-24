# Physics — dimensional quantities

The smallest complete demonstration of Ontly's measurement system: dimensions, units, and quantities, targeting C#.

## What it shows

- `contracts/ontly.si.yaml` and `contracts/ontly.imperial.yaml` — the distributed catalogs (`ontly catalog si`, `ontly catalog imperial`), included rather than hand-written.
- `contracts/physics.contract.yaml` — two types (`Journey`, `WeatherReading`) built entirely from `quantities`, none from raw scalars.
- Affine unit conversion: Fahrenheit uses both `scale` and `offset`; SI and Imperial units share the same dimension without a second physical model.

## Run it

```shell
ontly build --project examples/physics
```

Generates `generated/physics.contract.g.cs` — a `readonly record struct` per quantity, generic over `INumber<TNumber>`, with `.From(value, unit)` / `.In(unit)` conversions checked against the unit's dimension vector at the call site.

See [SPEC.md](../../SPEC.md#quantities) for the full quantity/unit/dimension rules.
