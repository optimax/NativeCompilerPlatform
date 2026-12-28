# Decision Records — Index

The decision records of the Native Compiler Platform: one file per NC specification, and one per explicit amendment. They are the records that [the Plan](../NativeCSharp-Comprehensive-Implementation-Plan.md)'s Appendix B calls for, and part of milestone M0 (Plan §13).

**Reconstructed.** The original NC specification texts are not in the repository. These records were reconstructed from the Plan on 2026-10-30; the Plan remains the authority, and where a record and the Plan disagree, the Plan governs. Rationale is given only where the Plan, or the earlier draft ([Technical Design](../Native-CSharp-Technical-Design.md), superseded where it conflicts with the Plan), states it.

**Location.** Design documents live in `Documents\` (user decision, 2026-10-30; Plan §10). The file names follow Plan Appendix B where it gives one.

**Dates.** The Plan dates two decisions: NC-010's approval (its update of 2026-10-14) and the NC-002 amendment (the user's decisions of 2026-10-30). The others come from the design session that the Plan, prepared on 2026-10-13, consolidates; their dates are not recorded.

## Status Vocabulary

From the Plan's opening note:

| Status | Meaning |
|---|---|
| **Approved** | Binding. |
| **Approved, amended** | Binding as amended by the cited later decision. |
| **Agreed architectural direction** | Binding as a direction (invariants 8 and 9 rest on it), while its detailed design still needs approval before it is treated as a rule (confirmed by the user, 2026-10-30). |
| **Proposed**, **Open**, **Deferred**, **Validation gate** | Not binding. |
| **Rejected/superseded** | Not part of the design. |

Where a later approved decision conflicts with an earlier one, the later decision governs (Plan, opening note).

## Records

| ID | Title | Status | File | Plan sections |
|---|---|---|---|---|
| NC-001 | Native classes | Approved | [NC-001-native-classes.md](NC-001-native-classes.md) | §1.1, §2, §3.2, §4.1–§4.3 |
| NC-002 | Explicit destruction | Approved, amended (by the user's decision of 2026-10-30) | [NC-002-explicit-destruction.md](NC-002-explicit-destruction.md) | §1.1, §2, §2.2, §3.2, §4.2, §4.7, §9.3 |
| NC-002 amendment | `using` frees; generic `FreeAndNil` (2026-10-30) | Approved (user decisions) | [NC-002-amendment-using-frees.md](NC-002-amendment-using-frees.md) | §2.2, §3.2, §4.2, §4.7, §4.8, §9.3, §14.2 |
| NC-003 | Construction and destruction | Approved | [NC-003-construction-and-destruction.md](NC-003-construction-and-destruction.md) | §2, §3.2, §4.7, §5.1, §9.3 |
| NC-003.1 | Debug allocation registry | Approved, amended (by the user's decision of 2026-11-16) | [NC-003.1-debug-allocation-registry.md](NC-003.1-debug-allocation-registry.md) | §2, §4.2, §4.7, §13.1, §14.4 |
| NC-003.1 amendment | `--trace` as the debug mode (2026-11-16) | Approved (user decision) | [NC-003.1-amendment-trace.md](NC-003.1-amendment-trace.md) | §2, §4.7, §14.4 |
| NC-004 | Native primitives, structs, strings, arrays, interfaces, delegates and ABI | Approved, amended (by NC-007 Rev. 2) | [NC-004-native-types-and-abi.md](NC-004-native-types-and-abi.md) | §2, §2.1, §3.2, §4.1–§4.6, §5.2, §5.3 |
| NC-004 amendment | Common object header (per NC-007 Rev. 2) | Approved, as part of NC-007 Rev. 2 | [NC-004-amendment-common-object-header.md](NC-004-amendment-common-object-header.md) | Opening note, §2, §2.1, §4.1 |
| NC-005 | Generic specialization | Approved | [NC-005-generic-specialization.md](NC-005-generic-specialization.md) | §1.1, §2, §3.2, §6 |
| NC-006 | Native exceptions | Approved, amended (by the user's decisions of 2026-11-29 and 2026-11-30) | [NC-006-native-exceptions.md](NC-006-native-exceptions.md) | §1.1, §2, §3.2, §7, §13 (M4A, M8) |
| NC-006 amendment | Access violations as exceptions (2026-11-30) | Approved (user decisions) | [NC-006-amendment-faults.md](NC-006-amendment-faults.md) | §2, §7 |
| NC-007 Rev. 2 | Object model (Rev. 1 recorded inside, rejected) | Rev. 2 (.1–.15): Approved; Rev. 1: Rejected/superseded | [NC-007-rev2-object-model.md](NC-007-rev2-object-model.md) | Opening note, §1.1, §2, §2.1, §4, §5.3, §8.5, §11 |
| NC-008 | Bootstrap and Roslyn strategy | NC-008.1: Approved; NC-008.19–.25: Agreed architectural direction; NC-008.2–.18: Proposed; not blanket-approved | [NC-008-bootstrap-and-roslyn-strategy.md](NC-008-bootstrap-and-roslyn-strategy.md) | §1, §1.1, §2, §8.1–§8.3, §8.6, §9, §10 |
| NC-009 | Roslyn source portability program | Approved (.1–.10) | [NC-009-portability-assessment.md](NC-009-portability-assessment.md) | §2, §3.3, §4.8, §8.1, §8.4, §8.5, §9.3, §12 (WS-C to WS-E) |
| NC-010 | Multilanguage architecture | Approved (.1–.10) | [NC-010-multilanguage-architecture.md](NC-010-multilanguage-architecture.md) | §1, §1.1, §2, §8.2, §8A, §13 (M2A, M15, M16), §17 |

## Not Decisions

- **C11 runtime prototype** (retired 2026-12-13 per user decision (d); original archive in `Archives\NativeCSharp.RuntimePrototype.zip`, full tree in git history, results recorded in Plan §11 and `DONE.md`): the register lists it as a **completed proof of concept**, not a decision. It demonstrated selected mechanisms only; it was replaced by the LLVM backend's runtime kernel and its layout was never a frozen ABI (Plan §2, §11).
- **Open decisions** (Plan §16): not settled by any record here, except those the user decided: items 1 (the Roslyn revision), 10 (LLVM 23.1.4), 14 (Windows x64/ARM64 preview/x86, macOS ARM64/x64/universal, Linux x64/ARM64 glibc >= 2.31, and shared platform library; `musl` Linux and 32-bit self-hosting deferred), 20 (`Native.UI.Windows` + `CodeEditor` + `FormDesigner` approved and in sibling repository `..\Native.UI`; cross-platform GUI and full IDE deferred), 21 (names and repository), 22 (one helper library for Stage 0), 23 (native build format chosen at Stage 1) and 24 (`FreeAndNil`). Each record lists the open items that bear on it. An open decision is to be settled by asking the user, then recorded as a decision record and in the Plan's register (`implementation.md`, section 4).

## Changing a Record

Changing an approved decision needs the user's approval and a new or amended decision record (`implementation.md`, section 4), and an entry in [`CHANGELOG.md`](CHANGELOG.md). Then run `tools/DecisionInventory/decision_inventory.py`, which checks that the records, this index, the Plan's register, the compatibility matrix and the change log agree, and regenerates [`inventory.json`](inventory.json), the machine-readable inventory (Plan WS-A, task 1). The four amendments here each have a file of their own, and the records they amend carry the status "Approved, amended", as in the Plan's register.

## Other Documents of Plan Appendix B

Written: [`architecture/roslyn-source-dependency-report.md`](../architecture/roslyn-source-dependency-report.md) and [`architecture/frontend-contract-v1-draft.md`](../architecture/frontend-contract-v1-draft.md), with the type model in [`architecture/type-model-v1-draft.md`](../architecture/type-model-v1-draft.md) strings and lifetime lowering in [`architecture/strings-and-lifetime-v1-draft.md`](../architecture/strings-and-lifetime-v1-draft.md), generics in [`architecture/generics-v1-draft.md`](../architecture/generics-v1-draft.md), exception lifetimes in [`architecture/exception-lifetime-v1-draft.md`](../architecture/exception-lifetime-v1-draft.md), who frees the compiler's objects in [`architecture/compiler-ownership-v1-draft.md`](../architecture/compiler-ownership-v1-draft.md) (approved by the user, 2026-11-08), and the object ABI v1 in [`architecture/object-abi-v1-draft.md`](../architecture/object-abi-v1-draft.md) (approved by the user, 2026-11-09, the Plan's §16, items 2 and 8; versioned, not frozen, since 2026-11-16). Not yet written: `architecture/native-semantic-ir.md`, `architecture/multilingual-nlib-schema.md`, `interop/cross-language-abi-subset.md`, `research/object-pascal-dialect-and-frontend-evaluation.md`, `conformance/runtime-ownership-tests.md`. The skeleton of the language compatibility matrix is in [`../conformance/language-compatibility-matrix.md`](../conformance/language-compatibility-matrix.md).
