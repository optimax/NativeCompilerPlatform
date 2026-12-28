# Roslyn Source Dependency Report

**Milestone:** M2, the Roslyn audit (Plan §13; workstream WS-C, Plan §12). **Measured:** 2026-10-30, on Windows x64.
**Pinned revision:** Roslyn 5.9.0, commit `35d9211b841e7613c1d2f8f5af6d628ace696c4c` (`upstream/roslyn`, Plan §16, item 1).
**Reproduce:** `tools/RoslynDependencyAudit/run-parser-audit.sh` runs every step below; the generated reports are in `tools/RoslynDependencyAudit/reports/`.

The question: what does Native C# need from Roslyn's source to parse and bind C#, and what does that code need from .NET? This report answers it for the parser exactly, and for the binder as an upper bound (section 7).

## 1. Building the pinned source

- The pinned commit builds with the SDK its `global.json` names, 10.0.109, which Roslyn's own script installs into `upstream/roslyn/.dotnet`. `Microsoft.CodeAnalysis.CSharp` and the core assembly build in Release with 0 warnings and 0 errors, in 2 min 20 s.
- **Generated sources are pinned.** The syntax nodes (`Syntax.xml.*.Generated.cs`), bound nodes, error facts and operations are committed in the pinned commit, and the build regenerates them byte for byte (the submodule stays clean). This settles Plan §8.1's requirement that generated sources be "retained or reproducibly materialized from pinned generated files".
- **Same parser.** The parser harness gives identical snapshots with the source-built assemblies and with the NuGet package of the same version (`tests/Parser/baseline/`).

## 2. Inputs, as MSBuild evaluates them

For `net10.0`, with the shared `.projitems` imports: the core assembly compiles 1,051 files and the C# assembly 1,164, with `LangVersion` `preview`, nullable enabled, and 167 framework reference assemblies. The build adds the syntax generator's output, the resource classes generated from `.resx` files, and assembly attributes; the tools take these as explicit inputs. The static inventory (`reports/inventory.md`) counts 2,087 C# files in the two portable source folders.

## 3. Type-level closure: not a useful boundary

Starting from the parser's entry points (`CSharpSyntaxTree`, `SyntaxFactory`, `CSharpParseOptions`, `CSharpSyntaxNode`, `LanguageParser`, `Lexer`) and following every type reference, the closure is **3,085 of 3,148 types, in 2,148 of 2,223 files**: nearly the whole compiler (`reports/parser-closure.md`). The reason is coarse grouping, not real use: `CSharpSyntaxTree` calls one extension method of `CSharpExtensions`, a static class that also holds the semantic-model extensions, which reference `Conversion` and `CSharpCompilation`, and from there everything follows. A boundary drawn at whole types or whole files cannot separate the parser.

## 4. Member-level closure: what the parser really uses

ILLink (`TrimMode=full`) trimmed the source-built assemblies to what the parser harness reaches; the trimmed harness gives the same snapshots as the baseline, with no trimming warnings. Comparing the full and trimmed metadata, and mapping each method to its source through the embedded PDBs (`reports/parser-trimmed.md`):

| Assembly | Methods kept | IL bytes kept | Bytes after trimming |
|---|---:|---:|---:|
| `Microsoft.CodeAnalysis` | 1,507 of 19,741 (7.6%) | 57,075 of 874,443 | 339,968 of 3,565,056 |
| `Microsoft.CodeAnalysis.CSharp` | 6,679 of 44,420 (15%) | 386,549 of 2,581,835 | 1,965,568 of 8,490,496 |

The kept methods come from 211 of the 2,223 source files (130 core, 81 C#). They are the C# parser itself (all of `CSharp/Parser`), part of the generated syntax nodes (5,057 of 13,481 methods), part of `CSharp/Syntax`, `CSharp/Errors` and `CSharp/SymbolDisplay`, and in the core assembly the syntax, text, diagnostic, collection, pooling and hashing layers. **Nothing** from the binder, symbols, flow analysis, lowering, code generation, emit, PE writing, metadata reading, analyzers or source generation is kept.

## 5. The parser as extracted source

`ParserExtract` turns the ILLink result into source. In every file it keeps the declarations whose members ILLink kept, compiles the two reduced assemblies with the pinned compiler settings, and restores what C# requires but IL does not, until both compile (`reports/parser-extraction.md`; the method is in `tools/RoslynDependencyAudit/README.md`).

| | Extracted | Full |
|---|---:|---:|
| Files | 476 | 2,223 |
| Lines | 114,761 (15%) | 789,556 |
| Declarations kept (types and members) | 14,693 | |
| `Microsoft.CodeAnalysis.dll` | 257,024 bytes | 3,565,056 bytes |
| `Microsoft.CodeAnalysis.CSharp.dll` | 1,508,352 bytes | 8,490,496 bytes |

- **It compiles, and it parses the same.** Both reduced assemblies compile after 16 rounds of compile-and-repair, and the parser harness run against them gives snapshots byte-identical to the baseline (`run-parser-audit.sh`, step 9). This meets M2's criterion: the parser is extracted, and the upstream comparison passes.
- **What C# requires beyond what IL uses.** The repairs restored 654 declarations that ILLink had removed. 491 of them are in the generated internal syntax: the `Accept` overrides of 241 green-node classes, which C# requires because the base method is abstract, and the 250 visitor methods those overrides call. The rest are interface implementations and abstract overrides elsewhere, `using` directives whose namespaces pruning had emptied, operator partners (`==` needs `!=`), and overloads whose removal changed which overload a call binds to.
- **Where the lines are.** The generated syntax (3 files, 45,667 lines) and the parser itself (23 files, 28,993 lines) are two thirds of the source. The other areas are the syntax layers of both assemblies, errors and messages, text, diagnostics, symbol display, and the collection, pooling and hashing utilities.
- **More files than ILLink kept code in.** ILLink kept method bodies from 211 files (section 4). The other files hold declarations without code: enums, interfaces, attributes, and partial parts of kept types. The binder's 41 files, for example, hold three enums the parser shares (`OperatorKind`, `ConversionKind`, and `BindValueKind`, nested in `Binder`) and empty partial parts of `Binder`, but none of its code.

## 6. What the parser needs from .NET

The trimmed assemblies reference 194 .NET types from 7 assemblies (`reports/parser-trimmed.md`). Classified by what Native C# must do about each (WS-C, task 4; a first classification by kind, to be refined per use when the code that calls them is ported):

| Class | Types | What Native C# needs |
|---|---:|---|
| Compile-time attributes | 57 | Nothing at run time: the compiler reads or ignores them. Assembly-information attributes become module metadata. |
| Native-compatible core types | 88 | The native core library implements them on the NC-001 to NC-007 object model: primitives, `String`, `Array`, `Span<T>`, `Nullable<T>`, tuples, delegates, exceptions, the generic collections (`List<T>`, `Dictionary<TKey, TValue>`, `HashSet<T>`, `Stack<T>`, comparers), `StringBuilder`, `Math`, `BitConverter`, `ArrayPool<T>`, a few `Enumerable` methods, `DefaultInterpolatedStringHandler`. |
| Facade needed | 42 | A native implementation of a runtime or platform service, possibly reduced: the immutable collections (13 types, with `ImmutableInterlocked`), `ConcurrentDictionary`, globalization (`CultureInfo`, `TextInfo`, `CharUnicodeInfo`, `UnicodeCategory`, `NumberStyles`), `Encoding`/`UTF8Encoding`, `TextWriter`/`StringWriter`, `ResourceManager` (diagnostic messages), `Environment`, `Guid`, `Random`, `BigInteger`, threading (`Interlocked`, `Volatile`, `Monitor`, `LazyInitializer`, `CancellationToken`), and intrinsics the compiler should lower directly (`Unsafe`, `MemoryMarshal`, `RuntimeHelpers`, `RuntimeFieldHandle`, `RuntimeTypeHandle`, `Type` for `typeof`, `Vector128`/`Vector256`). |
| Source patch needed | 7 | Semantics that depend on a garbage collector or the CLR: `WeakReference<T>` and `ConditionalWeakTable<TKey, TValue>` (their meaning under explicit destruction is Plan §16, item 3), and reflection (`Assembly`, `CustomAttributeExtensions`, `IntrospectionExtensions`, `MemberInfo`, `TypeInfo`), to be replaced by constants or native RTTI. |
| Excluded | 0 | Everything here is reachable from the parser; exclusions come with the binder's measurement. |

The facilities that assume a garbage collector or a managed runtime (Plan §8.4) are the seven of the last class plus the threading facades; the native core library's first tasks (WS-D) follow from this table.

## 7. The binder: an upper bound

The same method, rooted at `CSharpCompilation.GetDiagnostics` instead of the parser, measures what binding needs (M6). The harness is `tests/Binder/BinderCompatibility`: it compiles each corpus file as a library against the .NET 10 reference assemblies, with no emit. Its snapshots agree for the package, the source-built assemblies and the trimmed harness (`run-parser-audit.sh`, steps 10 to 12; `reports/binder-trimmed.md`).

| Assembly | Methods kept, parser | Methods kept, binder | IL bytes kept, binder |
|---|---:|---:|---:|
| `Microsoft.CodeAnalysis` | 1,507 of 19,741 | 7,109 (36%) | 297,047 of 874,443 (34%) |
| `Microsoft.CodeAnalysis.CSharp` | 6,679 of 44,420 | 34,105 (77%) | 2,195,441 of 2,581,835 (85%) |

- **Binding is most of the compiler.** The kept methods come from 1,474 of the 2,223 files. Nearly all of the C# assembly's symbols (9,743 of 10,731 methods), binder (3,800 of 3,897) and flow analysis (1,291 of 1,461) are kept. The core assembly adds its metadata reader, symbols, reference manager and much of its syntax and collection code.
- **An upper bound.** ILLink follows every static call. `GetDiagnostics` compiles method bodies through the same path as emit, so lowering (2,215 of 2,273 methods), code generation and parts of the emitter are kept, although no code is emitted. Native C# replaces these with its own lowering and backend, so the frontend it needs is smaller than this measurement. The exact boundary needs the binder extracted as source, as section 5 did for the parser, or a trace of what runs.
- **Not reachable from binding:** `IOperation` and its control-flow graph (662 methods, and 1,977 generated ones), PDB writing (`DiaSymReader`, `NativePdbWriter`), the command line, source generation, and rule sets.
- **Reading references.** Binding against referenced assemblies reads their metadata: `Core/MetadataReader` and 111 types of `System.Reflection.Metadata` and `System.Reflection.PortableExecutable`. Native C# needs a metadata provider, native or for CLI reference assemblies (WS-E, Plan §16, item 4).
- **The .NET surface grows to 464 types**, the parser's 194 plus 270. Besides the metadata reader, the additions are file I/O (16), XML for documentation comments (15), cryptography for hashing and strong names (8), regular expressions (6), and tasks and `Parallel` for concurrent compilation (5). The rest are exceptions, delegates, collections and `ReaderWriterLockSlim`. The GC-dependent facilities of section 6 recur, with `GC` itself added.
- **The binder as source** (2026-10-31; TO-DO "M6: The Binder Extracted as Source"). Extracted as section 5 extracted the parser, it compiles in 29 rounds: 1,818 of the 2,223 files, 609,594 of 789,556 lines, 54,752 declarations; its reduced assemblies are 1.26 MB and 5.91 MB, and the binder harness gives the package's snapshots with them (`run-parser-audit.sh`, steps 13 and 14; `reports/binder-extraction.md`). The bound tightens little: what `GetDiagnostics` reaches statically, lowering and emit among it, comes along as source.
- **Trimming warnings:** IL2091 in Roslyn's `PooledDelegates` and `RoslynLazyInitializer`, where `ConditionalWeakTable` and `LazyInitializer` may create instances by reflection. The trimmed harness's output still agrees with the package's. Both facilities are already in section 6's source-patch and facade classes.

## 8. Next measurements

- **What binding runs.** The binder extracted as source (section 7) is still the static closure; a trace of what runs on a larger corpus would tighten it further (M6).
- **Review by use.** Section 6 classifies the .NET surface by kind; each type's class is confirmed or changed when the code that calls it is ported (M5). The inventory's regex indicators (`reports/inventory.md`) are leads for the same review.
- **Corpus.** Twelve files, parsed as C# 14: directives and conditional compilation, literals (raw, UTF-8, verbatim, numeric), interpolated strings, attributes, patterns, generics and constraints, ambiguous expressions, records and `required` members, C# 14's `field` keyword and extension members, and two files with syntax errors. Trimming does not depend on the corpus, since ILLink keeps everything statically reachable from the harness's calls, but the snapshot comparison does. The corpus samples the language and does not cover it; Roslyn's own parser tests are the obvious next source.
