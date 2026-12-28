# Access Violations as Exceptions v1 — Draft

**Status:** The design of TO-DO "Platform: An Access Violation as an Exception a Program Can Catch", on the user's answer (a) to its question, written on 2026-11-29 on `claude/access-violation-design` (from `main` at af5c0fe31) from the backend's exception lowering, the runtime kernel's fault handling, both frontends' failure classes, and probes of LLVM 23.1.4, dcc64 37.0 and .NET 10 (appendix A). The user answered its own two questions (section 11) on 2026-11-30: (a) to question 1 and (b) to question 2. Part 1 was built on `claude/av-part1` (from `main` at 2d491ed3f) and landed in `main` at `6e1c8217f`; what its building found and added is in the sections it concerns (4, item 8; 5.4, items 7 to 9; 5.6; 5.10; 6; 7; 9), and the checks it could not make as section 9 says them are listed there. Part 2 was built on `claude/pas-av-part2` (from `main` at `b762319fa`) by TO-DO-PAS "Native Pascal: EAccessViolation Through a Nil Typed Pointer", completing the design.

Other documents and tasks call its parts "access violation part 1" and "access violation part 2". They are defined in section 9. It is a draft of its own rather than a section of `exception-lifetime-v1-draft.md`: that draft says who frees an exception object; this one says how the processor's fault becomes one, which spans the backend's compilation of `try` statements, the kernel's start-up and both frontends' failure classes. The objects it makes follow that draft's rules unchanged (its rule 1: the platform's own exceptions belong to the runtime from their creation).

## 1. The requirement

The user's answer (a) to the question of TO-DO "Platform: An Access Violation as an Exception a Program Can Catch" (2026-11-29): the platform makes the processor's access violation an exception, for both languages. The fault becomes Pascal's `EAccessViolation` (C#'s `NullReferenceException`) where it happened, so that a handler in the same function catches it, for nil and for any bad address, with the addresses in the message. A function with such a handler is compiled so that its memory accesses stay where the source puts them (LLVM's asynchronous exceptions, as clang's `/EHa`), which gives up some optimization inside its `try` blocks.

It serves TO-DO-PAS "Native Pascal: EAccessViolation Through a Nil Typed Pointer" (the Native Pascal Language Reference's section 16, item 15) and the Native C# Language Reference's section 6.4, items 3 and 4, where a fault below 64 KB, which .NET takes for a `NullReferenceException`, ends the process natively. It replaces NC-006's rule "treat hardware faults as fatal initially" (`Documents\decisions\NC-006-native-exceptions.md`) with the rule of section 5, which an amendment of NC-006 records (part 1).

## 2. Where things stand

- **Exceptions** are Windows SEH with ntdll's `__C_specific_handler` (the backend's `implementation.md`, "Exceptions"). `throw` is `RaiseException(0xE04E4321, EXCEPTION_NONCONTINUABLE, 1, {object})`. Each catch clause has a filter, `<function>$filter<n>`, that declines every other code, so a hardware fault passes every clause of the program.
- **A hardware fault** ends the process. The program's entry makes `__nc_fault_filter` the process's unhandled-exception filter (`InstallFaultFilter`, `Kernel\Windows.cs`); Windows asks it once the first pass has found no handler, and it ends the process where it stands by `RaiseFailFastException`, after `__nc_fault_report` where `NATIVE_COMPILER_FAULT_REPORT` asks for the report. No filter, catch or finally runs. A DLL installs none.
- **The platform's checked failures** (`Module.Failures`): a null reference before a field, a call, a length, an element or an unboxing, a division by zero, an index out of range and the like branch to a failure block (`FailureBlock`), which calls `__nc_fail.<failure>` (allocates the module's class for the failure and runs its constructor) and raises the object as `throw` does, in the exception context of the operation. A clause of the same function takes it, and the function's finally blocks and the lifetime lowering's releases run, since the raise is a call.
- **Native Pascal**, with `System.SysUtils`: `Failure.NullReference` is `EAccessViolation` with the message `Access violation` (`Lowerer.Exceptions.cs`, `FailureClasses`, `DefineFailures`); without it, a crash constructor that ends the process with `0xC0000005` once the finally parts around have run, as dcc64's program ends. `P^` of a nil pointer is a load, checked by nothing: Windows' fault ends the process (the Language Reference's section 16, item 15). Pascal's functions have `null_pointer_is_valid` (HNIR's `Function.NullPointersFault`), so a known nil access stays a fault at `-O2`.
- **Native C#** checks references (`NullReferenceException`), not pointers or refs: a fault through one ends the process (the C# Language Reference's 6.4, item 3), and a known null pointer's access is undefined behaviour (item 4). NativeExecution's `hardware-fault-no-unwinding` checks that a fault at a kernel-half address ends the process as the CLR's `AccessViolationException` does.
- **The backend compiles every `try` synchronously**: LLVM's tables cover the calls inside a `try` (invokes), and a `try` whose body has neither calls nor checks gets no clauses ("Unreachable clauses"). A function with a catch escapes all of its slots (`llvm.localescape`) for its filters, so its slots stay in memory.

## 3. What Delphi and .NET do

Probed on 2026-11-29 on ATLAS (appendix A): dcc64 37.0 for Win64, and .NET 10.0 (SDK 11.0.100).

### 3.1 Delphi, with System.SysUtils

- `EAccessViolation` (`EExternal`, `Exception`, `TObject` above it) for a read or a write at any bad address (nil, `PInteger(8)^`, `$0000123456780000`) and for the execution of one (a call through a nil or a bad procedural variable). `ExceptAddr` is the address of the instruction that faulted.
- Its message: `Access violation at address <code> in module '<file>' (offset <offset>). <access> of address <data>`, where `<code>` and `<data>` are 16 uppercase hex digits, `<file>` is the file name of the module that holds the code address, `<offset>` the code address less that module's base in uppercase hex without leading zeros, and `<access>` is `Read`, `Write` or `Execution`; no period at its end. For a code address in no module, `<file>` is the program's own file name and `<offset>` the address itself (`Access violation at address 0000000000000000 in module 'AvProbe.exe' (offset 0). Execution of address 0000000000000000`; `… (offset 1234560000). Execution of address 0000001234560000`). A fault inside a system library names it: msvcrt's `memcpy` reading from nil gave `… in module 'msvcrt.dll' (offset 7B1E3). Read of address 0000000000000003`.
- A fault in a routine without a handler propagates to the caller's handler like any exception: the routine's finally block ran first, its string local intact.
- Unhandled: the finally parts ran, then the standard error had `Exception EAccessViolation in module AvUnhandled.exe at 000000000002BB76.` and the message with a period added, and the exit code was 1.
- Without `System.SysUtils`: the process ended with `0xC0000005`.
- A stack overflow was `EStackOverflow` (`Stack overflow`), caught once; a second overflow in the same thread ended the process.

### 3.2 .NET 10

- A read or a write in managed code below 64 KB (at 0, 8, `0xFFFF` and `0xFFFC`): `NullReferenceException` (under `SystemException`), `Object reference not set to an instance of an object.`, caught in the same method. The method's own `finally` ran before the `catch`, and a local that the `try` changed before the fault had that value in the handler (`local = 2; local += *p; local = 3;` gave 2).
- At `0x10000` or above: `AccessViolationException`, which no handler takes. The standard error had `Fatal error.`, `System.AccessViolationException: Attempted to read or write protected memory. This is often an indication that other memory is corrupt.` and the stack; no `finally` ran; the exit code was `0xC0000005`.
- An unhandled `NullReferenceException` wrote `Unhandled exception. System.NullReferenceException: Object reference not set to an instance of an object.` and the stack, the `finally` blocks having run. The exit code was `0xC0000005` where a null use or a fault raised it (`s.Length` of a null string, `*(int*)0`), and `0xE0434352` where `throw new NullReferenceException()` did.

## 4. What LLVM 23.1.4 offers

Verified against `toolchains\LLVM-23.1.4`: its headers, its `llc` and `opt`, and the clang of the same build (`clang version 23.1.4 (… 7a941dfb…)`) as the reference for what `/EHa` emits (appendix A).

1. **`llvm.seh.try.begin` and `llvm.seh.try.end`** (`include\llvm\IR\Intrinsics.td`, lines 1021 and 1022: `Intrinsic<[], [], [IntrWriteMem, IntrWillReturn]>`, not `nounwind`). clang's `/EHa` invokes `try.begin` where a `__try` starts and `try.end` where it ends, both unwinding to the `__try`'s handler, and makes every load and store of the `__try` body volatile. Code generation lowers each to a `nop` between EH labels. They take effect only under the module flag below: without it a region whose only invokes are these two gets no entry in the scope table (the probe `flag1.ll`'s `AsyncCleanup`).
2. **The module flag `eh-asynch`** (`!{i32 2, !"eh-asynch", i32 1}`, behavior Warning, as clang writes it; the string is in `LLVM-C.dll`). With it, LLVM numbers the EH states per basic block: the blocks between a region's `try.begin` and `try.end` are in the region's state, so every instruction there (a faulting load, a plain call of a function LLVM knows cannot raise, the code it inlines there) is covered by the region's scope entries, those of the regions nested in it first (`async2.ll`'s `NestedFinally`: the finally's entry, then the catch's, over the faulting store; `CallInRegion`: a plain call covered, its return address inside the range). And each invoke's range is its call alone: two invokes of one state are no longer merged into one range (`flag2.ll`'s `Catch`: two entries, the load between them uncovered). Every block inside a region begins with an EH label and a `nop`. A function without a personality is compiled as without the flag (`flag2.ll`'s `Plain`, identical).
3. **Without the flag**, which is how the backend compiles today, consecutive invokes of one state share one range, from the first to the last, which covers the instructions between them (`flag1.ll`'s `Cleanup`: one range over a store between two calls). LLVM's model says nothing can raise there, so a cleanup that runs for a fault there sees the values of the last invoke before it: clang's `seh2.c` at `/O2` without `/EHa` printed `finally sees state 0` where the source had set 1 before the fault. For the lifetime lowering's releases that is a release of a slot's value from before its last assignment: a double release. It never happens today, since no handler takes a fault and the process ends before the second pass; once a handler can take one, it would.
4. **`llvm.seh.scope.begin` and `llvm.seh.scope.end`** (lines 1023 and 1024, `IntrNoMem`): clang's C++ `/EHa` brackets an object's lifetime with them, so that its destructor runs for a fault inside it. Not used here (section 5.5).
5. **Volatile** (`LLVMSetVolatile`, in `LlvmApi.cs`): LLVM keeps every volatile access, keeps volatile accesses in their order among themselves, treats a volatile store as clobbering memory, and promotes no alloca that has a volatile access.
6. **Invokes of functions that cannot raise stay invokes** under an SEH personality: `isAsynchronousEHPersonality` is true for `MSVC_TableSEH` (`include\llvm\IR\EHPersonalities.h`), so `canSimplifyInvokeNoUnwind` is false. `opt -O2` kept `invoke @leaf` though it had inferred `nounwind` for `leaf` (`infer.ll`). So every call the backend makes as an invoke stays a call site with its own exact state.
7. **`null_pointer_is_valid`**, as Pascal's functions have it.
8. **The `nop` after an EH label depends on debug information** (found building part 1): the AsmPrinter puts a `nop` after an EH label where the next machine instruction loads or stores, and it looks at the next instruction without skipping debug instructions (`MIR` before `x86-asm-printer` has no `nop` in either build), so where a `DBG_VALUE` stands between them (`-g`) there is no `nop`. Code built with and without debug information then differs by such `nop`s and resulting alignment padding, under the flag only (`nop-plain.ll` and `nop-debug.ll`: one `#dbg_value` between a region's `try.begin` and its first load removes the `nop` before the load at `llc -O2`; `clang-cl /O2 /EHa` vs `/Z7` on a C `__try` reproduces the same missing `nop` at `.Ltmp0`). Across all 1,102 functions of `debug-information-same-code`'s 5.6 MB object, 1,004 are byte-identical and 98 differ strictly by `nop`s and byte offsets (zero non-`nop` instruction differences). `__C_specific_handler`'s scope entries begin at the label itself, so a fault at the instruction after it is covered either way: the program behaves the same (part 1's `fault-exceptions` program built with `-g` gave the same output at `-O0` and `-O2`). NativeExecution's `debug-information-same-code` strips `nop`s, alignment padding and byte offsets while comparing every function header, every non-`nop` instruction, operand and referenced symbol.
9. **A block's state and an invoke's in it must agree** (found building part 1). Under the flag LLVM gives each block a state, from the entry: a `try.begin` enters its pad's, a `try.end` and a `catchret` go to the parent of the state the block is in, and a block reached in two states takes the outer. An invoke still has its own range, of the state of its unwind destination. Where the two differ, the scope table has the block's range, from the block's start to its end, which encloses the invoke's, before the invoke's (`WinException`'s ranges end at the last end label of their state, which is the block's): `__C_specific_handler` then runs the block's state's handlers first for what the call raises, a finally there in the second pass before it stops at the target of the catch inside, which runs it again as the function ends (NativeExecution's `array-resize-in-place` at `-O0`, a double release; `exception-replacing` at `-O2`, a release that did not run). The states differ where a region's `try.end` goes to a `try` that is no region (its state then covers the code after the region), and where the optimizer inlines a routine with handlers of its own into a region, or one that changes the state into a call inside a `try` (5.4, items 10 and 11). clang's `/EHa` never mixes them, as it makes every scope asynchronous (4.4).

## 5. Decisions

### 5.1 A fault becomes the failure's exception, raised at the faulting instruction

The runtime kernel turns a fault into a raise of the module's failure exception from the instruction that faulted, as a null check raises one: the same object (the module's class for the failure), the same lifetime protocol (C#'s `ExceptionLifetime.Thrown` and Pascal's `_Raising`, run by the failure's constructor), the same `RaiseException` of the platform's code. Every filter, catch, finally and rethrow, the unhandled-exception handler, the failed construction's catches (`$new.`, `$construct.`), the destructors' guard and the catch-alls of another language then work unchanged: they only ever see the platform's exception.

How: each image installs a vectored exception handler, `__nc_fault_vectored`, which Windows calls first, for every exception of the process. It recognizes an access violation in its image's code (5.2) and redirects the faulting thread: it sets the thread's context to resume at `__nc_fault_entry`, a routine of the module's assembly, with the fault's code address, data address and access and the failure in volatile registers, and returns `EXCEPTION_CONTINUE_EXECUTION`. `__nc_fault_entry` describes itself in its unwind data as a machine frame (`UWOP_PUSH_MACHFRAME`, the assembler's `.seh_pushframe`) holding the faulting instruction's address and stack pointer, so that every walk of the stack (Windows' dispatch and unwinding, `RtlCaptureStackBackTrace`, a debugger) goes from it to the faulting frame as it goes from Windows' own exception dispatcher. It calls `__nc_fault_throw`, which makes the failure's object and raises it. The faulting frame is then unwound from the faulting instruction, by its own scope table, as for any exception.

Not chosen: converting in the filters, as Delphi's personality converts an operating system exception in its handler's first pass. Every filter the backend writes (the clauses', `NativeGuard`'s, the destructors' guard, `$start`'s) and each language's lifetime protocol would take a second kind of exception; the object would be made inside the first pass, under the dispatcher's frames, which its stack trace would then hold, and while a lock that the faulting code held may still be held; and it would convert faults inside the system's libraries, the heap's own code among them, as soon as they reached a clause of the program. The redirect keeps the change in the kernel, makes the object on the ordinary path, and converts only what the program's own code did. What it gives up: a fault inside a system library's code, other than in the memory and string routines that LLVM calls for the program (5.2, item 3), is not converted, where Delphi converts it; the Pascal Language Reference records the difference.

### 5.2 Which faults convert

`__nc_fault_vectored` converts an exception where all of these hold; otherwise it returns `EXCEPTION_CONTINUE_SEARCH`, and the exception goes on as today, to the system's handlers and the process's filter, with its report where asked.

1. **The code** is `0xC0000005`, an access violation. A stack overflow, an illegal instruction, a privileged instruction, an in-page error, the platform's own exceptions and foreign ones are not converted (5.9).
2. **Not while a fault's exception is being made**: a thread-local mark, which the handler sets where it redirects and `__nc_fault_throw` clears, and which the process's filter `__nc_fault_filter` sets as it starts. A fault while the object is made, or while the report is written, ends the process as today.
3. **Where:** (a) the faulting instruction is in an executable section of this image (read from `__ImageBase`'s section headers); or (b) it is in ntdll's `memcpy`, `memmove`, `memset`, `strlen` or `wcslen`, the routines LLVM calls for the program's copies and for its loops that count up to a zero, which the image imports from ntdll (found by the function that holds the instruction: its unwind data's start, or for a routine without unwind data the nearest of ntdll's exports at or below it), and that routine's caller, one virtual unwind up (`RtlLookupFunctionEntry`, `RtlVirtualUnwind`; a routine without unwind data has its return address at the stack pointer), is in this image's code; or (c) it is an execution fault (`ExceptionInformation[0]` is 8 and the faulting address is the data address: a call through a bad pointer) whose return address, at the stack pointer, is in this image's code. In (b) and (c) the exception is raised from the caller's call, not from the fault: the machine frame holds the caller's return address and stack pointer. The code address reported is the faulting instruction's in (a) and (b), the bad address in (c).
4. **The failure**, by the data address (`ExceptionInformation[1]`): below `0x10000`, Windows' null area and .NET's rule, `Failure.NullReference`; at or above it `Failure.AccessViolation`, a failure new in HNIR (6.1). The module must name a class for it (`Module.Failures`). C#'s names none for `AccessViolation` (5.6), so a C# program's fault there ends the process, as .NET's does.
5. **The module asks for it**: the image's module declares HNIR's capability `exceptions.faults` (6.1). A frontend declares it once its language takes faults as exceptions: C#'s with part 1, Pascal's with part 2, so neither language's programs change before their part lands.

A fault converts in any of the image's code, the kernel's functions included (a release of an object already freed, say), as Delphi converts one in its run-time library.

### 5.3 Exact tables in every module (question 1, answered (a))

Every module of an image that converts faults, and every part the backend splits it into, gets the module flag `eh-asynch` (4.2), so that no function's table covers an instruction LLVM takes for one that cannot raise (4.3). A fault at an instruction outside every asynchronous region (5.4) is then covered by nothing in its frame, which is unwound without running its handlers or cleanups (5.5), and a frame at a call is covered exactly as for any exception. Without the flag, a fault between two calls of a function with a cleanup would run the cleanup with stale values: a double release.

The flag changes code outside `try` blocks too: in the program measured, 4.0% more code and twice the exception data at `-O2` (section 7). The user's answer had not counted that cost, so question 1 asked it, and the user answered (a). Its other choice, (b), keeps the flag on the functions with asynchronous regions alone, compiled as a part of their own, and has the vectored handler skip, by virtual unwinds before it redirects, every frame whose table could cover the fault with stale values: the faulting frame where its function has no asynchronous region, and above it a frame whose call was of a kernel function or a system routine (the calls the backend makes without an invoke) where that frame's scope table covers its return address. That needs tables of the image's asynchronous functions and of its kernel functions, and the scope tables read in the handler. What runs and what is lost are the same under either.

### 5.4 Asynchronous regions (question 2, answered (b))

A `try` statement's body is an **asynchronous region** where it holds a call or a memory access other than to the function's own slots (its own statements, lexically, in this function), and:

- one of its clauses can take a converted fault's exception: its class is the module's class for `NullReference` or `AccessViolation`, or an ancestor of either, the root among them; or it catches any object (`Catch.AnyObject`; C#'s `catch` without a type); or it is the platform's guard of every platform exception (`__nc_native_filter`, the destructors' and `NativeGuard`'s); or
- it has a `finally` block other than one of releases alone, which the lifetime lowering adds (the backend tells it as it tells such a funclet, `OnlyReleases`): question 2's (b); or
- it is nested, in the same function, inside an asynchronous region's body, its handlers and finally blocks included.

C#'s `using`, `foreach` and `lock` are `try` statements with a `finally`, so they are regions under (b). Under question 2's (a), only the first and the third rule hold.

In an asynchronous region the backend:

1. invokes `llvm.seh.try.begin` where the body starts and `llvm.seh.try.end` on every edge that leaves the body, its end and every exit by `return`, `break`, `continue`, `goto` or through the finally blocks it leaves (`Leave`, `Through`, `RunFinallies`), both unwinding to the `try`'s dispatch (its first clause's `catchswitch`, or its finally's cleanup pad), so that LLVM numbers every block inside the region with its state and none outside it;
2. where a clause can take the fault (the first rule, and the third under it): makes volatile every load and store it lowers for the region's own code, as clang's `/EHa` does in a `__try`. The faulting access happens where the source puts it and is never removed, every store before it in the source is done when it faults, and none after it;
3. where only a `finally` makes the region (the second rule): makes volatile the loads and stores of the slots that the finally, or a cleanup or handler of the function around the region, reads and that the region's own code assigns or passes by reference, which keeps those slots in memory and current at every instruction of the region. Other accesses are as before, so a read whose value is never used may be removed and then does not fault;
4. keeps the clauses where the body has a memory access but no call or check: the "Unreachable clauses" rule applies to a body with neither calls, checks nor memory accesses;
5. makes every cleanup funclet of the function read its slots through the slot readers (`__nc_slot.<n>`, `CleanupReadsSlots`, whatever the size estimate), so that a cleanup around the region that runs for a fault inside it, where a filter declined, sees the slots as the region left them;
6. gives the function `null_pointer_is_valid` (C#'s functions too; Pascal's have it), so that LLVM keeps an access through a pointer it knows null as the fault, not undefined behaviour;
7. ends, at the start of each catch clause's body, the EH states that LLVM gives it, with `try.end`s from the state its `catchswitch` unwinds to out to the innermost open region's (`EndStates`). Under the flag LLVM puts a catch's body in that state, which for a clause but the last is the next clause's: without them a call in a catch body that is no invoke, or a fault there, went to the sibling clauses of the same `try` (found building part 1: NativeExecution's multi-clause programs failed with the flag alone). Likewise a region whose `try` has n clauses, a chain of n `catchswitch`es, ends with n `try.end`s, one for each state;
8. treats the guards the backend makes around a program's start and a DLL's attach and detach (`$start`, `$attach`, `$detach`) as any `try` whose catch takes the fault: a region, so that a fault in the entry point or an initializer that the optimizer inlined into the guard reaches the unhandled-exception handler;
9. after optimization, drops the regions of a function whose code outside its handlers holds nothing left that may fault (`DropFaultlessRegions`: a load or store other than at its own frame or a global variable, or a call other than of an intrinsic that touches no memory), each `try.begin` and `try.end` a branch, so that the handlers only they reached go too. LLVM keeps a region's handler however little is left in it, since under the asynchronous personality it makes no invoke a call: without this, `$start`'s region would keep the unhandled-exception handler, the console and the conversion in a program that returns 42 (5.10);
10. ends, where a region ends (its body's end and every exit that leaves it), after its own `try.end`s, the states of the `try` statements around it out to the region that encloses it, or to none (`EndRegionHere`), as item 7 ends a catch's body's: LLVM takes the last `try.end` to the parent of the region's state, which, where the `try` around the region is no region, would put the code after the region in a state that only that `try`'s invokes should be in (4.9). Every cleanup that a `try.begin` or `try.end` names is kept (`TryEnd`, `StatePads`; `KeepCleanupRet`'s test of `cleanup.kept`): LLVM takes a `try.end` to the parent of its block's state whatever pad it names, and its `SimplifyCFG` removes a cleanup it finds empty, its invokes then unwinding to the cleanup's own destination, so the `try.end`s outnumbered the states, and the last read the parent of state -1 outside LLVM's unwind map (found building part 1: FrontendContract's Pascal `DerivedDestructors` at `-O2`, joined with a C# library, crashed LLVM 23.1.4 in its X86 Assembly Printer; NativeExecution's `empty-finally-region`, a C# `try` with an empty `finally` inside another's region);
11. keeps inlining from mixing states (`KeepStatesApart`, over the module before optimization): a function that changes the state of the code after it (one with a catch, or a `try.begin` or `try.end`) is not inlined, since at an invoke the states it ends would end at the invoke's, not at none; and a call inside a region (`MakeRegionsVolatile` marks them) of a function with handlers of its own, or that calls one or calls through a pointer, or a call through a pointer, is not inlined there (4.9). Every module gets the first rule, as every module gets the flag (5.3).

The slots of item 3 are, as built, those that any `finally` block of the function reads (`SlotsFinallyBlocksRead`), whether or not the region assigns them: more than the rule says, never fewer.

A region covers the code that LLVM inlines into it (4.2), so a handler or a `finally` takes a fault in a routine it calls whether or not the optimizer inlined that routine; the routines inlined there are those without handlers of their own (item 11), and a fault in one that is called runs that routine's handlers and finally blocks where its own regions cover it (5.5). Code outside the regions is compiled as before, but for the flag (5.3). The catch clauses' bodies and the code after a `try` read the function's slots as before: the slots of a function with a catch stay in memory already (`llvm.localescape`), the stores inside the region are volatile, and LLVM moves no value across an unwind edge into an EH pad, as clang's `/EHa` relies on (`seh2.c`'s `Probe` gave 20 at `/O2`, the value the source had at the fault, as .NET gave 2).

### 5.5 A fault in a function without a handler

For a fault that converts, under 5.3 and 5.4:

- **The frames above the faulting one** are at calls. Every call of a program function inside a protected region is an invoke, which LLVM keeps (4.6), so each such frame runs its handlers, its finally blocks and the lifetime lowering's releases exactly as for an exception that the callee raised, in either language.
- **The faulting frame**, at the faulting instruction (or, in 5.2's (b) and (c), the frame whose call it was): inside an asynchronous region, the region's finally blocks and handlers run, innermost first, and see its variables as the source has them at the fault. Outside every region, nothing of the frame runs: it is unwound without the lifetime lowering's releases (and, under question 2's (a), without its finally blocks).
- **A frame at a call the backend makes without an invoke** (a kernel function: concatenation, a release, an allocation; a system routine of 5.2's (b)), where the fault was in the callee, likewise runs nothing outside a region.

**What is lost**, exactly: the platform's releases of the counted values (strings, dynamic arrays, boxes, delegates, interfaces, counted objects) that the faulting routine owns, and of the temporaries of the statement that faulted, where the fault is outside the routine's asynchronous regions; under question 2's (a), also the routine's finally blocks there, and those of the routines the optimizer inlined into it. Those values leak; an interface's last release does not happen, and neither does its object's destructor.

**Why that is acceptable:**

1. An access violation is the program's error, which a program catches to report it and go on. A leak of what the faulting routine held is the usual price, as in C++ compiled without `/EHa`.
2. Running those releases would need every routine's counted slots kept in memory and stored in order at every instruction, as C++'s `/EHa` keeps objects with destructors (`llvm.seh.scope.begin` and `end`, 4.4): a cost on all code for the error path, where the user's answer put the cost inside `try` blocks.
3. Every `finally` block whose `try` encloses the fault runs (question 2's (b)), in the faulting routine and in its callers, so a program keeps its own invariants: an `EndUpdate`, a `Free`, a lock's release.
4. The checked failures are unchanged: C#'s null reference, Pascal's nil object, a division by zero and the like raise at a call (the failure block's raise), so the routine's releases and finally blocks run, as on .NET.

### 5.6 The exception: classes, messages and the unhandled end

- **The failures** (HNIR, 6.1). `NullReference` is a null reference that the platform checks, and a fault below 64 KB. `AccessViolation` is a fault at 64 KB or above. `FailureClass.FaultConstructor` names a constructor of the failure's class that takes the receiver, the code address, the data address and the access, which the platform runs in place of the plain constructor where a fault becomes the failure.
- **Native Pascal**, with `System.SysUtils`: both failures are `EAccessViolation`. Its fault constructor gives the message of 3.1, written by `System.SysUtils`' own Native Pascal code from the addresses (the module that holds the code address, by its allocation base, and the program's own file name where there is none), and gives the code address to `_Raising` as the exception's address, which `ExceptAddr` returns. The platform's null check (a nil object) gives the same message with the raise's address, the data address 0 and `Read`: the check reads nothing, where dcc64's message names the field's offset and whether it was read or written (a documented difference). Without `System.SysUtils`, both failures are the crash constructor, `0xC0000005`, whose finally parts run before the process ends, as for a nil object now. `EExternal` gets Delphi's `ExceptionRecord`: a record that the exception holds, the code `$C0000005`, the address, and two parameters, the access and the data address.
- **Native C#**: `NullReference` stays `NullReferenceException` with .NET's message and no fault constructor. `AccessViolation` has no class, so a fault at 64 KB or above ends the process as .NET's `AccessViolationException` ends it: no handler, no `finally`, the exit code `0xC0000005`, the report where asked (`hardware-fault-no-unwinding` keeps checking it). An unhandled `NullReferenceException` that the platform raised, at a null use or a fault, ends the process with `0xC0000005`, as .NET 10 ends it (3.2); one the program threw keeps `0xE0434352`.
- **Its stack trace** begins at the faulting routine: the platform's two frames, `__nc_fault_entry` and `__nc_fault_throw`, and the exception's constructor are left out. As built, the core's `StackTraces.FromFault` finds them by a mark after `__nc_fault_entry`'s call of `__nc_fault_throw` (`int3` and `FAULTAT` or `FAULTIN`, at its return address), and gives the faulting instruction's frame one more, since a frame is looked up less one as a return address: `FAULTAT` where the next frame is the faulting instruction (5.2's (a)), `FAULTIN` where it is the return address of the program's call (5.2's (b) and (c)).
- **The unhandled end keeps the exception** (found building part 1, a fault in `main` too): `$start`'s catch does not take the exception out of flight, so a catch inside what writes it (the console's first use, the trace's names), at a frame above where it was raised, ended its flight and freed it while `Startup.Unhandled` wrote it. An exception raised deep enough was then written as another object's class (`Unhandled exception. NativeCore.ConsoleWriter` for one thrown 40 calls deep at `-O0`); a fault's is raised below the faulting frame's red zone, so it was hit by a fault two calls deep. `Startup.Unhandled` keeps it (`ExceptionLifetime.Keep`) before it writes anything.

### 5.7 Failure.NullReference

The platform's null checks stay as they are: C#'s precise `NullReferenceException` at a null reference's use (a field, a call, a length, an element, an unboxing, `throw null`) and Pascal's nil object, raised at a call, so that the routine's finally blocks and releases run. Relying on the processor's fault for them instead, as the CLR's JIT does, would save their compare and branch, but a fault outside a region loses the routine's releases (5.5) where a check loses nothing. That is a later optimization, not part of this design (section 10).

### 5.8 The fault report and the process's filter

`__nc_fault_filter` and `__nc_fault_report` stay, for what does not convert: other codes, faults outside the image's code (5.2), a C# program's faults at 64 KB or above, faults while a fault's exception is made, and every fault of an image whose module does not declare `exceptions.faults`. A converted fault that nothing catches is reported by the language's unhandled-exception handler (3.1, 3.2), not by the report. TO-DO "Platform: A Native Program's Fault Report by Default" keeps its scope for what does not convert, and its check of a fault uses such a fault.

### 5.9 Stack overflow and other faults: out of scope

A stack overflow (`0xC00000FD`) is not converted: it ends the process as now, in both languages. That is .NET's behaviour; Pascal's `EStackOverflow` stays a difference that the Pascal Language Reference records. The conversion would run on the overflowed stack, its guard page used up, which needs a reserve for the handler (`SetThreadStackGuarantee`) and the guard page put back once the handler has run (dcc64's program ended at its second overflow): a design of its own (section 10). An illegal instruction is how a module that names no class for a failure traps (`llvm.trap`), and stays the end it is.

### 5.10 Images

Each image installs its own vectored handler, first in the list (`AddVectoredExceptionHandler(1, …)`), as it starts and before its initializers: a program in its entry, where it installs the process's filter; a DLL in `$attach`, `__nc_core_start` and `__nc_library_start`; a DLL removes it in `$detach`, before its code is unloaded. Each converts faults in its own code only, into its own module's classes, with its own `__nc_fault_entry`, `__nc_fault_throw` and mark (`ImageOwn`, not exported), so a DLL that another program loads converts the faults of its own code without changing what that program does with its own. An image none of whose functions keeps an SEH personality after optimization gets none of it (`DropUnneededFaultFilter`'s rule), so `return 42` still imports only `ExitProcess` (and against the core's DLL keeps the process's `__nc_fault_filter` while dropping its own conversion, so it imports only kernel32 and the core, with `NativeCore.dll` converting faults in its own code). As built, the rule asks whether a function with a personality that invokes anything is reached from what the loader and other images see of the module (its functions and variables neither internal nor private), not through the filter's and the conversion's own functions and globals (`ReachesInvoke`), since `__nc_fault_throw` reaches the failure class's constructor, which has invokes of its own; where it drops them, LLVM's `globaldce` then removes what only they reached. With `$start`'s region dropped (5.4, item 9), `return 42` at `-O2` is 3,584 bytes and imports only `ExitProcess`. Each image's slot readers (`__nc_slot.<n>`) are also `ImageOwn`, since they are numbered per image by LLVM type.

### 5.11 Mixed programs and the neutral failures

Until "Across" slice 8 (`pascal-csharp-across-draft.md`, sections 4 and 8.8), a joined program's failures are its own language's, so a fault converts into the program's language's class wherever it happens. `AccessViolation` joins the language-neutral failures that slice 8 designs (the user's answer 1a under TO-DO "Modules: "Across" Slice 6, Pascal Using C#"). The table slice 8 writes must decide this case: Pascal's `EAccessViolation` stands for two neutral failures, `NullReference` and `AccessViolation`, where C# has `NullReferenceException` for the first and no class for the second.

## 6. How it is built

### 6.1 HNIR, format 40

Built as format 40, 37, 38 and 39 having been taken first (section 8).

- `Failure.AccessViolation`, after the enumeration's other values, so that the bytes keep theirs.
- `FailureClass.FaultConstructor` (a function's name, or null): a constructor of `Class` with four parameters, the receiver, the code address and the data address (`void*`) and the access (`int`: 0 a read, 1 a write, 8 an execution, as `ExceptionInformation[0]`). Verified beside the constructor (NCP0016), listed (`fault`), in the bytes, and kept by pruning with its class.
- The capability `exceptions.faults`: the module's language takes the processor's access violations as its failures (5.2, item 5). A module that declares it, or names a class for `AccessViolation`, or a fault constructor, uses it.
- `Try` is unchanged: the backend tells an asynchronous region from the clauses' classes, the module's failures and the finally blocks (5.4).

### 6.2 The backend

- **The flag** (`Lowering.Functions.cs`, beside `uwtable`): `ModuleFlag("eh-asynch", 1)`, behavior Warning as clang writes it, on every module and part of an image whose module declares `exceptions.faults` (5.3).
- **The regions** (`Lowering\Lowering.Exceptions.cs`): which `try` statements (5.4), the state of the one being lowered in `FunctionState`, the volatile loads and stores, the `try.begin` and `try.end` invokes and the exits, the slot readers and `null_pointer_is_valid` of 5.4.
- **The conversion** (`Kernel\Windows.cs`, `Kernel\X64.cs`, the module's assembly):
  - `__nc_fault_vectored(EXCEPTION_POINTERS*)`, 5.2. It allocates nothing and calls only `RtlLookupFunctionEntry` and `RtlVirtualUnwind`. The redirect: the context's `Rip` is `__nc_fault_entry`, its `Rsp` the frame's stack pointer (the faulting one's, or in 5.2's (b) and (c) the caller's) less 128, aligned to 16; `RCX` the code address, `RDX` the data address, `R8` the access, `R9` the failure, `R10` the address the unwinding goes on from (the faulting instruction's, or the caller's return address), `R11` that frame's stack pointer; the nonvolatile registers as the frame has them (in (b) and (c) as `RtlVirtualUnwind` gives them). It writes nothing to the stack, where Windows' dispatcher still has its records.
  - `__nc_fault_entry`, in the module's assembly as `__chkstk` is: it reserves five words and stores in them `R10` (the address), the thread's `CS`, its flags, `R11` (the stack pointer) and its `SS`, a machine frame, which `.seh_pushframe` then describes; `CS` and `SS` must be the thread's own, since `RtlRestoreContext` may load them. Then it reserves its call frame and calls `__nc_fault_throw`, which never returns. LLVM 23.1.4's assembler takes such a routine and writes its codes (`UWOP_ALLOC_SMALL 40`, `UWOP_PUSH_MACHFRAME` without an error code; `machframe.s`).
  - `__nc_fault_throw(code, data, access, failure)`: allocates the failure's class outside any region, as `__nc_fail.<failure>` does, runs its fault constructor with the addresses, or its plain constructor, clears the mark (also where the constructor raises: its call is an invoke whose cleanup clears it), and raises the object as `throw` does (`RaiseStored`). Never inlined.
- **Imports:** `AddVectoredExceptionHandler`, `RemoveVectoredExceptionHandler`, `RtlLookupFunctionEntry` and `RtlVirtualUnwind` from kernel32, in `Import`'s table and in `NativeCompiler.Linker`'s list.
- `DropUnneededFaultFilter` drops the handler, the entry routine and the throw function where it drops the filter, by the rule of 5.10 as built (`ReachesInvoke`), and then `globaldce` runs (`Backend.Run`, optimized).
- As built besides: the catch bodies' states ended (`EndStates`, 5.4, item 7), and the states around a region where it ends (`EndRegionHere`, item 10); inlining kept from mixing states (`KeepStatesApart`, item 11); the regions without anything left that may fault dropped after optimization, then `simplifycfg`, `globalopt` and `globaldce` (`DropFaultlessRegions`, 5.4, item 9); `__nc_fault_entry`'s two calls with their marks (5.6); the core's and a library's start kept by the function the backend made, since `ExportImage` names a library's again (`_imageStart`).

### 6.3 The C# frontend and the native core

- The frontend declares `exceptions.faults`; its failures are as now, with no class for `AccessViolation`.
- `NativeCore.Startup.Unhandled` returns `0xC0000005` for a `NullReferenceException` that the platform raised: the failure's `$raised` constructor marks it, `0xE0434352` otherwise. As built, the mark is a value of the exception's `_hresult` while the program has set no `HResult` (`ExceptionLifetime.PlatformRaised`, `Exception.PlatformRaised`), not a field of its own, so the object's layout is unchanged. `Startup.Unhandled` keeps the exception before writing it (5.6), and the core's stack traces leave the platform's frames out (`StackTraces.FromFault`).
- The C# Language Reference's 6.4, items 3 and 4; the NCS User Manual's sections 10.3 (the exit codes), 10.4 (unhandled exceptions) and 10.6 (a fault's report); NC-006's amendment.

### 6.4 The Pascal frontend and run-time library

The Pascal line's part (part 2): `DefineFailures` names `AccessViolation` beside `NullReference`, both `EAccessViolation` with the fault constructor `EAccessViolation.$fault`, both the crash constructor without `System.SysUtils`, and the frontend declares `exceptions.faults`. `System.SysUtils` gets the message's routine (5.6), `EExternal.ExceptionRecord`, and the nil object's message. The Pascal Language Reference loses section 16, item 15, and says what section 5.5 loses, the faults in system libraries it does not convert (5.1) and the stack overflow (5.9); the NPAS User Manual follows.

## 7. Cost

**Inside the regions** (measured with clang 23.1.4's `/EHa`, which compiles a `__try` as section 5.4's item 2 does, on the same LLVM; `bench.c`, the best of five runs, on ATLAS while other builds ran): a loop over a megabyte of `int`s in a `try` body ran 4.5 times as long at `/O2` (12 ms against 54 ms for 100 calls: the loop no longer vectorized, its sum and index kept in memory) and 2.1 times as long at `/Od` (68 ms against 143 ms); a loop of calls in a `try` body 1.4 times as long at `/O2` (7 ms against 10 ms) and the same at `/Od`. The code of a region grows where values stay in memory instead of registers. A region that only a `finally` makes (question 2's (b)) costs its `try.begin` and `try.end` (a `nop` each), a `nop` at the start of each of its blocks, and memory accesses for the slots that its finally reads and its body changes; it is measured by part 1 (below).

**Outside the regions** (question 1's (a)): the C# program `Probe.cs` with the core joined (6,300 functions, 603 of them with a personality, 170 with a catch), its IR dumped by the Stage 0 `ncs` (`NATIVE_COMPILER_DUMP_IR`) and compiled by LLVM 23.1.4's `opt -passes=default<O2>` and `llc`, with and without the flag:

| | `.text` | `.xdata` | object |
|---|---|---|---|
| `-O2` without the flag | 275,829 | 26,368 | 772,591 |
| `-O2` with it | 286,837 (+4.0%) | 54,384 (+106%) | 869,573 (+12.6%) |
| `-O0` without the flag | 1,471,435 | 95,656 | 4,046,132 |
| `-O0` with it | 1,488,315 (+1.1%) | 134,712 (+41%) | 4,175,818 (+3.2%) |

At `-O2` the `nop`s went from 2,037 to 8,917, and the register allocation of functions with a personality changed; functions without one compiled the same. LLVM compiled both without complaint, the core's filters, nested funclets and outlined finally blocks among them. The speed outside the regions was not measured; it is expected to change by less than 1% (a `nop` where the EH state changes, and the register allocator's choices).

**The handler**: one call for each exception that the process dispatches, which declines anything but `0xC0000005` at its first compare; nothing on the path without exceptions.

**What part 1 measures and records** in the backend's `implementation.md`: Stage 1's `ncs.exe` and its `.text`, the core's DLL, NativeExecution's and PascalExecution's times, and Stage 2's time (Stage 1 building the compiler, as `Documents\Self-Hosting-Stage-2-Time.md` times it), three runs each with and without the flag and the regions.

## 8. Versions

- **HNIR's format**: 40 (6.1): 37 is "CoreMath" part 1's (`core-math-library-v1-draft.md`), 38 the given results' (`strings-and-lifetime-v1-draft.md`, section 9), and 39 `Function.PreserveNone` and `Invoke.Direct`/`PreserveNone` for tail-call dispatch, which landed first. Every `.nlib` is rebuilt, as for any format change; the `.nlib` container's own version is unchanged.
- **The frontend contract**: 1.0 still (`frontend-contract-v1-draft.md`, section 3.1); the new capability `exceptions.faults` is how a frontend asks for the feature.
- **The object ABI**: unchanged, version 9 as built (`Nlib.AbiVersion`; 8 when this was written, 9 since the given results landed). Nothing that crosses an image changes: object layouts, calls, the exception's code and record, what an image exports. Each image's handler, entry routine, throw function and mark are its own. An image built before part 1 and one built after work together: each converts the faults of its own code, or none, and a converted exception crosses the other's frames at its calls, which are exact either way (4.6).

## 9. The parts

Two, each a task of its own. Part 1 is the platform's and lands first; part 2 is the Pascal line's, after part 1 is in `main`.

### Part 1, the platform's: a fault as the platform's exception

- HNIR format 40 (6.1): `Failure.AccessViolation`, `FailureClass.FaultConstructor`, the capability `exceptions.faults`; the verifier, the listing, the bytes, pruning.
- The backend (6.2): the flag on every module and part of an image that converts faults (5.3); the asynchronous regions (5.4); the conversion (5.2), with `__nc_fault_vectored`, `__nc_fault_entry`, `__nc_fault_throw` and the mark; its installation and removal in each image (5.10); the imports and the linker's list; `DropUnneededFaultFilter`.
- The C# frontend and the core (6.3): `exceptions.faults` declared; `Startup.Unhandled`'s exit code.
- Documents: the C# Language Reference (6.4, items 3 and 4), the NCS User Manual (10.3, 10.4 and 10.6), NC-006's amendment, the backend's and HNIR's `implementation.md`; this draft's section 7 completed with part 1's measurements.
- Its own order inside its branch, each step with NativeExecution passing: the flag alone first (nothing converts, so nothing behaves otherwise, and the measurements of its cost are taken), then HNIR and the regions, then the conversion.

Checks:
- IRVerifier: a fault constructor accepted, and refused where it is not a constructor of the class with those four parameters (NCP0016); the listing and the bytes round-trip.
- NativeExecution, a new program `fault-exceptions`, run on the CLR and natively at `-O0` and `-O2`, the same output and exit code each: a read and a write through null and at 8 and `0xFFFC` in the `try`'s own code, caught by `catch (NullReferenceException)`, `catch (SystemException)`, `catch (Exception)` and `catch`; a local the `try` changed before the fault, read in the handler, after the `try` and in a `finally` around it; the faulting method's own `finally` and its callers' running before the `catch`; a fault in a callee, `NoInlining` and inlinable, in a lambda the core calls (`List<T>.ForEach`), on a thread and in the pool's work, caught there; a `when` that declines, the fault going on to the caller; a fault inside a `finally` while another exception unwinds, replacing it; a fault inside a `when`, which makes it false; an unhandled one, with .NET's text and `0xC0000005`; `Buffer.MemoryCopy` from a null pointer (5.2's (b)) and a call through a null function pointer (5.2's (c)).
- NativeExecution as it is: `hardware-fault-no-unwinding` (64 KB and above, unchanged), `fault-report`, `unwind-data`; the whole suite with the flag; a client against the core's DLL (`--shared-core`) faulting in its own code and in the core's (a core method given a null pointer); a `--target dll` that a program loads, faulting in its own code and catching it there; `return 42` importing only `ExitProcess`.
- SelfHost Stage 1, and `--stage2` (a change of the compiler in `src`); PascalExecution and PascalNative unchanged (npas does not declare the capability yet).

As built, the checks depart from this list where the platform or the CLR could not give them: `Buffer.MemoryCopy` is not in the core, so the copy from a null pointer is `Unsafe.CopyBlock`, which LLVM makes a call of `memcpy` at `-O2` (5.2's (b)); the call through a null function pointer is checked natively alone (the native program raises and catches `NullReferenceException`, exit 42), since .NET 10 ends the process with its fatal error there; the copy runs at null and 8 only, below a page, where a 4 KB copy faults at its first byte. `debug-information-same-code` compares the non-`nop` instruction stream of every function because of LLVM 23.1.4's `AsmPrinter` `eh-asynch` + `DBG_VALUE` `nop` bug (4, item 8). And `unhandled-deep` was added: an exception thrown 40 calls deep, unhandled, written as .NET writes it (5.6); and `exception-states`, native-only, for the states of 4, item 9: a catch after a region takes its exception before the function's releases run, a filter's condition that calls a routine with releases of its own runs them, and a `finally` and the catches around calls of routines with catches of their own run once (it failed at `-O0` and `-O2` without 5.4's items 10 and 11). `fault-exceptions` faults in the core's code too (`Encoding.GetString` given 8 and `0xFFFC`), which a client against the core's DLL runs in the DLL. `empty-finally-region`, native-only, compiles a `try` with an empty `finally` inside another's region, whose cleanup LLVM removed until 5.4's item 10 kept it (LLVM crashed at `-O2`), and runs each `finally` once.

Done when it has landed in `main` and main's checks have passed on it.

### Part 2, the Pascal line's: EAccessViolation for any bad address, as dcc64 (built)

- npas declares `exceptions.faults` (`PascalFrontend.Descriptor` and `Lowerer.cs`); `DefineFailures` (`Lowerer.Exceptions.cs`) names `AccessViolation` beside `NullReference`, both `EAccessViolation` with the fault constructor `EAccessViolation.$fault` (and `$failure` for platform-checked nil objects), both the crash constructor (`0xC0000005`) without `System.SysUtils`.
- `System.SysUtils`: `ModuleAt`, `FormatAccessViolation` and `_AccessViolation` build the message of 3.1 from the addresses in Native Pascal of its own (the module by the code address's allocation base via `GetModuleHandleExW`, the program's own file name where there is none, the offset, `Read`, `Write` or `Execution`); `_Raising` is given the code address so `ExceptAddr` is the faulting instruction's (and `ExceptionRaising` strips `__nc_fault_entry`'s `FAULTAT`/`FAULTIN` frames as `NativeCore`'s `StackTraces.FromFault` does, passing `EExternal.ExceptionRecord` to `RaisingException` on first raise); `EExternal.ExceptionRecord` points to `FRecord: TExceptionRecord` held on the exception; nil objects checked by the platform format the same message for `Read` of address 0 at the raise's address (5.6).
- The Pascal Language Reference: section 16, item 15, removed; section 5, items 2, 3, 6 and 7 updated (`EAccessViolation` for a read, a write or an execution at any bad address, with its message and `EExternal.ExceptionRecord`; what section 5.5 loses; faults in system libraries that are not converted; the nil object's message; `EStackOverflow`). The NPAS User Manual (sections 6.3 and 7) updated.

Checks (all passed on `claude/pas-av-part2`):
- PascalExecution, against dcc64 37.0's output (addresses and offsets masked), at `-O0`, `-O2`, and `-O0` against the run-time library's `.nlib`s: `AccessViolation` (read through nil, write at 8, read at `$0000123456780000`, call through a nil procedural variable and through a bad one, `Move` from nil, `WStrLen(nil)` and `StrLen(Pointer(8))` via `wcslen` at `-O2`, caught in the same routine by `on E: EAccessViolation`, `on E: EExternal`, `on E: Exception` and bare `except`, `E.ClassType` and `ClassParent` chain, `ExceptAddr` equal to the message's address, `EExternal.ExceptionRecord`, nil object message, and a fault in a routine with a `finally` and a string local caught by its caller with `finally` running first; note: dcc64 37.0's `System.SysUtils.StrLen(nil)` returns 0 while `System.WideStrUtils.WStrLen(nil)` and `StrLen(Pointer(8))` raise `EAccessViolation`, so `AccessViolation` checks `WStrLen(nil)` and `StrLen(Pointer(8))` matching dcc64 37.0 and `StrLen(nil)` is checked separately in `PascalExecution`), `AccessViolationWithoutSysUtils` (exit code `0xC0000005` after the `finally` parts), `UnhandledAccessViolation` (the two lines on the standard error, stack trace starting at the faulting routine with `-g`, exit code 1, `finally` first, at `-O0` and `-O2`), and `NilPointerStore` and `NilPointerWithRead` updated to dcc64's outcome.
- `PascalParser`, `PascalSemantics`, `FrontendContract`, `IRVerifier`, `PascalNative`, and targeted `PascalExecution`.

Done when it has landed in `main` and main's checks have passed on it, and TO-DO-PAS "Native Pascal: EAccessViolation Through a Nil Typed Pointer" is done with it.

### Under the other answers

- Question 1's (b): part 1's flag goes on a part of the asynchronous functions alone, and part 1 adds the image's tables of its asynchronous and kernel functions and the vectored handler's skipping of frames (5.3), with checks of a fault between two calls of a routine with a cleanup, outside a region, which must leak and not release twice.
- Question 2's (a): part 1 makes regions of the first and third rules of 5.4 alone, and the checks of the faulting method's own `finally` go: on the CLR it runs, natively it does not, a difference the C# Language Reference records, as the Pascal one does.

## 10. What later work takes

- Pascal's `EStackOverflow` (5.9), if wanted: a task of its own, with the stack's reserve, the guard page put back, and C# unchanged.
- Faults inside system libraries converted where they reach a handler of the program (5.1), as Delphi does: by the filters, beside the redirect, if a program needs it.
- The null checks left to the processor (5.7), as an optimization once a fault's cost outside regions is measured.
- An opt-out for generated `try` statements whose regions cost more than they give, such as an async method's `MoveNext`, whose catch around the whole body makes it a region: if part 1's measurements show it matters.
- TO-DO "Platform: A Native Program's Fault Report by Default", for what does not convert (5.8).
- "Across" slice 8's table of neutral failures, with `AccessViolation` and its case (5.11).

## 11. Questions

Question 1, whether the exact tables cost all code or only the code with such `try` blocks.

The situation: to turn a fault into an exception safely, LLVM's tables must say exactly which instructions each `finally` and each release of a string covers. LLVM does that with a switch that applies to a whole module, not to single functions. In this routine:

```pascal
S := Format('%d', [N]);   // a call
X := P^;                   // faults
Log(S);                    // a call
```

without the switch, LLVM's table counts `X := P^` as part of the two calls' range, so the cleanup that releases `S` would run with the value `S` had before the first call: a double release, memory corruption. With it, the fault is outside every range: that routine's cleanup does not run (`S` leaks), and the routines above it unwind as for any exception.

What is decided: whether the switch is on for all of a program's code, or only for the functions that have `try` blocks taking the fault.

- (a) On everywhere: simple, and LLVM's own exact tables. Every program's code grows by about 4% at `-O2` (its exception data doubles), outside `try` blocks too; its speed outside them is expected to change by under 1%, to be measured.
- (b) Only on the functions with such `try` blocks: the code outside them unchanged, as your answer said. The platform's fault handler then has to find, at each fault, the frames whose tables would be wrong there and skip them: more code in the platform and more to test, for the same behaviour.

Recommended: (a). It gives the same behaviour with much less to get right, and the measured cost is code size more than speed. Answered by the user on 2026-11-30: (a), exact tables and `eh-asynch` in every module.

Implementation: the switch is LLVM's module flag `eh-asynch`; (b) needs tables of the image's functions and their scope tables read at the fault.

Question 2, whether a `finally` runs for a fault in its own routine.

The situation: in Delphi and on .NET, a `finally` runs when a fault happens inside its `try`, also when the fault is in the same routine:

```pascal
L := TStringList.Create;
try
  L.Add(PChar(P)^);   // faults, P is nil
finally
  L.Free;              // Delphi runs this before the caller's except takes the fault
end;
```

Your answer put the extra cost only in `try` blocks that have a handler for the fault (an `except` or a `catch`).

What is decided: whether `try … finally` blocks are also compiled so that their `finally` runs for a fault in their own routine.

- (a) No: only `try` blocks with a handler for the fault. A `finally` runs for a fault in a routine it calls, but not for one in its own routine's code, nor in a small routine the optimizer copied into it, so at `-O2` whether it runs can depend on the optimizer.
- (b) Yes: every `try … finally` too, C#'s `using`, `foreach` and `lock` among them. A `finally` always runs when a fault happens inside its `try`, as in Delphi and on .NET. The cost: a small fixed cost for each such `try`, and inside it the variables that the `finally` reads and the `try` changes are kept in memory instead of registers.

Recommended: (b). It makes a `finally` dependable and independent of the optimizer, and most `finally` blocks only free an object made before the `try`, which costs nothing more. Answered by the user on 2026-11-30: (b), every `try … finally` compiled so that its `finally` runs for a fault in its own routine.

Under either, what stays lost is the platform's own release of the strings, dynamic arrays and interfaces held by the routine where the fault happened: they leak (section 5.5).

## 12. Related documents

- `exception-lifetime-v1-draft.md`: who frees the exceptions this design raises.
- `pascal-csharp-across-draft.md`, sections 4 and 8.8: the built-in failures across languages, "Across" slice 8.
- `native-debug-info-v1-draft.md`: the fault report's places and stack traces.
- `object-abi-v1-draft.md`: images and DLLs (5.10, 8).
- `target-portability-note.md`, section 3: `Kernel\Windows.cs` and `Kernel\X64.cs`, where the handler and the entry routine go.
- `Documents\decisions\NC-006-native-exceptions.md`: the rule this design replaces.

## Appendix A. The probes

Scratch copies on 2026-11-29, outside the repository (`D:\Temp\avprobe`); nothing of them is in the repository but the observable output quoted above.

- **LLVM** (`toolchains\LLVM-23.1.4\bin`): `seh1.c` and `seh2.c` compiled by `clang.exe`/`clang-cl.exe` with and without `-fasync-exceptions`/`/EHa`, to IR and to programs (the Windows SDK and MSVC's libraries for the C runtime), at `/O2` and `/Od`; hand-written IR (`flag1.ll`, `flag2.ll`, `async2.ll`, `infer.ll`) through `opt -passes=default<O2>` and `llc` at `-O0` and `-O2`, with and without the flag, their assembly's scope tables read; `machframe.s` assembled and its unwind data dumped (`llvm-objdump --unwind-info`, `-s -j .xdata`); `bench.c` timed.
- **The backend's IR**: `Probe.cs` built by a copy of `main`'s Stage 0 `ncs` (taken at 20:38, run with `NATIVE_COMPILER_LLVM` and `NATIVE_COMPILER_CORE`), `NATIVE_COMPILER_DUMP_IR` set, at `-O0`; the IR compiled as section 7 says.
- **dcc64 37.0** (`AvProbe.dpr`, `AvUnhandled.dpr`, `AvNoSysUtils.dpr`), black-box: compiled for Win64 as console programs, run with the standard output and error captured and the exit code read.
- **.NET 10** (`AvNet.csproj`, `net10.0`, unsafe code): run in the modes `caught`, `high`, `unhandled`, `thrown` and `length`, the exit codes read.
- **Part 1's** (2026-11-30, in the session's scratch folder, outside the repository): `nop-plain.ll` and `nop-debug.ll` (4, item 8) through `llc -O2`, their assembly and disassembly compared; the `fault-exceptions` program built by part 1's Stage 0 `ncs` with `-g` at `-O0` and `-O2` and run; `Deep.cs` (an exception thrown 40 calls deep, unhandled) built by `main`'s Stage 0 `ncs` (2d491ed3f) at `-O0`.
