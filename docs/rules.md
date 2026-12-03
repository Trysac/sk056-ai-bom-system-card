# Rules

All rules are heuristics over file contents; they never verify the real provenance of a model.

## SK056-R01

**What:** a model component has no version. **Why:** audits need a reproducible snapshot. **Fix:** pin a dated model id (for example `claude-3-5-sonnet-20241022`) or set `version`. **Caveat:** the scanner treats a date or a trailing `vN` in the name as a version.

## SK056-R02

**What:** a provider has no `data_region`. **Why:** procurement asks where data is processed. **Fix:** set `data_region` on the provider component. **Caveat:** scanned providers always lack it until filled manually.

## SK056-R03

**What:** a dataset has no `license`. **Why:** the license limits use. **Fix:** set `license`. **Caveat:** datasets are found only through `load_dataset("name")`.

## SK056-R04

**What:** the card has no `intended_use` or no `limits`. **Why:** limits and intended use define safe operation. **Fix:** fill both fields. **Caveat:** presence only, not quality.

## SK056-R05

**What:** no `bias_evaluation`. **Why:** risk review is expected. **Fix:** describe the bias or risk evaluation. **Caveat:** presence only.

## SK056-R06

**What:** a component has no `owner`. **Why:** someone must answer for each component. **Fix:** set `owner`. **Caveat:** scanned components always lack it.

## SK056-R07

**What:** no `review_date`. **Why:** a card without date cannot be audited. **Fix:** set `review_date` (for example 2025-01-15). **Caveat:** the format is not validated.
