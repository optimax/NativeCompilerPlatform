// .NET's Directory and EnumerationOptions natively (TO-DO "Native C#: Files, Directories and Paths: the Common Rest"): the core's
// own classes, as File is, since Directory takes and gives .NET's EnumerationOptions and DirectoryInfo, which the core declares
// again. What they do is .NET 10's on Windows: directories made and moved, the current directory, the roots, the logical drives, a
// temporary directory of a random name, the times, and the enumerations of files, directories and both, by a pattern matched as
// .NET's FileSystemName matches it (Win32's rules for the overloads of a SearchOption, simple ones for EnumerationOptions'
// default), subdirectories one level after another, as .NET's enumerator queues them.
#nullable enable

namespace System.IO
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Text;
    /// <summary>.NET's Directory natively: the core's, since .NET's takes and gives .NET's EnumerationOptions and DirectoryInfo.</summary>
    public static unsafe class Directory
    {
        public static bool Exists(string? path)
        {
            if (string.IsNullOrEmpty(path)) return false;
            string full;
            try { full = Path.GetFullPath(path); }
            catch (ArgumentException) { return false; }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
            return NativeCore.FileSystemData.DirectoryExists(full, out _);
        }

        /// <summary>The directory and each missing one above it, from the root down, as .NET's FileSystem.CreateDirectory makes them.</summary>
        public static DirectoryInfo CreateDirectory(string path)
        {
            File.Check(path);
            var full = Path.GetFullPath(path);
            NativeCore.FileSystemData.CreateDirectory(full);
            return new DirectoryInfo(path);
        }

#if UNIX
        public static DirectoryInfo CreateDirectory(string path, UnixFileMode unixCreateMode)
        {
            File.Check(path);
            var full = Path.GetFullPath(path);
            NativeCore.FileSystemData.CreateDirectory(full);
            var utf8 = NativeCore.LibSystem.ToUtf8(full);
            fixed (byte* p = utf8) NativeCore.LibSystem.ChMod(p, (uint)unixCreateMode);
            return new DirectoryInfo(path);
        }
#else
        /// <summary>.NET's on Windows: Unix file modes are not.</summary>
        public static DirectoryInfo CreateDirectory(string path, UnixFileMode unixCreateMode) => throw new PlatformNotSupportedException("Unix file modes are not supported on this platform.");
#endif

        /// <summary>
        /// .NET's: a new directory in the temporary folder, the prefix and twelve random chars of .NET's base 32 (Path.GetRandomFileName's),
        /// another name tried where one is taken.
        /// </summary>
        public static DirectoryInfo CreateTempSubdirectory(string? prefix = null)
        {
            if (prefix != null && (prefix.IndexOf('\\') >= 0 || prefix.IndexOf('/') >= 0))
                throw new ArgumentException("The value may not contain directory separator characters.", nameof(prefix));
            var temp = NativeCore.StaticPathMembers.GetTempPath();
            CreateDirectory(temp);
            var random = new byte[8];
            for (int attempts = 0; attempts < 0xFFFF; attempts++)
            {
#if UNIX
                fixed (byte* bytes = random) NativeCore.LibSystem.Arc4RandomBuf(bytes, 8);
                var path = Path.GetFullPath(temp + prefix + NativeCore.StaticPathMembers.RandomName(random));
                var utf8 = NativeCore.LibSystem.ToUtf8(path);
                int made;
                fixed (byte* name = utf8) made = NativeCore.LibSystem.MkDir(name, 0x1C0u /* 0700 */);
                if (made == 0) return new DirectoryInfo(path);
                int err = NativeCore.LibSystem.Errno;
                if (err != NativeCore.LibSystem.EEXIST) throw NativeCore.LibSystem.PosixFailure(err, path, isDirectory: true);
#else
                fixed (byte* bytes = random) NativeCore.Kernel32.RandomBytes(bytes, 8);
                var path = Path.GetFullPath(temp + prefix + NativeCore.StaticPathMembers.RandomName(random));
                var text = NativeCore.Kernel32.Text(path);
                int made;
                fixed (char* name = text) made = NativeCore.Kernel32.CreateDirectoryW(name, 0);
                if (made != 0) return new DirectoryInfo(path);
                int error = (int)NativeCore.Kernel32.GetLastError();
                if (error != 183) throw NativeCore.Kernel32.Win32Failure(error, path);
#endif
            }
            throw new IOException("Unable to complete the operation after the maximum number of attempts.");
        }

        public static void Delete(string path) => Delete(path, false);

        /// <summary>
        /// The directory deleted, with its files and directories when recursive is true; one that is not empty fails otherwise. As
        /// .NET's FileSystem.RemoveDirectory of the path made full (TO-DO "Native C#: FileInfo, DirectoryInfo and FileSystemInfo").
        /// </summary>
        public static void Delete(string path, bool recursive) => NativeCore.FileSystemData.RemoveDirectory(Path.GetFullPath(path), recursive);

        public static string GetCurrentDirectory() => NativeCore.FileSystemData.CurrentDirectory();

        /// <summary>.NET's: the process's current directory set to the path made full; a file not found is a path not found.</summary>
        public static void SetCurrentDirectory(string path)
        {
            File.Check(path);
            var full = Path.GetFullPath(path);
#if UNIX
            var utf8 = NativeCore.LibSystem.ToUtf8(full);
            fixed (byte* name = utf8)
                if (NativeCore.LibSystem.ChDir(name) != 0)
                    throw NativeCore.LibSystem.PosixFailure(NativeCore.LibSystem.Errno, full, isDirectory: true);
#else
            var text = NativeCore.Kernel32.Text(full);
            int set;
            fixed (char* name = text) set = NativeCore.Kernel32.SetCurrentDirectoryW(name);
            if (set != 0) return;
            int error = (int)NativeCore.Kernel32.GetLastError();
            throw NativeCore.Kernel32.Win32Failure(error == 2 ? 3 : error, full);
#endif
        }

        public static string GetDirectoryRoot(string path)
        {
            if (path == null) throw new ArgumentNullException(nameof(path));
            return Path.GetPathRoot(Path.GetFullPath(path))!;
        }

        /// <summary>A symbolic link to a directory, made by CreateSymbolicLinkW (TO-DO "Native C#: The Surface Report's Rest"); the link as a DirectoryInfo.</summary>
        public static FileSystemInfo CreateSymbolicLink(string path, string pathToTarget)
        {
            Path.GetFullPath(path);
            NativeCore.FileLinks.VerifyValidPath(pathToTarget, nameof(pathToTarget));
            NativeCore.FileLinks.Create(path, pathToTarget, true);
            return new DirectoryInfo(path);
        }

        /// <summary>The link's target, or the final one, as a DirectoryInfo; null where the path is not a link.</summary>
        public static FileSystemInfo? ResolveLinkTarget(string linkPath, bool returnFinalTarget)
        {
            NativeCore.FileLinks.VerifyValidPath(linkPath, nameof(linkPath));
            return NativeCore.FileLinks.ResolveLinkTarget(linkPath, returnFinalTarget, true);
        }

        /// <summary>.NET's: the directory above the path made full, or null for a root.</summary>
        public static DirectoryInfo? GetParent(string path)
        {
            File.Check(path);
            var parent = Path.GetDirectoryName(Path.GetFullPath(path));
            return parent == null ? null : new DirectoryInfo(parent);
        }

        /// <summary>.NET's: each drive's root, A:\ on, of the drives Windows' GetLogicalDrives has.</summary>
        public static string[] GetLogicalDrives()
        {
#if UNIX
            var drives = DriveInfo.GetDrives();
            var names = new string[drives.Length];
            for (int i = 0; i < drives.Length; i++) names[i] = drives[i].Name;
            return names;
#else
            uint drives = NativeCore.Kernel32.GetLogicalDrives();
            if (drives == 0) throw NativeCore.Kernel32.Win32Failure((int)NativeCore.Kernel32.GetLastError());
            int count = 0;
            for (uint d = drives; d != 0; d >>= 1)
                if ((d & 1) != 0) count++;
            var result = new string[count];
            count = 0;
            char letter = 'A';
            for (uint d = drives; d != 0; d >>= 1, letter++)
                if ((d & 1) != 0) result[count++] = new string(new[] { letter, ':', '\\' });
            return result;
#endif
        }

        /// <summary>
        /// .NET's: the directory moved or renamed by MoveFileExW, on the same root; to itself only in another case, and .NET's
        /// exceptions for a source not there, a target that is, and access denied.
        /// </summary>
        public static void Move(string sourceDirName, string destDirName)
        {
            if (sourceDirName == null) throw new ArgumentNullException(nameof(sourceDirName));
            if (sourceDirName.Length == 0) throw new ArgumentException("The value cannot be an empty string.", nameof(sourceDirName));
            if (destDirName == null) throw new ArgumentNullException(nameof(destDirName));
            if (destDirName.Length == 0) throw new ArgumentException("The value cannot be an empty string.", nameof(destDirName));
            NativeCore.FileSystemData.MoveDirectory(Path.GetFullPath(sourceDirName), Path.GetFullPath(destDirName));
        }

        public static DateTime GetCreationTime(string path) => File.GetCreationTime(path);
        public static DateTime GetCreationTimeUtc(string path) => File.GetCreationTimeUtc(path);
        public static DateTime GetLastAccessTime(string path) => File.GetLastAccessTime(path);
        public static DateTime GetLastAccessTimeUtc(string path) => File.GetLastAccessTimeUtc(path);
        public static DateTime GetLastWriteTime(string path) => File.GetLastWriteTime(path);
        public static DateTime GetLastWriteTimeUtc(string path) => File.GetLastWriteTimeUtc(path);

        public static void SetCreationTime(string path, DateTime creationTime) => NativeCore.FileSystemData.SetFileTime(Path.GetFullPath(path), true, NativeCore.FileSystemData.LocalFileTime(creationTime), 0, 0);
        public static void SetCreationTimeUtc(string path, DateTime creationTimeUtc) => NativeCore.FileSystemData.SetFileTime(Path.GetFullPath(path), true, NativeCore.FileSystemData.UtcFileTime(creationTimeUtc), 0, 0);
        public static void SetLastAccessTime(string path, DateTime lastAccessTime) => NativeCore.FileSystemData.SetFileTime(Path.GetFullPath(path), true, 0, NativeCore.FileSystemData.LocalFileTime(lastAccessTime), 0);
        public static void SetLastAccessTimeUtc(string path, DateTime lastAccessTimeUtc) => NativeCore.FileSystemData.SetFileTime(Path.GetFullPath(path), true, 0, NativeCore.FileSystemData.UtcFileTime(lastAccessTimeUtc), 0);
        public static void SetLastWriteTime(string path, DateTime lastWriteTime) => NativeCore.FileSystemData.SetFileTime(Path.GetFullPath(path), true, 0, 0, NativeCore.FileSystemData.LocalFileTime(lastWriteTime));
        public static void SetLastWriteTimeUtc(string path, DateTime lastWriteTimeUtc) => NativeCore.FileSystemData.SetFileTime(Path.GetFullPath(path), true, 0, 0, NativeCore.FileSystemData.UtcFileTime(lastWriteTimeUtc));

        // The enumerations: Get* collect what Enumerate* give; a SearchOption is .NET's compatible options (Win32's patterns, nothing
        // skipped, nothing inaccessible ignored), recursive or not.
        public static string[] GetFiles(string path) => Collect(EnumerateFiles(path));
        public static string[] GetFiles(string path, string searchPattern) => Collect(EnumerateFiles(path, searchPattern));
        public static string[] GetFiles(string path, string searchPattern, SearchOption searchOption) => Collect(EnumerateFiles(path, searchPattern, searchOption));
        public static string[] GetFiles(string path, string searchPattern, EnumerationOptions enumerationOptions) => Collect(EnumerateFiles(path, searchPattern, enumerationOptions));
        public static string[] GetDirectories(string path) => Collect(EnumerateDirectories(path));
        public static string[] GetDirectories(string path, string searchPattern) => Collect(EnumerateDirectories(path, searchPattern));
        public static string[] GetDirectories(string path, string searchPattern, SearchOption searchOption) => Collect(EnumerateDirectories(path, searchPattern, searchOption));
        public static string[] GetDirectories(string path, string searchPattern, EnumerationOptions enumerationOptions) => Collect(EnumerateDirectories(path, searchPattern, enumerationOptions));
        public static string[] GetFileSystemEntries(string path) => Collect(EnumerateFileSystemEntries(path));
        public static string[] GetFileSystemEntries(string path, string searchPattern) => Collect(EnumerateFileSystemEntries(path, searchPattern));
        public static string[] GetFileSystemEntries(string path, string searchPattern, SearchOption searchOption) => Collect(EnumerateFileSystemEntries(path, searchPattern, searchOption));
        public static string[] GetFileSystemEntries(string path, string searchPattern, EnumerationOptions enumerationOptions) => Collect(EnumerateFileSystemEntries(path, searchPattern, enumerationOptions));

        public static IEnumerable<string> EnumerateFiles(string path) => EnumerateFiles(path, "*", EnumerationOptions.Compatible(false));
        public static IEnumerable<string> EnumerateFiles(string path, string searchPattern) => EnumerateFiles(path, searchPattern, EnumerationOptions.Compatible(false));
        public static IEnumerable<string> EnumerateFiles(string path, string searchPattern, SearchOption searchOption) => EnumerateFiles(path, searchPattern, EnumerationOptions.FromSearchOption(searchOption));
        public static IEnumerable<string> EnumerateFiles(string path, string searchPattern, EnumerationOptions enumerationOptions) => NativeCore.FileSystemEnumeration.Paths(path, searchPattern, 1, enumerationOptions);
        public static IEnumerable<string> EnumerateDirectories(string path) => EnumerateDirectories(path, "*", EnumerationOptions.Compatible(false));
        public static IEnumerable<string> EnumerateDirectories(string path, string searchPattern) => EnumerateDirectories(path, searchPattern, EnumerationOptions.Compatible(false));
        public static IEnumerable<string> EnumerateDirectories(string path, string searchPattern, SearchOption searchOption) => EnumerateDirectories(path, searchPattern, EnumerationOptions.FromSearchOption(searchOption));
        public static IEnumerable<string> EnumerateDirectories(string path, string searchPattern, EnumerationOptions enumerationOptions) => NativeCore.FileSystemEnumeration.Paths(path, searchPattern, 2, enumerationOptions);
        public static IEnumerable<string> EnumerateFileSystemEntries(string path) => EnumerateFileSystemEntries(path, "*", EnumerationOptions.Compatible(false));
        public static IEnumerable<string> EnumerateFileSystemEntries(string path, string searchPattern) => EnumerateFileSystemEntries(path, searchPattern, EnumerationOptions.Compatible(false));
        public static IEnumerable<string> EnumerateFileSystemEntries(string path, string searchPattern, SearchOption searchOption) => EnumerateFileSystemEntries(path, searchPattern, EnumerationOptions.FromSearchOption(searchOption));
        public static IEnumerable<string> EnumerateFileSystemEntries(string path, string searchPattern, EnumerationOptions enumerationOptions) => NativeCore.FileSystemEnumeration.Paths(path, searchPattern, 3, enumerationOptions);

        static string[] Collect(IEnumerable<string> paths)
        {
            var list = new List<string>();
            foreach (var path in paths) list.Add(path);
            Object.Free(paths);
            var array = list.ToArray();
            Object.Free(list);
            return array;
        }
    }

    /// <summary>.NET's EnumerationOptions: by default simple patterns, hidden and system entries skipped, inaccessible ones ignored, no recursion.</summary>
    public class EnumerationOptions
    {
        int _maxRecursion = int.MaxValue;

        public EnumerationOptions()
        {
            IgnoreInaccessible = true;
            AttributesToSkip = FileAttributes.Hidden | FileAttributes.System;
        }

        /// <summary>.NET's options of the overloads without EnumerationOptions: Win32's patterns, nothing skipped, nothing ignored.</summary>
        internal static EnumerationOptions Compatible(bool recurse) =>
            new EnumerationOptions { MatchType = MatchType.Win32, AttributesToSkip = 0, IgnoreInaccessible = false, RecurseSubdirectories = recurse };

        internal static EnumerationOptions FromSearchOption(SearchOption searchOption)
        {
            if (searchOption != SearchOption.TopDirectoryOnly && searchOption != SearchOption.AllDirectories)
                throw new ArgumentOutOfRangeException(nameof(searchOption), "Enum value was out of legal range.");
            return Compatible(searchOption == SearchOption.AllDirectories);
        }

        public bool RecurseSubdirectories { get; set; }

        public bool IgnoreInaccessible { get; set; }

        public int BufferSize { get; set; }

        public FileAttributes AttributesToSkip { get; set; }

        public MatchType MatchType { get; set; }

        public MatchCasing MatchCasing { get; set; }

        public int MaxRecursionDepth
        {
            get => _maxRecursion;
            set
            {
                ArgumentOutOfRangeException.ThrowIfNegative(value, nameof(value));
                _maxRecursion = value;
            }
        }

        public bool ReturnSpecialDirectories { get; set; }
    }
}

namespace NativeCore
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    /// <summary>An entry of a directory as FindFirstFileW gives it: its name and WIN32_FIND_DATAW's attributes, times and size.</summary>
    struct FindEntry
    {
        public string Name;
        public uint Attributes;
        public long CreationTime, LastAccessTime, LastWriteTime, Length;
    }

    /// <summary>.NET's enumeration of a directory on Windows (FileSystemEnumerator, FileSystemEnumerableFactory, FileSystemName).</summary>
    static unsafe class FileSystemEnumeration
    {
        /// <summary>
        /// A directory's entries, each name with its attributes, times and size (FindFirstFileW's WIN32_FIND_DATAW), . and .. among
        /// them where asked; the error where the directory cannot be read.
        /// </summary>
        public static List<FindEntry> Entries(string directory, bool special, out int error)
        {
            var entries = new List<FindEntry>();
            error = 0;
#if UNIX
            var utf8Dir = LibSystem.ToUtf8(directory);
            nint dirp;
            fixed (byte* p = utf8Dir) dirp = LibSystem.OpenDir(p);
            if (dirp == 0)
            {
                error = LibSystem.Errno;
                return entries;
            }
            try
            {
                bool hasSep = directory.Length > 0 && directory[directory.Length - 1] == '/';
                while (true)
                {
                    byte* dent = LibSystem.ReadDir(dirp);
                    if (dent == null) break;
                    var entryName = LibSystem.ReadDirEntryName(dent);
                    if (!special && (entryName == "." || entryName == "..")) continue;
                    var childPath = hasSep ? directory + entryName : directory + "/" + entryName;
                    DarwinStat st = default;
                    var utf8Child = LibSystem.ToUtf8(childPath);
                    fixed (byte* cp = utf8Child) LibSystem.LStat(cp, &st);
                    var entry = new FindEntry();
                    entry.Name = entryName;
                    entry.Attributes = (uint)LibSystem.AttributesFromStat(in st, entryName);
                    entry.CreationTime = DateTime.FromBinary(0).Ticks == 0 ? new DateTime(LibSystem.UnixTimeToUtcTicks(st.BirthTimeSec, st.BirthTimeNSec), DateTimeKind.Utc).ToFileTimeUtc() : 0;
                    entry.LastAccessTime = new DateTime(LibSystem.UnixTimeToUtcTicks(st.ATimeSec, st.ATimeNSec), DateTimeKind.Utc).ToFileTimeUtc();
                    entry.LastWriteTime = new DateTime(LibSystem.UnixTimeToUtcTicks(st.MTimeSec, st.MTimeNSec), DateTimeKind.Utc).ToFileTimeUtc();
                    entry.Length = st.Size;
                    entries.Add(entry);
                }
            }
            finally { LibSystem.CloseDir(dirp); }
            return entries;
#else
            var last = directory[directory.Length - 1];
            var search = Kernel32.Text(directory + (last == '\\' || last == '/' ? "*" : "\\*"));
            var data = new byte[592];
            fixed (char* name = search)
            fixed (byte* found = data)
            {
                var handle = Kernel32.FindFirstFileW(name, found);
                if (handle == -1)
                {
                    error = (int)Kernel32.GetLastError();
                    return entries;
                }
                do
                {
                    var entryName = Kernel32.FromZeroTerminated((char*)(found + 44));
                    if (special || entryName != "." && entryName != "..")
                    {
                        var entry = new FindEntry();
                        entry.Name = entryName;
                        entry.Attributes = *(uint*)found;
                        entry.CreationTime = FileSystemData.FileTime(found, 4);
                        entry.LastAccessTime = FileSystemData.FileTime(found, 12);
                        entry.LastWriteTime = FileSystemData.FileTime(found, 20);
                        entry.Length = (long)((ulong)*(uint*)(found + 28) << 32 | *(uint*)(found + 32));
                        entries.Add(entry);
                    }
                }
                while (Kernel32.FindNextFileW(handle, found) != 0);
                Kernel32.FindClose(handle);
            }
            return entries;
#endif
        }

        /// <summary>
        /// .NET's FileSystemEnumerableFactory.NormalizeInputs: the pattern checked, its directory part joined to the directory, Win32's
        /// pattern translated; false where the directory changed (it must be made full again).
        /// </summary>
        public static bool NormalizeInputs(ref string directory, ref string expression, MatchType matchType)
        {
            if (Path.IsPathRooted(expression)) throw new ArgumentException("Second path fragment must not be a drive or UNC name.", "expression");
            if (expression.IndexOf('\0') >= 0) throw new ArgumentException("Null character in path.", expression);
            if (directory.IndexOf('\0') >= 0) throw new ArgumentException("Null character in path.", directory);
            var directoryName = StaticPathMembers.GetDirectoryName(StaticPathMembers.Span(expression));
            bool unchanged = true;
            if (directoryName.Length != 0)
            {
                directory = StaticPathMembers.Join(StaticPathMembers.Span(directory), directoryName);
                expression = expression.Substring(directoryName.Length + 1);
                unchanged = false;
            }
            if (matchType == MatchType.Win32)
            {
                if (expression != "*")
                    expression = string.IsNullOrEmpty(expression) || expression == "." || expression == "*.*" ? "*" : TranslateWin32Expression(expression);
            }
            else if (matchType != MatchType.Simple) throw new ArgumentOutOfRangeException("matchType");
            return unchanged;
        }

        /// <summary>
        /// .NET's InternalEnumeratePaths: the arguments checked and normalized, the directory opened at once, which throws where it
        /// cannot be, and its entries' paths given as they are read (1: files, 2: directories, 3: both).
        /// </summary>
        public static IEnumerable<string> Paths(string path, string searchPattern, int target, EnumerationOptions options)
        {
            if (path == null) throw new ArgumentNullException(nameof(path));
            if (searchPattern == null) throw new ArgumentNullException(nameof(searchPattern));
            NormalizeInputs(ref path, ref searchPattern, options.MatchType);
            return Enumerate<string>(path, searchPattern, target, options, false, false, AsPath);
        }

        // The infos of DirectoryInfo's enumerations (FileSystemEnumerableFactory's FileInfos, DirectoryInfos and FileSystemInfos), each
        // of its full path, the entry's name and the data the enumeration read (FileSystemInfo.Create).
        public static IEnumerable<FileInfo> FileInfos(string path, string searchPattern, EnumerationOptions options, bool isNormalized) =>
            Enumerate<FileInfo>(path, searchPattern, 1, options, isNormalized, true, AsFileInfo);

        public static IEnumerable<DirectoryInfo> DirectoryInfos(string path, string searchPattern, EnumerationOptions options, bool isNormalized) =>
            Enumerate<DirectoryInfo>(path, searchPattern, 2, options, isNormalized, true, AsDirectoryInfo);

        public static IEnumerable<FileSystemInfo> FileSystemInfos(string path, string searchPattern, EnumerationOptions options, bool isNormalized) =>
            Enumerate<FileSystemInfo>(path, searchPattern, 3, options, isNormalized, true, AsInfo);

        static string AsPath(string path, FindEntry entry) => path;

        static FileInfo AsFileInfo(string path, FindEntry entry)
        {
            var info = new FileInfo(path, null, entry.Name, true);
            info.Init(entry.Attributes, entry.CreationTime, entry.LastAccessTime, entry.LastWriteTime, entry.Length);
            return info;
        }

        static DirectoryInfo AsDirectoryInfo(string path, FindEntry entry)
        {
            var info = new DirectoryInfo(path, null, entry.Name, true);
            info.Init(entry.Attributes, entry.CreationTime, entry.LastAccessTime, entry.LastWriteTime, entry.Length);
            return info;
        }

        static FileSystemInfo AsInfo(string path, FindEntry entry) =>
            (entry.Attributes & (uint)FileAttributes.Directory) != 0 ? AsDirectoryInfo(path, entry) : AsFileInfo(path, entry);

        /// <summary>
        /// .NET's FileSystemEnumerator: its root the directory made full (unless it is so already), without the separator it ends in,
        /// opened at once as .NET's CreateDirectoryHandle opens it: one not found thrown now; a file, which .NET opens, gives .NET's
        /// ERROR_INVALID_PARAMETER at the first read. Each entry made by make, of its path (the infos' full path, or the path's as it
        /// was given) and its data.
        /// </summary>
        static IEnumerable<T> Enumerate<T>(string original, string expression, int target, EnumerationOptions options, bool isNormalized, bool infos, Func<string, FindEntry, T> make)
        {
            var root = Path.TrimEndingDirectorySeparator(isNormalized ? original : Path.GetFullPath(original));
            int deferred = 0;
#if UNIX
            var utf8Root = LibSystem.ToUtf8(root.Length == 0 ? "/" : root);
            nint dirp;
            fixed (byte* p = utf8Root) dirp = LibSystem.OpenDir(p);
            if (dirp != 0) LibSystem.CloseDir(dirp);
            else
            {
                int err = LibSystem.Errno;
                if (err == LibSystem.ENOTDIR) deferred = err;
                else throw LibSystem.PosixFailure(err, root, isDirectory: true);
            }
#else
            var search = Kernel32.Text(root + (StaticPathMembers.EndsInDirectorySeparator(root) ? "*" : "\\*"));
            var data = new byte[592];
            nint handle;
            fixed (char* name = search)
            fixed (byte* found = data)
                handle = Kernel32.FindFirstFileW(name, found);
            if (handle != -1) Kernel32.FindClose(handle);
            else
            {
                int error = (int)Kernel32.GetLastError();
                if (error == 267) deferred = 87;
                else throw Kernel32.Win32Failure(error == 2 ? 3 : error, root);
            }
#endif
            bool ignoreCase = options.MatchCasing == MatchCasing.PlatformDefault || options.MatchCasing == MatchCasing.CaseInsensitive;
            return Iterate<T>(original, root, deferred, expression, target, options, ignoreCase, infos, make);
        }

        /// <summary>
        /// The entries, read as they are enumerated: the root's at the first MoveNext, as .NET's first read of its handle, then each
        /// subdirectory queued, one level after another; entries skipped by the options' attributes, matched by the pattern.
        /// </summary>
        static IEnumerable<T> Iterate<T>(string original, string root, int deferred, string expression, int target, EnumerationOptions options, bool ignoreCase, bool infos, Func<string, FindEntry, T> make)
        {
            // Each directory with what is relative to the root, its entries, and the depth left below it.
            var pending = new Queue<(string Directory, string Relative, int Depth)>();
            List<FindEntry>? entries = null;
            string directory = root, relative = "";
            int depth = options.MaxRecursionDepth;
            bool win32 = options.MatchType == MatchType.Win32;
            bool originalEnds = StaticPathMembers.EndsInDirectorySeparator(original);
            try
            {
#if UNIX
                if (deferred != 0) throw LibSystem.PosixFailure(deferred, root, isDirectory: true);
#else
                if (deferred != 0) throw Kernel32.Win32Failure(deferred, root);
#endif
                entries = Read(root, options);
                while (true)
                {
                    if (entries != null)
                    {
                        foreach (var entry in entries)
                        {
                            var name = entry.Name;
                            bool isDirectory = (entry.Attributes & (uint)FileAttributes.Directory) != 0;
                            bool isSpecial = isDirectory && (name == "." || name == "..");
                            if (!isSpecial && ((uint)options.AttributesToSkip & entry.Attributes) != 0) continue;
                            if (isDirectory && !isSpecial && options.RecurseSubdirectories && depth > 0)
                            {
                                var subdirectory = StaticPathMembers.Join(StaticPathMembers.Span(directory), StaticPathMembers.Span(name));
                                var subrelative = StaticPathMembers.Join(StaticPathMembers.Span(relative), StaticPathMembers.Span(name));
                                pending.Enqueue((subdirectory, subrelative, depth - 1));
                            }
                            bool wanted = target == 3 || (target == 2) == isDirectory;
                            if (wanted && MatchPattern(expression, name, ignoreCase, win32))
                            {
                                string path;
                                if (infos) path = StaticPathMembers.Join(StaticPathMembers.Span(directory), StaticPathMembers.Span(name));
                                else
                                {
                                    var rest = relative;
                                    if (originalEnds && rest.Length > 0 && (rest[0] == '\\' || rest[0] == '/')) rest = rest.Substring(1);
                                    path = StaticPathMembers.Join(original, rest, name);
                                }
                                yield return make(path, entry);
                            }
                        }
                        Object.Free(entries);
                        entries = null;
                    }
                    // The next directory queued that can be read: one gone is passed over, one inaccessible where the options ignore it.
                    while (entries == null)
                    {
                        if (pending.Count == 0) yield break;
                        (directory, relative, depth) = pending.Dequeue();
                        entries = Read(directory, options);
                    }
                }
            }
            finally
            {
                if (entries != null) Object.Free(entries);
                Object.Free(pending);
            }
        }

        /// <summary>A directory's entries; null where it is gone, or inaccessible and the options ignore it; another failure thrown.</summary>
        static List<FindEntry>? Read(string directory, EnumerationOptions options)
        {
            var next = Entries(directory, options.ReturnSpecialDirectories, out int error);
            if (error == 0) return next;
            Object.Free(next);
#if UNIX
            if (!(error == LibSystem.ENOENT || error == LibSystem.ENOTDIR || (error == LibSystem.EACCES || error == LibSystem.EPERM) && options.IgnoreInaccessible))
                throw LibSystem.PosixFailure(error, directory, isDirectory: true);
#else
            if (!(error == 2 || error == 3 || error == 267 || error == 5 && options.IgnoreInaccessible || error == 1920 || error == 1921))
                throw Kernel32.Win32Failure(error, directory);
#endif
            return null;
        }

        /// <summary>.NET's FileSystemName.TranslateWin32Expression: Win32's dots and question marks as DOS_DOT ("), DOS_QM (&gt;) and DOS_STAR (&lt;).</summary>
        static string TranslateWin32Expression(string expression)
        {
            if (expression.Length == 0 || expression == "*" || expression == "*.*") return "*";
            var builder = new System.Text.StringBuilder();
            int length = expression.Length;
            for (int i = 0; i < length; i++)
            {
                char c = expression[i];
                if (c == '.')
                {
                    if (i >= 1 && i == length - 1 && expression[i - 1] == '*') builder[builder.Length - 1] = '<';
                    else if (i < length - 1 && (expression[i + 1] == '?' || expression[i + 1] == '*')) builder.Append('"');
                    else builder.Append('.');
                }
                else if (c == '?') builder.Append('>');
                else builder.Append(c);
            }
            var translated = builder.ToString();
            Object.Free(builder);
            return translated;
        }

        /// <summary>
        /// .NET's FileSystemName.MatchPattern, the file system's own algorithm (FsRtlIsNameInExpression): the states of the expression
        /// that match the name so far, carried one char of the name at a time, a char past its end for what can match nothing there.
        /// With extended wildcards DOS_STAR, DOS_QM and DOS_DOT are Win32's; \ escapes a char.
        /// </summary>
        public static bool MatchPattern(string expression, string name, bool ignoreCase, bool useExtendedWildcards)
        {
            if (expression.Length == 0 || name.Length == 0) return false;
            if (expression[0] == '*')
            {
                if (expression.Length == 1) return true;
                var end = expression.Substring(1);
                bool wild = false;
                for (int i = 0; i < end.Length; i++)
                    if (end[i] == '*' || end[i] == '?' || useExtendedWildcards && (end[i] == '"' || end[i] == '<' || end[i] == '>')) wild = true;
                if (!wild)
                {
                    if (name.Length < end.Length) return false;
                    return name.EndsWith(end, ignoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
                }
            }
            int nameOffset = 0, expressionOffset, priorMatch, currentMatch, priorMatchCount, matchCount = 1;
            char nameChar = '\0', expressionChar;
            var currentMatches = new int[16];
            var priorMatches = new int[16];
            priorMatches[0] = 0;
            int maxState = expression.Length * 2, currentState;
            bool nameFinished = false;
            while (!nameFinished)
            {
                if (nameOffset < name.Length) nameChar = name[nameOffset++];
                else
                {
                    if (priorMatches[matchCount - 1] == maxState) break;
                    nameFinished = true;
                }
                priorMatch = 0;
                currentMatch = 0;
                priorMatchCount = 0;
                while (priorMatch < matchCount)
                {
                    expressionOffset = (priorMatches[priorMatch++] + 1) / 2;
                    while (expressionOffset < expression.Length)
                    {
                        currentState = expressionOffset * 2;
                        expressionChar = expression[expressionOffset];
                        if (currentMatch >= currentMatches.Length - 2)
                        {
                            int newSize = currentMatches.Length * 2;
                            var grown = new int[newSize];
                            for (int i = 0; i < currentMatches.Length; i++) grown[i] = currentMatches[i];
                            currentMatches = grown;
                            grown = new int[newSize];
                            for (int i = 0; i < priorMatches.Length; i++) grown[i] = priorMatches[i];
                            priorMatches = grown;
                        }
                        // 0: match zero or more, 1: match zero, 2: next expression char, 3: the expression finished for this state.
                        int step;
                        if (expressionChar == '*') step = 0;
                        else if (useExtendedWildcards && expressionChar == '<')
                        {
                            bool notLastPeriod = false;
                            if (!nameFinished && nameChar == '.')
                                for (int offset = nameOffset; offset < name.Length; offset++)
                                    if (name[offset] == '.')
                                    {
                                        notLastPeriod = true;
                                        break;
                                    }
                            step = nameFinished || nameChar != '.' || notLastPeriod ? 0 : 1;
                        }
                        else
                        {
                            currentState += 2;
                            if (useExtendedWildcards && expressionChar == '>')
                            {
                                if (nameFinished || nameChar == '.') step = 2;
                                else
                                {
                                    currentMatches[currentMatch++] = currentState;
                                    step = 3;
                                }
                            }
                            else if (useExtendedWildcards && expressionChar == '"')
                            {
                                if (nameFinished) step = 2;
                                else
                                {
                                    if (nameChar == '.') currentMatches[currentMatch++] = currentState;
                                    step = 3;
                                }
                            }
                            else
                            {
                                step = 3;
                                bool escapedToEnd = false;
                                if (expressionChar == '\\')
                                {
                                    if (++expressionOffset == expression.Length)
                                    {
                                        currentMatches[currentMatch++] = maxState;
                                        escapedToEnd = true;
                                    }
                                    else
                                    {
                                        currentState = expressionOffset * 2 + 2;
                                        expressionChar = expression[expressionOffset];
                                    }
                                }
                                if (!escapedToEnd && !nameFinished)
                                {
                                    if (expressionChar == '?') currentMatches[currentMatch++] = currentState;
                                    else if (ignoreCase ? char.ToUpperInvariant(expressionChar) == char.ToUpperInvariant(nameChar) : expressionChar == nameChar)
                                        currentMatches[currentMatch++] = currentState;
                                }
                            }
                        }
                        if (step == 3) break;
                        if (step == 0) currentMatches[currentMatch++] = currentState;
                        if (step <= 1) currentMatches[currentMatch++] = currentState + 1;
                        if (++expressionOffset == expression.Length) currentMatches[currentMatch++] = maxState;
                    }
                    // Each array rises without repeats: skip over the prior states not past those just added.
                    if (priorMatch < matchCount && priorMatchCount < currentMatch)
                    {
                        while (priorMatchCount < currentMatch)
                        {
                            int previousLength = priorMatches.Length;
                            while (priorMatch < previousLength && priorMatches[priorMatch] < currentMatches[priorMatchCount]) priorMatch++;
                            priorMatchCount++;
                        }
                    }
                }
                if (currentMatch == 0) return false;
                var swap = priorMatches;
                priorMatches = currentMatches;
                currentMatches = swap;
                matchCount = currentMatch;
            }
            currentState = priorMatches[matchCount - 1];
            return currentState == maxState;
        }
    }
}
