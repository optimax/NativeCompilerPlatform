// The system's functions the core calls (TO-DO "M8: Console, Files and Arguments"): kernel32's, by their names, which the
// frontend lowers to HNIR functions of a system library and the linker's import library supplies. Their parameters are
// integers and pointers; a string goes as a copy ending in a zero char (Kernel32.Text).
#nullable enable

namespace NativeCore
{
    using System;
    static unsafe class Kernel32
    {
        public const uint GenericRead = 0x80000000, GenericWrite = 0x40000000;
        public const uint ShareRead = 1, ShareAll = 7;
        public const uint CreateAlways = 2, OpenExisting = 3;
        public const uint AttributeNormal = 0x80, AttributeDirectory = 0x10;
        public const uint InvalidAttributes = 0xFFFFFFFF;
        public const int StdInput = -10, StdOutput = -11, StdError = -12;

        [NeverCallsBack] public static extern nint GetStdHandle(int stdHandle);
        [NeverCallsBack] public static extern int WriteFile(nint file, byte* buffer, uint bytesToWrite, uint* bytesWritten, nint overlapped);
        [NeverCallsBack] public static extern int ReadFile(nint file, byte* buffer, uint bytesToRead, uint* bytesRead, nint overlapped);
        // Reads and writes at an offset, and on a handle opened for overlapped I/O (TO-DO "Native C#: The File System's Leftovers"; FileIO).
        [NeverCallsBack] public static extern int GetOverlappedResult(nint file, byte* overlapped, uint* bytesTransferred, int wait);
        // The console (TO-DO "Native C#: Console's Terminal Members"; ConsolePal). A COORD goes by value as its two shorts in one int.
        [NeverCallsBack] public static extern uint GetFileType(nint file);
        [NeverCallsBack] public static extern int GetConsoleMode(nint handle, uint* mode);
        [NeverCallsBack] public static extern int SetConsoleMode(nint handle, uint mode);
        [NeverCallsBack] public static extern int GetConsoleScreenBufferInfo(nint output, byte* info);
        [NeverCallsBack] public static extern int SetConsoleTextAttribute(nint output, ushort attributes);
        [NeverCallsBack] public static extern int FillConsoleOutputCharacterW(nint output, char character, uint length, uint coord, uint* written);
        [NeverCallsBack] public static extern int FillConsoleOutputAttribute(nint output, ushort attribute, uint length, uint coord, uint* written);
        [NeverCallsBack] public static extern int SetConsoleCursorPosition(nint output, uint coord);
        [NeverCallsBack] public static extern int GetConsoleCursorInfo(nint output, uint* info);
        [NeverCallsBack] public static extern int SetConsoleCursorInfo(nint output, uint* info);
        [NeverCallsBack] public static extern uint GetConsoleTitleW(char* title, uint size);
        [NeverCallsBack] public static extern int SetConsoleTitleW(char* title);
        [NeverCallsBack] public static extern uint GetLargestConsoleWindowSize(nint output);
        [NeverCallsBack] public static extern int SetConsoleScreenBufferSize(nint output, uint size);
        [NeverCallsBack] public static extern int SetConsoleWindowInfo(nint output, int absolute, short* window);
        [NeverCallsBack] public static extern int ReadConsoleInputW(nint input, byte* records, uint length, uint* read);
        [NeverCallsBack] public static extern int PeekConsoleInputW(nint input, byte* records, uint length, uint* read);
        [NeverCallsBack] public static extern int Beep(uint frequency, uint duration);
        [NeverCallsBack] public static extern uint GetConsoleOutputCP();
        [NeverCallsBack] public static extern uint GetConsoleCP();
        [NeverCallsBack] public static extern int SetConsoleOutputCP(uint codePage);
        [NeverCallsBack] public static extern int SetConsoleCP(uint codePage);
        public static extern int SetConsoleCtrlHandler(delegate* unmanaged<uint, int> handler, int add);
        [NeverCallsBack] public static extern int WideCharToMultiByte(uint codePage, uint flags, char* wideChar, int wideCharCount, byte* multiByte, int multiByteCount, nint defaultChar, nint usedDefaultChar);
        [NeverCallsBack] public static extern int IsDBCSLeadByteEx(uint codePage, byte testChar);
        [NeverCallsBack] public static extern void SetLastError(uint error);
        [NeverCallsBack] public static extern int WriteConsoleW(nint output, char* buffer, uint charsToWrite, uint* charsWritten, nint reserved);
        [NeverCallsBack] public static extern int ReadConsoleW(nint input, char* buffer, uint charsToRead, uint* charsRead, nint control);
        [NeverCallsBack] public static extern int ReadConsoleOutputW(nint output, uint* buffer, uint size, uint coord, short* region);
        [NeverCallsBack] public static extern int WriteConsoleOutputW(nint output, uint* buffer, uint size, uint coord, short* region);
        [NeverCallsBack] public static extern nint CreateFileW(char* fileName, uint desiredAccess, uint shareMode, nint securityAttributes, uint creationDisposition, uint flagsAndAttributes, nint templateFile);
        [NeverCallsBack] public static extern int CloseHandle(nint handle);
        [NeverCallsBack] public static extern int GetFileSizeEx(nint file, long* size);
        [NeverCallsBack] public static extern int SetFilePointerEx(nint file, long distance, long* newPosition, uint moveMethod);
        [NeverCallsBack] public static extern int SetEndOfFile(nint file);
        [NeverCallsBack] public static extern int FlushFileBuffers(nint file);
        [NeverCallsBack] public static extern int ConnectNamedPipe(nint namedPipe, nint overlapped);
        [NeverCallsBack] public static extern int DisconnectNamedPipe(nint namedPipe);
        [NeverCallsBack] public static extern int LockFile(nint file, uint offsetLow, uint offsetHigh, uint bytesLow, uint bytesHigh);
        [NeverCallsBack] public static extern int UnlockFile(nint file, uint offsetLow, uint offsetHigh, uint bytesLow, uint bytesHigh);
        [NeverCallsBack] public static extern char* GetCommandLineW();
        [NeverCallsBack] public static extern uint GetFullPathNameW(char* fileName, uint bufferLength, char* buffer, nint filePart);
        [NeverCallsBack] public static extern int CreateDirectoryW(char* pathName, nint securityAttributes);
        [NeverCallsBack] public static extern nint FindFirstFileW(char* fileName, byte* findData);
        [NeverCallsBack] public static extern int FindNextFileW(nint findFile, byte* findData);
        [NeverCallsBack] public static extern int FindClose(nint findFile);
        [NeverCallsBack] public static extern uint GetFileAttributesW(char* fileName);
        [NeverCallsBack] public static extern uint GetLastError();
        [NeverCallsBack] public static extern int DeleteFileW(char* fileName);
        [NeverCallsBack] public static extern int CopyFileW(char* existingFileName, char* newFileName, int failIfExists);
        [NeverCallsBack] public static extern int RemoveDirectoryW(char* pathName);
        [NeverCallsBack] public static extern int DeleteVolumeMountPointW(char* volumeMountPoint);
        // Files, directories and paths (TO-DO "Native C#: Files, Directories and Paths: the Common Rest"). GetTempPath2W is what .NET
        // calls where Windows has it (Windows 11, Server 2022), as it does here.
        [NeverCallsBack] public static extern int GetFileAttributesExW(char* fileName, int infoLevelId, byte* fileInformation);
        [NeverCallsBack] public static extern int SetFileAttributesW(char* fileName, uint fileAttributes);
        [NeverCallsBack] public static extern int MoveFileExW(char* existingFileName, char* newFileName, uint flags);
        [NeverCallsBack] public static extern int ReplaceFileW(char* replacedFileName, char* replacementFileName, char* backupFileName, uint replaceFlags, nint exclude, nint reserved);
        [NeverCallsBack] public static extern uint GetTempPath2W(uint bufferLength, char* buffer);
        [NeverCallsBack] public static extern int SetFileInformationByHandle(nint file, int fileInformationClass, byte* fileInformation, uint bufferSize);
        // Handles, symbolic links and encryption (TO-DO "Native C#: The Surface Report's Rest"; FileHandles.cs). CreateSymbolicLinkW gives a BOOLEAN.
        [NeverCallsBack] public static extern int GetFileInformationByHandleEx(nint file, int fileInformationClass, byte* fileInformation, uint bufferSize);
        [NeverCallsBack] public static extern byte CreateSymbolicLinkW(char* symlinkFileName, char* targetFileName, uint flags);
        [NeverCallsBack] public static extern int DeviceIoControl(nint device, uint ioControlCode, void* inBuffer, uint inBufferSize, void* outBuffer, uint outBufferSize, uint* bytesReturned, nint overlapped);
        [NeverCallsBack] public static extern uint GetFinalPathNameByHandleW(nint file, char* filePath, uint filePathLength, uint flags);
        [NeverCallsBack] public static extern int GetVolumeInformationW(char* rootPathName, char* volumeNameBuffer, uint volumeNameSize, uint* volumeSerialNumber, uint* maximumComponentLength, uint* fileSystemFlags, char* fileSystemNameBuffer, uint fileSystemNameSize);
        // Drives and the watching of directories (TO-DO "Native C#: DriveInfo and FileSystemWatcher"; DriveInfo.cs, FileSystemWatcher.cs).
        [NeverCallsBack] public static extern uint GetDriveTypeW(char* rootPathName);
        [NeverCallsBack] public static extern int GetDiskFreeSpaceExW(char* directoryName, long* freeBytesAvailableToCaller, long* totalNumberOfBytes, long* totalNumberOfFreeBytes);
        [NeverCallsBack] public static extern int SetVolumeLabelW(char* rootPathName, char* volumeName);
        [NeverCallsBack] public static extern int SetThreadErrorMode(uint newMode, uint* oldMode);
        public static extern int ReadDirectoryChangesW(nint directory, void* buffer, uint bufferLength, int watchSubtree, uint notifyFilter, uint* bytesReturned, void* overlapped, nint completionRoutine);
        [NeverCallsBack] public static extern int CancelIoEx(nint file, void* overlapped);
        [NeverCallsBack] public static extern void StartThreadpoolIo(nint io);
        [NeverCallsBack] public static extern void CancelThreadpoolIo(nint io);
        // A file mapped into memory (TO-DO "M6: Binder: Memory-Mapped Files").
        [NeverCallsBack] public static extern nint CreateFileMappingW(nint file, nint attributes, uint protect, uint maximumSizeHigh, uint maximumSizeLow, char* name);
        [NeverCallsBack] public static extern void* MapViewOfFile(nint mapping, uint desiredAccess, uint offsetHigh, uint offsetLow, nuint bytesToMap);
        [NeverCallsBack] public static extern int UnmapViewOfFile(void* baseAddress);
        [NeverCallsBack] public static extern nuint VirtualQuery(void* address, byte* information, nuint length);
        // The ANSI code page's text, as .NET decodes an sbyte pointer's string on Windows (TO-DO "M6: Binder: String Members").
        [NeverCallsBack] public static extern int MultiByteToWideChar(uint codePage, uint flags, byte* multiByte, int multiByteCount, char* wideChar, int wideCharCount);
        // Unicode normalization, the system's (TO-DO "M6: Binder: String Members", the user's answer (a)): NORM_FORM is .NET's NormalizationForm.
        [NeverCallsBack] public static extern int NormalizeString(int normForm, char* source, int sourceLength, char* destination, int destinationLength);
        [NeverCallsBack] public static extern int IsNormalizedString(int normForm, char* source, int length);
        // The clock and the time zone (TO-DO "M6: Binder: DateTime Members").
        [NeverCallsBack] public static extern void GetSystemTimePreciseAsFileTime(long* systemTimeAsFileTime);
        // Marshal's unmanaged memory (TO-DO "M6: Binder: .NET Members III").
        [NeverCallsBack] public static extern nint LocalAlloc(uint flags, nuint bytes);
        [NeverCallsBack] public static extern nint LocalFree(nint memory);
        public static extern nint LoadLibraryW(char* fileName);
        [NeverCallsBack] public static extern uint GetDynamicTimeZoneInformation(byte* timeZoneInformation);
        [NeverCallsBack] public static extern int GetTimeZoneInformationForYear(ushort year, byte* dynamicTimeZoneInformation, byte* timeZoneInformation);
        // TimeZoneInfo (TO-DO "Native C#: TimeZoneInfo"; TimeZoneInfo.Windows.cs): the zone now, for DateTime.Now's offset;
        // the UI language and tzres.dll's MUI strings, for the zones' names.
        [NeverCallsBack] public static extern uint GetTimeZoneInformation(byte* timeZoneInformation);
        [NeverCallsBack] public static extern int GetUserPreferredUILanguages(uint flags, uint* numLanguages, char* languagesBuffer, uint* languagesBufferSize);
        public static extern nint LoadLibraryExW(char* fileName, nint file, uint flags);
        public static extern int FreeLibrary(nint module);
        // Processes, their pipes, the environment, sleeping and the performance counter (TO-DO "Self-Hosting: Processes and Threads").
        [NeverCallsBack] public static extern int CreatePipe(nint* readPipe, nint* writePipe, byte* pipeAttributes, uint size);
        [NeverCallsBack] public static extern int SetHandleInformation(nint handle, uint mask, uint flags);
        [NeverCallsBack] public static extern int CreateProcessW(char* applicationName, char* commandLine, nint processAttributes, nint threadAttributes, int inheritHandles,
            uint creationFlags, nint environment, char* currentDirectory, byte* startupInfo, byte* processInformation);
        [NeverCallsBack] public static extern uint WaitForSingleObject(nint handle, uint milliseconds);
        [NeverCallsBack] public static extern int GetExitCodeProcess(nint process, uint* exitCode);
        [NeverCallsBack] public static extern int TerminateProcess(nint process, uint exitCode);
        [NeverCallsBack] public static extern int PeekNamedPipe(nint pipe, byte* buffer, uint bufferSize, uint* bytesRead, uint* totalBytesAvailable, uint* bytesLeftThisMessage);
        [NeverCallsBack] public static extern void Sleep(uint milliseconds);
        [NeverCallsBack] public static extern uint GetEnvironmentVariableW(char* name, char* buffer, uint size);
        // The user's locale, its values and UI languages (TO-DO "Native C#: Cultures").
        [NeverCallsBack] public static extern int GetLocaleInfoEx(char* localeName, uint lcType, char* data, int length);
        [NeverCallsBack] public static extern int GetUserDefaultLocaleName(char* localeName, int length);
        // A calendar's setting the user can change: its two-digit year maximum (TO-DO "Native C#: Calendars").
        [NeverCallsBack] public static extern int GetCalendarInfoEx(char* localeName, uint calendar, nint reserved, uint calType, char* calData, int cchData, uint* value);
        [NeverCallsBack] public static extern int QueryPerformanceCounter(long* count);
        [NeverCallsBack] public static extern int QueryPerformanceFrequency(long* frequency);
        // Threads, their locks, condition variables and events, and how a process ends (TO-DO "Async and Await").
        public const uint Infinite = 0xFFFFFFFF, WaitObject0 = 0, WaitTimeout = 0x102, StackSizeIsReservation = 0x10000;
        public static extern nint CreateThread(nint threadAttributes, nuint stackSize, delegate* unmanaged<void*, uint> startAddress, void* parameter, uint creationFlags, uint* threadId);
        [NeverCallsBack] public static extern uint GetCurrentThreadId();
        [NeverCallsBack] public static extern int SwitchToThread();
        // Interlocked.MemoryBarrierProcessWide, as .NET's on Windows (TO-DO "Native C#: The Surface Report's Rest").
        [NeverCallsBack] public static extern void FlushProcessWriteBuffers();
        // Letting a lock go (its release, a wait on a condition, an event set) calls nothing back, but lets another thread replace, under
        // that lock, what the caller read under it and lent to the call (the Language Reference's 12.4, rule 2), so these three are not
        // marked as never calling back: a call that lets a lock go may write anything (NeverCallsBack.cs).
        [NeverCallsBack] public static extern void AcquireSRWLockExclusive(nint* srwLock);
        public static extern void ReleaseSRWLockExclusive(nint* srwLock);
        [NeverCallsBack] public static extern byte TryAcquireSRWLockExclusive(nint* srwLock);
        public static extern int SleepConditionVariableSRW(nint* conditionVariable, nint* srwLock, uint milliseconds, uint flags);
        [NeverCallsBack] public static extern void WakeConditionVariable(nint* conditionVariable);
        [NeverCallsBack] public static extern void WakeAllConditionVariable(nint* conditionVariable);
        [NeverCallsBack] public static extern nint CreateEventW(nint eventAttributes, int manualReset, int initialState, char* name);
        public static extern int SetEvent(nint handle);
        [NeverCallsBack] public static extern int ResetEvent(nint handle);
        public static extern void ExitProcess(uint exitCode);
        public static extern int TrySubmitThreadpoolCallback(delegate* unmanaged<void*, void*, void> callback, void* context, nint environment);
        // An asynchronous file handle bound to the pool, as .NET binds one (TO-DO "Native C#: Stream's Async Members"; SafeFileHandle).
        public static extern nint CreateThreadpoolIo(nint file, delegate* unmanaged<void*, void*, void*, uint, nuint, void*, void> callback, void* context, nint environment);
        [NeverCallsBack] public static extern void CloseThreadpoolIo(nint io);
        // Its operations completed by the binding's callback (TO-DO "Native C#: FileStream's Asynchronous I/O Completed by the Thread Pool"; FileIO).
        public static extern void WaitForThreadpoolIoCallbacks(nint io, int cancelPendingCallbacks);
        [NeverCallsBack] public static extern void DisassociateCurrentThreadFromCallback(void* instance);
        // Exceptions' stack traces (TO-DO "Native C#: Exception's Remaining Members"; StackTraces).
        [NeverCallsBack] public static extern ushort RtlCaptureStackBackTrace(uint framesToSkip, uint framesToCapture, nint* backTrace, uint* backTraceHash);
        [NeverCallsBack] public static extern int GetModuleHandleExW(uint flags, void* address, nint* module);
        [NeverCallsBack] public static extern uint GetModuleFileNameW(nint module, char* fileName, uint size);
        // Their names from the PDBs, through System32's dbghelp.dll, loaded when a trace is first written (TO-DO "Platform: Debug
        // Information Part 6, Stack Traces With Names and Lines"; Symbols). GetProcAddress of a forwarded export loads its DLL,
        // whose entry point runs on the calling thread, so it is not marked.
        public static extern nint GetProcAddress(nint module, byte* procName);
        [NeverCallsBack] public static extern int DuplicateHandle(nint sourceProcess, nint sourceHandle, nint targetProcess, nint* targetHandle, uint desiredAccess, int inheritHandle, uint options);
        // Windows' text of an HRESULT (TO-DO "Native C#: Exception's Remaining Members"; ComErrors).
        [NeverCallsBack] public static extern uint FormatMessageW(uint flags, nint source, uint messageId, uint languageId, char* buffer, uint size, nint arguments);
        // Environment's members (TO-DO "Native C#: Environment's Members"; EnvironmentMembers.cs). SYSTEM_INFO and the others go by pointer, as bytes.
        [NeverCallsBack] public static extern uint GetCurrentProcessId();
        [NeverCallsBack] public static extern nint GetCurrentProcess();
        [NeverCallsBack] public static extern int GetComputerNameW(char* buffer, uint* size);
        [NeverCallsBack] public static extern void GetSystemInfo(byte* systemInfo);
        [NeverCallsBack] public static extern void GetNativeSystemInfo(byte* systemInfo);
        [NeverCallsBack] public static extern int IsWow64Process(nint process, int* wow64Process);
        [NeverCallsBack] public static extern uint GetCurrentDirectoryW(uint bufferLength, char* buffer);
        [NeverCallsBack] public static extern int SetCurrentDirectoryW(char* pathName);
        [NeverCallsBack] public static extern uint GetLongPathNameW(char* shortPath, char* longPath, uint bufferLength);
        [NeverCallsBack] public static extern uint GetSystemDirectoryW(char* buffer, uint size);
        [NeverCallsBack] public static extern int SetEnvironmentVariableW(char* name, char* value);
        [NeverCallsBack] public static extern uint ExpandEnvironmentStringsW(char* source, char* destination, uint size);
        [NeverCallsBack] public static extern char* GetEnvironmentStringsW();
        [NeverCallsBack] public static extern int FreeEnvironmentStringsW(char* environment);
        [NeverCallsBack] public static extern uint GetLogicalDrives();
        [NeverCallsBack] public static extern int K32GetProcessMemoryInfo(nint process, byte* counters, uint size);
        [NeverCallsBack] public static extern int GetProcessTimes(nint process, long* creationTime, long* exitTime, long* kernelTime, long* userTime);
        [NeverCallsBack] public static extern void RaiseFailFastException(byte* exceptionRecord, nint contextRecord, uint flags);

        public static long PerformanceCounter()
        {
#if UNIX
            return 0;
#else
            long count;
            QueryPerformanceCounter(&count);
            return count;
#endif
        }

        public static long PerformanceFrequency()
        {
#if UNIX
            return 1;
#else
            long frequency;
            QueryPerformanceFrequency(&frequency);
            return frequency;
#endif
        }

        /// <summary>A string as the system takes it: its chars and a zero.</summary>
        public static char[] Text(string value)
        {
            var text = new char[value.Length + 1];
            for (int i = 0; i < value.Length; i++) text[i] = value[i];
            return text;
        }

        /// <summary>The string of the chars at a pointer, up to the first zero.</summary>
        public static string FromZeroTerminated(char* chars)
        {
            int length = 0;
            while (chars[length] != '\0') length++;
            var copy = new char[length];
            for (int i = 0; i < length; i++) copy[i] = chars[i];
            return new string(copy);
        }

        /// <summary>The attributes of a path, InvalidAttributes where there is nothing.</summary>
        public static uint Attributes(string path)
        {
#if UNIX
            return InvalidAttributes;
#else
            var text = Text(path);
            fixed (char* name = text) return GetFileAttributesW(name);
#endif
        }

        /// <summary>.NET's exception for the last error of an operation on a path.</summary>
        public static Exception Failure(string? path)
        {
#if UNIX
            return Win32Failure(0, path);
#else
            return Win32Failure((int)GetLastError(), path);
#endif
        }

        /// <summary>
        /// .NET's exception of a Windows error, of a path where one is given (Win32Marshal.GetExceptionForWin32Error; TO-DO "Native C#:
        /// Console's Terminal Members", "Native C#: Files, Directories and Paths: the Common Rest"): file and path not found, access
        /// denied, a name too long, a sharing violation, a file that exists, an operation cancelled, each with .NET's message; any
        /// other an IOException with Windows' text (ErrorText), the path after it, whose HResult is the error's HRESULT.
        /// </summary>
        public static Exception Win32Failure(int error, string? path = "", string? details = null)
        {
            bool none = string.IsNullOrEmpty(path);
            int hresult = (error & unchecked((int)0xFFFF0000)) != 0 ? error : unchecked((int)0x80070000) | error;
            if (error == 2) return new System.IO.FileNotFoundException(none ? "Unable to find the specified file." : "Could not find file '" + path + "'.", path);
            if (error == 3) return new System.IO.DirectoryNotFoundException(none ? "Could not find a part of the path." : "Could not find a part of the path '" + path + "'.");
            if (error == 5) return new UnauthorizedAccessException(none ? "Access to the path is denied." : "Access to the path '" + path + "' is denied.");
            if (error == 183 && !none) return new System.IO.IOException("Cannot create '" + path + "' because a file or directory with the same name already exists.", hresult);
            if (error == 206)
                return new System.IO.PathTooLongException(none ? "The specified file name or path is too long, or a component of the specified path is too long."
                    : "The path '" + path + "' is too long, or a component of the specified path is too long.");
            if (error == 32)
                return new System.IO.IOException(none ? "The process cannot access the file because it is being used by another process."
                    : "The process cannot access the file '" + path + "' because it is being used by another process.", hresult);
            if (error == 80 && !none) return new System.IO.IOException("The file '" + path + "' already exists.", hresult);
            if (error == 995) return new OperationCanceledException();
            var message = ErrorText(error);
            if (!none) message = message + " : '" + path + "'.";
            if (!string.IsNullOrEmpty(details)) message = message + " " + details;
            return new System.IO.IOException(message, hresult);
        }

        /// <summary>
        /// Random bytes from the system's generator, as .NET's Interop.GetRandomBytes takes them (bcrypt's BCryptGenRandom with the
        /// system's preferred generator; TO-DO "Native C#: Files, Directories and Paths: the Common Rest").
        /// </summary>
        public static void RandomBytes(byte* buffer, int count)
        {
#if UNIX
            if (count > 0) LibSystem.Arc4RandomBuf(buffer, (nuint)count);
#else
            int status = Bcrypt.BCryptGenRandom(0, buffer, (uint)count, 2);
            if (status == unchecked((int)0xC0000017)) throw new OutOfMemoryException();
            if (status != 0) throw new InvalidOperationException();
#endif
        }

        /// <summary>Windows' text of an error, as .NET's Marshal.GetPInvokeErrorMessage: without what ends it at or below a space; .NET's text where there is none.</summary>
        public static string ErrorText(int error)
        {
#if UNIX
            return "Unknown error (0x" + unchecked((uint)error).ToString("x") + ")";
#else
            char* buffer = stackalloc char[1024];
            // FORMAT_MESSAGE_FROM_SYSTEM | FORMAT_MESSAGE_IGNORE_INSERTS | FORMAT_MESSAGE_ARGUMENT_ARRAY, as .NET's.
            int length = (int)FormatMessageW(0x3200, 0, (uint)error, 0, buffer, 1024, 0);
            while (length > 0 && buffer[length - 1] <= ' ') length--;
            if (length == 0) return "Unknown error (0x" + unchecked((uint)error).ToString("x") + ")";
            var text = new char[length];
            for (int i = 0; i < length; i++) text[i] = buffer[i];
            return new string(text);
#endif
        }
    }

    /// <summary>bcrypt's functions, by their names (NativeCore.SystemLibraryOf in the frontend): Windows CNG random bytes and key derivation.</summary>
    static unsafe class Bcrypt
    {
        [NeverCallsBack] public static extern int BCryptGenRandom(nint algorithm, byte* buffer, uint count, uint flags);
        [NeverCallsBack] public static extern int BCryptOpenAlgorithmProvider(nint* phAlgorithm, char* pszAlgId, char* pszImplementation, uint dwFlags);
        [NeverCallsBack] public static extern int BCryptCloseAlgorithmProvider(nint hAlgorithm, uint dwFlags);
        [NeverCallsBack] public static extern int BCryptDeriveKeyPBKDF2(nint hPrf, byte* pbPassword, uint cbPassword, byte* pbSalt, uint cbSalt, ulong cIterations, byte* pbDerivedKey, uint cbDerivedKey, uint dwFlags);
    }
}
