// The core's mark of the system's functions that never call the program back (TO-DO "Native C#: Imports That Never Call Back,
// for Borrowed Arguments", the user's answer (a)): on an extern method of a system library's class (Kernel32, User32, Icu and
// the others, NativeCore.SystemLibraryOf in the frontend), it says that the function, by Windows' documentation, runs none of
// the program's code on the calling thread while it runs: it takes no callback, dispatches no message, runs no hook, activates
// no COM object, loads no DLL and waits no alertable wait. The C# frontend marks the import so in HNIR (Function.NeverCallsBack),
// and the lifetime lowering's summaries then take a call of it as writing nothing of the program's but through what it is given,
// so that a field's, a global's or an element's argument of a function that calls it goes without a retain. A function that runs
// code on another thread (a thread's start, the pool's callback, an I/O completion) is no call back for this purpose. But a
// function that lets a lock go (ReleaseSRWLockExclusive, SleepConditionVariableSRW, SetEvent) is not marked, though it calls
// nothing back: once the lock is let go, another thread may replace, under it, what the caller read under it and lent to the
// call (the Language Reference's 12.4, rule 2), so a call that lets a lock go may write anything. An import without the mark
// may call back whatever native code may reach. The frontend reads the mark in the core's source only; a program's own
// declarations ([DllImport], [LibraryImport]) are never so marked, whatever attributes they carry. The core's README lists
// what is marked.
#nullable enable

namespace NativeCore
{
    using System;
    sealed class NeverCallsBackAttribute : Attribute
    {
    }
}
