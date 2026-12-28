// System.IO.Compression's ZipArchive, ZipArchiveMode and ZipArchiveEntry in the native core (TO-DO "Native C#:
// System.IO.Compression.ZipArchive in the Native Core"): reading, creating and updating ZIP archives over any Stream,
// using the core's Deflater, Inflater and CRC-32 (Compression.cs). Stored (method 0) and Deflated (method 8) entries,
// UTF-8 names (flag bit 11), MS-DOS timestamps, CRC-32, and ZIP64 extra-field reading are supported.
#nullable enable

namespace System.IO.Compression
{
    using System.Collections.Generic;
    using System.Collections.ObjectModel;
    using System.Text;

    public enum ZipArchiveMode
    {
        Read = 0,
        Create = 1,
        Update = 2,
    }

    public class ZipArchive : IDisposable
    {
        const uint LocalFileHeaderSig = 0x04034B50;
        const uint CentralDirectorySig = 0x02014B50;
        const uint EndOfCentralDirSig = 0x06054B50;
        const uint Zip64EndOfCentralDirLocatorSig = 0x07064B50;
        const uint Zip64EndOfCentralDirSig = 0x06064B50;
        const ushort Utf8Flag = 0x0800;

        Stream _stream;
        readonly Stream? _backingStream;
        readonly ZipArchiveMode _mode;
        readonly bool _leaveOpen;
        readonly Encoding? _entryNameEncoding;
        readonly List<ZipArchiveEntry> _entries = new List<ZipArchiveEntry>();
        ReadOnlyCollection<ZipArchiveEntry>? _entriesCollection;
        bool _disposed;
        internal bool _hasOpenCreateEntry;
        long _writePosition;

        public ZipArchive(Stream stream) : this(stream, ZipArchiveMode.Read, false, null) { }

        public ZipArchive(Stream stream, ZipArchiveMode mode) : this(stream, mode, false, null) { }

        public ZipArchive(Stream stream, ZipArchiveMode mode, bool leaveOpen) : this(stream, mode, leaveOpen, null) { }

        public ZipArchive(Stream stream, ZipArchiveMode mode, bool leaveOpen, Encoding? entryNameEncoding)
        {
            if (stream == null) throw new ArgumentNullException(nameof(stream));
            if (mode != ZipArchiveMode.Read && mode != ZipArchiveMode.Create && mode != ZipArchiveMode.Update)
                throw new ArgumentOutOfRangeException(nameof(mode));
            if (entryNameEncoding != null && mode == ZipArchiveMode.Update)
                throw new ArgumentException("entryNameEncoding is not supported in Update mode.", nameof(entryNameEncoding));

            switch (mode)
            {
                case ZipArchiveMode.Read:
                    if (!stream.CanRead) throw new ArgumentException("Cannot use read mode on a non-readable stream.", nameof(stream));
                    if (!stream.CanSeek)
                    {
                        var copy = new MemoryStream();
                        stream.CopyTo(copy);
                        copy.Position = 0;
                        _backingStream = stream;
                        stream = copy;
                    }
                    break;
                case ZipArchiveMode.Create:
                    if (!stream.CanWrite) throw new ArgumentException("Cannot use create mode on a non-writable stream.", nameof(stream));
                    break;
                case ZipArchiveMode.Update:
                    if (!stream.CanRead || !stream.CanWrite || !stream.CanSeek)
                        throw new ArgumentException("Update mode requires a stream with read, write, and seek capabilities.", nameof(stream));
                    break;
            }

            _stream = stream;
            _mode = mode;
            _leaveOpen = leaveOpen;
            _entryNameEncoding = entryNameEncoding;

            if (mode == ZipArchiveMode.Read || (mode == ZipArchiveMode.Update && stream.Length > 0))
            {
                try
                {
                    ReadCentralDirectory();
                    if (mode == ZipArchiveMode.Update)
                    {
                        foreach (var entry in _entries) entry.LoadUncompressedForUpdate();
                    }
                }
                catch
                {
                    FreeEntries();
                    if (_backingStream != null) Object.Free(_stream);
                    throw;
                }
            }
        }

        ~ZipArchive()
        {
            FreeEntries();
            if (_entriesCollection != null) Object.Free(_entriesCollection);
            Object.Free(_entries);
            if (_backingStream != null) Object.Free(_stream);
        }

        void FreeEntries()
        {
            for (int i = 0; i < _entries.Count; i++) Object.Free(_entries[i]);
            _entries.Clear();
        }

        public ZipArchiveMode Mode => _mode;

        public ReadOnlyCollection<ZipArchiveEntry> Entries
        {
            get
            {
                ThrowIfDisposed();
                if (_mode == ZipArchiveMode.Create) throw new NotSupportedException("Cannot access entries in Create mode.");
                return _entriesCollection ??= new ReadOnlyCollection<ZipArchiveEntry>(_entries);
            }
        }

        public ZipArchiveEntry CreateEntry(string entryName) => CreateEntry(entryName, CompressionLevel.Optimal);

        public ZipArchiveEntry CreateEntry(string entryName, CompressionLevel compressionLevel)
        {
            ThrowIfDisposed();
            if (_mode == ZipArchiveMode.Read) throw new NotSupportedException("Cannot create entries on an archive opened in read mode.");
            if (entryName == null) throw new ArgumentNullException(nameof(entryName));
            if (entryName.Length == 0) throw new ArgumentException("String cannot be empty.", nameof(entryName));
            if (compressionLevel < CompressionLevel.Optimal || compressionLevel > CompressionLevel.SmallestSize)
                throw new ArgumentOutOfRangeException(nameof(compressionLevel));

            var entry = new ZipArchiveEntry(this, entryName, compressionLevel);
            _entries.Add(entry);
            return entry;
        }

        public ZipArchiveEntry? GetEntry(string entryName)
        {
            ThrowIfDisposed();
            if (entryName == null) throw new ArgumentNullException(nameof(entryName));
            if (_mode == ZipArchiveMode.Create) throw new NotSupportedException("Cannot access entries in Create mode.");
            for (int i = 0; i < _entries.Count; i++)
                if (_entries[i].FullName == entryName) return _entries[i];
            return null;
        }

        public void Dispose()
        {
            Dispose(true);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (_disposed) return;
            _disposed = true;
            if (!disposing) return;
            try
            {
                if (_mode == ZipArchiveMode.Create)
                {
                    // Flush any entries that were created without ever opening their stream (empty entries).
                    for (int i = 0; i < _entries.Count; i++)
                        if (!_entries[i].Written) _entries[i].WriteCreateBytes(new byte[0], 0);
                    WriteCentralDirectory();
                    _stream.Flush();
                }
                else if (_mode == ZipArchiveMode.Update)
                {
                    _stream.Position = 0;
                    _writePosition = 0;
                    for (int i = 0; i < _entries.Count; i++) _entries[i].WriteForUpdate();
                    WriteCentralDirectory();
                    _stream.SetLength(_writePosition);
                    _stream.Flush();
                }
            }
            finally
            {
                if (_backingStream != null)
                {
                    _stream.Dispose();
                    if (!_leaveOpen) _backingStream.Dispose();
                }
                else if (!_leaveOpen)
                {
                    _stream.Dispose();
                }
            }
        }

        internal void ThrowIfDisposed()
        {
            if (_disposed) throw new ObjectDisposedException("System.IO.Compression.ZipArchive");
        }

        internal Stream ArchiveStream => _stream;

        internal Encoding EffectiveEncoding(bool utf8Flag) =>
            utf8Flag ? Encoding.UTF8 : (_entryNameEncoding ?? Encoding.UTF8);

        internal byte[] EncodeName(string name, out ushort flags)
        {
            var encoding = _entryNameEncoding ?? Encoding.UTF8;
            flags = 0;
            if (_entryNameEncoding == null)
            {
                for (int i = 0; i < name.Length; i++)
                {
                    if (name[i] > 0x7F) { flags = Utf8Flag; break; }
                }
            }
            else if (encoding.CodePage == 65001)
            {
                flags = Utf8Flag;
            }
            return encoding.GetBytes(name);
        }

        internal void RemoveEntry(ZipArchiveEntry entry)
        {
            _entries.Remove(entry);
        }

        internal long WriteLocalEntry(byte[] nameBytes, ushort flags, ushort method, ushort dosTime, ushort dosDate, uint crc32, byte[] compressed, int compressedLength, int uncompressedLength)
        {
            long offset = _writePosition;
            var header = new byte[30];
            WriteUInt32(header, 0, LocalFileHeaderSig);
            WriteUInt16(header, 4, 20); // version needed to extract (2.0)
            WriteUInt16(header, 6, flags);
            WriteUInt16(header, 8, method);
            WriteUInt16(header, 10, dosTime);
            WriteUInt16(header, 12, dosDate);
            WriteUInt32(header, 14, crc32);
            WriteUInt32(header, 18, unchecked((uint)compressedLength));
            WriteUInt32(header, 22, unchecked((uint)uncompressedLength));
            WriteUInt16(header, 26, (ushort)nameBytes.Length);
            WriteUInt16(header, 28, 0);
            _stream.Write(header, 0, 30);
            _stream.Write(nameBytes, 0, nameBytes.Length);
            if (compressedLength > 0) _stream.Write(compressed, 0, compressedLength);
            _writePosition += 30 + nameBytes.Length + compressedLength;
            return offset;
        }

        void WriteCentralDirectory()
        {
            long cdStart = _writePosition;
            long cdSize = 0;
            var header = new byte[46];
            for (int i = 0; i < _entries.Count; i++)
            {
                var entry = _entries[i];
                var nameBytes = entry.EncodedName;
                WriteUInt32(header, 0, CentralDirectorySig);
                WriteUInt16(header, 4, 20); // version made by
                WriteUInt16(header, 6, 20); // version needed
                WriteUInt16(header, 8, entry.GeneralPurposeFlags);
                WriteUInt16(header, 10, entry.CompressionMethod);
                WriteUInt16(header, 12, entry.DosTime);
                WriteUInt16(header, 14, entry.DosDate);
                WriteUInt32(header, 16, entry.Crc32);
                WriteUInt32(header, 20, unchecked((uint)entry.CompressedLengthRaw));
                WriteUInt32(header, 24, unchecked((uint)entry.UncompressedLengthRaw));
                WriteUInt16(header, 28, (ushort)nameBytes.Length);
                WriteUInt16(header, 30, 0); // extra length
                WriteUInt16(header, 32, 0); // comment length
                WriteUInt16(header, 34, 0); // disk number start
                WriteUInt16(header, 36, 0); // internal attributes
                WriteUInt32(header, 38, unchecked((uint)entry.ExternalAttributes));
                WriteUInt32(header, 42, unchecked((uint)entry.LocalHeaderOffset));
                _stream.Write(header, 0, 46);
                _stream.Write(nameBytes, 0, nameBytes.Length);
                cdSize += 46 + nameBytes.Length;
            }
            _writePosition += cdSize;

            var eocd = new byte[22];
            WriteUInt32(eocd, 0, EndOfCentralDirSig);
            WriteUInt16(eocd, 4, 0); // disk number
            WriteUInt16(eocd, 6, 0); // cd start disk
            WriteUInt16(eocd, 8, (ushort)_entries.Count);
            WriteUInt16(eocd, 10, (ushort)_entries.Count);
            WriteUInt32(eocd, 12, unchecked((uint)cdSize));
            WriteUInt32(eocd, 16, unchecked((uint)cdStart));
            WriteUInt16(eocd, 20, 0); // comment length
            _stream.Write(eocd, 0, 22);
            _writePosition += 22;
        }

        void ReadCentralDirectory()
        {
            long length = _stream.Length;
            if (length < 22) throw new InvalidDataException("End of Central Directory record could not be found.");
            int searchLen = (int)Math.Min(length, 65535 + 22);
            long searchStart = length - searchLen;
            _stream.Position = searchStart;
            var tail = new byte[searchLen];
            ReadExact(_stream, tail, 0, searchLen);

            int eocdRel = -1;
            for (int i = searchLen - 22; i >= 0; i--)
            {
                if (ReadUInt32(tail, i) == EndOfCentralDirSig)
                {
                    int commentLen = ReadUInt16(tail, i + 20);
                    if (i + 22 + commentLen == searchLen)
                    {
                        eocdRel = i;
                        break;
                    }
                }
            }
            if (eocdRel < 0) throw new InvalidDataException("End of Central Directory record could not be found.");

            long eocdPos = searchStart + eocdRel;
            ushort diskNumber = ReadUInt16(tail, eocdRel + 4);
            ushort cdDisk = ReadUInt16(tail, eocdRel + 6);
            long entriesOnDisk = ReadUInt16(tail, eocdRel + 8);
            long totalEntries = ReadUInt16(tail, eocdRel + 10);
            long cdSize = ReadUInt32(tail, eocdRel + 12);
            long cdOffset = ReadUInt32(tail, eocdRel + 16);

            if (diskNumber != 0 || cdDisk != 0)
                throw new InvalidDataException("Split or spanned archives are not supported.");

            // Check ZIP64 EOCD locator immediately preceding EOCD when sentinel values appear.
            if (entriesOnDisk == 0xFFFF || totalEntries == 0xFFFF || cdSize == 0xFFFFFFFF || cdOffset == 0xFFFFFFFF)
            {
                if (eocdPos < 20) throw new InvalidDataException("Number of entries expected in End Of Central Directory does not correspond to number of entries in Central Directory.");
                _stream.Position = eocdPos - 20;
                var loc = new byte[20];
                ReadExact(_stream, loc, 0, 20);
                if (ReadUInt32(loc, 0) != Zip64EndOfCentralDirLocatorSig)
                    throw new InvalidDataException("Zip64 End of Central Directory Record not where indicated.");
                long zip64EocdOffset = ReadInt64(loc, 8);
                if (zip64EocdOffset < 0 || zip64EocdOffset + 56 > length)
                    throw new InvalidDataException("Zip64 End of Central Directory Record not where indicated.");
                _stream.Position = zip64EocdOffset;
                var z64 = new byte[56];
                ReadExact(_stream, z64, 0, 56);
                if (ReadUInt32(z64, 0) != Zip64EndOfCentralDirSig)
                    throw new InvalidDataException("Zip64 End of Central Directory Record not where indicated.");
                totalEntries = ReadInt64(z64, 32);
                cdSize = ReadInt64(z64, 40);
                cdOffset = ReadInt64(z64, 48);
            }
            else if (entriesOnDisk != totalEntries)
            {
                throw new InvalidDataException("Split or spanned archives are not supported.");
            }

            if (cdOffset < 0 || cdSize < 0 || cdOffset + cdSize > length)
                throw new InvalidDataException("Central Directory is invalid.");

            _stream.Position = cdOffset;
            var cdBuf = new byte[cdSize];
            ReadExact(_stream, cdBuf, 0, (int)cdSize);

            int pos = 0;
            for (long i = 0; i < totalEntries; i++)
            {
                if (pos + 46 > cdBuf.Length || ReadUInt32(cdBuf, pos) != CentralDirectorySig)
                    throw new InvalidDataException("Central Directory corrupt.");
                ushort flags = ReadUInt16(cdBuf, pos + 8);
                ushort method = ReadUInt16(cdBuf, pos + 10);
                ushort dosTime = ReadUInt16(cdBuf, pos + 12);
                ushort dosDate = ReadUInt16(cdBuf, pos + 14);
                uint crc32 = ReadUInt32(cdBuf, pos + 16);
                long compressedSize = ReadUInt32(cdBuf, pos + 20);
                long uncompressedSize = ReadUInt32(cdBuf, pos + 24);
                int nameLen = ReadUInt16(cdBuf, pos + 28);
                int extraLen = ReadUInt16(cdBuf, pos + 30);
                int commentLen = ReadUInt16(cdBuf, pos + 32);
                int externalAttrs = unchecked((int)ReadUInt32(cdBuf, pos + 38));
                long localHeaderOffset = ReadUInt32(cdBuf, pos + 42);
                pos += 46;

                if (pos + nameLen + extraLen + commentLen > cdBuf.Length)
                    throw new InvalidDataException("Central Directory corrupt.");

                var nameEnc = EffectiveEncoding((flags & Utf8Flag) != 0);
                string fullName = nameEnc.GetString(cdBuf, pos, nameLen);
                pos += nameLen;

                // Parse ZIP64 extra field (header ID 0x0001) if needed.
                int extraEnd = pos + extraLen;
                if (uncompressedSize == 0xFFFFFFFF || compressedSize == 0xFFFFFFFF || localHeaderOffset == 0xFFFFFFFF)
                {
                    int ep = pos;
                    while (ep + 4 <= extraEnd)
                    {
                        ushort fieldId = ReadUInt16(cdBuf, ep);
                        ushort fieldLen = ReadUInt16(cdBuf, ep + 2);
                        ep += 4;
                        if (ep + fieldLen > extraEnd) break;
                        if (fieldId == 0x0001)
                        {
                            int zp = ep;
                            if (uncompressedSize == 0xFFFFFFFF && zp + 8 <= ep + fieldLen) { uncompressedSize = ReadInt64(cdBuf, zp); zp += 8; }
                            if (compressedSize == 0xFFFFFFFF && zp + 8 <= ep + fieldLen) { compressedSize = ReadInt64(cdBuf, zp); zp += 8; }
                            if (localHeaderOffset == 0xFFFFFFFF && zp + 8 <= ep + fieldLen) { localHeaderOffset = ReadInt64(cdBuf, zp); }
                            break;
                        }
                        ep += fieldLen;
                    }
                }
                pos = extraEnd + commentLen;

                _entries.Add(new ZipArchiveEntry(this, fullName, flags, method, dosTime, dosDate, crc32, compressedSize, uncompressedSize, externalAttrs, localHeaderOffset));
            }
        }

        internal static void ReadExact(Stream stream, byte[] buffer, int offset, int count)
        {
            int total = 0;
            while (total < count)
            {
                int n = stream.Read(buffer, offset + total, count - total);
                if (n == 0) throw new InvalidDataException("Unexpected end of stream while reading ZIP archive.");
                total += n;
            }
        }

        internal static ushort ReadUInt16(byte[] b, int o) => (ushort)(b[o] | (b[o + 1] << 8));
        internal static uint ReadUInt32(byte[] b, int o) => (uint)(b[o] | (b[o + 1] << 8) | (b[o + 2] << 16) | (b[o + 3] << 24));
        internal static long ReadInt64(byte[] b, int o) => unchecked((long)((ulong)ReadUInt32(b, o) | ((ulong)ReadUInt32(b, o + 4) << 32)));

        internal static void WriteUInt16(byte[] b, int o, ushort v)
        {
            b[o] = (byte)v;
            b[o + 1] = (byte)(v >> 8);
        }

        internal static void WriteUInt32(byte[] b, int o, uint v)
        {
            b[o] = (byte)v;
            b[o + 1] = (byte)(v >> 8);
            b[o + 2] = (byte)(v >> 16);
            b[o + 3] = (byte)(v >> 24);
        }

        internal static DateTimeOffset DosToDateTimeOffset(ushort dosDate, ushort dosTime)
        {
            int year = ((dosDate >> 9) & 0x7F) + 1980;
            int month = (dosDate >> 5) & 0x0F;
            int day = dosDate & 0x1F;
            int hour = (dosTime >> 11) & 0x1F;
            int minute = (dosTime >> 5) & 0x3F;
            int second = (dosTime & 0x1F) * 2;
            if (month < 1 || month > 12 || day < 1 || day > 31 || hour > 23 || minute > 59 || second > 59)
                return new DateTimeOffset(1980, 1, 1, 0, 0, 0, TimeSpan.Zero);
            try { return new DateTimeOffset(year, month, day, hour, minute, second, TimeSpan.Zero); }
            catch (ArgumentOutOfRangeException) { return new DateTimeOffset(1980, 1, 1, 0, 0, 0, TimeSpan.Zero); }
        }

        internal static void DateTimeOffsetToDos(DateTimeOffset dt, out ushort dosDate, out ushort dosTime)
        {
            int year = dt.Year;
            if (year < 1980 || year > 2107)
            {
                dosDate = (1 << 5) | 1;
                dosTime = 0;
                return;
            }
            dosDate = (ushort)(((year - 1980) << 9) | (dt.Month << 5) | dt.Day);
            dosTime = (ushort)((dt.Hour << 11) | (dt.Minute << 5) | (dt.Second >> 1));
        }
    }

    public class ZipArchiveEntry
    {
        const uint LocalFileHeaderSig = 0x04034B50;

        readonly ZipArchive _archive;
        readonly string _fullName;
        readonly CompressionLevel _compressionLevel;
        internal ushort GeneralPurposeFlags;
        internal ushort CompressionMethod;
        internal ushort DosTime;
        internal ushort DosDate;
        uint _crc32;
        internal long CompressedLengthRaw;
        internal long UncompressedLengthRaw;
        internal long LocalHeaderOffset;
        internal byte[] EncodedName;
        internal bool Written;
        bool _openedInCreate;
        bool _deleted;
        byte[]? _updateBytes;
        DateTimeOffset _lastWriteTime;

        // Constructor for reading an existing entry from the Central Directory.
        internal ZipArchiveEntry(ZipArchive archive, string fullName, ushort flags, ushort method, ushort dosTime, ushort dosDate,
            uint crc32, long compressedSize, long uncompressedSize, int externalAttributes, long localHeaderOffset)
        {
            _archive = archive;
            _fullName = fullName;
            _compressionLevel = method == 0 ? CompressionLevel.NoCompression : CompressionLevel.Optimal;
            GeneralPurposeFlags = flags;
            CompressionMethod = method;
            DosTime = dosTime;
            DosDate = dosDate;
            _lastWriteTime = ZipArchive.DosToDateTimeOffset(dosDate, dosTime);
            _crc32 = crc32;
            CompressedLengthRaw = compressedSize;
            UncompressedLengthRaw = uncompressedSize;
            ExternalAttributes = externalAttributes;
            LocalHeaderOffset = localHeaderOffset;
            EncodedName = archive.EncodeName(fullName, out _);
            Written = true;
        }

        // Constructor for creating a new entry.
        internal ZipArchiveEntry(ZipArchive archive, string fullName, CompressionLevel compressionLevel)
        {
            _archive = archive;
            _fullName = fullName;
            _compressionLevel = compressionLevel;
            EncodedName = archive.EncodeName(fullName, out GeneralPurposeFlags);
            CompressionMethod = compressionLevel == CompressionLevel.NoCompression ? (ushort)0 : (ushort)8;
            _lastWriteTime = DateTimeOffset.Now;
            ZipArchive.DateTimeOffsetToDos(_lastWriteTime, out DosDate, out DosTime);
            if (archive.Mode == ZipArchiveMode.Update) _updateBytes = new byte[0];
        }

        public ZipArchive Archive => _archive;

        public string FullName => _fullName;

        public string Name
        {
            get
            {
                int slash = _fullName.LastIndexOf('/');
                int backslash = _fullName.LastIndexOf('\\');
                int sep = slash > backslash ? slash : backslash;
                return sep < 0 ? _fullName : _fullName.Substring(sep + 1);
            }
        }

        public long CompressedLength
        {
            get
            {
                if (_archive.Mode == ZipArchiveMode.Create && !Written)
                    throw new InvalidOperationException("Property cannot be retrieved because the current entry has not been written.");
                return CompressedLengthRaw;
            }
        }

        public long Length
        {
            get
            {
                if (_archive.Mode == ZipArchiveMode.Create && !Written)
                    throw new InvalidOperationException("Property cannot be retrieved because the current entry has not been written.");
                return UncompressedLengthRaw;
            }
        }

        public uint Crc32 => _crc32;

        public int ExternalAttributes { get; set; }

        public DateTimeOffset LastWriteTime
        {
            get => _lastWriteTime;
            set
            {
                _archive.ThrowIfDisposed();
                if (_archive.Mode == ZipArchiveMode.Read)
                    throw new NotSupportedException("Cannot modify entry in Read mode.");
                if (value.Year < 1980 || value.Year > 2107)
                    throw new ArgumentOutOfRangeException(nameof(value), "The DateTimeOffset specified cannot be converted into a Zip file timestamp.");
                _lastWriteTime = value;
                ZipArchive.DateTimeOffsetToDos(value, out DosDate, out DosTime);
            }
        }

        public void Delete()
        {
            _archive.ThrowIfDisposed();
            if (_archive.Mode != ZipArchiveMode.Update)
                throw new NotSupportedException("Delete can only be used when the archive is in Update mode.");
            if (_deleted) return;
            _deleted = true;
            _updateBytes = null;
            _archive.RemoveEntry(this);
        }

        public Stream Open()
        {
            _archive.ThrowIfDisposed();
            if (_deleted) throw new ObjectDisposedException("ZipArchiveEntry");
            switch (_archive.Mode)
            {
                case ZipArchiveMode.Read:
                    return OpenForRead();
                case ZipArchiveMode.Create:
                    if (_openedInCreate || Written)
                        throw new IOException("Entries in create mode may only be written to once, and only one entry may be held open at a time.");
                    if (_archive._hasOpenCreateEntry)
                        throw new IOException("Entries in create mode may only be written to once, and only one entry may be held open at a time.");
                    _openedInCreate = true;
                    _archive._hasOpenCreateEntry = true;
                    return new EntryWriteStream(this, true);
                default: // Update
                    return new EntryWriteStream(this, false, _updateBytes ?? new byte[0]);
            }
        }

        public override string ToString() => _fullName;

        Stream OpenForRead()
        {
            var data = ReadUncompressedBytes();
            return new MemoryStream(data, writable: false);
        }

        internal void LoadUncompressedForUpdate()
        {
            _updateBytes = ReadUncompressedBytes();
        }

        byte[] ReadUncompressedBytes()
        {
            var stream = _archive.ArchiveStream;
            if (LocalHeaderOffset < 0 || LocalHeaderOffset + 30 > stream.Length)
                throw new InvalidDataException("A local file header is corrupt.");
            stream.Position = LocalHeaderOffset;
            var lfh = new byte[30];
            ZipArchive.ReadExact(stream, lfh, 0, 30);
            if (ZipArchive.ReadUInt32(lfh, 0) != LocalFileHeaderSig)
                throw new InvalidDataException("A local file header is corrupt.");
            int localNameLen = ZipArchive.ReadUInt16(lfh, 26);
            int localExtraLen = ZipArchive.ReadUInt16(lfh, 28);
            long dataStart = LocalHeaderOffset + 30 + localNameLen + localExtraLen;
            if (dataStart < 0 || CompressedLengthRaw < 0 || dataStart + CompressedLengthRaw > stream.Length)
                throw new InvalidDataException("A local file header is corrupt.");

            if (CompressionMethod == 0)
            {
                if (CompressedLengthRaw != UncompressedLengthRaw)
                    throw new InvalidDataException("A local file header is corrupt.");
                var raw = new byte[CompressedLengthRaw];
                stream.Position = dataStart;
                ZipArchive.ReadExact(stream, raw, 0, raw.Length);
                return raw;
            }
            if (CompressionMethod == 8)
            {
                var compressed = new byte[CompressedLengthRaw];
                stream.Position = dataStart;
                ZipArchive.ReadExact(stream, compressed, 0, compressed.Length);
                if (compressed.Length == 0 && UncompressedLengthRaw == 0) return new byte[0];
                var inflated = NativeCore.Inflater.Inflate(compressed, 0, compressed.Length, out int inflatedLen, out _, out bool complete);
                if (!complete) throw new InvalidDataException("The archive entry was compressed using an unsupported compression method or is corrupt.");
                if (inflatedLen == inflated.Length) return inflated;
                var exact = new byte[inflatedLen];
                Array.Copy(inflated, 0, exact, 0, inflatedLen);
                return exact;
            }
            throw new InvalidDataException("The archive entry was compressed using an unsupported compression method.");
        }

        internal void WriteCreateBytes(byte[] raw, int length)
        {
            _crc32 = NativeCore.Wrappers.Crc32(raw, 0, length);
            UncompressedLengthRaw = length;
            byte[] payload;
            int payloadLen;
            if (CompressionMethod == 0 || length == 0)
            {
                if (length == 0) CompressionMethod = 0;
                payload = raw;
                payloadLen = length;
            }
            else
            {
                var compressed = new MemoryStream();
                NativeCore.Deflater.Deflate(raw, length, _compressionLevel, compressed);
                payload = compressed.ToArray();
                payloadLen = payload.Length;
                Object.Free(compressed);
            }
            CompressedLengthRaw = payloadLen;
            LocalHeaderOffset = _archive.WriteLocalEntry(EncodedName, GeneralPurposeFlags, CompressionMethod, DosTime, DosDate, _crc32, payload, payloadLen, length);
            Written = true;
        }

        internal void SetUpdateBytes(byte[] bytes)
        {
            _updateBytes = bytes;
            UncompressedLengthRaw = bytes.Length;
            _crc32 = NativeCore.Wrappers.Crc32(bytes, 0, bytes.Length);
        }

        internal void WriteForUpdate()
        {
            var raw = _updateBytes ?? new byte[0];
            CompressionMethod = _compressionLevel == CompressionLevel.NoCompression || raw.Length == 0 ? (ushort)0 : (ushort)8;
            WriteCreateBytes(raw, raw.Length);
        }

        sealed class EntryWriteStream : Stream
        {
            readonly ZipArchiveEntry _entry;
            readonly bool _createMode;
            readonly MemoryStream _buffer;
            bool _disposed;

            internal EntryWriteStream(ZipArchiveEntry entry, bool createMode, byte[]? initial = null)
            {
                _entry = entry;
                _createMode = createMode;
                _buffer = new MemoryStream();
                if (initial != null && initial.Length > 0)
                {
                    _buffer.Write(initial, 0, initial.Length);
                    _buffer.Position = 0;
                }
            }

            ~EntryWriteStream()
            {
                Object.Free(_buffer);
            }

            public override bool CanRead => !_disposed && !_createMode;
            public override bool CanSeek => !_disposed && !_createMode;
            public override bool CanWrite => !_disposed;
            public override long Length => _createMode ? throw new NotSupportedException("This stream from ZipArchiveEntry does not support seeking.") : _buffer.Length;
            public override long Position
            {
                get => _createMode ? throw new NotSupportedException("This stream from ZipArchiveEntry does not support seeking.") : _buffer.Position;
                set
                {
                    if (_createMode) throw new NotSupportedException("This stream from ZipArchiveEntry does not support seeking.");
                    _buffer.Position = value;
                }
            }

            public override void Flush()
            {
                if (_disposed) throw new ObjectDisposedException("EntryWriteStream");
            }

            public override int Read(byte[] buffer, int offset, int count)
            {
                if (_disposed) throw new ObjectDisposedException("EntryWriteStream");
                if (_createMode) throw new NotSupportedException("This stream from ZipArchiveEntry does not support reading.");
                return _buffer.Read(buffer, offset, count);
            }

            public override long Seek(long offset, SeekOrigin origin)
            {
                if (_disposed) throw new ObjectDisposedException("EntryWriteStream");
                if (_createMode) throw new NotSupportedException("This stream from ZipArchiveEntry does not support seeking.");
                return _buffer.Seek(offset, origin);
            }

            public override void SetLength(long value)
            {
                if (_disposed) throw new ObjectDisposedException("EntryWriteStream");
                if (_createMode) throw new NotSupportedException("This stream from ZipArchiveEntry does not support seeking.");
                _buffer.SetLength(value);
            }

            public override void Write(byte[] buffer, int offset, int count)
            {
                if (_disposed) throw new ObjectDisposedException("EntryWriteStream");
                _buffer.Write(buffer, offset, count);
            }

            public override void Write(ReadOnlySpan<byte> buffer)
            {
                if (_disposed) throw new ObjectDisposedException("EntryWriteStream");
                _buffer.Write(buffer);
            }

            public override void WriteByte(byte value)
            {
                if (_disposed) throw new ObjectDisposedException("EntryWriteStream");
                _buffer.WriteByte(value);
            }

            protected override void Dispose(bool disposing)
            {
                if (_disposed) return;
                _disposed = true;
                if (disposing)
                {
                    if (_createMode)
                    {
                        _entry._archive._hasOpenCreateEntry = false;
                        _entry.WriteCreateBytes(_buffer.GetBuffer(), (int)_buffer.Length);
                    }
                    else
                    {
                        _entry.SetUpdateBytes(_buffer.ToArray());
                    }
                    _buffer.Dispose();
                }
                base.Dispose(disposing);
            }
        }
    }
}
