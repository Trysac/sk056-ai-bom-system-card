# Testing

## Running

```sh
dotnet test tests/Library.Tests.csproj
```

## Policy

- Tests use the public API: `Cli.Run`, `Scanner.Scan`, `AibomYaml.Parse`, `Rules`, `Text.Normalize` and the exception types. They assert return codes, output text, exception codes and messages.
- Fixtures are created by the tests in temporary directories (class `Fixture`); no fixture files are stored in the repository.
- Each rule SK056-R01 to SK056-R07 is covered by a test that removes the field that triggers it and checks that only that rule is reported.
- Property tests (FsCheck) check that `Text.Normalize` is idempotent and returns text without surrounding whitespace.
- The tests make no network calls and do not depend on test order.

## Tiers

There is one tier: all tests run locally with `dotnet test`. No CI configuration is present in this repository.

## Test files

- `tests/AibomTests.cs`: end-to-end tests of `Cli.Run` (complete card exits 0, missing fields trigger each rule, scan detection of providers, models and datasets, `.env.example` values never printed, ignored files and directories, deterministic output, usage and not-found errors exit 2, YAML malformation and limits, null-argument checks, exception constructors). Contains the helper classes `Fixture` and `Harness`.
- `tests/TextTests.cs`: examples of `Text.Normalize` and `BlankInputException`.
- `tests/TextPropertiesTests.cs`: FsCheck properties of `Text.Normalize`.
- `tests/AcceptanceLiteralsTests.cs`: checks that `README.md` has at most 70 lines and the sections `## Install`, `## Usage` and `## Exit codes`; that `docs/usage.md`, `docs/rules.md` and `skill/ai-bom-system-card/SKILL.md` exist; and that the README does not reference the private pack. These tests fail when those repository files are missing.

## Layout

Tests live in `tests/` in the namespace `Trysac.AiBomSystemCard.Tests`, one `*Tests.cs` file per area.
