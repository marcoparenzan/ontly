# Usage

## Object attributes

Object members use the language-neutral `attributes` keyword:

```yaml
types:
  Customer:
    kind: model
    attributes:
      id: CustomerId
      name: CustomerName
```

`attributes` is intentionally preferred over `fields` and `properties`: it does not imply C# fields, C# properties, Python implementation details, or database columns. The old `fields` keyword is rejected with diagnostic `BCS009` and must be renamed to `attributes`.

## Ready-to-use catalogs

```shell
ontly catalog scalars --output contracts/common
ontly catalog si --output contracts/common
ontly catalog imperial --output contracts/common
```

When `--output` is a directory, the command creates `ontly.scalars.yaml`, `ontly.si.yaml`, or `ontly.imperial.yaml`. Include them from contracts:

```yaml
includes:
  - common/ontly.si.yaml
  - common/ontly.imperial.yaml
context: Logistics
namespace: Acme.Logistics
types:
  Route:
    attributes:
      distance: LengthMeasure
      duration: DurationMeasure
```

## Quantities, dimensions, and units

```yaml
dimensions:
  Length: { length: 1 }
  Speed: { length: 1, time: -1 }
units:
  Metre: { symbol: m, dimension: Length, scale: 1, system: SI }
  Foot: { symbol: ft, dimension: Length, scale: 0.3048, system: Imperial }
quantities:
  Distance:
    dimension: Length
    canonicalUnit: Metre
    units: [Foot]
```

A dimension uses the powers of the seven SI bases: `length`, `mass`, `time`, `electricCurrent`, `temperature`, `amountOfSubstance`, and `luminousIntensity`. Every unit is converted to its canonical unit with `canonical = value * scale + offset`. This directly supports Imperial units and affine temperature scales; Fahrenheit uses both scale and offset.

Generated C# uses `INumber<TNumber>` and stores canonical values internally. Addition and subtraction are available between quantities of the same type; multiplication and division by a scalar are also supported. `InternationalSystemMeasureUnit` supports dimension multiplication and division. DTOs and models use `Quantity<double>` by default.

## Python samples

### Sales domain

```shell
ontly build --project examples/python-sales
python examples/python-sales/main.py
```

This sample demonstrates scalar value objects, immutable slotted dataclasses, attribute-name conversion from YAML camel case to Python snake case, a generated `CustomerService` protocol, and an asynchronous implementation.

### Physical measurements

```shell
ontly build --project examples/python-measures
python examples/python-measures/main.py
```

This sample converts miles to kilometres, miles per hour to metres per second, and Fahrenheit to Celsius and Kelvin. Generated modules require only the Python standard library.

## Commands

```text
ontly init [--project PATH] [--target csharp|python]
ontly catalog <scalars|si|imperial> [--output PATH]
ontly validate [--project PATH]
ontly build [--project PATH]
```

`--project` accepts either a directory or a contract file.

## Manifest and includes

```yaml
version: 1
source: contracts
output: generated
target: csharp
```

Includes are relative to the declaring file, recursive, and merged before validation. Cycles, missing files, and duplicate definitions are errors. A manifest may also be referenced with `ontly: ../project.yaml` or embedded under `ontly:`.

## Domain-first rule

An attribute such as `name: string` is forbidden. Declare `CustomerName` as a scalar and use `name: CustomerName`. Diagnostic `BCS100` reports exposed primitives; `BCS101` reports unknown domain types.
