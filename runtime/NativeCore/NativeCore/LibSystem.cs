// POSIX libSystem (macOS) and libc.so.6 (Linux) bindings and helpers for NativeCore
// (Documents/architecture/macos-target-v1-draft.md & linux-target-v1-draft.md).
// Compiled only when targeting a Unix OS (#if UNIX: MACOS or LINUX); Windows builds are completely unaffected.
// Note on ABI differences:
//   - macOS x86_64: 64-bit-inode functions carry the "$INODE64" suffix; macOS arm64 has no suffix. Both share 144-byte DarwinStat.
//   - Linux x86_64: 144-byte struct stat; O_DIRECTORY = 0x10000, O_NOFOLLOW = 0x20000; SYS_futex = 202.
//   - Linux aarch64: 128-byte struct stat; O_DIRECTORY = 0x4000, O_NOFOLLOW = 0x10000; SYS_futex = 98.
#nullable enable
#if UNIX

namespace NativeCore
{
    using System;
    using System.IO;
    using System.Runtime.InteropServices;
    using System.Text;
    using System.Threading;

#if MACOS
    /// <summary>Darwin 64-bit struct stat (144 bytes on both arm64 and x86_64 via $INODE64).</summary>
    [StructLayout(LayoutKind.Sequential)]
    struct DarwinStat
    {
        public int Dev;                // +0
        public ushort Mode;            // +4
        public ushort NLink;           // +6
        public ulong Ino;              // +8
        public uint Uid;               // +16
        public uint Gid;               // +20
        public int RDev;               // +24 (+4 pad -> +32)
        public long ATimeSec;          // +32
        public long ATimeNSec;         // +40
        public long MTimeSec;          // +48
        public long MTimeNSec;         // +56
        public long CTimeSec;          // +64
        public long CTimeNSec;         // +72
        public long BirthTimeSec;      // +80
        public long BirthTimeNSec;     // +88
        public long Size;              // +96
        public long Blocks;            // +104
        public int BlkSize;            // +112
        public uint Flags;             // +116 (UF_HIDDEN = 0x8000, UF_IMMUTABLE = 0x2)
        public uint Gen;               // +120
        public int LSpare;             // +124
        public long QSpare0;           // +128
        public long QSpare1;           // +136 (total: 144 bytes)
    }
#elif X64
    /// <summary>Linux x86_64 struct stat (144 bytes, glibc bits/struct_stat.h).</summary>
    [StructLayout(LayoutKind.Sequential)]
    struct DarwinStat
    {
        public ulong Dev;              // +0
        public ulong Ino;              // +8
        public ulong NLink;            // +16
        public uint Mode;              // +24
        public uint Uid;               // +28
        public uint Gid;               // +32
        public int Pad0;               // +36
        public ulong RDev;             // +40
        public long Size;              // +48
        public long BlkSize;           // +56
        public long Blocks;            // +64
        public long ATimeSec;          // +72
        public long ATimeNSec;         // +80
        public long MTimeSec;          // +88
        public long MTimeNSec;         // +96
        public long CTimeSec;          // +104
        public long CTimeNSec;         // +112
        public long Reserved0;         // +120
        public long Reserved1;         // +128
        public long Reserved2;         // +136 (total: 144 bytes)

        public long BirthTimeSec => CTimeSec;
        public long BirthTimeNSec => CTimeNSec;
        public uint Flags => 0;
    }
#else
    /// <summary>Linux aarch64 struct stat (128 bytes, glibc bits/struct_stat.h).</summary>
    [StructLayout(LayoutKind.Sequential)]
    struct DarwinStat
    {
        public ulong Dev;              // +0
        public ulong Ino;              // +8
        public uint Mode;              // +16
        public uint NLink;             // +20
        public uint Uid;               // +24
        public uint Gid;               // +28
        public ulong RDev;             // +32
        public ulong Pad1;             // +40
        public long Size;              // +48
        public int BlkSize;            // +56
        public int Pad2;               // +60
        public long Blocks;            // +64
        public long ATimeSec;          // +72
        public long ATimeNSec;         // +80
        public long MTimeSec;          // +88
        public long MTimeNSec;         // +96
        public long CTimeSec;          // +104
        public long CTimeNSec;         // +112
        public int Reserved0;          // +120
        public int Reserved1;          // +124 (total: 128 bytes)

        public long BirthTimeSec => CTimeSec;
        public long BirthTimeNSec => CTimeNSec;
        public uint Flags => 0;
    }
#endif

#if LINUX
    /// <summary>Linux 64-bit struct statvfs (112 bytes on both x86_64 and aarch64).</summary>
    [StructLayout(LayoutKind.Sequential)]
    struct LinuxStatVfs
    {
        public ulong BSize;            // +0
        public ulong FrSize;           // +8
        public ulong Blocks;           // +16
        public ulong BFree;            // +24
        public ulong BAvail;           // +32
        public ulong Files;            // +40
        public ulong FFree;            // +48
        public ulong FAvail;           // +56
        public ulong FSid;             // +64
        public ulong Flag;             // +72
        public ulong NameMax;          // +80
        public uint FType;             // +88
        public int Spare0;             // +92
        public int Spare1;             // +96
        public int Spare2;             // +100
        public int Spare3;             // +104
        public int Spare4;             // +108 (total: 112 bytes)
    }
#endif

    /// <summary>POSIX Dl_info (32 bytes on 64-bit).</summary>
    [StructLayout(LayoutKind.Sequential)]
    struct DarwinDlInfo
    {
        public nint FileName;
        public nint BaseAddress;
        public nint SymbolName;
        public nint SymbolAddress;
    }

    /// <summary>POSIX struct winsize (8 bytes) for ioctl(TIOCGWINSZ).</summary>
    [StructLayout(LayoutKind.Sequential)]
    struct DarwinWinSize
    {
        public ushort Rows;
        public ushort Cols;
        public ushort XPixel;
        public ushort YPixel;
    }

    /// <summary>POSIX struct timeval (16 bytes) for utimes/gettimeofday.</summary>
    [StructLayout(LayoutKind.Sequential)]
    struct DarwinTimeVal
    {
        public long TvSec;
#if MACOS
        public int TvUSec;
        public int Pad;
#else
        public long TvUSec;
#endif
    }

    /// <summary>POSIX struct timespec (16 bytes) for clock_gettime/nanosleep.</summary>
    [StructLayout(LayoutKind.Sequential)]
    struct DarwinTimeSpec
    {
        public long TvSec;
        public long TvNSec;
    }

#if MACOS
    /// <summary>Darwin struct kevent (32 bytes on 64-bit).</summary>
    [StructLayout(LayoutKind.Sequential)]
    struct DarwinKEvent
    {
        public nuint Ident;
        public short Filter;
        public ushort Flags;
        public uint FFlags;
        public nint Data;
        public nint UData;
    }
#endif

    static unsafe class LibSystem
    {
#if MACOS
        const string Lib = "libSystem";
#else
        const string Lib = "libc.so.6";
#endif

        // Standard file descriptors.
        public const int StdInput = 0;
        public const int StdOutput = 1;
        public const int StdError = 2;

        // Shared POSIX errno values (identical on Darwin and Linux)
        public const int EPERM = 1;
        public const int ENOENT = 2;
        public const int ESRCH = 3;
        public const int EINTR = 4;
        public const int EIO = 5;
        public const int ENXIO = 6;
        public const int EBADF = 9;
        public const int ECHILD = 10;
        public const int ENOMEM = 12;
        public const int EACCES = 13;
        public const int EFAULT = 14;
        public const int EBUSY = 16;
        public const int EEXIST = 17;
        public const int EXDEV = 18;
        public const int ENOTDIR = 20;
        public const int EISDIR = 21;
        public const int EINVAL = 22;
        public const int ENFILE = 23;
        public const int EMFILE = 24;
        public const int ENOTTY = 25;
        public const int ENOSPC = 28;
        public const int ESPIPE = 29;
        public const int EROFS = 30;
        public const int EPIPE = 32;
        public const int ERANGE = 34;

#if MACOS
        public const int EAGAIN = 35;
        public const int EOPNOTSUPP = 45;
        public const int ETIMEDOUT = 60;
        public const int ENAMETOOLONG = 63;
        public const int ENOTEMPTY = 66;

        // Darwin <fcntl.h>
        public const int O_RDONLY = 0x0000;
        public const int O_WRONLY = 0x0001;
        public const int O_RDWR = 0x0002;
        public const int O_NONBLOCK = 0x0004;
        public const int O_APPEND = 0x0008;
        public const int O_SHLOCK = 0x0010;
        public const int O_EXLOCK = 0x0020;
        public const int O_NOFOLLOW = 0x0100;
        public const int O_CREAT = 0x0200;
        public const int O_TRUNC = 0x0400;
        public const int O_EXCL = 0x0800;
        public const int O_EVTONLY = 0x8000;
        public const int O_CLOEXEC = 0x01000000;
#else
        public const int EAGAIN = 11;
        public const int ENAMETOOLONG = 36;
        public const int ENOTEMPTY = 39;
        public const int EOPNOTSUPP = 95;
        public const int ETIMEDOUT = 110;

        // Linux <fcntl.h> (note O_DIRECTORY and O_NOFOLLOW differ between x86_64 and aarch64)
        public const int O_RDONLY = 0x0000;
        public const int O_WRONLY = 0x0001;
        public const int O_RDWR = 0x0002;
        public const int O_CREAT = 0x0040;
        public const int O_EXCL = 0x0080;
        public const int O_TRUNC = 0x0200;
        public const int O_APPEND = 0x0400;
        public const int O_NONBLOCK = 0x0800;
        public const int O_CLOEXEC = 0x80000;
#if X64
        public const int O_DIRECTORY = 0x10000;
        public const int O_NOFOLLOW = 0x20000;
#else
        public const int O_DIRECTORY = 0x4000;
        public const int O_NOFOLLOW = 0x10000;
#endif
#endif

        public const int F_GETFD = 1;
        public const int F_SETFD = 2;
        public const int F_GETFL = 3;
        public const int F_SETFL = 4;
        public const int FD_CLOEXEC = 1;
#if MACOS
        public const int F_GETPATH = 50;
        public const int F_FULLFSYNC = 51;
#else
        public const int F_DUPFD_CLOEXEC = 1030;
#endif

        public const int LOCK_SH = 1;
        public const int LOCK_EX = 2;
        public const int LOCK_NB = 4;
        public const int LOCK_UN = 8;

        // POSIX <sys/stat.h> mode bits
        public const ushort S_IFMT = 0xF000;
        public const ushort S_IFIFO = 0x1000;
        public const ushort S_IFCHR = 0x2000;
        public const ushort S_IFDIR = 0x4000;
        public const ushort S_IFBLK = 0x6000;
        public const ushort S_IFREG = 0x8000;
        public const ushort S_IFLNK = 0xA000;
        public const ushort S_IFSOCK = 0xC000;
#if MACOS
        public const uint UF_IMMUTABLE = 0x00000002;
        public const uint UF_HIDDEN = 0x00008000;
#endif

        // POSIX <sys/mman.h>
        public const int PROT_NONE = 0x00;
        public const int PROT_READ = 0x01;
        public const int PROT_WRITE = 0x02;
        public const int PROT_EXEC = 0x04;
        public const int MAP_SHARED = 0x0001;
        public const int MAP_PRIVATE = 0x0002;
#if MACOS
        public const int MAP_ANON = 0x1000;
        public const int MS_SYNC = 0x0010;
#else
        public const int MAP_ANON = 0x0020;
        public const int MS_SYNC = 0x0004;
#endif

        // POSIX <unistd.h> / <sys/ioctl.h> / <termios.h> / <dlfcn.h> / <time.h>
        public const int SEEK_SET = 0;
        public const int SEEK_CUR = 1;
        public const int SEEK_END = 2;
        public const int F_OK = 0;
        public const int TCSANOW = 0;
        public const int RTLD_LAZY = 0x1;
        public const int RTLD_NOW = 0x2;
        public const int CLOCK_REALTIME = 0;
#if MACOS
        public const int _SC_PAGESIZE = 29;
        public const int _SC_NPROCESSORS_ONLN = 58;
        public const nuint TIOCGWINSZ = 0x40087468;
        public const ulong ICANON = 0x0100;
        public const ulong ECHO = 0x0008;
        public const int VMIN = 16;
        public const int VTIME = 17;
        public const int RTLD_LOCAL = 0x4;
        public const int RTLD_GLOBAL = 0x8;
        public const int CLOCK_MONOTONIC = 6;
        public const int MNT_NOWAIT = 2;

        // Darwin <sys/event.h>
        public const short EVFILT_VNODE = -4;
        public const ushort EV_ADD = 0x0001;
        public const ushort EV_CLEAR = 0x0020;
        public const uint NOTE_DELETE = 0x0001;
        public const uint NOTE_WRITE = 0x0002;
        public const uint NOTE_EXTEND = 0x0004;
        public const uint NOTE_ATTRIB = 0x0008;
        public const uint NOTE_LINK = 0x0010;
        public const uint NOTE_RENAME = 0x0020;
        public const uint NOTE_REVOKE = 0x0040;
#else
        public const int _SC_PAGESIZE = 30;
        public const int _SC_NPROCESSORS_ONLN = 84;
        public const nuint TIOCGWINSZ = 0x5413;
        public const uint ICANON = 0x0002;
        public const uint ECHO = 0x0008;
        public const int VMIN = 6;
        public const int VTIME = 5;
        public const int RTLD_LOCAL = 0x0;
        public const int RTLD_GLOBAL = 0x100;
        public const int CLOCK_MONOTONIC = 1;

        // Linux <sys/inotify.h>
        public const int IN_NONBLOCK = 0x800;
        public const int IN_CLOEXEC = 0x80000;
        public const uint IN_MODIFY = 0x00000002;
        public const uint IN_ATTRIB = 0x00000004;
        public const uint IN_CLOSE_WRITE = 0x00000008;
        public const uint IN_MOVED_FROM = 0x00000040;
        public const uint IN_MOVED_TO = 0x00000080;
        public const uint IN_CREATE = 0x00000100;
        public const uint IN_DELETE = 0x00000200;
        public const uint IN_DELETE_SELF = 0x00000400;
        public const uint IN_MOVE_SELF = 0x00000800;
        public const uint IN_Q_OVERFLOW = 0x00004000;
        public const uint IN_ISDIR = 0x40000000;

        // Linux futex syscall numbers and ops
#if X64
        const long SYS_futex = 202;
#else
        const long SYS_futex = 98;
#endif
        const int FUTEX_WAIT_PRIVATE = 128;
        const int FUTEX_WAKE_PRIVATE = 129;
#endif

        // Error & memory & locks
#if MACOS
        [LibraryImport(Lib, EntryPoint = "__error")] public static extern int* ErrorPtr();
        [LibraryImport(Lib, EntryPoint = "strerror_r")] public static extern int StrErrorR(int errnum, byte* buf, nuint buflen);
        [LibraryImport(Lib, EntryPoint = "os_unfair_lock_lock")] public static extern void UnfairLockLock(int* lockPtr);
        [LibraryImport(Lib, EntryPoint = "os_unfair_lock_unlock")] public static extern void UnfairLockUnlock(int* lockPtr);
        [LibraryImport(Lib, EntryPoint = "os_unfair_lock_trylock")] public static extern byte UnfairLockTryLock(int* lockPtr);
#else
        [LibraryImport(Lib, EntryPoint = "__errno_location")] public static extern int* ErrorPtr();
        [LibraryImport(Lib, EntryPoint = "__xpg_strerror_r")] public static extern int StrErrorR(int errnum, byte* buf, nuint buflen);
        [LibraryImport(Lib, EntryPoint = "syscall")] public static extern long SyscallFutex(long number, int* uaddr, int op, int val, void* timeout, void* uaddr2, int val3);
        [LibraryImport(Lib, EntryPoint = "gettid")] public static extern int GetTid();
        [LibraryImport(Lib, EntryPoint = "getrandom")] public static extern nint GetRandom(void* buf, nuint buflen, uint flags);
#endif
        [LibraryImport(Lib, EntryPoint = "malloc")] public static extern void* Malloc(nuint size);
        [LibraryImport(Lib, EntryPoint = "calloc")] public static extern void* Calloc(nuint count, nuint size);
        [LibraryImport(Lib, EntryPoint = "realloc")] public static extern void* Realloc(void* ptr, nuint size);
        [LibraryImport(Lib, EntryPoint = "free")] public static extern void Free(void* ptr);

        // Process / environment / identity / dynamic loader / stack trace
        [LibraryImport(Lib, EntryPoint = "_exit")] public static extern void ExitProcess(int status);
        [LibraryImport(Lib, EntryPoint = "getpid")] public static extern int GetPid();
        [LibraryImport(Lib, EntryPoint = "getuid")] public static extern uint GetUid();
        [LibraryImport(Lib, EntryPoint = "geteuid")] public static extern uint GetEUid();
        [LibraryImport(Lib, EntryPoint = "gethostname")] public static extern int GetHostName(byte* name, nuint len);
        [LibraryImport(Lib, EntryPoint = "uname")] public static extern int Uname(byte* buf);
        [LibraryImport(Lib, EntryPoint = "sysconf")] public static extern long SysConf(int name);
        [LibraryImport(Lib, EntryPoint = "getenv")] public static extern byte* GetEnv(byte* name);
        [LibraryImport(Lib, EntryPoint = "setenv")] public static extern int SetEnv(byte* name, byte* value, int overwrite);
        [LibraryImport(Lib, EntryPoint = "unsetenv")] public static extern int UnsetEnv(byte* name);
#if MACOS
        [LibraryImport(Lib, EntryPoint = "_NSGetEnviron")] public static extern byte*** NSGetEnviron();
        [LibraryImport(Lib, EntryPoint = "_NSGetArgc")] public static extern int* NSGetArgc();
        [LibraryImport(Lib, EntryPoint = "_NSGetArgv")] public static extern byte*** NSGetArgv();
        [LibraryImport(Lib, EntryPoint = "_NSGetExecutablePath")] public static extern int NSGetExecutablePath(byte* buf, uint* bufsize);
#endif
        [LibraryImport(Lib, EntryPoint = "getcwd")] public static extern byte* GetCwd(byte* buf, nuint size);
        [LibraryImport(Lib, EntryPoint = "chdir")] public static extern int ChDir(byte* path);
        [LibraryImport(Lib, EntryPoint = "dlopen")] public static extern nint DlOpen(byte* path, int mode);
        [LibraryImport(Lib, EntryPoint = "dlsym")] public static extern nint DlSym(nint handle, byte* symbol);
        [LibraryImport(Lib, EntryPoint = "dlclose")] public static extern int DlClose(nint handle);
        [LibraryImport(Lib, EntryPoint = "dladdr")] public static extern int DlAddr(nint addr, DarwinDlInfo* info);
        [LibraryImport(Lib, EntryPoint = "backtrace")] public static extern int Backtrace(nint* buffer, int size);

        // File descriptors & I/O
        [LibraryImport(Lib, EntryPoint = "open")] public static extern int Open(byte* path, int flags, uint mode);
        [LibraryImport(Lib, EntryPoint = "close")] public static extern int Close(int fd);
        [LibraryImport(Lib, EntryPoint = "read")] public static extern nint Read(int fd, void* buf, nuint count);
        [LibraryImport(Lib, EntryPoint = "write")] public static extern nint Write(int fd, void* buf, nuint count);
        [LibraryImport(Lib, EntryPoint = "pread")] public static extern nint PRead(int fd, void* buf, nuint count, long offset);
        [LibraryImport(Lib, EntryPoint = "pwrite")] public static extern nint PWrite(int fd, void* buf, nuint count, long offset);
        [LibraryImport(Lib, EntryPoint = "lseek")] public static extern long LSeek(int fd, long offset, int whence);
        [LibraryImport(Lib, EntryPoint = "ftruncate")] public static extern int FTruncate(int fd, long length);
        [LibraryImport(Lib, EntryPoint = "fsync")] public static extern int FSync(int fd);
        [LibraryImport(Lib, EntryPoint = "fcntl")] public static extern int FCntl(int fd, int cmd, nint arg);
        [LibraryImport(Lib, EntryPoint = "flock")] public static extern int FLock(int fd, int operation);
        [LibraryImport(Lib, EntryPoint = "isatty")] public static extern int IsATty(int fd);
        [LibraryImport(Lib, EntryPoint = "ioctl")] public static extern int IoCtl(int fd, nuint request, void* argp);
        [LibraryImport(Lib, EntryPoint = "tcgetattr")] public static extern int TcGetAttr(int fd, byte* termios);
        [LibraryImport(Lib, EntryPoint = "tcsetattr")] public static extern int TcSetAttr(int fd, int optionalActions, byte* termios);

        // File system metadata & directory operations (INODE64-aware on macOS x86_64)
#if MACOS && X64
        [LibraryImport(Lib, EntryPoint = "stat$INODE64")] public static extern int Stat(byte* path, DarwinStat* buf);
        [LibraryImport(Lib, EntryPoint = "lstat$INODE64")] public static extern int LStat(byte* path, DarwinStat* buf);
        [LibraryImport(Lib, EntryPoint = "fstat$INODE64")] public static extern int FStat(int fd, DarwinStat* buf);
        [LibraryImport(Lib, EntryPoint = "opendir$INODE64")] public static extern nint OpenDir(byte* name);
        [LibraryImport(Lib, EntryPoint = "readdir$INODE64")] public static extern byte* ReadDir(nint dirp);
        [LibraryImport(Lib, EntryPoint = "statfs$INODE64")] public static extern int StatFs(byte* path, byte* buf);
        [LibraryImport(Lib, EntryPoint = "getfsstat$INODE64")] public static extern int GetFsStat(byte* buf, int bufsize, int flags);
#elif MACOS
        [LibraryImport(Lib, EntryPoint = "stat")] public static extern int Stat(byte* path, DarwinStat* buf);
        [LibraryImport(Lib, EntryPoint = "lstat")] public static extern int LStat(byte* path, DarwinStat* buf);
        [LibraryImport(Lib, EntryPoint = "fstat")] public static extern int FStat(int fd, DarwinStat* buf);
        [LibraryImport(Lib, EntryPoint = "opendir")] public static extern nint OpenDir(byte* name);
        [LibraryImport(Lib, EntryPoint = "readdir")] public static extern byte* ReadDir(nint dirp);
        [LibraryImport(Lib, EntryPoint = "statfs")] public static extern int StatFs(byte* path, byte* buf);
        [LibraryImport(Lib, EntryPoint = "getfsstat")] public static extern int GetFsStat(byte* buf, int bufsize, int flags);
#else
        [LibraryImport(Lib, EntryPoint = "stat")] public static extern int Stat(byte* path, DarwinStat* buf);
        [LibraryImport(Lib, EntryPoint = "lstat")] public static extern int LStat(byte* path, DarwinStat* buf);
        [LibraryImport(Lib, EntryPoint = "fstat")] public static extern int FStat(int fd, DarwinStat* buf);
        [LibraryImport(Lib, EntryPoint = "opendir")] public static extern nint OpenDir(byte* name);
        [LibraryImport(Lib, EntryPoint = "readdir")] public static extern byte* ReadDir(nint dirp);
        [LibraryImport(Lib, EntryPoint = "statvfs")] public static extern int StatVfs(byte* path, LinuxStatVfs* buf);
        [LibraryImport(Lib, EntryPoint = "inotify_init1")] public static extern int InotifyInit1(int flags);
        [LibraryImport(Lib, EntryPoint = "inotify_add_watch")] public static extern int InotifyAddWatch(int fd, byte* pathname, uint mask);
        [LibraryImport(Lib, EntryPoint = "inotify_rm_watch")] public static extern int InotifyRmWatch(int fd, int wd);
#endif
        [LibraryImport(Lib, EntryPoint = "closedir")] public static extern int CloseDir(nint dirp);
        [LibraryImport(Lib, EntryPoint = "unlink")] public static extern int Unlink(byte* path);
        [LibraryImport(Lib, EntryPoint = "rename")] public static extern int Rename(byte* oldPath, byte* newPath);
        [LibraryImport(Lib, EntryPoint = "mkdir")] public static extern int MkDir(byte* path, uint mode);
        [LibraryImport(Lib, EntryPoint = "rmdir")] public static extern int RmDir(byte* path);
        [LibraryImport(Lib, EntryPoint = "chmod")] public static extern int ChMod(byte* path, uint mode);
        [LibraryImport(Lib, EntryPoint = "fchmod")] public static extern int FChMod(int fd, uint mode);
#if MACOS
        [LibraryImport(Lib, EntryPoint = "chflags")] public static extern int ChFlags(byte* path, uint flags);
#endif
        [LibraryImport(Lib, EntryPoint = "utimes")] public static extern int UTimes(byte* path, DarwinTimeVal* times);
        [LibraryImport(Lib, EntryPoint = "futimes")] public static extern int FUTimes(int fd, DarwinTimeVal* times);
        [LibraryImport(Lib, EntryPoint = "symlink")] public static extern int Symlink(byte* target, byte* linkPath);
        [LibraryImport(Lib, EntryPoint = "readlink")] public static extern nint ReadLink(byte* path, byte* buf, nuint bufsiz);
        [LibraryImport(Lib, EntryPoint = "realpath")] public static extern byte* RealPath(byte* path, byte* resolvedPath);
        [LibraryImport(Lib, EntryPoint = "access")] public static extern int Access(byte* path, int mode);

        // Memory mapping, clocks, pthreads, polling
        [LibraryImport(Lib, EntryPoint = "mmap")] public static extern void* MMap(void* addr, nuint len, int prot, int flags, int fd, long offset);
        [LibraryImport(Lib, EntryPoint = "munmap")] public static extern int MUnmap(void* addr, nuint len);
        [LibraryImport(Lib, EntryPoint = "msync")] public static extern int MSync(void* addr, nuint len, int flags);
#if MACOS
        [LibraryImport(Lib, EntryPoint = "kqueue")] public static extern int KQueue();
        [LibraryImport(Lib, EntryPoint = "kevent")] public static extern int KEvent(int kq, DarwinKEvent* changelist, int nchanges, DarwinKEvent* eventlist, int nevents, DarwinTimeSpec* timeout);
#endif
        [LibraryImport(Lib, EntryPoint = "clock_gettime")] public static extern int ClockGetTime(int clockId, DarwinTimeSpec* tp);
        [LibraryImport(Lib, EntryPoint = "nanosleep")] public static extern int NanoSleep(DarwinTimeSpec* rqtp, DarwinTimeSpec* rmtp);
        [LibraryImport(Lib, EntryPoint = "pthread_mutex_init")] public static extern int PthreadMutexInit(void* mutex, void* attr);
        [LibraryImport(Lib, EntryPoint = "pthread_mutex_destroy")] public static extern int PthreadMutexDestroy(void* mutex);
        [LibraryImport(Lib, EntryPoint = "pthread_mutex_lock")] public static extern int PthreadMutexLock(void* mutex);
        [LibraryImport(Lib, EntryPoint = "pthread_mutex_trylock")] public static extern int PthreadMutexTryLock(void* mutex);
        [LibraryImport(Lib, EntryPoint = "pthread_mutex_unlock")] public static extern int PthreadMutexUnlock(void* mutex);
        [LibraryImport(Lib, EntryPoint = "pthread_cond_init")] public static extern int PthreadCondInit(void* cond, void* attr);
        [LibraryImport(Lib, EntryPoint = "pthread_cond_destroy")] public static extern int PthreadCondDestroy(void* cond);
        [LibraryImport(Lib, EntryPoint = "pthread_cond_wait")] public static extern int PthreadCondWait(void* cond, void* mutex);
        [LibraryImport(Lib, EntryPoint = "pthread_cond_timedwait")] public static extern int PthreadCondTimedWait(void* cond, void* mutex, DarwinTimeSpec* abstime);
        [LibraryImport(Lib, EntryPoint = "pthread_cond_signal")] public static extern int PthreadCondSignal(void* cond);
        [LibraryImport(Lib, EntryPoint = "pthread_cond_broadcast")] public static extern int PthreadCondBroadcast(void* cond);
        [LibraryImport(Lib, EntryPoint = "poll")] public static extern int Poll(void* fds, uint nfds, int timeout);
#if MACOS
        [LibraryImport(Lib, EntryPoint = "arc4random_buf")] public static extern void Arc4RandomBuf(void* buf, nuint nbytes);
        [LibraryImport(Lib, EntryPoint = "pthread_threadid_np")] public static extern int PthreadThreadIdNp(nint thread, ulong* threadId);
#endif
        [LibraryImport(Lib, EntryPoint = "pthread_self")] public static extern nint PthreadSelf();
        [LibraryImport(Lib, EntryPoint = "pthread_attr_init")] public static extern int PthreadAttrInit(void* attr);
        [LibraryImport(Lib, EntryPoint = "pthread_attr_destroy")] public static extern int PthreadAttrDestroy(void* attr);
        [LibraryImport(Lib, EntryPoint = "pthread_attr_setstacksize")] public static extern int PthreadAttrSetStackSize(void* attr, nuint stacksize);
        [LibraryImport(Lib, EntryPoint = "pthread_create")] public static extern int PthreadCreate(nint* thread, void* attr, void* startRoutine, void* arg);
        [LibraryImport(Lib, EntryPoint = "pthread_join")] public static extern int PthreadJoin(nint thread, void** retval);
        [LibraryImport(Lib, EntryPoint = "pthread_detach")] public static extern int PthreadDetach(nint thread);
        [LibraryImport(Lib, EntryPoint = "sched_yield")] public static extern int SchedYield();

        // Processes & pipes (posix_spawnp, pipe, waitpid, kill)
        public const int SIGKILL = 9;
        public const int SIGPIPE = 13;
        public const int WNOHANG = 1;
        public const short POLLIN = 0x0001;
        public const short POLLOUT = 0x0004;
        public const short POLLERR = 0x0008;
        public const short POLLHUP = 0x0010;
        public const short POLLNVAL = 0x0020;

        [LibraryImport(Lib, EntryPoint = "signal")] public static extern nint Signal(int signum, nint handler);

        [LibraryImport(Lib, EntryPoint = "pipe")] public static extern int Pipe(int* fds);
        [LibraryImport(Lib, EntryPoint = "posix_spawn_file_actions_init")] public static extern int SpawnFileActionsInit(void* fileActions);
        [LibraryImport(Lib, EntryPoint = "posix_spawn_file_actions_destroy")] public static extern int SpawnFileActionsDestroy(void* fileActions);
        [LibraryImport(Lib, EntryPoint = "posix_spawn_file_actions_adddup2")] public static extern int SpawnFileActionsAddDup2(void* fileActions, int fildes, int newfildes);
        [LibraryImport(Lib, EntryPoint = "posix_spawn_file_actions_addclose")] public static extern int SpawnFileActionsAddClose(void* fileActions, int fildes);
        [LibraryImport(Lib, EntryPoint = "posix_spawn_file_actions_addchdir_np")] public static extern int SpawnFileActionsAddChDir(void* fileActions, byte* path);
        [LibraryImport(Lib, EntryPoint = "posix_spawnp")] public static extern int PosixSpawnP(int* pid, byte* file, void* fileActions, void* attrp, byte** argv, byte** envp);
        [LibraryImport(Lib, EntryPoint = "waitpid")] public static extern int WaitPid(int pid, int* status, int options);
        [LibraryImport(Lib, EntryPoint = "kill")] public static extern int Kill(int pid, int sig);

        // POSIX BSD sockets
#if MACOS
        public const int SO_NOSIGPIPE = 0x1022;
#else
        public const int MSG_NOSIGNAL = 0x4000;
#endif
        [LibraryImport(Lib, EntryPoint = "socket")] public static extern int Socket(int domain, int type, int protocol);
        [LibraryImport(Lib, EntryPoint = "bind")] public static extern int Bind(int sockfd, byte* addr, uint addrlen);
        [LibraryImport(Lib, EntryPoint = "listen")] public static extern int Listen(int sockfd, int backlog);
        [LibraryImport(Lib, EntryPoint = "accept")] public static extern int Accept(int sockfd, byte* addr, uint* addrlen);
        [LibraryImport(Lib, EntryPoint = "connect")] public static extern int Connect(int sockfd, byte* addr, uint addrlen);
        [LibraryImport(Lib, EntryPoint = "send")] public static extern nint Send(int sockfd, byte* buf, nuint len, int flags);
        [LibraryImport(Lib, EntryPoint = "recv")] public static extern nint Recv(int sockfd, byte* buf, nuint len, int flags);
        [LibraryImport(Lib, EntryPoint = "shutdown")] public static extern int Shutdown(int sockfd, int how);
        [LibraryImport(Lib, EntryPoint = "setsockopt")] public static extern int SetSockOpt(int sockfd, int level, int optname, byte* optval, uint optlen);
        [LibraryImport(Lib, EntryPoint = "getsockopt")] public static extern int GetSockOpt(int sockfd, int level, int optname, byte* optval, uint* optlen);
        [LibraryImport(Lib, EntryPoint = "getsockname")] public static extern int GetSockName(int sockfd, byte* addr, uint* addrlen);
        [LibraryImport(Lib, EntryPoint = "getpeername")] public static extern int GetPeerName(int sockfd, byte* addr, uint* addrlen);
        [LibraryImport(Lib, EntryPoint = "getaddrinfo")] public static extern int GetAddrInfo(byte* node, byte* service, byte* hints, nint* res);
        [LibraryImport(Lib, EntryPoint = "freeaddrinfo")] public static extern void FreeAddrInfo(nint res);
        [LibraryImport(Lib, EntryPoint = "inet_pton")] public static extern int InetPton(int af, byte* src, byte* dst);
        [LibraryImport(Lib, EntryPoint = "inet_ntop")] public static extern byte* InetNtop(int af, byte* src, byte* dst, uint size);

#if MACOS
        // CommonCrypto PBKDF2 (built into /usr/lib/libSystem.B.dylib on macOS)
        public const uint kCCPBKDF2 = 2;
        public const uint kCCPRFHmacAlgSHA1 = 1;
        public const uint kCCPRFHmacAlgSHA256 = 3;
        public const uint kCCPRFHmacAlgSHA384 = 4;
        public const uint kCCPRFHmacAlgSHA512 = 5;

        [LibraryImport(Lib, EntryPoint = "CCKeyDerivationPBKDF")]
        public static extern int CCKeyDerivationPBKDF(uint algorithm, byte* password, nuint passwordLen, byte* salt, nuint saltLen, uint prf, uint rounds, byte* derivedKey, nuint derivedKeyLen);
#endif

#if LINUX
        /// <summary>Fills buf with cryptographically strong random bytes via getrandom(2), falling back to /dev/urandom.</summary>
        public static void Arc4RandomBuf(void* buf, nuint nbytes)
        {
            byte* dst = (byte*)buf;
            nuint done = 0;
            while (done < nbytes)
            {
                nint n = GetRandom(dst + done, nbytes - done, 0);
                if (n > 0) { done += (nuint)n; continue; }
                if (n < 0 && Errno == EINTR) continue;
                break;
            }
            if (done < nbytes)
            {
                byte* devPath = stackalloc byte[13];
                devPath[0] = (byte)'/'; devPath[1] = (byte)'d'; devPath[2] = (byte)'e'; devPath[3] = (byte)'v';
                devPath[4] = (byte)'/'; devPath[5] = (byte)'u'; devPath[6] = (byte)'r'; devPath[7] = (byte)'a';
                devPath[8] = (byte)'n'; devPath[9] = (byte)'d'; devPath[10] = (byte)'o'; devPath[11] = (byte)'m';
                devPath[12] = 0;
                int fd = Open(devPath, O_RDONLY | O_CLOEXEC, 0);
                if (fd >= 0)
                {
                    try
                    {
                        while (done < nbytes)
                        {
                            nint n = Read(fd, dst + done, nbytes - done);
                            if (n > 0) { done += (nuint)n; continue; }
                            if (n < 0 && Errno == EINTR) continue;
                            break;
                        }
                    }
                    finally { Close(fd); }
                }
            }
        }
#endif

        /// <summary>Reads the entry name from a POSIX struct dirent returned by readdir(3).</summary>
        public static string ReadDirEntryName(byte* dent)
        {
#if MACOS
            // Darwin 64-bit struct dirent: d_namlen@18 (ushort), d_type@20 (byte), d_name@21.
            int nameLen = *(ushort*)(dent + 18);
            return FromUtf8(dent + 21, nameLen);
#else
            // Linux struct dirent: d_ino@0 (8), d_off@8 (8), d_reclen@16 (2), d_type@18 (1), d_name@19 (NUL-terminated).
            return FromUtf8(dent + 19);
#endif
        }

        /// <summary>Returns the process's live char** environ pointer.</summary>
        public static byte** GetEnviron()
        {
#if MACOS
            return *NSGetEnviron();
#else
            byte* sym = stackalloc byte[8];
            sym[0] = (byte)'e'; sym[1] = (byte)'n'; sym[2] = (byte)'v'; sym[3] = (byte)'i';
            sym[4] = (byte)'r'; sym[5] = (byte)'o'; sym[6] = (byte)'n'; sym[7] = 0;
            byte*** ptr = (byte***)DlSym(0, sym);
            return ptr != null ? *ptr : null;
#endif
        }

        public static long PerformanceFrequency() => 1_000_000_000L;

        public static long PerformanceCounter()
        {
            DarwinTimeSpec ts = default;
            ClockGetTime(CLOCK_MONOTONIC, &ts);
            return ts.TvSec * 1_000_000_000L + ts.TvNSec;
        }

        public static void SleepMs(uint milliseconds)
        {
            if (milliseconds == 0)
            {
                SchedYield();
                return;
            }
            if (milliseconds == uint.MaxValue)
            {
                DarwinTimeSpec forever = new DarwinTimeSpec { TvSec = 3600, TvNSec = 0 };
                while (true) NanoSleep(&forever, null);
            }
            DarwinTimeSpec req = new DarwinTimeSpec { TvSec = milliseconds / 1000u, TvNSec = (milliseconds % 1000u) * 1_000_000L };
            DarwinTimeSpec rem = default;
            while (NanoSleep(&req, &rem) != 0 && Errno == EINTR) req = rem;
        }

        /// <summary>Maps a POSIX errno to the corresponding .NET SocketError (Winsock) code.</summary>
        public static int ErrnoToSocketError(int err) => err switch
        {
            0 => 0,
            EINTR => 10004,
            EACCES => 10013,
            EFAULT => 10014,
            EINVAL => 10022,
            EMFILE => 10024,
            EAGAIN => 10035,        // EWOULDBLOCK == EAGAIN
#if MACOS
            36 => 10036,            // EINPROGRESS
            37 => 10037,            // EALREADY
            38 => 10038,            // ENOTSOCK
            39 => 10039,            // EDESTADDRREQ
            40 => 10040,            // EMSGSIZE
            41 => 10041,            // EPROTOTYPE
            42 => 10042,            // ENOPROTOOPT
            43 => 10043,            // EPROTONOSUPPORT
            44 => 10044,            // ESOCKTNOSUPPORT
            45 => 10045,            // EOPNOTSUPP
            46 => 10046,            // EPFNOSUPPORT
            47 => 10047,            // EAFNOSUPPORT
            48 => 10048,            // EADDRINUSE
            49 => 10049,            // EADDRNOTAVAIL
            50 => 10050,            // ENETDOWN
            51 => 10051,            // ENETUNREACH
            52 => 10052,            // ENETRESET
            53 => 10053,            // ECONNABORTED
            54 => 10054,            // ECONNRESET
            55 => 10055,            // ENOBUFS
            56 => 10056,            // EISCONN
            57 => 10057,            // ENOTCONN
            58 => 10058,            // ESHUTDOWN
            60 => 10060,            // ETIMEDOUT
            61 => 10061,            // ECONNREFUSED
            64 => 10064,            // EHOSTDOWN
            65 => 10065,            // EHOSTUNREACH
#else
            115 => 10036,           // EINPROGRESS
            114 => 10037,           // EALREADY
            88 => 10038,            // ENOTSOCK
            89 => 10039,            // EDESTADDRREQ
            90 => 10040,            // EMSGSIZE
            91 => 10041,            // EPROTOTYPE
            92 => 10042,            // ENOPROTOOPT
            93 => 10043,            // EPROTONOSUPPORT
            94 => 10044,            // ESOCKTNOSUPPORT
            95 => 10045,            // EOPNOTSUPP
            96 => 10046,            // EPFNOSUPPORT
            97 => 10047,            // EAFNOSUPPORT
            98 => 10048,            // EADDRINUSE
            99 => 10049,            // EADDRNOTAVAIL
            100 => 10050,           // ENETDOWN
            101 => 10051,           // ENETUNREACH
            102 => 10052,           // ENETRESET
            103 => 10053,           // ECONNABORTED
            104 => 10054,           // ECONNRESET
            105 => 10055,           // ENOBUFS
            106 => 10056,           // EISCONN
            107 => 10057,           // ENOTCONN
            108 => 10058,           // ESHUTDOWN
            110 => 10060,           // ETIMEDOUT
            111 => 10061,           // ECONNREFUSED
            112 => 10064,           // EHOSTDOWN
            113 => 10065,           // EHOSTUNREACH
#endif
            EPIPE => 10054,         // EPIPE -> ConnectionReset
            _ => -1,
        };

        public static uint CurrentThreadId()
        {
#if MACOS
            ulong tid = 0;
            PthreadThreadIdNp(0, &tid);
            return (uint)tid;
#else
            return (uint)GetTid();
#endif
        }

        public static int Errno => *ErrorPtr();

        public static void SetErrno(int value) => *ErrorPtr() = value;

        public static void AcquireLock(int* lockPtr)
        {
#if MACOS
            UnfairLockLock(lockPtr);
#else
            // 3-state futex lock (0 = unlocked, 1 = locked uncontended, 2 = locked with waiters).
            ref int word = ref Intrinsics.RefElement<int>(lockPtr, 0);
            int prev = Interlocked.CompareExchange(ref word, 1, 0);
            if (prev == 0) return;
            do
            {
                if (prev == 2 || Interlocked.CompareExchange(ref word, 2, 1) != 0)
                    SyscallFutex(SYS_futex, lockPtr, FUTEX_WAIT_PRIVATE, 2, null, null, 0);
                prev = Interlocked.CompareExchange(ref word, 2, 0);
            }
            while (prev != 0);
#endif
        }

        public static void ReleaseLock(int* lockPtr)
        {
#if MACOS
            UnfairLockUnlock(lockPtr);
#else
            ref int word = ref Intrinsics.RefElement<int>(lockPtr, 0);
            if (Interlocked.Exchange(ref word, 0) == 2)
                SyscallFutex(SYS_futex, lockPtr, FUTEX_WAKE_PRIVATE, 1, null, null, 0);
#endif
        }

        /// <summary>Encodes a managed string to a NUL-terminated UTF-8 byte array.</summary>
        public static byte[] ToUtf8(string text)
        {
            int count = Encoding.UTF8.GetByteCount(text);
            var bytes = new byte[count + 1];
            Encoding.UTF8.GetBytes(text, 0, text.Length, bytes, 0);
            bytes[count] = 0;
            return bytes;
        }

        /// <summary>Decodes a NUL-terminated UTF-8 C string.</summary>
        public static string FromUtf8(byte* ptr)
        {
            if (ptr == null) return "";
            int len = 0;
            while (ptr[len] != 0) len++;
            return FromUtf8(ptr, len);
        }

        /// <summary>Decodes a UTF-8 byte span of known length.</summary>
        public static string FromUtf8(byte* ptr, int length)
        {
            if (ptr == null || length <= 0) return "";
            return Encoding.UTF8.GetString(ptr, length);
        }

        /// <summary>Formats a POSIX errno into a human-readable string via strerror_r.</summary>
        public static string ErrorText(int errno)
        {
            byte* buf = stackalloc byte[256];
            if (StrErrorR(errno, buf, 256) == 0) return FromUtf8(buf);
            return "POSIX error " + errno;
        }

        /// <summary>Maps a POSIX errno to the corresponding .NET exception type, matching .NET 10 on Unix.</summary>
        public static Exception PosixFailure(int errno, string? path = null, bool isDirectory = false)
        {
            var detail = ErrorText(errno);
            var suffix = string.IsNullOrEmpty(path) ? detail : "'" + path + "': " + detail;
            return errno switch
            {
                ENOENT => isDirectory
                    ? new DirectoryNotFoundException(string.IsNullOrEmpty(path) ? "Could not find a part of the path." : "Could not find a part of the path '" + path + "'.")
                    : new FileNotFoundException(string.IsNullOrEmpty(path) ? "Unable to find the specified file." : "Could not find file '" + path + "'.", path),
                ENOTDIR => new DirectoryNotFoundException(string.IsNullOrEmpty(path) ? "Could not find a part of the path." : "Could not find a part of the path '" + path + "'."),
                EACCES or EPERM => new UnauthorizedAccessException("Access to the path " + suffix + " is denied."),
                ENAMETOOLONG => new PathTooLongException("The path is too long: " + suffix),
                ENOMEM => new OutOfMemoryException(detail),
                EOPNOTSUPP => new NotSupportedException(detail),
                _ => new IOException(suffix, unchecked((int)(0x80070000 | (uint)errno))),
            };
        }

        /// <summary>Converts a Unix epoch (seconds + nanoseconds) to .NET UTC ticks (since 0001-01-01).</summary>
        public static long UnixTimeToUtcTicks(long seconds, long nanoseconds) =>
            621355968000000000L + seconds * 10_000_000L + nanoseconds / 100L;

        /// <summary>Converts .NET UTC ticks to DarwinTimeVal (seconds + microseconds since 1970-01-01).</summary>
        public static DarwinTimeVal UtcTicksToTimeVal(long utcTicks)
        {
            long diff = utcTicks - 621355968000000000L;
            long sec = diff / 10_000_000L;
            long rem = diff % 10_000_000L;
            if (rem < 0)
            {
                sec--;
                rem += 10_000_000L;
            }
            return new DarwinTimeVal { TvSec = sec, TvUSec = (int)(rem / 10L) };
        }

        /// <summary>Maps POSIX struct stat mode/flags to .NET FileAttributes.</summary>
        public static FileAttributes AttributesFromStat(in DarwinStat st, string? fileName = null)
        {
            FileAttributes attrs = 0;
            ushort fmt = (ushort)(st.Mode & S_IFMT);
            if (fmt == S_IFDIR) attrs |= FileAttributes.Directory;
            if (fmt == S_IFLNK) attrs |= FileAttributes.ReparsePoint;
#if MACOS
            if ((st.Mode & 0x92) == 0 || (st.Flags & UF_IMMUTABLE) != 0) attrs |= FileAttributes.ReadOnly;
            if ((st.Flags & UF_HIDDEN) != 0 || (!string.IsNullOrEmpty(fileName) && fileName[0] == '.' && fileName != "." && fileName != ".."))
                attrs |= FileAttributes.Hidden;
#else
            if ((st.Mode & 0x92) == 0) attrs |= FileAttributes.ReadOnly;
            if (!string.IsNullOrEmpty(fileName) && fileName[0] == '.' && fileName != "." && fileName != "..")
                attrs |= FileAttributes.Hidden;
#endif
            return attrs == 0 ? FileAttributes.Normal : attrs;
        }
    }
}

#endif
