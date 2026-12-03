# Architecture

## Purpose

`Trysac.AiBomSystemCard` is a .NET 10 library with no runtime dependencies. It inventories models, datasets, providers and limits of an AI system from repository files and writes an AI-BOM and a system card as JSON or Markdown.

## Shape

```text
Cli.Run ---> Scanner        (walks a directory, reads text files)
        ---> AibomYaml     (parses the aibom.yaml subset)
        ---> Rules         (SK056-R01 to R07)
        ---> Report        (JSON via Utf8JsonWriter, Markdown)
```

- **Public API**: every `public` type and member of the assembly. `internal` helpers may change without notice.
- **Components**: `Cli` (argument parsing, dispatch, file loading with a size check); `Scanner` (directory walk, regex detection, key names of environment example files); `AibomYaml` (line parser); `Rules` (rule catalogue and checks); `Report` (renderers); `Text` (normalization); `Models` (records `Component`, `AibomDocument`, `Finding`, `RuleInfo`).
- **Errors**: `AibomException` carries a `Code`; `BlankInputException` derives from `ArgumentException`; null arguments throw `ArgumentNullException`. Library code writes only to the `TextWriter` arguments of `Cli.Run` and never exits the process.
- **Side effects**: the library reads files (`Scanner`, `Cli` file loading). It never reads environment variables, opens network connections or starts processes.
- **Determinism**: directory entries and findings are sorted with ordinal comparison, so repeated runs produce identical output.

## Quality contract

The test project is `tests/Library.Tests.csproj`. See [TESTING.md](TESTING.md).

## Decisions

No ADR files are present in this repository. Two deliberate deviations from a conventional tool are visible in the code: the command line is exposed as the `Cli.Run` API instead of an executable entry point, and the model and provider patterns are C# data in `Scanner.cs` (data only, never executed).
