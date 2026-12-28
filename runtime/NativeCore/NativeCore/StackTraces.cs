// Exceptions' stack traces (TO-DO "Native C#: Exception's Remaining Members"): ExceptionLifetime.Thrown keeps the return
// addresses of the frames where an exception is first thrown (kernel32's RtlCaptureStackBackTrace, which walks the
// image's unwind tables), in a block of the system's memory that the exception frees, and Exception.StackTrace writes them as .NET writes its frames, one "   at " line each, each
// named by its function, file and line where the PDB of its module is beside it (Symbols; Documents/architecture/native-debug-info-v1-draft.md,
// section 7.2), else by its module and its offset in it, which the linker's map of the same build names.
#nullable enable

namespace NativeCore
{
    using System;
    static unsafe class StackTraces
    {
        /// <summary>The most frames kept: RtlCaptureStackBackTrace takes fewer than 63 frames, skipped ones included, on older Windows.</summary>
        public const int Most = 60;

        /// <summary>
        /// The first `count` addresses at `frames`, kept in a block of the system's memory (LocalAlloc) after their count, which
        /// the exception releases (Release): not a counted array, which an exception the program never frees would hold.
        /// </summary>
        public static nint Keep(nint* frames, int count)
        {
#if UNIX
            var block = (nint*)LibSystem.Malloc((nuint)((count + 1) * sizeof(nint)));
#else
            var block = (nint*)Kernel32.LocalAlloc(0, (nuint)((count + 1) * sizeof(nint)));
#endif
            if (block == null) return 0;
            block[0] = count;
            for (int i = 0; i < count; i++) block[i + 1] = frames[i];
            return (nint)block;
        }

        /// <summary>
        /// The frames of a fault's exception from the routine that faulted on (Documents/architecture/access-violation-v1-draft.md,
        /// section 5.6), the platform's before it left out: the exception's constructor, __nc_fault_throw and __nc_fault_entry, the
        /// routine the backend resumes a faulting thread at, whose return address is followed by int3 and a mark (the backend's
        /// X64.cs, FaultEntryAssembly). "FAULTAT": the next frame is the faulting instruction, given one more, since Format looks
        /// a frame up less one, as a return address; "FAULTIN": it is the return address of the call that faulted. The frames
        /// move down to the first; returns how many are left, all of them where no frame has the mark.
        /// </summary>
        public static int FromFault(nint* frames, int count)
        {
            for (int i = 0; i < count; i++)
            {
                if ((nuint)frames[i] < 0x10000) continue;
#if ARM64
                if (*(uint*)frames[i] != Arm64Brk0) continue;
                ulong mark = *(ulong*)(frames[i] + 4);
                if (mark != Arm64FaultAt && mark != Arm64FaultIn) continue;
                int left = count - i - 1;
                for (int k = 0; k < left; k++) frames[k] = frames[i + 1 + k];
                if (mark == Arm64FaultAt && left > 0) frames[0] += 1;
                return left;
#else
                ulong mark = *(ulong*)frames[i];
                if (mark != FaultAt && mark != FaultIn) continue;
                int left = count - i - 1;
                for (int k = 0; k < left; k++) frames[k] = frames[i + 1 + k];
                if (mark == FaultAt && left > 0) frames[0] += 1;
                return left;
#endif
            }
            return count;
        }

        /// <summary>The marks after __nc_fault_entry's calls: on x64 int3 + "FAULTAT"/"FAULTIN"; on ARM64 brk #0 + "FAULTAT\0"/"FAULTIN\0".</summary>
#if ARM64
        const uint Arm64Brk0 = 0xD4200000;
        const ulong Arm64FaultAt = 0x005441544C554146, Arm64FaultIn = 0x004E49544C554146;
#else
        const ulong FaultAt = 0x5441544C554146CC, FaultIn = 0x4E49544C554146CC;
#endif

        /// <summary>Releases the frames Keep kept; 0 is none.</summary>
        public static void Release(nint kept)
        {
#if UNIX
            if (kept != 0) LibSystem.Free((void*)kept);
#else
            if (kept != 0) Kernel32.LocalFree(kept);
#endif
        }

        /// <summary>
        /// The frames Keep kept, one "   at " line each, separated by CRLF as .NET's are: a frame its module's PDB names as .NET
        /// names it, "   at Program.Main() in D:\app\Program.cs:line 12" (Symbols.Name), any other "   at module+0xoffset", and an
        /// address outside every module as itself.
        /// </summary>
        public static string Format(nint kept)
        {
            var frames = (nint*)kept + 1;
            int count = (int)((nint*)kept)[0];
            var text = new System.Text.StringBuilder();
#if UNIX
            for (int i = 0; i < count; i++)
            {
                if (i > 0) text.Append('\n');
                text.Append("   at ");
                DarwinDlInfo info = default;
                if (LibSystem.DlAddr(frames[i], &info) != 0 && info.FileName != 0)
                {
                    var file = LibSystem.FromUtf8((byte*)info.FileName);
#if MACOS
                    if (TrySymbolizeWithAtos(file, info.BaseAddress, frames[i] - 1, text)) continue;
#elif LINUX
                    if (TrySymbolizeWithAddr2Line(file, info.BaseAddress, frames[i] - 1, text)) continue;
#endif
                    var symName = (byte*)info.SymbolName;
                    if (symName != null && *symName != 0)
                    {
                        text.Append(LibSystem.FromUtf8(symName));
                        text.Append("+0x").Append(((long)(frames[i] - info.SymbolAddress)).ToString("X"));
                    }
                    else
                    {
                        int slash = file.LastIndexOf('/');
                        text.Append(slash >= 0 ? file.Substring(slash + 1) : file);
                        text.Append("+0x").Append(((long)(frames[i] - info.BaseAddress)).ToString("X"));
                    }
                }
                else
                {
                    text.Append("0x").Append(((long)frames[i]).ToString("X16"));
                }
            }
#else
            char* name = stackalloc char[261];
            Symbols.Enter();
            try
            {
                bool named = Symbols.Loaded();
                for (int i = 0; i < count; i++)
                {
                    if (i > 0) text.Append("\r\n");
                    text.Append("   at ");
                    nint module = 0;
                    // GET_MODULE_HANDLE_EX_FLAG_FROM_ADDRESS | GET_MODULE_HANDLE_EX_FLAG_UNCHANGED_REFCOUNT
                    uint length = Kernel32.GetModuleHandleExW(6, (void*)frames[i], &module) != 0 ? Kernel32.GetModuleFileNameW(module, name, 261) : 0;
                    if (length == 0 || length >= 261)
                    {
                        text.Append("0x").Append(((long)frames[i]).ToString("X16"));
                        continue;
                    }
                    if (named && Symbols.Name(text, frames[i], module, name)) continue;
                    int start = (int)length;
                    while (start > 0 && name[start - 1] != '\\' && name[start - 1] != '/') start--;
                    for (int k = start; k < (int)length; k++) text.Append(name[k]);
                    text.Append("+0x").Append(((long)(frames[i] - module)).ToString("X"));
                }
            }
            finally
            {
                Symbols.Exit();
            }
#endif
            var result = text.ToString();
            Object.Free(text);
            return result;
        }

        /// <summary>The program's name: its executable's file name without the extension, which .NET's Source gives as its assembly's name.</summary>
        public static string ProgramName()
        {
            var path = Intrinsics.ModulePath();
            int start = path.Length;
            while (start > 0 && path[start - 1] != '\\' && path[start - 1] != '/') start--;
            int end = path.Length;
            for (int i = path.Length - 1; i > start; i--)
                if (path[i] == '.')
                {
                    end = i;
                    break;
                }
            return path.Substring(start, end - start);
        }
#if MACOS
        /// <summary>
        /// Symbolizes a macOS frame address to "Func in File:line N" via /usr/bin/atos when a sibling .dSYM bundle
        /// exists beside the Mach-O image. Falls back to dladdr cleanly when no .dSYM or atos is present.
        /// </summary>
        static bool TrySymbolizeWithAtos(string imagePath, nint loadAddress, nint pc, System.Text.StringBuilder text)
        {
            byte[] dsymPath = LibSystem.ToUtf8(imagePath + ".dSYM");
            fixed (byte* pDsym = dsymPath)
                if (LibSystem.Access(pDsym, LibSystem.F_OK) != 0) return false;
            byte[] atosBin = LibSystem.ToUtf8("/usr/bin/atos");
            fixed (byte* pAtos = atosBin)
                if (LibSystem.Access(pAtos, LibSystem.F_OK) != 0) return false;

            int* fds = stackalloc int[2];
            if (LibSystem.Pipe(fds) != 0) return false;

            byte* actions = stackalloc byte[64];
            if (LibSystem.SpawnFileActionsInit(actions) != 0)
            {
                LibSystem.Close(fds[0]);
                LibSystem.Close(fds[1]);
                return false;
            }
            string? line = null;
            try
            {
                LibSystem.SpawnFileActionsAddDup2(actions, fds[1], 1);
                LibSystem.SpawnFileActionsAddClose(actions, fds[0]);
                LibSystem.SpawnFileActionsAddClose(actions, fds[1]);

                byte[] a0 = atosBin;
                byte[] a1 = LibSystem.ToUtf8("-o");
                byte[] a2 = LibSystem.ToUtf8(imagePath);
                byte[] a3 = LibSystem.ToUtf8("-l");
                byte[] a4 = LibSystem.ToUtf8("0x" + ((long)loadAddress).ToString("x"));
                byte[] a5 = LibSystem.ToUtf8("0x" + ((long)pc).ToString("x"));

                int pid = 0;
                int rc;
                fixed (byte* p0 = a0)
                fixed (byte* p1 = a1)
                fixed (byte* p2 = a2)
                fixed (byte* p3 = a3)
                fixed (byte* p4 = a4)
                fixed (byte* p5 = a5)
                {
                    byte** argv = stackalloc byte*[7];
                    argv[0] = p0; argv[1] = p1; argv[2] = p2; argv[3] = p3; argv[4] = p4; argv[5] = p5; argv[6] = null;
                    byte** envp = *LibSystem.NSGetEnviron();
                    rc = LibSystem.PosixSpawnP(&pid, p0, actions, null, argv, envp);
                }
                LibSystem.Close(fds[1]);
                fds[1] = -1;

                if (rc == 0 && pid > 0)
                {
                    byte* buf = stackalloc byte[512];
                    int total = 0;
                    while (total < 511)
                    {
                        nint n = LibSystem.Read(fds[0], buf + total, (nuint)(511 - total));
                        if (n <= 0) break;
                        total += (int)n;
                    }
                    int status = 0;
                    LibSystem.WaitPid(pid, &status, 0);
                    if (total > 0)
                    {
                        while (total > 0 && (buf[total - 1] == (byte)'\n' || buf[total - 1] == (byte)'\r')) total--;
                        line = LibSystem.FromUtf8(buf, total);
                    }
                }
            }
            finally
            {
                LibSystem.SpawnFileActionsDestroy(actions);
                if (fds[0] >= 0) LibSystem.Close(fds[0]);
                if (fds[1] >= 0) LibSystem.Close(fds[1]);
            }

            if (string.IsNullOrEmpty(line) || line.StartsWith("0x", StringComparison.OrdinalIgnoreCase)) return false;
            // Format atos output: "Func (in img) (File.cs:42)" -> "Func in File.cs:line 42"
            int inIdx = line.IndexOf(" (in ", StringComparison.Ordinal);
            if (inIdx <= 0) return false;
            string func = line.Substring(0, inIdx);
            text.Append(func);
            int locStart = line.LastIndexOf(" (", StringComparison.Ordinal);
            if (locStart > inIdx && line[line.Length - 1] == ')')
            {
                string loc = line.Substring(locStart + 2, line.Length - locStart - 3);
                int colon = loc.LastIndexOf(':');
                if (colon > 0 && colon + 1 < loc.Length)
                {
                    text.Append(" in ").Append(loc.Substring(0, colon)).Append(":line ").Append(loc.Substring(colon + 1));
                }
            }
            return true;
        }
#elif LINUX
        /// <summary>
        /// Symbolizes a Linux ELF frame address to "Func in File:line N" via /usr/bin/addr2line (or llvm-symbolizer),
        /// supporting both embedded DWARF and split .debug files linked via .gnu_debuglink. Falls back to dladdr cleanly
        /// when no symbolizer or DWARF info is present.
        /// </summary>
        static bool TrySymbolizeWithAddr2Line(string imagePath, nint loadAddress, nint pc, System.Text.StringBuilder text)
        {
            byte[] a3 = LibSystem.ToUtf8(imagePath);
            fixed (byte* pImg = a3)
                if (LibSystem.Access(pImg, LibSystem.F_OK) != 0) return false;
            byte[]? toolBin = null;
            byte[] a2l = LibSystem.ToUtf8("/usr/bin/addr2line");
            fixed (byte* p = a2l)
                if (LibSystem.Access(p, LibSystem.F_OK) == 0) toolBin = a2l;
            if (toolBin == null) return false;

            int* fds = stackalloc int[2];
            if (LibSystem.Pipe(fds) != 0) return false;

            // Linux glibc posix_spawn_file_actions_t is 80 bytes (10 longs for 8-byte alignment).
            long* actionsBuf = stackalloc long[10];
            for (int k = 0; k < 10; k++) actionsBuf[k] = 0;
            void* actions = actionsBuf;
            if (LibSystem.SpawnFileActionsInit(actions) != 0)
            {
                LibSystem.Close(fds[0]);
                LibSystem.Close(fds[1]);
                return false;
            }
            string? output = null;
            try
            {
                LibSystem.SpawnFileActionsAddDup2(actions, fds[1], 1);
                LibSystem.SpawnFileActionsAddClose(actions, fds[0]);
                LibSystem.SpawnFileActionsAddClose(actions, fds[1]);

                long rel = (long)(pc - loadAddress);
                if (rel < 0) rel = (long)pc;
                byte[] a1 = LibSystem.ToUtf8("-f");
                byte[] a2 = LibSystem.ToUtf8("-e");
                byte[] a4 = LibSystem.ToUtf8("0x" + rel.ToString("x"));

                int pid = 0;
                int rc;
                fixed (byte* p0 = toolBin)
                fixed (byte* p1 = a1)
                fixed (byte* p2 = a2)
                fixed (byte* p3 = a3)
                fixed (byte* p4 = a4)
                {
                    byte** argv = stackalloc byte*[6];
                    argv[0] = p0; argv[1] = p1; argv[2] = p2; argv[3] = p3; argv[4] = p4; argv[5] = null;
                    byte** envp = LibSystem.GetEnviron();
                    rc = LibSystem.PosixSpawnP(&pid, p0, actions, null, argv, envp);
                }
                LibSystem.Close(fds[1]);
                fds[1] = -1;

                if (rc == 0 && pid > 0)
                {
                    byte* buf = stackalloc byte[512];
                    int total = 0;
                    while (total < 511)
                    {
                        nint n = LibSystem.Read(fds[0], buf + total, (nuint)(511 - total));
                        if (n <= 0) break;
                        total += (int)n;
                    }
                    int status = 0;
                    LibSystem.WaitPid(pid, &status, 0);
                    if (total > 0) output = LibSystem.FromUtf8(buf, total);
                }
            }
            finally
            {
                LibSystem.SpawnFileActionsDestroy(actions);
                if (fds[0] >= 0) LibSystem.Close(fds[0]);
                if (fds[1] >= 0) LibSystem.Close(fds[1]);
            }

            if (string.IsNullOrEmpty(output)) return false;
            int nl = output.IndexOf('\n');
            if (nl <= 0) return false;
            string func = output.Substring(0, nl).Trim();
            if (func.Length == 0 || func == "??") return false;
            int nl2 = output.IndexOf('\n', nl + 1);
            string loc = (nl2 > nl ? output.Substring(nl + 1, nl2 - nl - 1) : output.Substring(nl + 1)).Trim();
            int disc = loc.IndexOf(" (discriminator ", StringComparison.Ordinal);
            if (disc > 0) loc = loc.Substring(0, disc);

            text.Append(func);
            int colon = loc.LastIndexOf(':');
            if (colon > 0 && colon + 1 < loc.Length)
            {
                string srcFile = loc.Substring(0, colon);
                string lineStr = loc.Substring(colon + 1);
                if (srcFile != "??" && lineStr != "0" && lineStr != "?")
                    text.Append(" in ").Append(srcFile).Append(":line ").Append(lineStr);
            }
            return true;
        }
#endif
    }

    /// <summary>
    /// The functions, files and lines of frames, from the PDBs beside the modules (Documents/architecture/native-debug-info-v1-draft.md,
    /// section 7.2; TO-DO "Platform: Debug Information Part 6, Stack Traces With Names and Lines"), through System32's dbghelp.dll.
    /// It is loaded by its full path when a trace is first written, never imported: a program that writes no trace loads nothing,
    /// and no dbghelp.dll of the program's folder or the path is ever loaded. dbghelp is not safe across threads, so one lock
    /// serializes its calls, held while a trace is written (StackTraces.Format). Nothing of it runs where an exception is thrown,
    /// which keeps addresses only (ExceptionLifetime.Thrown). Its state holds no object, so no count of live objects sees it.
    /// A call the optimizer inlined is a frame of its own, as a debugger shows it, so that an -O2 trace still names the source's
    /// functions and lines where their code was inlined into another function.
    /// </summary>
#if !UNIX
    static unsafe class Symbols
    {
        // The lock; whether dbghelp was tried (1 loaded, 2 missing or failed); the process's handle it was given, a duplicate
        // of the process's own so that a program's own use of dbghelp on GetCurrentProcess() is another session; its functions,
        // those of inlined calls 0 where this dbghelp has none.
        static nint s_lock;
        static int s_state;
        static nint s_process, s_loadModule, s_fromAddress, s_lineFromAddress;
        static nint s_inlinedCount, s_inlinedQuery, s_fromInlined, s_lineFromInlined;

        /// <summary>The longest name read, in chars: dbghelp's MAX_SYM_NAME.</summary>
        const int MostName = 2000;

        /// <summary>Takes the lock.</summary>
        public static void Enter()
        {
            fixed (nint* l = &s_lock) Kernel32.AcquireSRWLockExclusive(l);
        }

        /// <summary>Lets the lock go.</summary>
        public static void Exit()
        {
            fixed (nint* l = &s_lock) Kernel32.ReleaseSRWLockExclusive(l);
        }

        /// <summary>Whether dbghelp is there to ask, loaded and initialized on the first call. Under the lock.</summary>
        public static bool Loaded()
        {
            if (s_state == 0) s_state = Load() ? 1 : 2;
            return s_state == 1;
        }

        /// <summary>
        /// System32's dbghelp.dll by its full path (LOAD_LIBRARY_SEARCH_SYSTEM32: its own imports from there too), its functions,
        /// its options, and a session of its own on this process, whose search path is the executable's folder; false where any
        /// of it fails, and no trace is then named.
        /// </summary>
        static bool Load()
        {
            char* path = stackalloc char[261 + 12];
            uint length = Kernel32.GetSystemDirectoryW(path, 261);
            if (length == 0 || length >= 261) return false;
            path[length] = (char)92;
            const string file = "dbghelp.dll";
            for (int i = 0; i < file.Length; i++) path[length + 1 + i] = file[i];
            path[length + 1 + file.Length] = '\0';
            nint library = Kernel32.LoadLibraryExW(path, 0, 0x800);
            if (library == 0) return false;
            nint setOptions = Function(library, "SymSetOptions"), initialize = Function(library, "SymInitializeW");
            nint loadModule = Function(library, "SymLoadModuleExW"), fromAddress = Function(library, "SymFromAddrW");
            nint lineFromAddress = Function(library, "SymGetLineFromAddrW64");
            if (setOptions == 0 || initialize == 0 || loadModule == 0 || fromAddress == 0 || lineFromAddress == 0) return false;
            nint inlinedCount = Function(library, "SymAddrIncludeInlineTrace"), inlinedQuery = Function(library, "SymQueryInlineTrace");
            nint fromInlined = Function(library, "SymFromInlineContextW"), lineFromInlined = Function(library, "SymGetLineFromInlineContextW");
            // SYMOPT_DEFERRED_LOADS (a module's PDB read when first asked), LOAD_LINES, FAIL_CRITICAL_ERRORS, IGNORE_NT_SYMPATH and
            // DISABLE_SYMSRV_AUTODETECT (no symbol server, no _NT_SYMBOL_PATH: no network while a trace is written), NO_PROMPTS;
            // NO_PUBLICS: a frame is named by the function the PDB describes there or not at all, never by the public symbol before
            // it, and with publics dbghelp drops every function whose name has an "@" (a lambda's, "Program.Main().lambda@100");
            // IGNORE_CVREC: the image's record names its PDB without a folder (/pdbaltpath:%_PDB%), which dbghelp would look for
            // in the current folder too, so a PDB is read only beside its image or in the executable's folder.
            ((delegate* unmanaged<uint, uint>)setOptions)(0x02089294);
            nint current = Kernel32.GetCurrentProcess(), process = 0;
            // DUPLICATE_SAME_ACCESS.
            if (Kernel32.DuplicateHandle(current, current, current, &process, 0, 0, 2) == 0) return false;
            var program = Intrinsics.ModulePath();
            int folder = program.Length;
            while (folder > 0 && program[folder - 1] != (char)92 && program[folder - 1] != '/') folder--;
            fixed (char* search = Kernel32.Text(program.Substring(0, folder)))
                if (((delegate* unmanaged<nint, char*, int, int>)initialize)(process, search, 0) == 0)
                {
                    Kernel32.CloseHandle(process);
                    return false;
                }
            s_process = process;
            s_loadModule = loadModule;
            s_fromAddress = fromAddress;
            s_lineFromAddress = lineFromAddress;
            if (inlinedCount != 0 && inlinedQuery != 0 && fromInlined != 0 && lineFromInlined != 0)
            {
                s_inlinedCount = inlinedCount;
                s_inlinedQuery = inlinedQuery;
                s_fromInlined = fromInlined;
                s_lineFromInlined = lineFromInlined;
            }
            return true;
        }

        /// <summary>A function of the library by its name, as GetProcAddress takes it: ASCII, ending in a zero byte.</summary>
        static nint Function(nint library, string name)
        {
            byte* ascii = stackalloc byte[32];
            for (int i = 0; i < name.Length; i++) ascii[i] = (byte)name[i];
            ascii[name.Length] = 0;
            return Kernel32.GetProcAddress(library, ascii);
        }

        /// <summary>
        /// Appends the frame as .NET writes one: its function, then " in " its file ":line " its line where the PDB has a line
        /// there ("Program.Main() in D:\app\Program.cs:line 12"), else the function alone; before it, each call inlined at its
        /// address, innermost first, as a frame of its own ("\r\n   at " between them), its line the inlined code's, and the
        /// function's line then that of the outermost inlined call. False, with nothing appended, where no PDB names the frame:
        /// its module has none beside it, or one of another build (dbghelp compares their identities), or only its exports name
        /// it (Windows' own DLLs without their PDBs). A frame's address is a return address, so it is looked up less one, in the
        /// call. The module (`path`, its full path; `module`, its base) is given to dbghelp first, which keeps it and reads its
        /// PDB when first asked; it gives 0 for a module it has. Its size goes with it, the image's SizeOfImage: without it,
        /// dbghelp knows the module's range only once it has read it, and the first address asked in a module was not found in
        /// it (ERROR_MOD_NOT_FOUND). Under the lock (Enter).
        /// </summary>
        public static bool Name(System.Text.StringBuilder text, nint frame, nint module, char* path)
        {
            // IMAGE_DOS_HEADER's e_lfanew at 0x3C; the NT headers' SizeOfImage after the signature, the file header and 56 bytes of the optional header.
            uint size = *(uint*)((byte*)module + *(int*)((byte*)module + 0x3C) + 4 + 20 + 56);
            ((delegate* unmanaged<nint, nint, char*, char*, ulong, uint, void*, uint, ulong>)s_loadModule)(s_process, 0, path, null, (ulong)(nuint)module, size, null, 0);
            ulong at = (ulong)(nuint)(frame - 1);
            // A SYMBOL_INFOW (88 bytes: SizeOfStruct at 0, Flags at 40, NameLen at 76, MaxNameLen at 80, Name at 84) and its name's room.
            byte* symbol = stackalloc byte[88 + 2 * MostName];
            // SYMFLAG_EXPORT: a name of the module's exports, not of its PDB.
            if (!Symbol(symbol, at, 0, false) || (*(uint*)(symbol + 40) & 0x200) != 0) return false;
            // The calls inlined there: dbghelp numbers them from the context SymQueryInlineTrace gives, the innermost, one more for
            // each call further out.
            uint inlined = s_inlinedCount == 0 ? 0 : ((delegate* unmanaged<nint, ulong, uint>)s_inlinedCount)(s_process, at);
            uint context = 0, index = 0;
            if (inlined > 0 && ((delegate* unmanaged<nint, ulong, uint, ulong, ulong, uint*, uint*, int>)s_inlinedQuery)(s_process, at, 0, at, at, &context, &index) != 0)
                for (uint k = 0; k < inlined; k++)
                    if (Symbol(symbol, at, context + k, true))
                    {
                        Append(text, symbol, at, context + k, true);
                        text.Append("\r\n   at ");
                    }
            Symbol(symbol, at, 0, false);
            Append(text, symbol, at, 0, false);
            return true;
        }

        /// <summary>The function at the address into `symbol`, or the inlined call's of the context; false where there is none.</summary>
        static bool Symbol(byte* symbol, ulong at, uint context, bool inlined)
        {
            for (int i = 0; i < 88; i++) symbol[i] = 0;
            *(uint*)symbol = 88;
            *(uint*)(symbol + 80) = MostName;
            ulong displacement = 0;
            int found = inlined
                ? ((delegate* unmanaged<nint, ulong, uint, ulong*, byte*, int>)s_fromInlined)(s_process, at, context, &displacement, symbol)
                : ((delegate* unmanaged<nint, ulong, ulong*, byte*, int>)s_fromAddress)(s_process, at, &displacement, symbol);
            return found != 0 && *(char*)(symbol + 84) != '\0';
        }

        /// <summary>
        /// Appends the name `symbol` holds, then " in " the file ":line " the line at the address, in the inlined call of the
        /// context or in the function's own code, where the PDB has one.
        /// </summary>
        static void Append(System.Text.StringBuilder text, byte* symbol, ulong at, uint context, bool inlined)
        {
            var name = (char*)(symbol + 84);
            for (int i = 0; i < MostName && name[i] != '\0'; i++) text.Append(name[i]);
            // An IMAGEHLP_LINEW64 (24 bytes on Win32: SizeOfStruct@0, LineNumber@8, FileName@12; 40 bytes on Win64: LineNumber@16, FileName@24).
            // Line 0 is code without a line (an artificial function's), and 0xF00000 and above are CodeView's lines hidden from debuggers.
#if X86
            const int lineSize = 24;
#else
            const int lineSize = 40;
#endif
            byte* line = stackalloc byte[lineSize];
            for (int i = 0; i < lineSize; i++) line[i] = 0;
            *(uint*)line = lineSize;
            uint displacement = 0;
            int found = inlined
                ? ((delegate* unmanaged<nint, ulong, uint, ulong, uint*, byte*, int>)s_lineFromInlined)(s_process, at, context, 0, &displacement, line)
                : ((delegate* unmanaged<nint, ulong, uint*, byte*, int>)s_lineFromAddress)(s_process, at, &displacement, line);
            if (found == 0) return;
#if X86
            uint number = *(uint*)(line + 8);
            var file = *(char**)(line + 12);
#else
            uint number = *(uint*)(line + 16);
            var file = *(char**)(line + 24);
#endif
            if (number == 0 || number >= 0xF00000 || file == null || file[0] == '\0') return;
            text.Append(" in ");
            for (int i = 0; file[i] != '\0'; i++) text.Append(file[i]);
            text.Append(":line ").Append(number);
        }
    }
#endif
}
