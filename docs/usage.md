# Usage

The CLI is `Trysac.AiBomSystemCard.Cli.Run(args, stdout, stderr)`; it returns the exit code.

## Commands

- `scan <dir> [--format json|md]`: walks the directory (depth 12, 5000 files, 512 KiB per file), detects providers, models and datasets, and reports gaps R01, R02, R03 and R06. Default format json. Files `.env.example`, `.env.sample` and `.env.template` contribute key names only, never values. `aibom.yaml`, `node_modules`, `.git`, `bin`, `obj`, `.venv` and `__pycache__` are skipped.
- `card <aibom.yaml> [--format json|md]`: system card with every mandatory field (system, version, review date, intended use, prohibited use, limits, bias evaluation, components). Default format md.
- `check <aibom.yaml> [--format json|md]`: prints findings as `file:line: RULE message` (md) or a JSON `findings` array.
- `rules [--format json|md]`: lists the rules.

## aibom.yaml

```yaml
system: Support Bot
version: 1.0.0
review_date: 2025-01-15
intended_use: Answer product questions
prohibited_use: Medical advice
limits: English only
bias_evaluation: Reviewed quarterly
components:
  - name: gpt-4o-2024-08-06
    kind: model
    version: 2024-08-06
    provider: openai
    owner: ml-team
```

Only top-level scalars and a flat `components:` list are supported (at most 1 MiB and 500 components).

## JSON output

`system`, `components[]`, `limits` and `gaps[]`, with stable ordering (components by kind and name, gaps by file, line and rule).

## Exit codes

0 no findings, 1 findings, 2 usage error.

## Notes

Model and provider patterns are kept in the C# source (data only, never executed) and not in a `data/models.yaml` file.
