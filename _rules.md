# Rules

Standing conventions for anyone — human or agent — working on this repository. Not philosophy (see [VISION.md](VISION.md)), not a format reference (see [SPEC.md](SPEC.md)) — operational rules, most of them earned the hard way in this session. When a rule and a specific instruction conflict, say so before picking one.

## Language

Everything in the project is English: code, identifiers, comments, commit messages, documentation. This holds regardless of what language the conversation about the project happens in — conversations can be in Italian; the repository is never bilingual.

## No primitive crosses a boundary

The one rule the whole format exists to enforce (see [SPEC.md](SPEC.md)) applies everywhere in every sample, not just in the contract: a Blazor form, an HTTP API request body, an MQTT payload — all of them exchange generated domain types, never a bare `string`/`int`/`Guid`. If a boundary is about to accept or return a primitive, that's a sign a scalar is missing from the contract, not a shortcut to take.

## Don't hardcode data — externalize it

Seed data, demo fixtures, anything shaped like configuration or content belongs in a separate `.yaml` file, loaded at startup — not written as `new(...)` calls in C#. If it's data rather than logic, it doesn't live in a `.cs` file.

## Local package iteration: clear the cache, every time

`dotnet pack` to the **same version number** silently overwrites a `.nupkg` in the local feed, but:

- the global NuGet package cache (`~/.nuget/packages/<id>/<version>/`) keeps serving the old extracted bits, and
- `dotnet tool update` treats "same version" as "nothing to do" and leaves the old tool installed.

Neither notices a content change without a version bump. `dotnet restore --force --no-cache` does **not** help — verified: it re-evaluates the graph but does not re-extract an already-cached local-feed package at the same version. The working convention, clear the cache before packing, not after:

```shell
rm -rf ~/.nuget/packages/<package-id-lowercase>
dotnet pack <project> -c Release -o "D:\Dev\NuGetLocalFeed"
```

before rebuilding any consumer. `scripts/repack-local.ps1` does exactly this — clear, then pack — for all five `Ontly.*` packages in one pass, each scoped to its own cache slot; pass `-ReinstallTool` to also refresh the global `ontly` command. If several packages changed together, `dotnet nuget locals global-packages --clear` is the one official NuGet CLI command that reliably forces re-extraction — but it clears the *entire* global cache, every package for every project on the machine, not just this repo's; there is no per-package equivalent, which is exactly why the script above exists. This bit twice this session before it became a rule — see [PENDING.md](PENDING.md#resolved-not-pending).

## Every published build carries its own version and timestamp

Because `<Version>` is deliberately kept stable during local iteration (the rule above), the version number alone can't answer "is this the build I think it is?". `src/Directory.Build.props` sets `SourceRevisionId` to a fresh UTC timestamp on every build — that's the exact property the SDK already uses for a git-commit-SHA suffix on `InformationalVersion`, hijacked here instead. The result, `0.1.0+2026-09-17T08:47:30Z`, shows up wherever the SDK already surfaces `InformationalVersion`: `ontly --version`, and any DLL's Explorer → Properties → Details → Product version. Every `dotnet build`/`dotnet pack` regenerates it — a stale timestamp means a stale build, at a glance, without cross-referencing anything.

## Generator changes propagate through packages, not project references

The MES sample references `Ontly.Generators` as an ordinary NuGet package, by design (see [ARCHITECTURE.md](ARCHITECTURE.md)) — so a fix to `Ontly.Domain`, `Ontly.CSharp`, or `Ontly.Generators` is invisible to the sample until it's packed and the cache is cleared (the rule above). Editing the source is never enough on its own; repack the whole affected chain.

## Verify by running, not just by building

`dotnet build` succeeding proves the code compiles, nothing more. Before calling anything done: run it, and hit it — `curl` the endpoint, load the page, check the actual bytes on the wire. Several real bugs this session (STJ silently returning `null` for a struct's `Value` on deserialize; reflection wrapping a domain exception so a `400` became a `500`) compiled cleanly and only showed up under actual execution.

## Diagnostic codes are a stable surface

`BCS*`, `BCM*`, `BCI*`, `BCP*`, `ONT*` are effectively public API — a contract author's build output names them. Don't renumber or repurpose one; add a new code instead.

## Wire-format decisions belong to the consumer, not the generator

Generated types (`Ontly.CSharp`, `Ontly.Python`) stay serialization-agnostic — no `[JsonConverter]`, no format-specific attributes baked into generated code. If an application wants ergonomic JSON, it opts in with its own converters (see the MES sample's `Realtime/ScalarJsonConverterFactory.cs` / `QuantityJsonConverterFactory.cs`) rather than the format assuming one wire representation for everyone.

## Keep the documents in sync

A change to the format, the project layout, or a sample's behavior isn't finished until the relevant docs say so too: [SPEC.md](SPEC.md) for format rules, [ARCHITECTURE.md](ARCHITECTURE.md) for structure, [ROADMAP.md](ROADMAP.md) for what's done vs. planned, the sample's own `README.md` for anything sample-specific. Treat a stale doc as a bug, not a follow-up.

## Windows file locks

A directory rename failing with "permission denied" or "device or resource busy" almost never means a permissions problem — it means something has an open handle: a running `dotnet <App>.dll` process, a lingering `dotnet build-server`, or the IDE's C# language server watching the folder. Check `Get-CimInstance Win32_Process` / `dotnet build-server shutdown` before assuming the rename itself is broken. If a directory truly won't budge, copy-to-the-final-name-directly and delete the old one, rather than fighting the rename.
