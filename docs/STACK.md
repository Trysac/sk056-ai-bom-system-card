# Stack

## Used

| Tool | Why |
|---|---|
| .NET 10 (`net10.0`) | Target framework of `src/Library.csproj` and `tests/Library.Tests.csproj`. |
| Base class library | `System.Text.RegularExpressions` for detection, `System.Text.Json` for JSON output, `System.IO` for file reads. |
| NuGet lock files | `src/packages.lock.json` and `tests/packages.lock.json` pin the resolved packages. |
| xUnit 2.9.3 and xunit.runner.visualstudio 3.1.5 | Test framework and runner. |
| Microsoft.NET.Test.Sdk 18.11.1 | Test host for `dotnet test`. |
| FsCheck.Xunit 3.6.0 | Property-based tests of `Text.Normalize`. |
| coverlet.collector 10.1.0 | Coverage collector referenced by the test project. |

## Discarded

| Tool | Why not |
|---|---|
| Runtime NuGet dependencies | None are needed; the library is self-contained so its supply chain is the .NET SDK. |
| A general YAML library | Only a small subset (flat keys and a list of flat maps) is parsed; a hand-written parser keeps the accepted grammar explicit. |
