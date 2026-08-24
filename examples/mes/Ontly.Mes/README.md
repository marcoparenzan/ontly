# MES — manufacturing execution system

The largest sample: an interactive Blazor Server MES whose entire domain — work orders, production, downtime, quality, and equipment telemetry — is generated from `Contracts/*.yaml`, with no primitive crossing the application boundary anywhere: not in the UI forms, not in the HTTP API, not on the wire to MQTT.

## Contract

`Contracts/` is split into three modules composed via `includes` (see [SPEC.md](../../../SPEC.md#includes--modularization)):

| File | Holds |
|---|---|
| `common.yaml` | Shared base types (`WorkCenterCode`, `EventTimestamp`, `ProductionQuantity`) |
| `measures.yaml` | Physical dimensions/units/quantities — domain-agnostic, not MES-specific |
| `mes.contract.yaml` | The root: work orders, downtime, quality, and the `ManufacturingExecutionService` interface |
| `telemetry.yaml` | Equipment status, alarms, setpoints, production and performance readings |

The C# in `obj/` at build time is never written to disk in `Contracts/` itself — it's generated in memory by the `Ontly.Generators` NuGet package (referenced normally, like any other package; see [ARCHITECTURE.md](../../../ARCHITECTURE.md)).

## Telemetry arrives over MQTT, not a method call

`Realtime/` hosts an embedded MQTT broker (MQTTnet) on port 1883. The five telemetry operations on `IMesApplication` (`ReportEquipmentStatus`, `RaiseEquipmentAlarm`, `UpdateEquipmentSettings`, `ReportProductionTelemetry`, `ReportPerformanceTelemetry`) don't store anything — they publish a retained message onto the broker. A broker-side interception hook (`MqttBrokerHostedService`) feeds every message, from any publisher, into `TelemetryLastValueStore` — a last-value-per-work-center cache, plus a short alarm log. The dashboard reads only from that store. A real MQTT client on the same network, publishing to `ontly/mes/{workCenter}/{status|alarm|settings|production|performance}`, is indistinguishable from the app's own forms or API.

## HTTP API

`Api/MesApiEndpoints.cs` exposes the same `IMesApplication` boundary over HTTP — `/api/work-orders`, `/api/inspections`, `/api/telemetry/*` — documented live with OpenAPI + [Scalar](https://scalar.com) at `/scalar/v1`. Every request/response body is a generated contract type; a malformed body is rejected the same way a Blazor form's invalid input is (a domain-type constructor throwing `ArgumentException`, translated to a clean `400`).

## Seed data

Demo data lives in `Data/*.yaml`, not compiled into the app. `SeedDataHostedService` loads it at startup and calls the same `IMesApplication` methods a form or the API would — telemetry seed data really does travel through MQTT once, exactly like a live reading would.

## Styling

Tailwind CSS via the CDN build (`Components/App.razor`) — no Node.js toolchain in this sample. Component classes (`.metric`, `.panel`, `.telemetry-form-card`, ...) are Tailwind `@apply` compositions in an inline `<style type="text/tailwindcss">` block, not hand-rolled CSS; page markup references them like any utility class.

## Run it

```shell
dotnet run --project examples/mes/Ontly.Mes
```

Open the printed URL for the dashboard, `/telemetry` for the MQTT-fed feed and report forms, and `/scalar/v1` for the API reference.
