# Security notes

## Threat model

`Trysac.AiBomSystemCard` reads files and writes text. It does not use the network, start processes, read environment variables or deserialize binary data.

### Defended

- **Environment and secrets**: the code never calls environment APIs. `.env.example`, `.env.sample` and `.env.template` files are read only to match key names; their values are never printed.
- **Execution**: analysed code is never executed. Detection patterns are data in `Scanner.cs`.
- **Resource exhaustion**: scan stops at 5,000 files, 512 KiB per file and depth 12; `AibomYaml.Parse` rejects more than 1,048,576 characters or 500 components; the CLI rejects aibom.yaml files above 4 MiB; regular expressions time out after 1 second.
- **Links**: symbolic-linked directories are not followed.
- **Output encoding**: JSON is written with `Utf8JsonWriter`; Markdown table cells escape the pipe character.
- **Long input**: names echoed in messages and error text are clipped to 100 characters.
- **Determinism**: directory entries and findings are sorted, so output is stable across runs.

### Not defended

- **Symbolic links to files** are read; only directory links are skipped.
- **Sensitive names in source files**: model, provider and dataset names matched in any scanned line are printed. Dataset names from `load_dataset(...)` are printed up to 200 characters, and `scan` JSON output does not clip component names.
- **Markdown injection**: values from aibom.yaml are written to Markdown unescaped except for pipes, so Markdown syntax in those values changes the rendering.
- **Incomplete inventory**: when a limit is reached the scan stops silently, so components can be missing.
- **False positives and negatives**: names are not verified against the real provider or dataset; the inventory is a heuristic.
- **Supply chain**: the library has no runtime dependencies; test packages are pinned in `tests/packages.lock.json`. This repository configures no vulnerability, secret or static analysis scanning.

## Publishing

This repository contains no publishing workflow, and no API keys are stored in it.

To report a vulnerability, contact the package author named in the package metadata (Miguel Gomez). This repository defines no further reporting process.
