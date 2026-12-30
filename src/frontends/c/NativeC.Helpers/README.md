# The Native C Library

The C library of Native C programs, the project's own, written in C and compiled by `nc` (the user's decision, 2026-12-29; `Documents\architecture\native-c-v1-draft.md`, section 7). `include` holds the headers, `lib` the sources; both are copied beside `nc`.

- **Only what a program uses.** Each source starts with a comment that says what it defines (`Defines: malloc calloc realloc free.`). The frontend compiles, with a program's own sources, those that define what it uses and does not define itself, and then what those use; the platform drops the functions nothing reaches. A new function goes into its source's comment, or no program finds it.
- **A program's own function wins** over the library's of the same name.
- **Names of the library's own** begin with `__nc_`, or are `static`.
- **Over the system's interface alone:** `kernel32` on Windows, imported with `[[nc::import("kernel32")]]`. No other target yet: `start.c` says so with an `#error`.

What a program may notice:

- **Text files are binary ones:** `\n` is written and read as it is on every system, where Microsoft's library writes `\r\n`.
- **Text is UTF-8:** `main`'s arguments, files' names, the environment. Nothing changes the console's code page.
- **Numbers are exact both ways:** `printf` and `strtod` round correctly at any length, halves to even.
- **Mathematics:** the 19 functions CORE-MATH has (`sin`, `exp`, `log`, `pow` and their kin, and their `float` forms) and `fma` are the platform's math library's, `CoreMath.nlib`, exact values rounded once, the same as C#'s and Pascal's on every system. A program that uses none joins none of it. `exp2`, `sqrt`, `fmod` and `remainder` are exact or rounded once too. The others are the library's own, within a few units in the last place of 80-digit answers: `expm1`, `log1p` and `hypot` 1, `erf` and `tgamma` 2, `erfc` 4, `lgamma` 5 at most among the points `mathematics.c` has. `long double` is `double`. No function sets `errno` or an exception flag: `math_errhandling` is 0.
- **`malloc`** is the process's heap; `qsort` is a heap sort, never worse than n log n; `rand` is SplitMix64; `abort` and a failed `assert` end with exit code 3, without a dialog.
- **One locale,** `"C"`: `setlocale` takes no other, and the classes of `ctype.h` and `wctype.h` are ASCII's.
- **Wide characters** are UTF-16 on Windows. A character beyond 16 bits is two of them in strings and streams; `mbrtowc` and `mbtowc`, which give one, refuse it (`EILSEQ`), and `mbrtoc16` gives both. `wprintf` and its kin go through UTF-8, so a width or a precision counts bytes, not characters.
- **`scanf`** reads a range such as `[a-z]`, and stores a number that does not fit cut to its size.
- **Time:** `time_t` and `clock_t` are 64 bits; `clock` is processor time, in microseconds; the local zone is Windows' own.
- **Signals:** Windows sends `SIGINT` alone, on a thread of its own; the others come of `raise`. A fault such as a null pointer ends the program without `SIGSEGV`.
- **Threads:** at most 128 `tss_t` keys; `mtx_timedlock` looks once a millisecond; a program's end does not run the main thread's `tss_t` destructors.
- **Not to be had:** another rounding direction or exception flags (`fenv.h` defines neither), an `aligned_alloc` beyond 16 bytes (a null pointer), `freopen` without a name, a program's own buffer in `setvbuf`.
- **Streams have no locks:** a program that writes to one stream from several threads must keep them apart itself.

All of C17's headers are there but three. `setjmp.h` and `stdatomic.h` wait for the platform (`Documents\architecture\native-c-v1-draft.md`, section 11, parts 11 and 13), and `complex.h` is left out, as C17 allows. Only on Windows so far.

Checks, in `tests\CExecution`: `library.c`, `numbers.c`, `mathematics.c`, `scanning.c`, `calendar.c`, `wide.c` and `concurrency.c`, and `headers`, which includes the headers together and links every function the sources say they define. The dates in `calendar.h` are Python's. The answers in `numbers.c` are Python's, whose conversions round correctly; those in `mathematics.h` are computed to 80 digits and rounded once by `tests\CExecution\mathematics.py`, which writes the file.
