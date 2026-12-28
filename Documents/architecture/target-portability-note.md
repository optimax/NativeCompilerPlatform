# Target Portability — Note

**Status:** Historical architecture note (originally proposed 2026-11-16, from `Documents\DevTools-Audit.md`, sections 7.1 and 2.7). Its target-neutrality boundaries and `TargetDescription` design have since been realized in `main` for Windows (`win-x64`, `win-arm64` preview, `win-x86`; `Documents\architecture\win32-target-v1-draft.md`), macOS (`macos-arm64`, `macos-x64`, `macos-universal`; `Documents\architecture\macos-target-v1-draft.md`), and Linux (`linux-x64`, `linux-arm64`; `Documents\architecture\linux-target-v1-draft.md`) (Plan §16, item 14; `Documents\DevTools-Project-Goals.md`). The text below is preserved as the original analysis of where Windows assumptions lived before multi-target support was built.

## 1. Where Windows x64 is assumed today

The only seam is `BackendOptions.TargetTriple` (`x86_64-pc-windows-msvc`). Everything else assumes Windows x64 (the audit's section 7.1):

- **The processor.** The backend creates its target machine for the CPU `x86-64` and initializes only LLVM's X86 target; the versions of functions for FMA read CPUID and XGETBV.
- **Exceptions.** Windows SEH: `__C_specific_handler` as the personality, funclets, filter functions, `RaiseException` and `RaiseFailFastException`, the process's unhandled-exception filter.
- **The runtime kernel.** The `__nc_*` functions the backend writes call kernel32 directly (the heap, virtual memory, slim reader/writer locks, `Sleep`, the thread's id and stack limits, the standard error, `ExitProcess`).
- **Images.** PE/COFF and `lld-link`: `__nc_entry` ending in `ExitProcess`, `DllMain`, exports, `dllimport`, `__ImageBase`, the TLS directory (`_tls_used`), `__chkstk` and `_fltused`, COMDATs for `/opt:icf`; the linker's fixed import libraries of `kernel32`, `ntdll` and `icu` (`Linker.cs`).
- **HNIR.** COM interfaces (`InterfaceDef.ComId`) and exports (`Export`) are defined by Windows x64's calling convention; the verifier's `ForTheSystem` checks what a system function takes by it; `SystemValueKind.ImageBase` is the module handle and `Module.LibraryNotification` gets `DllMain`'s reasons. The object ABI v1 counts in words of 8 bytes (`object-abi-v1-draft.md`).
- **The libraries.** The native core declares the system's functions in classes of their own (`NativeCore.Kernel32`, `User32`, `Advapi32`, `Secur32`, `Shell32`, `Ole32`, `NtDll`, `Bcrypt`, `Icu`; the C# frontend's `NativeCore.SystemLibraryOf`) and calls them from 37 of its files; its cultures come from Windows' `icu.dll`. The Pascal run-time library calls Windows too.

## 2. What stays target-neutral

**HNIR** describes what a program means, not how a target runs it:

- Types by their meaning and width: the primitives with their sizes, `nint` and `nuint` as the target's pointer width (never "8"), pointers, structs, classes, interfaces, delegates, strings and arrays. Sizes and offsets are the backend's, computed from the target's data layout (`LayoutSize`); a frontend computes one only where its language's own layout rules ask for it (Pascal's records, laid out as dcc64 lays them out), and then from the target's data layout (section 4), not from constants.
- Exceptions as structured regions (try, filter, catch, finally) and `Throw`, `Rethrow` and `FailFast`; never SEH's codes, funclets or filters, which are the backend's lowering of them.
- Ownership and lifetime operations (`Retain`, `Release`, `Free`, regions), generics as templates or specializations, first-use initialization, the process's values as `SystemValue` (the tick count, the processor count).
- The system's functions as imports by library and name (`ImportLibrary`, `ImportName`): the names are the frontend's and its library's, not HNIR's.

What HNIR has that is Windows' (section 1) is allowed there because each is a Windows feature a language asks for by name: COM interfaces, exports in the system's convention, `ImageBase`, the library notification, imports by ordinal. None of them is a capability a module declares today (the platform's are `Verifier.PlatformCapabilities`); each should become one, so that another target can refuse a module that uses it, and none may become the way a neutral feature is expressed.

**The frontend contract** gives a frontend nothing of the target but what its language must see: conditional compilation (`OperatingSystem.IsWindows()`, Pascal's `{$IFDEF MSWINDOWS}` and `{$IFDEF WIN64}`), the pointer width (`sizeof(nint)`, Pascal's `NativeInt`), and a language's own layout rules where they depend on the target. Today it gives none of these: the C# frontend and the Pascal frontend assume Windows x64 themselves. They come from the target description (section 4).

## 3. Where target-specific code belongs

### 3.1 The runtime kernel, a layer of its own (built)

The kernel is what every image's code calls and no frontend writes. It is in `src\core\NativeCompiler.LLVM\Kernel`, files of the partial class `Lowering`, moved there unchanged from `Backend.cs` (the backend emits the same IR and objects):

| File | What |
|---|---|
| `Kernel.cs` | The layer's description, and the helpers its functions are built with (`RuntimeFunction`, `BlockOf`, `CallIn`, `AtomicLoad`, `IsNegative`, `TrapIn`) |
| `Counting.cs` | The count of live objects, the runtime's helpers made at a string's first use (`EnsureRuntime`, `EmitRuntime`), `__nc_retain`, `__nc_release`, `__nc_iretain`, `__nc_irelease` |
| `Strings.cs` | `__nc_string_new`, `__nc_concat`, `__nc_string_equals` |
| `Arrays.cs` | `__nc_array_new`, `__nc_array_destroy`, `__nc_array_destroy.T`, `__nc_array_resize.T` |
| `Delegates.cs` | The delegates' descriptor and destroy, combined delegates (`__nc_invoke_all.N`, `__nc_delegate_combine`, `__nc_delegate_remove`, `__nc_delegate_equal`), `__nc_delegate_equals`, `__nc_delegate_hash` |
| `TypeTests.cs` | `__nc_is_instance`, array covariance (`__nc_is_array.E`, `__nc_store_ok.E`, `__nc_assignable`), the interface lookups (`__nc_as.I`, `__nc_interface_of`) and the interface maps |
| `Objects.cs` | A class's object allocated (`Allocate`) and freed (`FreeObject`) |
| `Threads.cs` | `__nc_first_use_begin` |
| `Arithmetic.cs` | `__nc_fmod` |
| `Trace.cs` | The checks of frees under `BackendOptions.Trace` |
| `Regions.cs` | Regions (moved from the project's root, unchanged) |
| `Windows.cs` | Windows' part: `Import` and `CallImport`, the one table of the kernel32 and ntdll functions the backend calls and their signatures; the TLS directory, `__nc_stack_available`, `__nc_native_filter`, the fail fast's record, `__nc_fault_filter` and its installation, the executable's path |
| `X64.cs` | The processor's part: `__nc_fma.f64` and `.f32`, `__nc_processor_features` by CPUID and XGETBV |

The kernel's other files reach Windows only through `Import` and `CallImport`, by the Windows function's name. One exception remains in the kernel: `Trace.cs`'s `TraceOutput` declares `GetStdHandle` and `WriteFile` itself, as the code generation's `TraceWrite` and `Images.cs`'s `WriteStandardError` do outside it, and `WideCharToMultiByte`, which writes a freed counted object's type name as UTF-8.

The next step, when a second target comes and not before: the kernel's files call the target's services by what they do, not by Windows' names (allocate zeroed bytes, reallocate, free; reserve, commit and release address space; a reader-writer lock; sleep; the thread's id; the stack's limits; write to the standard error; end the process), and `Windows.cs` becomes the Windows implementation of an interface of those services, one implementation per target chosen by the target description (section 4). The regions' escape scan walks the process heap (`HeapWalk`), which has no portable counterpart: on another target the kernel would keep its own list of the heap blocks that are objects. The partial class keeps the move mechanical for now, so that branches that change the backend rebase onto it.

### 3.2 The backend's code generation

What remains Windows' in `Backend.cs`, `Lowering\Lowering.Exceptions.cs`, `Lowering\Lowering.Entry.cs`, `Images.cs`, `Com.cs` and `Sections.cs` is the code generation of Windows' features, and stays there until a second target: the SEH lowering (`TryCatch`, `TryFinally`, `EmitFilter`, `OutlineFinally`, `Raise`; `Lowering.Exceptions.cs`), the entry (`EmitEntry`, `EmitDllEntry`, `EmitExports`; `Lowering.Entry.cs`), images and their imports (`Images.cs`), COM (`Com.cs`), the COMDATs (`Sections.cs`), `__chkstk` and `_fltused`, the CPU named in `Run` and `CompilePart`. A second target would get its exception lowering as a second implementation of the same HNIR regions (LLVM's Itanium-style landing pads on ELF targets), not as a change of HNIR.

### 3.3 The linker

`NativeCompiler.Linker` writes the import libraries of `kernel32`, `ntdll` and `icu` from fixed lists and runs `lld-link`. Its lists are the target's: they belong to the target description's system libraries (section 4), and another target's linker flavor (`ld.lld`, `ld64.lld`) would be a second link step behind the same `Linker.Link`.

### 3.4 The core's and the run-time library's calls of the system

The native core's calls of Windows go behind one platform-abstraction layer, as .NET's own do: the declarations stay in their classes (`NativeCore.Kernel32` and its kin, the analog of .NET's `Interop.Kernel32`), and the code that calls them moves, file by file, into parts named for the system (`ConsolePal.Windows.cs`, `FileSystem.Windows.cs`), beside parts that hold what is the same everywhere, so that another system adds its own parts (`*.Unix.cs`). The 37 files that call `Kernel32.` and its kin directly are not moved now: moving them is not trivial, and nothing needs it while Windows is the only target. New core code that calls the system puts that call in such a part. The Pascal run-time library would do the same with units or include files per system, as Delphi's and Free Pascal's do.

## 4. How a target is described

A `TargetDescription` is one record the driver makes from the target's name and hands to every stage that needs it. What it holds, and who reads it:

| Part | What | Read by |
|---|---|---|
| Triple | `x86_64-pc-windows-msvc` | the backend (LLVM's target), the driver |
| Processor | the CPU and its baseline features (`x86-64`), and the features of the versions it may make (FMA3) | the backend, `X64.cs` |
| Data layout | pointer width, endianness, the alignment of each primitive; the stack's alignment | the frontends (pointer width, a language's layout rules), the backend (LLVM's data layout, which it already takes from the target machine) |
| Operating system | its name and version, for conditional compilation and for the kernel's implementation (section 3.1) | the frontends, the kernel |
| Exception model | SEH funclets, or landing pads | the backend's lowering of HNIR's regions |
| Image format and linker | PE/COFF and `lld-link`, or ELF and `ld.lld`; executable, DLL, and their entry | the backend (`Images.cs`), the linker |
| System libraries | the libraries and functions the kernel imports, and where the language's own declarations go (`kernel32`, `ntdll`, `icu`) | the linker, the frontends' system-library mapping |
| The system's calling convention | how a system function, an export, a native delegate and a COM method take their arguments | the verifier (`ForTheSystem`, exports, COM), the backend |
| The system's text | UTF-16 (`W` functions) or UTF-8 | the core's and the run-time library's system parts |
| Object ABI version | the layout the images agree on (`Nlib.AbiVersion`) | `.nlib`s and DLLs |

The frontend contract draft (`frontend-contract-v1-draft.md`, section 2) sketched `FrontendOptions.Target` as a `TargetDescription` ("x86_64-pc-windows-msvc, ABI version"), never built: `FrontendOptions` has no target today. It is the same record: a frontend would read the triple, the operating system, the data layout and the system libraries from it; the backend would read it in place of `BackendOptions.TargetTriple`; a `.nlib` would record the target it was built for beside its ABI version, and a build would refuse one of another target. The audit's recommendation 10.2, item 10, puts it in the contract.

## 5. Rules until a second target

1. No new Windows name in HNIR, the verifier, the specializer, LNIR or the frontend contract. A Windows feature a language needs by name (as COM was) gets its own HNIR form, documented as Windows' (and a capability, once section 2's are), never the neutral form of something else.
2. A new kernel function goes in `Kernel\`. It calls Windows only through `Import` and `CallImport` (adding the function to `Windows.cs`'s table and to the linker's list, as the backend's `implementation.md`, Imports, says), and emission that exists only for Windows goes in `Windows.cs`, only for the processor in `X64.cs`.
3. No frontend constant of a size or offset that depends on the pointer width or the target's alignment, but through the target's data layout once there is a description (section 4); until then such a constant names itself as Windows x64's.
4. New core code that calls the system goes in a part of its own (section 3.4).

## 6. A second target, when it comes

In order, each its own task: the `TargetDescription` in the driver and the contract (section 4); the kernel's services as an interface with Windows' implementation (section 3.1); the core's system parts (section 3.4); then the target itself: its kernel implementation, exception lowering, images and link step.

## 7. Open points

- Which second target, and when: the goals say "ultimately, x86 and non-Windows platforms"; nothing is decided (Plan §16, item 14).
- A 32-bit target changes the object ABI's words (`object-abi-v1-draft.md`) and needs its own ABI version.
- NC-009 ("portability assessment") is about Roslyn's source, not about targets; it is unaffected.
