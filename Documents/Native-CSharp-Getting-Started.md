# Getting Started with Native C#

Native C# (NCS) is C# compiled to native executables and dynamic libraries for Windows (`win-x64`, `win-arm64` preview, `win-x86`), macOS (`macos-arm64`, `macos-x64`, `macos-universal`), and Linux (`linux-x64`, `linux-arm64`). Its compiler, `ncs`, takes ordinary C# source files and writes native binaries that need no .NET: no CLR, no garbage collector, no JIT. Most of the C# you know works as you expect. Where Native C# differs, it differs mostly in one place, **object lifetime**: a class object lives until your program frees it.

This tutorial takes you from a Windows PC without the tools to a working native console program, and points out each difference from .NET where you first meet it:

- **Section 1** sets up the development environment and builds the compiler.
- **Section 2** writes Hello, World from start to finish, and compares its executable with what `dotnet run` runs.
- **Section 3** builds `wordstat`, a word-statistics tool, in five steps: classes and freeing, LINQ and records, exceptions, and tasks.
- **Sections 4 and 5** cover static initialization, and what to do when a program goes wrong.
- **Sections 6 and 7** sum up the differences and say where to go next.

Two companion documents go further, and this tutorial links to them rather than repeating them: the [NCS User Manual](NCS-User-Manual.md) describes the compiler (every option, environment variable, diagnostic and output), and the [Native C# Language Reference](Native-CSharp-Language-Reference.md) gives the full rules wherever Native C# differs from .NET's C#.

> **Targets and stages.** The walkthrough below builds from source using **Stage 0** (running on .NET 10/11 SDK) on Windows x64; you can also install the standalone self-hosted native `ncs` from the `ncp-dist` distribution (`NCS-User-Manual.md`, section 2). To cross-compile or target another supported platform, pass `--platform <win-x64|win-arm64|win-x86|macos-arm64|macos-x64|macos-universal|linux-x64|linux-arm64>`; code can branch on targets at compile time with `#if WINDOWS` / `WIN32` / `MACOS` / `LINUX` / `UNIX` / `POSIX` / `ARM64` / `X64` / `X86` (see the [Language Reference](Native-CSharp-Language-Reference.md#164-writing-code-for-both-builds)) or at run time with `OperatingSystem.IsWindows()` / `IsMacOS()` / `IsLinux()`. When `ncs` meets C# it cannot compile yet, it reports `NC0001` instead of guessing; step 3 of section 3 shows what that looks like.

## Contents

1. [Set up the development environment](#1-set-up-the-development-environment)
2. [Hello, World](#2-hello-world)
3. [A real program: wordstat](#3-a-real-program-wordstat)
4. [Static initialization runs at start](#4-static-initialization-runs-at-start)
5. [When something goes wrong](#5-when-something-goes-wrong)
6. [Native C# and .NET at a glance](#6-native-c-and-net-at-a-glance)
7. [Where to go next](#7-where-to-go-next)

---

## 1. Set up the development environment

### What you need

| What | What it is for |
|---|---|
| Windows 10 or 11 (x64 or ARM64), macOS 13+ (Apple Silicon or Intel), or Linux (x64 or ARM64, glibc >= 2.31) | This walkthrough uses Windows x64; `ncs` builds `win-x64`, `win-arm64` (preview), `win-x86`, `macos-arm64`, `macos-x64`, `macos-universal`, `linux-x64`, and `linux-arm64` binaries (`--platform`). |
| [Git for Windows](https://git-scm.com/download/win), with Git Bash | Cloning the repository, and running its `tools/fetch-toolchains.sh`. |
| The [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (or .NET 11 SDK) | Building Stage 0 from source (`DevTools.slnx` targets `net10.0`). The programs it builds — and the shipped native `ncs` — do not need .NET. |
| LLVM 23.1.4 | Code generation and linking. A script of the repository downloads exactly this version (step 2). |
| An editor | Any. Visual Studio Code or Visual Studio 2026 with the small project files of sections 2 and 3 gives you IntelliSense. |

You do not need Visual Studio's C++ tools, the Windows SDK or a C runtime. `ncs` makes the import libraries it links against itself, and the executables it writes import only from Windows' own DLLs (`kernel32.dll` and `ntdll.dll` for every program in this tutorial).

### Step 1: Clone the repository

In PowerShell:

```powershell
cd C:\src
git clone https://github.com/optimax/DevTools.git
```

This tutorial calls the clone `C:\src\DevTools`. Use your own folder wherever you see that path.

### Step 2: Fetch the LLVM toolchain

The compiler is pinned to LLVM 23.1.4. The repository does not carry it (`toolchains\` is ignored by git); a script fetches it. In Git Bash:

```bash
cd /c/src/DevTools
tools/fetch-toolchains.sh
```

The script downloads LLVM's official Windows package, `clang+llvm-23.1.4-x86_64-pc-windows-msvc.tar.xz` (about 900 MB), from LLVM's releases on GitHub into `toolchains\downloads`, checks it against the SHA-256 pinned in the script, and unpacks it into `toolchains\LLVM-23.1.4` (about 4 GB). It also fetches CMake 4.4.5, which the repository's C runtime prototype uses and `ncs` does not. Run again, it downloads only what is missing or does not match its checksum. It ends by printing the two versions:

```text
cmake version 4.4.5
clang version 23.1.4 (https://github.com/llvm/llvm-project 7a941dfb2877a0b8cf30323fefa85ad019e0b0f5)
```

### Step 3: Build the compiler

Back in PowerShell, in the clone:

```powershell
cd C:\src\DevTools
dotnet build src\frontends\csharp\NativeCSharp.Compiler -c Release
```

This builds `ncs` and the projects it references. The first build restores Roslyn's package (`Microsoft.CodeAnalysis.CSharp` 5.9.0) from NuGet, since the compiler's frontend is Roslyn. To build the whole solution instead, the compiler with its checks and tools, run `dotnet build DevTools.slnx -c Release` after fetching the Roslyn submodule as the repository's `README.md` says.

The compiler ends up in

```text
C:\src\DevTools\src\frontends\csharp\NativeCSharp.Compiler\bin\Release\net10.0\ncs.exe
```

beside the assemblies it needs. Leave it there: `ncs` finds LLVM (`toolchains\LLVM-23.1.4`) and the source of the native core (`runtime\NativeCore`) by looking in its own folder and the folders above it. The User Manual's "Setting up" explains how to run it from elsewhere.

### Step 4: Put ncs on your PATH

```powershell
$env:DEVTOOLS = "C:\src\DevTools"
$env:PATH = "$env:DEVTOOLS\src\frontends\csharp\NativeCSharp.Compiler\bin\Release\net10.0;$env:PATH"
```

These last as long as the PowerShell window. Add the two lines to your PowerShell profile (`notepad $PROFILE`) to have them in every window. Section 3 uses `DEVTOOLS` again, to run the examples on .NET.

### Step 5: Check that it works

```powershell
ncs --help
```

```text
ncs: the Native C# compiler. C# sources to a native Windows x64 executable.

ncs [options] <source.cs>...

  -o, --out <file>              the executable (default: the first source's name, .exe)
  -O0, -O2                      without optimization, or with LLVM's default<O2> (the default)
  ...
```

The User Manual describes every option. This tutorial needs only the sources themselves, and `--first-use` and `--trace` once each.

### Step 6: Make a folder for your programs

Work in a folder of your own, outside the repository, so that your programs stay out of the clone's working tree:

```powershell
mkdir $HOME\ncs-tutorial
cd $HOME\ncs-tutorial
```

---

## 2. Hello, World

### Step 1: Write the program

```powershell
mkdir hello
cd hello
notepad hello.cs
```

Type this into `hello.cs` and save it:

```csharp
using System;

Console.WriteLine("Hello, World!");
```

Top-level statements work as in any C# program since C# 9; the language is C# 14.

> **Difference: no implicit usings.** A project made by `dotnet new console` turns on *implicit usings*, which add `using System;` and a few more to every file for you. `ncs` compiles your files as they are written, so write the `using` directives yourself. Without the first line, `ncs` says:
>
> ```text
> hello.cs(1,1): error CS0103: The name 'Console' does not exist in the current context
> ```

### Step 2: Compile it

```powershell
ncs hello.cs
```

`ncs` prints nothing when it succeeds (it reports errors only) and writes `hello.exe` beside the source; `-o` names another file. A small program takes from several seconds to about a minute, depending on the program and the machine. What happens in that time:

1. Roslyn, the C# compiler's own frontend, parses and binds your program, and reports C# errors with their usual `CS` codes.
2. The Native C# frontend lowers the program to the platform's intermediate language, together with the **native core**: the C# source, under `runtime\NativeCore`, of the .NET types programs use (`Console`, `String`'s members, `List<T>`, `File`, `Task`, and many more), under .NET's own names. The compiler lowers it once, as a native library, `NativeCore.nlib`, which it keeps in `runtime\NativeCore.cache`; every program binds against it and joins its code, so the first build after building the compiler takes longest.
3. Generics are specialized for the types you use them with, and reference counting is made explicit (more on that in section 3).
4. LLVM optimizes the code (`-O2`) and generates x64 machine code, and LLVM's linker, `lld-link`, writes the executable.

`ncs --timings hello.cs` prints the time of each stage.

### Step 3: Run it

```powershell
.\hello.exe
```

```text
Hello, World!
```

(PowerShell runs a program in the current folder only with the `.\` in front.)

### Step 4: Look at what you built

`hello.exe` is 343,040 bytes: about 36 KB of machine code and 290 KB of data. Ask LLVM's `llvm-readobj` what it imports:

```powershell
& "$env:DEVTOOLS\toolchains\LLVM-23.1.4\bin\llvm-readobj.exe" --coff-imports hello.exe
```

```text
File: hello.exe
Format: COFF-x86-64
Arch: x86_64
AddressSize: 64bit
Import {
  Name: kernel32.dll
  ImportLookupTableRVA: 0xB8E8
  ImportAddressTableRVA: 0xB958
  Symbol: AcquireSRWLockExclusive (0)
  Symbol: ExitProcess (0)
  Symbol: GetCommandLineW (0)
  Symbol: GetProcessHeap (0)
  Symbol: GetStdHandle (0)
  Symbol: HeapAlloc (0)
  Symbol: HeapFree (0)
  Symbol: RaiseException (0)
  Symbol: ReleaseSRWLockExclusive (0)
  Symbol: WriteFile (0)
}
Import {
  Name: ntdll.dll
  ImportLookupTableRVA: 0xB940
  ImportAddressTableRVA: 0xB9B0
  Symbol: __C_specific_handler (0)
  Symbol: memcpy (0)
}
```

That is the whole list: twelve functions of Windows itself. There is no `mscoree.dll` or `hostfxr.dll` (the .NET host) and no `ucrtbase.dll` or `vcruntime140.dll` (the C runtime). Copy `hello.exe` to any Windows x64 PC, and it runs.

### Step 5: Compare with .NET

For the comparison, put a minimal project file beside the source, `hello.csproj`:

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
  </PropertyGroup>
</Project>
```

```powershell
dotnet run
```

```text
Hello, World!
```

The same source, the same output, but two different kinds of program:

| | `ncs hello.cs` | `dotnet run` |
|---|---|---|
| What is built | `hello.exe`: x64 machine code, 343,040 bytes | `bin\Debug\net10.0\hello.dll`, a 4,608-byte assembly of IL, and `hello.exe`, a 162,304-byte launcher |
| What runs it | Windows | The .NET runtime (77 MB on disk for `Microsoft.NETCore.App` 10.0.10), which the launcher finds and loads; its JIT compiles the IL as it runs |
| What another PC needs | Nothing | The .NET 10 runtime, unless you publish self-contained or with Native AOT |
| Memory management | Explicit: the program frees its class objects; strings, arrays and delegates are reference counted | A garbage collector |
| Start-up (average of 20 runs, on the PC this was written on, busy with other builds) | about 10 to 25 ms | about 120 to 140 ms |

.NET's Native AOT compiles to native code too, but it keeps .NET's runtime and garbage collector inside the executable. Native C# has neither: lifetime is the program's own business, as the next section shows.

---

## 3. A real program: wordstat

`wordstat` counts the lines, words and characters of text files, and lists their most frequent words:

```text
wordstat [--top <n>] <file>...
```

You build it in five steps. At each step you edit `wordstat.cs`, compile it with `ncs wordstat.cs`, run `.\wordstat.exe`, and run the same source on .NET with `dotnet run`.

### Prepare the folder

```powershell
cd $HOME\ncs-tutorial
mkdir wordstat
cd wordstat
```

Save two text files to count. `sample.txt`:

```text
Native C# compiles C# to native code.
The program it makes needs no runtime: no CLR, no garbage collector, no JIT.
A class object lives until the program frees it.
A string lives while something holds it; the last holder releases it.
The compiler reads the program and the native core together,
and the program it writes starts at once.
```

`notes.txt`:

```text
Free what you make, and make what you free.
The native core is compiled with the program.
```

And `wordstat.csproj`, the project file for running the program on .NET:

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
  </PropertyGroup>
  <ItemGroup>
    <!-- Object.Free, o.Free() and NativeDiagnostics on .NET: the helper library both compilers know -->
    <Reference Include="NativeCSharp.Helpers">
      <HintPath>$(DEVTOOLS)\src\frontends\csharp\NativeCSharp.Compiler\bin\Release\net10.0\NativeCSharp.Helpers.dll</HintPath>
    </Reference>
  </ItemGroup>
</Project>
```

> **The helper library.** Native C# frees class objects with `Object.Free(o)` or `o.Free()`, and counts live objects with `NativeDiagnostics.LiveObjects()`. .NET has neither. `NativeCSharp.Helpers.dll`, which `ncs` uses too, supplies them on .NET as C# 14 extension members: there `Free` is a check that throws when an object is freed twice or is not a class object, and `LiveObjects()` returns 0. The project file references the copy beside `ncs.exe` through the `DEVTOOLS` variable of section 1. `ncs` ignores the project file; it compiles the files you name.
>
> Your editor reads the project file too, so its IntelliSense shows .NET's class library. A member that the native core lacks still shows there; `ncs` reports it (`CS0117` or `NC0001`).

### Step 1: Count lines, words and characters

Write `wordstat.cs`:

```csharp
// wordstat, step 1: the lines, words and characters of a text file.
using System;
using System.IO;

static class Program
{
    static int Main(string[] args)
    {
        if (args.Length != 1)
        {
            Console.Error.WriteLine("usage: wordstat <file>");
            return 2;
        }

        string[] lines = File.ReadAllLines(args[0]);
        int words = 0, characters = 0;
        foreach (string line in lines)
        {
            characters += line.Length;
            words += line.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;
        }
        Console.WriteLine($"{args[0]}: {lines.Length} lines, {words} words, {characters} characters");
        return 0;
    }
}
```

Compile and run it:

```powershell
ncs wordstat.cs
.\wordstat.exe sample.txt
```

```text
sample.txt: 6 lines, 60 words, 331 characters
```

Without an argument, it writes its usage to the standard error and returns 2, which PowerShell shows in `$LASTEXITCODE`:

```powershell
.\wordstat.exe; $LASTEXITCODE
```

```text
usage: wordstat <file>
2
```

On .NET (the arguments for the program go after `--`):

```powershell
dotnet run -- sample.txt
```

```text
sample.txt: 6 lines, 60 words, 331 characters
```

**What to notice:** nothing new, and that is the point. `File.ReadAllLines`, `string.Split`, `Console.Error` and interpolated strings are the native core's, under .NET's names, and behave as .NET's do. `args` and the exit code work as in .NET.

There is one thing you cannot see: `lines` is an array of strings, and natively strings and arrays (and delegates, closures and boxes) are **reference counted**. Each is freed when its last reference goes away, here when `Main` returns. They are not yours to free.

### Step 2: Classes, destructors and `using`

Now count how often each word occurs, in a class. Replace `wordstat.cs` with:

```csharp
// wordstat, step 2: how often each word occurs.
using System;
using System.Collections.Generic;
using System.IO;

/// <summary>Counts the lines, words and characters given to it, and how often each word occurs.</summary>
sealed class WordCounter
{
    readonly Dictionary<string, int> _counts = new(StringComparer.Ordinal);

    public int Lines { get; private set; }
    public int Words { get; private set; }
    public int Characters { get; private set; }
    public int DistinctWords => _counts.Count;

    // Natively, Free runs the destructor: the counter frees the dictionary it owns.
    ~WordCounter() => _counts.Free();

    public void AddLine(string line)
    {
        Lines++;
        Characters += line.Length;
        foreach (string word in WordsOf(line))
        {
            Words++;
            _counts[word] = _counts.TryGetValue(word, out int count) ? count + 1 : 1;
        }
    }

    public int CountOf(string word) => _counts.TryGetValue(word, out int count) ? count : 0;

    /// <summary>The words of a line in lower case: its runs of letters, digits and apostrophes.</summary>
    static IEnumerable<string> WordsOf(string line)
    {
        int start = -1;
        for (int i = 0; i <= line.Length; i++)
        {
            bool inWord = i < line.Length && (char.IsLetterOrDigit(line[i]) || line[i] == '\'');
            if (inWord && start < 0) start = i;
            else if (!inWord && start >= 0)
            {
                yield return line.Substring(start, i - start).ToLowerInvariant();
                start = -1;
            }
        }
    }
}

static class Program
{
    static int Main(string[] args)
    {
        if (args.Length != 1)
        {
            Console.Error.WriteLine("usage: wordstat <file>");
            return 2;
        }

        int before = NativeDiagnostics.LiveObjects();
        Report(args[0]);
        Console.WriteLine($"objects left alive: {NativeDiagnostics.LiveObjects() - before}");
        return 0;
    }

    static void Report(string path)
    {
        using (var counter = new WordCounter())
        {
            foreach (string line in File.ReadAllLines(path)) counter.AddLine(line);
            Console.WriteLine($"{path}: {counter.Lines} lines, {counter.Words} words, {counter.Characters} characters");
            Console.WriteLine($"{counter.DistinctWords} different words; \"the\" occurs {counter.CountOf("the")} times");
        }
    }
}
```

```powershell
ncs wordstat.cs
.\wordstat.exe sample.txt
```

```text
sample.txt: 6 lines, 60 words, 331 characters
38 different words; "the" occurs 7 times
objects left alive: 0
```

This step meets the main difference between Native C# and .NET:

1. **A class object lives until it is freed.** `new WordCounter()` allocates the object, and nothing collects it. `Object.Free(counter)` or `counter.Free()` (which does nothing on `null`) destroys it, and so does `Object.FreeAndNil(ref counter)`, which also sets the variable to `null` first. Here `using` frees it.
2. **`using` frees.** Natively, a `using` statement calls `Dispose` when the object has one, and then frees the object, on every way out of the block, exceptions included. The class does not need to implement `IDisposable`: writing `using` says that this block owns the object.
3. **A destructor runs when the object is freed.** `Free` runs `~WordCounter()` at once, and then the destructors of its base classes. A destructor is where a class frees what it owns, here its dictionary. On .NET, `~WordCounter()` is a finalizer, which the garbage collector runs at some later time, or never.
4. **The native core's collections are class objects too.** `List<T>`, `Dictionary<TKey, TValue>`, `StringBuilder` and the like are freed like your own classes. The strings in the dictionary are counted: freeing the dictionary releases them.
5. **`foreach` over your iterator frees it.** `WordsOf` is an iterator method (it uses `yield return`), and a call of it gives an object. A `foreach` over a call of your own iterator method owns that object and frees it when the loop ends.
6. **Leaks can be counted.** `NativeDiagnostics.LiveObjects()` counts the reference-counted objects alive. Class objects are not counted, but a class object that is never freed shows through the strings and arrays it holds.

Try a leak: replace the `using (var counter = new WordCounter())` line with `var counter = new WordCounter();`, keeping the block below it, then compile and run again:

```text
sample.txt: 6 lines, 60 words, 331 characters
38 different words; "the" occurs 7 times
objects left alive: 44
```

The 44 objects are what the forgotten counter still holds: the dictionary's 38 words and the arrays that hold them. Put the `using` back.

**On .NET**, the same source does not compile:

```powershell
dotnet run -- sample.txt
```

```text
C:\Users\you\ncs-tutorial\wordstat\wordstat.cs(67,16): error CS1674: 'WordCounter': type used in a using statement must implement 'System.IDisposable'. [C:\Users\you\ncs-tutorial\wordstat\wordstat.csproj]

The build failed. Fix the build errors and run again.
```

.NET's `using` only disposes, so it needs `IDisposable`. To keep one source for both compilers, give the class an empty `Dispose`. Change its declaration, and add the method after the destructor:

```csharp
sealed class WordCounter : IDisposable
{
    readonly Dictionary<string, int> _counts = new(StringComparer.Ordinal);

    public int Lines { get; private set; }
    public int Words { get; private set; }
    public int Characters { get; private set; }
    public int DistinctWords => _counts.Count;

    // Natively, Free runs the destructor: the counter frees the dictionary it owns.
    ~WordCounter() => _counts.Free();

    // Nothing to release here: .NET's using needs IDisposable, and natively using calls Dispose, then frees.
    public void Dispose() { }
```

Now both compile, and both print the same (`ncs wordstat.cs` and `.\wordstat.exe sample.txt`, then `dotnet run -- sample.txt`):

```text
sample.txt: 6 lines, 60 words, 331 characters
38 different words; "the" occurs 7 times
objects left alive: 0
```

> Natively both forms of `using` free a class object without `IDisposable`: the statement form, `using (…) { … }`, and the declaration form, `using var counter = new WordCounter();`. With `IDisposable` both forms work in both compilers.

### Step 3: The most frequent words: LINQ and records

Add the most frequent words, and the average length of a word, with LINQ, the way you would write them for .NET. Replace `wordstat.cs` with:

```csharp
// wordstat, step 3: the most frequent words.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

/// <summary>A word and how often it occurs: a value, which nothing frees.</summary>
record struct WordCount(string Word, int Count);

/// <summary>Counts the lines, words and characters given to it, and how often each word occurs.</summary>
sealed class WordCounter : IDisposable
{
    readonly Dictionary<string, int> _counts = new(StringComparer.Ordinal);

    public int Lines { get; private set; }
    public int Words { get; private set; }
    public int Characters { get; private set; }
    public int DistinctWords => _counts.Count;

    // Natively, Free runs the destructor: the counter frees the dictionary it owns.
    ~WordCounter() => _counts.Free();

    // Nothing to release here: .NET's using needs IDisposable, and natively using calls Dispose, then frees.
    public void Dispose() { }

    public void AddLine(string line)
    {
        Lines++;
        Characters += line.Length;
        foreach (string word in WordsOf(line))
        {
            Words++;
            _counts[word] = _counts.TryGetValue(word, out int count) ? count + 1 : 1;
        }
    }

    public int CountOf(string word) => _counts.TryGetValue(word, out int count) ? count : 0;

    /// <summary>The average length of the different words.</summary>
    public double AverageLength => _counts.Keys.Average(word => word.Length);

    /// <summary>The n most frequent words, the most frequent first, words of equal counts in ordinal order.</summary>
    public List<WordCount> Top(int n) =>
        _counts.OrderByDescending(pair => pair.Value)
               .ThenBy(pair => pair.Key, StringComparer.Ordinal)
               .Take(n)
               .Select(pair => new WordCount(pair.Key, pair.Value))
               .ToList();

    /// <summary>The words of a line in lower case: its runs of letters, digits and apostrophes.</summary>
    static IEnumerable<string> WordsOf(string line)
    {
        int start = -1;
        for (int i = 0; i <= line.Length; i++)
        {
            bool inWord = i < line.Length && (char.IsLetterOrDigit(line[i]) || line[i] == '\'');
            if (inWord && start < 0) start = i;
            else if (!inWord && start >= 0)
            {
                yield return line.Substring(start, i - start).ToLowerInvariant();
                start = -1;
            }
        }
    }
}

static class Program
{
    static int Main(string[] args)
    {
        if (args.Length != 1)
        {
            Console.Error.WriteLine("usage: wordstat <file>");
            return 2;
        }

        int before = NativeDiagnostics.LiveObjects();
        Report(args[0]);
        Console.WriteLine($"objects left alive: {NativeDiagnostics.LiveObjects() - before}");
        return 0;
    }

    static void Report(string path)
    {
        using (var counter = new WordCounter())
        {
            foreach (string line in File.ReadAllLines(path)) counter.AddLine(line);
            Console.WriteLine($"{path}: {counter.Lines} lines, {counter.Words} words, {counter.Characters} characters");
            Console.WriteLine($"{counter.DistinctWords} different words, {counter.AverageLength:F1} characters long on average");
            List<WordCount> top = counter.Top(5);
            foreach (WordCount entry in top) Console.WriteLine($"  {entry.Word,-10}{entry.Count,3}");
            Console.WriteLine(top[0]);
            top.Free();
        }
    }
}
```

Compile and run it:

```powershell
ncs wordstat.cs
.\wordstat.exe sample.txt
```

```text
sample.txt: 6 lines, 60 words, 331 characters
38 different words, 5.0 characters long on average
  the         7
  it          5
  no          4
  program     4
  native      3
WordCount { Word = the, Count = 7 }
objects left alive: 3
```

It works, and it leaks: three objects are left alive.

**Lazy LINQ results are objects to free.** Each lazy operator, `OrderByDescending`, `ThenBy`, `Take` and `Select` here (and `Where`, `Skip`, `Concat`, `Distinct` and the rest), returns a new object, which the next operator reads from. On .NET the garbage collector collects them. Natively they are class objects that the program frees, and the chain in `Top` never did: the three live objects are what those four objects still hold, such as the delegates of the lambdas. A `foreach` over a LINQ result does not free it either; it is not your own iterator method.

Hold each lazy result in a variable, and free it when you are done with it. Replace `Top` with:

```csharp
    public List<WordCount> Top(int n)
    {
        var byCount = _counts.OrderByDescending(pair => pair.Value);
        var ordered = byCount.ThenBy(pair => pair.Key, StringComparer.Ordinal);
        var first = ordered.Take(n);
        var selected = first.Select(pair => new WordCount(pair.Key, pair.Value));
        List<WordCount> top = selected.ToList();
        // Natively, each lazy operator's result is an object of its own, which the program frees.
        selected.Free();
        first.Free();
        ordered.Free();
        byCount.Free();
        return top;
    }
```

The operators that are not lazy create nothing to free beyond what they return: `Count`, `Sum`, `Max`, `First` and `Any` give values, and `ToList`, `ToDictionary` and `ToHashSet` give a new collection, which is a class object the caller frees (as `Report` frees `top`). `ToArray` gives an array, which is counted. Where a chain gets long, a plain loop is often simpler.

```powershell
ncs wordstat.cs
.\wordstat.exe sample.txt
```

```text
sample.txt: 6 lines, 60 words, 331 characters
38 different words, 5.0 characters long on average
  the         7
  it          5
  no          4
  program     4
  native      3
WordCount { Word = the, Count = 7 }
objects left alive: 0
```

And on .NET, `dotnet run -- sample.txt` prints the same.

**Records.** `WordCount` is a `record struct`: a value, copied like an `int`, with nothing to free. Its `ToString`, `Equals` and `GetHashCode` are generated as on .NET, which is what printed `WordCount { Word = the, Count = 7 }`. A `record` (a record class) works too, but each instance is then a class object to free. For small values, prefer `record struct`.

**No reflection.** That `ToString` is code the compiler generated, not reflection. Natively a type knows its name, so `typeof`, `GetType()` and type names work, but .NET's reflection over members does not: `var properties = typeof(WordCount).GetProperties();` is refused with

```text
error NC0001: the type 'System.Reflection.PropertyInfo' is not supported by this version of the Native C# frontend: VariableDeclarator
error NC0001: a call of 'System.Type.GetProperties', a method outside the program, is not supported by this version of the Native C# frontend: InvocationExpression
```

**`NC0001`: what Native C# refuses.** That is the frontend's rule: a construct or a .NET member it cannot compile is refused with `NC0001` at its place in the source, and no executable is made. It never compiles an approximation. The fix is to write the same thing with what there is. The Language Reference lists what is refused, and the native core's `README.md` (`runtime\NativeCore\README.md`) lists what it implements.

### Step 4: Options and errors

Let the user choose how many words to list, with `--top <n>`, and report bad command lines and missing files as errors. Add two types after the `WordCount` record, each after a blank line:

```csharp
/// <summary>What the command line asks for.</summary>
readonly record struct Options(int Top, string Path);

/// <summary>A command line the program cannot use.</summary>
sealed class UsageException(string message) : Exception(message);
```

and replace the `Program` class with:

```csharp
static class Program
{
    static int Main(string[] args)
    {
        Options options = Parse(args);
        int before = NativeDiagnostics.LiveObjects();
        Report(options);
        Console.WriteLine($"objects left alive: {NativeDiagnostics.LiveObjects() - before}");
        return 0;
    }

    static Options Parse(string[] args)
    {
        int top = 5;
        string? path = null;
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] == "--top")
            {
                if (i + 1 == args.Length) throw new UsageException("--top needs a number");
                top = int.Parse(args[++i]);
            }
            else if (path == null) path = args[i];
            else throw new UsageException("one file at a time");
        }
        if (path == null) throw new UsageException("no file");
        return new Options(top, path);
    }

    static void Report(Options options)
    {
        using (var counter = new WordCounter())
        {
            foreach (string line in File.ReadAllLines(options.Path)) counter.AddLine(line);
            Console.WriteLine($"{options.Path}: {counter.Lines} lines, {counter.Words} words, {counter.Characters} characters");
            Console.WriteLine($"{counter.DistinctWords} different words, {counter.AverageLength:F1} characters long on average");
            List<WordCount> top = counter.Top(options.Top);
            foreach (WordCount entry in top) Console.WriteLine($"  {entry.Word,-10}{entry.Count,3}");
            top.Free();
        }
    }
}
```

```powershell
ncs wordstat.cs
.\wordstat.exe --top 3 sample.txt
```

```text
sample.txt: 6 lines, 60 words, 331 characters
38 different words, 5.0 characters long on average
  the         7
  it          5
  no          4
objects left alive: 0
```

**An unhandled exception.** Nothing catches the exceptions yet. Give `--top` something that is not a number:

```powershell
.\wordstat.exe --top many sample.txt; $LASTEXITCODE
```

```text
Unhandled exception. System.FormatException: The input string 'many' was not in a correct format.
   at wordstat.exe+0x…
   at wordstat.exe+0x…
   …
-532462766
```

On .NET (`dotnet run -- --top many sample.txt`):

```text
Unhandled exception. System.FormatException: The input string 'many' was not in a correct format.
   at System.Number.ThrowFormatException[TChar](ReadOnlySpan`1 value)
   at System.Int32.Parse(String s)
   at Program.Parse(String[] args) in C:\Users\you\ncs-tutorial\wordstat\wordstat.cs:line 101
   at Program.Main(String[] args) in C:\Users\you\ncs-tutorial\wordstat\wordstat.cs:line 85
```

Both end the process with .NET's exit code for an unhandled exception, `0xE0434352` (-532462766), and both print the exception's type and message and its stack trace. **The native one names its frames by module and offset**, since this build has no debug information. Built with `-g`, which writes `wordstat.pdb` beside the executable, it names methods, files and lines as .NET's does (`   at Program.Parse(string[]) in C:\Users\you\ncs-tutorial\wordstat\wordstat.cs:line 101`). Section 5 shows `--trace`, which helps find where a program fails.

Now handle them. Replace `Main` with:

```csharp
    static int Main(string[] args)
    {
        try
        {
            Options options = Parse(args);
            int before = NativeDiagnostics.LiveObjects();
            Report(options);
            Console.WriteLine($"objects left alive: {NativeDiagnostics.LiveObjects() - before}");
            return 0;
        }
        catch (UsageException e)
        {
            Console.Error.WriteLine($"wordstat: {e.Message}");
            Console.Error.WriteLine("usage: wordstat [--top <n>] <file>");
            return 2;
        }
        catch (FormatException e)
        {
            Console.Error.WriteLine($"wordstat: --top: {e.Message}");
            return 2;
        }
        catch (IOException e)
        {
            Console.Error.WriteLine($"wordstat: {e.Message}");
            return 1;
        }
    }
```

```powershell
ncs wordstat.cs
.\wordstat.exe --top many sample.txt; $LASTEXITCODE
.\wordstat.exe; $LASTEXITCODE
.\wordstat.exe missing.txt; $LASTEXITCODE
.\wordstat.exe sample.txt notes.txt; $LASTEXITCODE
```

```text
wordstat: --top: The input string 'many' was not in a correct format.
2
wordstat: no file
usage: wordstat [--top <n>] <file>
2
wordstat: Could not find file 'C:\Users\you\ncs-tutorial\wordstat\missing.txt'.
1
wordstat: one file at a time
usage: wordstat [--top <n>] <file>
2
```

On .NET, `dotnet run -- …` prints the same for each.

**Exceptions natively:**

- `throw`, `try`, `catch` (with `when` filters), `finally` and `throw;` work as in C#. The exceptions are the native core's classes, under .NET's names, with .NET's messages; your own exception classes derive from the core's `System.Exception`, as `UsageException` does.
- A `catch` for a .NET exception type that the native core does not define is a C# error natively (CS0155): that type does not derive from the core's `Exception`.
- **A caught exception is freed when its `catch` clause ends.** Do not keep a reference to it past the clause. To keep one, take it with `Object.AcquireException`, and free it yourself when you are done, as in this small program of its own, `acquire.cs`:

  ```csharp
  using System;
  using System.IO;

  int before = NativeDiagnostics.LiveObjects();
  Exception? failure = Check("missing.txt");
  Console.WriteLine(failure?.GetType().Name);
  failure.Free();
  Console.WriteLine($"objects left alive: {NativeDiagnostics.LiveObjects() - before}");

  static Exception? Check(string path)
  {
      try
      {
          File.ReadAllLines(path);
          return null;
      }
      catch (IOException e)
      {
          return Object.AcquireException(e);   // kept past the clause: the caller frees it
      }
  }
  ```

  This prints `FileNotFoundException` and `objects left alive: 0`, natively and on .NET.

### Step 5: Several files at once: tasks and `async`

Last, count several files at once, each on the thread pool, and add up what they counted. This is the complete program; the changes from step 4 are:

- `using System.Threading.Tasks;`, and `Options` holds the paths of several files (`string[] Paths`).
- `WordCounter.Add` adds what another counter counted.
- `CountFile` counts one file into a new counter, which it gives to its caller.
- `Report` is an `async` method: it starts a `Task.Run` for each file, awaits `Task.WhenAll`, adds the counters up and frees them; `Main` is `async` too.

```csharp
// wordstat: the lines, words and characters of text files, and their most frequent words.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

/// <summary>A word and how often it occurs: a value, which nothing frees.</summary>
record struct WordCount(string Word, int Count);

/// <summary>What the command line asks for.</summary>
readonly record struct Options(int Top, string[] Paths);

/// <summary>A command line the program cannot use.</summary>
sealed class UsageException(string message) : Exception(message);

/// <summary>Counts the lines, words and characters given to it, and how often each word occurs.</summary>
sealed class WordCounter : IDisposable
{
    readonly Dictionary<string, int> _counts = new(StringComparer.Ordinal);

    public int Lines { get; private set; }
    public int Words { get; private set; }
    public int Characters { get; private set; }
    public int DistinctWords => _counts.Count;

    // Natively, Free runs the destructor: the counter frees the dictionary it owns.
    ~WordCounter() => _counts.Free();

    // Nothing to release here: .NET's using needs IDisposable, and natively using calls Dispose, then frees.
    public void Dispose() { }

    public void AddLine(string line)
    {
        Lines++;
        Characters += line.Length;
        foreach (string word in WordsOf(line))
        {
            Words++;
            _counts[word] = _counts.TryGetValue(word, out int count) ? count + 1 : 1;
        }
    }

    public int CountOf(string word) => _counts.TryGetValue(word, out int count) ? count : 0;

    /// <summary>Adds what another counter counted.</summary>
    public void Add(WordCounter other)
    {
        Lines += other.Lines;
        Words += other.Words;
        Characters += other.Characters;
        foreach (KeyValuePair<string, int> pair in other._counts) _counts[pair.Key] = CountOf(pair.Key) + pair.Value;
    }

    /// <summary>The average length of the different words.</summary>
    public double AverageLength => _counts.Keys.Average(word => word.Length);

    /// <summary>The n most frequent words, the most frequent first, words of equal counts in ordinal order.</summary>
    public List<WordCount> Top(int n)
    {
        var byCount = _counts.OrderByDescending(pair => pair.Value);
        var ordered = byCount.ThenBy(pair => pair.Key, StringComparer.Ordinal);
        var first = ordered.Take(n);
        var selected = first.Select(pair => new WordCount(pair.Key, pair.Value));
        List<WordCount> top = selected.ToList();
        // Natively, each lazy operator's result is an object of its own, which the program frees.
        selected.Free();
        first.Free();
        ordered.Free();
        byCount.Free();
        return top;
    }

    /// <summary>The words of a line in lower case: its runs of letters, digits and apostrophes.</summary>
    static IEnumerable<string> WordsOf(string line)
    {
        int start = -1;
        for (int i = 0; i <= line.Length; i++)
        {
            bool inWord = i < line.Length && (char.IsLetterOrDigit(line[i]) || line[i] == '\'');
            if (inWord && start < 0) start = i;
            else if (!inWord && start >= 0)
            {
                yield return line.Substring(start, i - start).ToLowerInvariant();
                start = -1;
            }
        }
    }
}

static class Program
{
    static async Task<int> Main(string[] args)
    {
        try
        {
            Options options = Parse(args);
            int before = NativeDiagnostics.LiveObjects();
            await Report(options);
            Console.WriteLine($"objects left alive: {NativeDiagnostics.LiveObjects() - before}");
            return 0;
        }
        catch (UsageException e)
        {
            Console.Error.WriteLine($"wordstat: {e.Message}");
            Console.Error.WriteLine("usage: wordstat [--top <n>] <file>...");
            return 2;
        }
        catch (FormatException e)
        {
            Console.Error.WriteLine($"wordstat: --top: {e.Message}");
            return 2;
        }
        catch (IOException e)
        {
            Console.Error.WriteLine($"wordstat: {e.Message}");
            return 1;
        }
    }

    static Options Parse(string[] args)
    {
        int top = 5;
        var paths = new List<string>();
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] == "--top")
            {
                if (i + 1 == args.Length) throw new UsageException("--top needs a number");
                top = int.Parse(args[++i]);
            }
            else paths.Add(args[i]);
        }
        string[] files = paths.ToArray();
        paths.Free();
        if (files.Length == 0) throw new UsageException("no file");
        return new Options(top, files);
    }

    /// <summary>Counts one file; the caller frees the counter.</summary>
    static WordCounter CountFile(string path)
    {
        var counter = new WordCounter();
        try
        {
            foreach (string line in File.ReadAllLines(path)) counter.AddLine(line);
            return counter;
        }
        catch
        {
            counter.Free();
            throw;
        }
    }

    static async Task Report(Options options)
    {
        // Each file is counted on the thread pool, all at once.
        var tasks = new List<Task<WordCounter>>();
        foreach (string path in options.Paths) tasks.Add(Task.Run(() => CountFile(path)));
        Task<WordCounter[]> all = Task.WhenAll(tasks);
        WordCounter[] counters = await all;

        using (var total = new WordCounter())
        {
            for (int i = 0; i < counters.Length; i++)
            {
                WordCounter counter = counters[i];
                Console.WriteLine($"{options.Paths[i]}: {counter.Lines} lines, {counter.Words} words, {counter.Characters} characters");
                total.Add(counter);
                counter.Free();
            }
            Console.WriteLine($"{total.DistinctWords} different words, {total.AverageLength:F1} characters long on average");
            List<WordCount> top = total.Top(options.Top);
            foreach (WordCount entry in top) Console.WriteLine($"  {entry.Word,-10}{entry.Count,3}");
            top.Free();
        }

        // The tasks are counted, as strings are: the last reference let go frees each one. The list is a class object.
        tasks.Free();
    }
}
```

```powershell
ncs wordstat.cs
.\wordstat.exe sample.txt notes.txt
```

```text
sample.txt: 6 lines, 60 words, 331 characters
notes.txt: 2 lines, 17 words, 88 characters
45 different words, 4.9 characters long on average
  the         9
  it          5
  program     5
  native      4
  no          4
objects left alive: 3
```

On .NET (`dotnet run -- sample.txt notes.txt`), the same, except for the last line:

```text
objects left alive: 0
```

**Threads and tasks natively:**

- **Threads are Windows threads**, and `Task.Run` runs its work on Windows' thread pool, as on .NET. Reference counts are atomic, so strings and arrays may be shared between threads. What .NET leaves unsafe across threads (`List<T>`, `Dictionary<TKey, TValue>`) is unsafe natively too: here each task fills a counter of its own.
- **Tasks are counted,** as strings are: a task is freed when the last reference to it is let go, on whichever thread, so `Report` frees none of the tasks it makes, and an awaited task is freed once the `await` has its result (the Language Reference, section 12.6). The list that holds them is a class object, which `Report` frees.
- **The three objects left alive** belong to the native core's thread pool and task machinery, which makes them the first time a program uses tasks and keeps them; there are three for one file or four, and they do not grow.
- **`CountFile` frees what it gave nobody.** Where reading fails, it frees the counter it made, then rethrows with `throw;`. On .NET the garbage collector would collect it.
- **Also available natively:** async lambdas (`Task.Run(async () => …)`), `ValueTask`, `await` in a `catch` or `finally` clause, `await foreach` and `await using`, `File`'s async methods (which do their work at once, on the caller's thread) and `Console.ReadLine`.

You now have a native console program that reads files, uses classes, collections, LINQ, records, exceptions and the thread pool, frees everything it makes, and builds unchanged with .NET. The finished `wordstat.exe` is 813,568 bytes, and it still imports only from `kernel32.dll` and `ntdll.dll`.

---

## 4. Static initialization runs at start

In .NET, a class's static fields are initialized when the class is first used. Natively, all static initialization runs **once at program start, before `Main`, in source order**: the files in the order you name them, and the types in each file in the order they are declared. The difference shows when one initializer reads another type's static field. In a folder of its own, `statics.cs`:

```csharp
// When static initialization runs: natively at start, in source order; on .NET at first use.
using System;

Console.WriteLine("Main starts");
Console.WriteLine(Banner.Text);

static class Banner
{
    public static readonly string Text;

    static Banner()
    {
        Console.WriteLine("initializing Banner");
        Text = "== " + Names.Title + " ==";
    }
}

static class Names
{
    public static readonly string Title;

    static Names()
    {
        Console.WriteLine("initializing Names");
        Title = "wordstat".ToUpperInvariant();
    }
}
```

Natively (`ncs statics.cs`, then `.\statics.exe`):

```text
initializing Banner
initializing Names
Main starts
==  ==
```

On .NET (with a project file like `hello.csproj`; `dotnet run`):

```text
Main starts
initializing Banner
initializing Names
== WORDSTAT ==
```

Natively, `Banner` comes first in the source, so it is initialized first, before `Main`, and reads `Names.Title` while it is still `null`. (A `null` string concatenates as nothing, as in C#.)

What to do about it:

- Declare what an initializer reads before the initializer, or compute such a value when it is first needed (a static property, `Lazy<T>`). With `Names` declared before `Banner`, the native program prints:

  ```text
  initializing Names
  initializing Banner
  Main starts
  == WORDSTAT ==
  ```

- Or compile with `--first-use`, which initializes each type before its first use, as C# does:

  ```powershell
  ncs --first-use statics.cs -o statics-first-use.exe
  .\statics-first-use.exe
  ```

  ```text
  Main starts
  initializing Names
  initializing Banner
  == WORDSTAT ==
  ```

  The banner is right now. The two initializers still run in another order than .NET's, since `Names` is initialized before `Banner`'s initializer starts rather than in the middle of it.

The User Manual describes `--first-use`, and the Language Reference the rules of static initialization.

---

## 5. When something goes wrong

### Compile errors

`ncs` reports errors only, one per line, as `file(line,column): error CODE: message`:

- `CS` codes are C#'s own, from Roslyn: the program is not valid C#, or uses a member that the native core does not have (`CS0117`).
- `NC0001`: valid C# that Native C# does not compile yet. Rewrite that piece (section 3, step 3).
- `NC0002` and the `NCP` codes point at a problem in the compiler rather than in your program.

The User Manual's "Diagnostics and exit codes" lists every code.

### A program that frees twice

Explicit freeing brings explicit mistakes. This program frees one list twice:

```csharp
using System;
using System.Collections.Generic;

var names = new List<string> { "ann", "bob" };
Console.WriteLine(names.Count);
names.Free();
names.Free();
Console.WriteLine("done");
```

Natively it prints `2` and then ends without printing `done`:

```powershell
ncs doublefree.cs
.\doublefree.exe; '{0:X8}' -f $LASTEXITCODE
```

```text
2
C0000374
```

`0xC0000374` is Windows' code for heap corruption. In a larger program it usually happens later and elsewhere, in some unrelated allocation. To find the cause, compile with `--trace`: a freed object is then kept and marked, and the second free, or a later use of it, is reported with the function it happens in:

```powershell
ncs --trace doublefree.cs -o doublefree-trace.exe
.\doublefree-trace.exe
```

```text
System.Text.RegularExpressions.Regex..cctor()
2
Free of an object freed already in Program.<Main>$(string[])
```

(`--trace` also writes each static initializer as it runs, here one of the native core's, and writes a map of the executable's functions beside it, `doublefree-trace.map`.) On .NET, the helper library's `Free` catches the mistake at once; the output begins:

```text
2
Unhandled exception. System.InvalidOperationException: This System.Collections.Generic.List`1[System.String] was freed before (NC-003.1).
   at System.NativeObjectLifetime.Free(Object instance) in C:\src\DevTools\src\frontends\csharp\NativeCSharp.Helpers\ObjectLifetime.cs:line 27
```

So running a program on .NET too, as this tutorial did, is a cheap check of its frees. It is not a complete one: .NET's garbage collector hides leaks, and a use of an object after its `Free` goes unnoticed there.

### Leaks

Call `NativeDiagnostics.LiveObjects()` before and after a piece of work, as `wordstat` does: a count that grows is a leak. It counts strings, arrays, delegates, closures and boxes; a forgotten class object shows through what it holds.

### ncs does not start, or cannot find LLVM or the core

See the User Manual's "Troubleshooting". Most often the toolchain has not been fetched (section 1, step 2), or `ncs.exe` was copied out of the clone.

---

## 6. Native C# and .NET at a glance

The differences this tutorial met, and where to read more:

| Topic | .NET | Native C# |
|---|---|---|
| The executable | IL in a `.dll`, run by the .NET runtime | x64 machine code that imports only from Windows |
| Implicit usings | On in `dotnet new` projects | None: write your `using` directives |
| Class objects | Collected by the garbage collector | Freed by the program: `Free`, `FreeAndNil`, `using`, a destructor of their owner |
| Strings, arrays, delegates, closures, boxes | Collected | Reference counted, freed with their last reference; never `Free` them |
| `using` | Needs `IDisposable`; disposes | Disposes if it can, then frees; `IDisposable` optional in the statement form |
| `~C()` | A finalizer, run by the collector some time later | A destructor, run by `Free`, derived class first |
| Lazy LINQ results | Collected | Class objects to free |
| Records | Collected | `record struct`: a value; `record` (class): free each one |
| Exceptions | Stack traces | Stack traces of modules and offsets, of methods, files and lines with `-g`; a caught exception is freed when its clause ends (`Object.AcquireException` keeps it) |
| Tasks | Collected | Class objects; free those you keep (an open design question) |
| Static initialization | At a type's first use | At start, in source order (`--first-use` for C#'s timing) |
| Reflection | Full | Type names, `typeof` and `GetType()`; member reflection refused |
| Unsupported code | Not applicable | Refused at compile time: `NC0001`, or `CS0117` for a member the native core lacks |
| Formatting | The current culture | The invariant culture, always (`5.0`, never `5,0`) |
| Console input, async file I/O | Available | Not yet in the native core |
| Finding lifetime mistakes | Not needed | `NativeDiagnostics.LiveObjects()`, `ncs --trace`, and running on .NET with the helper library |

---

## 7. Where to go next

- **[NCS User Manual](NCS-User-Manual.md):** every option of `ncs` (`-O0`, `-r`, `-d`, `--resource`, `--stack`, the listings), its environment variables, its diagnostics and exit codes, the precompiled core cache, and Stage 1, the native `ncs`.
- **[Native C# Language Reference](Native-CSharp-Language-Reference.md):** the full rules wherever Native C# differs from .NET's C#: lifetimes, `using` and destructors, exceptions, generics, interfaces, static initialization, threads and tasks, and what is refused.
- **`runtime\NativeCore\README.md`:** what the native core implements of .NET's class library, type by type.
- **The design:** `Documents\NativeCSharp-Comprehensive-Implementation-Plan.md`, and the decision records in `Documents\decisions\`, above all [NC-001, native classes](decisions/NC-001-native-classes.md), [NC-002, explicit destruction](decisions/NC-002-explicit-destruction.md) and [its amendment, `using` frees](decisions/NC-002-amendment-using-frees.md). [The compatibility matrix](conformance/language-compatibility-matrix.md) records the deliberate deviations from C#.
- **Working examples:** `tests\NativeExecution\Program.cs` holds more than two hundred small programs that the checks compile natively and compare with .NET, from strings and generics to threads and `async`; search it for the feature you want to use.
