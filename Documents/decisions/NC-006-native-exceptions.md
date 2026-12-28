# NC-006 — Native exceptions

**Status:** Approved, amended (by the user's decisions of 2026-11-29 and 2026-11-30: an access violation is the module's failure exception)  
**Source:** [the Plan](../NativeCSharp-Comprehensive-Implementation-Plan.md), §1.1 (invariant 7), §2 (register row NC-006), §3.2 (Exceptions), §7, §8A.5, §12 (WS-F, WS-G), §13 (M4A, M8), §13.1, §14.2, §15, §18. Reconstructed from the Plan on 2026-10-30; the original specification text is not in the repository.  
**Amended by:** [NC-006 amendment — Access violations as exceptions](NC-006-amendment-faults.md): an access violation in an image's own code becomes the module's failure exception where it happened, under exact exception tables, a `try` that may see one compiled as an asynchronous region.

## Decision

Native exceptions use platform-supported stack unwinding and compiler-inserted cleanup (invariant 7), not CLR exception machinery (Plan §3.2). In detail (Plan §7):

- Support synchronous `throw`, typed `catch`, filters, `finally`, and `throw;` identity-preserving rethrow.
- Exception objects have runtime-owned active lifetimes; explicit retention is required to keep an exception beyond its active handling context.
- On Windows x64, generate `.pdata`/`.xdata` and appropriate native language-specific handlers/LLVM funclets.
- Compiler-managed cleanup must execute on all exceptional edges, including partially constructed objects and managed locals.
- Define a cross-module exception ABI and disallow exceptions escaping into foreign ABIs unless bridged.
- Treat hardware faults as fatal initially, not as general C# catchable exceptions. Replaced by the [amendment](NC-006-amendment-faults.md): an access violation in an image's own code is the module's failure exception (C#'s `NullReferenceException` below 64 KB); other faults stay fatal.
- Emit native stack traces and PDB/CodeView debug information.

## Consequences

- **Early feasibility gate** (Plan §7, §13): milestone M4A must demonstrate a custom Windows x64 LLVM EH proof of concept with correct `finally`, RC cleanup, and rethrow before the language surface expands. Its acceptance also asks that the feasibility of C# filter semantics be assessed and a candidate approach for Plan §16, item 9 be recorded. M8 then proves the full pipeline: `try`/`catch`/`finally`, filters, rethrow and RC cleanup on Windows x64.
- **Filters** (Plan §7): C# exception filters run during the first (search) pass, before inner `finally` blocks execute. The chosen personality routine must support this two-phase behavior; MSVC C++ exception handling (`__CxxFrameHandler3`/`4`) has no filter concept, which constrains Plan §16, item 9.
- **Boundaries** (Plan §8A.5): until exception interoperation is proven, language and foreign ABI boundaries must catch and translate errors rather than unwind across an unsupported boundary. Exceptions across language boundaries are outside the initial cross-language ABI subset.
- Work: WS-F task 6 (Windows x64 LLVM EH and PDB/CodeView); WS-G task 4 (cross-module exception propagation); Track 4 (Plan §12, §18).
- Tests (Plan §14.2): constructor failure, destructor chaining, nested `finally`, exception filters, rethrow; cross-module exception propagation.
- The earlier draft scheduled exceptions after the initial milestone; the Plan makes them an early gate (draft §0, R12).
- **M4A spike** (2026-10-30; Plan §13; `prototypes/NativeCompiler.EHSpike/README.md`): its criteria are met with IR that Clang generated from a C harness, under Windows SEH with `__C_specific_handler`, at `-O0` and `-O2`. Findings: a `when` filter runs before inner `finally` blocks, as in C#; with LLVM's synchronous handling a hardware fault in straight-line code of the function holding the `try` reaches no handler, so `NullReferenceException` needs explicit null checks; rethrow keeps the object but loses the original throw site.

## Rationale

As the Plan states it: the risk register lists "Native EH integration with LLVM/Windows" with impact "Fundamental backend blocker" and, as mitigation, an "Early Windows x64 EH prototype before broad feature implementation" (Plan §15). The near-term sprint aims to produce "hard evidence for the highest risks", native exception handling among them (Plan §13.1).

The reasons for the individual rules (runtime-owned exception lifetimes, fatal hardware faults) are not recorded in the Plan.

## Open points

- Plan §16, item 9: the Windows exception implementation, the LLVM EH lowering strategy and the custom personality/handler design. The M4A spike recorded the candidate: Windows SEH with `__C_specific_handler`; `throw` as `RaiseException` carrying the object pointer; the clauses of one `try` as one filter in source order; `finally` as a termination handler. Not decided.
- Plan §16, item 8: cross-module ABI policy, including exceptions across native module boundaries.
- Plan §16, item 18: interop policy, including exception translation.
- "Fatal initially": the Plan qualifies the rule for hardware faults as initial; the later rule is the [amendment](NC-006-amendment-faults.md)'s (the user's answers of 2026-11-29 and 2026-11-30).
- The escaping-destructor rule is in [NC-003](NC-003-construction-and-destruction.md).
- When an exception's active lifetime ends, who frees it then, and how a program retains one: decided as [`exception-lifetime-v1-draft.md`](../architecture/exception-lifetime-v1-draft.md) proposes (the user's answer, 2026-10-31), with `Object.AcquireException` to retain one; implemented in M8, freeing an exception that a `finally` replaces or a filter raises in TO-DO "Native C#: Exceptions a Finally Replaces"; the debug check of freeing one the runtime owns is not implemented.

## Related

- [NC-003 — Construction and destruction](NC-003-construction-and-destruction.md)
- [NC-002 amendment — `using` frees](NC-002-amendment-using-frees.md) (cleanup on exceptional exits)
- [NC-004 — Native primitives, structs, strings, arrays, interfaces, delegates and ABI](NC-004-native-types-and-abi.md) (RC cleanup)
- [NC-010 — Multilanguage architecture](NC-010-multilanguage-architecture.md) (exception boundaries)
- [NC-006 amendment — Access violations as exceptions](NC-006-amendment-faults.md)
