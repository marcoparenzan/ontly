# The Ontly Contract Format

*Format reference — v1*

A YAML dialect for domain-first contracts. You describe scalars, composite types, interfaces, and physical quantities once; Ontly validates the graph and compiles it to C# and Python, so both sides of a boundary share the same rules by construction.

> **The one rule everything else serves:** no primitive crosses an application boundary. A `string` or `int` in an attribute or operation is always a compile error — you name a domain type instead, even if that type is a single wrapped value.

## Contents

- [Overview](#overview)
- [Document anatomy](#document-anatomy)
- [Primitive palette](#primitive-palette)
- [Scalars](#scalars)
- [Composite types](#composite-types)
- [Interfaces](#interfaces)
- [Dimensions](#dimensions)
- [Units](#units)
- [Quantities](#quantities)
- [Includes & modularization](#includes--modularization)
- [Manifest & CLI](#manifest--cli)
- [Diagnostics reference](#diagnostics-reference)
- [Known gaps](#known-gaps)

## Overview

A contract file is one YAML document made of up to nine top-level keys. Two are metadata, six declare things, one wires other files in:

| Key | Holds |
|---|---|
| `context` | The bounded context name. Required on the root file. |
| `namespace` | Target namespace / module. Required on the root file. |
| `includes` | Other YAML files to merge in before this one. See [Includes](#includes--modularization). |
| `scalars` | Named wrappers over a primitive, with constraints. |
| `dimensions` | SI dimension vectors (Length, Mass, Time…) for physical quantities. |
| `units` | Named units of measure, each tied to a dimension. |
| `quantities` | A dimension plus its canonical and convertible units — a generic measure type. |
| `types` | Composite records: DTOs and models built from scalars, quantities, and other types. |
| `interfaces` | Service contracts — named operations with a typed input and output. |

Every one of these is optional except `context` and `namespace` on the file that anchors the graph — the file you actually hand to the compiler. Everything it `includes` can leave both blank.

This document specifies the format itself — the part that doesn't change per target. C# (`Ontly.CSharp`) and Python (`Ontly.Python`) are the two backends that exist today; a target is a package implementing `ICodeGenerator` against the same validated model, so the tables below (type mappings, generated shapes) describe today's two, not a ceiling.

## Document anatomy

A minimal, complete contract — one scalar, one type, one operation.

```yaml
context: Sales
namespace: Acme.Sales.Contracts

scalars:
  CustomerId:
    base: guid
  CustomerName:
    base: string
    minLength: 1
    maxLength: 100

types:
  Customer:
    kind: model
    attributes:
      id: CustomerId
      name: CustomerName

interfaces:
  CustomerReader:
    operations:
      Get:
        input: CustomerId
        output: Customer
```

Compiling this with target `csharp` produces two readonly record structs (`CustomerId`, `CustomerName`) with their constraints as guard clauses in the constructor, a `sealed record Customer(CustomerId Id, CustomerName Name)`, and an interface with one `Task<Customer> GetAsync(CustomerId input, CancellationToken cancellationToken = default)` method.

## Primitive palette

The built-in base types a `scalar` can wrap. This is the complete set — there is no way to reference one directly from an attribute or operation; see [Scalars](#scalars).

| `base` value(s) | C# field type | Python field type |
|---|---|---|
| `string` | string | str |
| `int`, `integer` | int | int |
| `long` | long | int |
| `short` | short | int |
| `byte` | byte | int |
| `decimal` | decimal | Decimal |
| `double` | double | float |
| `float` | float | float |
| `bool`, `boolean` | bool | bool |
| `guid`, `uuid` | Guid | UUID |
| `datetime` | DateTime | datetime |
| `date` | DateTime | date |

Matching is case-insensitive. Anything else in `base` fails with `BCS004`.

## Scalars

A scalar names one primitive and, optionally, the constraints that make an invalid value unrepresentable.

| Field | Applies to | Meaning |
|---|---|---|
| `base` (required) | — | One value from the [primitive palette](#primitive-palette). |
| `min` / `max` | numeric bases | Whole-number inclusive bounds. **Both are typed as integers in the schema** — a fractional bound like `0.5` cannot be expressed, even on a `double` scalar. |
| `minLength` / `maxLength` | string base | Inclusive length bounds, checked in the constructor. |
| `pattern` | string base, **C# only** | A regular expression checked with `Regex.IsMatch`. Not enforced by the Python backend — see [Known gaps](#known-gaps). |

```yaml
DowntimeMinutes:
  base: int
  min: 1
```

```csharp
public DowntimeMinutes(int value)
{
    if (value < 1)
        throw new ArgumentOutOfRangeException(nameof(value));
    Value = value;
}
```

**Rules**

- A scalar with no constraints at all is legal — it is simply a distinct, named wrapper around a primitive.
- `min` greater than `max` is rejected: `BCS005`.
- `minLength` greater than `maxLength` is rejected: `BCS006`.
- A scalar name colliding with a `types` name is rejected: `BCS008`. A scalar colliding with a *quantity* name is not checked — see [Known gaps](#known-gaps).

## Composite types

A `types` entry is a record made of named attributes, each pointing at a scalar, a quantity, or another type.

| Field | Meaning |
|---|---|
| `kind` (required) | `dto` or `model` — anything else fails `BCS007`. Purely a semantic label today: both compile to an identical record. Use it to say what the shape *means* — a transient message versus a persisted entity. |
| `attributes` (required) | A map of `name: TypeReference`. Order in the file is preserved in the generated constructor. |

**Type references** — an attribute value is one of:

- **A scalar or type name** — used as-is.
- **A quantity name** — expands to a generic instantiation. See [Quantities](#quantities).
- **`list<X>`** — a homogeneous collection. Compiles to `IReadOnlyList<X>` in C#, `tuple[X, ...]` in Python.

> **Never a bare primitive.** `attributes: { name: string }` is rejected with `BCS100` — the parser sees `string` is a primitive, not a declared domain type, and refuses. An unknown identifier that isn't a primitive either fails with `BCS101`.

**The deprecated `fields` keyword** — earlier contracts used `fields:` where current ones use `attributes:`. The parser still recognizes the old key so it can tell you to change it — any type still using it fails with `BCS009`. It is not a silent alias.

## Interfaces

An interface is a named group of operations. Each operation has exactly one input and one output, both domain types.

```yaml
interfaces:
  ManufacturingExecutionService:
    operations:
      ReportProduction:
        input: ProductionReport
        output: WorkOrder
```

```csharp
Task<WorkOrder> ReportProductionAsync(
    ProductionReport input,
    CancellationToken cancellationToken = default);
```

```python
class ManufacturingExecutionService(Protocol):
    async def report_production(
        self, input: ProductionReport
    ) -> WorkOrder: ...
```

`input` and `output` follow the same reference rules as attributes — bare primitives are rejected the same way (`BCS100` / `BCS101`). Operation names are converted to PascalCase (C#, with an `Async` suffix) and snake_case (Python) automatically.

## Dimensions

A dimension is a vector of seven integer exponents over the SI base quantities: Length, Mass, Time, Electric current, Temperature, Amount of substance, Luminous intensity. Every unit and quantity is anchored to one.

```yaml
dimensions:
  Speed: { length: 1, time: -1 }
  Acceleration: { length: 1, time: -2 }
```

Every key is optional and defaults to `0`. Two dimensions are compared by their full seven-number vector, not by name — this is what lets the compiler catch a quantity built on the wrong physical basis.

`Speed = length¹ · time⁻¹`

## Units

A unit is a named, affine conversion into its dimension's canonical scale: `canonical = value × scale + offset`.

| Field | Meaning |
|---|---|
| `symbol` (display only) | Free text, e.g. `°C`, `m/min`. Not validated, not used in conversion math. |
| `dimension` (required) | Must name a declared dimension: `BCM001` otherwise. |
| `scale` (required) | Must be finite and non-zero: `BCM002` otherwise. |
| `offset` (default 0) | Added after scaling. This is what lets Celsius (scale 1, offset 273.15) share a dimension with Kelvin (scale 1, offset 0). |
| `system` (default `"SI"`) | Free text, informational only — not a fixed enum. |

```yaml
units:
  Kelvin:  { symbol: K,  dimension: Temperature, scale: 1 }
  Celsius: { symbol: °C, dimension: Temperature, scale: 1, offset: 273.15 }
```

## Quantities

A quantity pairs a dimension with a canonical unit and, optionally, a set of other units it can convert to and from. Used as an attribute reference, it becomes a full measure type — value plus dimension, never a bare number.

| Field | Meaning |
|---|---|
| `dimension` (required) | Must be declared: `BCM003` otherwise. |
| `canonicalUnit` (required) | Must be a declared unit whose own dimension matches this quantity's: `BCM004` if unknown, `BCM005` if the dimension doesn't match. |
| `units` (optional) | Extra convertible units, beyond the canonical one. Each is checked the same way: `BCM006` unknown, `BCM007` wrong dimension. |

```yaml
quantities:
  TemperatureMeasure:
    dimension: Temperature
    canonicalUnit: Kelvin
    units: [Celsius]
```

**Referencing a quantity** — a type attribute that names a quantity is rewritten differently per target:

```yaml
EquipmentStatusTelemetry:
  kind: dto
  attributes:
    temperature: TemperatureMeasure
```

```csharp
public sealed record EquipmentStatusTelemetry(
    TemperatureMeasure<double> Temperature);
```

In C#, the quantity compiles to `readonly record struct Name<TNumber> where TNumber : INumber<TNumber>`, carrying its own `Dimension` as a static seven-vector and a `CanonicalUnitSymbol` string constant (the `symbol` of `canonicalUnit`, for consumers that need to label a value without re-deriving it). `.From(value, unit)` and `.In(unit)` throw `ArgumentException` if the supplied `MeasureUnit<TNumber>`'s vector doesn't match — dimensional safety is enforced by the type system, at the call site, every time.

> None of this says anything about how a quantity is serialized to JSON, XML, or any other wire format — that's a property of the consuming application, not the contract or the generated type. The MES sample's own choice (a compact `[value, "unit"]` pair) is documented in [ARCHITECTURE.md](ARCHITECTURE.md#json-wire-format), not here.

In Python the same quantity compiles to a plain `@dataclass(frozen=True, slots=True)` holding one `float`. `.from_unit(value, "Celsius")` and `.in_unit("Celsius")` look the unit up by *name* in a shared `_UNITS` dict and compare its recorded dimension *name* to the quantity's — a string equality check, not a vector comparison. It catches the same mistakes in a given contract, but two independently-named dimensions that happen to share a vector (say, Torque and Energy, both `length² · mass · time⁻²`) are indistinguishable to C# and distinguishable to Python. Pick the backend accordingly if that matters to you.

## Includes & modularization

One contract can pull others in, to split a large domain into files that build cleanly on their own.

```yaml
includes:
  - common.yaml
  - telemetry.yaml
```

**Resolution rules**

- Each path is resolved **relative to the file declaring the include**, not the root — a fragment three includes deep can still reach its own siblings with a plain relative path.
- Includes are recursive: a fragment can include other fragments.
- A cycle — file A includes B includes A — fails with `BCI001` at the point the cycle closes.
- An include path that doesn't resolve to a file fails with `BCI002`; a blank entry in the list fails with `BCI003`.
- The same file reached twice through different paths — a diamond — is loaded once and silently deduplicated. It is *not* an error.
- The same *definition name* declared independently in two different files *is* an error, always: `BCI004`, regardless of whether the two files agree.

**Context and namespace** — only the root file's `context` and `namespace` end up in the compiled output, and the root's values always win, unconditionally. Included files should normally leave both blank. If a fragment *does* set a context, it only has to agree with whatever other fragments have already set — a mismatch between two fragments fails with `BCI005`; a mismatch against the root does not, because the root is applied last and never checked.

**A convention worth keeping** — when contracts are compiled by Ontly's Roslyn source generator (design-time, inside the IDE build), it discovers root contracts by filename suffix: any `AdditionalFiles` item ending in `.contract.yaml` is treated as a compilation root and validated on its own — which would fail immediately, since fragments have no `context`/`namespace`. Name fragments *without* that suffix (`common.yaml`, not `common.contract.yaml`) and only the true root as `*.contract.yaml`. List every file — root and fragments — as an `AdditionalFiles` item regardless, so an edit to a fragment alone still triggers regeneration.

## Manifest & CLI

Outside the IDE, the `ontly` CLI drives compilation from a small project manifest.

```yaml
# ontly.yaml
version: 1
source: Contracts/mes.contract.yaml   # a file, or a directory to scan
output: Contracts                     # where generated files land
target: csharp                        # csharp | python (aliases: c#, cs, py)
```

A manifest can also live embedded inside a contract file, under a top-level `ontly:` key — either a path string pointing at an external manifest, or an inline mapping with the same four fields. This is how a single contract file can be self-building without a sibling manifest.

| Command | Does |
|---|---|
| `ontly init -t csharp` | Scaffolds a manifest and an empty `contracts/` directory. |
| `ontly build` | Validates and writes generated files (`.g.cs` or `.py`, per target). |
| `ontly validate` | Same checks as `build`, writes nothing. |
| `ontly catalog si` | Copies a distributed unit catalog (`scalars`, `si`, or `imperial`) to include from. |

## Diagnostics reference

Every rule above reports through one of four families. All are blocking — a contract with any diagnostic does not compile.

**Structure & types**

| Code | Trigger |
|---|---|
| `BCS001` | The YAML itself doesn't parse. |
| `BCS002` | Missing `context`. |
| `BCS003` | Missing `namespace`. |
| `BCS004` | A scalar's `base` isn't in the primitive palette. |
| `BCS005` | A scalar's `min` exceeds its `max`. |
| `BCS006` | A scalar's `minLength` exceeds its `maxLength`. |
| `BCS007` | A type's `kind` isn't `dto` or `model`. |
| `BCS008` | A scalar or quantity name collides with a type name. |
| `BCS009` | A type still uses the deprecated `fields` keyword. |
| `BCS100` | An attribute or operation references a bare primitive. |
| `BCS101` | An attribute or operation references an undeclared name. |

**Measures & units**

| Code | Trigger |
|---|---|
| `BCM001` | A unit's `dimension` is undeclared. |
| `BCM002` | A unit's `scale` is zero, infinite, or NaN. |
| `BCM003` | A quantity's `dimension` is undeclared. |
| `BCM004` | A quantity's `canonicalUnit` is undeclared. |
| `BCM005` | A quantity's `canonicalUnit` has the wrong dimension. |
| `BCM006` | An extra unit in `units:` is undeclared. |
| `BCM007` | An extra unit in `units:` has the wrong dimension. |

**Includes**

| Code | Trigger |
|---|---|
| `BCI001` | Include cycle. |
| `BCI002` | Included file not found. |
| `BCI003` | Blank entry in `includes:`. |
| `BCI004` | Same definition name declared in two different files. |
| `BCI005` | Two included fragments disagree on `context`. |

**Project & manifest**

| Code | Trigger |
|---|---|
| `BCP001` | Uncaught error while resolving a project (bad path, malformed manifest, …). |
| `BCP002` | No YAML contracts found under `source`. |
| `BCP003` | Every discovered file is included by another — no root to build from. |

**Generator diagnostics**

| Code | Trigger |
|---|---|
| `ONT001` | The Roslyn source generator caught a structural or measures diagnostic while compiling a `*.contract.yaml` file at build time — wraps any of the codes above with the file name. |

## Known gaps

Read from the current implementation, not aspirational — things the format allows that you probably shouldn't rely on.

- **Fractional bounds aren't representable.** `min`/`max` are typed as integers in the schema, even for a `double` or `decimal` scalar. `min: 0.5` simply won't parse as intended.
- **`pattern` is C#-only.** The Python backend emits length and range checks but never a regex check, even when `pattern` is set.
- **Scalar/quantity name collisions aren't checked.** `BCS008` only compares scalars and quantities against *type* names — a scalar and a quantity sharing a name pass validation, then generate two same-named symbols. C# usually tolerates it (different arity); Python's second class definition silently shadows the first at module scope.
- **`kind` is unenforced at the model level.** `dto` and `model` compile identically today — no identity field is required on a `model`, no immutability distinction is made. It documents intent only.

---

*Reflects the compiler as implemented — `ContractLoader`, `ContractCompiler`, `CSharpGenerator`, and `PythonGenerator` in `Ontly.Domain` / `Ontly.CSharp` / `Ontly.Python`.*
