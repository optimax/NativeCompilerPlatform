# NativeC.Compiler — Implementation

`nc`, the Native C compiler's command line, over the platform's `Tool` as `ncs` and `npas` are. `CTool` adds C's options: `-I`, `-D`, `-U` (each with its value after it or joined to it), `-E` and `-std=c17`. The design is `Documents\architecture\native-c-v1-draft.md`, section 8.

- **The C library** is beside `nc`: its headers in `include`, its sources in `lib`, copied from `src\frontends\c\NativeC.Helpers`, whose `README.md` says what it has.
- **Sources are read again** as C's are (`SourceText.Decode`), since the platform reads them as UTF-8.
- **Natively:** `tests\CNative` builds `nc` from its own C# source by Stage 0, as one executable, so what is written here and in the projects under it keeps to what the Native C# frontend takes.
- **Checks:** `tests\CExecution` makes the frontend by `CTool`. `tests\CNative` checks the native `nc`: its imports, its options, that each program of `tests\CExecution` built by it returns 0 with HNIR listings that are Stage 0's byte for byte, and that its messages are the recorded ones. `-O0` builds `nc` unoptimized, `--reuse` takes the one that is there.
