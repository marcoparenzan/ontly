# Prompt Log

## 1. Domain-first YAML contracts

**Objective:** "Vorrei definire contratti come package nuget oppure package python che permetta di definire contratti in una sintassi Yaml e permetta di definire interfacce, DTO, models ecc solo in termini di domain/dominio/bounded context ed evitare che siano tipi semplici nativi di .NET o pythion. Anche un intero ad esempio deve essere sempre ad esempio una grandezza o una stringa definita come \"nome\""

**Summary:** Build a NuGet-distributed .NET compiler/CLI that validates domain-first YAML contracts, generates strongly typed C# contracts, and prevents direct primitive usage in public members.

## 2. Project manifest, multiple targets, and Spectre CLI

**Objective:** "devi: permettere di lavorare in un folder in cui c'è un manifest con le impostazioni di progetto; target c# o python; registrare lo strumento come dotnet global tool; cli con spectre cli"

**Summary:** Add a project manifest and Spectre.Console.Cli commands, support C# and Python generation, and package the CLI as a .NET global tool.

## 3. Separate, referenced, or embedded manifest

**Objective:** "Il file bconsharp.yaml può essere separato e referenziato dal contract oppure embeddato dal contract"

**Summary:** Support conventional project manifests, manifests referenced by contracts, and configuration embedded directly in contracts.

## 4. Included common definitions

**Objective:** "Possiamo ipotizzare anche di fare delle definizioni comuni in yaml separati e inclusi?"

**Summary:** Add recursive YAML includes for shared scalars, DTOs/models, and interfaces, with deterministic merging and diagnostics for duplicates and cycles.

## 5. .NET Standard core and Visual Studio custom tool

**Objective:** "Se il core del progetto lo separi dalla cli e lo rendi netstandard2.0, allora puoi creare un visual studio generator e usare le extension di visual studio per generare il file"

**Summary:** Move the independent core to .NET Standard 2.0, keep the CLI on .NET 10, and add a VSIX-hosted Visual Studio single-file generator.

## 6. Scalar catalogs and physical quantities

**Objective:** "Che ne dici di generare per i tipi di base scalari dei file yaml già pronti? Unità di misura? Magari per i tipi fisici creiamo anche un tipo di InternationalSystemMeasureUnit che dentro contiene le potenze delle 7 unità fondamentali, per gestire i multipli le conversioni INumeric per le operazioni. Magari supportare anche il sistema imperiale (non so come si possa mappare con le unità del sistema metrico)."

**Summary:** Add distributed YAML catalogs and an SI dimensional model based on seven fundamental exponents, with SI/Imperial scale and offset conversions and strongly typed numeric quantities.

## 7. Publish to a local NuGet feed

**Objective:** "Puoi pubblicare il package in D:\Dev\NuGetocalFeed?"

**Summary:** Build, test, package, and publish the core library and global tool to the requested local NuGet feed.

## 8. Distribute catalogs as YAML files

**Objective:** "I BuiltInCatalogs tirali fuori in file yaml distribuiti con l'eseguibile"

**Summary:** Remove hard-coded catalogs from the core and distribute editable YAML catalog files alongside the executable and inside the global-tool package.

## 9. Conceptual relationship with Aristotle

**Objective:** "Adesso una domanda strana. Come si relaziona tutto questo con Aristotele?"

**Summary:** Explain how the domain-first model relates to Aristotelian categories, substance, quantity, essence, and the four causes, while noting the analogy's limits.

## 10. English-only project content

**Objective:** "Nonostante stiamo comunicando in italiano, tutto il progetto deve essere in inglese. Documentazione, commenti, nomi, messaggi"

**Summary:** Translate all project documentation, comments, identifiers where necessary, generated-code messages, diagnostics, CLI descriptions, examples, and package metadata into English, then verify the repository for remaining Italian content.

## 11. Separate philosophy document

**Objective:** "puoi descrivere quanto detto sulla filosofia in un documento separato?"

**Summary:** Add a dedicated English document explaining the philosophical relationship between BConSharp's domain-first model and Aristotelian thought, and link it from the main documentation.

## 12. Python samples

**Objective:** "Puoi creare anche dei sample python?"

**Summary:** Add complete English Python-target sample projects for domain contracts and physical measurements, generate their Python modules with the CLI, and include runnable scripts that demonstrate value objects, protocols, and SI/Imperial conversions.

## 13. Blazor MES demo driven by BCon contracts

**Objective:** "Ok. Puoi creare una applicazione sample di demo in Blazor in cui crei un MES con le form e tutte le variabili le definisci in tema di BCon?"

**Summary:** Build an English Blazor MES demo whose work orders, production reporting, downtime, quality data, service contracts, and form boundaries are modeled in BCon YAML and consumed as generated strongly typed C# contracts, with tested in-memory application logic.

## 14. Rename contract fields to attributes

**Objective:** "Nel documento contract, al posto di fields puoi mettere attributes? Fa più db e generico rispetto a C#. Oppure properties. Perchè sennò in C# fields entra in contrasto con i C# fields"

**Summary:** Rename the language-neutral object-member keyword and internal model from `fields` to `attributes`, migrate all contracts, examples, tests, and documentation, and regenerate all generated outputs.
