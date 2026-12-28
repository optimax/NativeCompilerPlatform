unit Winapi.ActiveX;

{ Delphi's Winapi.ActiveX (TO-DO-PAS "Native Pascal: COM's Remaining Parts"): the declarations of COM that programs use
  most, so that a program whose uses clause names ActiveX or Winapi.ActiveX compiles unchanged. The types (TCLSID, TIID,
  Largeint, LargeUInt, TOleChar, POleStr, TStatStg), the constants (CLSCTX_, REGCLS_, COINIT_, STGM_, STGTY_,
  STREAM_SEEK_, LOCK_, STATFLAG_, STGC_, MEMCTX_, ROTFLAGS_, BIND_ and MKSYS_), the interfaces (IClassFactory, IMalloc,
  ISequentialStream, IStream, IEnumString, IPersist, IPersistStream, IPersistFile; IBindCtx, IMoniker, IEnumMoniker,
  IRunningObjectTable and IEnumUnknown, TO-DO-PAS "Native Pascal: COM's Out IUnknowns and the Rest of Winapi.ActiveX"; and
  IErrorInfo, ICreateErrorInfo and ISupportErrorInfo) and their IDs, and the routines of ole32 and oleaut32 that create,
  find and name COM objects, manage their memory, make monikers and bind contexts, find the running object table, and
  describe failures, as external routines under Delphi's names; and the automation types Delphi's Windows units name
  (SYSINT, TOleEnum, TBStr, OLE_COLOR, TClipFormat, TBorderWidths, TSafeArray, TDecimal, TVariantArg). Written for Native
  Pascal from Windows' documented declarations: nothing in it is copied from Delphi's run-time library. }

interface

uses
  Winapi.Windows;

const
  ole32 = 'ole32.dll';

type
  TCLSID = TGUID;
  TIID = TGUID;
  PCLSID = ^TCLSID;
  PIID = ^TIID;
  Largeint = Int64;
  LargeUInt = UInt64;
  PLargeint = ^Largeint;
  PLargeUInt = ^LargeUInt;
  TOleChar = WideChar;
  POleStr = PWideChar;
  PPOleStr = ^POleStr;

  { A storage's or a stream's description (Stat), its name allocated by CoTaskMemAlloc unless STATFLAG_NONAME. }
  tagSTATSTG = record
    pwcsName: POleStr;
    dwType: DWORD;
    cbSize: LargeUInt;
    mtime: TFileTime;
    ctime: TFileTime;
    atime: TFileTime;
    grfMode: DWORD;
    grfLocksSupported: DWORD;
    clsid: TCLSID;
    grfStateBits: DWORD;
    reserved: DWORD;
  end;
  TStatStg = tagSTATSTG;
  STATSTG = tagSTATSTG;
  PStatStg = ^TStatStg;

  { The automation types Delphi's Windows units name (TO-DO-PAS "Compile VCL: Microsoft's Windows Metadata and the
    Winapi Units Generated From It"): IDL's integers, a BSTR's pointer, an enumeration's value, a colour, a clipboard
    format, a frame's border widths. }
  SYSINT = Integer;
  SYSUINT = Cardinal;
  TOleEnum = type Cardinal;
  TBStr = POleStr;
  PBStr = ^TBStr;
  OLE_COLOR = DWORD;
  TClipFormat = Word;
  PClipFormat = ^TClipFormat;
  BORDERWIDTHS = TRect;
  TBorderWidths = BORDERWIDTHS;
  PBorderWidths = ^TBorderWidths;
  TOleBool = WordBool;
  TOleDate = Double;

  { A safe array's descriptor: its dimensions' count, its features, its elements' size, its locks, its data, and a bound
    for each dimension (as many as cDims, the last first). }
  TSafeArrayBound = record
    cElements: Cardinal;
    lLbound: Longint;
  end;
  PSafeArrayBound = ^TSafeArrayBound;
  TSafeArray = record
    cDims: Word;
    fFeatures: Word;
    cbElements: Cardinal;
    cLocks: Cardinal;
    pvData: Pointer;
    rgsabound: array[0..0] of TSafeArrayBound;
  end;
  PSafeArray = ^TSafeArray;
  SAFEARRAYBOUND = TSafeArrayBound;
  SAFEARRAY = TSafeArray;

  { A DECIMAL: a 96-bit integer, its scale (the power of ten it is divided by) and its sign; packed, so that its fields
    are where C's are (Hi32 at 4, Lo64 at 8; 16 bytes), as a record's variant part would not have them. }
  TDecimal = packed record
    wReserved: Word;
    case Integer of
      0: (scale: Byte; sign: Byte; Hi32: Cardinal;
        case Integer of
          0: (Lo32: Cardinal; Mid32: Cardinal);
          1: (Lo64: UInt64));
      1: (signscale: Word);
  end;
  PDecimal = ^TDecimal;
  DECIMAL = TDecimal;

  { A VARIANTARG, an automation argument: its type (VT_), then its value as that type gives it, or a pointer to it
    (VT_BYREF), the fields named as Delphi's. }
  TVariantArg = record
    vt: TVarType;
    wReserved1: Word;
    wReserved2: Word;
    wReserved3: Word;
    case Integer of
      0: (bVal: Byte);
      1: (iVal: SmallInt);
      2: (lVal: Longint);
      3: (fltVal: Single);
      4: (dblVal: Double);
      5: (vbool: TOleBool);
      6: (scode: HRESULT);
      7: (cyVal: Currency);
      8: (date: TOleDate);
      9: (bstrVal: PWideChar);
      10: (unkVal: Pointer);
      11: (dispVal: Pointer);
      12: (parray: PSafeArray);
      13: (pbVal: PByte);
      14: (piVal: PSmallInt);
      15: (plVal: PLongint);
      16: (pfltVal: PSingle);
      17: (pdblVal: PDouble);
      18: (pbool: ^TOleBool);
      19: (pscode: ^HRESULT);
      20: (pcyVal: PCurrency);
      21: (pdate: ^TOleDate);
      22: (pbstrVal: PWideString);
      23: (punkVal: ^IUnknown);
      24: (pdispVal: ^IDispatch);
      25: (pparray: ^PSafeArray);
      26: (pvarVal: PVariant);
      27: (byRef: Pointer);
      28: (cVal: AnsiChar);
      29: (uiVal: Word);
      30: (ulVal: Cardinal);
      31: (llVal: Int64);
      32: (ullVal: UInt64);
      33: (intVal: Integer);
      34: (uintVal: Cardinal);
      35: (pdecVal: PDecimal);
      36: (pcVal: PAnsiChar);
      37: (puiVal: PWord);
      38: (pulVal: PCardinal);
      39: (pintVal: PInteger);
      40: (puintVal: PCardinal);
      41: (pllVal: PInt64);
      42: (pullVal: PUInt64);
      43: (pvRecord: Pointer; pRecInfo: Pointer);
  end;
  PVariantArg = ^TVariantArg;

const
  { Where a class's objects run (CoCreateInstance, CoGetClassObject). }
  CLSCTX_INPROC_SERVER = $1;
  CLSCTX_INPROC_HANDLER = $2;
  CLSCTX_LOCAL_SERVER = $4;
  CLSCTX_REMOTE_SERVER = $10;
  CLSCTX_INPROC = CLSCTX_INPROC_SERVER or CLSCTX_INPROC_HANDLER;
  CLSCTX_SERVER = CLSCTX_INPROC_SERVER or CLSCTX_LOCAL_SERVER or CLSCTX_REMOTE_SERVER;
  CLSCTX_ALL = CLSCTX_INPROC_SERVER or CLSCTX_INPROC_HANDLER or CLSCTX_LOCAL_SERVER or CLSCTX_REMOTE_SERVER;

  { How a class's object registered by CoRegisterClassObject serves the requests for its objects. }
  REGCLS_SINGLEUSE = 0;
  REGCLS_MULTIPLEUSE = 1;
  REGCLS_MULTI_SEPARATE = 2;
  REGCLS_SUSPENDED = 4;

  { A thread's apartment (CoInitializeEx). }
  COINIT_MULTITHREADED = 0;
  COINIT_APARTMENTTHREADED = 2;
  COINIT_DISABLE_OLE1DDE = 4;
  COINIT_SPEED_OVER_MEMORY = 8;

  { How a storage or a stream is opened. }
  STGM_DIRECT = $0;
  STGM_TRANSACTED = $10000;
  STGM_SIMPLE = $8000000;
  STGM_READ = $0;
  STGM_WRITE = $1;
  STGM_READWRITE = $2;
  STGM_SHARE_DENY_NONE = $40;
  STGM_SHARE_DENY_READ = $30;
  STGM_SHARE_DENY_WRITE = $20;
  STGM_SHARE_EXCLUSIVE = $10;
  STGM_PRIORITY = $40000;
  STGM_DELETEONRELEASE = $4000000;
  STGM_NOSCRATCH = $100000;
  STGM_CREATE = $1000;
  STGM_CONVERT = $20000;
  STGM_FAILIFTHERE = $0;

  { TStatStg's dwType. }
  STGTY_STORAGE = 1;
  STGTY_STREAM = 2;
  STGTY_LOCKBYTES = 3;
  STGTY_PROPERTY = 4;

  { IStream.Seek's origins. }
  STREAM_SEEK_SET = 0;
  STREAM_SEEK_CUR = 1;
  STREAM_SEEK_END = 2;

  { IStream.LockRegion's kinds. }
  LOCK_WRITE = 1;
  LOCK_EXCLUSIVE = 2;
  LOCK_ONLYONCE = 4;

  { IStream.Stat's flags. }
  STATFLAG_DEFAULT = 0;
  STATFLAG_NONAME = 1;
  STATFLAG_NOOPEN = 2;

  { IStream.Commit's flags. }
  STGC_DEFAULT = 0;
  STGC_OVERWRITE = 1;
  STGC_ONLYIFCURRENT = 2;
  STGC_DANGEROUSLYCOMMITMERELYTODISKCACHE = 4;

  { CoGetMalloc's context. }
  MEMCTX_TASK = 1;

  { IRunningObjectTable.Register's flags. }
  ROTFLAGS_REGISTRATIONKEEPSALIVE = 1;
  ROTFLAGS_ALLOWANYCLIENT = 2;

  { TBindOpts' grfFlags. }
  BIND_MAYBOTHERUSER = 1;
  BIND_JUSTTESTEXISTENCE = 2;

  { IMoniker.IsSystemMoniker's kinds. }
  MKSYS_NONE = 0;
  MKSYS_GENERICCOMPOSITE = 1;
  MKSYS_FILEMONIKER = 2;
  MKSYS_ANTIMONIKER = 3;
  MKSYS_ITEMMONIKER = 4;
  MKSYS_POINTERMONIKER = 5;
  MKSYS_CLASSMONIKER = 7;

type
  { A bind context's options (IBindCtx.SetBindOptions, GetBindOptions), cbStruct its size. }
  tagBIND_OPTS = record
    cbStruct: Longint;
    grfFlags: Longint;
    grfMode: Longint;
    dwTickCountDeadline: Longint;
  end;
  TBindOpts = tagBIND_OPTS;
  BIND_OPTS = tagBIND_OPTS;
  PBindOpts = ^TBindOpts;

  IStream = interface;
  IBindCtx = interface;
  IMoniker = interface;
  IEnumMoniker = interface;
  IRunningObjectTable = interface;
  PIMoniker = ^IMoniker;

  { The object that makes a class's objects (CoGetClassObject). }
  IClassFactory = interface(IUnknown)
    ['{00000001-0000-0000-C000-000000000046}']
    function CreateInstance(const unkOuter: IUnknown; const iid: TIID; out obj): HResult; stdcall;
    function LockServer(fLock: BOOL): HResult; stdcall;
  end;

  { COM's allocator (CoGetMalloc), whose memory CoTaskMemAlloc and CoTaskMemFree manage too. }
  IMalloc = interface(IUnknown)
    ['{00000002-0000-0000-C000-000000000046}']
    function Alloc(cb: NativeUInt): Pointer; stdcall;
    function Realloc(pv: Pointer; cb: NativeUInt): Pointer; stdcall;
    procedure Free(pv: Pointer); stdcall;
    function GetSize(pv: Pointer): NativeUInt; stdcall;
    function DidAlloc(pv: Pointer): Integer; stdcall;
    procedure HeapMinimize; stdcall;
  end;

  { A stream read and written in order. }
  ISequentialStream = interface(IUnknown)
    ['{0C733A30-2A1C-11CE-ADE5-00AA0044773D}']
    function Read(pv: Pointer; cb: FixedUInt; pcbRead: PFixedUInt): HResult; stdcall;
    function Write(pv: Pointer; cb: FixedUInt; pcbWritten: PFixedUInt): HResult; stdcall;
  end;

  { A stream that seeks, copies, locks and describes itself. }
  IStream = interface(ISequentialStream)
    ['{0000000C-0000-0000-C000-000000000046}']
    function Seek(dlibMove: Largeint; dwOrigin: DWORD; out libNewPosition: LargeUInt): HResult; stdcall;
    function SetSize(libNewSize: LargeUInt): HResult; stdcall;
    function CopyTo(stm: IStream; cb: LargeUInt; out cbRead: LargeUInt; out cbWritten: LargeUInt): HResult; stdcall;
    function Commit(grfCommitFlags: DWORD): HResult; stdcall;
    function Revert: HResult; stdcall;
    function LockRegion(libOffset: LargeUInt; cb: LargeUInt; dwLockType: DWORD): HResult; stdcall;
    function UnlockRegion(libOffset: LargeUInt; cb: LargeUInt; dwLockType: DWORD): HResult; stdcall;
    function Stat(out statstg: TStatStg; grfStatFlag: DWORD): HResult; stdcall;
    function Clone(out stm: IStream): HResult; stdcall;
  end;

  { Strings enumerated (an autocomplete's), each allocated by CoTaskMemAlloc and freed by the caller. }
  IEnumString = interface(IUnknown)
    ['{00000101-0000-0000-C000-000000000046}']
    function Next(celt: Longint; out elt; pceltFetched: PLongint): HResult; stdcall;
    function Skip(celt: Longint): HResult; stdcall;
    function Reset: HResult; stdcall;
    function Clone(out enm: IEnumString): HResult; stdcall;
  end;

  { An object that saves itself, and its class. }
  IPersist = interface(IUnknown)
    ['{0000010C-0000-0000-C000-000000000046}']
    function GetClassID(out classID: TCLSID): HResult; stdcall;
  end;

  IPersistStream = interface(IPersist)
    ['{00000109-0000-0000-C000-000000000046}']
    function IsDirty: HResult; stdcall;
    function Load(const stm: IStream): HResult; stdcall;
    function Save(const stm: IStream; fClearDirty: BOOL): HResult; stdcall;
    function GetSizeMax(out cbSize: LargeUInt): HResult; stdcall;
  end;

  IPersistFile = interface(IPersist)
    ['{0000010B-0000-0000-C000-000000000046}']
    function IsDirty: HResult; stdcall;
    function Load(pszFileName: POleStr; dwMode: Longint): HResult; stdcall;
    function Save(pszFileName: POleStr; fRemember: BOOL): HResult; stdcall;
    function SaveCompleted(pszFileName: POleStr): HResult; stdcall;
    function GetCurFile(out pszFileName: POleStr): HResult; stdcall;
  end;

  { The objects a binding through monikers uses, its options and its named objects (CreateBindCtx). }
  IBindCtx = interface(IUnknown)
    ['{0000000E-0000-0000-C000-000000000046}']
    function RegisterObjectBound(const unk: IUnknown): HResult; stdcall;
    function RevokeObjectBound(const unk: IUnknown): HResult; stdcall;
    function ReleaseBoundObjects: HResult; stdcall;
    function SetBindOptions([Ref] const bindopts: TBindOpts): HResult; stdcall;
    function GetBindOptions(var bindopts: TBindOpts): HResult; stdcall;
    function GetRunningObjectTable(out rot: IRunningObjectTable): HResult; stdcall;
    function RegisterObjectParam(pszKey: POleStr; const unk: IUnknown): HResult; stdcall;
    function GetObjectParam(pszKey: POleStr; out unk: IUnknown): HResult; stdcall;
    function EnumObjectParam(out Enum: IEnumString): HResult; stdcall;
    function RevokeObjectParam(pszKey: POleStr): HResult; stdcall;
  end;

  { A name of an object, which finds the object (CreateItemMoniker, CreateFileMoniker, MkParseDisplayName). }
  IMoniker = interface(IPersistStream)
    ['{0000000F-0000-0000-C000-000000000046}']
    function BindToObject(const bc: IBindCtx; const mkToLeft: IMoniker; [Ref] const iidResult: TIID; out vResult): HResult; stdcall;
    function BindToStorage(const bc: IBindCtx; const mkToLeft: IMoniker; [Ref] const iid: TIID; out vObj): HResult; stdcall;
    function Reduce(const bc: IBindCtx; dwReduceHowFar: Longint; mkToLeft: PIMoniker; out mkReduced: IMoniker): HResult; stdcall;
    function ComposeWith(const mkRight: IMoniker; fOnlyIfNotGeneric: BOOL; out mkComposite: IMoniker): HResult; stdcall;
    function Enum(fForward: BOOL; out enumMoniker: IEnumMoniker): HResult; stdcall;
    function IsEqual(const mkOtherMoniker: IMoniker): HResult; stdcall;
    function Hash(out dwHash: Longint): HResult; stdcall;
    function IsRunning(const bc: IBindCtx; const mkToLeft: IMoniker; const mkNewlyRunning: IMoniker): HResult; stdcall;
    function GetTimeOfLastChange(const bc: IBindCtx; const mkToLeft: IMoniker; out filetime: TFileTime): HResult; stdcall;
    function Inverse(out mk: IMoniker): HResult; stdcall;
    function CommonPrefixWith(const mkOther: IMoniker; out mkPrefix: IMoniker): HResult; stdcall;
    function RelativePathTo(const mkOther: IMoniker; out mkRelPath: IMoniker): HResult; stdcall;
    function GetDisplayName(const bc: IBindCtx; const mkToLeft: IMoniker; out pszDisplayName: POleStr): HResult; stdcall;
    function ParseDisplayName(const bc: IBindCtx; const mkToLeft: IMoniker; pszDisplayName: POleStr; out chEaten: Longint;
      out mkOut: IMoniker): HResult; stdcall;
    function IsSystemMoniker(out dwMksys: Longint): HResult; stdcall;
  end;

  { The monikers of a composite or of the running object table, in turn. }
  IEnumMoniker = interface(IUnknown)
    ['{00000102-0000-0000-C000-000000000046}']
    function Next(celt: Longint; out elt; pceltFetched: PLongint): HResult; stdcall;
    function Skip(celt: Longint): HResult; stdcall;
    function Reset: HResult; stdcall;
    function Clone(out enm: IEnumMoniker): HResult; stdcall;
  end;

  { The objects running on the machine, each registered under its moniker (GetRunningObjectTable). }
  IRunningObjectTable = interface(IUnknown)
    ['{00000010-0000-0000-C000-000000000046}']
    function Register(grfFlags: Longint; const unkObject: IUnknown; const mkObjectName: IMoniker; out dwRegister: Longint): HResult; stdcall;
    function Revoke(dwRegister: Longint): HResult; stdcall;
    function IsRunning(const mkObjectName: IMoniker): HResult; stdcall;
    function GetObject(const mkObjectName: IMoniker; out unkObject: IUnknown): HResult; stdcall;
    function NoteChangeTime(dwRegister: Longint; [Ref] const filetime: TFileTime): HResult; stdcall;
    function GetTimeOfLastChange(const mkObjectName: IMoniker; out filetime: TFileTime): HResult; stdcall;
    function EnumRunning(out enumMoniker: IEnumMoniker): HResult; stdcall;
  end;

  { Objects' IUnknowns in turn: Next stores up to celt references where elt is. }
  IEnumUnknown = interface(IUnknown)
    ['{00000100-0000-0000-C000-000000000046}']
    function Next(celt: Longint; out elt; pceltFetched: PLongint): HResult; stdcall;
    function Skip(celt: Longint): HResult; stdcall;
    function Reset: HResult; stdcall;
    function Clone(out enm: IEnumUnknown): HResult; stdcall;
  end;

  { A COM object's description of its last failure (GetErrorInfo), the strings BSTRs. }
  IErrorInfo = interface(IUnknown)
    ['{1CF2B120-547D-101B-8E65-08002B2BD119}']
    function GetGUID(out guid: TGUID): HResult; stdcall;
    function GetSource(out bstrSource: WideString): HResult; stdcall;
    function GetDescription(out bstrDescription: WideString): HResult; stdcall;
    function GetHelpFile(out bstrHelpFile: WideString): HResult; stdcall;
    function GetHelpContext(out dwHelpContext: Longint): HResult; stdcall;
  end;

  { The description of a failure made (CreateErrorInfo), then given to the thread (SetErrorInfo) as an IErrorInfo. }
  ICreateErrorInfo = interface(IUnknown)
    ['{22F03340-547D-101B-8E65-08002B2BD119}']
    function SetGUID([Ref] const guid: TGUID): HResult; stdcall;
    function SetSource(szSource: POleStr): HResult; stdcall;
    function SetDescription(szDescription: POleStr): HResult; stdcall;
    function SetHelpFile(szHelpFile: POleStr): HResult; stdcall;
    function SetHelpContext(dwHelpContext: Longint): HResult; stdcall;
  end;

  { Whether an object describes its failures of an interface's methods. }
  ISupportErrorInfo = interface(IUnknown)
    ['{DF0B3D60-548F-101B-8E65-08002B2BD119}']
    function InterfaceSupportsErrorInfo(const iid: TIID): HResult; stdcall;
  end;

  { OLE's data transfer, drag and drop, embedding, property sets and services (TO-DO-PAS "Compile VCL: COM's Interfaces
    in Winapi.ActiveX"): the interfaces Delphi declares here that the VCL names, with Delphi's signatures, and the
    records they take. }
  TFmtID = TGUID;
  PFmtID = ^TFmtID;
  TPropID = ULONG;
  PPropID = ^TPropID;
  SCODE = Longint;
  PSCODE = ^SCODE;
  PHResult = ^HResult;
  TSNB = ^POleStr;

  { The device a format's data is rendered for, its names at the offsets given into tdData. }
  tagDVTARGETDEVICE = record
    tdSize: Longint;
    tdDriverNameOffset, tdDeviceNameOffset, tdPortNameOffset, tdExtDevmodeOffset: Word;
    tdData: array[0..0] of Byte;
  end;
  TDVTargetDevice = tagDVTARGETDEVICE;
  DVTARGETDEVICE = tagDVTARGETDEVICE;
  PDVTargetDevice = ^TDVTargetDevice;

  { A clipboard format with its device, aspect, page and medium. }
  tagFORMATETC = record
    cfFormat: TClipFormat;
    ptd: PDVTargetDevice;
    dwAspect, lindex, tymed: Longint;
  end;
  TFormatEtc = tagFORMATETC;
  FORMATETC = tagFORMATETC;
  PFormatEtc = ^TFormatEtc;

  { Data in a medium: a handle, a file's name, a stream or a storage (not counted references), as tymed says. }
  tagSTGMEDIUM = record
    tymed: Longint;
    case Integer of
      0: (hBitmap: HBITMAP; unkForRelease: Pointer);
      1: (hMetaFilePict: THandle);
      2: (hEnhMetaFile: THandle);
      3: (hGlobal: HGLOBAL);
      4: (lpszFileName: POleStr);
      5: (stm: Pointer);
      6: (stg: Pointer);
  end;
  TStgMedium = tagSTGMEDIUM;
  STGMEDIUM = tagSTGMEDIUM;
  PStgMedium = ^TStgMedium;

  { A verb an embedded object offers. }
  tagOLEVERB = record
    lVerb: Longint;
    lpszVerbName: POleStr;
    fuFlags, grfAttribs: Longint;
  end;
  TOleVerb = tagOLEVERB;
  OLEVERB = tagOLEVERB;
  POleVerb = ^TOleVerb;

  { A property named by its ID or its name. }
  tagPROPSPEC = record
    ulKind: ULONG;
    case Integer of
      0: (propid: TPropID);
      1: (lpwstr: POleStr);
  end;
  TPropSpec = tagPROPSPEC;
  PROPSPEC = tagPROPSPEC;
  PPropSpec = ^TPropSpec;

  { A property's value with its type (its common kinds; 24 bytes as Windows' PROPVARIANT). }
  tagPROPVARIANT = record
    vt: TVarType;
    wReserved1, wReserved2, wReserved3: Word;
    case Integer of
      0: (cVal: ShortInt);
      1: (bVal: Byte);
      2: (iVal: SmallInt);
      3: (uiVal: Word);
      4: (boolVal: TOleBool);
      5: (lVal: Longint);
      6: (ulVal: Cardinal);
      7: (fltVal: Single);
      8: (scode: SCODE);
      9: (hVal: Int64);
      10: (uhVal: UInt64);
      11: (dblVal: Double);
      12: (cyVal: Currency);
      13: (date: TOleDate);
      14: (filetime: TFileTime);
      15: (puuid: PGUID);
      16: (pStream: Pointer);
      17: (pStorage: Pointer);
      18: (bstrVal: TBStr);
      19: (pszVal: PAnsiChar);
      20: (pwszVal: PWideChar);
      21: (parray: PSafeArray);
      22: (blobSize: ULONG; blobData: Pointer);
  end;
  TPropVariant = tagPROPVARIANT;
  PROPVARIANT = tagPROPVARIANT;
  PPropVariant = ^TPropVariant;

  { A property's name, ID and type, and a property set's description. }
  tagSTATPROPSTG = record
    lpwstrName: POleStr;
    propid: TPropID;
    vt: TVarType;
  end;
  TStatPropStg = tagSTATPROPSTG;
  STATPROPSTG = tagSTATPROPSTG;
  tagSTATPROPSETSTG = record
    fmtid: TFmtID;
    clsid: TCLSID;
    grfFlags: DWORD;
    mtime, ctime, atime: TFileTime;
    dwOSVersion: DWORD;
  end;
  TStatPropSetStg = tagSTATPROPSETSTG;
  STATPROPSETSTG = tagSTATPROPSETSTG;
  PStatPropSetStg = ^TStatPropSetStg;

  { A property a property bag holds. }
  tagPROPBAG2 = record
    dwType: DWORD;
    vt: TVarType;
    cfType: TClipFormat;
    dwHint: DWORD;
    pstrName: POleStr;
    clsid: TCLSID;
  end;
  TPropBag2 = tagPROPBAG2;
  PPropBag2 = ^TPropBag2;

  { An exception an automation call reports, its strings BSTRs. }
  tagEXCEPINFO = record
    wCode, wReserved: Word;
    bstrSource, bstrDescription, bstrHelpFile: WideString;
    dwHelpContext: Longint;
    pvReserved: Pointer;
    pfnDeferredFillIn: Pointer;
    scode: HResult;
  end;
  TExcepInfo = tagEXCEPINFO;
  EXCEPINFO = tagEXCEPINFO;
  PExcepInfo = ^TExcepInfo;

  IAdviseSink = interface;
  IEnumFORMATETC = interface;
  IEnumSTATDATA = interface;
  IEnumOLEVERB = interface;
  IEnumSTATSTG = interface;
  IOleClientSite = interface;
  IOleContainer = interface;
  IStorage = interface;
  IPropertyStorage = interface;
  IEnumSTATPROPSTG = interface;
  IEnumSTATPROPSETSTG = interface;
  IErrorLog = interface;

  { A connection of an advise sink to a data object. }
  tagSTATDATA = record
    formatetc: TFormatEtc;
    advf: Longint;
    advSink: IAdviseSink;
    dwConnection: Longint;
  end;
  TStatData = tagSTATDATA;
  STATDATA = tagSTATDATA;

  { Data offered in formats (the clipboard's, a drag's). }
  IDataObject = interface(IUnknown)
    ['{0000010E-0000-0000-C000-000000000046}']
    function GetData(const formatetcIn: TFormatEtc; out medium: TStgMedium): HResult; stdcall;
    function GetDataHere(const formatetc: TFormatEtc; out medium: TStgMedium): HResult; stdcall;
    function QueryGetData(const formatetc: TFormatEtc): HResult; stdcall;
    function GetCanonicalFormatEtc(const formatetc: TFormatEtc; out formatetcOut: TFormatEtc): HResult; stdcall;
    function SetData(const formatetc: TFormatEtc; var medium: TStgMedium; fRelease: BOOL): HResult; stdcall;
    function EnumFormatEtc(dwDirection: Longint; out enumFormatEtc: IEnumFormatEtc): HResult; stdcall;
    function DAdvise(const formatetc: TFormatEtc; advf: Longint; const advSink: IAdviseSink; out dwConnection: Longint): HResult; stdcall;
    function DUnadvise(dwConnection: Longint): HResult; stdcall;
    function EnumDAdvise(out enumAdvise: IEnumStatData): HResult; stdcall;
  end;

  { The source and the target of a drag and drop. }
  IDropSource = interface(IUnknown)
    ['{00000121-0000-0000-C000-000000000046}']
    function QueryContinueDrag(fEscapePressed: BOOL; grfKeyState: Longint): HResult; stdcall;
    function GiveFeedback(dwEffect: Longint): HResult; stdcall;
  end;
  IDropTarget = interface(IUnknown)
    ['{00000122-0000-0000-C000-000000000046}']
    function DragEnter(const dataObj: IDataObject; grfKeyState: Longint; pt: TPoint; var dwEffect: Longint): HResult; stdcall;
    function DragOver(grfKeyState: Longint; pt: TPoint; var dwEffect: Longint): HResult; stdcall;
    function DragLeave: HResult; stdcall;
    function Drop(const dataObj: IDataObject; grfKeyState: Longint; pt: TPoint; var dwEffect: Longint): HResult; stdcall;
  end;

  { Formats, connections, verbs, storages' elements, properties and property sets in turn. }
  IEnumFORMATETC = interface(IUnknown)
    ['{00000103-0000-0000-C000-000000000046}']
    function Next(celt: Longint; out elt; pceltFetched: PLongint): HResult; stdcall;
    function Skip(celt: Longint): HResult; stdcall;
    function Reset: HResult; stdcall;
    function Clone(out Enum: IEnumFormatEtc): HResult; stdcall;
  end;
  IEnumSTATDATA = interface(IUnknown)
    ['{00000105-0000-0000-C000-000000000046}']
    function Next(celt: Longint; out elt; pceltFetched: PLongint): HResult; stdcall;
    function Skip(celt: Longint): HResult; stdcall;
    function Reset: HResult; stdcall;
    function Clone(out Enum: IEnumStatData): HResult; stdcall;
  end;
  IEnumOLEVERB = interface(IUnknown)
    ['{00000104-0000-0000-C000-000000000046}']
    function Next(celt: Longint; out elt; pceltFetched: PLongint): HResult; stdcall;
    function Skip(celt: Longint): HResult; stdcall;
    function Reset: HResult; stdcall;
    function Clone(out enm: IEnumOleVerb): HResult; stdcall;
  end;
  IEnumSTATSTG = interface(IUnknown)
    ['{0000000D-0000-0000-C000-000000000046}']
    function Next(celt: Longint; out elt; pceltFetched: PLongint): HResult; stdcall;
    function Skip(celt: Longint): HResult; stdcall;
    function Reset: HResult; stdcall;
    function Clone(out enm: IEnumSTATSTG): HResult; stdcall;
  end;
  IEnumSTATPROPSTG = interface(IUnknown)
    ['{00000139-0000-0000-C000-000000000046}']
    function Next(celt: ULONG; out rgelt; pceltFetched: PULONG): HResult; stdcall;
    function Skip(celt: ULONG): HResult; stdcall;
    function Reset: HResult; stdcall;
    function Clone(out ppenum: IEnumSTATPROPSTG): HResult; stdcall;
  end;
  IEnumSTATPROPSETSTG = interface(IUnknown)
    ['{0000013B-0000-0000-C000-000000000046}']
    function Next(celt: ULONG; out rgelt; pceltFetched: PULONG): HResult; stdcall;
    function Skip(celt: ULONG): HResult; stdcall;
    function Reset: HResult; stdcall;
    function Clone(out ppenum: IEnumSTATPROPSETSTG): HResult; stdcall;
  end;
  IEnumGUID = interface(IUnknown)
    ['{0002E000-0000-0000-C000-000000000046}']
    function Next(celt: UINT; out rgelt: TGUID; out pceltFetched: UINT): HResult; stdcall;
    function Skip(celt: UINT): HResult; stdcall;
    function Reset: HResult; stdcall;
    function Clone(out ppenum: IEnumGUID): HResult; stdcall;
  end;

  { What a data object tells those advised of its changes. }
  IAdviseSink = interface(IUnknown)
    ['{0000010F-0000-0000-C000-000000000046}']
    procedure OnDataChange(const formatetc: TFormatEtc; const stgmed: TStgMedium); stdcall;
    procedure OnViewChange(dwAspect: Longint; lindex: Longint); stdcall;
    procedure OnRename(const mk: IMoniker); stdcall;
    procedure OnSave; stdcall;
    procedure OnClose; stdcall;
  end;

  { A window an object has, a name parsed into a moniker, and an embedded object's container and site. }
  IOleWindow = interface(IUnknown)
    ['{00000114-0000-0000-C000-000000000046}']
    function GetWindow(out wnd: HWND): HResult; stdcall;
    function ContextSensitiveHelp(fEnterMode: BOOL): HResult; stdcall;
  end;
  IParseDisplayName = interface(IUnknown)
    ['{0000011A-0000-0000-C000-000000000046}']
    function ParseDisplayName(const bc: IBindCtx; pszDisplayName: POleStr; out chEaten: Longint; out mkOut: IMoniker): HResult; stdcall;
  end;
  IOleContainer = interface(IParseDisplayName)
    ['{0000011B-0000-0000-C000-000000000046}']
    function EnumObjects(grfFlags: Longint; out Enum: IEnumUnknown): HResult; stdcall;
    function LockContainer(fLock: BOOL): HResult; stdcall;
  end;
  IOleClientSite = interface(IUnknown)
    ['{00000118-0000-0000-C000-000000000046}']
    function SaveObject: HResult; stdcall;
    function GetMoniker(dwAssign: Longint; dwWhichMoniker: Longint; out mk: IMoniker): HResult; stdcall;
    function GetContainer(out container: IOleContainer): HResult; stdcall;
    function ShowObject: HResult; stdcall;
    function OnShowWindow(fShow: BOOL): HResult; stdcall;
    function RequestNewObjectLayout: HResult; stdcall;
  end;

  { An embedded object. }
  IOleObject = interface(IUnknown)
    ['{00000112-0000-0000-C000-000000000046}']
    function SetClientSite(const clientSite: IOleClientSite): HResult; stdcall;
    function GetClientSite(out clientSite: IOleClientSite): HResult; stdcall;
    function SetHostNames(szContainerApp: POleStr; szContainerObj: POleStr): HResult; stdcall;
    function Close(dwSaveOption: Longint): HResult; stdcall;
    function SetMoniker(dwWhichMoniker: Longint; const mk: IMoniker): HResult; stdcall;
    function GetMoniker(dwAssign: Longint; dwWhichMoniker: Longint; out mk: IMoniker): HResult; stdcall;
    function InitFromData(const dataObject: IDataObject; fCreation: BOOL; dwReserved: Longint): HResult; stdcall;
    function GetClipboardData(dwReserved: Longint; out dataObject: IDataObject): HResult; stdcall;
    function DoVerb(iVerb: Longint; msg: PMsg; const activeSite: IOleClientSite; lindex: Longint; hwndParent: HWND; const posRect: TRect): HResult; stdcall;
    function EnumVerbs(out enumOleVerb: IEnumOleVerb): HResult; stdcall;
    function Update: HResult; stdcall;
    function IsUpToDate: HResult; stdcall;
    function GetUserClassID(out clsid: TCLSID): HResult; stdcall;
    function GetUserType(dwFormOfType: Longint; out pszUserType: POleStr): HResult; stdcall;
    function SetExtent(dwDrawAspect: Longint; size: PPoint): HResult; stdcall;
    function GetExtent(dwDrawAspect: Longint; out size: TPoint): HResult; stdcall;
    function Advise(const advSink: IAdviseSink; out dwConnection: Longint): HResult; stdcall;
    function Unadvise(dwConnection: Longint): HResult; stdcall;
    function EnumAdvise(out enumAdvise: IEnumStatData): HResult; stdcall;
    function GetMiscStatus(dwAspect: Longint; out dwStatus: Longint): HResult; stdcall;
    function SetColorScheme(const logpal: TLogPalette): HResult; stdcall;
  end;

  { A compound file's storage: its streams and storages by name. }
  IStorage = interface(IUnknown)
    ['{0000000B-0000-0000-C000-000000000046}']
    function CreateStream(pwcsName: POleStr; grfMode: Longint; reserved1: Longint; reserved2: Longint; out stm: IStream): HResult; stdcall;
    function OpenStream(pwcsName: POleStr; reserved1: Pointer; grfMode: Longint; reserved2: Longint; out stm: IStream): HResult; stdcall;
    function CreateStorage(pwcsName: POleStr; grfMode: Longint; dwStgFmt: Longint; reserved2: Longint; out stg: IStorage): HResult; stdcall;
    function OpenStorage(pwcsName: POleStr; const stgPriority: IStorage; grfMode: Longint; snbExclude: TSNB; reserved: Longint;
      out stg: IStorage): HResult; stdcall;
    function CopyTo(ciidExclude: Longint; rgiidExclude: PIID; snbExclude: TSNB; const stgDest: IStorage): HResult; stdcall;
    function MoveElementTo(pwcsName: POleStr; const stgDest: IStorage; pwcsNewName: POleStr; grfFlags: Longint): HResult; stdcall;
    function Commit(grfCommitFlags: Longint): HResult; stdcall;
    function Revert: HResult; stdcall;
    function EnumElements(reserved1: Longint; reserved2: Pointer; reserved3: Longint; out enm: IEnumStatStg): HResult; stdcall;
    function DestroyElement(pwcsName: POleStr): HResult; stdcall;
    function RenameElement(pwcsOldName: POleStr; pwcsNewName: POleStr): HResult; stdcall;
    function SetElementTimes(pwcsName: POleStr; const ctime: TFileTime; const atime: TFileTime; const mtime: TFileTime): HResult; stdcall;
    function SetClass(const clsid: TCLSID): HResult; stdcall;
    function SetStateBits(grfStateBits: Longint; grfMask: Longint): HResult; stdcall;
    function Stat(out statstg: TStatStg; grfStatFlag: Longint): HResult; stdcall;
  end;

  { Property sets and their properties. }
  IPropertySetStorage = interface(IUnknown)
    ['{0000013A-0000-0000-C000-000000000046}']
    function Create(const rfmtid: TFmtID; const pclsid: TCLSID; grfFlags, grfMode: DWORD; out ppprstg: IPropertyStorage): HResult; stdcall;
    function Open(const rfmtid: TFmtID; grfMode: DWORD; out ppprstg: IPropertyStorage): HResult; stdcall;
    function Delete(const rfmtid: TFmtID): HResult; stdcall;
    function Enum(out ppenum: IEnumSTATPROPSETSTG): HResult; stdcall;
  end;
  IPropertyStorage = interface(IUnknown)
    ['{00000138-0000-0000-C000-000000000046}']
    function ReadMultiple(cpspec: ULONG; rgpspec: PPropSpec; rgpropvar: PPropVariant): HResult; stdcall;
    function WriteMultiple(cpspec: ULONG; rgpspec: PPropSpec; rgpropvar: PPropVariant; propidNameFirst: TPropID): HResult; stdcall;
    function DeleteMultiple(cpspec: ULONG; rgpspec: PPropSpec): HResult; stdcall;
    function ReadPropertyNames(cpropid: ULONG; rgpropid: PPropID; rglpwstrName: PPOleStr): HResult; stdcall;
    function WritePropertyNames(cpropid: ULONG; rgpropid: PPropID; rglpwstrName: PPOleStr): HResult; stdcall;
    function DeletePropertyNames(cpropid: ULONG; rgpropid: PPropID): HResult; stdcall;
    function Commit(grfCommitFlags: DWORD): HResult; stdcall;
    function Revert: HResult; stdcall;
    function Enum(out ppenum: IEnumSTATPROPSTG): HResult; stdcall;
    function SetTimes(const pctime, patime, pmtime: TFileTime): HResult; stdcall;
    function SetClass(const clsid: TCLSID): HResult; stdcall;
    function Stat(pstatpsstg: PStatPropSetStg): HResult; stdcall;
  end;

  { Properties read and written by name, and the errors in reading them. }
  IErrorLog = interface
    ['{3127CA40-446E-11CE-8135-00AA004BB851}']
    function AddError(pszPropName: POleStr; pExcepInfo: PExcepInfo): HResult; stdcall;
  end;
  IPropertyBag = interface
    ['{55272A00-42CB-11CE-8135-00AA004BB851}']
    function Read(pszPropName: POleStr; var pvar: OleVariant; const pErrorLog: IErrorLog): HResult; stdcall;
    function Write(pszPropName: POleStr; const pvar: OleVariant): HResult; stdcall;
  end;
  IPropertyBag2 = interface(IUnknown)
    ['{22F55882-280B-11D0-A8A9-00A0C90C2004}']
    function Read(pPropBag: PPropBag2; pErrLog: IErrorLog; pvarValue: PVariant; phrError: PHResult): HResult; stdcall;
    function Write(cProperties: ULONG; pPropBag: PPropBag2; pvarValue: PVariant): HResult; stdcall;
    function CountProperties(var pcProperties: ULONG): HResult; stdcall;
    function GetPropertyInfo(iProperty, cProperties: ULONG; pPropBag: PPropBag2; var pcProperties: ULONG): HResult; stdcall;
    function LoadObject(pstrName: POleStr; dwHint: DWORD; pUnkObject: IUnknown; pErrLog: IErrorLog): HResult; stdcall;
  end;

  { A service an object finds for its caller, and an OLE picture's automation interface. }
  IServiceProvider = interface(IUnknown)
    ['{6D5140C1-7436-11CE-8034-00AA006009FA}']
    function QueryService(const rsid, iid: TGUID; out Obj): HResult; stdcall;
  end;
  IPictureDisp = interface(IDispatch)
    ['{7BF80981-BF32-101A-8BBB-00AA00300CAB}']
  end;

const
  { A format's aspects (TFormatEtc.dwAspect) and media (tymed), the directions IDataObject.EnumFormatEtc enumerates,
    DAdvise's and a cache's flags, a drop's effects and a drag's defaults. }
  DVASPECT_CONTENT = 1;
  DVASPECT_THUMBNAIL = 2;
  DVASPECT_ICON = 4;
  DVASPECT_DOCPRINT = 8;
  TYMED_NULL = 0;
  TYMED_HGLOBAL = 1;
  TYMED_FILE = 2;
  TYMED_ISTREAM = 4;
  TYMED_ISTORAGE = 8;
  TYMED_GDI = 16;
  TYMED_MFPICT = 32;
  TYMED_ENHMF = 64;
  DATADIR_GET = 1;
  DATADIR_SET = 2;
  ADVF_NODATA = 1;
  ADVF_PRIMEFIRST = 2;
  ADVF_ONLYONCE = 4;
  ADVF_DATAONSTOP = 64;
  ADVFCACHE_NOHANDLER = 8;
  ADVFCACHE_FORCEBUILTIN = 16;
  ADVFCACHE_ONSAVE = 32;
  DROPEFFECT_NONE = 0;
  DROPEFFECT_COPY = 1;
  DROPEFFECT_MOVE = 2;
  DROPEFFECT_LINK = 4;
  DD_DEFSCROLLINSET = 11;
  DD_DEFSCROLLDELAY = 50;
  DD_DEFSCROLLINTERVAL = 50;
  DD_DEFDRAGDELAY = 200;
  DD_DEFDRAGMINDIST = 2;

  { An embedded object's verbs (IOleObject.DoVerb) and their attributes, how it closes, which of its monikers, its user
    type's forms, its features (GetMiscStatus), and the objects a container enumerates. }
  OLEIVERB_PRIMARY = 0;
  OLEIVERB_SHOW = -1;
  OLEIVERB_OPEN = -2;
  OLEIVERB_HIDE = -3;
  OLEIVERB_UIACTIVATE = -4;
  OLEIVERB_INPLACEACTIVATE = -5;
  OLEIVERB_DISCARDUNDOSTATE = -6;
  OLEIVERB_PROPERTIES = -7;
  OLEVERBATTRIB_NEVERDIRTIES = 1;
  OLEVERBATTRIB_ONCONTAINERMENU = 2;
  OLECLOSE_SAVEIFDIRTY = 0;
  OLECLOSE_NOSAVE = 1;
  OLECLOSE_PROMPTSAVE = 2;
  OLEGETMONIKER_ONLYIFTHERE = 1;
  OLEGETMONIKER_FORCEASSIGN = 2;
  OLEGETMONIKER_UNASSIGN = 3;
  OLEGETMONIKER_TEMPFORUSER = 4;
  OLEWHICHMK_CONTAINER = 1;
  OLEWHICHMK_OBJREL = 2;
  OLEWHICHMK_OBJFULL = 3;
  USERCLASSTYPE_FULL = 1;
  USERCLASSTYPE_SHORT = 2;
  USERCLASSTYPE_APPNAME = 3;
  OLEMISC_RECOMPOSEONRESIZE = $1;
  OLEMISC_ONLYICONIC = $2;
  OLEMISC_INSERTNOTREPLACE = $4;
  OLEMISC_STATIC = $8;
  OLEMISC_CANTLINKINSIDE = $10;
  OLEMISC_CANLINKBYOLE1 = $20;
  OLEMISC_ISLINKOBJECT = $40;
  OLEMISC_INSIDEOUT = $80;
  OLEMISC_ACTIVATEWHENVISIBLE = $100;
  OLEMISC_RENDERINGISDEVICEINDEPENDENT = $200;
  OLEMISC_INVISIBLEATRUNTIME = $400;
  OLEMISC_ALWAYSRUN = $800;
  OLEMISC_ACTSLIKEBUTTON = $1000;
  OLEMISC_ACTSLIKELABEL = $2000;
  OLEMISC_NOUIACTIVATE = $4000;
  OLEMISC_ALIGNABLE = $8000;
  OLEMISC_SIMPLEFRAME = $10000;
  OLEMISC_SETCLIENTSITEFIRST = $20000;
  OLEMISC_IMEMODE = $40000;
  OLECONTF_EMBEDDINGS = 1;
  OLECONTF_LINKS = 2;
  OLECONTF_OTHERS = 4;
  OLECONTF_ONLYUSER = 8;
  OLECONTF_ONLYIFRUNNING = 16;

  { IStorage.MoveElementTo's flags. }
  STGMOVE_MOVE = 0;
  STGMOVE_COPY = 1;

  { The interfaces' IDs (TO-DO-PAS "Native Pascal: GUID Constants from Strings"), and the GUID of zeros. }
  IID_IUnknown: TGUID = '{00000000-0000-0000-C000-000000000046}';
  IID_IClassFactory: TGUID = '{00000001-0000-0000-C000-000000000046}';
  IID_IMalloc: TGUID = '{00000002-0000-0000-C000-000000000046}';
  IID_ISequentialStream: TGUID = '{0C733A30-2A1C-11CE-ADE5-00AA0044773D}';
  IID_IStream: TGUID = '{0000000C-0000-0000-C000-000000000046}';
  IID_IEnumString: TGUID = '{00000101-0000-0000-C000-000000000046}';
  IID_IPersist: TGUID = '{0000010C-0000-0000-C000-000000000046}';
  IID_IPersistStream: TGUID = '{00000109-0000-0000-C000-000000000046}';
  IID_IPersistFile: TGUID = '{0000010B-0000-0000-C000-000000000046}';
  IID_IBindCtx: TGUID = '{0000000E-0000-0000-C000-000000000046}';
  IID_IMoniker: TGUID = '{0000000F-0000-0000-C000-000000000046}';
  IID_IEnumMoniker: TGUID = '{00000102-0000-0000-C000-000000000046}';
  IID_IRunningObjectTable: TGUID = '{00000010-0000-0000-C000-000000000046}';
  IID_IEnumUnknown: TGUID = '{00000100-0000-0000-C000-000000000046}';
  IID_IErrorInfo: TGUID = '{1CF2B120-547D-101B-8E65-08002B2BD119}';
  IID_ICreateErrorInfo: TGUID = '{22F03340-547D-101B-8E65-08002B2BD119}';
  IID_ISupportErrorInfo: TGUID = '{DF0B3D60-548F-101B-8E65-08002B2BD119}';
  GUID_NULL: TGUID = '{00000000-0000-0000-0000-000000000000}';
  oleaut32 = 'oleaut32.dll';

{ A thread's COM, and OLE's. }
function CoInitialize(pvReserved: Pointer): HResult; stdcall; external ole32 name 'CoInitialize';
function CoInitializeEx(pvReserved: Pointer; coInit: Longint): HResult; stdcall; external ole32 name 'CoInitializeEx';
procedure CoUninitialize; stdcall; external ole32 name 'CoUninitialize';
function OleInitialize(pwReserved: Pointer): HResult; stdcall; external ole32 name 'OleInitialize';
procedure OleUninitialize; stdcall; external ole32 name 'OleUninitialize';
procedure CoFreeUnusedLibraries; stdcall; external ole32 name 'CoFreeUnusedLibraries';

{ COM's objects: made, and their classes' objects found. }
function CoCreateInstance(const clsid: TCLSID; unkOuter: IUnknown; dwClsContext: Longint; const iid: TIID; out pv): HResult; stdcall;
  external ole32 name 'CoCreateInstance';
function CoGetClassObject(const clsid: TCLSID; dwClsContext: Longint; pvReserved: Pointer; const iid: TIID; out pv): HResult; stdcall;
  external ole32 name 'CoGetClassObject';
function CoRegisterClassObject(const clsid: TCLSID; unk: IUnknown; dwClsContext: Longint; flags: Longint; out dwRegister: Longint): HResult;
  stdcall; external ole32 name 'CoRegisterClassObject';
function CoRevokeClassObject(dwRegister: Longint): HResult; stdcall; external ole32 name 'CoRevokeClassObject';

{ COM's memory. }
function CoGetMalloc(dwMemContext: Longint; out malloc: IMalloc): HResult; stdcall; external ole32 name 'CoGetMalloc';
function CoTaskMemAlloc(cb: NativeUInt): Pointer; stdcall; external ole32 name 'CoTaskMemAlloc';
function CoTaskMemRealloc(pv: Pointer; cb: NativeUInt): Pointer; stdcall; external ole32 name 'CoTaskMemRealloc';
procedure CoTaskMemFree(pv: Pointer); stdcall; external ole32 name 'CoTaskMemFree';

{ GUIDs, class IDs and program IDs, and their strings (allocated by CoTaskMemAlloc where the routine gives one). }
function CoCreateGuid(out guid: TGUID): HResult; stdcall; external ole32 name 'CoCreateGuid';
function CLSIDFromString(psz: POleStr; out clsid: TCLSID): HResult; stdcall; external ole32 name 'CLSIDFromString';
function StringFromCLSID(const clsid: TCLSID; out psz: POleStr): HResult; stdcall; external ole32 name 'StringFromCLSID';
function StringFromGUID2(const guid: TGUID; psz: POleStr; cbMax: Integer): Integer; stdcall; external ole32 name 'StringFromGUID2';
function IIDFromString(psz: POleStr; out iid: TIID): HResult; stdcall; external ole32 name 'IIDFromString';
function StringFromIID(const iid: TIID; out psz: POleStr): HResult; stdcall; external ole32 name 'StringFromIID';
function CLSIDFromProgID(pszProgID: POleStr; out clsid: TCLSID): HResult; stdcall; external ole32 name 'CLSIDFromProgID';
function ProgIDFromCLSID(const clsid: TCLSID; out pszProgID: POleStr): HResult; stdcall; external ole32 name 'ProgIDFromCLSID';

{ Streams in memory. }
function CreateStreamOnHGlobal(hglob: HGLOBAL; fDeleteOnRelease: BOOL; out stm: IStream): HResult; stdcall;
  external ole32 name 'CreateStreamOnHGlobal';
function GetHGlobalFromStream(stm: IStream; out hglob: HGLOBAL): HResult; stdcall; external ole32 name 'GetHGlobalFromStream';

{ Drag and drop: a window's drop target registered and revoked, and a drag run with its data and its source. }
function RegisterDragDrop(wnd: HWND; dropTarget: IDropTarget): HResult; stdcall; external ole32 name 'RegisterDragDrop';
function RevokeDragDrop(wnd: HWND): HResult; stdcall; external ole32 name 'RevokeDragDrop';
function DoDragDrop(dataObj: IDataObject; dropSource: IDropSource; dwOKEffects: Longint; var dwEffect: Longint): HResult; stdcall;
  external ole32 name 'DoDragDrop';

{ The clipboard's data object, and a medium released as its tymed and unkForRelease say. }
function OleSetClipboard(dataObj: IDataObject): HResult; stdcall; external ole32 name 'OleSetClipboard';
function OleGetClipboard(out dataObj: IDataObject): HResult; stdcall; external ole32 name 'OleGetClipboard';
function OleFlushClipboard: HResult; stdcall; external ole32 name 'OleFlushClipboard';
function OleIsCurrentClipboard(dataObj: IDataObject): HResult; stdcall; external ole32 name 'OleIsCurrentClipboard';
procedure ReleaseStgMedium(var medium: TStgMedium); stdcall; external ole32 name 'ReleaseStgMedium';

{ Monikers, bind contexts and the running object table. }
function CreateBindCtx(reserved: Longint; out bc: IBindCtx): HResult; stdcall; external ole32 name 'CreateBindCtx';
function GetRunningObjectTable(reserved: Longint; out rot: IRunningObjectTable): HResult; stdcall; external ole32 name 'GetRunningObjectTable';
function CreateItemMoniker(pszDelim, pszItem: POleStr; out mk: IMoniker): HResult; stdcall; external ole32 name 'CreateItemMoniker';
function CreateFileMoniker(pszPathName: POleStr; out mk: IMoniker): HResult; stdcall; external ole32 name 'CreateFileMoniker';
function MkParseDisplayName(const bc: IBindCtx; szUserName: POleStr; out chEaten: Longint; out mk: IMoniker): HResult; stdcall;
  external ole32 name 'MkParseDisplayName';

{ A thread's description of its last COM failure: made, set and taken (once). }
function CreateErrorInfo(out errinfo: ICreateErrorInfo): HResult; stdcall; external oleaut32 name 'CreateErrorInfo';
function SetErrorInfo(dwReserved: Longint; const errinfo: IErrorInfo): HResult; stdcall; external oleaut32 name 'SetErrorInfo';
function GetErrorInfo(dwReserved: Longint; out errinfo: IErrorInfo): HResult; stdcall; external oleaut32 name 'GetErrorInfo';

implementation

end.
