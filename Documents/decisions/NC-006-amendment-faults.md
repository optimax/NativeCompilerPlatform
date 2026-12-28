# NC-006 amendment — Access violations as exceptions

**Status:** Approved (the user's answer (a) of 2026-11-29 to TO-DO "Platform: An Access Violation as an Exception a Program Can Catch", and the user's answers of 2026-11-30 to its design's two questions, (a) and (b)). It makes NC-006 "Approved, amended".  
**Source:** [`architecture/access-violation-v1-draft.md`](../architecture/access-violation-v1-draft.md), sections 1, 5 and 11; NC-006's open point "Fatal initially".  
**Amends:** [NC-006 — Native exceptions](NC-006-native-exceptions.md).

## Decision

NC-006's rule "treat hardware faults as fatal initially, not as general C# catchable exceptions" is replaced by these (the design's section 5):

- **An access violation in an image's own code is the module's failure exception**, raised where it happened, as the platform's own checks raise theirs: below the address 64 KB the module's class for `NullReference` (C#'s `NullReferenceException`, Pascal's `EAccessViolation`), at or above it the module's class for `AccessViolation` (Pascal's `EAccessViolation`; C# names none, so there it ends the process as .NET's `AccessViolationException` does). A fault in the memory and string routines that LLVM calls for the program, and a call through a bad pointer, are raised at the program's call.
- **Exact exception tables in every module** of an image whose language takes faults (LLVM's module flag `eh-asynch`; question 1, answer (a)), so that no table covers an instruction it does not protect.
- **A `try` whose body may fault is an asynchronous region** where one of its clauses can take the exception, and where it has a `finally` other than one of the platform's releases (question 2, answer (b)): a `finally` runs, and a handler takes the fault, also for a fault in its own routine's code, at `-O0` and `-O2` alike. What a routine owns outside its regions where it faults (its strings, arrays, interfaces) leaks.
- **Not converted:** a stack overflow, an illegal instruction and every other code; a fault inside a system library's own code; a fault while a fault's exception is being made. They end the process as before, with the fault's report where `NATIVE_COMPILER_FAULT_REPORT` asks for it.
- **Each language opts in** with the frontend contract's capability `exceptions.faults`; an image whose module does not declare it is compiled and behaves as before. Each image converts the faults of its own code only, into its own module's classes.

## Built and to build

- Built (2026-11-30): the platform's part and C#'s, "access violation part 1" of the design's section 9 (TO-DO "Platform: "Access Violation" Part 1, Faults as the Platform's Exceptions"). An unhandled `NullReferenceException` that the platform raised ends the process with `0xC0000005`, as on .NET 10.
- To build: Pascal's, "access violation part 2" of the design's section 9, with `EAccessViolation`'s message from the addresses.

## Related

- [NC-006 — Native exceptions](NC-006-native-exceptions.md)
- [`architecture/access-violation-v1-draft.md`](../architecture/access-violation-v1-draft.md)
- [`architecture/exception-lifetime-v1-draft.md`](../architecture/exception-lifetime-v1-draft.md): who frees the exceptions a fault raises
