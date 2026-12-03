# Project record

## Objective

Inventory models, datasets, providers and limits of an AI system from repo files and write an auditable AI-BOM and system card. Reads files only; never reads environment variables or secrets.

## Scope

- In scope: the `aibom` commands `scan`, `card`, `check` and `rules` as the public `Cli.Run` API; rules SK056-R01 to SK056-R07; JSON and Markdown output; the public API documented in [README.md](../README.md).
- Out of scope: verifying the real provenance of models; scanning model weights or binaries; executing the analysed code; network access; reading environment variables or printing secret values; any dependency without an accepted ADR.

## Timeline

| Date | Event |
|---|---|
| 2026 | Repository created from the factory utility template. |

## Effort metrics

Measured values only; a value that has not been measured stays "pending measurement".

| Metric | Value |
|---|---|
| Tokens (input / output) | 560834 / 204065 |
| Hours (human) | pending measurement |
| Cost (USD) | 1.2617 |

## Factory run sk056 (measured from API usage)

| Date (UTC) | Phase | Model | Batch | Input | Output | Cache write | Cache read | Cost (USD) |
|---|---|---|---|---|---|---|---|---|
| 2026-12-03 | generation | claude-sonnet-5-5 | yes | 4665 | 128000 | 0 | 6009 | 0.6450 |
| 2026-12-03 | generation | claude-sonnet-5-5 | yes | 4665 | 53112 | 0 | 6009 | 0.2705 |
| 2026-12-03 | fix-1 | claude-sonnet-5-5 | no | 10 | 985 | 9753 | 84626 | 0.0427 |
| 2026-12-03 | fix-2 | claude-sonnet-5-5 | no | 8 | 2024 | 10013 | 63538 | 0.0516 |
| 2026-12-03 | fix-3 | claude-sonnet-5-5 | no | 6 | 905 | 11125 | 49622 | 0.0418 |
| 2026-12-03 | audit | claude-sonnet-5-5 | no | 6 | 1529 | 19418 | 35283 | 0.0674 |
| 2026-12-03 | fix-4 | claude-sonnet-5-5 | no | 18 | 2664 | 31174 | 268959 | 0.1315 |
| 2026-12-03 | docs | claude-haiku-5-5 | no | 37410 | 14846 | 0 | 0 | 0.0112 |

Total: $1.2617. Prices: Anthropic list prices. Providers serve the current version of each model id, so the date tells which version answered; versions, launch stages and price sources per line are in the factory's model register (docs/MODELS.md).
