---
name: ai-bom-system-card
description: "Inventory models, datasets, providers and limits of an AI system from repo files and write an auditable AI-BOM and system card. Reads files only; never reads environment variables or secrets. Use when listing the models and providers a project uses or drafting its system card."
metadata:
  version: "1.0.0"
---

# AI-BOM and system card (lite)

## When to use

- "Make the AI-BOM of this project."
- "Which models and providers do we use?"
- "Write the system card."
- Files with model names, `requirements`, `package.json` or `.env.example`.

## When NOT to use

- Models or providers configured only through environment variables or a secrets store: the scan never reads those, so list them by hand.
- Software dependency inventories (SBOM) for non-AI packages: use an SBOM generator such as Syft.
- Checking that the listed packages exist: use hallucinated-dependency-check.
- Legal classification of the system: use eu-ai-act-classification-dossier with the inventory as input.
- Measuring model quality for the card: run skill-evals and cite its results; this skill does not evaluate models.

## Agent flow

1. Run `sh scripts/scan.sh <dir>`; it prints `file:line: RULE message` and exits 0, 1 or 2.
2. Review the detected models, providers and datasets.
3. Fill by hand the licenses, versions and training data that are unknown.
4. Copy `references/system-card-template.md` to `aibom.yaml` style fields and complete them.
5. Document limits, intended uses and prohibited uses.
6. Run the script again on the folder holding `aibom.yaml` until it exits 0.
7. Save the card with a date and a version.

## Rules covered

SK056-R01 (model without version), SK056-R03 (dataset without license), SK056-R04, SK056-R05 and SK056-R07 (card fields).

## Safety

The script only reads files, never prints values of keys and uses no network.
