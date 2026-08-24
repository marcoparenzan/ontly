# Sales — the minimal contract

The smallest complete Ontly contract: one included fragment, two scalars, one model, one interface. Start here if you've never used Ontly before.

## What it shows

- `contracts/common.yaml` — a fragment with no `context`/`namespace` of its own, included by the root contract (see [SPEC.md](../../SPEC.md#includes--modularization) for why fragments stay bare).
- `contracts/sales.contract.yaml` — `Customer` (`kind: model`) and `CreateCustomer` (`kind: dto`), and a `CustomerService` interface with one operation.
- The domain-first rule in its plainest form: `CustomerName` wraps `string` with `minLength`/`maxLength`; nothing in the contract is a bare primitive.

## Run it

```shell
ontly build --project examples/sales
```

Generates `generated/sales.contract.g.cs`.
