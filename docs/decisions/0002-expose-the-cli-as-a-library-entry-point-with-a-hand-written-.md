# Expose the CLI as a library entry point with a hand-written YAML subset parser

Status: accepted (generated, pending human review)

## Context

The factory-owned project is a class library with no dependencies allowed, and csproj files cannot be edited. The tool must be a deterministic CLI that never reads environment variables or the network.

## Decision

Implement the CLI as the public Cli.Run(args, stdout, stderr) function returning the exit code, a small parser for the aibom.yaml subset, a file-only scanner with size, depth and file-count limits, and a rule engine with seven rules. Model and provider patterns live in C# as data only.

## Consequences

Everything is testable in-process with no real console, output is stable through ordinal sorting, and no dependency is needed. Hosting an aibom executable requires a thin console wrapper, and the YAML parser accepts only the documented subset.
