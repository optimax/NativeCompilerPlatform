// .NET's File (the core's own class) and Path natively (TO-DO "M8: Console, Files and Arguments", "Native C#: Files, Directories and
// Paths: the Common Rest"), over kernel32, and Main's arguments: what the parser harness asks of the system. Files are read and
// written whole or through FileStream, StreamReader and StreamWriter; a text file's byte order mark chooses its encoding, as
// StreamReader's does (UTF-8, UTF-16 little- and big-endian). Directory is in Directories.cs.
#nullable enable

namespace System.IO
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Microsoft.Win32.SafeHandles;
    /// <summary>.NET's File natively: the core's, since .NET's takes .NET's Encoding, which the core replaces.</summary>
    public static unsafe class File
    {
        // File's async methods (TO-DO "Native C#: What the Manuals Found", "Native C#: Files, Directories and Paths: the Common Rest"): the
        // arguments checked at once and a cancelled token's task cancelled, as .NET's; the work done at once, on the caller's thread, and
        // the task given completed, or faulted with the exception it threw. ReadAllBytesAsync opens the file at once too, as .NET's does.
        public static Task<string> ReadAllTextAsync(string path, CancellationToken cancellationToken = default) => ReadAllTextAsync(path, Encoding.UTF8, cancellationToken);

        public static Task<string> ReadAllTextAsync(string path, Encoding encoding, CancellationToken cancellationToken = default)
        {
            Validate(path, encoding);
            if (cancellationToken.IsCancellationRequested) return Task.FromCanceled<string>(cancellationToken);
            try { return Task.FromResult(ReadAllText(path, encoding)); }
            catch (Exception e) { return Task.FromException<string>(e); }
        }

        public static Task<string[]> ReadAllLinesAsync(string path, CancellationToken cancellationToken = default) => ReadAllLinesAsync(path, Encoding.UTF8, cancellationToken);

        public static Task<string[]> ReadAllLinesAsync(string path, Encoding encoding, CancellationToken cancellationToken = default)
        {
            Validate(path, encoding);
            if (cancellationToken.IsCancellationRequested) return Task.FromCanceled<string[]>(cancellationToken);
            try { return Task.FromResult(ReadAllLines(path, encoding)); }
            catch (Exception e) { return Task.FromException<string[]>(e); }
        }

        public static Task<byte[]> ReadAllBytesAsync(string path, CancellationToken cancellationToken = default)
        {
            if (cancellationToken.IsCancellationRequested) return Task.FromCanceled<byte[]>(cancellationToken);
            return Task.FromResult(ReadAllBytes(path));
        }

        public static Task WriteAllTextAsync(string path, string? contents, CancellationToken cancellationToken = default) => WriteAllTextAsync(path, contents, NoMark(), cancellationToken);

        public static Task WriteAllTextAsync(string path, string? contents, Encoding encoding, CancellationToken cancellationToken = default)
        {
            Validate(path, encoding);
            if (cancellationToken.IsCancellationRequested) return Task.FromCanceled(cancellationToken);
            try { WriteToFile(path, false, contents, encoding); }
            catch (Exception e) { return Task.FromException(e); }
            return Task.CompletedTask;
        }

        public static Task WriteAllTextAsync(string path, ReadOnlyMemory<char> contents, CancellationToken cancellationToken = default) => WriteAllTextAsync(path, contents.ToString(), NoMark(), cancellationToken);

        public static Task WriteAllTextAsync(string path, ReadOnlyMemory<char> contents, Encoding encoding, CancellationToken cancellationToken = default) => WriteAllTextAsync(path, contents.ToString(), encoding, cancellationToken);

        public static Task AppendAllTextAsync(string path, string? contents, CancellationToken cancellationToken = default) => AppendAllTextAsync(path, contents, NoMark(), cancellationToken);

        public static Task AppendAllTextAsync(string path, string? contents, Encoding encoding, CancellationToken cancellationToken = default)
        {
            Validate(path, encoding);
            if (cancellationToken.IsCancellationRequested) return Task.FromCanceled(cancellationToken);
            try { WriteToFile(path, true, contents, encoding); }
            catch (Exception e) { return Task.FromException(e); }
            return Task.CompletedTask;
        }

        public static Task AppendAllTextAsync(string path, ReadOnlyMemory<char> contents, CancellationToken cancellationToken = default) => AppendAllTextAsync(path, contents.ToString(), NoMark(), cancellationToken);

        public static Task AppendAllTextAsync(string path, ReadOnlyMemory<char> contents, Encoding encoding, CancellationToken cancellationToken = default) => AppendAllTextAsync(path, contents.ToString(), encoding, cancellationToken);

        public static Task WriteAllLinesAsync(string path, IEnumerable<string> contents, CancellationToken cancellationToken = default) => WriteAllLinesAsync(path, contents, NoMark(), cancellationToken);

        public static Task WriteAllLinesAsync(string path, IEnumerable<string> contents, Encoding encoding, CancellationToken cancellationToken = default) => LinesAsync(path, contents, encoding, false, cancellationToken);

        public static Task AppendAllLinesAsync(string path, IEnumerable<string> contents, CancellationToken cancellationToken = default) => AppendAllLinesAsync(path, contents, NoMark(), cancellationToken);

        public static Task AppendAllLinesAsync(string path, IEnumerable<string> contents, Encoding encoding, CancellationToken cancellationToken = default) => LinesAsync(path, contents, encoding, true, cancellationToken);

        static Task LinesAsync(string path, IEnumerable<string> contents, Encoding encoding, bool append, CancellationToken cancellationToken)
        {
            Validate(path, encoding);
            if (contents == null) throw new ArgumentNullException(nameof(contents));
            if (cancellationToken.IsCancellationRequested) return Task.FromCanceled(cancellationToken);
            try { WriteLines(new StreamWriter(path, append, encoding), contents); }
            catch (Exception e) { return Task.FromException(e); }
            return Task.CompletedTask;
        }

        public static Task WriteAllBytesAsync(string path, byte[] bytes, CancellationToken cancellationToken = default)
        {
            if (bytes == null) throw new ArgumentNullException(nameof(bytes));
            return WriteAllBytesAsync(path, new ReadOnlyMemory<byte>(bytes), cancellationToken);
        }

        public static Task WriteAllBytesAsync(string path, ReadOnlyMemory<byte> bytes, CancellationToken cancellationToken = default)
        {
            Check(path);
            if (cancellationToken.IsCancellationRequested) return Task.FromCanceled(cancellationToken);
            try { WriteAllBytes(path, bytes.ToArray()); }
            catch (Exception e) { return Task.FromException(e); }
            return Task.CompletedTask;
        }

        public static Task AppendAllBytesAsync(string path, byte[] bytes, CancellationToken cancellationToken = default)
        {
            if (bytes == null) throw new ArgumentNullException(nameof(bytes));
            return AppendAllBytesAsync(path, new ReadOnlyMemory<byte>(bytes), cancellationToken);
        }

        public static Task AppendAllBytesAsync(string path, ReadOnlyMemory<byte> bytes, CancellationToken cancellationToken = default)
        {
            Check(path);
            if (cancellationToken.IsCancellationRequested) return Task.FromCanceled(cancellationToken);
            try { AppendAllBytes(path, bytes.Span); }
            catch (Exception e) { return Task.FromException(e); }
            return Task.CompletedTask;
        }

        static void Validate(string path, Encoding encoding)
        {
            Check(path);
            if (encoding == null) throw new ArgumentNullException(nameof(encoding));
        }

        /// <summary>.NET's File's UTF8NoBOM: UTF-8 without a byte order mark, throwing on what it cannot encode.</summary>
        static Encoding NoMark() => new UTF8Encoding(false, true);

        // Appended to, opened (by FileStream and the readers and writers), created, moved, replaced (TO-DO "Native C#: Files, Directories
        // and Paths: the Common Rest"): as .NET 10's on Windows.
        public static void AppendAllBytes(string path, byte[] bytes)
        {
            Check(path);
            if (bytes == null) throw new ArgumentNullException(nameof(bytes));
            AppendAllBytes(path, new ReadOnlySpan<byte>(bytes));
        }

        public static void AppendAllBytes(string path, ReadOnlySpan<byte> bytes)
        {
            Check(path);
            using var stream = new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.Read);
            stream.Write(bytes);
        }

        public static void AppendAllText(string path, string? contents) => AppendAllText(path, contents, NoMark());

        public static void AppendAllText(string path, string? contents, Encoding encoding)
        {
            Validate(path, encoding);
            WriteToFile(path, true, contents, encoding);
        }

        public static void AppendAllText(string path, ReadOnlySpan<char> contents) => AppendAllText(path, contents.ToString(), NoMark());

        public static void AppendAllText(string path, ReadOnlySpan<char> contents, Encoding encoding) => AppendAllText(path, contents.ToString(), encoding);

        public static void AppendAllLines(string path, IEnumerable<string> contents) => AppendAllLines(path, contents, NoMark());

        public static void AppendAllLines(string path, IEnumerable<string> contents, Encoding encoding)
        {
            Check(path);
            if (contents == null) throw new ArgumentNullException(nameof(contents));
            if (encoding == null) throw new ArgumentNullException(nameof(encoding));
            WriteLines(new StreamWriter(path, true, encoding), contents);
        }

        /// <summary>.NET's WriteToFile: the encoding's preamble only at the file's start (a new file, or one appended to that is empty), then the text.</summary>
        static void WriteToFile(string path, bool append, string? contents, Encoding encoding)
        {
            var preamble = encoding.GetPreamble();
            using var stream = new FileStream(path, append ? FileMode.Append : FileMode.Create, FileAccess.Write, FileShare.Read);
            long offset = append ? stream.Length : 0;
            if (offset == 0 && preamble.Length > 0) stream.Write(preamble, 0, preamble.Length);
            if (string.IsNullOrEmpty(contents)) return;
            var bytes = encoding.GetBytes(contents);
            stream.Write(bytes, 0, bytes.Length);
        }

        /// <summary>Each line and the writer's new line, the writer closed after them.</summary>
        static void WriteLines(StreamWriter writer, IEnumerable<string> contents)
        {
            using (writer)
                foreach (var line in contents) writer.WriteLine(line);
        }

        public static StreamWriter AppendText(string path)
        {
            Check(path);
            return new StreamWriter(path, true);
        }

        public static StreamWriter CreateText(string path)
        {
            Check(path);
            return new StreamWriter(path, false);
        }

        public static StreamReader OpenText(string path) => new StreamReader(path);

        public static FileStream Create(string path) => Create(path, 4096);

        public static FileStream Create(string path, int bufferSize) => new FileStream(path, FileMode.Create, FileAccess.ReadWrite, FileShare.None, bufferSize);

        public static FileStream Create(string path, int bufferSize, FileOptions options) => new FileStream(path, FileMode.Create, FileAccess.ReadWrite, FileShare.None, bufferSize, options);

        public static FileStream Open(string path, FileMode mode) => Open(path, mode, mode == FileMode.Append ? FileAccess.Write : FileAccess.ReadWrite, FileShare.None);

        public static FileStream Open(string path, FileMode mode, FileAccess access) => Open(path, mode, access, FileShare.None);

        public static FileStream Open(string path, FileMode mode, FileAccess access, FileShare share) => new FileStream(path, mode, access, share);

        public static FileStream OpenRead(string path) => new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);

        public static FileStream OpenWrite(string path) => new FileStream(path, FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);

        public static void Move(string sourceFileName, string destFileName) => Move(sourceFileName, destFileName, false);

        /// <summary>.NET's: the file moved by MoveFileExW (copied across volumes, the target replaced where overwrite allows); a source not there FileNotFoundException.</summary>
        public static void Move(string sourceFileName, string destFileName, bool overwrite)
        {
            if (sourceFileName == null) throw new ArgumentNullException(nameof(sourceFileName));
            if (sourceFileName.Length == 0) throw new ArgumentException("The value cannot be an empty string.", nameof(sourceFileName));
            if (destFileName == null) throw new ArgumentNullException(nameof(destFileName));
            if (destFileName.Length == 0) throw new ArgumentException("The value cannot be an empty string.", nameof(destFileName));
            var source = Path.GetFullPath(sourceFileName);
            var destination = Path.GetFullPath(destFileName);
            if (!NativeCore.FileSystemData.FileExists(source)) throw new FileNotFoundException("Could not find file '" + source + "'.", source);
            NativeCore.FileSystemData.MoveFile(source, destination, overwrite);
        }

        public static void Replace(string sourceFileName, string destinationFileName, string? destinationBackupFileName) => Replace(sourceFileName, destinationFileName, destinationBackupFileName, false);

        /// <summary>.NET's: the destination replaced by the source by ReplaceFileW (Windows) or rename (macOS), kept as the backup where one is named.</summary>
        public static void Replace(string sourceFileName, string destinationFileName, string? destinationBackupFileName, bool ignoreMetadataErrors)
        {
            if (sourceFileName == null) throw new ArgumentNullException(nameof(sourceFileName));
            if (destinationFileName == null) throw new ArgumentNullException(nameof(destinationFileName));
#if UNIX
            var source = Path.GetFullPath(sourceFileName);
            var destination = Path.GetFullPath(destinationFileName);
            if (!NativeCore.FileSystemData.FileExists(source)) throw new FileNotFoundException("Could not find file '" + source + "'.", source);
            if (!NativeCore.FileSystemData.FileExists(destination)) throw new FileNotFoundException("Could not find file '" + destination + "'.", destination);
            if (destinationBackupFileName != null)
            {
                var backup = Path.GetFullPath(destinationBackupFileName);
                NativeCore.FileSystemData.CopyFile(destination, backup, true);
            }
            NativeCore.FileSystemData.MoveFile(source, destination, true);
#else
            var source = NativeCore.Kernel32.Text(Path.GetFullPath(sourceFileName));
            var destination = NativeCore.Kernel32.Text(Path.GetFullPath(destinationFileName));
            var backup = destinationBackupFileName == null ? null : NativeCore.Kernel32.Text(Path.GetFullPath(destinationBackupFileName));
            int replaced;
            fixed (char* s = source)
            fixed (char* d = destination)
            fixed (char* b = backup)
                replaced = NativeCore.Kernel32.ReplaceFileW(d, s, b, ignoreMetadataErrors ? 2u : 0u, 0, 0);
            if (replaced == 0) throw NativeCore.Kernel32.Win32Failure((int)NativeCore.Kernel32.GetLastError(), "");
#endif
        }

        /// <summary>.NET's: the attributes read as Exists reads them; a path not there its exception.</summary>
        public static FileAttributes GetAttributes(string path)
        {
            var full = Path.GetFullPath(path);
            var data = new byte[36];
            fixed (byte* attributes = data)
            {
                int error = NativeCore.FileSystemData.FillAttributeInfo(full, attributes, true);
#if UNIX
                if (error != 0) throw NativeCore.LibSystem.PosixFailure(error, full);
#else
                if (error != 0) throw NativeCore.Kernel32.Win32Failure(error, full);
#endif
                return (FileAttributes)(*(int*)attributes);
            }
        }

        public static void SetAttributes(string path, FileAttributes fileAttributes) => NativeCore.FileSystemData.SetAttributes(Path.GetFullPath(path), fileAttributes);

#if UNIX
        public static UnixFileMode GetUnixFileMode(string path)
        {
            var full = Path.GetFullPath(path);
            var utf8 = NativeCore.LibSystem.ToUtf8(full);
            NativeCore.DarwinStat st = default;
            fixed (byte* p = utf8)
                if (NativeCore.LibSystem.LStat(p, &st) != 0) throw NativeCore.LibSystem.PosixFailure(NativeCore.LibSystem.Errno, full);
            return (UnixFileMode)(st.Mode & 0x0FFF);
        }

        public static void SetUnixFileMode(string path, UnixFileMode mode)
        {
            var full = Path.GetFullPath(path);
            if (((int)mode & ~0x0FFF) != 0) throw new ArgumentException("Invalid UnixFileMode value.", nameof(mode));
            var utf8 = NativeCore.LibSystem.ToUtf8(full);
            fixed (byte* p = utf8)
                if (NativeCore.LibSystem.ChMod(p, (uint)mode & 0x0FFFu) != 0) throw NativeCore.LibSystem.PosixFailure(NativeCore.LibSystem.Errno, full);
        }
#else
        /// <summary>.NET's on Windows: Unix file modes are not.</summary>
        public static UnixFileMode GetUnixFileMode(string path) => throw new PlatformNotSupportedException("Unix file modes are not supported on this platform.");

        public static void SetUnixFileMode(string path, UnixFileMode mode) => throw new PlatformNotSupportedException("Unix file modes are not supported on this platform.");
#endif

        // A file's handle, FileStreamOptions, symbolic links, encryption and the lines read asynchronously (TO-DO "Native C#: The Surface
        // Report's Rest"; FileHandles.cs), as .NET 10's on Windows.
        public static SafeFileHandle OpenHandle(string path, FileMode mode = FileMode.Open, FileAccess access = FileAccess.Read, FileShare share = FileShare.Read, FileOptions options = FileOptions.None, long preallocationSize = 0)
        {
            NativeCore.FileHandles.ValidateArguments(path, mode, access, share, 0, options, preallocationSize);
            var full = Path.GetFullPath(path);
            var handle = new SafeFileHandle(NativeCore.FileHandles.Open(full, mode, access, share, options, preallocationSize), full, options);
            // An asynchronous handle bound to the pool as it is opened, as .NET's (TO-DO "Native C#: Stream's Async Members").
            handle.EnsureThreadPoolBinding();
            return handle;
        }

        public static FileStream Open(string path, FileStreamOptions options) => new FileStream(path, options);

        /// <summary>The attributes and the times of a handle (FILE_BASIC_INFO); a closed one is .NET's ObjectDisposedException.</summary>
        public static FileAttributes GetAttributes(SafeFileHandle fileHandle)
        {
            if (fileHandle == null) throw new ArgumentNullException(nameof(fileHandle));
            return NativeCore.FileHandles.Attributes(fileHandle);
        }

        public static void SetAttributes(SafeFileHandle fileHandle, FileAttributes fileAttributes)
        {
            if (fileHandle == null) throw new ArgumentNullException(nameof(fileHandle));
            NativeCore.FileHandles.SetBasicInfo(fileHandle, 0, 0, 0, (uint)fileAttributes);
        }

        public static DateTime GetCreationTime(SafeFileHandle fileHandle) => GetCreationTimeUtc(fileHandle).ToLocalTime();
        public static DateTime GetCreationTimeUtc(SafeFileHandle fileHandle) => NativeCore.FileHandles.UtcTime(fileHandle ?? throw new ArgumentNullException(nameof(fileHandle)), 0);
        public static DateTime GetLastAccessTime(SafeFileHandle fileHandle) => GetLastAccessTimeUtc(fileHandle).ToLocalTime();
        public static DateTime GetLastAccessTimeUtc(SafeFileHandle fileHandle) => NativeCore.FileHandles.UtcTime(fileHandle ?? throw new ArgumentNullException(nameof(fileHandle)), 8);
        public static DateTime GetLastWriteTime(SafeFileHandle fileHandle) => GetLastWriteTimeUtc(fileHandle).ToLocalTime();
        public static DateTime GetLastWriteTimeUtc(SafeFileHandle fileHandle) => NativeCore.FileHandles.UtcTime(fileHandle ?? throw new ArgumentNullException(nameof(fileHandle)), 16);

        public static void SetCreationTime(SafeFileHandle fileHandle, DateTime creationTime) => NativeCore.FileHandles.SetBasicInfo(fileHandle ?? throw new ArgumentNullException(nameof(fileHandle)), NativeCore.FileSystemData.LocalFileTime(creationTime), 0, 0, 0);
        public static void SetCreationTimeUtc(SafeFileHandle fileHandle, DateTime creationTimeUtc) => NativeCore.FileHandles.SetBasicInfo(fileHandle ?? throw new ArgumentNullException(nameof(fileHandle)), NativeCore.FileSystemData.UtcFileTime(creationTimeUtc), 0, 0, 0);
        public static void SetLastAccessTime(SafeFileHandle fileHandle, DateTime lastAccessTime) => NativeCore.FileHandles.SetBasicInfo(fileHandle ?? throw new ArgumentNullException(nameof(fileHandle)), 0, NativeCore.FileSystemData.LocalFileTime(lastAccessTime), 0, 0);
        public static void SetLastAccessTimeUtc(SafeFileHandle fileHandle, DateTime lastAccessTimeUtc) => NativeCore.FileHandles.SetBasicInfo(fileHandle ?? throw new ArgumentNullException(nameof(fileHandle)), 0, NativeCore.FileSystemData.UtcFileTime(lastAccessTimeUtc), 0, 0);
        public static void SetLastWriteTime(SafeFileHandle fileHandle, DateTime lastWriteTime) => NativeCore.FileHandles.SetBasicInfo(fileHandle ?? throw new ArgumentNullException(nameof(fileHandle)), 0, 0, NativeCore.FileSystemData.LocalFileTime(lastWriteTime), 0);
        public static void SetLastWriteTimeUtc(SafeFileHandle fileHandle, DateTime lastWriteTimeUtc) => NativeCore.FileHandles.SetBasicInfo(fileHandle ?? throw new ArgumentNullException(nameof(fileHandle)), 0, 0, NativeCore.FileSystemData.UtcFileTime(lastWriteTimeUtc), 0);

#if UNIX
        public static UnixFileMode GetUnixFileMode(SafeFileHandle fileHandle)
        {
            if (fileHandle == null) throw new ArgumentNullException(nameof(fileHandle));
            if (fileHandle.IsInvalid || fileHandle.IsClosed) throw new ObjectDisposedException(nameof(SafeFileHandle));
            NativeCore.DarwinStat st = default;
            if (NativeCore.LibSystem.FStat((int)fileHandle.DangerousGetHandle(), &st) != 0)
                throw NativeCore.LibSystem.PosixFailure(NativeCore.LibSystem.Errno, fileHandle.Path);
            return (UnixFileMode)(st.Mode & 0x0FFF);
        }

        public static void SetUnixFileMode(SafeFileHandle fileHandle, UnixFileMode mode)
        {
            if (fileHandle == null) throw new ArgumentNullException(nameof(fileHandle));
            if (((int)mode & ~0x0FFF) != 0) throw new ArgumentException("Invalid UnixFileMode value.", nameof(mode));
            if (fileHandle.IsInvalid || fileHandle.IsClosed) throw new ObjectDisposedException(nameof(SafeFileHandle));
            if (NativeCore.LibSystem.FChMod((int)fileHandle.DangerousGetHandle(), (uint)mode & 0x0FFFu) != 0)
                throw NativeCore.LibSystem.PosixFailure(NativeCore.LibSystem.Errno, fileHandle.Path);
        }
#else
        public static UnixFileMode GetUnixFileMode(SafeFileHandle fileHandle) => throw new PlatformNotSupportedException("Unix file modes are not supported on this platform.");

        public static void SetUnixFileMode(SafeFileHandle fileHandle, UnixFileMode mode) => throw new PlatformNotSupportedException("Unix file modes are not supported on this platform.");
#endif

        /// <summary>A symbolic link at the path to the target, made by CreateSymbolicLinkW; the link as a FileInfo.</summary>
        public static FileSystemInfo CreateSymbolicLink(string path, string pathToTarget)
        {
            Path.GetFullPath(path);
            NativeCore.FileLinks.VerifyValidPath(pathToTarget, nameof(pathToTarget));
            NativeCore.FileLinks.Create(path, pathToTarget, false);
            return new FileInfo(path);
        }

        /// <summary>The link's target, or the final one, as a FileInfo; null where the path is not a link.</summary>
        public static FileSystemInfo? ResolveLinkTarget(string linkPath, bool returnFinalTarget)
        {
            NativeCore.FileLinks.VerifyValidPath(linkPath, nameof(linkPath));
            return NativeCore.FileLinks.ResolveLinkTarget(linkPath, returnFinalTarget, false);
        }

        public static void Encrypt(string path) => NativeCore.FileEncryption.Encrypt(path ?? throw new ArgumentNullException(nameof(path)));

        public static void Decrypt(string path) => NativeCore.FileEncryption.Decrypt(path ?? throw new ArgumentNullException(nameof(path)));

        /// <summary>The file's lines as they are read, the file opened at the call; a canceled token throws where the reader reads the file, as .NET's.</summary>
        public static IAsyncEnumerable<string> ReadLinesAsync(string path, CancellationToken cancellationToken = default) => ReadLinesAsync(path, Encoding.UTF8, cancellationToken);

        public static IAsyncEnumerable<string> ReadLinesAsync(string path, Encoding encoding, CancellationToken cancellationToken = default)
        {
            Validate(path, encoding);
            var reader = NativeCore.ReadLinesAsyncIterator.Open(path, encoding);
            return new NativeCore.ReadLinesAsyncIterator(path, encoding, reader, cancellationToken);
        }

        /// <summary>The file's lines read as they are enumerated, the file opened at once and again for each further enumeration, as .NET's ReadLinesIterator.</summary>
        public static IEnumerable<string> ReadLines(string path) => ReadLines(path, Encoding.UTF8);

        public static IEnumerable<string> ReadLines(string path, Encoding encoding)
        {
            Validate(path, encoding);
            return new NativeCore.ReadLinesIterator(path, encoding);
        }

        public static string[] ReadAllLines(string path, Encoding encoding)
        {
            Validate(path, encoding);
            return Lines(ReadAllText(path, encoding));
        }

        public static void WriteAllLines(string path, string[] contents, Encoding encoding) => WriteAllLines(path, (IEnumerable<string>)contents, encoding);

        public static void WriteAllLines(string path, IEnumerable<string> contents, Encoding encoding)
        {
            Validate(path, encoding);
            if (contents == null) throw new ArgumentNullException(nameof(contents));
            WriteLines(new StreamWriter(path, false, encoding), contents);
        }

        public static void WriteAllBytes(string path, ReadOnlySpan<byte> bytes)
        {
            Check(path);
            WriteAllBytes(path, bytes.ToArray());
        }

        public static void WriteAllText(string path, ReadOnlySpan<char> contents) => WriteAllText(path, contents.ToString(), NoMark());

        public static void WriteAllText(string path, ReadOnlySpan<char> contents, Encoding encoding) => WriteAllText(path, contents.ToString(), encoding);

        public static bool Exists(string? path)
        {
            if (string.IsNullOrEmpty(path)) return false;
#if UNIX
            var utf8 = NativeCore.LibSystem.ToUtf8(path);
            NativeCore.DarwinStat st = default;
            fixed (byte* p = utf8)
                return NativeCore.LibSystem.Stat(p, &st) == 0 && (st.Mode & NativeCore.LibSystem.S_IFMT) != NativeCore.LibSystem.S_IFDIR;
#else
            var attributes = NativeCore.Kernel32.Attributes(path);
            return attributes != NativeCore.Kernel32.InvalidAttributes && (attributes & NativeCore.Kernel32.AttributeDirectory) == 0;
#endif
        }

        // The times (TO-DO "Precompiled Core", "Native C#: Files, Directories and Paths: the Common Rest"), as .NET's FileSystem reads
        // them: GetFileAttributesExW's data of the path made full (its creation, access and write times at 4, 12 and 20), 1601-01-01 UTC,
        // a file time of 0, where nothing is there; local ones that UTC time made local. Set as SetFileInformationByHandle sets them.
        public static DateTime GetCreationTime(string path) => NativeCore.FileSystemData.UtcTime(path, 4).ToLocalTime();
        public static DateTime GetCreationTimeUtc(string path) => NativeCore.FileSystemData.UtcTime(path, 4);
        public static DateTime GetLastAccessTime(string path) => NativeCore.FileSystemData.UtcTime(path, 12).ToLocalTime();
        public static DateTime GetLastAccessTimeUtc(string path) => NativeCore.FileSystemData.UtcTime(path, 12);
        public static DateTime GetLastWriteTime(string path) => NativeCore.FileSystemData.UtcTime(path, 20).ToLocalTime();
        public static DateTime GetLastWriteTimeUtc(string path) => NativeCore.FileSystemData.UtcTime(path, 20);

        public static void SetCreationTime(string path, DateTime creationTime) => NativeCore.FileSystemData.SetFileTime(Path.GetFullPath(path), false, NativeCore.FileSystemData.LocalFileTime(creationTime), 0, 0);
        public static void SetCreationTimeUtc(string path, DateTime creationTimeUtc) => NativeCore.FileSystemData.SetFileTime(Path.GetFullPath(path), false, NativeCore.FileSystemData.UtcFileTime(creationTimeUtc), 0, 0);
        public static void SetLastAccessTime(string path, DateTime lastAccessTime) => NativeCore.FileSystemData.SetFileTime(Path.GetFullPath(path), false, 0, NativeCore.FileSystemData.LocalFileTime(lastAccessTime), 0);
        public static void SetLastAccessTimeUtc(string path, DateTime lastAccessTimeUtc) => NativeCore.FileSystemData.SetFileTime(Path.GetFullPath(path), false, 0, NativeCore.FileSystemData.UtcFileTime(lastAccessTimeUtc), 0);
        public static void SetLastWriteTime(string path, DateTime lastWriteTime) => NativeCore.FileSystemData.SetFileTime(Path.GetFullPath(path), false, 0, 0, NativeCore.FileSystemData.LocalFileTime(lastWriteTime));
        public static void SetLastWriteTimeUtc(string path, DateTime lastWriteTimeUtc) => NativeCore.FileSystemData.SetFileTime(Path.GetFullPath(path), false, 0, 0, NativeCore.FileSystemData.UtcFileTime(lastWriteTimeUtc));

        public static byte[] ReadAllBytes(string path)
        {
            Check(path);
#if UNIX
            var full = NativeCore.StaticPathMembers.GetFullPath(path);
            var utf8 = NativeCore.LibSystem.ToUtf8(full);
            int fd;
            fixed (byte* p = utf8) fd = NativeCore.LibSystem.Open(p, NativeCore.LibSystem.O_RDONLY | NativeCore.LibSystem.O_CLOEXEC, 0);
            if (fd < 0) throw NativeCore.LibSystem.PosixFailure(NativeCore.LibSystem.Errno, full);
            try
            {
                NativeCore.DarwinStat st = default;
                if (NativeCore.LibSystem.FStat(fd, &st) != 0) throw NativeCore.LibSystem.PosixFailure(NativeCore.LibSystem.Errno, full);
                if ((st.Mode & NativeCore.LibSystem.S_IFMT) == NativeCore.LibSystem.S_IFDIR)
                    throw new UnauthorizedAccessException("Access to the path '" + full + "' is denied.");
                var bytes = new byte[(int)st.Size];
                int done = 0;
                fixed (byte* start = bytes)
                    while (done < bytes.Length)
                    {
                        nint n = NativeCore.LibSystem.Read(fd, start + done, (nuint)(bytes.Length - done));
                        if (n < 0)
                        {
                            int err = NativeCore.LibSystem.Errno;
                            if (err == NativeCore.LibSystem.EINTR) continue;
                            throw NativeCore.LibSystem.PosixFailure(err, full);
                        }
                        if (n == 0) break;
                        done += (int)n;
                    }
                return bytes;
            }
            finally
            {
                NativeCore.LibSystem.Close(fd);
            }
#else
            var text = NativeCore.Kernel32.Text(path);
            nint file;
            fixed (char* name = text) file = NativeCore.Kernel32.CreateFileW(name, NativeCore.Kernel32.GenericRead, NativeCore.Kernel32.ShareRead, 0, NativeCore.Kernel32.OpenExisting, NativeCore.Kernel32.AttributeNormal, 0);
            if (file == -1) throw NativeCore.Kernel32.Failure(NativeCore.StaticPathMembers.GetFullPath(path));
            try
            {
                long size;
                if (NativeCore.Kernel32.GetFileSizeEx(file, &size) == 0) throw NativeCore.Kernel32.Failure(path);
                var bytes = new byte[(int)size];
                int done = 0;
                fixed (byte* start = bytes)
                    while (done < bytes.Length)
                    {
                        uint read;
                        if (NativeCore.Kernel32.ReadFile(file, start + done, (uint)(bytes.Length - done), &read, 0) == 0) throw NativeCore.Kernel32.Failure(path);
                        if (read == 0) break;
                        done += (int)read;
                    }
                return bytes;
            }
            finally
            {
                NativeCore.Kernel32.CloseHandle(file);
            }
#endif
        }

        public static string ReadAllText(string path) => ReadAllText(path, Encoding.UTF8);

        /// <summary>The file's lines, as StreamReader.ReadLine reads them: ended by "\r\n", "\n" or "\r", the last one by the file's end (TO-DO "Self-Hosting: .NET Members the Compiler Uses").</summary>
        public static string[] ReadAllLines(string path) => Lines(ReadAllText(path));

        static string[] Lines(string text)
        {
            var lines = new List<string>();
            int start = 0;
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] != '\r' && text[i] != '\n') continue;
                lines.Add(text.Substring(start, i - start));
                if (text[i] == '\r' && i + 1 < text.Length && text[i + 1] == '\n') i++;
                start = i + 1;
            }
            if (start < text.Length) lines.Add(text.Substring(start));
            var array = lines.ToArray();
            Object.Free(lines);
            return array;
        }

        /// <summary>Each line ended by "\r\n", as UTF-8 without a byte order mark, as .NET writes them.</summary>
        public static void WriteAllLines(string path, string[] contents) => WriteAllLines(path, (IEnumerable<string>)contents);

        public static void WriteAllLines(string path, IEnumerable<string> contents)
        {
            if (contents == null) throw new ArgumentNullException(nameof(contents));
            var text = new StringBuilder();
#if UNIX
            foreach (var line in contents) text.Append(line).Append('\n');
#else
            foreach (var line in contents) text.Append(line).Append("\r\n");
#endif
            WriteAllText(path, text.ToString());
            Object.Free(text);
        }

        /// <summary>The file's text: by its byte order mark, if it has one, else in the encoding given.</summary>
        public static string ReadAllText(string path, Encoding encoding)
        {
            Validate(path, encoding);
            var bytes = ReadAllBytes(path);
            if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF) return Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
            if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE) return Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2);
            if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF) return Encoding.BigEndianUnicode.GetString(bytes, 2, bytes.Length - 2);
            return encoding.GetString(bytes);
        }

        public static void WriteAllBytes(string path, byte[] bytes)
        {
            Check(path);
            if (bytes == null) throw new ArgumentNullException(nameof(bytes));
#if UNIX
            var full = NativeCore.StaticPathMembers.GetFullPath(path);
            var utf8 = NativeCore.LibSystem.ToUtf8(full);
            int fd;
            fixed (byte* p = utf8)
                fd = NativeCore.LibSystem.Open(p, NativeCore.LibSystem.O_WRONLY | NativeCore.LibSystem.O_CREAT | NativeCore.LibSystem.O_TRUNC | NativeCore.LibSystem.O_CLOEXEC, 0x1B6);
            if (fd < 0) throw NativeCore.LibSystem.PosixFailure(NativeCore.LibSystem.Errno, full);
            try
            {
                int done = 0;
                fixed (byte* start = bytes)
                    while (done < bytes.Length)
                    {
                        nint n = NativeCore.LibSystem.Write(fd, start + done, (nuint)(bytes.Length - done));
                        if (n < 0)
                        {
                            int err = NativeCore.LibSystem.Errno;
                            if (err == NativeCore.LibSystem.EINTR) continue;
                            throw NativeCore.LibSystem.PosixFailure(err, full);
                        }
                        done += (int)n;
                    }
            }
            finally
            {
                NativeCore.LibSystem.Close(fd);
            }
#else
            var text = NativeCore.Kernel32.Text(path);
            nint file;
            fixed (char* name = text) file = NativeCore.Kernel32.CreateFileW(name, NativeCore.Kernel32.GenericWrite, NativeCore.Kernel32.ShareRead, 0, NativeCore.Kernel32.CreateAlways, NativeCore.Kernel32.AttributeNormal, 0);
            if (file == -1) throw NativeCore.Kernel32.Failure(NativeCore.StaticPathMembers.GetFullPath(path));
            try
            {
                int done = 0;
                fixed (byte* start = bytes)
                    while (done < bytes.Length)
                    {
                        uint written;
                        if (NativeCore.Kernel32.WriteFile(file, start + done, (uint)(bytes.Length - done), &written, 0) == 0) throw NativeCore.Kernel32.Failure(path);
                        done += (int)written;
                    }
            }
            finally
            {
                NativeCore.Kernel32.CloseHandle(file);
            }
#endif
        }

        /// <summary>A copy of the file, refused where the target exists (IOException).</summary>
        public static void Copy(string sourceFileName, string destFileName) => Copy(sourceFileName, destFileName, false);

        /// <summary>
        /// A copy of the file, over the target where overwrite allows it: kernel32's CopyFileW, which keeps the source's time of last
        /// writing, as .NET's copy does on Windows (TO-DO "Modules: The Core as a DLL": the compiler copies the core's DLL so), with
        /// .NET 10's checks and FileSystem.CopyFile's exceptions (TO-DO "Native C#: FileInfo, DirectoryInfo and FileSystemInfo").
        /// </summary>
        public static void Copy(string sourceFileName, string destFileName, bool overwrite)
        {
            if (sourceFileName == null) throw new ArgumentNullException(nameof(sourceFileName));
            if (sourceFileName.Length == 0) throw new ArgumentException("The value cannot be an empty string.", nameof(sourceFileName));
            if (destFileName == null) throw new ArgumentNullException(nameof(destFileName));
            if (destFileName.Length == 0) throw new ArgumentException("The value cannot be an empty string.", nameof(destFileName));
            NativeCore.FileSystemData.CopyFile(Path.GetFullPath(sourceFileName), Path.GetFullPath(destFileName), overwrite);
        }

        /// <summary>The file deleted; none there is nothing to do, as in .NET.</summary>
        public static void Delete(string path)
        {
            Check(path);
#if UNIX
            var full = NativeCore.StaticPathMembers.GetFullPath(path);
            var utf8 = NativeCore.LibSystem.ToUtf8(full);
            int res;
            fixed (byte* p = utf8) res = NativeCore.LibSystem.Unlink(p);
            if (res != 0)
            {
                int err = NativeCore.LibSystem.Errno;
                if (err != NativeCore.LibSystem.ENOENT) throw NativeCore.LibSystem.PosixFailure(err, full);
            }
#else
            var text = NativeCore.Kernel32.Text(path);
            int deleted;
            fixed (char* name = text) deleted = NativeCore.Kernel32.DeleteFileW(name);
            if (deleted == 0 && NativeCore.Kernel32.GetLastError() != 2) throw NativeCore.Kernel32.Failure(NativeCore.StaticPathMembers.GetFullPath(path));
#endif
        }

        /// <summary>The text as UTF-8 without a byte order mark, as .NET writes it.</summary>
        public static void WriteAllText(string path, string? contents) => WriteAllBytes(path, contents == null ? new byte[0] : new UTF8Encoding(false).GetBytes(contents));

        /// <summary>The encoding's preamble, then the text in it.</summary>
        public static void WriteAllText(string path, string? contents, Encoding encoding)
        {
            Validate(path, encoding);
            WriteToFile(path, false, contents, encoding);
        }

        internal static void Check(string path)
        {
            if (path == null) throw new ArgumentNullException(nameof(path));
            if (path.Length == 0) throw new ArgumentException("The value cannot be an empty string.", nameof(path));
        }
    }
}

namespace NativeCore
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Text;
    /// <summary>
    /// .NET's ReadLinesIterator of File.ReadLines (TO-DO "Native C#: Files, Directories and Paths: the Common Rest"): the lines of a
    /// StreamReader opened at once; enumerated first by itself on the thread that made it, else by a clone sharing its reader, or
    /// opening a new one where it has been read to the end or disposed; disposed, its reader closed, at the end.
    /// </summary>
    sealed class ReadLinesIterator : IEnumerable<string>, IEnumerator<string>
    {
        readonly string _path;
        readonly Encoding _encoding;
        readonly int _threadId = System.Threading.Thread.CurrentThread.ManagedThreadId;
        StreamReader? _reader;
        int _state;
        string? _current;

        public ReadLinesIterator(string path, Encoding encoding, StreamReader? reader = null)
        {
            _path = path;
            _encoding = encoding;
            _reader = reader ?? new StreamReader(path, encoding);
        }

        public string Current => _current!;

        object? System.Collections.IEnumerator.Current => Current;

        public bool MoveNext()
        {
            if (_reader == null) return false;
            _current = _reader.ReadLine();
            if (_current != null) return true;
            Dispose();
            return false;
        }

        public IEnumerator<string> GetEnumerator()
        {
            if (_state == 0 && _threadId == System.Threading.Thread.CurrentThread.ManagedThreadId)
            {
                _state = 1;
                return this;
            }
            var duplicate = new ReadLinesIterator(_path, _encoding, _reader);
            duplicate._state = 1;
            return duplicate;
        }

        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();

        public void Reset() => throw new NotSupportedException("Specified method is not supported.");

        public void Dispose()
        {
            try { _reader?.Dispose(); }
            finally
            {
                _reader = null;
                _current = null;
                _state = -1;
            }
        }
    }

    /// <summary>
    /// What .NET's FileSystem reads of a path on Windows (TO-DO "Native C#: Files, Directories and Paths: the Common Rest"): its
    /// WIN32_FILE_ATTRIBUTE_DATA, 36 bytes (the attributes, the creation, access and write times at 4, 12 and 20, the size's high and
    /// low halves at 28 and 32), which FindFirstFileW's data begins with too.
    /// </summary>
    static unsafe class FileSystemData
    {
        /// <summary>
        /// .NET's FillAttributeInfo: GetFileAttributesExW / FindFirstFileW (Windows) or lstat (macOS), filling the 36-byte attribute data.
        /// </summary>
        public static int FillAttributeInfo(string path, byte* data, bool returnErrorOnNotFound)
        {
#if UNIX
            var trimmed = StaticPathMembers.TrimEndingDirectorySeparator(path);
            var utf8 = LibSystem.ToUtf8(trimmed);
            DarwinStat st = default;
            int res;
            fixed (byte* p = utf8) res = LibSystem.LStat(p, &st);
            if (res != 0)
            {
                int err = LibSystem.Errno;
                if (!returnErrorOnNotFound && (err == LibSystem.ENOENT || err == LibSystem.ENOTDIR))
                {
                    *(int*)data = -1;
                    return 0;
                }
                return err;
            }
            WriteStatData(in st, trimmed, data);
            return 0;
#else
            int error = 0;
            var text = Kernel32.Text(StaticPathMembers.TrimEndingDirectorySeparator(path));
            fixed (char* name = text)
            {
                if (Kernel32.GetFileAttributesExW(name, 0, data) == 0)
                {
                    error = (int)Kernel32.GetLastError();
                    if (!IsPathUnreachableError(error))
                    {
                        var found = new byte[592];
                        fixed (byte* find = found)
                        {
                            var handle = Kernel32.FindFirstFileW(name, find);
                            if (handle == -1) error = (int)Kernel32.GetLastError();
                            else
                            {
                                error = 0;
                                for (int i = 0; i < 36; i++) data[i] = find[i];
                                Kernel32.FindClose(handle);
                            }
                        }
                    }
                }
            }
            if (error != 0 && !returnErrorOnNotFound && (error == 2 || error == 3 || error == 21))
            {
                *(int*)data = -1;
                return 0;
            }
            return error;
#endif
        }

#if UNIX
        static void WriteStatData(in DarwinStat st, string path, byte* data)
        {
            var fileName = StaticPathMembers.GetFileName(path);
            *(uint*)data = (uint)LibSystem.AttributesFromStat(in st, fileName);
            long birthFt = LibSystem.UnixTimeToUtcTicks(st.BirthTimeSec, st.BirthTimeNSec) - 504911232000000000L;
            long accessFt = LibSystem.UnixTimeToUtcTicks(st.ATimeSec, st.ATimeNSec) - 504911232000000000L;
            long writeFt = LibSystem.UnixTimeToUtcTicks(st.MTimeSec, st.MTimeNSec) - 504911232000000000L;
            *(long*)(data + 4) = birthFt < 0 ? 0 : birthFt;
            *(long*)(data + 12) = accessFt < 0 ? 0 : accessFt;
            *(long*)(data + 20) = writeFt < 0 ? 0 : writeFt;
            ulong size = st.Size < 0 ? 0UL : (ulong)st.Size;
            *(uint*)(data + 28) = (uint)(size >> 32);
            *(uint*)(data + 32) = (uint)size;
        }
#endif

        /// <summary>.NET's errors of a path that cannot be reached: not found, not ready, a bad name or network path, and the like.</summary>
        public static bool IsPathUnreachableError(int error) =>
            error is 2 or 3 or 6 or 21 or 53 or 64 or 65 or 67 or 87 or 123 or 161 or 206 or 1231;

        /// <summary>A file time of the data at an offset, as a long.</summary>
        public static long FileTime(byte* data, int offset) => (long)((ulong)*(uint*)(data + offset + 4) << 32 | *(uint*)(data + offset));

        /// <summary>.NET's FileSystem.FileExists: attributes read, and not a directory's.</summary>
        public static bool FileExists(string fullPath)
        {
#if UNIX
            var utf8 = LibSystem.ToUtf8(StaticPathMembers.TrimEndingDirectorySeparator(fullPath));
            DarwinStat st = default;
            fixed (byte* p = utf8)
                return LibSystem.Stat(p, &st) == 0 && (st.Mode & LibSystem.S_IFMT) != LibSystem.S_IFDIR;
#else
            var data = new byte[36];
            fixed (byte* attributes = data)
                return FillAttributeInfo(fullPath, attributes, true) == 0 && *(int*)attributes != -1 && (*(uint*)attributes & Kernel32.AttributeDirectory) == 0;
#endif
        }

        /// <summary>.NET's FileSystem.DirectoryExists, with the error of reading its attributes.</summary>
        public static bool DirectoryExists(string fullPath, out int lastError)
        {
#if UNIX
            var utf8 = LibSystem.ToUtf8(StaticPathMembers.TrimEndingDirectorySeparator(fullPath));
            DarwinStat st = default;
            int res;
            fixed (byte* p = utf8) res = LibSystem.Stat(p, &st);
            if (res != 0)
            {
                lastError = LibSystem.Errno;
                return false;
            }
            lastError = 0;
            return (st.Mode & LibSystem.S_IFMT) == LibSystem.S_IFDIR;
#else
            var data = new byte[36];
            fixed (byte* attributes = data)
            {
                lastError = FillAttributeInfo(fullPath, attributes, true);
                return lastError == 0 && *(int*)attributes != -1 && (*(uint*)attributes & Kernel32.AttributeDirectory) != 0;
            }
#endif
        }

        /// <summary>
        /// .NET's FileSystem.CreateDirectory: the directories missing above the path found from its end, made from the
        /// root down; the first failure but a directory made meanwhile thrown, a file in a directory's place too, and a root not there.
        /// </summary>
        public static void CreateDirectory(string fullPath)
        {
            if (DirectoryExists(fullPath, out _)) return;
            var stack = new List<string>();
            bool somePathExists = false;
            int length = fullPath.Length;
            if (length >= 2 && StaticPathMembers.EndsInDirectorySeparator(fullPath)) length--;
            int lengthRoot = StaticPathMembers.GetRootLength(StaticPathMembers.Span(fullPath));
            if (length > lengthRoot)
            {
                int i = length - 1;
                while (i >= lengthRoot && !somePathExists)
                {
                    var directory = fullPath.Substring(0, i + 1);
                    if (!DirectoryExists(directory, out _)) stack.Add(directory);
                    else somePathExists = true;
#if UNIX
                    while (i > lengthRoot && fullPath[i] != '/') i--;
#else
                    while (i > lengthRoot && fullPath[i] != '\\' && fullPath[i] != '/') i--;
#endif
                    i--;
                }
            }
            int count = stack.Count;
            bool made = true;
            int firstError = 0;
            string errorString = fullPath;
            while (stack.Count > 0)
            {
                var name = stack[stack.Count - 1];
                stack.RemoveAt(stack.Count - 1);
#if UNIX
                var utf8 = LibSystem.ToUtf8(name);
                fixed (byte* p = utf8) made = LibSystem.MkDir(p, 0x1FF) == 0;
                if (!made && firstError == 0)
                {
                    int currentError = LibSystem.Errno;
                    if (currentError != LibSystem.EEXIST) firstError = currentError;
                    else if (FileExists(name) || !DirectoryExists(name, out currentError) && currentError == LibSystem.EACCES)
                    {
                        firstError = currentError;
                        errorString = name;
                    }
                }
#else
                var text = Kernel32.Text(name);
                fixed (char* chars = text) made = Kernel32.CreateDirectoryW(chars, 0) != 0;
                if (!made && firstError == 0)
                {
                    int currentError = (int)Kernel32.GetLastError();
                    if (currentError != 183) firstError = currentError;
                    else if (FileExists(name) || !DirectoryExists(name, out currentError) && currentError == 5)
                    {
                        firstError = currentError;
                        errorString = name;
                    }
                }
#endif
            }
            Object.Free(stack);
            if (count == 0 && !somePathExists)
            {
                var root = StaticPathMembers.GetPathRoot(fullPath)!;
#if UNIX
                if (!DirectoryExists(root, out _)) throw LibSystem.PosixFailure(LibSystem.ENOENT, root, isDirectory: true);
#else
                if (!DirectoryExists(root, out _)) throw Kernel32.Win32Failure(3, root);
#endif
                return;
            }
#if UNIX
            if (!made && firstError != 0) throw LibSystem.PosixFailure(firstError, errorString, isDirectory: true);
#else
            if (!made && firstError != 0) throw Kernel32.Win32Failure(firstError, errorString);
#endif
        }

        /// <summary>.NET's Environment.CurrentDirectory.</summary>
        public static string CurrentDirectory()
        {
#if UNIX
            return StaticEnvironmentMembers.get_CurrentDirectory();
#else
            var buffer = new char[260];
            uint length;
            while (true)
            {
                fixed (char* chars = buffer) length = Kernel32.GetCurrentDirectoryW((uint)buffer.Length, chars);
                if (length <= buffer.Length) break;
                buffer = new char[length];
            }
            if (length == 0) throw Kernel32.Win32Failure((int)Kernel32.GetLastError());
            var directory = new string(buffer, 0, (int)length);
            return directory.IndexOf('~') >= 0 ? StaticPathMembers.TryExpandShortFileName(directory, null) : directory;
#endif
        }

        /// <summary>.NET's FileSystem.GetCreationTime and its kin: the UTC time at an offset of the path's data, 1601 where nothing is there.</summary>
        public static DateTime UtcTime(string path, int offset)
        {
            var full = StaticPathMembers.GetFullPath(path);
            var data = new byte[36];
            fixed (byte* attributes = data)
            {
                int error = FillAttributeInfo(full, attributes, false);
#if UNIX
                if (error != 0) throw LibSystem.PosixFailure(error, full);
#else
                if (error != 0) throw Kernel32.Win32Failure(error, full);
#endif
                if (*(int*)attributes == -1) return DateTime.FromFileTimeUtc(0);
                return DateTime.FromFileTimeUtc(FileTime(attributes, offset));
            }
        }

        /// <summary>
        /// .NET's DateTimeOffset of a date and its ToFileTime: a UTC date's ticks, else the local date's less its offset (DateTime's
        /// ToBinary of it as a local date gives that UTC time, below zero and past the end as .NET stores them), which must be a date.
        /// </summary>
        public static long LocalFileTime(DateTime time)
        {
            long utc;
            if (time.Kind == DateTimeKind.Utc) utc = time.Ticks;
            else
            {
                var local = time.Kind == DateTimeKind.Local ? time : DateTime.SpecifyKind(time, DateTimeKind.Local);
                long stored = local.ToBinary() & 0x3FFFFFFFFFFFFFFF;
                utc = stored >= 0x2000000000000000 ? stored - 0x4000000000000000 : stored;
                if (utc < 0 || utc > 3155378975999999999) throw new ArgumentOutOfRangeException("offset", "The UTC time represented when the offset is applied must be between year 0 and 10,000.");
            }
            return FileTimeOf(utc);
        }

        /// <summary>.NET's File.GetUtcDateTimeOffset and its ToFileTime: a local date made UTC, an Unspecified one taken as UTC.</summary>
        public static long UtcFileTime(DateTime time) => FileTimeOf(time.Kind == DateTimeKind.Local ? time.ToUniversalTime().Ticks : time.Ticks);

        static long FileTimeOf(long utcTicks)
        {
            long fileTime = utcTicks - 504911232000000000;
            if (fileTime < 0) throw new ArgumentOutOfRangeException(null, "Not a valid Win32 FileTime.");
            return fileTime;
        }

        /// <summary>
        /// .NET's FileSystem.SetFileTime: the path opened to write its attributes (a directory with FILE_FLAG_BACKUP_SEMANTICS) and the
        /// times that are not 0 set by SetFileInformationByHandle's FILE_BASIC_INFO; a drive refused.
        /// </summary>
        public static void SetFileTime(string fullPath, bool asDirectory, long creationTime, long lastAccessTime, long lastWriteTime)
        {
#if UNIX
            var utf8 = LibSystem.ToUtf8(fullPath);
            DarwinStat st = default;
            fixed (byte* p = utf8)
                if (LibSystem.Stat(p, &st) != 0) throw LibSystem.PosixFailure(LibSystem.Errno, fullPath, isDirectory: asDirectory);
            DarwinTimeVal* tv = stackalloc DarwinTimeVal[2];
            tv[0] = lastAccessTime != 0 ? LibSystem.UtcTicksToTimeVal(lastAccessTime + 504911232000000000L)
                : new DarwinTimeVal { TvSec = st.ATimeSec, TvUSec = (int)(st.ATimeNSec / 1000L) };
            tv[1] = lastWriteTime != 0 ? LibSystem.UtcTicksToTimeVal(lastWriteTime + 504911232000000000L)
                : new DarwinTimeVal { TvSec = st.MTimeSec, TvUSec = (int)(st.MTimeNSec / 1000L) };
            fixed (byte* p = utf8)
                if (LibSystem.UTimes(p, tv) != 0) throw LibSystem.PosixFailure(LibSystem.Errno, fullPath, isDirectory: asDirectory);
#else
            if (fullPath.Length == StaticPathMembers.GetRootLength(StaticPathMembers.Span(fullPath)) && fullPath[1] == ':')
                throw new ArgumentException("Path must not be a drive.", "path");
            var text = Kernel32.Text(fullPath);
            nint file;
            // FILE_WRITE_ATTRIBUTES, FILE_SHARE_READ | FILE_SHARE_WRITE | FILE_SHARE_DELETE, OPEN_EXISTING, FILE_FLAG_OPEN_REPARSE_POINT.
            fixed (char* name = text) file = Kernel32.CreateFileW(name, 0x100, 7, 0, 3, asDirectory ? 0x2200000u : 0x200000u, 0);
            if (file == -1)
            {
                int error = (int)Kernel32.GetLastError();
                if (!asDirectory && error == 3 && fullPath == System.IO.Directory.GetDirectoryRoot(fullPath)) error = 5;
                throw Kernel32.Win32Failure(error, fullPath);
            }
            try
            {
                var info = new byte[40];
                fixed (byte* basic = info)
                {
                    *(long*)basic = creationTime;
                    *(long*)(basic + 8) = lastAccessTime;
                    *(long*)(basic + 16) = lastWriteTime;
                    if (Kernel32.SetFileInformationByHandle(file, 0, basic, 40) == 0) throw Kernel32.Win32Failure((int)Kernel32.GetLastError(), fullPath);
                }
            }
            finally
            {
                Kernel32.CloseHandle(file);
            }
#endif
        }

        // What File, Directory and the infos share, as .NET's FileSystem does it, of full paths.

        /// <summary>.NET's FileSystem.SetAttributes: SetFileAttributesW (Windows) or chmod/chflags (macOS).</summary>
        public static void SetAttributes(string fullPath, FileAttributes attributes)
        {
#if UNIX
            var utf8 = LibSystem.ToUtf8(fullPath);
            DarwinStat st = default;
            fixed (byte* p = utf8)
                if (LibSystem.LStat(p, &st) != 0) throw LibSystem.PosixFailure(LibSystem.Errno, fullPath);
            uint mode = (uint)(st.Mode & 0x0FFF);
            if ((attributes & FileAttributes.ReadOnly) != 0) mode &= ~0x92u;
            else mode |= 0x80u;
            fixed (byte* p = utf8)
                if (LibSystem.ChMod(p, mode) != 0) throw LibSystem.PosixFailure(LibSystem.Errno, fullPath);
#if MACOS
            uint flags = st.Flags;
            if ((attributes & FileAttributes.Hidden) != 0) flags |= LibSystem.UF_HIDDEN;
            else flags &= ~LibSystem.UF_HIDDEN;
            if (flags != st.Flags)
                fixed (byte* p = utf8) LibSystem.ChFlags(p, flags);
#endif
#else
            var text = Kernel32.Text(fullPath);
            int set;
            fixed (char* name = text) set = Kernel32.SetFileAttributesW(name, (uint)attributes);
            if (set != 0) return;
            int error = (int)Kernel32.GetLastError();
            if (error == 87) throw new ArgumentException("Invalid File or Directory attributes value.", "attributes");
            throw Kernel32.Win32Failure(error, fullPath);
#endif
        }

        /// <summary>
        /// .NET's FileSystem.CopyFile: CopyFileW (Windows) or POSIX read/write + mode/mtime preservation (macOS).
        /// </summary>
        public static void CopyFile(string sourceFullPath, string destFullPath, bool overwrite)
        {
#if UNIX
            var srcUtf8 = LibSystem.ToUtf8(sourceFullPath);
            int srcFd;
            fixed (byte* p = srcUtf8) srcFd = LibSystem.Open(p, LibSystem.O_RDONLY | LibSystem.O_CLOEXEC, 0);
            if (srcFd < 0) throw LibSystem.PosixFailure(LibSystem.Errno, sourceFullPath);
            try
            {
                DarwinStat st = default;
                if (LibSystem.FStat(srcFd, &st) != 0) throw LibSystem.PosixFailure(LibSystem.Errno, sourceFullPath);
                if ((st.Mode & LibSystem.S_IFMT) == LibSystem.S_IFDIR)
                    throw new UnauthorizedAccessException("Access to the path '" + sourceFullPath + "' is denied.");
                var dstUtf8 = LibSystem.ToUtf8(destFullPath);
                int dstFlags = LibSystem.O_WRONLY | LibSystem.O_CREAT | LibSystem.O_CLOEXEC | (overwrite ? LibSystem.O_TRUNC : LibSystem.O_EXCL);
                int dstFd;
                fixed (byte* p = dstUtf8) dstFd = LibSystem.Open(p, dstFlags, (uint)(st.Mode & 0x0FFF));
                if (dstFd < 0)
                {
                    int err = LibSystem.Errno;
                    if (err == LibSystem.EISDIR) throw new IOException("The target file '" + destFullPath + "' is a directory, not a file.", err);
                    throw LibSystem.PosixFailure(err, destFullPath);
                }
                try
                {
                    var buffer = new byte[65536];
                    fixed (byte* buf = buffer)
                    {
                        while (true)
                        {
                            nint read = LibSystem.Read(srcFd, buf, (nuint)buffer.Length);
                            if (read < 0)
                            {
                                int err = LibSystem.Errno;
                                if (err == LibSystem.EINTR) continue;
                                throw LibSystem.PosixFailure(err, sourceFullPath);
                            }
                            if (read == 0) break;
                            nint done = 0;
                            while (done < read)
                            {
                                nint written = LibSystem.Write(dstFd, buf + done, (nuint)(read - done));
                                if (written < 0)
                                {
                                    int err = LibSystem.Errno;
                                    if (err == LibSystem.EINTR) continue;
                                    throw LibSystem.PosixFailure(err, destFullPath);
                                }
                                done += written;
                            }
                        }
                    }
                    LibSystem.FChMod(dstFd, (uint)(st.Mode & 0x0FFF));
                    DarwinTimeVal* tv = stackalloc DarwinTimeVal[2];
                    tv[0] = new DarwinTimeVal { TvSec = st.ATimeSec, TvUSec = (int)(st.ATimeNSec / 1000L) };
                    tv[1] = new DarwinTimeVal { TvSec = st.MTimeSec, TvUSec = (int)(st.MTimeNSec / 1000L) };
                    LibSystem.FUTimes(dstFd, tv);
                }
                finally
                {
                    LibSystem.Close(dstFd);
                }
            }
            finally
            {
                LibSystem.Close(srcFd);
            }
#else
            var (source, target) = (Kernel32.Text(sourceFullPath), Kernel32.Text(destFullPath));
            int copied;
            fixed (char* from = source)
            fixed (char* to = target)
                copied = Kernel32.CopyFileW(from, to, overwrite ? 0 : 1);
            if (copied != 0) return;
            int errorCode = (int)Kernel32.GetLastError();
            string fileName = destFullPath;
            if (errorCode != 80)
            {
                nint handle;
                fixed (char* from = source) handle = Kernel32.CreateFileW(from, Kernel32.GenericRead, Kernel32.ShareRead, 0, Kernel32.OpenExisting, 0, 0);
                if (handle == -1) fileName = sourceFullPath;
                else Kernel32.CloseHandle(handle);
                if (errorCode == 5 && DirectoryExists(destFullPath, out _)) throw new IOException("The target file '" + destFullPath + "' is a directory, not a file.", 5);
            }
            throw Kernel32.Win32Failure(errorCode, fileName);
#endif
        }

        /// <summary>.NET's FileSystem.MoveFile: MoveFileExW (Windows) or rename with EXDEV copy+unlink fallback (macOS).</summary>
        public static void MoveFile(string sourceFullPath, string destFullPath, bool overwrite)
        {
#if UNIX
            if (!overwrite && FileExists(destFullPath))
                throw LibSystem.PosixFailure(LibSystem.EEXIST, destFullPath);
            var srcUtf8 = LibSystem.ToUtf8(sourceFullPath);
            var dstUtf8 = LibSystem.ToUtf8(destFullPath);
            int res;
            fixed (byte* s = srcUtf8)
            fixed (byte* d = dstUtf8)
                res = LibSystem.Rename(s, d);
            if (res == 0) return;
            int err = LibSystem.Errno;
            if (err == LibSystem.EXDEV)
            {
                CopyFile(sourceFullPath, destFullPath, overwrite);
                fixed (byte* s = srcUtf8) LibSystem.Unlink(s);
                return;
            }
            throw LibSystem.PosixFailure(err, destFullPath);
#else
            var (from, to) = (Kernel32.Text(sourceFullPath), Kernel32.Text(destFullPath));
            int moved;
            fixed (char* f = from)
            fixed (char* t = to)
                moved = Kernel32.MoveFileExW(f, t, overwrite ? 3u : 2u);
            if (moved == 0) throw Kernel32.Win32Failure((int)Kernel32.GetLastError(), "");
#endif
        }

        /// <summary>
        /// .NET's FileSystem.MoveDirectory: the same path refused but for a change of its name's case, then rename/MoveFileExW.
        /// </summary>
        public static void MoveDirectory(string sourceFullPath, string destFullPath)
        {
            var sourceTrimmed = StaticPathMembers.TrimEndingDirectorySeparator(sourceFullPath);
            var destinationTrimmed = StaticPathMembers.TrimEndingDirectorySeparator(destFullPath);
            if (string.Equals(sourceTrimmed, destinationTrimmed, StringComparison.OrdinalIgnoreCase) && StaticPathMembers.GetFileName(sourceTrimmed) == StaticPathMembers.GetFileName(destinationTrimmed))
                throw new IOException("Source and destination path must be different.");
#if UNIX
            var srcUtf8 = LibSystem.ToUtf8(sourceFullPath);
            var dstUtf8 = LibSystem.ToUtf8(destFullPath);
            int res;
            fixed (byte* s = srcUtf8)
            fixed (byte* d = dstUtf8)
                res = LibSystem.Rename(s, d);
            if (res == 0) return;
            int err = LibSystem.Errno;
            if (err == LibSystem.ENOENT) throw LibSystem.PosixFailure(err, sourceFullPath, isDirectory: true);
            if (err == LibSystem.EEXIST || err == LibSystem.ENOTEMPTY) throw LibSystem.PosixFailure(err, destFullPath, isDirectory: true);
            throw LibSystem.PosixFailure(err, sourceFullPath, isDirectory: true);
#else
            if (!string.Equals(StaticPathMembers.GetPathRoot(sourceTrimmed), StaticPathMembers.GetPathRoot(destinationTrimmed), StringComparison.OrdinalIgnoreCase))
                throw new IOException("Source and destination path must have identical roots. Move will not work across volumes.");
            var (from, to) = (Kernel32.Text(sourceFullPath), Kernel32.Text(destFullPath));
            int moved;
            fixed (char* f = from)
            fixed (char* t = to)
                moved = Kernel32.MoveFileExW(f, t, 2);
            if (moved != 0) return;
            int error = (int)Kernel32.GetLastError();
            if (error == 2) throw Kernel32.Win32Failure(3, sourceFullPath);
            if (error == 183) throw Kernel32.Win32Failure(183, destFullPath);
            if (error == 5) throw new IOException("Access to the path '" + sourceFullPath + "' is denied.", unchecked((int)0x80070005));
            throw Kernel32.Win32Failure(error, "");
#endif
        }

        /// <summary>
        /// .NET's FileSystem.RemoveDirectory: the directory removed; recursively unless it is a symlink.
        /// </summary>
        public static void RemoveDirectory(string fullPath, bool recursive)
        {
#if UNIX
            var trimmed = StaticPathMembers.TrimEndingDirectorySeparator(fullPath);
            var utf8 = LibSystem.ToUtf8(trimmed);
            DarwinStat st = default;
            fixed (byte* p = utf8)
                if (LibSystem.LStat(p, &st) != 0) throw LibSystem.PosixFailure(LibSystem.Errno, fullPath, isDirectory: true);
            if ((st.Mode & LibSystem.S_IFMT) == LibSystem.S_IFLNK)
            {
                fixed (byte* p = utf8)
                    if (LibSystem.Unlink(p) != 0) throw LibSystem.PosixFailure(LibSystem.Errno, fullPath, isDirectory: true);
                return;
            }
            if (recursive) RemoveDirectoryRecursiveMac(trimmed);
            fixed (byte* p = utf8)
                if (LibSystem.RmDir(p) != 0) throw LibSystem.PosixFailure(LibSystem.Errno, fullPath, isDirectory: true);
#else
            if (!recursive)
            {
                RemoveDirectoryInternal(fullPath, true, false);
                return;
            }
            var found = new byte[592];
            fixed (byte* data = found)
            {
                // FindFirstFileW of the path: access denied passed over, as .NET's, for the recursion to meet if it matters.
                var text = Kernel32.Text(StaticPathMembers.TrimEndingDirectorySeparator(fullPath));
                nint handle;
                fixed (char* name = text) handle = Kernel32.FindFirstFileW(name, data);
                if (handle == -1)
                {
                    int errorCode = (int)Kernel32.GetLastError();
                    if (errorCode == 2) errorCode = 3;
                    if (errorCode != 5) throw Kernel32.Win32Failure(errorCode, fullPath);
                }
                else Kernel32.FindClose(handle);
                if (IsNameSurrogateReparsePoint(data))
                {
                    RemoveDirectoryInternal(fullPath, true, false);
                    return;
                }
            }
            RemoveDirectoryRecursive(StaticPathMembers.EnsureExtendedPrefix(fullPath), true);
#endif
        }

#if UNIX
        static void RemoveDirectoryRecursiveMac(string fullPath)
        {
            var utf8 = LibSystem.ToUtf8(fullPath);
            nint dir;
            fixed (byte* p = utf8) dir = LibSystem.OpenDir(p);
            if (dir == 0) throw LibSystem.PosixFailure(LibSystem.Errno, fullPath, isDirectory: true);
            Exception? exception = null;
            try
            {
                while (true)
                {
                    byte* entry = LibSystem.ReadDir(dir);
                    if (entry == null) break;
                    var name = LibSystem.ReadDirEntryName(entry);
                    if (name == "." || name == "..") continue;
                    var child = StaticPathMembers.Combine(fullPath, name);
                    var childUtf8 = LibSystem.ToUtf8(child);
                    DarwinStat st = default;
                    int statRes;
                    fixed (byte* cp = childUtf8) statRes = LibSystem.LStat(cp, &st);
                    if (statRes != 0) continue;
                    if ((st.Mode & LibSystem.S_IFMT) == LibSystem.S_IFDIR)
                    {
                        try
                        {
                            RemoveDirectoryRecursiveMac(child);
                            fixed (byte* cp = childUtf8)
                                if (LibSystem.RmDir(cp) != 0 && exception == null)
                                    exception = LibSystem.PosixFailure(LibSystem.Errno, child, isDirectory: true);
                        }
                        catch (Exception e)
                        {
                            if (exception == null) exception = ExceptionLifetime.Acquire(e);
                        }
                    }
                    else
                    {
                        fixed (byte* cp = childUtf8)
                            if (LibSystem.Unlink(cp) != 0 && exception == null)
                            {
                                int err = LibSystem.Errno;
                                if (err != LibSystem.ENOENT) exception = LibSystem.PosixFailure(err, child);
                            }
                    }
                }
            }
            finally
            {
                LibSystem.CloseDir(dir);
            }
            if (exception != null) throw exception;
        }
#else
        /// <summary>A reparse point whose tag is a name surrogate (a symbolic link, a mount point): WIN32_FIND_DATAW's attributes and dwReserved0.</summary>
        static bool IsNameSurrogateReparsePoint(byte* data) => (*(uint*)data & 0x400) != 0 && (*(uint*)(data + 36) & 0x20000000) != 0;

        /// <summary>
        /// .NET's RemoveDirectoryRecursive: each file deleted (one gone passed over), each directory removed so, a link removed
        /// without following it (a mount point unmounted first); the first failure, of the entry's name, thrown once all are tried.
        /// </summary>
        static void RemoveDirectoryRecursive(string fullPath, bool topLevel)
        {
            Exception? exception = null;
            var found = new byte[592];
            int lastError;
            fixed (byte* data = found)
            {
                var search = Kernel32.Text(StaticPathMembers.Join(fullPath, "*"));
                nint handle;
                fixed (char* name = search) handle = Kernel32.FindFirstFileW(name, data);
                if (handle == -1) throw Kernel32.Failure(fullPath);
                try
                {
                    do
                    {
                        var fileName = Kernel32.FromZeroTerminated((char*)(data + 44));
                        if ((*(uint*)data & Kernel32.AttributeDirectory) == 0)
                        {
                            var file = Kernel32.Text(StaticPathMembers.Combine(fullPath, fileName));
                            int deleted;
                            fixed (char* name = file) deleted = Kernel32.DeleteFileW(name);
                            if (deleted == 0 && exception == null)
                            {
                                int errorCode = (int)Kernel32.GetLastError();
                                if (errorCode != 2) exception = Kernel32.Win32Failure(errorCode, fileName);
                            }
                        }
                        else
                        {
                            if (fileName == "." || fileName == "..") continue;
                            if (!IsNameSurrogateReparsePoint(data))
                            {
                                try
                                {
                                    RemoveDirectoryRecursive(StaticPathMembers.Combine(fullPath, fileName), false);
                                }
                                catch (Exception e)
                                {
                                    if (exception == null) exception = ExceptionLifetime.Acquire(e);
                                }
                            }
                            else
                            {
                                if (*(uint*)(data + 36) == 0xA0000003)
                                {
                                    var mountPoint = Kernel32.Text(StaticPathMembers.Join(fullPath, fileName, "\\"));
                                    int unmounted;
                                    fixed (char* name = mountPoint) unmounted = Kernel32.DeleteVolumeMountPointW(name);
                                    if (unmounted == 0 && exception == null)
                                    {
                                        int errorCode = (int)Kernel32.GetLastError();
                                        if (errorCode != 0 && errorCode != 3) exception = Kernel32.Win32Failure(errorCode, fileName);
                                    }
                                }
                                var directory = Kernel32.Text(StaticPathMembers.Combine(fullPath, fileName));
                                int removed;
                                fixed (char* name = directory) removed = Kernel32.RemoveDirectoryW(name);
                                if (removed == 0 && exception == null)
                                {
                                    int errorCode = (int)Kernel32.GetLastError();
                                    if (errorCode != 3) exception = Kernel32.Win32Failure(errorCode, fileName);
                                }
                            }
                        }
                    }
                    while (Kernel32.FindNextFileW(handle, data) != 0);
                    lastError = (int)Kernel32.GetLastError();
                }
                finally
                {
                    Kernel32.FindClose(handle);
                }
            }
            if (exception != null) throw exception;
            // ERROR_NO_MORE_FILES ends the entries.
            if (lastError != 0 && lastError != 18) throw Kernel32.Win32Failure(lastError, fullPath);
            // Every entry removed, the directory itself may still be not empty: a deleted file stays until its handles are closed.
            RemoveDirectoryInternal(fullPath, topLevel, true);
        }

        /// <summary>
        /// .NET's RemoveDirectoryInternal: RemoveDirectoryW; not found is the top level's DirectoryNotFoundException only, not empty
        /// passed over where allowed, access denied .NET's IOException.
        /// </summary>
        static void RemoveDirectoryInternal(string fullPath, bool topLevel, bool allowDirectoryNotEmpty)
        {
            var text = Kernel32.Text(fullPath);
            int removed;
            fixed (char* name = text) removed = Kernel32.RemoveDirectoryW(name);
            if (removed != 0) return;
            int errorCode = (int)Kernel32.GetLastError();
            if (errorCode == 2) errorCode = 3;
            if (errorCode == 3 && !topLevel) return;
            if (errorCode == 145 && allowDirectoryNotEmpty) return;
            if (errorCode == 5) throw new IOException("Access to the path '" + fullPath + "' is denied.");
            throw Kernel32.Win32Failure(errorCode, fullPath);
        }
#endif
    }

    static unsafe class StaticPathMembers
    {
#if UNIX
        const char DirSep = '/';
        public static char get_DirectorySeparatorChar() => '/';
        public static char get_AltDirectorySeparatorChar() => '/';
        public static char get_VolumeSeparatorChar() => '/';
        public static char get_PathSeparator() => ':';

        /// <summary>.NET's on macOS/Unix: only NUL is invalid in a path, a new array each time.</summary>
        public static char[] GetInvalidPathChars() => new char[] { '\0' };

        /// <summary>.NET's on macOS/Unix: NUL and '/' are invalid in a file name, a new array each time.</summary>
        public static char[] GetInvalidFileNameChars() => new char[] { '\0', '/' };
#else
        const char DirSep = '\\';
        // The separators, .NET's static fields on Windows, by the convention of properties (TO-DO "M6: Binder: .NET Members III").
        public static char get_DirectorySeparatorChar() => '\\';
        public static char get_AltDirectorySeparatorChar() => '/';
        public static char get_VolumeSeparatorChar() => ':';
        public static char get_PathSeparator() => ';';

        /// <summary>.NET's on Windows: the characters no path may hold, a new array each time.</summary>
        public static char[] GetInvalidPathChars() => new char[] { '|', '\0', (char)1, (char)2, (char)3, (char)4, (char)5, (char)6, (char)7, (char)8, (char)9, (char)10, (char)11, (char)12, (char)13, (char)14, (char)15, (char)16, (char)17, (char)18, (char)19, (char)20, (char)21, (char)22, (char)23, (char)24, (char)25, (char)26, (char)27, (char)28, (char)29, (char)30, (char)31 };

        /// <summary>.NET's on Windows: the characters no file name may hold, a new array each time.</summary>
        public static char[] GetInvalidFileNameChars() => new char[] { '\"', '<', '>', '|', '\0', (char)1, (char)2, (char)3, (char)4, (char)5, (char)6, (char)7, (char)8, (char)9, (char)10, (char)11, (char)12, (char)13, (char)14, (char)15, (char)16, (char)17, (char)18, (char)19, (char)20, (char)21, (char)22, (char)23, (char)24, (char)25, (char)26, (char)27, (char)28, (char)29, (char)30, (char)31, ':', '*', '?', '\\', '/' };
#endif

        /// <summary>
        /// .NET's: the path made full by Windows' GetFullPathNameW, its short (8.3) names made long where it has a ~ (PathHelper.Normalize);
        /// an extended path (\\?\) as it is (TO-DO "Native C#: Files, Directories and Paths: the Common Rest").
        /// </summary>
        public static string GetFullPath(string path)
        {
            if (path == null) throw new ArgumentNullException(nameof(path));
            if (IsEffectivelyEmpty(Span(path))) throw new ArgumentException("The path is empty.", nameof(path));
            if (path.IndexOf('\0') >= 0) throw new ArgumentException("Null character in path.", nameof(path));
            return GetFullPathInternal(path);
        }

        /// <summary>.NET's GetFullPathInternal: relative paths joined to CurrentDirectory and relative segments collapsed (macOS) or Windows' GetFullPathNameW.</summary>
        static string GetFullPathInternal(string path)
        {
#if UNIX
            string rooted = path.Length > 0 && path[0] == '/' ? path : Join(FileSystemData.CurrentDirectory(), path);
            return RemoveRelativeSegments(rooted, 1);
#else
            if (IsExtended(Span(path))) return path;
            var full = FullPathName(path);
            if (full.IndexOf('~') >= 0) return TryExpandShortFileName(full, path);
            return full == path ? path : full;
#endif
        }

        /// <summary>
        /// .NET's GetFullPath of a path and a base (TO-DO "Native C#: The Surface Report's Rest").
        /// </summary>
        public static string GetFullPath(string path, string basePath)
        {
            if (path == null) throw new ArgumentNullException(nameof(path));
            if (basePath == null) throw new ArgumentNullException(nameof(basePath));
            if (!IsPathFullyQualified(basePath)) throw new ArgumentException("Basepath argument is not fully qualified.", nameof(basePath));
            if (basePath.IndexOf('\0') >= 0 || path.IndexOf('\0') >= 0) throw new ArgumentException("Null character in path.");
            if (IsPathFullyQualified(path)) return GetFullPathInternal(path);
            if (IsEffectivelyEmpty(Span(path))) return basePath;
#if UNIX
            return RemoveRelativeSegments(Join(basePath, path), 1);
#else
            int length = path.Length;
            string combinedPath;
            if (length >= 1 && IsSeparator(path[0])) combinedPath = Join(GetPathRoot(Span(basePath)), Span(path).Slice(1));
            else if (length >= 2 && IsValidDriveChar(path[0]) && path[1] == ':')
            {
                if (GetVolumeName(Span(path)).ToString().Equals(GetVolumeName(Span(basePath)).ToString(), StringComparison.OrdinalIgnoreCase))
                    combinedPath = Join(Span(basePath), Span(path).Slice(2));
                else if (!IsDevice(Span(basePath))) combinedPath = path.Insert(2, "\\");
                else if (length == 2) combinedPath = JoinInternal(Span(basePath).Slice(0, 4), Span(path), Span("\\"), ReadOnlySpan<char>.Empty);
                else combinedPath = JoinInternal(Span(basePath).Slice(0, 4), Span(path).Slice(0, 2), Span("\\"), Span(path).Slice(2));
            }
            else combinedPath = JoinInternal(Span(basePath), Span(path), ReadOnlySpan<char>.Empty, ReadOnlySpan<char>.Empty);
            return IsDevice(Span(combinedPath)) ? RemoveRelativeSegments(combinedPath, GetRootLength(Span(combinedPath))) : GetFullPathInternal(combinedPath);
#endif
        }

        /// <summary>.NET's JoinInternal: the parts joined, a separator between two where neither has one.</summary>
        static string JoinInternal(ReadOnlySpan<char> first, ReadOnlySpan<char> second, ReadOnlySpan<char> third, ReadOnlySpan<char> fourth)
        {
            var builder = new StringBuilder();
            builder.Append(first.ToString());
            if (!IsSeparator(first[first.Length - 1]) && !IsSeparator(second[0])) builder.Append(DirSep);
            builder.Append(second.ToString());
            if (third.Length > 0)
            {
                if (!IsSeparator(second[second.Length - 1]) && !IsSeparator(third[0])) builder.Append(DirSep);
                builder.Append(third.ToString());
            }
            if (fourth.Length > 0)
            {
                if (!IsSeparator(third[third.Length - 1]) && !IsSeparator(fourth[0])) builder.Append(DirSep);
                builder.Append(fourth.ToString());
            }
            var joined = builder.ToString();
            Object.Free(builder);
            return joined;
        }

#if !UNIX
        /// <summary>.NET's GetVolumeName: a path's root without its separator, past a device's or a UNC prefix.</summary>
        static ReadOnlySpan<char> GetVolumeName(ReadOnlySpan<char> path)
        {
            var root = GetPathRoot(path);
            if (root.Length == 0) return root;
            int startOffset = GetUncRootLength(path);
            if (startOffset == -1) startOffset = IsDevice(path) ? 4 : 0;
            var pathToTrim = root.Slice(startOffset);
            return EndsInDirectorySeparator(pathToTrim) ? pathToTrim.Slice(0, pathToTrim.Length - 1) : pathToTrim;
        }

        /// <summary>.NET's GetUncRootLength: 2 past \\, 8 past \\?\UNC\, else -1; a device path of 8 chars throws as .NET's slice of it does.</summary>
        static int GetUncRootLength(ReadOnlySpan<char> path)
        {
            bool isDevice = IsDevice(path);
            if (!isDevice && path.Slice(0, 2).ToString() == "\\\\") return 2;
            if (isDevice && path.Length >= 8 && (path.Slice(0, 8).ToString() == "\\\\?\\UNC\\" || path.Slice(5, 4).ToString() == "UNC\\")) return 8;
            return -1;
        }
#endif

        /// <summary>.NET's PathInternal.RemoveRelativeSegments: "\\", "\.\" and "\..\" past the root removed, / made \; the path itself where nothing changes.</summary>
        static string RemoveRelativeSegments(string path, int rootLength)
        {
            var builder = new StringBuilder();
            bool flippedSeparator = false;
            int skip = rootLength;
            if (IsSeparator(path[skip - 1])) skip--;
            if (skip > 0) builder.Append(path, 0, skip);
            for (int i = skip; i < path.Length; i++)
            {
                char c = path[i];
                if (IsSeparator(c) && i + 1 < path.Length)
                {
                    if (IsSeparator(path[i + 1])) continue;
                    if ((i + 2 == path.Length || IsSeparator(path[i + 2])) && path[i + 1] == '.')
                    {
                        i++;
                        continue;
                    }
                    if (i + 2 < path.Length && (i + 3 == path.Length || IsSeparator(path[i + 3])) && path[i + 1] == '.' && path[i + 2] == '.')
                    {
                        int s;
                        for (s = builder.Length - 1; s >= skip; s--)
                        {
                            if (IsSeparator(builder[s]))
                            {
                                builder.Length = i + 3 >= path.Length && s == skip ? s + 1 : s;
                                break;
                            }
                        }
                        if (s < skip) builder.Length = skip;
                        i += 2;
                        continue;
                    }
                }
#if !UNIX
                if (c == '/')
                {
                    c = '\\';
                    flippedSeparator = true;
                }
#endif
                builder.Append(c);
            }
            string result = path;
            if (flippedSeparator || builder.Length != path.Length)
            {
                if (skip != rootLength && builder.Length < rootLength) builder.Append(path[rootLength - 1]);
                result = builder.ToString();
            }
            Object.Free(builder);
            return result;
        }

#if UNIX
        internal static string EnsureExtendedPrefixIfNeeded(string path) => path;
        internal static string EnsureExtendedPrefix(string path) => path;
        internal static bool IsExtendedPath(string path) => false;
        internal static string TryExpandShortFileName(string full, string? originalPath) => full;
        internal static int RootLength(string path) => path.Length >= 1 && path[0] == '/' ? 1 : 0;
        static bool IsSeparator(char c) => c == '/';
        internal static ReadOnlySpan<char> Span(string? text) => NativeCoreMemoryExtensions.AsSpan(text);
        internal static int GetRootLength(ReadOnlySpan<char> path) => path.Length >= 1 && path[0] == '/' ? 1 : 0;
        internal static bool IsEffectivelyEmpty(ReadOnlySpan<char> path) => path.Length == 0;
        static bool IsPartiallyQualified(ReadOnlySpan<char> path) => path.Length == 0 || path[0] != '/';
        internal static bool IsRoot(ReadOnlySpan<char> path) => path.Length == 1 && path[0] == '/';
        static string NormalizeDirectorySeparators(string path)
        {
            if (string.IsNullOrEmpty(path)) return path;
            bool normalized = true;
            for (int i = 0; i < path.Length - 1; i++)
                if (path[i] == '/' && path[i + 1] == '/') { normalized = false; break; }
            if (normalized) return path;
            var builder = new StringBuilder();
            for (int i = 0; i < path.Length; i++)
            {
                if (path[i] == '/' && i + 1 < path.Length && path[i + 1] == '/') continue;
                builder.Append(path[i]);
            }
            var result = builder.ToString();
            Object.Free(builder);
            return result;
        }
        public static bool IsPathRooted(string? path) => path != null && path.Length >= 1 && path[0] == '/';
        public static bool IsPathRooted(ReadOnlySpan<char> path) => path.Length >= 1 && path[0] == '/';
#else
        /// <summary>.NET's PathInternal.EnsureExtendedPrefixIfNeeded: \\?\ (or \\?\UNC\) before a full path of 260 chars or more, or one ending in a period or a space.</summary>
        internal static string EnsureExtendedPrefixIfNeeded(string path)
        {
            if (path.Length < 260 && (path.Length == 0 || path[path.Length - 1] != ' ' && path[path.Length - 1] != '.')) return path;
            if (IsPartiallyQualified(Span(path)) || IsDevice(Span(path))) return path;
            if (path.StartsWith("\\\\", StringComparison.OrdinalIgnoreCase)) return path.Insert(2, "?\\UNC\\");
            return "\\\\?\\" + path;
        }

        /// <summary>.NET's PathInternal.EnsureExtendedPrefix: \\?\ (or \\?\UNC\) before a full path that is not a device's.</summary>
        internal static string EnsureExtendedPrefix(string path)
        {
            if (IsPartiallyQualified(Span(path)) || IsDevice(Span(path))) return path;
            if (path.StartsWith("\\\\", StringComparison.OrdinalIgnoreCase)) return path.Insert(2, "?\\UNC\\");
            return "\\\\?\\" + path;
        }

        internal static bool IsExtendedPath(string path) => IsExtended(Span(path));

        /// <summary>Windows' GetFullPathNameW of a path, .NET's exception where it fails (PathHelper.GetFullPathName).</summary>
        static string FullPathName(string path)
        {
            var text = Kernel32.Text(path);
            var buffer = new char[260];
            uint length;
            while (true)
            {
                fixed (char* name = text)
                fixed (char* full = buffer)
                    length = Kernel32.GetFullPathNameW(name, (uint)buffer.Length, full, 0);
                if (length <= buffer.Length) break;
                buffer = new char[length];
            }
            if (length == 0)
            {
                int error = (int)Kernel32.GetLastError();
                throw Kernel32.Win32Failure(error == 0 ? 161 : error, path);
            }
            return new string(buffer, 0, (int)length);
        }

        /// <summary>
        /// A full path's short names made long, as .NET's PathHelper.TryExpandShortFileName: Windows' GetLongPathNameW of it with the
        /// extended prefix, or of the longest part of it that exists, the rest put back; the path as it is where none can be.
        /// </summary>
        internal static string TryExpandShortFileName(string full, string? originalPath)
        {
            int rootLength = GetRootLength(Span(full));
            bool isDosUnc = false, wasDotDevice = false;
            int rootDifference = 0;
            string prefixed;
            if (IsDevice(Span(full)))
            {
                prefixed = full;
                if (full[2] == '.')
                {
                    wasDotDevice = true;
                    prefixed = full.Substring(0, 2) + "?" + full.Substring(3);
                }
            }
            else
            {
                isDosUnc = full.Length > 1 && full[0] == '\\' && full[1] == '\\';
                prefixed = isDosUnc ? "\\\\?\\UNC\\" + full.Substring(2) : "\\\\?\\" + full;
                rootDifference = isDosUnc ? 6 : 4;
            }
            rootLength += rootDifference;
            int inputLength = prefixed.Length;
            var input = Kernel32.Text(prefixed);
            var output = new char[260];
            int foundIndex = inputLength - 1;
            string? found = null;
            while (found == null)
            {
                uint result;
                fixed (char* name = input)
                fixed (char* buffer = output)
                    result = Kernel32.GetLongPathNameW(name, buffer, (uint)output.Length);
                uint error = result == 0 ? Kernel32.GetLastError() : 0;
                // The zero put in for a shorter path, the separator again.
                if (input[foundIndex] == '\0') input[foundIndex] = '\\';
                if (result == 0)
                {
                    if (error != 2 && error != 3) break;
                    foundIndex--;
                    for (; foundIndex > rootLength && input[foundIndex] != '\\'; foundIndex--) { }
                    if (foundIndex == rootLength) break;
                    input[foundIndex] = '\0';
                }
                else if (result > output.Length) output = new char[result];
                else
                {
                    found = new string(output, 0, (int)result);
                    if (foundIndex < inputLength - 1) found += new string(input, foundIndex, inputLength - foundIndex);
                }
            }
            var chars = found != null ? found.ToCharArray() : new string(input, 0, inputLength).ToCharArray();
            if (wasDotDevice) chars[2] = '.';
            if (isDosUnc) chars[6] = '\\';
            var expanded = new string(chars, rootDifference, chars.Length - rootDifference);
            return originalPath != null && expanded == originalPath ? originalPath : expanded;
        }

        /// <summary>The length of a path's root: a drive's (C: or C:\), a UNC share's (\\server\share\), or a separator; 0 for a relative path.</summary>
        internal static int RootLength(string path)
        {
            if (path.Length >= 2 && path[1] == ':') return path.Length >= 3 && IsSeparator(path[2]) ? 3 : 2;
            if (path.Length >= 2 && IsSeparator(path[0]) && IsSeparator(path[1]))
            {
                // \\server\share\: two separators past the start.
                int i = 2, separators = 0;
                for (; i < path.Length; i++)
                    if (IsSeparator(path[i]) && ++separators == 2) return i + 1;
                return i;
            }
            return path.Length >= 1 && IsSeparator(path[0]) ? 1 : 0;
        }

        static bool IsSeparator(char c) => c == '\\' || c == '/';

        /// <summary>A string's chars as the core's span: in this namespace C# would find .NET's MemoryExtensions.AsSpan first.</summary>
        internal static ReadOnlySpan<char> Span(string? text) => NativeCoreMemoryExtensions.AsSpan(text);

        // .NET's PathInternal on Windows (TO-DO "Native C#: Files, Directories and Paths: the Common Rest"): roots, device paths (\\.\, \\?\,
        // \\?\UNC\), drives, and what is effectively empty, which Path's members below are made of as .NET's are.
        static bool IsValidDriveChar(char value) => (uint)((value | 0x20) - 'a') <= (uint)('z' - 'a');

        static bool IsExtended(ReadOnlySpan<char> path) => path.Length >= 4 && path[0] == '\\' && (path[1] == '\\' || path[1] == '?') && path[2] == '?' && path[3] == '\\';

        static bool IsDevice(ReadOnlySpan<char> path) =>
            IsExtended(path) || path.Length >= 4 && IsSeparator(path[0]) && IsSeparator(path[1]) && (path[2] == '.' || path[2] == '?') && IsSeparator(path[3]);

        static bool IsDeviceUnc(ReadOnlySpan<char> path) => path.Length >= 8 && IsDevice(path) && IsSeparator(path[7]) && path[4] == 'U' && path[5] == 'N' && path[6] == 'C';

        /// <summary>.NET's length of a path's root: a device's prefix and name, a UNC share's server and share, a separator, or a drive and its separator.</summary>
        internal static int GetRootLength(ReadOnlySpan<char> path)
        {
            int pathLength = path.Length, i = 0;
            bool deviceSyntax = IsDevice(path);
            bool deviceUnc = deviceSyntax && IsDeviceUnc(path);
            if ((!deviceSyntax || deviceUnc) && pathLength > 0 && IsSeparator(path[0]))
            {
                if (deviceUnc || pathLength > 1 && IsSeparator(path[1]))
                {
                    // \\server\share or \\?\UNC\server\share: past two separators at most after the prefix.
                    i = deviceUnc ? 8 : 2;
                    int n = 2;
                    while (i < pathLength && (!IsSeparator(path[i]) || --n > 0)) i++;
                }
                else i = 1;
            }
            else if (deviceSyntax)
            {
                i = 4;
                while (i < pathLength && !IsSeparator(path[i])) i++;
                if (i < pathLength && i > 4 && IsSeparator(path[i])) i++;
            }
            else if (pathLength >= 2 && path[1] == ':' && IsValidDriveChar(path[0]))
            {
                i = 2;
                if (pathLength > 2 && IsSeparator(path[2])) i++;
            }
            return i;
        }

        internal static bool IsEffectivelyEmpty(ReadOnlySpan<char> path)
        {
            for (int i = 0; i < path.Length; i++)
                if (path[i] != ' ') return false;
            return true;
        }

        static bool IsPartiallyQualified(ReadOnlySpan<char> path)
        {
            if (path.Length < 2) return true;
            if (IsSeparator(path[0])) return !(path[1] == '?' || IsSeparator(path[1]));
            return !(path.Length >= 3 && path[1] == ':' && IsSeparator(path[2]) && IsValidDriveChar(path[0]));
        }

        internal static bool IsRoot(ReadOnlySpan<char> path) => path.Length == GetRootLength(path);

        /// <summary>.NET's: the separators made \ and runs of them one, but for the two a path may begin with.</summary>
        static string NormalizeDirectorySeparators(string path)
        {
            if (string.IsNullOrEmpty(path)) return path;
            bool normalized = true;
            for (int i = 0; i < path.Length; i++)
            {
                char current = path[i];
                if (IsSeparator(current) && (current != '\\' || i > 0 && i + 1 < path.Length && IsSeparator(path[i + 1])))
                {
                    normalized = false;
                    break;
                }
            }
            if (normalized) return path;
            var builder = new StringBuilder();
            int start = 0;
            if (IsSeparator(path[0]))
            {
                start++;
                builder.Append('\\');
            }
            for (int i = start; i < path.Length; i++)
            {
                char current = path[i];
                if (IsSeparator(current))
                {
                    if (i + 1 < path.Length && IsSeparator(path[i + 1])) continue;
                    current = '\\';
                }
                builder.Append(current);
            }
            var result = builder.ToString();
            Object.Free(builder);
            return result;
        }

        public static bool IsPathRooted(string? path) => path != null && IsPathRooted(Span(path));

        public static bool IsPathRooted(ReadOnlySpan<char> path) =>
            path.Length >= 1 && IsSeparator(path[0]) || path.Length >= 2 && IsValidDriveChar(path[0]) && path[1] == ':';
#endif

        public static bool IsPathFullyQualified(string path)
        {
            if (path == null) throw new ArgumentNullException(nameof(path));
            return !IsPartiallyQualified(Span(path));
        }

        public static bool IsPathFullyQualified(ReadOnlySpan<char> path) => !IsPartiallyQualified(path);

        public static string? GetPathRoot(string? path)
        {
            if (path == null || IsEffectivelyEmpty(Span(path))) return null;
            var root = GetPathRoot(Span(path));
            return NormalizeDirectorySeparators(path.Length == root.Length ? path : root.ToString());
        }

        public static ReadOnlySpan<char> GetPathRoot(ReadOnlySpan<char> path)
        {
            if (IsEffectivelyEmpty(path)) return ReadOnlySpan<char>.Empty;
            int root = GetRootLength(path);
            return root <= 0 ? ReadOnlySpan<char>.Empty : path.Slice(0, root);
        }

        public static bool EndsInDirectorySeparator(string? path) => !string.IsNullOrEmpty(path) && IsSeparator(path[path.Length - 1]);

        public static bool EndsInDirectorySeparator(ReadOnlySpan<char> path) => path.Length > 0 && IsSeparator(path[path.Length - 1]);

        /// <summary>The path without the separator it ends in, unless it is a root.</summary>
        public static string TrimEndingDirectorySeparator(string path) =>
            EndsInDirectorySeparator(path) && !IsRoot(Span(path)) ? path.Substring(0, path.Length - 1) : path;

        public static ReadOnlySpan<char> TrimEndingDirectorySeparator(ReadOnlySpan<char> path) =>
            EndsInDirectorySeparator(path) && !IsRoot(path) ? path.Slice(0, path.Length - 1) : path;

        /// <summary>.NET's: whether a file or a directory is there, a path ending in a separator only a directory; false for a path that is no path.</summary>
        public static bool Exists(string? path)
        {
            if (string.IsNullOrEmpty(path)) return false;
            string full;
            try { full = GetFullPath(path); }
            catch (ArgumentException) { return false; }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
            var data = new byte[36];
            bool found, isDirectory;
            fixed (byte* attributes = data)
            {
                found = FileSystemData.FillAttributeInfo(full, attributes, true) == 0 && *(int*)attributes != -1;
                isDirectory = found && (*(uint*)attributes & (uint)FileAttributes.Directory) != 0;
            }
            if (found && IsSeparator(full[full.Length - 1])) return isDirectory;
            return found;
        }

        /// <summary>
        /// .NET's: the parts that are not empty, one after another, a separator between two where neither the one before ends in
        /// one nor the one after begins with one.
        /// </summary>
        public static string Join(string? path1, string? path2) => Joined(path1, path2, null, null);

        public static string Join(string? path1, string? path2, string? path3) => Joined(path1, path2, path3, null);

        public static string Join(string? path1, string? path2, string? path3, string? path4) => Joined(path1, path2, path3, path4);

        public static string Join(params string?[] paths)
        {
            if (paths == null) throw new ArgumentNullException(nameof(paths));
            var builder = new StringBuilder();
            foreach (var path in paths) Append(builder, Span(path));
            var joined = builder.ToString();
            Object.Free(builder);
            return joined;
        }

        public static string Join(params ReadOnlySpan<string?> paths)
        {
            var builder = new StringBuilder();
            for (int i = 0; i < paths.Length; i++) Append(builder, Span(paths[i]));
            var joined = builder.ToString();
            Object.Free(builder);
            return joined;
        }

        public static string Join(ReadOnlySpan<char> path1, ReadOnlySpan<char> path2) => Joined(path1, path2, ReadOnlySpan<char>.Empty, ReadOnlySpan<char>.Empty);

        public static string Join(ReadOnlySpan<char> path1, ReadOnlySpan<char> path2, ReadOnlySpan<char> path3) => Joined(path1, path2, path3, ReadOnlySpan<char>.Empty);

        public static string Join(ReadOnlySpan<char> path1, ReadOnlySpan<char> path2, ReadOnlySpan<char> path3, ReadOnlySpan<char> path4) => Joined(path1, path2, path3, path4);

        static string Joined(string? path1, string? path2, string? path3, string? path4) => Joined(Span(path1), Span(path2), Span(path3), Span(path4));

        static string Joined(ReadOnlySpan<char> path1, ReadOnlySpan<char> path2, ReadOnlySpan<char> path3, ReadOnlySpan<char> path4)
        {
            var builder = new StringBuilder();
            Append(builder, path1);
            Append(builder, path2);
            Append(builder, path3);
            Append(builder, path4);
            var joined = builder.ToString();
            Object.Free(builder);
            return joined;
        }

        static void Append(StringBuilder builder, ReadOnlySpan<char> path)
        {
            if (path.Length == 0) return;
            if (builder.Length > 0 && !IsSeparator(builder[builder.Length - 1]) && !IsSeparator(path[0])) builder.Append(DirSep);
            for (int i = 0; i < path.Length; i++) builder.Append(path[i]);
        }

        /// <summary>.NET's: the two joined into the destination, false where it is too short.</summary>
        public static bool TryJoin(ReadOnlySpan<char> path1, ReadOnlySpan<char> path2, Span<char> destination, out int charsWritten)
        {
            charsWritten = 0;
            if (path1.Length == 0 && path2.Length == 0) return true;
            if (path1.Length == 0 || path2.Length == 0)
            {
                var only = path1.Length == 0 ? path2 : path1;
                if (destination.Length < only.Length) return false;
                only.CopyTo(destination);
                charsWritten = only.Length;
                return true;
            }
            bool needsSeparator = !(EndsInDirectorySeparator(path1) || IsSeparator(path2[0]));
            int charsNeeded = path1.Length + path2.Length + (needsSeparator ? 1 : 0);
            if (destination.Length < charsNeeded) return false;
            path1.CopyTo(destination);
            if (needsSeparator) destination[path1.Length] = DirSep;
            path2.CopyTo(destination.Slice(path1.Length + (needsSeparator ? 1 : 0)));
            charsWritten = charsNeeded;
            return true;
        }

        public static bool TryJoin(ReadOnlySpan<char> path1, ReadOnlySpan<char> path2, ReadOnlySpan<char> path3, Span<char> destination, out int charsWritten)
        {
            charsWritten = 0;
            if (path1.Length == 0 && path2.Length == 0 && path3.Length == 0) return true;
            if (path1.Length == 0) return TryJoin(path2, path3, destination, out charsWritten);
            if (path2.Length == 0) return TryJoin(path1, path3, destination, out charsWritten);
            if (path3.Length == 0) return TryJoin(path1, path2, destination, out charsWritten);
            int neededSeparators = EndsInDirectorySeparator(path1) || IsSeparator(path2[0]) ? 0 : 1;
            bool needsSecondSeparator = !(EndsInDirectorySeparator(path2) || IsSeparator(path3[0]));
            if (needsSecondSeparator) neededSeparators++;
            if (destination.Length < path1.Length + path2.Length + path3.Length + neededSeparators) return false;
            TryJoin(path1, path2, destination, out charsWritten);
            if (needsSecondSeparator) destination[charsWritten++] = DirSep;
            path3.CopyTo(destination.Slice(charsWritten));
            charsWritten += path3.Length;
            return true;
        }

        /// <summary>
        /// .NET's temporary folder: TMPDIR or /tmp/ (macOS), or GetTempPath2W (Windows).
        /// </summary>
        public static string GetTempPath()
        {
#if UNIX
            var tmp = StaticEnvironmentMembers.GetEnvironmentVariable("TMPDIR");
            if (string.IsNullOrEmpty(tmp)) return "/tmp/";
            return tmp[tmp.Length - 1] == '/' ? tmp : tmp + "/";
#else
            var buffer = new char[260];
            uint length;
            while (true)
            {
                fixed (char* temp = buffer) length = Kernel32.GetTempPath2W((uint)buffer.Length, temp);
                if (length <= buffer.Length) break;
                buffer = new char[length];
            }
            if (length == 0) throw Kernel32.Win32Failure((int)Kernel32.GetLastError());
            var path = new string(buffer, 0, (int)length);
            var full = FullPathName(path);
            return full.IndexOf('~') >= 0 ? TryExpandShortFileName(full, null) : full;
#endif
        }

        /// <summary>
        /// .NET 10's GetTempFileName: a new empty file in the temporary folder, created exclusively.
        /// </summary>
        public static string GetTempFileName()
        {
            var random = new byte[4];
            var name = new char[] { 't', 'm', 'p', ' ', ' ', ' ', ' ', ' ', ' ', '.', 't', 'm', 'p' };
            for (int attempts = 0; ; attempts++)
            {
#if UNIX
                fixed (byte* bytes = random) LibSystem.Arc4RandomBuf(bytes, 4);
#else
                fixed (byte* bytes = random) Kernel32.RandomBytes(bytes, 4);
#endif
                byte b0 = random[0], b1 = random[1], b2 = random[2], b3 = random[3];
                name[3] = Base32(b0 & 31);
                name[4] = Base32(b1 & 31);
                name[5] = Base32(b2 & 31);
                name[6] = Base32(b3 & 31);
                name[7] = Base32((b0 & 0xE0) >> 5 | (b1 & 0xC0) >> 3);
                name[8] = Base32((b2 & 0xE0) >> 5 | (b3 & 0xC0) >> 3);
                var path = GetTempPath() + new string(name);
#if UNIX
                var utf8 = LibSystem.ToUtf8(path);
                int fd;
                fixed (byte* p = utf8)
                    fd = LibSystem.Open(p, LibSystem.O_WRONLY | LibSystem.O_CREAT | LibSystem.O_EXCL | LibSystem.O_CLOEXEC, 0x180);
                if (fd >= 0)
                {
                    LibSystem.Close(fd);
                    return path;
                }
                int err = LibSystem.Errno;
                if (err != LibSystem.EEXIST || attempts >= 100) throw LibSystem.PosixFailure(err, path);
#else
                var text = Kernel32.Text(path);
                nint file;
                // GENERIC_WRITE, FILE_SHARE_READ, CREATE_NEW, and .NET's SECURITY_SQOS_PRESENT.
                fixed (char* file1 = text) file = Kernel32.CreateFileW(file1, Kernel32.GenericWrite, Kernel32.ShareRead, 0, 1, 0x100000, 0);
                if (file != -1)
                {
                    Kernel32.CloseHandle(file);
                    return path;
                }
                int error = (int)Kernel32.GetLastError();
                if (error != 80 || attempts >= 100)
                    throw Kernel32.Win32Failure(error == 3 && path.Length == GetRootLength(Span(path)) ? 5 : error, path);
#endif
            }
        }

        /// <summary>.NET's: a random name of eight chars, a dot and three, of .NET's base 32, from eight random bytes (Populate83FileNameFromRandomBytes).</summary>
        public static string GetRandomFileName()
        {
            var random = new byte[8];
#if UNIX
            fixed (byte* bytes = random) LibSystem.Arc4RandomBuf(bytes, 8);
#else
            fixed (byte* bytes = random) Kernel32.RandomBytes(bytes, 8);
#endif
            return RandomName(random);
        }

        internal static string RandomName(byte[] bytes)
        {
            var chars = new char[12];
            byte b0 = bytes[0], b1 = bytes[1], b2 = bytes[2], b3 = bytes[3], b4 = bytes[4];
            chars[11] = Base32(bytes[7] & 0x1F);
            chars[0] = Base32(b0 & 0x1F);
            chars[1] = Base32(b1 & 0x1F);
            chars[2] = Base32(b2 & 0x1F);
            chars[3] = Base32(b3 & 0x1F);
            chars[4] = Base32(b4 & 0x1F);
            chars[5] = Base32((b0 & 0xE0) >> 5 | (b3 & 0x60) >> 2);
            chars[6] = Base32((b1 & 0xE0) >> 5 | (b4 & 0x60) >> 2);
            int b2High = b2 >> 5;
            if ((b3 & 0x80) != 0) b2High |= 0x08;
            if ((b4 & 0x80) != 0) b2High |= 0x10;
            chars[7] = Base32(b2High);
            chars[8] = '.';
            chars[9] = Base32(bytes[5] & 0x1F);
            chars[10] = Base32(bytes[6] & 0x1F);
            return new string(chars);
        }

        static char Base32(int value) => value < 26 ? (char)('a' + value) : (char)('0' + value - 26);

        /// <summary>.NET's: the path with its extension, after its last dot in its last part, replaced or removed (TO-DO "Self-Hosting: Processes and Threads").</summary>
        public static string? ChangeExtension(string? path, string? extension)
        {
            if (path == null) return null;
            int length = path.Length;
            if (length == 0) return string.Empty;
            for (int i = path.Length - 1; i >= 0; i--)
            {
                if (path[i] == '.')
                {
                    length = i;
                    break;
                }
                if (IsSeparator(path[i])) break;
            }
            var stem = path.Substring(0, length);
            if (extension == null) return stem;
            return extension.Length > 0 && extension[0] == '.' ? stem + extension : stem + "." + extension;
        }

        /// <summary>.NET's: the path up to its last separator after the root, its separators made \; null for a root, an empty path or null.</summary>
        public static string? GetDirectoryName(string? path)
        {
            if (path == null || IsEffectivelyEmpty(Span(path))) return null;
            int end = DirectoryNameOffset(Span(path));
            return end >= 0 ? NormalizeDirectorySeparators(path.Substring(0, end)) : null;
        }

        public static ReadOnlySpan<char> GetDirectoryName(ReadOnlySpan<char> path)
        {
            if (IsEffectivelyEmpty(path)) return ReadOnlySpan<char>.Empty;
            int end = DirectoryNameOffset(path);
            return end >= 0 ? path.Slice(0, end) : ReadOnlySpan<char>.Empty;
        }

        static int DirectoryNameOffset(ReadOnlySpan<char> path)
        {
            int root = GetRootLength(path), end = path.Length;
            if (end <= root) return -1;
            while (end > root && !IsSeparator(path[--end])) { }
            while (end > root && IsSeparator(path[end - 1])) end--;
            return end;
        }

        /// <summary>.NET's: the path after its last separator, or after its root (C:name's name; a stream's colon kept).</summary>
        public static string? GetFileName(string? path)
        {
            if (path == null) return null;
            var name = GetFileName(Span(path));
            return path.Length == name.Length ? path : name.ToString();
        }

        public static ReadOnlySpan<char> GetFileName(ReadOnlySpan<char> path)
        {
            int root = GetPathRoot(path).Length;
            int i = path.Length - 1;
            while (i >= 0 && !IsSeparator(path[i])) i--;
            return path.Slice(i < root ? root : i + 1);
        }

        /// <summary>The file name without its extension: up to its last dot, if it has one (TO-DO "M6: The Binder Natively").</summary>
        public static string? GetFileNameWithoutExtension(string? path)
        {
            if (path == null) return null;
            var name = GetFileNameWithoutExtension(Span(path));
            return path.Length == name.Length ? path : name.ToString();
        }

        public static ReadOnlySpan<char> GetFileNameWithoutExtension(ReadOnlySpan<char> path)
        {
            var name = GetFileName(path);
            int dot = name.Length - 1;
            while (dot >= 0 && name[dot] != '.') dot--;
            return dot < 0 ? name : name.Slice(0, dot);
        }

        /// <summary>.NET's: whether the path's last part has a dot before its end (TO-DO "Self-Hosting: .NET Members II").</summary>
        public static bool HasExtension(string? path) => path != null && HasExtension(Span(path));

        public static bool HasExtension(ReadOnlySpan<char> path)
        {
            for (int i = path.Length - 1; i >= 0; i--)
            {
                if (path[i] == '.') return i != path.Length - 1;
                if (IsSeparator(path[i])) break;
            }
            return false;
        }

        /// <summary>.NET's: from the last dot of the path's last part, if a char follows it; "" otherwise.</summary>
        public static string? GetExtension(string? path) => path == null ? null : GetExtension(Span(path)).ToString();

        public static ReadOnlySpan<char> GetExtension(ReadOnlySpan<char> path)
        {
            for (int i = path.Length - 1; i >= 0; i--)
            {
                if (path[i] == '.') return i != path.Length - 1 ? path.Slice(i) : ReadOnlySpan<char>.Empty;
                if (IsSeparator(path[i])) break;
            }
            return ReadOnlySpan<char>.Empty;
        }

        public static string Combine(string path1, string path2)
        {
            if (path1 == null) throw new ArgumentNullException(nameof(path1));
            if (path2 == null) throw new ArgumentNullException(nameof(path2));
            if (path1.Length == 0 || IsPathRooted(Span(path2))) return path2;
            if (path2.Length == 0) return path1;
            return IsSeparator(path1[path1.Length - 1]) ? path1 + path2 : path1 + DirSep + path2;
        }

        public static string Combine(string path1, string path2, string path3)
        {
            if (path1 == null) throw new ArgumentNullException(nameof(path1));
            if (path2 == null) throw new ArgumentNullException(nameof(path2));
            if (path3 == null) throw new ArgumentNullException(nameof(path3));
            return Combine(Combine(path1, path2), path3);
        }

        public static string Combine(string path1, string path2, string path3, string path4)
        {
            if (path1 == null) throw new ArgumentNullException(nameof(path1));
            if (path2 == null) throw new ArgumentNullException(nameof(path2));
            if (path3 == null) throw new ArgumentNullException(nameof(path3));
            if (path4 == null) throw new ArgumentNullException(nameof(path4));
            return Combine(Combine(Combine(path1, path2), path3), path4);
        }

        public static string Combine(params string[] paths)
        {
            if (paths == null) throw new ArgumentNullException(nameof(paths));
            return Combine((ReadOnlySpan<string>)paths);
        }

        /// <summary>.NET's: every part checked first, then the parts from the last rooted one, a separator between two where the first does not end in one.</summary>
        public static string Combine(params ReadOnlySpan<string> paths)
        {
            int first = 0;
            for (int i = 0; i < paths.Length; i++)
            {
                if (paths[i] == null) throw new ArgumentNullException(nameof(paths));
                if (paths[i].Length > 0 && IsPathRooted(Span(paths[i]))) first = i;
            }
            var builder = new StringBuilder();
            for (int i = first; i < paths.Length; i++)
            {
                if (paths[i].Length == 0) continue;
                if (builder.Length > 0 && !IsSeparator(builder[builder.Length - 1])) builder.Append(DirSep);
                builder.Append(paths[i]);
            }
            var combined = builder.ToString();
            Object.Free(builder);
            return combined;
        }

        /// <summary>.NET's: path relative to relativeTo, both made full, compared ignoring case as Windows does; path itself on another root.</summary>
        public static string GetRelativePath(string relativeTo, string path)
        {
            if (relativeTo == null) throw new ArgumentNullException(nameof(relativeTo));
            if (path == null) throw new ArgumentNullException(nameof(path));
            relativeTo = GetFullPath(relativeTo);
            path = GetFullPath(path);
            int root = RootLength(relativeTo);
            if (root != RootLength(path)) return path;
            for (int r = 0; r < root; r++)
                if (char.ToUpperInvariant(relativeTo[r]) != char.ToUpperInvariant(path[r])) return path;
            // The common length, at a separator or the end of either.
            int common = 0, i = 0;
            int limit = relativeTo.Length < path.Length ? relativeTo.Length : path.Length;
            for (; i < limit; i++)
            {
                if (char.ToUpperInvariant(relativeTo[i]) != char.ToUpperInvariant(path[i])) break;
                if (IsSeparator(path[i])) common = i + 1;
            }
            if (i == limit && (relativeTo.Length == path.Length || relativeTo.Length > path.Length && IsSeparator(relativeTo[i])
                || path.Length > relativeTo.Length && IsSeparator(path[i])))
                common = i;
            if (common == relativeTo.Length && common == path.Length) return ".";
            var builder = new StringBuilder();
            // A .. for each segment of relativeTo past the common part.
            var rest = relativeTo.Substring(common);
            if (rest.Length > 0 && IsSeparator(rest[0])) rest = rest.Substring(1);
            if (rest.Length > 0)
            {
                builder.Append("..");
                for (int k = 0; k < rest.Length; k++)
                    if (IsSeparator(rest[k]) && k + 1 < rest.Length) builder.Append(DirSep).Append("..");
            }
            var tail = path.Substring(common);
            if (tail.Length > 0 && IsSeparator(tail[0])) tail = tail.Substring(1);
            if (tail.Length > 0)
            {
                if (builder.Length > 0) builder.Append(DirSep);
                builder.Append(tail);
            }
            var relative = builder.ToString();
            Object.Free(builder);
            return relative;
        }
    }

    static unsafe class Startup
    {
        /// <summary>
        /// What a program does with an exception that escapes Main or a static initializer (TO-DO "M8: Unhandled Exceptions"), as .NET
        /// does: "Unhandled exception. " and the exception to the standard error, and .NET's exit code for it, 0xE0434352; for a
        /// NullReferenceException that the platform raised, at a null reference used or a fault converted, 0xC0000005, as .NET 10's
        /// (Exception.PlatformRaised; Documents/architecture/access-violation-v1-draft.md, section 5.6). There is no stack trace, and an
        /// initializer's exception is not wrapped in a TypeInitializationException. The exception is kept first: the guard's catch
        /// that hands it here (the backend's $start) does not take it out of flight, so a catch inside what writes it (the console's
        /// first use, the stack trace's names), at a frame above where it was raised, would end its flight and free it while it is
        /// written; the process ends after, so nothing frees it.
        /// </summary>
        public static int Unhandled(Exception exception)
        {
            ExceptionLifetime.Keep(exception);
            Console.Error.WriteLine("Unhandled exception. " + exception.ToString());
            return exception is NullReferenceException && exception.PlatformRaised ? Exception.PlatformRaisedMark : unchecked((int)0xE0434352);
        }

        /// <summary>Before Main, in a program that starts threads (TO-DO "Async and Await"): this thread is the main one, whose ManagedThreadId is 1.</summary>
#if UNIX
        public static void Entered() => System.Threading.Thread.s_main = LibSystem.CurrentThreadId();
#else
        public static void Entered() => System.Threading.Thread.s_main = Kernel32.GetCurrentThreadId();
#endif

        /// <summary>When Main returns, in a program that starts threads: it waits for its foreground threads, as .NET's.</summary>
        public static void Exiting() => ForegroundThreads.Exiting();

        /// <summary>
        /// Main's arguments: the command line after the program's name.
        /// </summary>
        public static string[] Arguments()
        {
#if UNIX
            var all = StaticEnvironmentMembers.GetCommandLineArgs();
            if (all.Length <= 1) return new string[0];
            var args = new string[all.Length - 1];
            for (int i = 1; i < all.Length; i++) args[i - 1] = all[i];
            return args;
#else
            var line = Kernel32.FromZeroTerminated(Kernel32.GetCommandLineW());
            var arguments = new List<string>();
            int i = 0;
            if (i < line.Length && line[i] == '"')
            {
                i++;
                while (i < line.Length && line[i] != '"') i++;
                if (i < line.Length) i++;
            }
            else
                while (i < line.Length && line[i] != ' ' && line[i] != '\t') i++;
            while (true)
            {
                while (i < line.Length && (line[i] == ' ' || line[i] == '\t')) i++;
                if (i >= line.Length) break;
                var argument = new StringBuilder();
                bool quoted = false;
                while (i < line.Length && (quoted || line[i] != ' ' && line[i] != '\t'))
                {
                    int slashes = 0;
                    while (i < line.Length && line[i] == '\\')
                    {
                        slashes++;
                        i++;
                    }
                    if (i < line.Length && line[i] == '"')
                    {
                        argument.Append('\\', slashes / 2);
                        if (slashes % 2 == 1)
                        {
                            argument.Append('"');
                            i++;
                        }
                        else if (quoted && i + 1 < line.Length && line[i + 1] == '"')
                        {
                            argument.Append('"');
                            i += 2;
                        }
                        else
                        {
                            quoted = !quoted;
                            i++;
                        }
                    }
                    else
                    {
                        argument.Append('\\', slashes);
                        if (i < line.Length && (quoted || line[i] != ' ' && line[i] != '\t'))
                        {
                            argument.Append(line[i]);
                            i++;
                        }
                    }
                }
                arguments.Add(argument.ToString());
                Object.Free(argument);
            }
            var result = arguments.ToArray();
            Object.Free(arguments);
            return result;
#endif
        }
    }
}
