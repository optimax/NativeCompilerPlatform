# Upstream LLVM Pull Request — `[WinEH][AsmPrinter] Skip meta-instructions after EH_LABEL for eh-asynch nop`

**Upstream base commit:** `llvm/llvm-project` `main` at `529ec36e9ad2d5e6ae5949b8137decd3d5dcd5fc` (2026-12-13).

**Patch file:** `0001-WinEH-AsmPrinter-Skip-meta-instructions-after-EH_LABEL.patch` (ready for `git am`).

**Status:** Patch and MIR regression test compiled and verified with `llvm-lit` against upstream `llvm/llvm-project` `main`. Ready for the user to push to a GitHub fork and open the pull request (GitHub CLI `gh` and upstream fork push credentials are not configured in this environment).

------

## PR Title

```text
[WinEH][AsmPrinter] Skip meta-instructions after EH_LABEL for eh-asynch nop
```

------

## PR Description (Copy-Paste to GitHub)

### Problem

Under module flag `eh-asynch` (asynchronous Windows SEH, `clang-cl /EHa`), `AsmPrinter::emitFunctionBody()` (`llvm/lib/CodeGen/AsmPrinter/AsmPrinter.cpp`) inspects the machine instruction following an `EH_LABEL` to decide whether to emit a 1-byte `nop` (`0x90`) before a potentially trapping instruction (`mayLoadOrStore() || mayRaiseFPException()`), ensuring that the trapping instruction's address is strictly greater than the `EH_LABEL` in the Windows EH `ip2state` / scope tables.

Currently, this check uses `std::next(MI.getIterator())` without skipping zero-byte meta-instructions (`DBG_VALUE`, `DBG_VALUE_LIST`, `IMPLICIT_DEF`, `KILL`, etc.). As a result, compiling the following 8-line C++ function with `clang-cl /c /O2 /EHa` vs `clang-cl /c /O2 /EHa /Z7`:

```cpp
int g(int *p, int y) {
  try {
    int a = *p;
    return a + y;
  } catch (...) {
    return 0;
  }
}
```

produces different machine code and breaks async EH coverage under `/Z7`:

- **Without `/Z7`:** `.Ltmp0:` (`EH_LABEL`) is followed by `nop` (`0x90`) and then `add edx, dword ptr [rcx]` at `.Ltmp0 + 1`.
- **With `/Z7`:** `.Ltmp0:` (`EH_LABEL`) is followed by `#DEBUG_VALUE: a <- undef`, so `std::next(MI.getIterator())` sees `DBG_VALUE` (`mayLoadOrStore() == false`), skips `emitNops(1)`, and emits `add edx, dword ptr [rcx]` at `.Ltmp0 + 0` (outside the strict-greater-than `ip2state` range for state 0).

This both violates LLVM's invariant that debug information must not alter generated code and causes an asynchronous hardware fault on the first instruction of a `try` / `__try` block to escape its handler when compiled with `/EHa /Z7`.

### Fix

In `AsmPrinter::emitFunctionBody()` (`llvm/lib/CodeGen/AsmPrinter/AsmPrinter.cpp`), advance `MI2` past zero-byte meta-instructions while stopping at any subsequent `EH_LABEL`:

```cpp
if (NeedsEHaNops) {
  auto MI2 = std::next(MI.getIterator());
  while (MI2 != MBB.end() && MI2->isMetaInstruction() &&
         !MI2->isEHLabel())
    ++MI2;
  if (MI2 != MBB.end() &&
      (MI2->mayLoadOrStore() || MI2->mayRaiseFPException()))
    emitNops(1);
}
```

Stopping at `!MI2->isEHLabel()` ensures consecutive `EH_LABEL`s (with or without intervening debug instructions) emit only a single `nop` before the trapping instruction rather than duplicate `nop`s.

### Testing

- Added MIR regression test `llvm/test/CodeGen/X86/wineh-eha-nop-meta-instr.mir` covering `EH_LABEL` followed by `DBG_VALUE`/`DBG_VALUE_LIST` + load, `IMPLICIT_DEF`/`KILL` + store, consecutive `EH_LABEL`s with intervening `DBG_VALUE` + load (verifying single `nop`), and `DBG_VALUE` + non-trapping `ADD32ri` (verifying no `nop`). Confirmed `FileCheck` fails on unpatched LLVM 23.1.4 and passes on patched `main` (`529ec36e9`).
- Verified `llvm-lit`: `CodeGen/X86/wineh-eha-nop-meta-instr.mir` (1/1 PASS), `CodeGen/WinEH` (21/21 PASS, including `wineh-eha-nop.ll`), X86 WinEH/SEH/EHa suite (65/65 PASS, 1 expected XFAIL), and runnable `DebugInfo/COFF` (129/129 PASS).
- Verified `repro4.cpp` above emits byte-for-byte identical `.text` disassembly with and without `/Z7` through patched `llc`.

------

## Commands to Push and Open the PR

```bash
git clone --depth=1 --filter=blob:none --sparse \
  https://github.com/<your-user>/llvm-project.git llvm-pr
cd llvm-pr
git sparse-checkout set llvm/lib/CodeGen/AsmPrinter llvm/test/CodeGen/X86
git checkout -b fix-wineh-eha-nop-meta-instr
git am <DevTools>/src/core/NativeCompiler.LLVM/upstream-patches/\
0001-WinEH-AsmPrinter-Skip-meta-instructions-after-EH_LABEL.patch
git push -u origin fix-wineh-eha-nop-meta-instr
```

Then open a PR from `<your-user>:fix-wineh-eha-nop-meta-instr` into `llvm/llvm-project:main` with the title and description above, and record the resulting PR URL in `src\core\NativeCompiler.LLVM\implementation.md`.
