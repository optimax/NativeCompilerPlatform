# Roslyn M0 — source inventory

- Revision: `35d9211b841e7613c1d2f8f5af6d628ace696c4c`
- Checkout dirty: `False`
- C# source files inside selected directories: **2087**
- Scope: source census and static MSBuild references; not an evaluated build graph

## Package references (literal project XML)

| Project | Package | Condition |
|---|---|---|
| `src\Compilers\Core\Portable\Microsoft.CodeAnalysis.csproj` | `Microsoft.CodeAnalysis.Analyzers` | `'$(DotNetBuildSourceOnly)' != 'true'` |
| `src\Compilers\Core\Portable\Microsoft.CodeAnalysis.csproj` | `System.Collections.Immutable` | `unconditional` |
| `src\Compilers\Core\Portable\Microsoft.CodeAnalysis.csproj` | `System.Memory` | `'$(TargetFramework)' == 'netstandard2.0'` |
| `src\Compilers\Core\Portable\Microsoft.CodeAnalysis.csproj` | `System.Reflection.Metadata` | `unconditional` |
| `src\Compilers\Core\Portable\Microsoft.CodeAnalysis.csproj` | `System.Runtime.CompilerServices.Unsafe` | `'$(TargetFrameworkIdentifier)' != '.NETCoreApp'` |
| `src\Compilers\Core\Portable\Microsoft.CodeAnalysis.csproj` | `System.Threading.Tasks.Extensions` | `'$(TargetFramework)' == 'netstandard2.0'` |
| `src\Compilers\Core\Portable\Microsoft.CodeAnalysis.csproj` | `System.Text.Encoding.CodePages` | `'$(TargetFramework)' == 'netstandard2.0'` |

## Shared MSBuild imports

| Project | Imported path |
|---|---|
| `src\Compilers\Core\Portable\Microsoft.CodeAnalysis.csproj` | `..\AnalyzerDriver\AnalyzerDriver.projitems` |
| `src\Compilers\Core\Portable\Microsoft.CodeAnalysis.csproj` | `..\..\..\Dependencies\CodeAnalysis.Debugging\Microsoft.CodeAnalysis.Debugging.projitems` |
| `src\Compilers\Core\Portable\Microsoft.CodeAnalysis.csproj` | `..\..\..\Dependencies\PooledObjects\Microsoft.CodeAnalysis.PooledObjects.projitems` |
| `src\Compilers\Core\Portable\Microsoft.CodeAnalysis.csproj` | `..\..\..\Dependencies\Collections\Microsoft.CodeAnalysis.Collections.projitems` |
| `src\Compilers\Core\Portable\Microsoft.CodeAnalysis.csproj` | `..\..\..\Dependencies\Contracts\Microsoft.CodeAnalysis.Contracts.projitems` |
| `src\Compilers\CSharp\Portable\Microsoft.CodeAnalysis.CSharp.csproj` | `..\CSharpAnalyzerDriver\CSharpAnalyzerDriver.projitems` |

## Generated definitions

| Project | Input |
|---|---|
| `src\Compilers\Core\Portable\Microsoft.CodeAnalysis.csproj` | `Operations\OperationInterfaces.xml` |
| `src\Compilers\Core\Portable\Microsoft.CodeAnalysis.csproj` | `RuleSet\RuleSetSchema.xsd` |
| `src\Compilers\CSharp\Portable\Microsoft.CodeAnalysis.CSharp.csproj` | `BoundTree\BoundNodes.xml` |
| `src\Compilers\CSharp\Portable\Microsoft.CodeAnalysis.CSharp.csproj` | `BoundTree\BoundNodes.xsd` |
| `src\Compilers\CSharp\Portable\Microsoft.CodeAnalysis.CSharp.csproj` | `Generated\CSharp.Generated.g4` |
| `src\Compilers\CSharp\Portable\Microsoft.CodeAnalysis.CSharp.csproj` | `Syntax\Syntax.xml` |
| `src\Compilers\CSharp\Portable\Microsoft.CodeAnalysis.CSharp.csproj` | `Syntax\Syntax.xsd` |

## Source API indicators

| Category | Occurrences (approximate) |
|---|---:|
| immutable | 11098 |
| threading | 2695 |
| reflection | 609 |
| linq | 573 |
| metadata | 400 |
| unsafe | 263 |
| filesystem | 172 |

## Limitations and follow-up
- Source counts are directory census, NOT closed transitive compilation graph.
- MSBuild conditions, Directory.Build.*, imported projitems, generated sources, global package versions and SDK implicit references require evaluated MSBuild graph.
- Regex API indicators are leads for manual review, not confirmed hard dependencies.
