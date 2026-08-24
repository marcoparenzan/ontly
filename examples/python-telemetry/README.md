# Python Telemetry

A standalone, self-contained copy of the same domain the [MES sample](../mes/Ontly.Mes)'s telemetry uses — equipment status, alarms, settings, production and performance readings, all carrying real physical quantities — compiled to Python and covered by a real `pytest` suite instead of a UI.

## What it shows

- The same three-module contract split as the MES sample: `contracts/common.yaml` (shared base types), `contracts/measures.yaml` (dimensions/units/quantities — reusable, not telemetry-specific), `contracts/telemetry.yaml` (the telemetry-specific scalars, payload types, and a `TelemetryIngestService` interface).
- `test_telemetry.py` — scalar constraint violations raise `ValueError`; a quantity's `.in_unit(...)` rejects a unit from the wrong dimension; generated records are frozen (`dataclasses.FrozenInstanceError` on mutation); the generated `Protocol`'s async method shapes are inspectable at runtime.

## Run it

```shell
ontly build --project examples/python-telemetry
python examples/python-telemetry/main.py

pip install pytest
pytest examples/python-telemetry
```
