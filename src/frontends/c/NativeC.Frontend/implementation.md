# NativeC.Frontend — Implementation

The Native C frontend: Caesar's trees to HNIR through the frontend contract. The design is `Documents\architecture\native-c-v1-draft.md`, sections 4 to 6; the state is in this folder's `HANDOFF.md`.

## Rules

- **It is the only project that knows both Caesar and HNIR.** Nothing in `src\core` knows C; what C would need of it is the design's section 9, and the user's to decide.
- **One walk.** `Lowerer` reads a translation unit's tree once, types and code together. `CProgram` holds what the units share: functions and static objects by their external names, strings, the blocks' structs, and the module they become (`Finish`).
- **An operand's node has no side effects.** What an expression does is written as statements as it is met (`Emit`), and its value kept in a local where it must not change (`Kept`), so an `Operand`'s node can be read later, once. C's sequence points allow it. What may not run (`&&`, `||`, `?:`) is lowered `Apart`, and is a jump only where it wrote statements.
- **A function is one list of statements** with labels and jumps, never nested, which `goto` into a block and `case` labels anywhere need. After a jump nothing is written until a label (`reachable`).
- **An error once:** a wrong expression is `Wrong`, a wrong type `unknown`, of which nothing more is said. The diagnostics are `NCC12xx` (`DiagnosticIds`). A source with syntax errors is not lowered.

## Types and Memory

- `TargetLayout` has the target's sizes and alignments, `long` and `wchar_t` among them, and lays structs out, bit-fields by Microsoft's rule on Windows and System V's elsewhere, `#pragma pack` and `_Alignas` heeded.
- Every pointer is a `void*` in HNIR, and `_Bool` a byte of 0 or 1. A struct, a union or an array is a block: an HNIR struct of one buffer, named by its size and alignment. Members and elements are places at an address (`Within`, `Nodes.At`).
- An aggregate passed by value to a function of another library is passed as that block, which is right on Windows; System V and AArch64 pass structs of floats in other registers, which a block does not say. Within a program it does not matter.
- Static data is bytes (`Global.Data`), and the addresses in it (`Relocation`) are stored by a data initializer.

## Functions

- HNIR names are C's with `c.` before them, so that no function of a program is taken for LLVM's or the kernel's (`memcpy`); a static one's has a number too.
- A variadic function has one more HNIR parameter, the address of its unnamed arguments, eight bytes each and more for a struct; `va_list` is a pointer into them.
- `[[nc::import("kernel32", "WriteFile")]]` before a declaration imports a function from a system library; the second name may be left out.
- The C library's sources (`CFrontend.LibraryFolder`) are translation units added after the program's: those that define what is used and not defined (`CProgram.Missing`), whose definitions give way to the program's. The program starts in the library's `__nc_start`, which calls `__nc_main`, made of the program's `main` with the arguments that one takes. Without a library folder `main` is called with none.
- Two struct tags of one unit are two types; those of two units are one where they are written alike (`StructTag.Unit`).
- `[[nc::math("cr_sin")]]` before a declaration makes the function the correctly rounded math library's of that name and of the declaration's types: `MathLibrary` finds `CoreMath.nlib` beside `nc` or in the native core's cache folder, a function of the program calls its function, and its code is joined after the program's (`FrontendResult.Join`), only where one is used. `nc` never makes the library: a C# build does, or a layout has it. Without it such a function is `NCC1214`. `__builtin_sqrt` and `__builtin_fmod` are HNIR's square root and remainder.
- An `inline` function that is not `extern` is its unit's own.

## Refused by Name

Variable-length arrays, complex numbers, alignments above 16 and `_Alignas` of a variable, `volatile` and `_Atomic` objects that are not scalars of 4 or 8 bytes, compound assignments to `_Atomic` objects, and initializers of `_Thread_local` ones other than numbers and zeros (`NCC1205`).

## Checks

`tests\CExecution` returns 1 if any check fails. `programs`: C sources built at `-O0` and `-O2` and run, `name2.c` the second unit of `name.c`; each checks itself with `CHECK` and returns the line of the first check that fails. `errors`: wrong sources, whose messages must be their `.expected`; `--update` writes them, and they are to be read before they are committed. That a program's checks are right C is seen by building it with another compiler: the pinned `clang.exe` with `-std=c17 -ffreestanding -nostdlib`, as was done for each of them on 2026-12-29.
