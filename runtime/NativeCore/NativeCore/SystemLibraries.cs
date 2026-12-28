// The system's functions of other libraries than kernel32 that Environment's members call as .NET's do (TO-DO "Native C#:
// Environment's Members"): the frontend lowers each class's extern methods to functions of its library (NativeCore.SystemLibraryOf),
// as Kernel32's are kernel32's. Structures go by pointer, as bytes.
#nullable enable

namespace NativeCore
{
    /// <summary>advapi32's: the process's token, for IsPrivilegedProcess, an account's domain, for UserDomainName, and the registry, for the variables of the user and the machine.</summary>
    static unsafe class Advapi32
    {
        [NeverCallsBack] public static extern int OpenProcessToken(nint process, uint desiredAccess, nint* token);
        [NeverCallsBack] public static extern int GetTokenInformation(nint token, int informationClass, void* information, uint length, uint* returnLength);
        [NeverCallsBack] public static extern int LookupAccountNameW(char* systemName, char* accountName, byte* sid, uint* sidLength, char* domainName, uint* domainLength, uint* use);
        // File.Encrypt and Decrypt (TO-DO "Native C#: The Surface Report's Rest"; FileHandles.cs).
        [NeverCallsBack] public static extern int EncryptFileW(char* fileName);
        [NeverCallsBack] public static extern int DecryptFileW(char* fileName, uint reserved);
        // The registry's environment keys, for Environment's variables of the user and the machine (TO-DO "Native C#:
        // Environment's Variables of the User and the Machine"; EnvironmentRegistry).
        [NeverCallsBack] public static extern int RegOpenKeyExW(nint key, char* subKey, uint options, uint desiredAccess, nint* result);
        [NeverCallsBack] public static extern int RegQueryValueExW(nint key, char* valueName, uint* reserved, uint* type, byte* data, uint* dataLength);
        [NeverCallsBack] public static extern int RegSetValueExW(nint key, char* valueName, uint reserved, uint type, byte* data, uint dataLength);
        [NeverCallsBack] public static extern int RegDeleteValueW(nint key, char* valueName);
        [NeverCallsBack] public static extern int RegEnumValueW(nint key, uint index, char* valueName, uint* valueNameLength, uint* reserved, uint* type, byte* data, uint* dataLength);
        [NeverCallsBack] public static extern int RegCloseKey(nint key);
        // The registry's time zones, their subkeys (TO-DO "Native C#: TimeZoneInfo"; TimeZoneInfo.Windows.cs).
        [NeverCallsBack] public static extern int RegEnumKeyExW(nint key, uint index, char* name, uint* nameLength, uint* reserved, char* className, uint* classLength, long* lastWriteTime);
    }

    /// <summary>secur32's: the user's name as DOMAIN\user, and Windows Schannel SSPI for SslStream.</summary>
    static unsafe class Secur32
    {
        [NeverCallsBack] public static extern byte GetUserNameExW(int nameFormat, char* buffer, uint* size);
        [NeverCallsBack] public static extern int AcquireCredentialsHandleW(char* principal, char* package, uint credentialUse, void* logonId, void* authData, void* getKeyFn, void* getKeyArg, nint* credential, long* expiry);
        [NeverCallsBack] public static extern int FreeCredentialsHandle(nint* credential);
        [NeverCallsBack] public static extern int InitializeSecurityContextW(nint* credential, nint* context, char* targetName, uint contextReq, uint reserved1, uint targetDataRep, void* input, uint reserved2, nint* newContext, void* output, uint* contextAttr, long* expiry);
        [NeverCallsBack] public static extern int DeleteSecurityContext(nint* context);
        [NeverCallsBack] public static extern int FreeContextBuffer(void* contextBuffer);
        [NeverCallsBack] public static extern int QueryContextAttributesW(nint* context, uint attribute, void* buffer);
        [NeverCallsBack] public static extern int EncryptMessage(nint* context, uint qop, void* message, uint messageSeqNo);
        [NeverCallsBack] public static extern int DecryptMessage(nint* context, void* message, uint messageSeqNo, uint* qop);
        [NeverCallsBack] public static extern int ApplyControlToken(nint* context, void* input);
    }

    /// <summary>crypt32's: certificate chain validation and context release for SslStream.</summary>
    static unsafe class Crypt32
    {
        [NeverCallsBack] public static extern int CertFreeCertificateContext(nint certContext);
        [NeverCallsBack] public static extern int CertGetCertificateChain(nint chainEngine, nint certContext, void* time, nint additionalStore, void* chainPara, uint flags, void* reserved, nint* chainContext);
        [NeverCallsBack] public static extern void CertFreeCertificateChain(nint chainContext);
        [NeverCallsBack] public static extern int CertVerifyCertificateChainPolicy(nint policyOid, nint chainContext, void* policyPara, void* policyStatus);
    }

    /// <summary>shell32's: a known folder's path, for GetFolderPath.</summary>
    static unsafe class Shell32
    {
        public static extern int SHGetKnownFolderPath(byte* folderId, uint flags, nint token, char** path);
    }

    /// <summary>ole32's: COM apartment initialization and the memory SHGetKnownFolderPath gives its path in.</summary>
    static unsafe class Ole32
    {
        public static extern void CoTaskMemFree(void* memory);
        public static extern int CoInitializeEx(void* reserved, uint coInit);
        public static extern void CoUninitialize();
    }

    /// <summary>ntdll's: Windows' version, for OSVersion.</summary>
    static unsafe class NtDll
    {
        [NeverCallsBack] public static extern int RtlGetVersion(byte* versionInformation);
        // A handle's options, for SafeFileHandle.IsAsync (TO-DO "Native C#: The Surface Report's Rest"; FileHandles.cs).
        [NeverCallsBack] public static extern int NtQueryInformationFile(nint fileHandle, byte* ioStatusBlock, void* fileInformation, uint length, int fileInformationClass);
        [NeverCallsBack] public static extern uint RtlNtStatusToDosError(int status);
    }
}
