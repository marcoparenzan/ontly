# Python Measures

The Python backend's counterpart to [examples/physics](../physics): the same dimensional-quantity model, compiled to Python instead of C#.

## What it shows

- Quantities as plain `float`-backed dataclasses with `.from_unit(value, "UnitName")` / `.in_unit("UnitName")`, looked up by name against a shared `_UNITS` table.
- The same SI/Imperial conversions as the C# sample — miles to kilometres, miles per hour to metres per second, Fahrenheit to Celsius and Kelvin.
- The one real difference from the C# backend: dimension compatibility here is a **string comparison** against the unit's recorded dimension name, not a checked seven-exponent vector. See [SPEC.md](../../SPEC.md#quantities) for why that matters and when it doesn't.

## Run it

```shell
ontly build --project examples/python-measures
python examples/python-measures/main.py
```

Generated modules require only the Python standard library.
