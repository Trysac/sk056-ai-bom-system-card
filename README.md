# Trysac.AiBomSystemCard

Inventory the models, datasets, providers and limits of an AI system from repository files and write an auditable AI-BOM and system card. It reads files only; it never reads environment variables or secrets, uses no network and is deterministic.

## Install

```sh
dotnet add <your-project>.csproj reference sk056-ai-bom-system-card/src/Library.csproj
```

The NuGet package is not published yet, so clone this repository and reference the project. Targets .NET 10 (`net10.0`) and has no runtime dependencies. The package is a library: `Cli.Run` implements the `aibom` commands, so a console project that forwards its arguments to `Cli.Run` produces an executable. To use it in an agent, copy the folder `skill/ai-bom-system-card/` to where it looks for skills (Claude Code: `~/.claude/skills/`), start a new session and ask for the task ("Make the AI-BOM of this project.") or call `/ai-bom-system-card`.

## Usage

```csharp
using Trysac.AiBomSystemCard;

// Prints the SK056 rules; returns 0, 1 (findings) or 2 (usage error).
return Cli.Run(["rules"], Console.Out, Console.Error);
```

Output of `rules`:

```text
- SK056-R01: Model without version - A model component has no version or dated snapshot.
- SK056-R02: Provider without data region - A provider component does not state where data is processed.
- SK056-R03: Dataset without license - A dataset component has no license.
- SK056-R04: No intended use or limits - The system card has no intended use or no limits.
- SK056-R05: No bias or risk evaluation - The system card has no bias or risk evaluation.
- SK056-R06: Component without owner - A component has no responsible owner.
- SK056-R07: No review date - The system card has no review date.
```

Commands:

- `aibom scan <dir> [--format json|md]` detects providers, models and datasets (default json).
- `aibom card <aibom.yaml> [--format json|md]` renders the system card (default md).
- `aibom check <aibom.yaml> [--format json|md]` prints each empty field as `file:line: RULE message`.
- `aibom rules` lists SK056-R01 to SK056-R07.

See `docs/usage.md` and `docs/rules.md`.

## Public API

- `Cli.Run(IReadOnlyList<string> args, TextWriter output, TextWriter error)` returns 0, 1 or 2. Usage and not-found errors are written to `error` as `error[code]: message`. Null arguments throw `ArgumentNullException`.
- `Scanner.Scan(string directory)` returns `IReadOnlyList<Component>` sorted by kind and name. Throws `AibomException` with code `not_found`.
- `AibomYaml.Parse(string text, string file)` returns `AibomDocument`. Throws `AibomException` with code `too_large` or `invalid_yaml`.
- `Rules.All`, `Rules.Check(AibomDocument)` and `Rules.CheckComponents(IEnumerable<Component>)` return findings in stable order.
- `Text.Normalize(string input)` trims and lower-cases the text; throws `BlankInputException` when nothing is left.
- `AibomException.Code` holds the stable machine-readable error code.

## Limits

- aibom.yaml: at most 1,048,576 characters and 500 components are parsed; the CLI rejects files above 4 MiB. Only top-level `key: value` lines and a `components:` list of `- ` maps are accepted.
- scan: at most 5,000 files of 512 KiB each, directory depth 12. Skips `.git`, `node_modules`, `bin`, `obj`, `.venv`, `__pycache__` and symbolic-linked directories. Limits stop the walk silently.
- Detection uses names and keywords only; it does not verify provenance or inspect weights.
- Regular expressions have a 1-second timeout.
- Threat model and residual risks: see [docs/SECURITY.md](docs/SECURITY.md).

## Why not u290-model-card-gen

That tool generates only the model card of one model from JSON. This library inventories the whole system and its dependencies from repository files. u069-sbom-diff compares software SBOMs and does not cover models or datasets.

## Exit codes

| Code | Meaning |
|---|---|
| 0 | No findings |
| 1 | Findings (empty fields) |
| 2 | Usage error (bad command, flag, missing directory or file) |
