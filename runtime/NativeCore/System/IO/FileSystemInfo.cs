// .NET 10's FileSystemInfo, FileInfo and DirectoryInfo on Windows (TO-DO "Native C#: FileInfo, DirectoryInfo and FileSystemInfo"),
// ported on the core's File, Directory and FileSystemData with .NET's checks in its order, its messages and its exceptions, as
// measured on the CLR. A path's data (WIN32_FILE_ATTRIBUTE_DATA: its attributes, times and length) is read as .NET's
// FillAttributeInfo reads it, at its first use, and kept until Refresh or an operation that forgets it, as .NET's: Create,
// CreateText, AppendText, Delete, MoveTo, CreateAsSymbolicLink and the setters of the attributes and times do; Open and its kin,
// CopyTo, Replace, Encrypt and Decrypt do not. Refresh does not clear what a path that is gone leaves (its times stay), a first
// use does (a missing file's times are 1601-01-01, file time zero). An info a DirectoryInfo's enumeration makes takes the data the
// enumeration read (FindFirstFileW's), so it is not read again (FileSystemEnumeration in Directories.cs).
#nullable enable

namespace System.IO
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Text;

    /// <summary>.NET's FileSystemInfo: a full path, the path it was given (ToString), its name, and its data read once and kept.</summary>
    public abstract unsafe class FileSystemInfo
    {
        protected string FullPath = "";
        protected string OriginalPath = "";
        internal string? _name;
        string? _linkTarget;
        bool _linkTargetIsValid;
        // .NET's _dataInitialized: 0 while the data kept is good, -1 where it is to be read, else the error that reading it gave.
        int _dataInitialized = -1;
        int _attributes;
        long _creationTime, _lastAccessTime, _lastWriteTime, _length;

        protected FileSystemInfo() { }

        public virtual string FullName => FullPath;

        /// <summary>.NET's: from the last period of the full path's last segment to its end, or empty.</summary>
        public string Extension
        {
            get
            {
                int length = FullPath.Length;
                for (int i = length; --i >= 0;)
                {
                    char ch = FullPath[i];
                    if (ch == '.') return FullPath.Substring(i, length - i);
                    if (ch == '\\' || ch == '/' || ch == ':') break;
                }
                return string.Empty;
            }
        }

        public virtual string Name => _name!;

        public abstract bool Exists { get; }

        public abstract void Delete();

        public FileAttributes Attributes
        {
            get
            {
                EnsureDataInitialized();
                return (FileAttributes)_attributes;
            }
            set
            {
                NativeCore.FileSystemData.SetAttributes(FullPath, value);
                _dataInitialized = -1;
            }
        }

        public DateTime CreationTime
        {
            get => CreationTimeUtc.ToLocalTime();
            set => CreationTimeUtc = value.ToUniversalTime();
        }

        public DateTime CreationTimeUtc
        {
            get
            {
                EnsureDataInitialized();
                return DateTime.FromFileTimeUtc(_creationTime);
            }
            set
            {
                NativeCore.FileSystemData.SetFileTime(FullPath, this is DirectoryInfo, NativeCore.FileSystemData.UtcFileTime(value), 0, 0);
                _dataInitialized = -1;
            }
        }

        public DateTime LastAccessTime
        {
            get => LastAccessTimeUtc.ToLocalTime();
            set => LastAccessTimeUtc = value.ToUniversalTime();
        }

        public DateTime LastAccessTimeUtc
        {
            get
            {
                EnsureDataInitialized();
                return DateTime.FromFileTimeUtc(_lastAccessTime);
            }
            set
            {
                NativeCore.FileSystemData.SetFileTime(FullPath, this is DirectoryInfo, 0, NativeCore.FileSystemData.UtcFileTime(value), 0);
                _dataInitialized = -1;
            }
        }

        public DateTime LastWriteTime
        {
            get => LastWriteTimeUtc.ToLocalTime();
            set => LastWriteTimeUtc = value.ToUniversalTime();
        }

        public DateTime LastWriteTimeUtc
        {
            get
            {
                EnsureDataInitialized();
                return DateTime.FromFileTimeUtc(_lastWriteTime);
            }
            set
            {
                NativeCore.FileSystemData.SetFileTime(FullPath, this is DirectoryInfo, 0, 0, NativeCore.FileSystemData.UtcFileTime(value));
                _dataInitialized = -1;
            }
        }

        /// <summary>The link's target, read when first asked for and kept until Refresh or a link made here (TO-DO "Native C#: The Surface Report's Rest").</summary>
        public string? LinkTarget
        {
            get
            {
                if (_linkTargetIsValid) return _linkTarget;
                _linkTarget = NativeCore.FileLinks.GetLinkTarget(FullPath, this is DirectoryInfo);
                _linkTargetIsValid = true;
                return _linkTarget;
            }
        }

#if UNIX
        public UnixFileMode UnixFileMode
        {
            get => File.GetUnixFileMode(FullPath);
            set => File.SetUnixFileMode(FullPath, value);
        }
#else
        /// <summary>.NET's on Windows: -1 read, PlatformNotSupportedException set.</summary>
        public UnixFileMode UnixFileMode
        {
            get => (UnixFileMode)(-1);
            set => throw new PlatformNotSupportedException("Unix file modes are not supported on this platform.");
        }
#endif

        public FileSystemInfo? ResolveLinkTarget(bool returnFinalTarget) => NativeCore.FileLinks.ResolveLinkTarget(FullPath, returnFinalTarget, this is DirectoryInfo);

        /// <summary>A symbolic link made at the path it was given, what it kept forgotten after.</summary>
        public void CreateAsSymbolicLink(string pathToTarget)
        {
            NativeCore.FileLinks.VerifyValidPath(pathToTarget, nameof(pathToTarget));
            NativeCore.FileLinks.Create(OriginalPath, pathToTarget, this is DirectoryInfo);
            Invalidate();
        }

        /// <summary>The data read now, and the link's target when next asked for; a failure kept to be thrown where the data is used.</summary>
        public void Refresh()
        {
            _linkTargetIsValid = false;
            RefreshCore();
        }

        public override string ToString() => OriginalPath ?? string.Empty;

        /// <summary>.NET's Init of an enumeration's entry: its data kept as read.</summary>
        internal void Init(uint attributes, long creationTime, long lastAccessTime, long lastWriteTime, long length)
        {
            _attributes = (int)attributes;
            _creationTime = creationTime;
            _lastAccessTime = lastAccessTime;
            _lastWriteTime = lastWriteTime;
            _length = length;
            _dataInitialized = 0;
        }

        /// <summary>What it has read and kept forgotten: its data and its link's target.</summary>
        internal void Invalidate()
        {
            _linkTargetIsValid = false;
            _dataInitialized = -1;
        }

        /// <summary>.NET's ExistsCore: read where it is to be; nothing there, or a failure reading it, is false; a directory's info of a directory, a file's of a file.</summary>
        internal bool ExistsCore
        {
            get
            {
                if (_dataInitialized == -1) RefreshCore();
                if (_dataInitialized != 0) return false;
                return _attributes != -1 && (this is DirectoryInfo) == ((_attributes & 0x10) != 0);
            }
        }

        internal long LengthCore
        {
            get
            {
                EnsureDataInitialized();
                return _length;
            }
        }

        /// <summary>.NET's NormalizedPath: a full path ending in a period or a space with its extended prefix, which keeps them.</summary>
        internal string NormalizedPath
        {
            get
            {
                int length = FullPath.Length;
                return length > 0 && (FullPath[length - 1] == '.' || FullPath[length - 1] == ' ') ? NativeCore.StaticPathMembers.EnsureExtendedPrefix(FullPath) : FullPath;
            }
        }

        /// <summary>.NET's EnsureDataInitialized: the data read afresh where it is to be read; the error reading it thrown, of the full path.</summary>
        void EnsureDataInitialized()
        {
            if (_dataInitialized == -1)
            {
                _attributes = 0;
                _creationTime = _lastAccessTime = _lastWriteTime = _length = 0;
                RefreshCore();
            }
#if UNIX
            if (_dataInitialized != 0) throw NativeCore.LibSystem.PosixFailure(_dataInitialized, FullPath);
#else
            if (_dataInitialized != 0) throw NativeCore.Kernel32.Win32Failure(_dataInitialized, FullPath);
#endif
        }

        /// <summary>
        /// .NET's RefreshCore: FillAttributeInfo of the full path into the data kept, which a path that is not there leaves as it was
        /// but for its attributes (-1).
        /// </summary>
        void RefreshCore()
        {
            byte* data = stackalloc byte[36];
            *(int*)data = _attributes;
            StoreTime(data + 4, _creationTime);
            StoreTime(data + 12, _lastAccessTime);
            StoreTime(data + 20, _lastWriteTime);
            *(uint*)(data + 28) = (uint)((ulong)_length >> 32);
            *(uint*)(data + 32) = (uint)_length;
            _dataInitialized = NativeCore.FileSystemData.FillAttributeInfo(FullPath, data, false);
            _attributes = *(int*)data;
            _creationTime = NativeCore.FileSystemData.FileTime(data, 4);
            _lastAccessTime = NativeCore.FileSystemData.FileTime(data, 12);
            _lastWriteTime = NativeCore.FileSystemData.FileTime(data, 20);
            _length = (long)((ulong)*(uint*)(data + 28) << 32 | *(uint*)(data + 32));
        }

        static void StoreTime(byte* data, long fileTime)
        {
            *(uint*)data = (uint)fileTime;
            *(uint*)(data + 4) = (uint)((ulong)fileTime >> 32);
        }
    }

    /// <summary>
    /// .NET's FileInfo: a file's info, its name that of the path it was given; built on the core's File, its streams, readers and
    /// writers opened by NormalizedPath, as .NET's (TO-DO "Self-Hosting: .NET Members II" for its first members).
    /// </summary>
    public sealed unsafe class FileInfo : FileSystemInfo
    {
        public FileInfo(string fileName) : this(fileName, null, null, false) { }

        /// <summary>.NET's: of the path given, made full unless it is so already, named by the name given or the path's.</summary>
        internal FileInfo(string originalPath, string? fullPath, string? fileName, bool isNormalized)
        {
            OriginalPath = originalPath ?? throw new ArgumentNullException("fileName");
            fullPath ??= originalPath;
            FullPath = isNormalized ? fullPath : Path.GetFullPath(fullPath);
            _name = fileName ?? Path.GetFileName(originalPath);
        }

        /// <summary>The length kept; a directory's info, or nothing there, FileNotFoundException.</summary>
        public long Length
        {
            get
            {
                if ((Attributes & FileAttributes.Directory) == FileAttributes.Directory) throw new FileNotFoundException("Could not find file '" + FullPath + "'.", FullPath);
                return LengthCore;
            }
        }

        public string? DirectoryName => Path.GetDirectoryName(FullPath);

        public DirectoryInfo? Directory => DirectoryName is { } directory ? new DirectoryInfo(directory) : null;

        public bool IsReadOnly
        {
            get => (Attributes & FileAttributes.ReadOnly) != 0;
            set
            {
                if (value) Attributes = Attributes | FileAttributes.ReadOnly;
                else Attributes = Attributes & ~FileAttributes.ReadOnly;
            }
        }

        public override bool Exists => ExistsCore;

        public FileStream Open(FileStreamOptions options) => File.Open(NormalizedPath, options);

        public StreamReader OpenText() => new StreamReader(NormalizedPath, Encoding.UTF8, true);

        public StreamWriter CreateText()
        {
            var writer = new StreamWriter(NormalizedPath, false);
            Invalidate();
            return writer;
        }

        public StreamWriter AppendText()
        {
            var writer = new StreamWriter(NormalizedPath, true);
            Invalidate();
            return writer;
        }

        public FileInfo CopyTo(string destFileName) => CopyTo(destFileName, false);

        /// <summary>A copy, as .NET's FileSystem.CopyFile makes it; the copy's info, of its full path.</summary>
        public FileInfo CopyTo(string destFileName, bool overwrite)
        {
            if (destFileName == null) throw new ArgumentNullException(nameof(destFileName));
            if (destFileName.Length == 0) throw new ArgumentException("The value cannot be an empty string.", nameof(destFileName));
            string destinationPath = Path.GetFullPath(destFileName);
            NativeCore.FileSystemData.CopyFile(FullPath, destinationPath, overwrite);
            return new FileInfo(destinationPath, null, null, true);
        }

        public FileStream Create()
        {
            var stream = File.Create(NormalizedPath);
            Invalidate();
            return stream;
        }

        public override void Delete()
        {
            File.Delete(FullPath);
            Invalidate();
        }

        public FileStream Open(FileMode mode) => Open(mode, mode == FileMode.Append ? FileAccess.Write : FileAccess.ReadWrite, FileShare.None);

        public FileStream Open(FileMode mode, FileAccess access) => Open(mode, access, FileShare.None);

        public FileStream Open(FileMode mode, FileAccess access, FileShare share) => new FileStream(NormalizedPath, mode, access, share);

        public FileStream OpenRead() => new FileStream(NormalizedPath, FileMode.Open, FileAccess.Read, FileShare.Read, 1, false);

        public FileStream OpenWrite() => new FileStream(NormalizedPath, FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);

        public void MoveTo(string destFileName) => MoveTo(destFileName, false);

        /// <summary>
        /// .NET's: its directory checked (DirectoryNotFoundException of the file's path), then whether it exists as kept
        /// (FileNotFoundException), then moved by MoveFileExW; the info names the new path after, what it kept forgotten.
        /// </summary>
        public void MoveTo(string destFileName, bool overwrite)
        {
            if (destFileName == null) throw new ArgumentNullException(nameof(destFileName));
            if (destFileName.Length == 0) throw new ArgumentException("The value cannot be an empty string.", nameof(destFileName));
            string fullDestFileName = Path.GetFullPath(destFileName);
            var directory = new DirectoryInfo(Path.GetDirectoryName(FullName)!);
            bool directoryExists = directory.Exists;
            Object.Free(directory);
            if (!directoryExists) throw new DirectoryNotFoundException("Could not find a part of the path '" + FullName + "'.");
            if (!Exists) throw new FileNotFoundException("Could not find file '" + FullName + "'.", FullName);
            NativeCore.FileSystemData.MoveFile(FullPath, fullDestFileName, overwrite);
            FullPath = fullDestFileName;
            OriginalPath = destFileName;
            _name = Path.GetFileName(fullDestFileName);
            Invalidate();
        }

        public FileInfo Replace(string destinationFileName, string? destinationBackupFileName) => Replace(destinationFileName, destinationBackupFileName, false);

        /// <summary>.NET's: the destination replaced by this file as File.Replace replaces it; the destination's info, of the path given.</summary>
        public FileInfo Replace(string destinationFileName, string? destinationBackupFileName, bool ignoreMetadataErrors)
        {
            if (destinationFileName == null) throw new ArgumentNullException(nameof(destinationFileName));
            File.Replace(FullPath, destinationFileName, destinationBackupFileName, ignoreMetadataErrors);
            return new FileInfo(destinationFileName);
        }

        public void Decrypt() => File.Decrypt(FullPath);

        public void Encrypt() => File.Encrypt(FullPath);
    }

    /// <summary>
    /// .NET's DirectoryInfo: a directory's info, its name that of its full path; made, moved and deleted as the core's Directory
    /// does it, and its files and directories enumerated as infos that keep the enumeration's data (TO-DO "Self-Hosting: Processes
    /// and Threads" for its first members).
    /// </summary>
    public sealed class DirectoryInfo : FileSystemInfo
    {
        // .NET's _isNormalized: whether the full path is the one enumerated, without making it full again; a pattern with a
        // directory part clears it for good, as .NET's does.
        bool _isNormalized;

        public DirectoryInfo(string path) => Init(path, Path.GetFullPath(path), null, true);

        internal DirectoryInfo(string originalPath, string? fullPath, string? fileName, bool isNormalized) => Init(originalPath, fullPath, fileName, isNormalized);

        void Init(string originalPath, string? fullPath, string? fileName, bool isNormalized)
        {
            OriginalPath = originalPath ?? throw new ArgumentNullException("fileName");
            fullPath ??= originalPath;
            FullPath = isNormalized ? fullPath : Path.GetFullPath(fullPath);
            _name = fileName;
            _isNormalized = isNormalized;
        }

        /// <summary>.NET's: a root's full path, else its last segment, without the separator it may end in.</summary>
        public override string Name => _name ??= IsRoot ? FullPath : Path.GetFileName(Path.TrimEndingDirectorySeparator(FullPath))!;

        bool IsRoot => NativeCore.StaticPathMembers.IsRoot(NativeCore.StaticPathMembers.Span(FullPath));

        public DirectoryInfo? Parent
        {
            get
            {
                string? parentName = Path.GetDirectoryName(IsRoot ? FullPath : Path.TrimEndingDirectorySeparator(FullPath));
                return parentName != null ? new DirectoryInfo(parentName, null, null, true) : null;
            }
        }

        public DirectoryInfo Root => new DirectoryInfo(Path.GetPathRoot(FullPath)!);

        public override bool Exists => ExistsCore;

        /// <summary>.NET's: a subdirectory made by the path given relative to this one, below it or this one itself; its info, of its full path.</summary>
        public DirectoryInfo CreateSubdirectory(string path)
        {
            if (path == null) throw new ArgumentNullException(nameof(path));
            if (NativeCore.StaticPathMembers.IsEffectivelyEmpty(NativeCore.StaticPathMembers.Span(path))) throw new ArgumentException("Path cannot be the empty string or all whitespace.", nameof(path));
            if (Path.IsPathRooted(path)) throw new ArgumentException("Second path fragment must not be a drive or UNC name.", nameof(path));
            string newPath = Path.GetFullPath(Path.Combine(FullPath, path));
            string trimmedNewPath = Path.TrimEndingDirectorySeparator(newPath);
            string trimmedCurrentPath = Path.TrimEndingDirectorySeparator(FullPath);
            if (trimmedNewPath.StartsWith(trimmedCurrentPath, StringComparison.OrdinalIgnoreCase)
                && (trimmedNewPath.Length == trimmedCurrentPath.Length || newPath[trimmedCurrentPath.Length] == '\\' || newPath[trimmedCurrentPath.Length] == '/'))
            {
                NativeCore.FileSystemData.CreateDirectory(newPath);
                return new DirectoryInfo(newPath);
            }
            throw new ArgumentException("The directory specified, '" + path + "', is not a subdirectory of '" + FullPath + "'.", nameof(path));
        }

        public void Create()
        {
            NativeCore.FileSystemData.CreateDirectory(FullPath);
            Invalidate();
        }

        public override void Delete() => Delete(false);

        /// <summary>.NET's FileSystem.RemoveDirectory, as Directory.Delete; what it kept forgotten after.</summary>
        public void Delete(bool recursive)
        {
            NativeCore.FileSystemData.RemoveDirectory(FullPath, recursive);
            Invalidate();
        }

        /// <summary>
        /// .NET's: moved as Directory.Move moves it (the same path refused but for its case, roots compared, MoveFileExW); the info names
        /// the new path after, with a separator at its end, the path given its text.
        /// </summary>
        public void MoveTo(string destDirName)
        {
            if (destDirName == null) throw new ArgumentNullException(nameof(destDirName));
            if (destDirName.Length == 0) throw new ArgumentException("The value cannot be an empty string.", nameof(destDirName));
            string destination = Path.GetFullPath(destDirName);
            string destinationWithSeparator = Path.EndsInDirectorySeparator(destination) ? destination : destination + Path.DirectorySeparatorChar;
            NativeCore.FileSystemData.MoveDirectory(FullPath, destination);
            Init(destDirName, destinationWithSeparator, null, true);
            Invalidate();
        }

        // The enumerations, as .NET's InternalEnumerateInfos: the pattern checked, its directory part joined to the full path, the
        // directory opened at once and its entries given as infos as they are read; a SearchOption is .NET's compatible options.
        public FileInfo[] GetFiles() => GetFiles("*", EnumerationOptions.Compatible(false));
        public FileInfo[] GetFiles(string searchPattern) => GetFiles(searchPattern, EnumerationOptions.Compatible(false));
        public FileInfo[] GetFiles(string searchPattern, SearchOption searchOption) => GetFiles(searchPattern, EnumerationOptions.FromSearchOption(searchOption));
        public FileInfo[] GetFiles(string searchPattern, EnumerationOptions enumerationOptions) => Collect(EnumerateFiles(searchPattern, enumerationOptions));
        public FileSystemInfo[] GetFileSystemInfos() => GetFileSystemInfos("*", EnumerationOptions.Compatible(false));
        public FileSystemInfo[] GetFileSystemInfos(string searchPattern) => GetFileSystemInfos(searchPattern, EnumerationOptions.Compatible(false));
        public FileSystemInfo[] GetFileSystemInfos(string searchPattern, SearchOption searchOption) => GetFileSystemInfos(searchPattern, EnumerationOptions.FromSearchOption(searchOption));
        public FileSystemInfo[] GetFileSystemInfos(string searchPattern, EnumerationOptions enumerationOptions) => Collect(EnumerateFileSystemInfos(searchPattern, enumerationOptions));
        public DirectoryInfo[] GetDirectories() => GetDirectories("*", EnumerationOptions.Compatible(false));
        public DirectoryInfo[] GetDirectories(string searchPattern) => GetDirectories(searchPattern, EnumerationOptions.Compatible(false));
        public DirectoryInfo[] GetDirectories(string searchPattern, SearchOption searchOption) => GetDirectories(searchPattern, EnumerationOptions.FromSearchOption(searchOption));
        public DirectoryInfo[] GetDirectories(string searchPattern, EnumerationOptions enumerationOptions) => Collect(EnumerateDirectories(searchPattern, enumerationOptions));

        public IEnumerable<DirectoryInfo> EnumerateDirectories() => EnumerateDirectories("*", EnumerationOptions.Compatible(false));
        public IEnumerable<DirectoryInfo> EnumerateDirectories(string searchPattern) => EnumerateDirectories(searchPattern, EnumerationOptions.Compatible(false));
        public IEnumerable<DirectoryInfo> EnumerateDirectories(string searchPattern, SearchOption searchOption) => EnumerateDirectories(searchPattern, EnumerationOptions.FromSearchOption(searchOption));

        public IEnumerable<DirectoryInfo> EnumerateDirectories(string searchPattern, EnumerationOptions enumerationOptions)
        {
            var path = Normalized(ref searchPattern, enumerationOptions);
            return NativeCore.FileSystemEnumeration.DirectoryInfos(path, searchPattern, enumerationOptions, _isNormalized);
        }

        public IEnumerable<FileInfo> EnumerateFiles() => EnumerateFiles("*", EnumerationOptions.Compatible(false));
        public IEnumerable<FileInfo> EnumerateFiles(string searchPattern) => EnumerateFiles(searchPattern, EnumerationOptions.Compatible(false));
        public IEnumerable<FileInfo> EnumerateFiles(string searchPattern, SearchOption searchOption) => EnumerateFiles(searchPattern, EnumerationOptions.FromSearchOption(searchOption));

        public IEnumerable<FileInfo> EnumerateFiles(string searchPattern, EnumerationOptions enumerationOptions)
        {
            var path = Normalized(ref searchPattern, enumerationOptions);
            return NativeCore.FileSystemEnumeration.FileInfos(path, searchPattern, enumerationOptions, _isNormalized);
        }

        public IEnumerable<FileSystemInfo> EnumerateFileSystemInfos() => EnumerateFileSystemInfos("*", EnumerationOptions.Compatible(false));
        public IEnumerable<FileSystemInfo> EnumerateFileSystemInfos(string searchPattern) => EnumerateFileSystemInfos(searchPattern, EnumerationOptions.Compatible(false));
        public IEnumerable<FileSystemInfo> EnumerateFileSystemInfos(string searchPattern, SearchOption searchOption) => EnumerateFileSystemInfos(searchPattern, EnumerationOptions.FromSearchOption(searchOption));

        public IEnumerable<FileSystemInfo> EnumerateFileSystemInfos(string searchPattern, EnumerationOptions enumerationOptions)
        {
            var path = Normalized(ref searchPattern, enumerationOptions);
            return NativeCore.FileSystemEnumeration.FileSystemInfos(path, searchPattern, enumerationOptions, _isNormalized);
        }

        /// <summary>The full path and the pattern as .NET's NormalizeInputs leaves them, the pattern checked first.</summary>
        string Normalized(ref string searchPattern, EnumerationOptions options)
        {
            if (searchPattern == null) throw new ArgumentNullException(nameof(searchPattern));
            string path = FullPath;
            if (!NativeCore.FileSystemEnumeration.NormalizeInputs(ref path, ref searchPattern, options.MatchType)) _isNormalized = false;
            return path;
        }

        /// <summary>The infos enumerated, in an array; the enumeration freed.</summary>
        static T[] Collect<T>(IEnumerable<T> infos)
        {
            var list = new List<T>();
            foreach (var info in infos) list.Add(info);
            Object.Free(infos);
            var array = list.ToArray();
            Object.Free(list);
            return array;
        }
    }
}
