# Native C — Design (v1 draft)

**Status:** proposed, 2026-12-29. The user approved the goal, the names `nc` and **Caesar**, and that C gets a parser library of its own (TO-DO "Native C Compiler"). The user also decided the dialect (section 2), whose C library it uses (section 7) and that the platform is extended for it (section 9). Everything else here is a proposal.

Native C is the platform's third language: standard C compiled to native executables and DLLs by the same platform as Native C# and Native Pascal, for the same targets, without a C runtime, an SDK or another compiler.

# 1. What Is Built

| Piece | Folder | What |
|---|---|---|
| **Caesar** | `src\frontends\c\NativeC.Parser` | C source to a full-fidelity syntax tree: the preprocessor, the lexer, the parser. It references nothing of the platform, as Roslyn and Aster do not (section 3) |
| The C frontend | `src\frontends\c\NativeC.Frontend` | Caesar's trees to types and symbols, then to HNIR (sections 4 to 6) |
| The C library | `src\frontends\c\NativeC.Helpers` | the standard headers and the library's source, written in C (section 7) |
| **`nc`** | `src\frontends\c\NativeC.Compiler` | the command line, over the platform's `Tool` (section 8) |
| The checks | `tests\CaesarParser`, `tests\CExecution`, `tests\CNative` | the parser's; C programs built, run and compared; `nc` built natively by Stage 0 |

The assembly names follow Pascal's (`NativePascal.Parser` holds Aster); Caesar's namespace is `NativeC.Caesar`.

# 2. The Dialect

**Decided** (the user, 2026-12-29, TO-DO "Native C: The Dialect", answer (a)): C17, with what C23 adds that cannot break an older program.

- **C17** (ISO/IEC 9899:2018), hosted. `__STDC_VERSION__` is `201710L`.
- Of C23, what is cheap and unambiguous: binary literals and digit separators, `static_assert` without a message, empty initializers `{}`, `[[attributes]]` read and ignored. Keywords that C23 adds (`bool`, `true`, `nullptr`) stay identifiers, so that C17 programs that define them keep compiling.
- The implementation-defined choices are those of the target's own C compiler where programs notice them: `char` is signed; `int` is 32 bits; `long` is 32 bits on Windows and 64 on macOS and Linux; `wchar_t` is 16 bits unsigned on Windows and 32 elsewhere; `>>` of a negative number is arithmetic.
- Signed overflow wraps, and a load through null is the processor's fault (HNIR's `NullPointersFault`): undefined in C, defined here, so that the optimizer never removes code because of either.
- Left out, each refused by name with an error: `_Complex` and `_Imaginary` (optional in C17: `__STDC_NO_COMPLEX__` is defined), variable-length arrays at first (optional too: `__STDC_NO_VLA__`), inline assembly, K&R definitions' unchecked calls beyond what C17 says of them.

# 3. Caesar

What Aster's rules say holds for Caesar (`src\frontends\pascal\NativePascal.Parser\implementation.md`): no references, full fidelity, trees immutable and built bottom-up, diagnostics on tokens, trivia and nodes, no recursion in walks, compilable natively (no reflection, no LINQ or capturing lambdas per token). What is C's own:

- **Translation phases.** Trigraphs are not replaced (C23 removes them; compilers ignore them by default). A backslash at a line's end splices the line: the splice stays in the token's text, and `ValueText` leaves it out.
- **Preprocessing tokens first.** The lexer gives preprocessing tokens; the preprocessor expands them (object- and function-like macros, `#`, `##`, `__VA_ARGS__`, hide sets as the standard's example 6.10.3.5 needs) and reads the directives; only then are identifiers matched with keywords and numbers and strings given values.
- **Fidelity through macros.** A directive, a macro's use and text a conditional leaves out are trivia of the token after them, so the tokens' full texts put together are the file. A token a macro made carries its origin: where its text was written, and where the macro was used. Diagnostics are reported at the use.
- **Includes** are spliced as Aster splices them: each token's `Source` is its own file.
- **`typedef` names.** C cannot be parsed without knowing which identifiers are types. The parser keeps the scopes of ordinary identifiers for that alone: a name declared as a `typedef` is a type name until its scope ends or an inner declaration hides it. Everything else about names is the binder's.
- **Node classes** are generated from a `Syntax.txt` by the tool that writes Aster's, given the language's folder.

# 4. Types and Memory

- C's types are the frontend's own (`CType`): their sizes, alignments and members' offsets are computed by it for the target, as its C compiler lays them out, bit-fields included (Microsoft's rule on Windows, the System V rule elsewhere).
- A scalar is its HNIR primitive, or a pointer. `void*`, pointers to incomplete types and pointers to functions are `void*` in HNIR.
- A struct, a union or an array is a **block of memory**: an HNIR struct with faithful fields where HNIR can say them, so that the C ABI passes it right (`SystemAbi.cs`), and otherwise one fixed buffer of its size and alignment. Members and elements are reached by an address and an offset (`Deref` of a typed pointer), never by HNIR's field access, so unions, bit-fields, flexible array members and casts between structs all work alike.
- Nothing of C is reference counted: the modules declare neither strings, arrays nor classes, and the lifetime lowering has nothing to do.
- An alignment above 16 (`_Alignas(32)`) is refused (NCP0046's limit); see section 9.

# 5. Translation Units and Linking

- `nc a.c b.c` compiles each file as a translation unit of its own and joins them in the frontend into one module: an external name is one function or object of the program, tentative definitions are merged, two definitions are an error; a `static` name is its unit's alone (its HNIR name carries the unit's).
- There are no object files between: `-c` writes a `.nlib`, C's separate compilation, which a later `nc` names.
- **Initializers.** An object's constant value is bytes in the image (`Global.Data`) where it holds no address. Where it holds addresses (`char *names[] = {"a", "b"}`), a data initializer stores them before anything runs, which no C program can tell apart from a relocated image.
- `main` may take nothing or `argc` and `argv`; the frontend makes an entry point that gets them from the C library's start code, calls `main`, and ends as `exit` does, running `atexit`'s functions and flushing the streams.

# 6. Functions

- **Calls** within the program use the platform's own convention. A function whose address is taken is called through a pointer by `Invoke` with `Direct`; HNIR's `FunctionAddress` gives the address.
- **Variadic functions** are the platform's gap: HNIR has no variadic signature. Within C, a variadic function takes one more parameter, a pointer to its unnamed arguments, which the caller puts in memory, eight bytes each and more for a struct; `va_list` is a pointer into them and `va_arg` reads on. The C library's `printf` is such a function, so C programs need nothing from the platform. Calling a **foreign** variadic function (`printf` of another C library) works on Windows without it too, where the convention passes a variadic `double` as its bits in an integer register: section 9 has the rest.
- **`goto` into a block**, which HNIR's `Goto` refuses, and `switch` labels inside nested statements (Duff's device) are lowered with the function's blocks flattened to labels and jumps; C's jumps skip initializations, so all locals are the function's anyway.
- **`switch`** is a chain of tests at first, a binary search above a few cases; HNIR has no table jump.
- **`setjmp` and `longjmp`** need the platform's help (section 9) and are refused until then.
- **`volatile`** accesses are lowered as atomic reads and writes of the sizes HNIR has (32 and 64 bits, pointers); 8- and 16-bit ones: section 9.

# 7. The C Library

**Decided** (the user, 2026-12-29, TO-DO "Native C: The C Library", answer (c)): the project's own library comes first, and an option to link the system's instead (`ucrtbase.dll` on Windows, `libSystem` on macOS, `glibc` on Linux) is added later, as a part of its own (section 11).

The approved design gives each language a run-time library in its own language and idiom above the shared kernel (the root `implementation.md`, section 4). So Native C's is written in C and compiled by `nc`, over the system's own interface: `kernel32` on Windows, `libc`'s system calls on macOS and Linux, imported as the native core imports them. Without that option no program needs `ucrtbase.dll`, `msvcrt.dll` or a Visual C++ runtime. The math functions are CoreMath's, correctly rounded and shared with C# and Pascal.

Headers, by the order they are needed: the freestanding ones (`stddef.h`, `stdint.h`, `limits.h`, `float.h`, `stdarg.h`, `stdbool.h`, `stdalign.h`, `stdnoreturn.h`, `iso646.h`), then `string.h`, `ctype.h`, `stdlib.h`, `stdio.h`, `math.h`, `errno.h`, `assert.h`, `time.h`, `wchar.h`, `wctype.h`, `locale.h` (the "C" locale), `inttypes.h`, `fenv.h`, `signal.h`, `uchar.h`, `threads.h`, `stdatomic.h`, `tgmath.h`; `setjmp.h` with section 9's answer; not `complex.h`.

Nothing is copied from another C library.

# 8. `nc`

The platform's command line (`Tool`), so `-o`, `-O0`, `-O2`, `-g`, `--target`, `--platform` and the messages are those of `ncs` and `npas`. C's own: `-I <folder>` include folders, `-D NAME[=value]` and `-U NAME` macros, `-E` the preprocessed source, `-std=c17` (accepted), `-c` for a `.nlib`. The predefined macros name the compiler (`__NATIVE_C__`) and the target (`_WIN32`, `_WIN64`, `_M_X64` on Windows, `__APPLE__`, `__linux__`, `__x86_64__`, `__aarch64__`), and not `_MSC_VER`, `__GNUC__` or `__clang__`, whose headers and extensions Native C does not have.

`nc` ships as `ncs` and `npas` do: built natively, thin, over `NativeCompiler.Platform`, in every distribution. `ncp` learns `.c` sources once C libraries cross with the other languages.

# 9. What Needs the Shared Platform

**Decided** (the user, 2026-12-29, TO-DO "Platform: What C Needs That HNIR Does Not Have", answer (a)): the shared platform is extended for C, one thing at a time, each a task of its own, in the order of section 11's parts 11 to 14. Each changes HNIR, the verifier and the backend, which C# and Pascal share, and runs their full checks. Until its part is built, `nc` refuses each by name.

| Gap | What C cannot do until then |
|---|---|
| Variadic imports and exports in HNIR | call another library's variadic function on macOS and Linux; be called as one anywhere |
| `setjmp`/`longjmp` | `setjmp.h` |
| Volatile loads and stores | `volatile` of `char` and `short`, and of whole structs |
| Atomics of 8 and 16 bits | `_Atomic char`, `atomic_flag` in a byte |
| Alignment above 16 | `_Alignas(32)`, SIMD buffers |
| Constant addresses in `Global.Data` | nothing: only start-up time for large tables of pointers |
| 80-bit `long double` | the x86-64 System V type; `long double` is `double` meanwhile, as on Windows and Apple Arm |

# 10. Answered

The questions this design began with are answered: the dialect (section 2), the library (section 7) and the platform's extensions (section 9).

# 11. The Parts

Each lands in `main` as a task of its own, with its checks. Later ones need the earlier.

1. **Caesar: text, tokens and the preprocessor**
2. **Caesar: the syntax tree and the parser**
3. **The frontend: types, constants and expressions**, to a program that returns a number
4. **The frontend: statements, structs, initializers and several units**
5. **The C library**, first the headers and functions a console program needs, then the rest
6. **`nc`**: its options, its messages, and `nc` built natively
7. **The distributions**: `nc`, its headers and library in every package, on every host
8. **The documents, the website and the forum**: a user manual, a language reference, getting started; a board for Native C
9. **Libraries**: C DLLs, `.nlib`s, and C with C# and Pascal through `ncp`
10. **The system's C library as an option** of `nc` (section 7), after the project's own
11. **Volatile accesses, and atomics of 8 and 16 bits**, in the platform and in C
12. **Variadic functions of other libraries**, called and exported
13. **`setjmp` and `longjmp`**
14. **Alignments above 16**
