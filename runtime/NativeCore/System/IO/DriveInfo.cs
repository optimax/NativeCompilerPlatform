// .NET 10's DriveInfo on Windows (TO-DO "Native C#: DriveInfo and FileSystemWatcher"), ported with .NET's checks in its order,
// its messages and its exceptions, measured on the CLR: a drive's root of a letter, of "C:" or of a path rooted at a drive,
// never of a UNC or device path; its type (GetDriveTypeW), file system and label (GetVolumeInformationW), sizes and free space
// (GetDiskFreeSpaceExW), each asked afresh with the system's critical-error prompt off for the thread, as .NET's
// DisableMediaInsertionPrompt does; and DriveNotFoundException for a drive that is not there. Natively a DriveInfo is not
// ISerializable, which the core does not have.
#nullable enable

namespace System.IO
{
    using System;
    public enum DriveType
    {
        Unknown = 0,
        NoRootDirectory = 1,
        Removable = 2,
        Fixed = 3,
        Network = 4,
        CDRom = 5,
        Ram = 6,
    }

    /// <summary>.NET's DriveInfo on Windows: a drive by its root, each of its answers asked of the system when read.</summary>
    public sealed unsafe class DriveInfo
    {
        readonly string _name;

        public DriveInfo(string driveName)
        {
            ArgumentNullException.ThrowIfNull(driveName);
            _name = NormalizeDriveName(driveName);
        }

        /// <summary>
        /// .NET's: a letter becomes its root, anything longer its path's root (an empty one, and a UNC or device path's, refused),
        /// "C:" given its backslash; the first char must be an ASCII letter.
        /// </summary>
        static string NormalizeDriveName(string driveName)
        {
#if UNIX
            if (driveName.Length == 0) throw new ArgumentException("The path is empty.", nameof(driveName));
            return driveName;
#else
            string? name;
            if (driveName.Length == 1) name = driveName + ":\\";
            else
            {
                name = Path.GetPathRoot(driveName);
                if (string.IsNullOrEmpty(name) || name.StartsWith("\\\\", StringComparison.Ordinal))
                    throw new ArgumentException("Drive name must be a root directory (i.e. 'C:\\') or a drive letter ('C').", nameof(driveName));
            }
            if (name.Length == 2 && name[1] == ':') name += "\\";
            if (!char.IsAsciiLetter(driveName[0]))
                throw new ArgumentException("Drive name must be a root directory (i.e. 'C:\\') or a drive letter ('C').", nameof(driveName));
            return name;
#endif
        }

        public string Name => _name;

        public bool IsReady => Directory.Exists(Name);

        public DirectoryInfo RootDirectory => new DirectoryInfo(Name);

        public override string ToString() => Name;

        /// <summary>GetDriveTypeW of the root, which cannot fail.</summary>
        public DriveType DriveType
        {
            get
            {
#if MACOS
                // Darwin struct statfs (64-bit, 2168 bytes): f_bsize@0 (uint), f_iosize@4, f_blocks@8 (ulong), f_bfree@16 (ulong),
                // f_bavail@24 (ulong), f_flags@64 (uint, MNT_LOCAL = 0x1000), f_fstypename@72 (16 bytes), f_mntonname@88 (1024 bytes).
                byte* buf = stackalloc byte[2168];
                var path = NativeCore.LibSystem.ToUtf8(Name);
                fixed (byte* p = path)
                    if (NativeCore.LibSystem.StatFs(p, buf) != 0) return DriveType.NoRootDirectory;
                uint flags = *(uint*)(buf + 64);
                return (flags & 0x1000u) != 0 ? DriveType.Fixed : DriveType.Network;
#elif LINUX
                NativeCore.LinuxStatVfs st = default;
                var path = NativeCore.LibSystem.ToUtf8(Name);
                fixed (byte* p = path)
                    if (NativeCore.LibSystem.StatVfs(p, &st) != 0) return DriveType.NoRootDirectory;
                string? fsType = NativeCore.LinuxMounts.FileSystemTypeOf(Name);
                if (fsType == "tmpfs" || fsType == "ramfs") return DriveType.Ram;
                if (fsType == "nfs" || fsType == "nfs4" || fsType == "cifs" || fsType == "smb" || fsType == "smb3" || fsType == "9p" || fsType == "fuse.sshfs")
                    return DriveType.Network;
                if (fsType == "iso9660" || fsType == "udf") return DriveType.CDRom;
                return DriveType.Fixed;
#else
                var root = NativeCore.Kernel32.Text(Name);
                fixed (char* r = root) return (DriveType)NativeCore.Kernel32.GetDriveTypeW(r);
#endif
            }
        }

        /// <summary>The file system's name, GetVolumeInformationW's, into MAX_PATH + 1 chars.</summary>
        public string DriveFormat
        {
            get
            {
#if MACOS
                byte* buf = stackalloc byte[2168];
                var path = NativeCore.LibSystem.ToUtf8(Name);
                fixed (byte* p = path)
                    if (NativeCore.LibSystem.StatFs(p, buf) != 0) throw new DriveNotFoundException("Could not find the drive '" + Name + "'.");
                return NativeCore.LibSystem.FromUtf8(buf + 72);
#elif LINUX
                NativeCore.LinuxStatVfs st = default;
                var path = NativeCore.LibSystem.ToUtf8(Name);
                fixed (byte* p = path)
                    if (NativeCore.LibSystem.StatVfs(p, &st) != 0) throw new DriveNotFoundException("Could not find the drive '" + Name + "'.");
                return NativeCore.LinuxMounts.FileSystemTypeOf(Name) ?? "unknown";
#else
                char* fileSystemName = stackalloc char[261];
                uint flags;
                var root = NativeCore.Kernel32.Text(Name);
                uint oldMode = NativeCore.DriveErrors.PromptOff(out bool off);
                int ok;
                fixed (char* r = root) ok = NativeCore.Kernel32.GetVolumeInformationW(r, null, 0, null, null, &flags, fileSystemName, 261);
                int error = ok == 0 ? (int)NativeCore.Kernel32.GetLastError() : 0;
                NativeCore.DriveErrors.PromptBack(oldMode, off);
                if (ok == 0) throw NativeCore.DriveErrors.ForWin32DriveError(error, Name);
                return NativeCore.Kernel32.FromZeroTerminated(fileSystemName);
#endif
            }
        }

        public long AvailableFreeSpace => FreeSpace(0);

        public long TotalFreeSpace => FreeSpace(2);

        public long TotalSize => FreeSpace(1);

        /// <summary>GetDiskFreeSpaceExW's answer asked afresh: the bytes free to the caller (0), in all (1), or free (2).</summary>
        long FreeSpace(int which)
        {
#if MACOS
            byte* buf = stackalloc byte[2168];
            var path = NativeCore.LibSystem.ToUtf8(Name);
            fixed (byte* p = path)
                if (NativeCore.LibSystem.StatFs(p, buf) != 0) throw new DriveNotFoundException("Could not find the drive '" + Name + "'.");
            long bsize = *(uint*)buf;
            long blocks = (long)*(ulong*)(buf + 8);
            long bfree = (long)*(ulong*)(buf + 16);
            long bavail = (long)*(ulong*)(buf + 24);
            return which == 0 ? bavail * bsize : which == 1 ? blocks * bsize : bfree * bsize;
#elif LINUX
            NativeCore.LinuxStatVfs st = default;
            var path = NativeCore.LibSystem.ToUtf8(Name);
            fixed (byte* p = path)
                if (NativeCore.LibSystem.StatVfs(p, &st) != 0) throw new DriveNotFoundException("Could not find the drive '" + Name + "'.");
            long frsize = (long)(st.FrSize != 0 ? st.FrSize : st.BSize);
            return which == 0 ? (long)st.BAvail * frsize : which == 1 ? (long)st.Blocks * frsize : (long)st.BFree * frsize;
#else
            long userBytes, totalBytes, freeBytes;
            var root = NativeCore.Kernel32.Text(Name);
            uint oldMode = NativeCore.DriveErrors.PromptOff(out bool off);
            int ok;
            fixed (char* r = root) ok = NativeCore.Kernel32.GetDiskFreeSpaceExW(r, &userBytes, &totalBytes, &freeBytes);
            int error = ok == 0 ? (int)NativeCore.Kernel32.GetLastError() : 0;
            NativeCore.DriveErrors.PromptBack(oldMode, off);
            if (ok == 0) throw NativeCore.DriveErrors.ForWin32DriveError(error, Name);
            return which == 0 ? userBytes : which == 1 ? totalBytes : freeBytes;
#endif
        }

        /// <summary>
        /// The volume's label, GetVolumeInformationW's into 50 chars (ERROR_INVALID_DATA taken as ERROR_INVALID_DRIVE, as .NET's);
        /// set by SetVolumeLabelW (null removes it), access denied .NET's UnauthorizedAccessException.
        /// </summary>
        public string VolumeLabel
        {
            get
            {
#if UNIX
                return Name;
#else
                char* volumeName = stackalloc char[50];
                uint flags;
                var root = NativeCore.Kernel32.Text(Name);
                uint oldMode = NativeCore.DriveErrors.PromptOff(out bool off);
                int ok;
                fixed (char* r = root) ok = NativeCore.Kernel32.GetVolumeInformationW(r, volumeName, 50, null, null, &flags, null, 0);
                int error = ok == 0 ? (int)NativeCore.Kernel32.GetLastError() : 0;
                NativeCore.DriveErrors.PromptBack(oldMode, off);
                if (ok == 0)
                {
                    if (error == 13) error = 15;
                    throw NativeCore.DriveErrors.ForWin32DriveError(error, Name);
                }
                return NativeCore.Kernel32.FromZeroTerminated(volumeName);
#endif
            }
            set
            {
#if UNIX
                throw new PlatformNotSupportedException("Setting DriveInfo.VolumeLabel is not supported on this platform.");
#else
                var root = NativeCore.Kernel32.Text(Name);
                var label = value == null ? null : NativeCore.Kernel32.Text(value);
                uint oldMode = NativeCore.DriveErrors.PromptOff(out bool off);
                int ok;
                fixed (char* r = root)
                fixed (char* l = label)
                    ok = NativeCore.Kernel32.SetVolumeLabelW(r, l);
                int error = ok == 0 ? (int)NativeCore.Kernel32.GetLastError() : 0;
                NativeCore.DriveErrors.PromptBack(oldMode, off);
                if (ok == 0)
                {
                    if (error == 5) throw new UnauthorizedAccessException("Volume labels can only be set for writable local volumes.");
                    throw NativeCore.DriveErrors.ForWin32DriveError(error, Name);
                }
#endif
            }
        }

        /// <summary>A DriveInfo of each drive GetLogicalDrives has, A:\ on.</summary>
        public static DriveInfo[] GetDrives()
        {
#if MACOS
            int count = NativeCore.LibSystem.GetFsStat(null, 0, NativeCore.LibSystem.MNT_NOWAIT);
            if (count <= 0) return new DriveInfo[] { new DriveInfo("/") };
            const int entrySize = 2168;
            var raw = new byte[count * entrySize];
            int got;
            fixed (byte* p = raw) got = NativeCore.LibSystem.GetFsStat(p, raw.Length, NativeCore.LibSystem.MNT_NOWAIT);
            if (got <= 0) return new DriveInfo[] { new DriveInfo("/") };
            var result = new DriveInfo[got];
            fixed (byte* p = raw)
            {
                for (int i = 0; i < got; i++)
                    result[i] = new DriveInfo(NativeCore.LibSystem.FromUtf8(p + i * entrySize + 88));
            }
            return result;
#elif LINUX
            var mounts = NativeCore.LinuxMounts.MountPoints();
            if (mounts.Length == 0) return new DriveInfo[] { new DriveInfo("/") };
            var result = new DriveInfo[mounts.Length];
            for (int i = 0; i < mounts.Length; i++) result[i] = new DriveInfo(mounts[i]);
            return result;
#else
            string[] drives = Directory.GetLogicalDrives();
            var result = new DriveInfo[drives.Length];
            for (int i = 0; i < drives.Length; i++) result[i] = new DriveInfo(drives[i]);
            return result;
#endif
        }
    }

    /// <summary>.NET's: a drive that is not there (COR_E_DIRECTORYNOTFOUND); a null message is the default one, as .NET 10's.</summary>
    public class DriveNotFoundException : IOException
    {
        private protected override int NativeHResult => unchecked((int)0x80070003);
        public DriveNotFoundException() : base("Could not find the drive. The drive might not be ready or might not be mapped.") { }
        public DriveNotFoundException(string? message) : base(message ?? "Could not find the drive. The drive might not be ready or might not be mapped.") { }
        public DriveNotFoundException(string? message, Exception? innerException) : base(message ?? "Could not find the drive. The drive might not be ready or might not be mapped.", innerException) { }
    }
}

namespace NativeCore
{
    using System;
    /// <summary>What .NET's DriveInfo asks the system with: its errors, and the critical-error prompt off for a call.</summary>
    static unsafe class DriveErrors
    {
        /// <summary>.NET's Error.GetExceptionForWin32DriveError: a path not found or an invalid drive is DriveNotFoundException, any other Win32Marshal's.</summary>
        public static Exception ForWin32DriveError(int error, string driveName)
        {
            if (error == 3 || error == 15) return new System.IO.DriveNotFoundException("Could not find the drive '" + driveName + "'. The drive might not be ready or might not be mapped.");
            return Kernel32.Win32Failure(error, driveName);
        }

        /// <summary>.NET's DisableMediaInsertionPrompt: SEM_FAILCRITICALERRORS for the thread, the mode before it given back.</summary>
        public static uint PromptOff(out bool off)
        {
#if UNIX
            off = false;
            return 0;
#else
            uint oldMode;
            off = Kernel32.SetThreadErrorMode(1, &oldMode) != 0;
            return oldMode;
#endif
        }

        public static void PromptBack(uint oldMode, bool off)
        {
#if !UNIX
            uint ignored;
            if (off) Kernel32.SetThreadErrorMode(oldMode, &ignored);
#endif
        }
    }

#if LINUX
    /// <summary>Parses /proc/mounts for Linux DriveInfo mount point discovery and filesystem type lookup.</summary>
    static unsafe class LinuxMounts
    {
        static string ReadMountsText()
        {
            var path = LibSystem.ToUtf8("/proc/mounts");
            int fd;
            fixed (byte* p = path) fd = LibSystem.Open(p, LibSystem.O_RDONLY | LibSystem.O_CLOEXEC, 0);
            if (fd < 0) return "";
            var buf = new byte[4096];
            int total = 0;
            try
            {
                while (true)
                {
                    if (total == buf.Length)
                    {
                        var grown = new byte[buf.Length * 2];
                        Array.Copy(buf, grown, total);
                        buf = grown;
                    }
                    nint n;
                    fixed (byte* p = buf) n = LibSystem.Read(fd, p + total, (nuint)(buf.Length - total));
                    if (n < 0)
                    {
                        if (LibSystem.Errno == LibSystem.EINTR) continue;
                        break;
                    }
                    if (n == 0) break;
                    total += (int)n;
                }
            }
            finally { LibSystem.Close(fd); }
            return total > 0 ? System.Text.Encoding.UTF8.GetString(buf, 0, total) : "";
        }

        static string UnescapeMount(string raw)
        {
            if (raw.IndexOf('\\') < 0) return raw;
            return raw.Replace("\\040", " ").Replace("\\011", "\t").Replace("\\012", "\n").Replace("\\134", "\\");
        }

        public static string[] MountPoints()
        {
            string text = ReadMountsText();
            if (text.Length == 0) return new string[] { "/" };
            var list = new System.Collections.Generic.List<string>();
            int pos = 0;
            while (pos < text.Length)
            {
                int nl = text.IndexOf('\n', pos);
                int end = nl >= 0 ? nl : text.Length;
                int s1 = text.IndexOf(' ', pos);
                if (s1 > pos && s1 < end)
                {
                    int s2 = text.IndexOf(' ', s1 + 1);
                    if (s2 > s1 + 1 && s2 < end)
                    {
                        string mp = UnescapeMount(text.Substring(s1 + 1, s2 - s1 - 1));
                        if (!list.Contains(mp)) list.Add(mp);
                    }
                }
                pos = end + 1;
            }
            var arr = list.ToArray();
            Object.Free(list);
            return arr;
        }

        public static string? FileSystemTypeOf(string driveName)
        {
            string text = ReadMountsText();
            if (text.Length == 0) return null;
            string? bestType = null;
            int bestLen = -1;
            int pos = 0;
            while (pos < text.Length)
            {
                int nl = text.IndexOf('\n', pos);
                int end = nl >= 0 ? nl : text.Length;
                int s1 = text.IndexOf(' ', pos);
                if (s1 > pos && s1 < end)
                {
                    int s2 = text.IndexOf(' ', s1 + 1);
                    if (s2 > s1 + 1 && s2 < end)
                    {
                        int s3 = text.IndexOf(' ', s2 + 1);
                        if (s3 > s2 + 1 && s3 <= end)
                        {
                            string mp = UnescapeMount(text.Substring(s1 + 1, s2 - s1 - 1));
                            string fs = text.Substring(s2 + 1, s3 - s2 - 1);
                            if (mp == driveName) return fs;
                            if (driveName.StartsWith(mp, StringComparison.Ordinal) && mp.Length > bestLen
                                && (mp == "/" || driveName.Length == mp.Length || driveName[mp.Length] == '/'))
                            {
                                bestLen = mp.Length;
                                bestType = fs;
                            }
                        }
                    }
                }
                pos = end + 1;
            }
            return bestType;
        }
    }
#endif
}
