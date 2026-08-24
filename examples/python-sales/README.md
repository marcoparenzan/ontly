# Python Sales

The Python backend's counterpart to [examples/sales](../sales): the same kind of contract, compiled to Python instead of C#.

## What it shows

- Scalar value objects as frozen, slotted dataclasses (`@dataclass(frozen=True, slots=True)`).
- Attribute-name conversion from the contract's camelCase to Python's snake_case.
- A generated `CustomerService` `Protocol` and an async implementation consuming it in `main.py`.

## Run it

```shell
ontly build --project examples/python-sales
python examples/python-sales/main.py
```

`ontly build` regenerates `generated/sales.py` from `contracts/sales.yaml` (which includes `contracts/common.yaml`); nothing under `generated/` is hand-edited.
