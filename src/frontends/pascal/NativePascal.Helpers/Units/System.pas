{ The System unit of Native Pascal: what every program and unit uses without naming it (TO-DO-PAS "Start the Project").
  Delphi's System declares its built-in types and routines; most of them are the compiler's own (NativePascal.Frontend,
  Symbols\SystemUnit.cs: Integer, string, WriteLn, Inc, SizeOf...), and what can be written in Pascal is written here
  (TO-DO-PAS "Native Pascal: Symbols, Scopes and Units", and the rest with "Native Pascal: The Run-Time Library"). A
  method is declared here only with a body that is right as it is written. Written for Native Pascal: nothing in it is
  copied from Delphi's or Free Pascal's run-time libraries. }
unit System;

interface

type
  HRESULT = type Integer;
  TDateTime = type Double;
  { A UTF-32 code point, as Delphi's (System.Character's TCharHelper): Cardinal itself, as dcc64 37.0 takes it (its
    messages name it 'Cardinal', and overloads of both are E2004; TO-DO-PAS "Native Pascal: TCharHelper's Class Functions
    of a String and a UCS4Char, and Winapi.ShlObj's DEVICE_SCALE_FACTOR, as Delphi's"). }
  UCS4Char = Cardinal;
  PUCS4Char = ^UCS4Char;
  { System's other pointer types whose targets are declared here (TO-DO-PAS "Native Pascal: System's Remaining Pointer
    Types"; those of built-in types are the compiler's). A UCS-2 character is a WideChar, as Delphi's. }
  PDateTime = ^TDateTime;
  UCS2Char = WideChar;
  PUCS2Char = ^UCS2Char;
  { Delphi's 10-byte extended real, which Win64's Extended (a Double) is not, as its bytes: its words, or its 64-bit
    fraction and its 16-bit sign and exponent. }
  TExtended80Rec = packed record
    case Integer of
      0: (Bytes: array[0..9] of Byte);
      1: (Words: array[0..4] of Word);
      2: (Frac: UInt64; Exp: Word);
  end;
  Extended80 = TExtended80Rec;
  { A method pointer's two parts, as Delphi lays one out: its code and its object. A method pointer typecast to it gives
    them (TMethod(Event).Code), and it typecast to a method pointer's type makes one that calls Code on Data, nil where Code
    is nil (TO-DO-PAS "Native Pascal: Method Pointers as TMethod and Published Methods by Name"). Two are equal where both
    parts are, and ordered by their objects, then by their code. }
  TMethod = record
    Code, Data: Pointer;
  public
    class operator Equal(const Left, Right: TMethod): Boolean;
    class operator NotEqual(const Left, Right: TMethod): Boolean;
    class operator GreaterThan(const Left, Right: TMethod): Boolean;
    class operator GreaterThanOrEqual(const Left, Right: TMethod): Boolean;
    class operator LessThan(const Left, Right: TMethod): Boolean;
    class operator LessThanOrEqual(const Left, Right: TMethod): Boolean;
  end;
  PMethod = ^TMethod;
  { A handle of Windows' (a file's), as Delphi's. }
  THandle = NativeUInt;
  { A module's handle, the address its image was loaded at (HInstance), as Delphi's. }
  HINST = THandle;
  { A module's handle as Windows' routines name it (LoadLibrary's, FindResource's), and a resource's (FindResource's), as
    Delphi's (TO-DO-PAS "Native Pascal: System's and System.Types' Declarations for Delphi's Windows Units"). }
  HMODULE = HINST;
  HRSRC = THandle;
  { Integers as wide as a pointer, signed and unsigned, as Delphi's. }
  IntPtr = NativeInt;
  UIntPtr = NativeUInt;
  { The characters a string gives an external routine, Delphi's names of a PChar and a PAnsiChar for them, and the
    pointers to those pointers. }
  MarshaledString = PWideChar;
  MarshaledAString = PAnsiChar;
  PPWideChar = ^PWideChar;
  PPAnsiChar = ^PAnsiChar;
  PPChar = PPWideChar;
  PMarshaledString = PPWideChar;
  PMarshaledAString = PPAnsiChar;
  { A date and a time of day, each a TDateTime of a type of its own, as Delphi's. }
  TDate = type TDateTime;
  TTime = type TDateTime;
  { A library's notification (DllProc): a thread's start (2) and end (3), and its unloading (0), as Windows gives them. }
  TDLLProc = procedure(Reason: Integer);
  { A library's notification with Windows' reserved pointer after the reason (DllProcEx), as Delphi's. }
  TDLLProcEx = procedure(Reason: Integer; Reserved: Pointer);

  TObject = class;
  TClass = class of TObject;

  { A GUID as Windows lays it out: an interface's identity. = and <> compare two, an interface type's name beside them
    being its GUID, as Delphi's (TO-DO-PAS "Native Pascal: A TGUID Compared With an Interface Type"). }
  TGUID = record
    D1: Cardinal;
    D2: Word;
    D3: Word;
    D4: array[0..7] of Byte;
    class operator Equal(const Left, Right: TGUID): Boolean;
    class operator NotEqual(const Left, Right: TGUID): Boolean;
  end;
  PGUID = ^TGUID;

  { The root of every class. }
  TObject = class
  public
    constructor Create;
    { An object of the class the reference holds at run time, its fields zero (a managed record's begun), no constructor of
      its own run and no AfterConstruction called, as Delphi's; a constructor called on it then runs as on any object
      (TO-DO-PAS "Native Pascal: TObject.NewInstance, an Object Made Without Its Constructor, as Delphi"). A constructor
      called on a class makes its object through it, an override's included, as Delphi's does (TO-DO-PAS "Native Pascal:
      A Constructor Calling Its Class's NewInstance, as Delphi"; the object model draft's section 6.5). }
    class function NewInstance: TObject; virtual;
    destructor Destroy; virtual;
    procedure Free;
    function ClassType: TClass;
    class function ClassName: string;
    class function ClassNameIs(const Name: string): Boolean;
    class function ClassParent: TClass;
    { The bytes the platform allocates for an object of the class (its descriptor's word -16): the class's pointer, then
      the fields as the platform lays them out, the ancestors' first, and its fields for the COM interfaces the class lists,
      rounded up to 8. Delphi's object holds a monitor field after its fields, which the platform's has not. }
    class function InstanceSize: Integer;
    { The class's type information, a PTypeInfo of System.TypInfo, which every class has, as in Delphi 13. }
    class function ClassInfo: Pointer;
    { The name of the unit that declares the class ('System.Classes'), from its type information. }
    class function UnitName: string;
    { The class's name after its unit's ('System.Classes.TList', 'Unit1.TOuter.TInner'). }
    class function QualifiedClassName: string;
    { A published method's code by its name, whatever its letters' case, the class's or an ancestor's, nil where it has
      none; a published method's name by its code, '' where none has it. }
    class function MethodAddress(const Name: string): Pointer;
    class function MethodName(Address: Pointer): string;
    { A published field's address in the object by its name, whatever its letters' case, the class's or an ancestor's,
      nil where it has none. }
    function FieldAddress(const Name: string): Pointer;
    class function InheritsFrom(AClass: TClass): Boolean;
    function Equals(Obj: TObject): Boolean; virtual;
    function GetHashCode: Integer; virtual;
    function ToString: string; virtual;
    { What the object's method of a safecall method of a COM interface returns where it raises: E_UNEXPECTED, as Delphi's
      (TO-DO-PAS "Native Pascal: COM's Remaining Parts"). }
    function SafeCallException(ExceptObject: TObject; ExceptAddr: Pointer): HRESULT; virtual;
    procedure AfterConstruction; virtual;
    procedure BeforeDestruction; virtual;
    { A reference to the interface whose GUID is IID in Obj, an interface variable, where the object implements it. }
    function GetInterface(const IID: TGUID; out Obj): Boolean;
    { A message given to the message method of the object's class or its nearest ancestor that has one for the Word that
      Message starts with, or to DefaultHandler where none has or the Word is 0 or $C000 and above, as Delphi's (TO-DO-PAS
      "Native Pascal: Message Methods and TObject.Dispatch"). TObject's DefaultHandler does nothing. }
    procedure Dispatch(var Message); virtual;
    procedure DefaultHandler(var Message); virtual;
    { The object's own allocation, as Delphi's (TO-DO-PAS "Native Pascal: A Constructor Calling Its Class's NewInstance, as
      Delphi"; the object model draft's section 6.5): InitInstance begins an object of the class the reference holds in the
      InstanceSize bytes at Instance, which it zeroes, its fields of managed records begun, and gives it; CleanupInstance
      sets the [Weak] references to the object to nil and ends its fields, its memory kept; FreeInstance, which Free and a
      destructor called on an object end with, ends the object as CleanupInstance does and gives its memory back. Memory
      from GetMem is the memory TObject's NewInstance takes, and FreeMem gives back what FreeInstance would. }
    class function InitInstance(Instance: Pointer): TObject;
    procedure CleanupInstance;
    procedure FreeInstance; virtual;
  end;

  { The root of every interface. }
  IInterface = interface
    ['{00000000-0000-0000-C000-000000000046}']
    function QueryInterface(const IID: TGUID; out Obj): HRESULT; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
  end;
  IUnknown = IInterface;
  PInterface = ^IInterface;

  { A COM object's interface of late binding (OLE Automation), as Delphi's: its type information, and its members' dispatch
    identifiers by their names and their calls by them. A COM interface, as any of IUnknown's with a GUID whose methods are
    stdcall. }
  IDispatch = interface(IUnknown)
    ['{00020400-0000-0000-C000-000000000046}']
    function GetTypeInfoCount(out Count: Integer): HRESULT; stdcall;
    function GetTypeInfo(Index, LocaleID: Integer; out TypeInfo): HRESULT; stdcall;
    function GetIDsOfNames(const IID: TGUID; Names: Pointer; NameCount, LocaleID: Integer; DispIDs: Pointer): HRESULT; stdcall;
    function Invoke(DispID: Integer; const IID: TGUID; LocaleID: Integer; Flags: Word; var Params; VarResult, ExcepInfo,
      ArgErr: Pointer): HRESULT; stdcall;
  end;

  { The enumerable interfaces Delphi's System declares (TO-DO-PAS "Native Pascal: System.IOUtils' Enumerating Listings"):
    an enumerator's Current, MoveNext and Reset, and an enumerable's GetEnumerator, which for-in takes; the generic ones
    give the elements their type, a class implementing both naming the untyped ones' methods and mapping the generic ones'
    to its own (function IEnumerator<string>.GetCurrent = GetCurrentString). Without a GUID they are the platform's
    interfaces, not COM's. }
  IEnumerator = interface(IInterface)
    function GetCurrent: TObject;
    function MoveNext: Boolean;
    procedure Reset;
    property Current: TObject read GetCurrent;
  end;

  IEnumerable = interface(IInterface)
    function GetEnumerator: IEnumerator;
  end;

  IEnumerator<T> = interface(IEnumerator)
    function GetCurrent: T;
    property Current: T read GetCurrent;
  end;

  IEnumerable<T> = interface(IEnumerable)
    function GetEnumerator: IEnumerator<T>;
  end;

  { The class every custom attribute descends from (TO-DO-PAS "Native Pascal: Attributes and Run-Time Type Information"): [Name]
    names the class NameAttribute, or Name. The compiler reads [Weak], [Unsafe] and [Ref] itself; Native Pascal keeps no
    attributes at run time. They come before the first class that uses one, as an attribute names only a class declared
    before it (TO-DO-PAS "Native Pascal: Attributes' Errors in Source Order"). }
  TCustomAttribute = class(TObject)
  end;
  WeakAttribute = class(TCustomAttribute)
  end;
  UnsafeAttribute = class(TCustomAttribute)
  end;
  RefAttribute = class(TCustomAttribute)
  end;
  VolatileAttribute = class(TCustomAttribute)
  end;

  { An object that counts the references to its interfaces and is destroyed when the last one is released (TO-DO-PAS
    "Native Pascal: Interfaces"). While its constructors run its count is 1, set by its NewInstance, as Delphi's, which a
    constructor makes its object through, so that an object passed as an interface in its own constructor lives on;
    AfterConstruction takes that 1 away (TO-DO-PAS "Native Pascal: Interface Delegation and Weak References"). }
  TInterfacedObject = class(TObject, IInterface)
  private
    function GetRefCount: Integer; inline;
  protected
    FRefCount: Integer;
    function QueryInterface(const IID: TGUID; out Obj): HRESULT; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
  public
    procedure AfterConstruction; override;
    procedure BeforeDestruction; override;
    class function NewInstance: TObject; override;
    property RefCount: Integer read GetRefCount;
  end;

  { An object that implements interfaces for another, its controller, through a property marked implements, and counts
    and answers queries as its controller (TO-DO-PAS "Native Pascal: Interface Delegation and Weak References"). The
    controller is not counted: it owns the object and frees it. }
  TAggregatedObject = class(TObject)
  private
    [Unsafe] FController: IInterface;
    function GetController: IInterface;
  protected
    function QueryInterface(const IID: TGUID; out Obj): HRESULT; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
  public
    constructor Create(const Controller: IInterface);
    property Controller: IInterface read GetController;
  end;

  { An aggregated object that answers queries itself, from its own interfaces, and counts as its controller. }
  TContainedObject = class(TAggregatedObject, IInterface)
  protected
    function QueryInterface(const IID: TGUID; out Obj): HRESULT; virtual; stdcall;
  end;

  { A COM object's IUnknown (TO-DO-PAS "Native Pascal: COM's Remaining Parts"): a COM interface of IUnknown's GUID without
    methods of its own, which the compiler asks a COM object for when it makes a COM reference an IInterface. }
  _IComUnknown = interface(IUnknown)
    ['{00000000-0000-0000-C000-000000000046}']
  end;

  { IInterface without a GUID (TO-DO-PAS "Native Pascal: A Class's Own QueryInterface Asked Through Its Interfaces"):
    every class whose objects are COM objects lists it, and so does _TComObjectReference, so that the compiler makes a
    COM reference an IInterface through it, whose QueryInterface, _AddRef and _Release are the ones the table the
    reference points to takes (TO-DO-PAS "Native Pascal: A COM Reference's Own Questions Asked Through Its Table"). The
    compiler does not count its references, only the IInterface it converts them to. }
  _IComIInterface = interface(IInterface)
  end;

  { A COM reference as an IInterface, Delphi's IUnknown, which a COM object cannot be itself, since Native Pascal's
    interfaces are not COM's: an object that holds the COM object's IUnknown, answers a query for IInterface with itself
    and any other by asking the COM object, so that Supports and as find the COM object's interfaces. }
  _TComObjectReference = class(TInterfacedObject, IInterface, _IComIInterface)
  private
    FUnknown: _IComUnknown;
  protected
    function QueryInterface(const IID: TGUID; out Obj): HRESULT; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
  public
    constructor Create(const Unknown: _IComUnknown);
  end;

  { The place of an object reference, as [Weak] references are kept (TO-DO-PAS "Native Pascal: Interface Delegation and
    Weak References"); a name of Native Pascal's own, which no program's _PObject meets, dcc64 37.0's System declaring
    none (System.Generics.Collections declares _PObject; TO-DO-PAS "Native Pascal: System's _PObject and _PFileRec Beside
    dcc64's System"). }
  _PObject = ^TObject;

  { The kinds of type that TypeInfo tells apart, Delphi's. }
  TTypeKind = (tkUnknown, tkInteger, tkChar, tkEnumeration, tkFloat, tkString, tkSet, tkClass, tkMethod, tkWChar,
    tkLString, tkWString, tkVariant, tkArray, tkRecord, tkInterface, tkInt64, tkDynArray, tkUString, tkClassRef,
    tkPointer, tkProcedure, tkMRecord);

  { What TypeInfo(T) points to (System.TypInfo's TTypeInfo and TTypeData), one for each type a program names in TypeInfo,
    which the compiler fills when the program starts (_InitTypeInfo): the type's kind and name; an ordinal type's least
    and greatest values, as Integers and as Int64s; an enumeration's names, from its least value's, each ended by #0.
    Native Pascal's layout, not Delphi's: a program reads it through its fields and System.TypInfo's routines. Rtti is
    the type's _TRtti where the program uses System.Rtti (_RttiType), nil otherwise. A class's information has its class
    data too (_InitClassTypeInfo): its reference, its ancestor's information, through ParentInfo (nil for TObject's), the
    number of its published properties with its ancestors', its unit's name, and its own published properties,
    OwnPropCount of them from OwnProps, in their order; and its own published methods, OwnMethodCount of them from
    OwnMethods, each its name and its code (_InitClassMethods, _InitMethodInfo), which TObject.MethodAddress and
    MethodName look in; and its own published fields, OwnFieldCount of them from OwnFields, each its name, its class
    and the function that gives its address in an object (_InitClassFields, _InitFieldInfo), which TObject.FieldAddress
    and _FieldClassOf look in. }
  _PTypeInfo = ^_TTypeInfo;
  _PPTypeInfo = ^_PTypeInfo;
  _PPropInfo = ^_TPropInfo;
  _TMethodEntry = record
    Name: ShortString;
    Code: Pointer;
  end;
  _PMethodEntry = ^_TMethodEntry;
  { A published property's reading into a buffer of its type, or writing from one; whether it is stored. }
  _TPropAccess = procedure(Instance, Buffer: Pointer);
  _TPropStored = function(Instance: Pointer): Boolean;
  _TFieldEntry = record
    Name: ShortString;
    FieldClass: TClass;
    Access: _TPropAccess;
  end;
  _PFieldEntry = ^_TFieldEntry;
  { A value of a record or a static array assigned from another's place, or begun or ended in its place, by its type's
    layout (_InitManagedLayout). }
  _TLayoutCopy = procedure(Dest, Source: Pointer);
  _TLayoutPlace = procedure(Place: Pointer);
  { Count Variants or OleVariants of a class's own fields from Offset in an object, Stride bytes apart (a static array's;
    _InitVariantRun). }
  _TVariantRun = record
    Offset: NativeInt;
    Count: Integer;
    Stride: Integer;
  end;
  _PVariantRun = ^_TVariantRun;
  _TTypeData = record
    MinValue: Integer;
    MaxValue: Integer;
    MinInt64Value: Int64;
    MaxInt64Value: Int64;
    NameList: PChar;
    ClassType: TClass;
    ParentInfo: _PPTypeInfo;
    PropCount: SmallInt;
    UnitName: ShortString;
    Parent: _PTypeInfo;
    OwnPropCount: Integer;
    OwnProps: _PPropInfo;
    { A set type's elements' information, through CompType (_InitSetTypeInfo). }
    CompType: _PPTypeInfo;
    Comp: _PTypeInfo;
    OwnMethodCount: Integer;
    OwnMethods: _PMethodEntry;
    OwnFieldCount: Integer;
    OwnFields: _PFieldEntry;
    { A record's, a static array's and a managed record's layout, by which CopyArray, InitializeArray and FinalizeArray
      take its values (_InitLayoutTypeInfo, _InitManagedLayout): HasLayout where it has one, LayoutSize a value's size;
      where it holds a counted part or a managed record, LayoutCopy assigns a value from another's place, as an
      assignment does, LayoutInitialize makes a value's counted parts nil without finalizing them and calls its managed
      records' Initialize, and LayoutFinalize calls their Finalize and makes its counted parts nil, else they are nil. }
    HasLayout: Boolean;
    LayoutSize: Integer;
    LayoutCopy: _TLayoutCopy;
    LayoutInitialize: _TLayoutPlace;
    LayoutFinalize: _TLayoutPlace;
    { A class's Variants and OleVariants of its own fields, in its records and static arrays too, OwnVariantRunCount runs
      of them from OwnVariantRuns (_InitClassVariants), which TObject.CleanupInstance makes Unassigned. }
    OwnVariantRunCount: Integer;
    OwnVariantRuns: _PVariantRun;
  end;
  _TTypeInfo = record
    Kind: TTypeKind;
    Name: ShortString;
    TypeData: _TTypeData;
    Rtti: Pointer;
  end;
  { A published property (System.TypInfo's TPropInfo), with Delphi's fields: PropType points to its type's information
    (TypeInfo, nil where TypeInfo describes none); GetProc and SetProc are not nil where it can be read and written,
    StoredProc where its stored specifier is not False; Index is its index specifier (Low(Integer) for none), Default its
    default (Low(Integer) for none, 0 for a string's and a real's, as dcc64's), NameIndex its place among its class's
    properties, its ancestors' first. Native Pascal's own: Size, its value's; Sub, an ordinal's TOrdType or a real's
    TFloatType (System.TypInfo's); Getter and Setter, which read and write it; Stored, where not nil, whether it is
    stored. }
  _TPropInfo = record
    PropType: _PPTypeInfo;
    GetProc: Pointer;
    SetProc: Pointer;
    StoredProc: Pointer;
    Index: Integer;
    Default: Integer;
    NameIndex: SmallInt;
    Name: ShortString;
    TypeInfo: _PTypeInfo;
    Size: Integer;
    Sub: Byte;
    Getter: _TPropAccess;
    Setter: _TPropAccess;
    Stored: _TPropStored;
  end;

  PCurrency = ^Currency;
  PShortString = ^ShortString;

  { An element of an array of const (TO-DO-PAS "Native Pascal: The Run-Time Library"): VType, Delphi's vt
    constant of the value's kind, and the value in the field of that kind, as Delphi's TVarRec names them. Its layout is
    Native Pascal's: each kind has a field of its own, not one variant part, and a string's, a WideString's, a byte
    string's and an interface's fields hold their values (counted), where Delphi's hold untyped pointers;
    string(V.VUnicodeString), WideString(V.VWideString), AnsiString(V.VAnsiString) and IInterface(V.VInterface) read
    them as Delphi's code does. A real's, a currency's and an Int64's are the address of the value, kept by the caller
    for the call, as Delphi's are; a short string's its address. }
  PVariant = ^Variant;
  POleVariant = ^OleVariant;

  TVarRec = record
    VType: Byte;
    VInteger: Integer;
    VBoolean: Boolean;
    VChar: AnsiChar;
    VWideChar: WideChar;
    VExtended: PExtended;
    VCurrency: PCurrency;
    VInt64: PInt64;
    VString: PShortString;
    VPChar: PAnsiChar;
    VPWideChar: PWideChar;
    VPointer: Pointer;
    VObject: TObject;
    VClass: TClass;
    VAnsiString: AnsiString;
    VUnicodeString: string;
    VWideString: WideString;
    VInterface: IInterface;
    VVariant: PVariant;
  end;
  PVarRec = ^TVarRec;

  { A variant's kind and value (TO-DO-PAS "Native Pascal: Variants"), Delphi's layout of 24 bytes: VType, then the value
    at offset 8; a string's characters, an interface and a variant array are an object of System.Variants' that VRef, at
    offset 16, holds, which the platform counts, so that a variant is copied, released and kept in a dynamic array as a
    string is. Variant and OleVariant are laid out as this record, and TVarData(V) is V. }
  TVarType = Word;
  TVarData = record
    VType: TVarType;
    Reserved1, Reserved2, Reserved3: Word;
    case Integer of
      0: (VSmallInt: SmallInt);
      1: (VInteger: Integer);
      2: (VSingle: Single);
      3: (VDouble: Double);
      4: (VCurrency: Currency);
      5: (VDate: TDateTime);
      6: (VBoolean: WordBool);
      7: (VShortInt: ShortInt);
      8: (VByte: Byte);
      9: (VWord: Word);
      10: (VLongWord: Cardinal);
      11: (VInt64: Int64);
      12: (VUInt64: UInt64);
      13: (VPointer: Pointer; {$IFDEF CPU32BITS} _VRefPad: Cardinal; {$ENDIF} VRef: IInterface);
      14: (VError: HRESULT);
  end;
  PVarData = ^TVarData;

const
  vtInteger = 0;
  vtBoolean = 1;
  vtChar = 2;
  vtExtended = 3;
  vtString = 4;
  vtPointer = 5;
  vtPChar = 6;
  vtObject = 7;
  vtClass = 8;
  vtWideChar = 9;
  vtPWideChar = 10;
  vtAnsiString = 11;
  vtCurrency = 12;
  vtVariant = 13;
  vtInterface = 14;
  vtWideString = 15;
  vtInt64 = 16;
  vtUnicodeString = 17;

  { A variant's kinds (TVarData.VType), Delphi's values. }
  varEmpty = $0000;
  varNull = $0001;
  varSmallint = $0002;
  varInteger = $0003;
  varSingle = $0004;
  varDouble = $0005;
  varCurrency = $0006;
  varDate = $0007;
  varOleStr = $0008;
  varDispatch = $0009;
  varError = $000A;
  varBoolean = $000B;
  varVariant = $000C;
  varUnknown = $000D;
  varShortInt = $0010;
  varByte = $0011;
  varWord = $0012;
  varLongWord = $0013;
  varUInt32 = $0013;
  varInt64 = $0014;
  varUInt64 = $0015;
  varString = $0100;
  varAny = $0101;
  varUString = $0102;
  varTypeMask = $0FFF;
  varArray = $2000;
  varByRef = $4000;



const
  S_OK = 0;
  S_FALSE = 1;
  E_NOINTERFACE = -2147467262;
  E_NOTIMPL = -2147467263;
  E_UNEXPECTED = -2147418113;

type

  TArray<T> = array of T;

  { Native Pascal's extended run-time type information, which System.Rtti reads (TO-DO-PAS "Native Pascal: System.Rtti").
    Where a program uses System.Rtti, each type the compiler describes (the program's own types, the types TypeInfo
    names, and the types of their members, ancestors and elements) has a _TRtti, which the compiler fills when the program
    starts through the routines below, and the types are linked from _RttiTypes through their Next. A member's access is
    a routine the compiler writes for it: a field's address in an object or a record; a property's value read into a
    buffer of its type, or written from one; a method called with its arguments' addresses (a var, const or out
    parameter's place itself, an open array's a dynamic array's, an untyped one's what it is given) and the address of a
    buffer for its result, on an object, a class reference or a record's address. A type's Copy assigns a value of it
    to a place of it, its Clear sets a place to its default, as an assignment does, counted values counted. Attributes
    makes the Index-th of the attributes declared on the type or the member, nil past the last. Native Pascal's layout,
    not Delphi's. }
  _TRttiCopy = procedure(Dest, Source: Pointer);
  _TRttiClear = procedure(Place: Pointer);
  _TRttiAddress = function(Instance: Pointer): Pointer;
  _TRttiAccess = procedure(Instance, Buffer: Pointer);
  _TRttiInvoke = procedure(Instance: Pointer; const Args: TArray<Pointer>; Result: Pointer);
  _TRttiAttributes = function(Index: Integer): TCustomAttribute;
  _TRttiArrayLength = function(Place: Pointer): Integer;
  _TRttiArrayElement = function(Place: Pointer; Index: Integer): Pointer;
  { A parameter: its name, its type (an open array's its elements', nil for an untyped one) and System.TypInfo's
    TParamFlags as a byte. }
  _TRttiParameter = record
    Name: string;
    TypeInfo: _PTypeInfo;
    Flags: Byte;
  end;
  { A field: its name, type, System.TypInfo's TMemberVisibility, offset in its record or after its object's header. }
  _TRttiField = record
    Name: string;
    TypeInfo: _PTypeInfo;
    Visibility: Byte;
    Offset: Integer;
    Address: _TRttiAddress;
    Attributes: _TRttiAttributes;
  end;
  { A property: Getter nil where it cannot be read, Setter where it cannot be written. }
  _TRttiProperty = record
    Name: string;
    TypeInfo: _PTypeInfo;
    Visibility: Byte;
    Getter, Setter: _TRttiAccess;
    Attributes: _TRttiAttributes;
  end;
  { A method: System.TypInfo's TMethodKind, its visibility, its flags (_RttiClassMethod and the others), its result's type
    (nil for a procedure's), its parameters, and its call (nil where Native Pascal cannot call it so). }
  _TRttiMethod = record
    Name: string;
    Kind: Byte;
    Visibility: Byte;
    Flags: Byte;
    ReturnType: _PTypeInfo;
    Parameters: TArray<_TRttiParameter>;
    Invoke: _TRttiInvoke;
    Attributes: _TRttiAttributes;
  end;
  { A type's: its unit-qualified name, size, flags (_RttiDeclared and the others), an ordinal type's TOrdType or a real
    type's TFloatType in Sub, a static array's number of elements; its Copy and Clear; a class's ancestor or an
    interface's parent; an array's or a dynamic array's elements' type, a set's elements', a pointer's target's, a class
    reference's class's; a class's reference; an interface's GUID; its own fields, properties and methods, in their
    order; its attributes; a dynamic array's length and its elements' addresses (_RttiArray); and Cache, System.Rtti's
    object for the type. }
  _TRtti = record
    Next: _PTypeInfo;
    QualifiedName: string;
    Size: Integer;
    Flags: Integer;
    Sub: Integer;
    Count: Integer;
    Copy: _TRttiCopy;
    Clear: _TRttiClear;
    Parent: _PTypeInfo;
    Element: _PTypeInfo;
    ClassRef: TClass;
    Guid: TGUID;
    Fields: TArray<_TRttiField>;
    Properties: TArray<_TRttiProperty>;
    Methods: TArray<_TRttiMethod>;
    Attributes: _TRttiAttributes;
    ArrayLength: _TRttiArrayLength;
    ArrayElement: _TRttiArrayElement;
    Cache: TObject;
  end;
  _PRtti = ^_TRtti;

const
  { _TRtti's Flags: declared by the program (its members described), an interface with a GUID, a managed type. }
  _RttiDeclared = 1;
  _RttiHasGuid = 2;
  _RttiManaged = 4;
  { _TRttiMethod's Flags: a class method, a static one, called through its class's table (TRttiMethod.DispatchKind). }
  _RttiClassMethod = 1;
  _RttiStatic = 2;
  _RttiVirtual = 4;

type
  { An exception as Windows describes one, Delphi's TExceptionRecord (Windows' EXCEPTION_RECORD, 152 bytes), which SysUtils
    gives Exception.RaisingException and Exception.GetExceptionStackInfoProc as an exception is raised (TO-DO-PAS "npas: -g
    and the Unhandled Exception's Frames"): a raise's own as Delphi's, ExceptAddr and ExceptObject its two parameters. }
  PExceptionRecord = ^TExceptionRecord;
  TExceptionRecord = record
    ExceptionCode: Cardinal;
    ExceptionFlags: Cardinal;
    ExceptionRecord: PExceptionRecord;
    ExceptionAddress: Pointer;
    NumberParameters: Cardinal;
    case Boolean of
      True: (ExceptionInformation: array[0..14] of NativeUInt);
      False: (ExceptAddr: Pointer; ExceptObject: Pointer);
  end;

var
  { What the program returns when its main block ends; Halt returns its own code instead. }
  ExitCode: Integer;
  { Whether the program is a library, a DLL, which the compiler makes true in one (TO-DO-PAS "Native Pascal: Libraries"). }
  IsLibrary: Boolean;
  { The image's module handle, the executable's or the library's, which the compiler sets before the program starts. }
  HInstance: HINST;
  { What a library calls when a thread starts (2) or ends (3), and when it is unloaded (0), before its finalization: nil
    for nothing, as Delphi's. _DllNotify calls it. }
  DllProc: TDLLProc;
  { The same with a reserved pointer, nil, after the reason, called instead of DllProc where it is set, as dcc64 37.0's
    library calls it (TO-DO-PAS "Native Pascal: The SysInit Unit", its probes). HInstance, DllProc and DllProcEx are
    SysInit's in Delphi; Native Pascal's System declares them for its own code, and its SysInit names them. }
  DllProcEx: TDLLProcEx;
  { A variant's text, as System.Variants writes it for Format, which its initialization sets, for SysUtils' Format of a
    variant in an array of const, which only %s takes (TO-DO-PAS "Native Pascal: Variants" and "Native Pascal: Format's
    %x of a Variant as dcc64's"); nil where no unit uses variants. }
  _VarToUStrProc: function(const V: TVarData): string;

threadvar
  { The program's object a COM reference points into, which the compiler finds by asking the reference's QueryInterface for
    an interface ID of its own: the COM tables of the program's classes that implement IInterface answer it by storing
    their object here, as the _IComIInterface whose methods are their table's, and refusing, so that the compiler then
    asks and counts through the table the reference points to, as Delphi's as, Supports and QueryInterface of a COM
    reference ask it (TO-DO-PAS "Native Pascal: A COM Reference's as Asks Its Object's QueryInterface", "Native Pascal: A
    COM Reference's Own Questions Asked Through Its Table"); nil before and after each such question, and not counted. }
  _ComQueried: _IComIInterface;

var
  { How many places of [Weak] references _WeakAssign keeps (TO-DO-PAS "Native Pascal: Interface Delegation and Weak
    References"), which the compiler's checks read. }
  _WeakCount: Integer;

{ Exceptions (TO-DO-PAS "Native Pascal: Exceptions"; "Native Pascal: ExceptAddr and ExceptObject in a finally an Exception
  Passes Through"). ExceptObject is the latest exception raised or being handled, as Delphi's: the one the except block
  being run handles, or one raised since that passes through the code being run (a finally part, a destructor called as
  it passes), nil where there is none; and nil once the program acquired it. AcquireExceptionObject keeps it from being
  freed when its handler ends, the program then freeing it, and returns it (Delphi's returns it as a Pointer), nil where
  it was acquired already; ReleaseExceptionObject gives it back to its handler. Each thread's own (TO-DO-PAS "Native
  Pascal: Threads"). }
function ExceptObject: TObject;
{ The address of ExceptObject's exception, as Delphi's: where it was raised, the return address of the raising or the
  failing routine's call that raises it (of _Raising, or of the platform's helper for the failure); or what raise … at
  gave it (TO-DO-PAS "Native Pascal: Real48 and raise … at", "Native Pascal: ExceptAddr as the Raise's Address"); nil
  where there is none. }
function ExceptAddr: Pointer;
{ The return address of the routine that calls it, an address in its caller's code after the call, as Delphi's (TO-DO-PAS
  "Native Pascal: Abort's ExceptAddr as Its Caller's"): the first of the stack's frames after its own and its caller's.
  The compiler calls _ReturnAddress in its place, with the address of a variable of the caller's, which it sets: a call
  given that is never a tail call, which would take the caller's frame away (a function's result at -O2). The compiler
  never inlines either, nor a routine that calls ReturnAddress, so that the frames they skip are theirs. }
function ReturnAddress: Pointer;
function _ReturnAddress(Anchor: PPointer): Pointer;
function AcquireExceptionObject: TObject;
procedure ReleaseExceptionObject;
{ What the program does with an exception it does not handle, where it does not use SysUtils: runtime error 217, as Delphi's.
  Where SysUtils sets _UnhandledProc (its initialization), what it does instead: the code that leaves a routine whose
  address Windows calls (a thread's start) calls this one, since it may be lowered without SysUtils, in System's .nlib
  (TO-DO-PAS "Native Pascal: The Run-Time Library as .nlib Files"). }
var
  _UnhandledProc: function(E: TObject): Integer;
  { What _Raising gives the frames it kept, where SysUtils sets it (its initialization): the exception, its address, the
    return addresses and their count. }
  _RaisingProc: procedure(E: TObject; Address: Pointer; Frames: PPointer; Count: Integer);

function _UnhandledException(E: TObject): Integer;
{ Where an object is raised (TO-DO-PAS "npas: -g and the Unhandled Exception's Frames"; Documents/architecture/
  native-debug-info-v1-draft.md, section 7.3): the compiler calls it before each raise statement's exception is raised
  (not raise; in a handler), with Skip 1, At whether the raise gives its address with at and Address that address; where
  a range or an overflow check it makes fails, with Skip 1, raising what it returns, E; and in the constructor of the
  exception of a failure the platform finds, with Skip 2. The return addresses of the stack's frames, the first that of
  the raising routine (its caller's with Skip 1, its caller's caller's with Skip 2), are the exception's: where SysUtils
  has set _RaisingProc, it gives it at most 60 of them; and the first is the exception's address, unless the raise gave
  one, which it gives _RaisingProc and records with the exception for ExceptAddr, after _RaisingProc, whose hooks may
  raise exceptions of their own (TO-DO-PAS "Native Pascal: ExceptAddr as the Raise's Address"). The compiler never
  inlines it, nor the failures' constructors, so that the frames it skips are theirs. }
function _Raising(E: TObject; Skip: Integer; At: Boolean; Address: Pointer): TObject;
{ The exceptions raised or being handled, each with its address, the latest last, as Delphi keeps them (TO-DO-PAS "Native
  Pascal: ExceptAddr and ExceptObject in a finally an Exception Passes Through"), so that one raised and handled while
  another passes takes nothing from the other: _Raising records each exception raised, and _Reraise each raise; again,
  with its handler's address. The compiler keeps _TryCount as each try statement with handlers starts; a handler of E
  calls _HandlerStarts as it starts, with that count, which takes out each exception raised in the try since (E, and any
  another went on in place of, as one raised in a finally part does, or that another language's code handled) and
  records E as handled, its address and whether it was acquired kept; and _HandlerEnds as it ends, however it ends,
  which takes E out and frees it by _FreeObject, unless the program acquired it or it is still recorded, raised again
  (raise;, raise E) or handled further in. _Unhandled forgets them all, where an exception is not handled. E is any
  object a catch-all took, a C# exception among them in a program that joins C# code, which a TObject holds there: these
  read and compare it, and call none of TObject's methods on it (TO-DO-PAS "Native Pascal: A C# Exception in Pascal's
  Handlers"). }
function _TryCount: Integer;
procedure _HandlerStarts(E: TObject; Count: Integer; At: Int64);
procedure _HandlerEnds(E: TObject);
procedure _Reraise(E: TObject);
procedure _Unhandled;
{ Stack space remaining in the current frame (HNIR's StackAvailable), for the unified exception lifetime protocol. }
function _StackAvailable: Int64; external '$hnir' name 'stack-available';
{ Cross-language exception lifetime hooks ("Across" slice 8): stubs returning False in a Pascal-only program, wired by
  NlibJoin to NativeCore.ExceptionLifetime when joined with C#'s core. }
function _ExceptionRaised(E: TObject; At: Int64): Boolean;
function _ExceptionCaught(E: TObject; At: Int64): Boolean;
function _ExceptionReleased(E: TObject): Boolean;
function _ExceptionAcquired(E: TObject): Boolean;
function _ExceptionUnacquired(E: TObject): Boolean;
{ Removes an unhandled entry for E from RaiseList; wired from NativeCore.ExceptionLifetime.NotifyCaught when joined. }
procedure _ClearRaised(E: TObject);
{ An object freed by the platform's Free of any object, nothing for nil: a Pascal object through TObject's Free, another
  language's, a C# exception a catch-all took, by its own destructors, whose class has no Destroy for TObject's Free to call
  (HNIR's Free of an object slot; TO-DO-PAS "Native Pascal: A C# Exception in Pascal's Handlers"). }
procedure _FreeObject(Obj: TObject); external '$hnir' name 'free-object';
{ Whether Obj is an object whose class is not under TObject: in a program that joins C# code, where TObject's parent is
  System.Object's class, a C# exception the program acquired (AcquireExceptionObject), which a call of TObject's Destroy on a
  TObject, TObject's Free's and FreeAndNil's among them, frees by _FreeObject, since its class has no BeforeDestruction or
  Destroy (the compiler's test before such a call; TO-DO-PAS "Native Pascal: An Acquired C# Exception Freed Through
  TObject.Free"). False for nil, and in a program that joins no C# code, where every object is a TObject. }
function _NotTObject(Obj: TObject): Boolean;

{ System.Object's Dispatch of an object of a class not under TObject, a Pascal class derived from a C# class, which a
  TObject holds here (the across draft's section 8.11, item 18; TO-DO-PAS "Native Pascal: System.Object's Services on a
  Class Derived From C#"): the message method of its class or its nearest ancestor that has one called, as TObject's
  Dispatch calls it, and nothing where none has, since DefaultHandler is TObject's virtual method, which its class has not. }
procedure _ObjectDispatch(Instance: TObject; var Message);

{ The error code of the last of Windows' calls of this thread that failed, as Delphi's (TO-DO-PAS "Native Pascal: The
  Run-Time Library"). }
{$IFDEF POSIX}
function GetLastError: Integer;
{$ELSE}
function GetLastError: Integer; stdcall; external 'kernel32.dll' name 'GetLastError';
{$ENDIF}
{ Interfaces (TO-DO-PAS "Native Pascal: Interfaces"): GetInterface's operation, which finds an interface by its GUID among
  those that the object's class and its ancestors list, the nearest first, by their descriptors (HNIR's, Documents/architecture/
  object-model-v1-draft.md, section 4.7), the reference stored where Obj points; a TGUID compared with, and made of, the parts
  the compiler gives an interface's GUID as (D4's bytes in a UInt64, the first lowest). }
function _GetInterface(Instance: TObject; const IID: TGUID; Obj: Pointer): Boolean; external '$hnir' name 'get-interface';
{ Whether a class or an ancestor lists the interface whose GUID is IID, by a property too, as GetInterface finds an
  object's, from the class alone (SysUtils' Supports of a class; TO-DO-PAS "Native Pascal: Supports of a Class
  Reference"); a nil class an access through nil, as Delphi's reads its table. }
function _ClassGetInterface(AClass: TClass; const IID: TGUID): Boolean; external '$hnir' name 'class-get-interface';
function _SameGUID(const G: TGUID; D1: Cardinal; D2, D3: Word; D4: UInt64): Boolean;
function _MakeGUID(D1: Cardinal; D2, D3: Word; D4: UInt64): TGUID;
{ What an `as` with an interface does where the object does not give it, without SysUtils: runtime error 228, as Delphi's. }
procedure _IntfCastError;
{ X is C and X as C where C is a class reference's value, not a class's name (TO-DO-PAS "Native Pascal: is and as With a
  Class Reference's Value"): whether X is an object of the class C holds or of a class descending from it, nil none; and X
  itself where it is, nil too, else a failed class typecast (EInvalidCast with SysUtils, runtime error 219 without), as
  Delphi's. A nil class reference holds no class: InheritsFrom(nil) is False, as Delphi's. }
function _IsClass(Instance: TObject; AClass: TClass): Boolean;
function _AsClass(Instance: TObject; AClass: TClass): TObject;
{ COM references as IInterface (TO-DO-PAS "Native Pascal: COM's Remaining Parts"): the compiler's conversion of a COM
  reference to IInterface, nil for nil; a COM object's QueryInterface, called through its table, which stores the
  reference it gives where Obj points; and a reference that QueryInterface or GetInterface stored in two words its caller
  cleared, released, a Pascal interface's where both are set, a COM one's (one word) where only the first is, since the
  caller of Supports(Instance, IID) does not know which an IID gives. }
function _ComObjectReference(const Unknown: _IComUnknown): IInterface;
{ The COM object's IUnknown that a COM reference made an IInterface holds, nil for any other interface, which the
  compiler gives Windows where it takes an IUnknown. }
function _ComObjectUnknown(const Instance: IInterface): _IComUnknown;
{ An IInterface as the COM object's IUnknown that the compiler gives Windows where it takes one (Documents/architecture/
  object-model-v1-draft.md, section 4.8): nil for nil; the COM object's that a COM reference made an IInterface holds; else the
  object's first COM interface, the first that the nearest of its class and its ancestors that lists one lists, whose table
  answers QueryInterface for all of them; for an object that has none, _IntfCastErrorProc where SysUtils sets it (EIntfCastError),
  else runtime error 228. }
function _ComUnknownOf(const Instance: IInterface): _IComUnknown;
{ The pointer the compiler gives Windows where it takes an IUnknown for an IInterface that is not nil and whose object is not
  a COM object of the program's (TO-DO-PAS "Native Pascal: An IInterface Given to Windows as the Pointer It Holds"): the
  COM object's that a COM reference made an IInterface holds, not counted; for any other object, _IntfCastErrorProc where
  SysUtils sets it (EIntfCastError), else runtime error 228, as _ComUnknownOf. }
function _ComObjectPointer(const Instance: IInterface): Pointer;

var
  { SysUtils' EIntfCastError, which it sets where the program uses it, for _ComUnknownOf. }
  _IntfCastErrorProc: procedure;

function _ComQueryInterface(const Unknown: _IComUnknown; const IID: TGUID; Obj: Pointer): HRESULT;
{ A COM object's QueryInterface, the first entry of its table, called with the COM reference This, the interface ID IID
  points to and the place Obj points to, where it stores the reference it gives, and the HRESULT it gives. }
function _ComQuery(This, IID, Obj: Pointer): HRESULT;
{ A COM object's AddRef and Release, the second and third entries of its table, called with the COM reference This, and
  the count each gives, as the compiler calls them for _AddRef and _Release called on a COM reference (TO-DO-PAS "Native
  Pascal: A COM Reference's _Release Returns the Object's Count"). }
function _ComAddRef(This: Pointer): Integer;
function _ComRelease(This: Pointer): Integer;
procedure _ReleaseQueried(Found: Pointer);
{ An interface written where an 8-byte integer or a pointer is, IFoo(N) := I (TO-DO-PAS "Native Pascal: An Interface Cast
  to or From an 8-Byte Integer"): a Native Pascal interface is its object and its table, which no 8 bytes hold, so the
  place gets its object's address, nil for nil, as the compiler casts an interface to an integer; the new reference is
  counted and the old one, the object the place held, released, as Delphi counts the interface such a place holds. }
procedure _IntfToBits(Place: Pointer; const Intf: IInterface);
{ A method reference as an IInterface, Delphi's reference itself, which a variant holds (TO-DO-PAS "Native Pascal: A
  Reference-to Value's Variant Holding the Reference Itself"): Native Pascal's reference is the platform's counted
  delegate, no interface, so an object holds it for its interfaces, one object for each delegate while interfaces refer
  to it, so that two interfaces of one reference are one, as Delphi's are, nil for nil (_IntfFromRef); and the reference
  such an interface holds, TRef(I), nil for nil and for an interface no reference gave, which Delphi's cast reads as a
  reference whatever it is (_RefFromIntf). The compiler passes and takes the reference's bits, which neither counts. A
  reference cast to an interface other than IInterface (IFoo(PR^), TO-DO-PAS "Native Pascal: An Interface Other Than
  IInterface From a Reference-to Value") is the same object with the table of IFoo of a class of the compiler's own,
  derived from _TRefHolder without fields of its own, whose first method after IInterface's calls the reference, as
  Delphi's slot 3 does; the object is made of that class where the reference has none yet (_IntfFromRefOf). }
type
  _TRefHeld = reference to procedure;

  _TRefHolder = class(TInterfacedObject, IInterface)
  private
    Key: Pointer;
    Index: Integer;
    Reference: _TRefHeld;
  protected
    function _Release: Integer; stdcall;
  end;

  _TRefHolderClass = class of _TRefHolder;

function _IntfFromRef(Reference: Pointer): IInterface;
function _IntfFromRefOf(Reference: Pointer; Holder: _TRefHolderClass): IInterface;
function _RefFromIntf(const Intf: IInterface): Pointer;
{ COM's BSTR (TO-DO-PAS "Native Pascal: COM's Out IUnknowns and the Rest of Winapi.ActiveX"): a COM method's out WideString
  or safecall WideString result is the BSTR Windows gives, which the compiler takes as a string and frees (_BstrToString);
  a class's method of one gives Windows a BSTR that Windows frees (_StringToBstr), nil for ''. }
function _BstrToString(Bstr: PWideChar): string;
function _StringToBstr(const S: string): PWideChar;

type
  { A safecall method's failure, as Delphi's SafeCallErrorProc takes it; Native Pascal gives no address (nil). }
  TSafeCallErrorProc = procedure(ErrorCode: HRESULT; ErrorAddr: Pointer);

var
  { Called with a safecall method's failing HRESULT before it is raised, as Delphi's; System.Win.ComObj sets it to raise
    EOleSysError. }
  SafeCallErrorProc: TSafeCallErrorProc;
  { SysUtils' ESafecallException, which it sets where the program uses it. }
  _SafeCallErrorProc: procedure(ErrorCode: HRESULT);

{ What a call of a safecall method does with its HRESULT (_CheckSafeCall): a failure, a negative one, given to
  SafeCallErrorProc, then _SafeCallErrorProc, else runtime error 229, as Delphi's (_SafeCallError). }
procedure _CheckSafeCall(ErrorCode: HRESULT);
procedure _SafeCallError(ErrorCode: HRESULT);
{ [Weak] references (TO-DO-PAS "Native Pascal: Interface Delegation and Weak References"): each holds its object
  uncounted, in a place the compiler gives (a field's, a variable's), which _WeakAssign sets and keeps track of, and
  _WeakClear sets to nil when the object is freed or its fields ended (TObject's FreeInstance and CleanupInstance). The
  compiler calls _WeakAssign with nil when the place goes away (a
  routine's end, its object's freeing). }
procedure _WeakAssign(Slot: _PObject; Obj: TObject);
procedure _WeakClear(Obj: TObject);

{ The routines the compiler calls for Write and WriteLn to the console, for Round and for Halt (TO-DO-PAS "Native Pascal:
  The First Programs"). A program does not call them itself. Write's text goes to a buffer, which the end of each Write
  and WriteLn sends to Output as UTF-8 (_WriteFlush), as Delphi's Write without a file writes to Output, its buffer
  (SetTextBuf's included) written out as Write(Output, ...) writes it. Width is the field's width (-1 where none is given),
  right-aligned; Decimals a real's digits after the point in fixed notation, or -1 for scientific notation. }
procedure _WriteChar(C: Char; Width: Integer);
procedure _WriteString(const S: string; Width: Integer);
{ An AnsiChar's text, S the character its byte makes: padded as a string where Width is above 0, not at all below. }
procedure _WriteAnsiChar(const S: string; Width: Integer);
procedure _WriteBoolean(B: Boolean; Width: Integer);
procedure _WriteInteger(Value: Int64; Width: Integer);
procedure _WriteUnsigned(Value: UInt64; Width: Integer);
procedure _WriteReal(Value: Double; Width, Decimals: Integer);
procedure _WriteCurrency(Value: Int64; Width, Decimals: Integer);
procedure _WriteComp(Value: Int64; Width, Decimals: Integer);
procedure _WriteLine;
procedure _WriteFlush;
function _Round(X: Double): Int64;
{ What SysUtils' conversions of reals call (TO-DO-PAS "Native Pascal: The Run-Time Library"): X, above 0, to Digits
  significant digits (1 to 17), Mantissa, of exactly Digits digits, times 10 to the power Exponent - Digits + 1, rounded
  exactly; X, not below 0, times 10 to the power N rounded exactly to an integer, a half away from zero (below 2^61); the
  power of ten of X's first digit, exactly; and X times 10 to the power N. }
procedure _Significant(X: Double; Digits: Integer; var Mantissa: UInt64; var Exponent: Integer);
function _ScaleRound(X: Double; N: Integer): UInt64;
function _DecimalExponent(X: Double): Integer;
function _Scale10(X: Double; N: Integer): Double;
{ X, finite and above 0, times 10 to the power N (from -341 to 341) rounded to the nearest double, a half to the even
  one, where that is a normal double: the steps of SysUtils' scaling of a real to 18 digits as dcc64 37.0 scales it
  (TO-DO-PAS "Native Pascal: SysUtils' Real Digits Where dcc64 Scales to 18 Digits"). }
function _TimesPower10(X: Double; N: Integer): Double;
{ A real's text to the double nearest its value (TO-DO-PAS "Native Pascal: Text to Reals Exactly"): its digits added one
  by one to a _TDigits, after _StartDigits, its exponent added to Exponent, then _DigitsToReal: the double nearest the
  digits times 10 to the power Exponent, a half to the even one, as Delphi's StrToFloat gives it, an infinity above the
  greatest double, 0 below half the least. The first _ReadDigits significant digits are kept, the others only where they
  are not 0 (Sticky), which is all their rounding needs: a half between two doubles has at most 767 significant digits. }
const
  _ReadDigits = 780;
type
  _TDigits = record
    Count, Exponent: Integer;
    Sticky: Boolean;
    Digits: array[0.._ReadDigits] of Byte;
  end;
procedure _StartDigits(var D: _TDigits);
procedure _AddDigit(var D: _TDigits; Digit: Integer; Fraction: Boolean);
function _DigitsToReal(var D: _TDigits): Double;
{ Str and Val (TO-DO-PAS "Native Pascal: The Reference's Smaller Gaps"). Str's text is what Write would write, which
  _StrStart sends to a string until _StrEnd returns it. Val's value is S's, after its leading spaces, S ending at its
  end or at a #0: an integer's, a sign and decimal digits or hexadecimal ones after $, x or 0x; a real's, a sign, digits
  with a point and an exponent; Code 0, or the position of the character that is not part of one (one past S's end
  where it stops short) and the value read before it, as dcc64 37.0's (TO-DO-PAS "Native Pascal: Val's Value After an
  Error"). _ValInteger's is an Integer's (Int64's where Wide, which a Cardinal's is too), a decimal digit that makes it
  greater an error, a hexadecimal one in its bits; _ValUnsigned's a UInt64's, a minus sign's digit other than 0 an
  error; a real's above the greatest double is an infinity. }
procedure _StrStart;
function _StrEnd: string;
function _ValInteger(const S: string; var Code: Integer; Wide: Boolean): Int64;
function _ValUnsigned(const S: string; var Code: Integer): UInt64;
function _ValReal(const S: string; var Code: Integer): Double;
{ Currency (TO-DO-PAS "Native Pascal: Currency and Comp"), an Int64 of ten-thousandths, which the compiler gives these
  its Int64s: A times B divided by 10000, exactly through 128 bits, rounded to an integer, a half to the even one (a
  product beyond Int64 wraps); A divided by 10000 rounded so; and Val's, S read as _ValReal reads a real, its double
  times 10000 rounded as Round rounds it (Low(Int64) beyond Currency's range), as dcc64 37.0's (TO-DO-PAS "Native
  Pascal: Val's Value After an Error"). }
function _CurrMul(A, B: Int64): Int64;
function _CurrRound(A: Int64): Int64;
function _ValCurrency(const S: string; var Code: Integer): Int64;
{ The products and quotients dcc64 37.0 computes by a call of its own, checked without overflow checks too (TO-DO-PAS
  "Native Pascal: A Currency Product and a Comp or Currency Quotient Checked as dcc64's"; the frontend's Lowerer.Currency.cs'
  ScaledCallValue): a Currency product as _CurrMul's, failing as an integer division beyond an Int64 does where it is
  beyond one; a quotient of A by B, each an Int64 of its scale (a Currency's ten-thousandths, a Comp's or an integer's
  units), divided as reals and scaled by 10^Scale (Scale B's scale less A's: 4, 0 or -4), reZeroDivide's error for a B
  of 0; an integer A by a Currency B, a Currency: A's ten-thousandths times 10000 divided by B, rounded to an integer, a
  half to the even one, for a B above 0 and cut toward 0 for a B below it, an integer division by 0 for a B of 0, and
  one beyond an Int64 where the quotient is beyond one. }
function _CurrMulChecked(A, B: Int64): Int64;
function _ScaledDiv(A, B: Int64; Scale: Integer): Double;
function _IntCurrDiv(A, B: Int64): Int64;
{ A range of an array constructor (TO-DO-PAS "Native Pascal: The Refusal Table's Small Constructs"): each value from Low
  to High stored in the elements of Size bytes from the one at Index on, the index after them returned. }
function _RangeFill(Elements: PByte; Size, Index: Integer; Low, High: Int64): Integer;
procedure _Halt(Code: Integer);
{ Called first by a Pascal program's block where the build joins no C# code: from then on, a text file's buffer, Output's
  and ErrOutput's included, is written out at the end of each Write and WriteLn only where it is a character device (the
  console), else when it is full, at Flush and CloseFile, at a runtime error's line and at Halt, after the finalizers, as
  dcc64 37.0's programs write theirs (TO-DO-PAS "Native Pascal: A Text File's Buffer at Its End and Output's Buffer for
  Write Without a File"). Elsewhere (a library, a C# program's Pascal code) Output is written out at the end of each, as
  before, so that what Pascal code writes keeps its place among what other code writes. }
procedure _HoldOutput;
{ The process ended at once with Code as its exit code, what Output holds not written and no finalization section run. }
procedure _Terminate(Code: Integer);
{ A crash in a program without SysUtils (TO-DO-PAS "Native Pascal: finally Parts Run Before a Crash Without SysUtils, and
  the Standard Files' InOutFunc and FlushFunc, as dcc64"): the object the platform raises for a division by zero, an
  access through nil or an integer division's overflow, and Windows' exception code for it, kept by its constructor.
  _Crashed is True of that object, which a handler of TObject's then throws on, so that no handler handles it and the
  finally parts around run; the program's handler of an unhandled exception (_UnhandledException) then ends the process
  with the code (_Terminate), with no runtime error, as dcc64 37.0's programs end at the processor's exception after
  their finally parts (TO-DO-PAS "Native Pascal: Runtime Errors Without SysUtils as dcc64's"). }
procedure _Crash(E: TObject; Code: Integer);
function _Crashed(E: TObject): Boolean;
{ The program's finalizers that have not begun, every module's, in their order: HNIR's RunFinalizers, which the compiler
  puts where it is called ("Across" slice 3, Documents/architecture/pascal-csharp-across-draft.md, section 5.2), so that
  Halt in a finalization section goes on with the next, as Delphi's does. Halt runs it. }
procedure _Finalize; external '$hnir' name 'run-finalizers';
{ A library's notification, which its DLL's entry point calls with the reason other than its loading (TO-DO-PAS "Native
  Pascal: Libraries"): DllProc's, where it is set. }
procedure _DllNotify(Reason: Integer);

{ Files (TO-DO-PAS "Native Pascal: Text Files, Read and ReadLn"). Text and TextFile, file of T and file are TFileRec, which the compiler lays a file
  variable out as, and whose address it gives the routines below. Mode is Delphi's fmClosed, fmInput, fmOutput or
  fmInOut (0 before AssignFile); RecSize a typed or an untyped file's record's size; CodePage a text file's, Windows'
  ANSI code page (0) where AssignFile is not given one, as Delphi's, the console's UTF-8; Buffer a text file's, BufPos
  and BufEnd where it is; CharDevice whether a text file's handle is a character device, the console, whose buffer the
  end of each Write and WriteLn writes out (_HoldOutput). Input, Output and ErrOutput are the console's, opened at their
  first use, as dcc64 37.0's (OpenStandard). An I/O error sets
  InOutRes, which IOResult gives and clears; while it is set, the routines still run, as dcc64 37.0's do (TO-DO-PAS
  "Native Pascal: I/O Routines While InOutRes Is Set, and a Pending I/O Error at a Console Write, as dcc64's"): one that
  fails sets its own code in its place, one that succeeds leaves it. Under $I+ the compiler calls _IOCheck after each,
  and after a Write or WriteLn to the console, which raises SysUtils' EInOutError where the program uses SysUtils
  (_IOErrorProc), else ends the program with the runtime error of the code, as Delphi's.
  A text file's buffer is BufPtr's BufSize bytes: its own Buffer's 128, which AssignFile and the console's opening give
  it, as Delphi's, or the ones SetTextBuf gives it, which it keeps until AssignFile. A text file device driver (TO-DO-PAS
  "Native Pascal: Text Files' Device Drivers") is a program's: it sets OpenFunc (and BufPtr and BufSize, Buffer's for one),
  which Reset, Rewrite and Append call with Mode fmInput, fmOutput or fmInOut, and which sets the other three, functions of
  TTextIOFunc's type, as Delphi's: InOutFunc empties the buffer when it is full, for Flush and before CloseFile's CloseFunc,
  and fills it for Read where it is used up (BufEnd the bytes it holds); FlushFunc ends each Write and WriteLn; a non-zero
  result is an I/O error's code. The driver's data is UserData's; WriteLn ends its lines with CR LF only where Flags has
  tfCRLF, which AssignFile gives a file. A text file System opens has System's own functions, which AssignFile (OpenFunc)
  and the file's opening set, as Delphi's System sets its own (TextFunctions). }
type
  TTextBuf = array[0..127] of AnsiChar;
  PTextBuf = ^TTextBuf;
  TFileRec = record
    Handle: THandle;
    Mode: Integer;
    RecSize: Integer;
    CodePage: Word;
    Flags: Word;
    IsText: Boolean;
    IsDevice: Boolean;
    CharDevice: Boolean;
    Name: string;
    BufPtr: PAnsiChar;
    BufSize: Integer;
    BufPos: Integer;
    BufEnd: Integer;
    OpenFunc: Pointer;
    InOutFunc: Pointer;
    FlushFunc: Pointer;
    CloseFunc: Pointer;
    UserData: array[1..32] of Byte;
    Buffer: TTextBuf;
    { A text file in UTF-8's characters decoded and not yet read, DecodedCount of them from Decoded[0], DecodedKind
      saying which reads take them, as dcc64 37.0 keeps them (ReadSequence): fields of their own after Buffer, as
      dcc64 37.0's TTextRec keeps its multi-byte state after its Buffer, the fields before them where they were, so
      that the record is 264 bytes (TO-DO-PAS "Native Pascal: TFileRec's UTF-8 State in Fields of Its Own"). }
    Decoded: array[0..3] of Char;
    DecodedCount: Byte;
    DecodedKind: Byte;
  end;
  { A file variable's address, as the compiler gives it to the routines of files: a name of Native Pascal's own, dcc64
    37.0 declaring no _PFileRec. }
  _PFileRec = ^TFileRec;
  TTextRec = TFileRec;
  TTextIOFunc = function(var F: TTextRec): Integer;
  TFileIOFunc = function(var F: TFileRec): Integer;

const
  fmClosed = $D7B0;
  fmInput = $D7B1;
  fmOutput = $D7B2;
  fmInOut = $D7B3;
  tfCRLF = $1;

var
  Input, Output, ErrOutput: Text;
  { The access Reset gives a typed or an untyped file, by its low two bits: 0 reading, 1 writing, 2 and 3 both, as
    dcc64 37.0's; Rewrite opens for both whatever it holds. }
  FileMode: Byte = 2;
  _IOErrorProc: procedure(Code: Integer);

threadvar
  { The last I/O error's code, which IOResult gives and clears: each thread's own, as Delphi's (TO-DO-PAS "Native Pascal:
    Threads"). }
  InOutRes: Integer;

function IOResult: Integer;
{ Flush writes out what a text file's buffer holds and gives the I/O error it meets, in InOutRes too, as dcc64 37.0's
  function does (TO-DO-PAS "Native Pascal: System Routines npas Lacks"): 103 for a file that is not open, 0 for one open
  for input, which it leaves; 0 where it succeeds while InOutRes holds an earlier error, which it keeps. The compiler
  calls _IOCheck after it under $I+. }
function Flush(var T: Text): Integer;
procedure SetTextCodePage(var T: Text; CodePage: Word);
function GetTextCodePage(var T: Text): Word;

{ Folders, as dcc64 37.0's (TO-DO-PAS "Native Pascal: System Routines npas Lacks"): ChDir, MkDir and RmDir of a string or
  a PChar make a folder the current one, make one and remove one; where Windows fails, its error is the I/O error (2 a
  folder not found, 3 a path, 5 access denied, 123 a name Windows does not take, 183 one that is there), and the
  compiler calls _IOCheck after them under $I+, as after the file routines. GetDir is the compiler's (_GetDir). }
procedure ChDir(const S: string); overload;
procedure ChDir(P: PChar); overload;
procedure MkDir(const S: string); overload;
procedure MkDir(P: PChar); overload;
procedure RmDir(const S: string); overload;
procedure RmDir(P: PChar); overload;

{ What the compiler calls for the file routines: Kind 0 for a text file, 1 for a typed one, 2 for an untyped one; nil
  for Read's and Eof's console. Eof of a text file is _Eof (104 where it is not open for input), of a typed or an
  untyped file _RecordEof (103 where it is not open), as dcc64 37.0's. }
procedure _AssignFile(F: _PFileRec; const Name: string; CodePage: Word);
procedure _ResetFile(F: _PFileRec; Kind, RecSize: Integer);
procedure _RewriteFile(F: _PFileRec; Kind, RecSize: Integer);
procedure _AppendFile(F: _PFileRec);
procedure _CloseFile(F: _PFileRec);
procedure _EraseFile(F: _PFileRec);
procedure _RenameFile(F: _PFileRec; const NewName: string);
function _Eof(F: _PFileRec): Boolean;
function _RecordEof(F: _PFileRec): Boolean;
function _Eoln(F: _PFileRec): Boolean;
{ A character read, #26 at the file's end; Wide for a Char's, which skips the byte after a #26 the file holds, as dcc64
  37.0's Read of a Char does, where an AnsiChar's does not (TO-DO-PAS "Native Pascal: Read of a Char After #26 as
  dcc64's"). }
function _ReadChar(F: _PFileRec; Wide: Boolean): Char;
function _ReadString(F: _PFileRec): string;
{ A number read from a text file as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: A Number Read From a Text File Whose
  Word Is Not a Number, as dcc64"): an integer within 32 bits (_ReadInteger32, for the variables of Integer's values),
  within 64 (_ReadInteger, for Int64, Cardinal and the others of 4 or 8 bytes) or unsigned within 64 (_ReadUnsigned, for
  UInt64 and NativeUInt), and a real (_ReadReal); a word that is not one gives the value of its start that is one, with
  I/O error 106. }
function _ReadInteger32(F: _PFileRec): Integer;
function _ReadInteger(F: _PFileRec): Int64;
function _ReadUnsigned(F: _PFileRec): UInt64;
function _ReadReal(F: _PFileRec): Double;
procedure _ReadLine(F: _PFileRec);
procedure _ReadRecord(F: _PFileRec; Data: PByte);
procedure _WriteRecord(F: _PFileRec; Data: PByte);
procedure _BlockRead(F: _PFileRec; Data: PByte; Count: Integer; Done: PInteger);
procedure _BlockWrite(F: _PFileRec; Data: PByte; Count: Integer; Done: PInteger);
procedure _Seek(F: _PFileRec; N: Int64);
{ FilePos and FileSize, which the compiler compiles itself (TO-DO-PAS "Native Pascal: FilePos and FileSize of a const File
  Parameter"): in records, -1 and 103 where the file is not open; a text file's records its buffer's size, where Delphi's
  text file keeps its BufSize in a typed file's RecSize, the position the one Windows keeps, after the bytes the buffer
  has written or read (TO-DO-PAS "Native Pascal: FilePos and FileSize of a Text File, as dcc64"). }
function _FilePos(F: _PFileRec): Int64;
function _FileSize(F: _PFileRec): Int64;
{ GetDir, Truncate, SetTextBuf, SeekEof and SeekEoln, which the compiler compiles itself, as dcc64 37.0 does (TO-DO-PAS
  "Native Pascal: System Routines npas Lacks"). _GetDir is the current folder for drive 0, else the one Windows keeps
  current on drive Drive (1 A:, 2 B:...), its root where it keeps none; the compiler gives the drive cut to a Byte and
  stores the folder in a string of any kind. _Truncate ends a typed or an untyped file at its position (103 where it is
  not open, or not for writing). _SetTextBuf makes Buffer's Size bytes a text file's buffer, what the one before held
  dropped, the console's file opened first, and sets no error, as dcc64 37.0's (TO-DO-PAS "Native Pascal: SetTextBuf's
  Buffer Used"). _SeekEof and _SeekEoln are Eof and Eoln after the blanks and the tabs, the line ends too
  for _SeekEof, which they read past; True and 104 for a file not open for input, a closed one's too. }
function _GetDir(Drive: Integer): string;
procedure _Truncate(F: _PFileRec);
procedure _SetTextBuf(F: _PFileRec; Buffer: PByte; Size: Integer);
function _SeekEof(F: _PFileRec): Boolean;
function _SeekEoln(F: _PFileRec): Boolean;
procedure _FWriteChar(F: _PFileRec; C: Char; Width: Integer);
procedure _FWriteString(F: _PFileRec; const S: string; Width: Integer);
procedure _FWriteAnsiChar(F: _PFileRec; const S: string; Width: Integer);
procedure _FWriteBoolean(F: _PFileRec; B: Boolean; Width: Integer);
procedure _FWriteInteger(F: _PFileRec; Value: Int64; Width: Integer);
procedure _FWriteUnsigned(F: _PFileRec; Value: UInt64; Width: Integer);
procedure _FWriteReal(F: _PFileRec; Value: Double; Width, Decimals: Integer);
procedure _FWriteCurrency(F: _PFileRec; Value: Int64; Width, Decimals: Integer);
procedure _FWriteComp(F: _PFileRec; Value: Int64; Width, Decimals: Integer);
procedure _FWriteLine(F: _PFileRec);
procedure _FWriteEnd(F: _PFileRec);
procedure _IOCheck;
{ ParamCount and ParamStr (TO-DO-PAS "Native Pascal: Finalization Sections, ParamStr and Untyped Places"): the command
  line's parameters after the program's name, as Delphi splits them (separated by spaces and control characters, a part
  in double quotes kept whole, the quotes left out); ParamStr(0) the executable's path, and '' for an index outside.
  Ordinary functions, as Delphi's System declares them, which a procedural value takes (TO-DO-PAS "Native Pascal:
  ParamCount Given as a Procedural Value"). }
function ParamCount: Integer;
function ParamStr(Index: Integer): string;

{ Random numbers (TO-DO-PAS "Native Pascal: System's Random"), as dcc64 37.0's programs give them: RandSeed is 0 at the
  start, and each number steps it to RandSeed * 134775813 + 1, wrapped to 32 bits, which DefaultRandom32 does and returns
  as a Cardinal. Random(ARange) is that step's 32 bits times ARange's, both read as unsigned, shifted right by 32 and read
  as an Integer: 0 to ARange - 1 for an ARange above 0, 0 for 0, and for an ARange below 0 as for 2^32 + ARange. An Int64
  given as the range is converted to an Integer, as to any Integer parameter. Random without a range is the step's 32
  bits divided by 2^32: from 0 up to below 1, in steps of 2^-32. DefaultRandomize makes RandSeed the seed's low 32 bits
  xor its high 32 bits. Random and Random(ARange) take their 32 bits from Random32Proc, once each call, and Randomize
  reads the performance counter, then takes Random(MaxInt), and gives RandomizeProc the counter with that number xor'ed
  into its high 32 bits; the two start as DefaultRandom32 and DefaultRandomize, and a program may set its own (TO-DO-PAS
  "Native Pascal: A Procedural Global or Typed Constant Initialized With a Routine"). }
type
  TRandom32Proc = function: UInt32;
  TRandomizeProc = procedure(NewSeed: UInt64);

var
  RandSeed: Integer;

function DefaultRandom32: UInt32;
procedure DefaultRandomize(NewSeed: UInt64);

var
  Random32Proc: TRandom32Proc = DefaultRandom32;
  RandomizeProc: TRandomizeProc = DefaultRandomize;

procedure Randomize;
function Random(const ARange: Integer): Integer; overload;
function Random: Extended; overload;

var
  { What _AbstractError calls first where it is set: SysUtils' initialization sets it to raise EAbstractError, so that a
    unit that does without SysUtils (System.Types) reports an abstract error as the program's units decide (TO-DO-PAS
    "Native Pascal: Winapi.Windows Without System.SysUtils, as dcc64's"). }
  _AbstractErrorProc: procedure;

{ What an abstract method's call does: runtime error 210, as Delphi's without SysUtils (TO-DO-PAS "Native Pascal: Classes"),
  after _AbstractErrorProc where it is set. }
procedure _AbstractError;
{ What an operation's failure does where the program does not use SysUtils (TO-DO-PAS "Native Pascal: Runtime Errors
  Without SysUtils"): Runtime error Code written and the program halted with Code, as Delphi's System does: 200 a
  division by zero, 201 an index out of range, 215 an integer overflow, 216 an access through nil, 219 a failed cast.
  The code is right-aligned in three columns, as dcc64 37.0's programs write it ('Runtime error   0'), an address after
  it ('Runtime error   0 at 00007FF64FF8F25A': TO-DO-PAS "Native Pascal: The Address After a Runtime Error's Code").
  The compiler calls it for RunError too, with SysUtils as well, its code cut to a Byte, 0 without one (TO-DO-PAS
  "Native Pascal: RunError Without an Argument"). }
procedure _RunError(Code: Integer);

{ Error, as dcc64 37.0's (TO-DO-PAS "Native Pascal: System Routines npas Lacks"): the failure of TRuntimeError's kind, of
  its value's low 7 bits. Where the program uses SysUtils, it raises the exception of the kind (_ErrorProc, given the
  bits): EOutOfMemory for reOutOfMemory, EInvalidPointer for reInvalidPtr and so on, EVariantError for the variant
  kinds, and for reNone and the values beyond the kinds the EInOutError of InOutRes, which it clears; else it ends the
  program with the runtime error of the kind (203 reOutOfMemory, 204 reInvalidPtr, 200 reDivByZero...; 0 reNone and
  reExternalException), or of the bits themselves beyond the kinds. }
type
  TRuntimeError = (reNone, reOutOfMemory, reInvalidPtr, reDivByZero, reRangeError, reIntOverflow, reInvalidOp, reZeroDivide,
    reOverflow, reUnderflow, reInvalidCast, reAccessViolation, rePrivInstruction, reControlBreak, reStackOverflow, reVarTypeCast,
    reVarInvalidOp, reVarDispatch, reVarArrayCreate, reVarNotArray, reVarArrayBounds, reAssertionFailed, reExternalException,
    reIntfCastError, reSafeCallError, reMonitorNotLocked, reNoMonitorSupport, rePlatformNotImplemented, reObjectDisposed);

var
  _ErrorProc: procedure(Kind: Integer);

procedure Error(errorCode: TRuntimeError);

{ Arrays' elements of a managed type, as dcc64 37.0's (TO-DO-PAS "Native Pascal: System Routines npas Lacks"): CopyArray
  assigns Count elements from Source to Dest, InitializeArray makes ElemCount of them at P empty (nil) without
  finalizing them, FinalizeArray finalizes Count of them, from the first, for elements of the type whose information
  TypeInfo is: a string's (string, AnsiString, WideString), an interface's, a dynamic array's or a variant's; a
  record's, a managed record's, or a static array's of records or of managed elements, by the layout of its type
  information (TO-DO-PAS "Native Pascal: CopyArray, InitializeArray and FinalizeArray of Records and Static Arrays"):
  each assigned as an assignment assigns it (a managed record's Assign, else field by field, its other fields copied
  too), its counted parts made nil and its managed records' Initialize called (their fields' first), or their Finalize
  called (its own first, then its fields from the last) and its counted parts made nil, its other fields left as they
  are; nothing for a count of 0 or below; reInvalidPtr's error for a type that is not managed (Integer), nor a record
  or a static array of them (array[0..1] of Integer), Error(rePlatformNotImplemented)'s for a record of another
  language's, whose layout Native Pascal's type information has not. MoveChars moves Length characters, Move's of
  Length * SizeOf(Char) bytes. Mark and Release, deprecated in Delphi, are reInvalidPtr's error, as dcc64 37.0's. }
procedure CopyArray(Dest, Source, TypeInfo: Pointer; Count: NativeInt);
procedure InitializeArray(P, TypeInfo: Pointer; ElemCount: NativeUInt);
procedure FinalizeArray(P, TypeInfo: Pointer; Count: NativeUInt);
procedure MoveChars(const Source; var Dest; Length: Integer);
procedure Mark; deprecated;
procedure Release; deprecated;

{ Real48, Turbo Pascal's real of 6 bytes (TO-DO-PAS "Native Pascal: Real48 and raise … at"), as the compiler reads and
  writes it: its exponent in the first byte (biased by 129, 0 for zero), then a 39-bit fraction, its sign in the last
  byte's top bit. A Double becomes one rounded to 39 bits, a half to even, 0 below its range; beyond its range, or an
  infinity or a NaN, SysUtils' EOverflow where the program uses SysUtils (_OverflowErrorProc), else runtime error 205. }
function _Real48ToDouble(const Value: Real48): Double;
function _DoubleToReal48(Value: Double): Real48;

var
  _OverflowErrorProc: procedure;

{ Strings (TO-DO-PAS "Native Pascal: Strings, Arrays and Sets"): a string of Count characters Ch; of an AnsiChar an
  AnsiString, overloads as dcc64 37.0's, other arguments E2250 (TO-DO-PAS "Native Pascal: Pos After E2250 and
  StringOfChar's E2250"). }
function StringOfChar(Ch: Char; Count: Integer): string; overload;
function StringOfChar(Ch: AnsiChar; Count: Integer): AnsiString; overload;

{ The routines the compiler calls for GetMem, FreeMem and ReallocMem (TO-DO-PAS "Native Pascal: The Run-Time Library"): memory of the
  process's heap, nil for 0 bytes or fewer, as Delphi's; ReallocMem's of nil GetMem's, and of 0 bytes FreeMem's; runtime
  error 203 where there is no memory. }
function _GetMem(Size: NativeInt): Pointer;
procedure _FreeMem(P: Pointer);
function _ReallocMem(P: Pointer; Size: NativeInt): Pointer;

{ The routines the compiler calls for Move and FillChar (TO-DO-PAS "Native Pascal: AnsiString, RawByteString and
  ShortString"), with the addresses of their untyped arguments: Count bytes copied from Source to Dest, which may overlap,
  and Count bytes from Dest set to Value. }
procedure _Move(Source, Dest: PByte; Count: NativeInt);
procedure _FillChar(Dest: PByte; Count: NativeInt; Value: Byte);

{ The routines the compiler calls for AtomicIncrement and AtomicDecrement of an 8- and a 16-bit integer (TO-DO-PAS "Native
  Pascal: AtomicCmpExchange of a Type Parameter and of 8- and 16-bit Integers"), with its address: Amount added to it,
  wrapped in its size, by a compare-exchange of its size again until no other thread changed it between; its new value. }
function _AtomicAdd8(Target: PByte; Amount: Int64): Byte;
function _AtomicAdd16(Target: PWord; Amount: Int64): Word;

{ The routines the compiler calls for strings, which a program does not call itself: a character as a string, two strings'
  characters compared in order (below 0, 0 or above 0), Delphi's routines of strings, PChar(S), string(P) and SetString.
  A string is written in place where it is its own, and copied first where it is shared or a literal, as Delphi's
  copy-on-write does (TO-DO-PAS "Platform: A String's Characters Written in Place"). }
function _StrOfChar(C: Char): string;
function _StrCompare(const A, B: string): Integer;
procedure _StrSetChar(var S: string; Index: Integer; C: Char);
procedure _StrSetLength(var S: string; Count: Integer);
function _StrCopy(const S: string; Index, Count: Integer): string;
procedure _StrDelete(var S: string; Index, Count: Integer);
procedure _StrInsert(const Source: string; var S: string; Index: Integer);
function _StrPos(const SubStr, S: string; Offset: Integer): Integer;
function _StrOfPChar(P: PChar): string;
function _StrOfChars(P: PChar; Count: Integer): string;
function _PCharOf(const S: string): PChar;
{ A zero-based array of characters as a string, Delphi's extended syntax (TO-DO-PAS "Native Pascal: Zero-Based Character
  Arrays as Null-Terminated Strings"): its characters up to its first #0, or all Count of them where it has none. }
function _StrOfCharArray(P: PChar; Count: Integer): string;
{ An array of characters compared with a static array of its size, as dcc64 37.0 compares them (TO-DO-PAS "Native Pascal:
  Character Arrays Compared With Pointers and Each Other"): Count characters of the left one's kind, words where Wide,
  else bytes, each pair unsigned, the first that differ deciding; negative, 0 or positive as A is less, equal or more. }
function _CharArrayCompare(A, B: PByte; Count: Integer; Wide: Boolean): Integer;
{ An open array of AnsiChar compared with an open array of Char, as dcc64 37.0 compares them (TO-DO-PAS "Native Pascal:
  What Section 16, Item 6 Still Lists of Open Arrays of Characters, as dcc64", its probes): their first four bytes, each
  pair unsigned, the first that differ deciding, a byte beyond an array's (ACount bytes of A, BCount of B) 0, where
  dcc64 reads on past it; negative, 0 or positive as A is less, equal or more. }
function _OpenCharsCompare(A: PByte; ACount: Integer; B: PByte; BCount: Integer): Integer;

{ Byte strings (TO-DO-PAS "Native Pascal: AnsiString, RawByteString and ShortString"): AnsiString, UTF8String,
  RawByteString and AnsiString(N) are an array of bytes, nil for the empty string: the characters, a #0 after them, and
  the string's code page in the last two bytes, where Delphi keeps it in the string's header. A string is made in its
  type's code page, DefaultSystemCodePage for AnsiString's 0 (CP_ACP), the system's (GetACP) where the program starts,
  which SetMultiByteConversionCodePage changes, as dcc64 37.0's does (TO-DO-PAS "Native Pascal: System Routines npas
  Lacks"), for the strings made after it; a RawByteString ($FFFF) keeps the code page of the string it is given. What
  changes a string makes a new one. StringCodePage is a byte string's code page (the system's for ''), and 1200, UTF-16's,
  of a string ('' too), as dcc64 37.0's (TO-DO-PAS "Native Pascal: StringCodePage of a string"); SetCodePage gives a
  string another, its characters converted to it (Convert) or its bytes kept; UTF8Encode is a string's characters in
  UTF-8, UTF8ToString a string of UTF-8's bytes as characters, whatever its code page. }
type
  _TBytes = array of Byte;

var
  DefaultSystemCodePage: Integer;

{ The code pages dcc64 37.0's System declares (TO-DO-PAS "Native Pascal: A UTF-8 Text File's Characters Beyond the BMP,
  ToJSON's Escapes and System's Code Page Constants, as dcc64"): the system's ANSI code page, UTF-7's and UTF-8's. }
const
  CP_ACP = 0;
  CP_UTF7 = 65000;
  CP_UTF8 = 65001;

procedure SetMultiByteConversionCodePage(CodePage: Integer);
function StringCodePage(const S: RawByteString): Word; overload;
function StringCodePage(const S: string): Word; overload;
procedure SetCodePage(var S: RawByteString; CodePage: Word; Convert: Boolean = True);
{ A string's reference count, as dcc64 37.0's StringRefCount gives it (TO-DO-PAS "Native Pascal: System's
  StringRefCount", its probes): 0 for '', -1 for a constant's, which no count changes, else the number of references that
  hold it; a byte string's alike. }
function StringRefCount(const S: RawByteString): Longint; overload;
function StringRefCount(const S: UnicodeString): Longint; overload;
{ What the compiler gives a place that shares no constant's string (a global, a class's field, a dynamic array's element,
  a pointer's target, a var or an out parameter, Result) where it is given a string read from a place: a copy of a
  constant's string, count -1, as dcc64 37.0's assignment there copies it (TO-DO-PAS "Native Pascal: What Section 16,
  Item 155 Still Lists of String Counts, as dcc64"), any other string as it is. }
function _StrOwnedCopy(const S: string): string;
function _LStrOwnedCopy(const S: _TBytes): _TBytes;
function UTF8Encode(const S: string): RawByteString;
function UTF8ToString(const S: RawByteString): string;

{ The routines the compiler calls for byte strings, which a program does not call itself: a string's code page (Fallback
  for nil); a string made from a string's characters in a code page (WideCharToMultiByte), a string's characters
  (MultiByteToWideChar), a string in another code page, an AnsiChar, Count bytes from P, the bytes from P to a #0;
  PAnsiChar(S); two strings joined, in the first's code page, and compared byte by byte; Delphi's routines of strings. }
function _LStrCodePage(const S: _TBytes; Fallback: Word): Word;
function _LStrFromUStr(const S: string; CodePage: Word): _TBytes;
function _UStrFromLStr(const S: _TBytes): string;
function _LStrConvert(const S: _TBytes; CodePage: Word): _TBytes;
function _LStrOfChar(C: Byte; CodePage: Word): _TBytes;
function _LStrFromChars(P: PByte; Count: Integer; CodePage: Word): _TBytes;
function _LStrFromPChar(P: PByte; CodePage: Word): _TBytes;
{ A zero-based array of AnsiChar as a byte string in a code page: its bytes up to its first #0, or all Count of them. }
function _LStrOfCharArray(P: PByte; Count: Integer; CodePage: Word): _TBytes;
{ A byte string constant's string, which the compiler makes once (TO-DO-PAS "Native Pascal: String Reference Counts Where
  Section 16, Item 155 Lists Them, as dcc64"): made one that no count changes, StringRefCount -1, as dcc64 37.0's. }
procedure _LStrLiteral(const S: _TBytes);
function _LStrPChar(const S: _TBytes): PByte;
function _LStrCat(const A, B: _TBytes): _TBytes;
function _LStrCompare(const A, B: _TBytes): Integer;
procedure _LStrSetChar(var S: _TBytes; Index: Integer; C: Byte);
procedure _LStrSetLength(var S: _TBytes; Count: Integer; CodePage: Word);
function _LStrCopy(const S: _TBytes; Index, Count: Integer): _TBytes;
procedure _LStrDelete(var S: _TBytes; Index, Count: Integer);
procedure _LStrInsert(const Source: _TBytes; var S: _TBytes; Index: Integer);
function _LStrPos(const SubStr, S: _TBytes; Offset: Integer): Integer;

{ The routines the compiler calls for short strings (ShortString, string[N]): each takes the address of the string's
  length byte, its characters after it, in the system's code page; MaxLength is the most characters the string holds,
  and what is longer is cut to it. }
function _UStrFromSStr(P: PByte): string;
function _LStrFromSStr(P: PByte; CodePage: Word): _TBytes;
procedure _SStrFromLStr(P: PByte; MaxLength: Integer; const S: _TBytes);
procedure _SStrFromUStr(P: PByte; MaxLength: Integer; const S: string);
procedure _SStrAssign(P: PByte; MaxLength: Integer; Source: PByte);
procedure _SStrDelete(P: PByte; Index, Count: Integer);
procedure _SStrInsert(const Source: _TBytes; P: PByte; MaxLength, Index: Integer);

{ The routines the compiler calls for sets (TO-DO-PAS "Native Pascal: Strings, Arrays and Sets") of other sizes than 1, 2,
  4 and 8 bytes, which are an integer's bits: each takes the sets' bytes, Delphi's layout, the bit of an element E the bit
  E - Base of the bytes from Base div 8, Base a multiple of 8. _SetOp makes Dest A + B (Op 0), A - B (1) or A * B (2);
  _SetCopy one set's elements as another type's; _SetAddRange the elements Low to High, from the set's base, cut to it. }
procedure _SetOp(Op: Integer; Dest, A, B: PByte; Size: Integer);
function _SetEqual(A, B: PByte; Size: Integer): Boolean;
function _SetSubset(A, B: PByte; Size: Integer): Boolean;
procedure _SetCopy(Dest: PByte; DestBase, DestSize: Integer; Source: PByte; SourceBase, SourceSize: Integer);
procedure _SetAddRange(Dest: PByte; Size, Low, High: Integer);
function _SetRangeBits(Low, High: Integer): UInt64;
procedure _SetInclude(Dest: PByte; Size, Offset: Integer);
procedure _SetExclude(Dest: PByte; Size, Offset: Integer);

{ The routine the compiler calls when the program starts for each type that TypeInfo names: its kind, name, least and
  greatest values, and its names, each followed by #0, where it is an enumeration (Names a literal, which lives as long as
  the program). }
procedure _InitTypeInfo(Info: _PTypeInfo; Kind: TTypeKind; const Name: string; MinValue, MaxValue: Int64; const Names: string);
{ A class's information's class data, after _InitTypeInfo and after its ancestor's (Parent, nil for TObject's): its
  reference, its unit's name, the number of its published properties with its ancestors' (PropCount), and room for
  OwnCount of its own, which _InitPropInfo fills, the Index-th from 0: its name, its type's information, its value's Size
  and Sub, its index specifier and default, its NameIndex, its Getter and Setter (nil where it cannot be read or
  written), and StoredKind 0 where it is stored False, 1 where it is stored, 2 where Stored tells. A set type's
  information's elements' information (_InitSetTypeInfo). }
procedure _InitClassTypeInfo(Info: _PTypeInfo; ClassType: TClass; Parent: _PTypeInfo; const UnitName: string; PropCount, OwnCount: Integer);
procedure _InitPropInfo(Info: _PTypeInfo; Index: Integer; const Name: string; PropType: _PTypeInfo; Size, Sub, PropIndex, Default, NameIndex: Integer;
  Getter, Setter: _TPropAccess; StoredKind: Integer; Stored: _TPropStored);
procedure _InitSetTypeInfo(Info, Element: _PTypeInfo);
{ A record's, a static array's or a managed record's information's layout (TO-DO-PAS "Native Pascal: CopyArray,
  InitializeArray and FinalizeArray of Records and Static Arrays"): its values' Size, and where they hold a counted part
  or a managed record, the functions that copy, begin and end one (_InitManagedLayout). }
procedure _InitLayoutTypeInfo(Info: _PTypeInfo; Size: Integer);
procedure _InitManagedLayout(Info: _PTypeInfo; Copy: _TLayoutCopy; Initialize, Finalize: _TLayoutPlace);
{ A class's information's room for Count published methods of its own, which _InitMethodInfo fills, the Index-th from 0:
  its name and its code (TO-DO-PAS "Native Pascal: Method Pointers as TMethod and Published Methods by Name"). }
procedure _InitClassMethods(Info: _PTypeInfo; Count: Integer);
procedure _InitMethodInfo(Info: _PTypeInfo; Index: Integer; const Name: string; Code: Pointer);
{ The routines whose addresses a method pointer made of a TMethod calls through a function of its own (TO-DO-PAS "Native
  Pascal: A TMethod's Code Given a Routine's Address Through a Pointer"): _InitMethodCode records, in $init, a routine's
  address Code with MethodCode, the function that takes its parameters as a method pointer passes them and calls the
  routine, an exception that leaves it going to the caller, where the address's handler ends the program. _MethodCode is what a method pointer
  made of a TMethod of the code Code calls, MethodCode for a routine's address recorded, Code itself for any other;
  _RoutineCode the reverse, the code of a TMethod made of a method pointer, the routine's address again. }
procedure _InitMethodCode(Code, MethodCode: Pointer);
function _MethodCode(Code: Pointer): Pointer;
function _RoutineCode(Code: Pointer): Pointer;
{ The code a plain procedural value holds, as a Pointer, Delphi's address of its routine (TO-DO-PAS "Native Pascal: A
  Procedural Variable's Address Against a Pointer"): _InitDelegateCode records, in $init, a routine's address Code with
  DelegateCode, the code of a delegate made of the routine; _ProceduralCode is, of a delegate's code and target, the
  routine's address recorded for the code, else the target where there is one (a delegate of native code holds the
  address it calls there), else the code; nil for nil. _RoutineDelegateCode is the reverse, of a routine's address
  recorded, the code of a delegate made of the routine (the first recorded), which a delegate of no target calls; nil
  for any other address, so that a code field's routine is called as a delegate is, an exception that leaves it going to
  the caller (TO-DO-PAS "Native Pascal: Procedural Variables Beside Code Pointers"). }
procedure _InitDelegateCode(Code, DelegateCode: Pointer);
function _ProceduralCode(Code, Target: Pointer): Pointer;
function _RoutineDelegateCode(Code: Pointer): Pointer;
{ A class's information's room for Count published fields of its own, which _InitFieldInfo fills, the Index-th from 0:
  its name, its class and the function that gives its address in an object, which
  TObject.FieldAddress calls (TO-DO-PAS "Native Pascal: TObject.FieldAddress and the Classes of Published Fields").
  _FieldClassOf is the class named ClassName (whatever its letters' case) of one of AClass's own published fields, nil
  where none has it: System.Classes' TReader looks for a component's class among its root's fields' classes, as
  Delphi's does in its field class table. }
procedure _InitClassFields(Info: _PTypeInfo; Count: Integer);
procedure _InitFieldInfo(Info: _PTypeInfo; Index: Integer; const Name: string; FieldClass: TClass; Access: _TPropAccess);
function _FieldClassOf(AClass: TClass; const ClassName: string): TClass;
{ A class's information's room for Count runs of the Variants and OleVariants its own fields hold, in records and static
  arrays too, which _InitVariantRun fills, the Index-th from 0: Count of them from Offset in an object, Stride bytes
  apart; TObject.CleanupInstance makes them Unassigned after it ends them, as dcc64 37.0's empties them (TO-DO-PAS "Native
  Pascal: A Variant Field Read After CleanupInstance, as dcc64?"). }
procedure _InitClassVariants(Info: _PTypeInfo; Count: Integer);
procedure _InitVariantRun(Info: _PTypeInfo; Index: Integer; Offset: NativeInt; Count, Stride: Integer);

{ The routines the compiler calls when the program starts where the program uses System.Rtti, for each type it describes
  (_RttiType, which links it in _RttiTypes) and each of its members (_RttiParameter adding to the method added last),
  and _RttiTypes, the first of the types linked. }
var
  _RttiTypes: _PTypeInfo;

procedure _RttiType(Info: _PTypeInfo; Rtti: _PRtti; const QualifiedName: string; Size, Flags, Sub, Count: Integer; Copy: _TRttiCopy;
  Clear: _TRttiClear; Parent, Element: _PTypeInfo; ClassRef: TClass; Attributes: _TRttiAttributes);
procedure _RttiGuid(Rtti: _PRtti; const Guid: TGUID);
procedure _RttiArray(Rtti: _PRtti; ArrayLength: _TRttiArrayLength; ArrayElement: _TRttiArrayElement);
procedure _RttiField(Rtti: _PRtti; const Name: string; TypeInfo: _PTypeInfo; Visibility: Byte; Offset: Integer; Address: _TRttiAddress;
  Attributes: _TRttiAttributes);
procedure _RttiProperty(Rtti: _PRtti; const Name: string; TypeInfo: _PTypeInfo; Visibility: Byte; Getter, Setter: _TRttiAccess;
  Attributes: _TRttiAttributes);
procedure _RttiMethod(Rtti: _PRtti; const Name: string; Kind, Visibility, Flags: Byte; ReturnType: _PTypeInfo; Invoke: _TRttiInvoke;
  Attributes: _TRttiAttributes);
procedure _RttiParameter(Rtti: _PRtti; const Name: string; TypeInfo: _PTypeInfo; Flags: Byte);
{ Whether a type is described already: the compiler describes it where it is not, since a unit's .nlib and the program
  built against it may each describe it (TO-DO-PAS "Native Pascal: The Run-Time Library as .nlib Files"). }
function _RttiDescribed(Info: _PTypeInfo): Boolean;

{ Threads (TO-DO-PAS "Native Pascal: Threads"), as Delphi's on Windows. BeginThread starts a system thread that calls
  ThreadFunc with Parameter, its exit code ThreadFunc's result, and sets IsMultiThread; an exception that leaves ThreadFunc
  ends the program as one the main block does not handle ends it. EndThread ends the calling thread with an exit code.
  MainThreadID is the thread the program started on. A thread's Write statements, its exceptions' state and its
  IOResult are its own (the thread variables above). }
type
  TThreadID = Cardinal;
  TThreadFunc = function(Parameter: Pointer): Integer;

var
  IsMultiThread: Boolean;
  MainThreadID: TThreadID;

function BeginThread(SecurityAttributes: Pointer; StackSize: LongWord; ThreadFunc: TThreadFunc; Parameter: Pointer;
  CreationFlags: LongWord; var ThreadId: TThreadID): THandle;
procedure EndThread(ExitCode: Integer);

{ Monitors (TO-DO-PAS "Native Pascal: Threads"), as Delphi's TMonitor: an object's lock, which one thread at a time holds,
  recursively (Enter, TryEnter, Exit, each Enter let go by an Exit), and on which a thread that holds it waits (Wait,
  which lets it go until a Pulse or a PulseAll, or until Timeout milliseconds pass, then holds it again as it did; False
  where the time passed). Delphi keeps an object's monitor in the object; Native Pascal keeps it in a table by the
  object's address while threads hold, take or wait on it. Exit, Wait, Pulse and PulseAll of a monitor the thread does
  not hold raise SysUtils' EMonitorLockException where the program uses SysUtils (_MonitorErrorProc), else end the
  program with runtime error 217. INFINITE is a wait's time without end. }
const
  INFINITE = Cardinal($FFFFFFFF);

type
  TMonitor = record
  public
    class procedure Enter(const AObject: TObject); overload; static;
    class function Enter(const AObject: TObject; Timeout: Cardinal): Boolean; overload; static;
    class procedure Exit(const AObject: TObject); static;
    class function TryEnter(const AObject: TObject): Boolean; static;
    class function Wait(const AObject: TObject; Timeout: Cardinal): Boolean; static;
    class procedure Pulse(const AObject: TObject); static;
    class procedure PulseAll(const AObject: TObject); static;
  end;

var
  _MonitorErrorProc: procedure;

function MonitorEnter(const AObject: TObject; Timeout: Cardinal = INFINITE): Boolean;
function MonitorTryEnter(const AObject: TObject): Boolean;
procedure MonitorExit(const AObject: TObject);
function MonitorWait(const AObject: TObject; Timeout: Cardinal): Boolean;
procedure MonitorPulse(const AObject: TObject);
procedure MonitorPulseAll(const AObject: TObject);

{ What Delphi's System tells a program of its module and its start (TO-DO-PAS "Native Pascal: System's and System.Types'
  Declarations for Delphi's Windows Units"), which System's initialization sets: MainInstance the executable's module
  handle (GetModuleHandle(nil)), CmdShow how the program was asked to show its first window (its STARTUPINFO's
  wShowWindow, SW_SHOWDEFAULT where it gives none), IsConsole whether the image is a console program (the subsystem its
  header names), LibModuleList the program's modules, the image's own alone (Delphi's packages are not Native Pascal's),
  which EnumModules walks, each module's handle given to Func until it returns False; a module's resources are its own
  (FindResourceHInstance). InitProc is a procedure a unit installs for Application.Initialize to call, nil until one does. }
type
  PLibModule = ^TLibModule;
  TLibModule = record
    Next: PLibModule;
    Instance: HINST;
    CodeInstance: HINST;
    DataInstance: HINST;
    ResInstance: HINST;
    TypeInfo: Pointer;
    Reserved: NativeInt;
  end;
  TEnumModuleFunc = function(HInstance: NativeInt; Data: Pointer): Boolean;

var
  InitProc: Pointer;
  MainInstance: HINST;
  CmdShow: Integer;
  IsConsole: Boolean;
  LibModuleList: PLibModule;

procedure EnumModules(Func: TEnumModuleFunc; Data: Pointer);
function FindResourceHInstance(Instance: HINST): HINST;

{ Resource strings, as Delphi's: a TResStringRec names a string of a module's string table by its identifier, which
  LoadResString loads ('' for nil). Native Pascal's own resource strings are not in a string table: their Module is nil
  and their Identifier the address of their characters, followed by a #0. }
type
  PResStringRec = ^TResStringRec;
  TResStringRec = packed record
    Module: ^HMODULE;
    Identifier: NativeUInt;
  end;

function LoadResString(ResStringRec: PResStringRec): string;

{ Memory, as Delphi's: AllocMem's Size bytes, zeroed; GetMemory, FreeMemory and ReallocMemory are GetMem's, FreeMem's and
  ReallocMem's as functions, FreeMemory's result 0. }
function AllocMem(Size: NativeInt): Pointer;
function GetMemory(Size: NativeInt): Pointer; cdecl;
function FreeMemory(P: Pointer): Integer; cdecl;
function ReallocMemory(P: Pointer; Size: NativeInt): Pointer; cdecl;

{ Characters and the bytes of a code page, as Delphi's, through Windows' MultiByteToWideChar and WideCharToMultiByte: a
  string's characters from a code page's bytes, and the bytes of its characters; each the count it made, or the count
  it would make where the destination's count is 0. UTF8EncodeToShortString is a string's UTF-8 bytes as a short string,
  of 255 bytes cut before the first character whose bytes do not fit in 254, of more empty, as dcc64 37.0's program
  gives them; UTF8ToWideString a string of UTF-8 bytes as a WideString. }
function UnicodeFromLocaleChars(CodePage, Flags: Cardinal; LocaleStr: PAnsiChar; LocaleStrLen: Integer; UnicodeStr: PWideChar;
  UnicodeStrLen: Integer): Integer;
function LocaleCharsFromUnicode(CodePage, Flags: Cardinal; UnicodeStr: PWideChar; UnicodeStrLen: Integer; LocaleStr: PAnsiChar;
  LocaleStrLen: Integer; DefaultChar: PAnsiChar; UsedDefaultChar: PLongBool): Integer;
function UTF8EncodeToShortString(const S: string): ShortString; overload;
{ Of a byte string's characters (an AnsiString's, an AnsiChar's), an overload as dcc64 37.0's, which takes them without a
  W1057 (TO-DO-PAS "Native Pascal: Pos After E2250 and StringOfChar's E2250", its probes). }
function UTF8EncodeToShortString(const S: RawByteString): ShortString; overload;
function UTF8ToWideString(const S: RawByteString): WideString;
{ UTF8ToWideString's, deprecated as dcc64 37.0 declares it (TO-DO-PAS "Native Pascal: Bytes That Are Not UTF-8 Decoded as
  UTF-8, as dcc64"): bytes that are not UTF-8 give U+FFFD, as UTF8ToString's do. }
function UTF8Decode(const S: RawByteString): WideString; deprecated 'Use UTF8ToWideString or UTF8ToString';

{ A text's line breaks, as Delphi's: LF, or CR and LF, the default on Windows. }
type
  TTextLineBreakStyle = (tlbsLF, tlbsCRLF);

var
  DefaultTextLineBreakStyle: TTextLineBreakStyle = {$IFDEF POSIX}tlbsLF{$ELSE}tlbsCRLF{$ENDIF};

{ A text file's line breaks, as dcc64 37.0's (TO-DO-PAS "Native Pascal: System Routines npas Lacks"): AssignFile gives a
  file DefaultTextLineBreakStyle's, and SetLineBreakStyle another, to an assigned file that is closed (tfCRLF in its
  Flags or not); for any other, I/O error 107, nothing changed, which the compiler does not check after it. }
procedure SetLineBreakStyle(var T: Text; Style: TTextLineBreakStyle);

implementation

{$IFDEF POSIX}
type
  _TPosixTimeSpec = record
    Sec: Int64;
    NSec: Int64;
  end;
  _PPosixTimeSpec = ^_TPosixTimeSpec;

{$IFDEF LINUX}
  { Linux struct stat (144B x86_64 / 128B aarch64): st_size is at offset 48 on both architectures. }
  _TDarwinStat = record
    Head: array[0..5] of Int64;
    Size: Int64;
    Tail: array[0..10] of Int64;
  end;
  _PDarwinStat = ^_TDarwinStat;

function _posix_error: PInteger; cdecl; external 'libc.so.6' name '__errno_location';
{$ELSE}
  _TDarwinStat = record
    Dev: Integer;
    Mode: Word;
    NLink: Word;
    Ino: UInt64;
    Uid: Cardinal;
    Gid: Cardinal;
    RDev: Integer;
    Pad0: Integer;
    ATimeSec, ATimeNSec: Int64;
    MTimeSec, MTimeNSec: Int64;
    CTimeSec, CTimeNSec: Int64;
    BirthSec, BirthNSec: Int64;
    Size: Int64;
    Blocks: Int64;
    BlkSize: Integer;
    Flags: Cardinal;
    Gen: Cardinal;
    LSpare: Integer;
    QSpare0, QSpare1: Int64;
  end;
  _PDarwinStat = ^_TDarwinStat;

function _posix_error: PInteger; cdecl; external 'libSystem' name '__error';
{$ENDIF}
function _posix_backtrace(Buf: PPointer; Size: Integer): Integer; cdecl; external 'libSystem' name 'backtrace';
function _posix_malloc(Size: NativeUInt): Pointer; cdecl; external 'libSystem' name 'malloc';
function _posix_realloc(Ptr: Pointer; Size: NativeUInt): Pointer; cdecl; external 'libSystem' name 'realloc';
procedure _posix_free(Ptr: Pointer); cdecl; external 'libSystem' name 'free';
procedure _posix_exit(Code: Integer); cdecl; external 'libSystem' name '_exit';
function _posix_write(Fd: Integer; Buf: Pointer; Count: NativeUInt): NativeInt; cdecl; external 'libSystem' name 'write';
function _posix_read(Fd: Integer; Buf: Pointer; Count: NativeUInt): NativeInt; cdecl; external 'libSystem' name 'read';
function _posix_open(Path: PByte; Flags: Integer; Mode: Cardinal): Integer; cdecl; external 'libSystem' name 'open';
function _posix_close(Fd: Integer): Integer; cdecl; external 'libSystem' name 'close';
function _posix_lseek(Fd: Integer; Offset: Int64; Whence: Integer): Int64; cdecl; external 'libSystem' name 'lseek';
{$IFDEF MACOS}
{$IFDEF CPUX64}
function _posix_fstat(Fd: Integer; Buf: _PDarwinStat): Integer; cdecl; external 'libSystem' name 'fstat$INODE64';
{$ELSE}
function _posix_fstat(Fd: Integer; Buf: _PDarwinStat): Integer; cdecl; external 'libSystem' name 'fstat';
{$ENDIF}
{$ELSE}
function _posix_fstat(Fd: Integer; Buf: _PDarwinStat): Integer; cdecl; external 'libc.so.6' name 'fstat';
{$ENDIF}
function _posix_ftruncate(Fd: Integer; Len: Int64): Integer; cdecl; external 'libSystem' name 'ftruncate';
function _posix_unlink(Path: PByte): Integer; cdecl; external 'libSystem' name 'unlink';
function _posix_rename(OldPath, NewPath: PByte): Integer; cdecl; external 'libSystem' name 'rename';
function _posix_mkdir(Path: PByte; Mode: Cardinal): Integer; cdecl; external 'libSystem' name 'mkdir';
function _posix_rmdir(Path: PByte): Integer; cdecl; external 'libSystem' name 'rmdir';
function _posix_chdir(Path: PByte): Integer; cdecl; external 'libSystem' name 'chdir';
function _posix_getcwd(Buf: PByte; Size: NativeUInt): PByte; cdecl; external 'libSystem' name 'getcwd';
function _posix_realpath(Path, Resolved: PByte): PByte; cdecl; external 'libSystem' name 'realpath';
function _posix_isatty(Fd: Integer): Integer; cdecl; external 'libSystem' name 'isatty';
function _posix_sched_yield: Integer; cdecl; external 'libSystem' name 'sched_yield';
{$IFDEF LINUX}
function _posix_gettid: Integer; cdecl; external 'libc.so.6' name 'gettid';
function _posix_readlink(Path, Buf: PByte; BufSize: NativeUInt): NativeInt; cdecl; external 'libc.so.6' name 'readlink';
procedure _posix_unfair_lock(Lock: PInteger);
begin
  while AtomicCmpExchange(Lock^, 1, 0) <> 0 do
    _posix_sched_yield;
end;

procedure _posix_unfair_unlock(Lock: PInteger);
begin
  AtomicExchange(Lock^, 0);
end;
{$ELSE}
function _posix_pthread_threadid_np(Thread: NativeUInt; Tid: PUInt64): Integer; cdecl; external 'libSystem' name 'pthread_threadid_np';
procedure _posix_unfair_lock(Lock: PInteger); cdecl; external 'libSystem' name 'os_unfair_lock_lock';
procedure _posix_unfair_unlock(Lock: PInteger); cdecl; external 'libSystem' name 'os_unfair_lock_unlock';
function _posix_NSGetArgc: PInteger; cdecl; external 'libSystem' name '_NSGetArgc';
function _posix_NSGetArgv: PPointer; cdecl; external 'libSystem' name '_NSGetArgv';
function _posix_NSGetExecutablePath(Buf: PByte; Size: PCardinal): Integer; cdecl; external 'libSystem' name '_NSGetExecutablePath';
{$ENDIF}
function _posix_clock_gettime(ClockId: Integer; Ts: _PPosixTimeSpec): Integer; cdecl; external 'libSystem' name 'clock_gettime';
function _posix_nanosleep(Req, Rem: _PPosixTimeSpec): Integer; cdecl; external 'libSystem' name 'nanosleep';
function _posix_pthread_create(Thread: PNativeUInt; Attr, Start, Arg: Pointer): Integer; cdecl; external 'libSystem' name 'pthread_create';

function GetLastError: Integer;
begin
  Result := _posix_error^;
end;

function RtlCaptureStackBackTrace(FramesToSkip, FramesToCapture: Cardinal; BackTrace: PPointer; BackTraceHash: PCardinal): Word;
var
  All: array[0..63] of Pointer;
  Total, Count, I: Integer;
begin
  if BackTraceHash <> nil then
    BackTraceHash^ := 0;
  Total := _posix_backtrace(@All[0], 64);
  if (Total <= 0) or (Integer(FramesToSkip) >= Total) then
    Exit(0);
  Count := Total - Integer(FramesToSkip);
  if Count > Integer(FramesToCapture) then
    Count := Integer(FramesToCapture);
  for I := 0 to Count - 1 do
    PPointer(NativeUInt(BackTrace) + NativeUInt(I) * SizeOf(Pointer))^ := All[Integer(FramesToSkip) + I];
  Result := Word(Count);
end;
{$ELSE}
function RtlCaptureStackBackTrace(FramesToSkip, FramesToCapture: Cardinal; BackTrace: PPointer; BackTraceHash: PCardinal): Word;
  stdcall; external 'kernel32.dll' name 'RtlCaptureStackBackTrace';
{$ENDIF}

{ A runtime error's line, as dcc64 37.0's programs write it (TO-DO-PAS "Native Pascal: The Address After a Runtime
  Error's Code"): 'Runtime error ', Code right-aligned in three columns, ' at ' and an address of Native Pascal's own code
  in 16 upper-case hexadecimal digits, where the routine that calls this one was called from (0 where Windows finds no
  frame), and the line's end; then Output and ErrOutput written out, before the program is finalized, as dcc64 37.0's
  programs write the line after what Output holds and before what a finalization section writes. }
procedure FlushStandard; forward;

procedure WriteRuntimeError(Code: Integer);
var
  Frame: Pointer;
  Address: UInt64;
  I, Digit: Integer;
begin
  Frame := nil;
  if RtlCaptureStackBackTrace(2, 1, @Frame, nil) <> 1 then
    Frame := nil;
  Address := NativeUInt(Frame);
  _WriteString('Runtime error ', -1);
  _WriteInteger(Code, 3);
  _WriteString(' at ', -1);
  for I := 15 downto 0 do
  begin
    Digit := (Address shr (I * 4)) and 15;
    if Digit < 10 then
      _WriteChar(Char(Ord('0') + Digit), -1)
    else
      _WriteChar(Char(Ord('A') + Digit - 10), -1);
  end;
  _WriteLine;
  _WriteFlush;
  FlushStandard;
end;

{ TObject. An object's class reference, a class reference's name, ancestor, type information and instance size, and an
  object's identity's hash are HNIR's operations (TO-DO-PAS "Native Pascal: Classes"): a class reference is the class's
  descriptor, which every class of every language's code has, Delphi's ClassName its name, npas's InstanceSize its size
  (Documents/architecture/object-model-v1-draft.md, sections 4.1, 4.2 and 6). }

function _ClassOf(Obj: TObject): TClass; external '$hnir' name 'class-of';
function _ClassNameOf(C: TClass): string; external '$hnir' name 'class-name';
function _ClassParentOf(C: TClass): TClass; external '$hnir' name 'class-parent';
function _ClassInfoOf(C: TClass): Pointer; external '$hnir' name 'class-info';
function _InstanceSizeOf(C: TClass): Integer; external '$hnir' name 'instance-size';
function _IdentityHash(Obj: TObject): Integer; external '$hnir' name 'identity-hash';
{ The message method of Instance's class or its nearest ancestor that has one for Id called with what Message points to;
  False where none has (TO-DO-PAS "Native Pascal: Message Methods and TObject.Dispatch"): HNIR's operation over the classes'
  message tables. }
function _DispatchMessage(Instance: TObject; Id: Integer; Message: Pointer): Boolean; external '$hnir' name 'dispatch-message';

constructor TObject.Create;
begin
end;

{ TObject's allocation (the object model draft's section 6.5): an object of C's class begun by its allocator, in memory the
  allocator takes from the process heap, as GetMem's, or in the class's InstanceSize bytes at Instance, no constructor and
  none of TObject's root methods run (HNIR's BeginInstance); an object's fields ended, its memory kept (EndInstance); and an
  object ended and its memory given back by the platform's own free, which runs none of TObject's root methods (HNIR's Free
  with InstanceOnly). TObject's NewInstance and FreeInstance are its root methods for them (TO-DO-PAS "Native Pascal: A
  Constructor Calling Its Class's NewInstance, as Delphi"): the platform makes the object of a constructor called on a
  class through the class's NewInstance, and Free, a destructor called on an object and a constructor that raises free it
  through FreeInstance. }
function _NewInstanceOf(C: TClass): TObject; external '$hnir' name 'new-instance';
function _InitInstanceOf(C: TClass; Instance: Pointer): TObject; external '$hnir' name 'init-instance';
procedure _CleanupInstanceOf(Obj: TObject); external '$hnir' name 'cleanup-instance';
procedure _FreeInstanceOf(Obj: TObject); external '$hnir' name 'free-instance';

class function TObject.NewInstance: TObject;
begin
  Result := _NewInstanceOf(Self);
end;

class function TObject.InitInstance(Instance: Pointer): TObject;
begin
  Result := _InitInstanceOf(Self, Instance);
end;

{ An object's Variants and OleVariants made Unassigned after its fields are ended, its class's and its ancestors' fields',
  in their records and static arrays too (_InitClassVariants), their other bytes kept, as dcc64 37.0's CleanupInstance
  leaves them (TO-DO-PAS "Native Pascal: A Variant Field Read After CleanupInstance, as dcc64?"). }
procedure _EmptyVariantFields(Obj: TObject);
var
  C: TClass;
  Info: _PTypeInfo;
  Run: _PVariantRun;
  I, J: Integer;
begin
  C := Obj.ClassType;
  repeat
    Info := _ClassInfoOf(C);
    if Info <> nil then
    begin
      Run := Info^.TypeData.OwnVariantRuns;
      for I := 1 to Info^.TypeData.OwnVariantRunCount do
      begin
        for J := 0 to Run^.Count - 1 do
          PVarData(NativeInt(Pointer(Obj)) + Run^.Offset + NativeInt(J) * Run^.Stride)^.VType := varEmpty;
        Inc(Run);
      end;
    end;
    C := C.ClassParent;
  until C = nil;
end;

{ The [Weak] references to the object set to nil first, as dcc64 37.0's CleanupInstance sets them (TO-DO-PAS "Native
  Pascal: A Constructor Calling Its Class's NewInstance, as Delphi", its probes), so that an override of FreeInstance that
  gives the memory back its own way leaves none; its Variants Unassigned after its fields are ended (_EmptyVariantFields). }
procedure TObject.CleanupInstance;
begin
  _WeakClear(Self);
  _CleanupInstanceOf(Self);
  _EmptyVariantFields(Self);
end;

procedure TObject.FreeInstance;
begin
  _WeakClear(Self);
  _FreeInstanceOf(Self);
end;

destructor TObject.Destroy;
begin
end;

procedure TObject.Free;
begin
  if Self <> nil then
    Destroy;
end;

function TObject.ClassType: TClass;
begin
  Result := _ClassOf(Self);
end;

class function TObject.ClassName: string;
begin
  Result := _ClassNameOf(Self);
end;

class function TObject.ClassNameIs(const Name: string): Boolean;
var
  Own: string;
  I: Integer;
begin
  Own := ClassName;
  if Length(Own) <> Length(Name) then
    Exit(False);
  for I := 1 to Length(Own) do
    if UpCase(Own[I]) <> UpCase(Name[I]) then
      Exit(False);
  Result := True;
end;

{ The class's descriptor's base, as the platform lays it out (TO-DO-PAS "Native Pascal: TObject.ClassParent as the
  Platform Lays TObject Out"): for TObject nil in a Pascal program alone, as Delphi's, and System.Object's class in a
  program that joins C#, whose join makes System.Object TObject's base; that class has no type information
  (ClassInfo nil) and nil as its own parent, so the loops over ClassParent (InheritsFrom, MethodAddress, MethodName,
  FieldAddress) pass it on their way to nil. }
class function TObject.ClassParent: TClass;
begin
  Result := _ClassParentOf(Self);
end;

class function TObject.InstanceSize: Integer;
begin
  Result := _InstanceSizeOf(Self);
end;

{ Whether two names are one, whatever their letters' case. }
function _SameMethodName(const Own: ShortString; const Name: string): Boolean;
var
  I: Integer;
begin
  if Length(Own) <> Length(Name) then
    Exit(False);
  for I := 1 to Length(Name) do
    if UpCase(Char(Own[I])) <> UpCase(Name[I]) then
      Exit(False);
  Result := True;
end;

{ MethodAddress, MethodName and FieldAddress walk the class and its ancestors by ClassParent, each one's own published
  methods and fields in its type information, a class without type information (another language's) skipped, so that a
  C# class's Pascal ancestors' are found. }
class function TObject.MethodAddress(const Name: string): Pointer;
var
  C: TClass;
  Info: _PTypeInfo;
  Entry: _PMethodEntry;
  I: Integer;
begin
  C := Self;
  repeat
    Info := _ClassInfoOf(C);
    if Info <> nil then
    begin
      Entry := Info^.TypeData.OwnMethods;
      for I := 1 to Info^.TypeData.OwnMethodCount do
      begin
        if _SameMethodName(Entry^.Name, Name) then
          Exit(Entry^.Code);
        Inc(Entry);
      end;
    end;
    C := C.ClassParent;
  until C = nil;
  Result := nil;
end;

class function TObject.MethodName(Address: Pointer): string;
var
  C: TClass;
  Info: _PTypeInfo;
  Entry: _PMethodEntry;
  I: Integer;
begin
  Result := '';
  if Address = nil then
    Exit;
  C := Self;
  repeat
    Info := _ClassInfoOf(C);
    if Info <> nil then
    begin
      Entry := Info^.TypeData.OwnMethods;
      for I := 1 to Info^.TypeData.OwnMethodCount do
      begin
        if Entry^.Code = Address then
          Exit(string(Entry^.Name));
        Inc(Entry);
      end;
    end;
    C := C.ClassParent;
  until C = nil;
end;

function TObject.FieldAddress(const Name: string): Pointer;
var
  C: TClass;
  Info: _PTypeInfo;
  Entry: _PFieldEntry;
  I: Integer;
begin
  Result := nil;
  C := ClassType;
  repeat
    Info := _ClassInfoOf(C);
    if Info <> nil then
    begin
      Entry := Info^.TypeData.OwnFields;
      for I := 1 to Info^.TypeData.OwnFieldCount do
      begin
        if _SameMethodName(Entry^.Name, Name) then
        begin
          Entry^.Access(Self, @Result);
          Exit;
        end;
        Inc(Entry);
      end;
    end;
    C := C.ClassParent;
  until C = nil;
end;

class operator TGUID.Equal(const Left, Right: TGUID): Boolean;
var
  I: Integer;
begin
  Result := (Left.D1 = Right.D1) and (Left.D2 = Right.D2) and (Left.D3 = Right.D3);
  if not Result then
    Exit;
  for I := 0 to 7 do
    if Left.D4[I] <> Right.D4[I] then
      Exit(False);
end;

class operator TGUID.NotEqual(const Left, Right: TGUID): Boolean;
begin
  Result := not (Left = Right);
end;

class operator TMethod.Equal(const Left, Right: TMethod): Boolean;
begin
  Result := (Left.Data = Right.Data) and (Left.Code = Right.Code);
end;

class operator TMethod.NotEqual(const Left, Right: TMethod): Boolean;
begin
  Result := not ((Left.Data = Right.Data) and (Left.Code = Right.Code));
end;

class operator TMethod.GreaterThan(const Left, Right: TMethod): Boolean;
begin
  if Left.Data <> Right.Data then
    Result := NativeUInt(Left.Data) > NativeUInt(Right.Data)
  else
    Result := NativeUInt(Left.Code) > NativeUInt(Right.Code);
end;

class operator TMethod.GreaterThanOrEqual(const Left, Right: TMethod): Boolean;
begin
  Result := not (Right > Left);
end;

class operator TMethod.LessThan(const Left, Right: TMethod): Boolean;
begin
  Result := Right > Left;
end;

class operator TMethod.LessThanOrEqual(const Left, Right: TMethod): Boolean;
begin
  Result := not (Left > Right);
end;

class function TObject.ClassInfo: Pointer;
begin
  Result := _ClassInfoOf(Self);
end;

{ '' for a class without type information (another language's). }
class function TObject.UnitName: string;
var
  Info: _PTypeInfo;
begin
  Info := _ClassInfoOf(Self);
  if Info = nil then
    Result := ''
  else
    Result := string(Info^.TypeData.UnitName);
end;

class function TObject.QualifiedClassName: string;
begin
  Result := UnitName;
  if Result = '' then
    Result := ClassName
  else
    Result := Result + '.' + ClassName;
end;

{ The class itself, then its ancestors, compared with AClass: a nil class is AClass nil, and of any other its parent is
  read, which raises EAccessViolation (runtime error 216 without SysUtils), as dcc64 37.0's does (TO-DO-PAS "Native
  Pascal: A Nil Class's InheritsFrom"). }
class function TObject.InheritsFrom(AClass: TClass): Boolean;
var
  C: TClass;
begin
  C := Self;
  repeat
    if C = AClass then
      Exit(True);
    C := C.ClassParent;
  until C = nil;
  Result := False;
end;

function TObject.Equals(Obj: TObject): Boolean;
begin
  Result := Obj = Self;
end;

function TObject.GetHashCode: Integer;
begin
  Result := _IdentityHash(Self);
end;

function TObject.ToString: string;
begin
  Result := ClassName;
end;

function TObject.SafeCallException(ExceptObject: TObject; ExceptAddr: Pointer): HRESULT;
begin
  Result := E_UNEXPECTED;
end;

procedure TObject.AfterConstruction;
begin
end;

procedure TObject.BeforeDestruction;
begin
end;

function TObject.GetInterface(const IID: TGUID; out Obj): Boolean;
begin
  Result := _GetInterface(Self, IID, @Obj);
end;

procedure TObject.Dispatch(var Message);
var
  Id: Word;
begin
  Id := PWord(@Message)^;
  if (Id = 0) or (Id >= $C000) or not _DispatchMessage(Self, Id, @Message) then DefaultHandler(Message);
end;

procedure TObject.DefaultHandler(var Message);
begin
end;

procedure _ObjectDispatch(Instance: TObject; var Message);
var
  Id: Word;
begin
  Id := PWord(@Message)^;
  if (Id <> 0) and (Id < $C000) then
    _DispatchMessage(Instance, Id, @Message);
end;

{ TInterfacedObject (TO-DO-PAS "Native Pascal: Interfaces") }

function TInterfacedObject.QueryInterface(const IID: TGUID; out Obj): HRESULT;
begin
  if GetInterface(IID, Obj) then
    Result := S_OK
  else
    Result := E_NOINTERFACE;
end;

{ RefCount: the count without its top bit, as dcc64 37.0 gives it (TO-DO-PAS "Native Pascal: A TInterfacedObject's
  RefCount Below Zero, as dcc64", its probes), so that a count below 0 reads as a large one, -1 as 2147483647. }
function TInterfacedObject.GetRefCount: Integer;
begin
  Result := FRefCount and $7FFFFFFF;
end;

{ The count changes atomically, so that threads may share an interface (TO-DO-PAS "Native Pascal: Threads"). }
function TInterfacedObject._AddRef: Integer;
begin
  Result := AtomicIncrement(FRefCount);
end;

function TInterfacedObject._Release: Integer;
begin
  Result := AtomicDecrement(FRefCount);
  if Result = 0 then
    Destroy;
end;

{ An object freed while interfaces still refer to it, or whose AfterConstruction raised before it took its 1 away:
  reInvalidPtr's error, EInvalidPointer where the program uses SysUtils, else runtime error 204, as dcc64 37.0's (TO-DO-PAS
  "Native Pascal: A Failed Constructor's Object Destroyed Without BeforeDestruction, as dcc64", its probes). }
procedure TInterfacedObject.BeforeDestruction;
begin
  if FRefCount <> 0 then
    Error(reInvalidPtr);
end;

{ The 1 NewInstance set, taken away. }
procedure TInterfacedObject.AfterConstruction;
begin
  Dec(FRefCount);
end;

{ The count 1, as Delphi's NewInstance sets it, which TObject's NewInstance does not, so that the constructor run on the
  object then and its AfterConstruction leave it 0. }
class function TInterfacedObject.NewInstance: TObject;
begin
  Result := inherited NewInstance;
  TInterfacedObject(Result).FRefCount := 1;
end;

{ TAggregatedObject and TContainedObject (TO-DO-PAS "Native Pascal: Interface Delegation and Weak References") }

constructor TAggregatedObject.Create(const Controller: IInterface);
begin
  FController := Controller;
end;

function TAggregatedObject.GetController: IInterface;
begin
  Result := FController;
end;

function TAggregatedObject.QueryInterface(const IID: TGUID; out Obj): HRESULT;
begin
  Result := FController.QueryInterface(IID, Obj);
end;

function TAggregatedObject._AddRef: Integer;
begin
  Result := FController._AddRef;
end;

function TAggregatedObject._Release: Integer;
begin
  Result := FController._Release;
end;

function TContainedObject.QueryInterface(const IID: TGUID; out Obj): HRESULT;
begin
  if GetInterface(IID, Obj) then
    Result := S_OK
  else
    Result := E_NOINTERFACE;
end;

{ COM references as IInterface (TO-DO-PAS "Native Pascal: COM's Remaining Parts") }

type
  { A COM object's QueryInterface, the first entry of its table. }
  _TComQuery = function(This, IID, Obj: Pointer): HRESULT; stdcall;
  { A COM object's AddRef or Release, the second and third. }
  _TComCount = function(This: Pointer): Integer; stdcall;
  _PComUnknown = ^_IComUnknown;
  { What QueryInterface or GetInterface stores: a Pascal interface's two words, or a COM reference's one. }
  _TQueried = record
    First, Second: Pointer;
  end;
  _PQueried = ^_TQueried;

constructor _TComObjectReference.Create(const Unknown: _IComUnknown);
begin
  inherited Create;
  FUnknown := Unknown;
end;

function _TComObjectReference.QueryInterface(const IID: TGUID; out Obj): HRESULT;
begin
  if GetInterface(IID, Obj) then
    Result := S_OK
  else
    Result := _ComQueryInterface(FUnknown, IID, @Obj);
end;

{ Each reference to the object but the first, which FUnknown stands for, is a reference to the COM object too, as each
  IUnknown that Delphi copies is, so that _AddRef and _Release called on it give the COM object's count. }
function _TComObjectReference._AddRef: Integer;
begin
  Result := inherited _AddRef;
  if Result > 1 then
    Result := _ComAddRef(PPointer(@FUnknown)^);
end;

function _TComObjectReference._Release: Integer;
var
  This: Pointer;
begin
  This := PPointer(@FUnknown)^;
  if RefCount > 1 then
    Result := _ComRelease(This)
  else
  begin
    { The last reference: FUnknown goes with the object, so the COM object's count after it is one less than now. }
    _ComAddRef(This);
    Result := _ComRelease(This) - 1;
  end;
  inherited _Release;
end;

function _ComObjectReference(const Unknown: _IComUnknown): IInterface;
begin
  if Unknown = nil then
    Result := nil
  else
    Result := _TComObjectReference.Create(Unknown);
end;

{$IFDEF POSIX}
function _SysAllocStringLen(Chars: PWideChar; Len: Cardinal): PWideChar;
var
  Raw: PByte;
  ByteLen: Cardinal;
begin
  ByteLen := Len * 2;
  Raw := PByte(_posix_malloc(NativeUInt(ByteLen) + 6));
  if Raw = nil then
    Exit(nil);
  PCardinal(Raw)^ := ByteLen;
  Result := PWideChar(Raw + 4);
  if (Chars <> nil) and (Len > 0) then
    Move(Chars^, Result^, Integer(ByteLen));
  PWord(Raw + 4 + ByteLen)^ := 0;
end;

procedure _SysFreeString(Bstr: PWideChar);
begin
  if Bstr <> nil then
    _posix_free(PByte(Bstr) - 4);
end;

function _SysStringLen(Bstr: PWideChar): Cardinal;
begin
  if Bstr = nil then
    Result := 0
  else
    Result := PCardinal(PByte(Bstr) - 4)^ div 2;
end;
{$ELSE}
function _SysAllocStringLen(Chars: PWideChar; Len: Cardinal): PWideChar; stdcall; external 'oleaut32.dll' name 'SysAllocStringLen';
procedure _SysFreeString(Bstr: PWideChar); stdcall; external 'oleaut32.dll' name 'SysFreeString';
function _SysStringLen(Bstr: PWideChar): Cardinal; stdcall; external 'oleaut32.dll' name 'SysStringLen';
{$ENDIF}

function _BstrToString(Bstr: PWideChar): string;
begin
  if Bstr = nil then
    Result := ''
  else
  begin
    Result := _StrOfChars(Bstr, Integer(_SysStringLen(Bstr)));
    _SysFreeString(Bstr);
  end;
end;

function _StringToBstr(const S: string): PWideChar;
begin
  if S = '' then
    Result := nil
  else
    Result := _SysAllocStringLen(_PCharOf(S), Cardinal(Length(S)));
end;

function _ComObjectUnknown(const Instance: IInterface): _IComUnknown;
var
  Obj: TObject;
begin
  Result := nil;
  if Instance = nil then
    Exit;
  Obj := Instance as TObject;
  if Obj is _TComObjectReference then
    Result := _TComObjectReference(Obj).FUnknown;
end;

{ The first COM interface of the object's class or the nearest ancestor that lists one, its reference stored where Obj points
  (a COM reference's variable), counted; False where none lists one: HNIR's operation over the classes' descriptors. }
function _FirstComInterface(Instance: TObject; Obj: Pointer): Boolean; external '$hnir' name 'first-com-interface';

function _ComUnknownOf(const Instance: IInterface): _IComUnknown;
begin
  Result := _ComObjectUnknown(Instance);
  if (Result <> nil) or (Instance = nil) then
    Exit;
  if not _FirstComInterface(Instance as TObject, @Result) then
  begin
    if Assigned(_IntfCastErrorProc) then
      _IntfCastErrorProc;
    _IntfCastError;
  end;
end;

function _ComObjectPointer(const Instance: IInterface): Pointer;
var
  Obj: TObject;
begin
  Result := nil;
  Obj := Instance as TObject;
  if Obj is _TComObjectReference then
    Result := PPointer(@_TComObjectReference(Obj).FUnknown)^
  else
  begin
    if Assigned(_IntfCastErrorProc) then
      _IntfCastErrorProc;
    _IntfCastError;
  end;
end;

function _ComQueryInterface(const Unknown: _IComUnknown; const IID: TGUID; Obj: Pointer): HRESULT;
begin
  Result := _ComQuery(PPointer(@Unknown)^, @IID, Obj);
end;

function _ComQuery(This, IID, Obj: Pointer): HRESULT;
var
  Query: _TComQuery;
begin
  Query := _TComQuery(PPointer(PPointer(This)^)^);
  Result := Query(This, IID, Obj);
end;

function _ComAddRef(This: Pointer): Integer;
var
  Count: _TComCount;
begin
  Count := _TComCount(PPointer(NativeUInt(PPointer(This)^) + SizeOf(Pointer))^);
  Result := Count(This);
end;

function _ComRelease(This: Pointer): Integer;
var
  Count: _TComCount;
begin
  Count := _TComCount(PPointer(NativeUInt(PPointer(This)^) + 2 * SizeOf(Pointer))^);
  Result := Count(This);
end;

procedure _ReleaseQueried(Found: Pointer);
begin
  if _PQueried(Found)^.First = nil then
    Exit;
  if _PQueried(Found)^.Second <> nil then
    PInterface(Found)^ := nil
  else
    _PComUnknown(Found)^ := nil;
end;

procedure _IntfToBits(Place: Pointer; const Intf: IInterface);
var
  Old: TObject;
  Unknown: IInterface;
begin
  Old := TObject(PPointer(Place)^);
  if Intf <> nil then
  begin
    Intf._AddRef;
    PPointer(Place)^ := Pointer(Intf as TObject);
  end
  else
    PPointer(Place)^ := nil;
  { GetInterface rather than as, whose helper would differ between System's .nlib and a program with SysUtils (F2051). }
  if (Old <> nil) and Old.GetInterface(IInterface, Unknown) then
    Unknown._Release;
end;

function _SameGUID(const G: TGUID; D1: Cardinal; D2, D3: Word; D4: UInt64): Boolean;
var
  I: Integer;
begin
  Result := (G.D1 = D1) and (G.D2 = D2) and (G.D3 = D3);
  if Result then
    for I := 0 to 7 do
      if G.D4[I] <> Byte(D4 shr (8 * I)) then
        Exit(False);
end;

function _MakeGUID(D1: Cardinal; D2, D3: Word; D4: UInt64): TGUID;
var
  I: Integer;
begin
  Result.D1 := D1;
  Result.D2 := D2;
  Result.D3 := D3;
  for I := 0 to 7 do
    Result.D4[I] := Byte(D4 shr (8 * I));
end;

{ The console's output (TO-DO-PAS "Native Pascal: The First Programs"). }

{$POINTERMATH ON}

const
  OutputSize = 4096;
  StdOutputHandle = Cardinal(-11);

{$IFDEF POSIX}
function _PosixUtf16ToUtf8(Src: PWideChar; SrcLen: Integer; Dst: PByte; DstCap: Integer): Integer;
var
  I, OutLen: Integer;
  C, C2, Cp: Cardinal;
begin
  if SrcLen < 0 then
  begin
    SrcLen := 0;
    if Src <> nil then
      while (Src + SrcLen)^ <> #0 do
        Inc(SrcLen);
  end;
  OutLen := 0;
  I := 0;
  while I < SrcLen do
  begin
    C := Word((Src + I)^);
    Inc(I);
    if (C >= $D800) and (C <= $DBFF) and (I < SrcLen) then
    begin
      C2 := Word((Src + I)^);
      if (C2 >= $DC00) and (C2 <= $DFFF) then
      begin
        Cp := $10000 + ((C - $D800) shl 10) + (C2 - $DC00);
        Inc(I);
      end
      else
        Cp := C;
    end
    else
      Cp := C;
    if Cp < $80 then
    begin
      if (Dst <> nil) and (OutLen < DstCap) then (Dst + OutLen)^ := Byte(Cp);
      Inc(OutLen);
    end
    else if Cp < $800 then
    begin
      if (Dst <> nil) and (OutLen + 1 < DstCap) then
      begin
        (Dst + OutLen)^ := Byte($C0 or (Cp shr 6));
        (Dst + OutLen + 1)^ := Byte($80 or (Cp and $3F));
      end;
      Inc(OutLen, 2);
    end
    else if Cp < $10000 then
    begin
      if (Dst <> nil) and (OutLen + 2 < DstCap) then
      begin
        (Dst + OutLen)^ := Byte($E0 or (Cp shr 12));
        (Dst + OutLen + 1)^ := Byte($80 or ((Cp shr 6) and $3F));
        (Dst + OutLen + 2)^ := Byte($80 or (Cp and $3F));
      end;
      Inc(OutLen, 3);
    end
    else
    begin
      if (Dst <> nil) and (OutLen + 3 < DstCap) then
      begin
        (Dst + OutLen)^ := Byte($F0 or (Cp shr 18));
        (Dst + OutLen + 1)^ := Byte($80 or ((Cp shr 12) and $3F));
        (Dst + OutLen + 2)^ := Byte($80 or ((Cp shr 6) and $3F));
        (Dst + OutLen + 3)^ := Byte($80 or (Cp and $3F));
      end;
      Inc(OutLen, 4);
    end;
  end;
  Result := OutLen;
end;

function _PosixUtf8ToUtf16(Src: PByte; SrcLen: Integer; Dst: PWideChar; DstCap: Integer): Integer;
var
  I, OutLen: Integer;
  B0: Byte;
  Cp: Cardinal;
begin
  if SrcLen < 0 then
  begin
    SrcLen := 0;
    if Src <> nil then
      while (Src + SrcLen)^ <> 0 do
        Inc(SrcLen);
  end;
  OutLen := 0;
  I := 0;
  while I < SrcLen do
  begin
    B0 := (Src + I)^;
    if B0 < $80 then
    begin
      Cp := B0;
      Inc(I);
    end
    else if ((B0 and $E0) = $C0) and (I + 1 < SrcLen) then
    begin
      Cp := (Cardinal(B0 and $1F) shl 6) or Cardinal((Src + I + 1)^ and $3F);
      Inc(I, 2);
    end
    else if ((B0 and $F0) = $E0) and (I + 2 < SrcLen) then
    begin
      Cp := (Cardinal(B0 and $0F) shl 12) or (Cardinal((Src + I + 1)^ and $3F) shl 6) or Cardinal((Src + I + 2)^ and $3F);
      Inc(I, 3);
    end
    else if ((B0 and $F8) = $F0) and (I + 3 < SrcLen) then
    begin
      Cp := (Cardinal(B0 and $07) shl 18) or (Cardinal((Src + I + 1)^ and $3F) shl 12) or (Cardinal((Src + I + 2)^ and $3F) shl 6) or Cardinal((Src + I + 3)^ and $3F);
      Inc(I, 4);
    end
    else
    begin
      Cp := $FFFD;
      Inc(I);
    end;
    if Cp < $10000 then
    begin
      if (Dst <> nil) and (OutLen < DstCap) then (Dst + OutLen)^ := WideChar(Cp);
      Inc(OutLen);
    end
    else
    begin
      Dec(Cp, $10000);
      if (Dst <> nil) and (OutLen + 1 < DstCap) then
      begin
        (Dst + OutLen)^ := WideChar($D800 + (Cp shr 10));
        (Dst + OutLen + 1)^ := WideChar($DC00 + (Cp and $3FF));
      end;
      Inc(OutLen, 2);
    end;
  end;
  Result := OutLen;
end;

function _PosixPathBuf(Name: PChar; Buf: PByte; Cap: Integer): PByte;
var
  Len: Integer;
begin
  Len := _PosixUtf16ToUtf8(Name, -1, Buf, Cap - 1);
  if Len >= Cap then Len := Cap - 1;
  (Buf + Len)^ := 0;
  Result := Buf;
end;

function GetStdHandle(StdHandle: Cardinal): Pointer;
begin
  if StdHandle = Cardinal(-10) then Result := Pointer(0)
  else if StdHandle = Cardinal(-11) then Result := Pointer(1)
  else if StdHandle = Cardinal(-12) then Result := Pointer(2)
  else Result := Pointer(-1);
end;

function WriteFile(Handle: Pointer; Buffer: Pointer; Count: Cardinal; Written: PCardinal; Overlapped: Pointer): LongBool;
var
  N: NativeInt;
begin
  N := _posix_write(Integer(NativeInt(Handle)), Buffer, NativeUInt(Count));
  if N < 0 then
  begin
    if Written <> nil then Written^ := 0;
    Exit(False);
  end;
  if Written <> nil then Written^ := Cardinal(N);
  Result := True;
end;

function GetProcessHeap: Pointer;
begin
  Result := Pointer(1);
end;

function HeapAlloc(Heap: Pointer; Flags: Cardinal; Bytes: NativeUInt): Pointer;
begin
  if Bytes = 0 then Bytes := 1;
  Result := _posix_malloc(Bytes);
  if (Result <> nil) and ((Flags and 8) <> 0) then
    FillChar(Result^, Integer(Bytes), 0);
end;

function HeapReAlloc(Heap: Pointer; Flags: Cardinal; Memory: Pointer; Bytes: NativeUInt): Pointer;
begin
  if Bytes = 0 then Bytes := 1;
  Result := _posix_realloc(Memory, Bytes);
end;

function HeapFree(Heap: Pointer; Flags: Cardinal; Memory: Pointer): LongBool;
begin
  if Memory <> nil then _posix_free(Memory);
  Result := True;
end;

procedure ExitProcess(Code: Cardinal);
begin
  _posix_exit(Integer(Code));
end;

var
  _PosixCmdLineBuf: PChar;

{$IFDEF LINUX}
function GetCommandLineW: PChar;
var
  PathBuf: array[0..31] of Byte;
  Raw: array[0..8191] of Byte;
  Fd, Total, Start, Idx, Pos, Len, Need: Integer;
  N: NativeInt;
  HasSpace: Boolean;
  J: Integer;
begin
  if _PosixCmdLineBuf <> nil then
    Exit(_PosixCmdLineBuf);
  PathBuf[0] := Ord('/'); PathBuf[1] := Ord('p'); PathBuf[2] := Ord('r'); PathBuf[3] := Ord('o');
  PathBuf[4] := Ord('c'); PathBuf[5] := Ord('/'); PathBuf[6] := Ord('s'); PathBuf[7] := Ord('e');
  PathBuf[8] := Ord('l'); PathBuf[9] := Ord('f'); PathBuf[10] := Ord('/'); PathBuf[11] := Ord('c');
  PathBuf[12] := Ord('m'); PathBuf[13] := Ord('d'); PathBuf[14] := Ord('l'); PathBuf[15] := Ord('i');
  PathBuf[16] := Ord('n'); PathBuf[17] := Ord('e'); PathBuf[18] := 0;
  Total := 0;
  Fd := _posix_open(@PathBuf[0], 0, 0);
  if Fd >= 0 then
  begin
    while Total < SizeOf(Raw) - 1 do
    begin
      N := _posix_read(Fd, @Raw[Total], NativeUInt(SizeOf(Raw) - 1 - Total));
      if N <= 0 then Break;
      Inc(Total, Integer(N));
    end;
    _posix_close(Fd);
  end;
  Raw[Total] := 0;
  Need := Total * 2 + 64;
  _PosixCmdLineBuf := PChar(_posix_malloc(NativeUInt(Need * 2)));
  Pos := 0;
  Start := 0;
  Idx := 0;
  while Start < Total do
  begin
    J := Start;
    while (J < Total) and (Raw[J] <> 0) do Inc(J);
    if Idx > 0 then
    begin
      (_PosixCmdLineBuf + Pos)^ := ' ';
      Inc(Pos);
    end;
    HasSpace := (J = Start);
    for Len := Start to J - 1 do
      if Raw[Len] <= 32 then HasSpace := True;
    if HasSpace then
    begin
      (_PosixCmdLineBuf + Pos)^ := '"';
      Inc(Pos);
    end;
    Len := _PosixUtf8ToUtf16(@Raw[Start], J - Start, _PosixCmdLineBuf + Pos, Need - Pos - 4);
    Inc(Pos, Len);
    if HasSpace then
    begin
      (_PosixCmdLineBuf + Pos)^ := '"';
      Inc(Pos);
    end;
    Inc(Idx);
    Start := J + 1;
  end;
  (_PosixCmdLineBuf + Pos)^ := #0;
  Result := _PosixCmdLineBuf;
end;

function GetModuleFileNameW(Module: Pointer; FileName: PChar; Size: Cardinal): Cardinal;
var
  LinkPath: array[0..15] of Byte;
  Buf: array[0..1023] of Byte;
  N: NativeInt;
  Len: Integer;
begin
  LinkPath[0] := Ord('/'); LinkPath[1] := Ord('p'); LinkPath[2] := Ord('r'); LinkPath[3] := Ord('o');
  LinkPath[4] := Ord('c'); LinkPath[5] := Ord('/'); LinkPath[6] := Ord('s'); LinkPath[7] := Ord('e');
  LinkPath[8] := Ord('l'); LinkPath[9] := Ord('f'); LinkPath[10] := Ord('/'); LinkPath[11] := Ord('e');
  LinkPath[12] := Ord('x'); LinkPath[13] := Ord('e'); LinkPath[14] := 0;
  N := _posix_readlink(@LinkPath[0], @Buf[0], 1023);
  if N <= 0 then
    Exit(0);
  Buf[Integer(N)] := 0;
  Len := _PosixUtf8ToUtf16(@Buf[0], Integer(N), FileName, Integer(Size) - 1);
  if Len >= Integer(Size) then Len := Integer(Size) - 1;
  if Len >= 0 then (FileName + Len)^ := #0;
  Result := Cardinal(Len);
end;

function SwitchToThread: LongBool;
begin
  _posix_sched_yield;
  Result := True;
end;

function CurrentThreadId: Cardinal;
begin
  Result := Cardinal(_posix_gettid);
end;
{$ELSE}
function GetCommandLineW: PChar;
var
  Argc, I, Len, Need, Pos: Integer;
  Argv: PPointer;
  Arg: PByte;
  HasSpace: Boolean;
  J: Integer;
begin
  if _PosixCmdLineBuf <> nil then
    Exit(_PosixCmdLineBuf);
  Argc := _posix_NSGetArgc^;
  Argv := PPointer(_posix_NSGetArgv^);
  Need := 1;
  for I := 0 to Argc - 1 do
  begin
    Arg := PByte((Argv + I)^);
    Need := Need + _PosixUtf8ToUtf16(Arg, -1, nil, 0) + 4;
  end;
  _PosixCmdLineBuf := PChar(_posix_malloc(NativeUInt(Need * 2)));
  Pos := 0;
  for I := 0 to Argc - 1 do
  begin
    if I > 0 then
    begin
      (_PosixCmdLineBuf + Pos)^ := ' ';
      Inc(Pos);
    end;
    Arg := PByte((Argv + I)^);
    HasSpace := False;
    J := 0;
    while (Arg + J)^ <> 0 do
    begin
      if (Arg + J)^ <= 32 then HasSpace := True;
      Inc(J);
    end;
    if HasSpace then
    begin
      (_PosixCmdLineBuf + Pos)^ := '"';
      Inc(Pos);
    end;
    Len := _PosixUtf8ToUtf16(Arg, J, _PosixCmdLineBuf + Pos, Need - Pos - 2);
    Inc(Pos, Len);
    if HasSpace then
    begin
      (_PosixCmdLineBuf + Pos)^ := '"';
      Inc(Pos);
    end;
  end;
  (_PosixCmdLineBuf + Pos)^ := #0;
  Result := _PosixCmdLineBuf;
end;

function GetModuleFileNameW(Module: Pointer; FileName: PChar; Size: Cardinal): Cardinal;
var
  Buf: array[0..1023] of Byte;
  BufSize: Cardinal;
  Len: Integer;
begin
  BufSize := 1024;
  if _posix_NSGetExecutablePath(@Buf[0], @BufSize) <> 0 then
    Exit(0);
  Len := _PosixUtf8ToUtf16(@Buf[0], -1, FileName, Integer(Size) - 1);
  if Len >= Integer(Size) then Len := Integer(Size) - 1;
  if Len >= 0 then (FileName + Len)^ := #0;
  Result := Cardinal(Len);
end;

function SwitchToThread: LongBool;
begin
  _posix_sched_yield;
  Result := True;
end;

function CurrentThreadId: Cardinal;
var
  Tid: UInt64;
begin
  Tid := 0;
  _posix_pthread_threadid_np(0, @Tid);
  Result := Cardinal(Tid);
end;
{$ENDIF}
{$ELSE}
function GetStdHandle(StdHandle: Cardinal): Pointer; stdcall; external 'kernel32.dll' name 'GetStdHandle';
function WriteFile(Handle: Pointer; Buffer: Pointer; Count: Cardinal; Written: PCardinal; Overlapped: Pointer): LongBool; stdcall;
  external 'kernel32.dll' name 'WriteFile';
function GetProcessHeap: Pointer; stdcall; external 'kernel32.dll' name 'GetProcessHeap';
function HeapAlloc(Heap: Pointer; Flags: Cardinal; Bytes: NativeUInt): Pointer; stdcall; external 'kernel32.dll' name 'HeapAlloc';
function HeapReAlloc(Heap: Pointer; Flags: Cardinal; Memory: Pointer; Bytes: NativeUInt): Pointer; stdcall;
  external 'kernel32.dll' name 'HeapReAlloc';
function HeapFree(Heap: Pointer; Flags: Cardinal; Memory: Pointer): LongBool; stdcall; external 'kernel32.dll' name 'HeapFree';
procedure ExitProcess(Code: Cardinal); stdcall; external 'kernel32.dll' name 'ExitProcess';
function GetCommandLineW: PChar; stdcall; external 'kernel32.dll' name 'GetCommandLineW';
function GetModuleFileNameW(Module: Pointer; FileName: PChar; Size: Cardinal): Cardinal; stdcall;
  external 'kernel32.dll' name 'GetModuleFileNameW';

function SwitchToThread: LongBool; stdcall; external 'kernel32.dll' name 'SwitchToThread';
function CurrentThreadId: Cardinal; stdcall; external 'kernel32.dll' name 'GetCurrentThreadId';
{$ENDIF}

var
  { Set by _HoldOutput. }
  HoldingOutput: Boolean;
  { The thread whose statement's text goes to Output (_WriteFlush), 0 for none. }
  OutputOwner: Integer;

{ Each thread's own (TO-DO-PAS "Native Pascal: Threads"): a thread's Write statements go to its own buffer, which each
  statement's end sends to Output whole (_WriteFlush), so that the lines of threads that write at once do not mix. }
threadvar
  OutputBuffer: PByte;
  OutputCount: Integer;
  { The file Write's text goes to, nil for the console's buffer (TO-DO-PAS "Native Pascal: Text Files, Read and ReadLn"). }
  WriteTarget: _PFileRec;
  { Str's text, which Write's goes to while StrCollecting (_StrStart, _StrEnd). }
  StrCollecting: Boolean;
  StrCollected: string;

procedure TargetByte(B: Byte); forward;
procedure TargetCode(Code: Cardinal); forward;
function WritePage: Word; forward;
function WriteBytes(const S: string): Integer; forward;
function OutputFile(F: _PFileRec): _PFileRec; forward;

procedure _HoldOutput;
begin
  HoldingOutput := True;
end;

{ Whether Write's text goes straight to Output's buffer, as Delphi's: in a program that holds its output (_HoldOutput)
  while it has one thread. }
function WritesOutput: Boolean;
begin
  Result := HoldingOutput and not IsMultiThread;
end;

{ The end of a Write or WriteLn without a file: the thread's statement's text sent to Output, as Write(Output, ...) sends
  it, one thread's at a time, and ended as _FWriteEnd ends it; I/O error 103 where Output is closed, 105 where it is open
  for reading, as Delphi's Write to Output. }
procedure _WriteFlush;
var
  Saved: _PFileRec;
  Thread, Count, I: Integer;
  Owned: Boolean;
begin
  Count := OutputCount;
  if Count = 0 then
  begin
    if WritesOutput and (_PFileRec(@Output)^.Mode = fmOutput) then
      _FWriteEnd(_PFileRec(@Output));
    Exit;
  end;
  OutputCount := 0;
  Thread := Integer(CurrentThreadId);
  Owned := OutputOwner = Thread;
  if not Owned then
    while AtomicCmpExchange(OutputOwner, Thread, 0) <> 0 do
      SwitchToThread;
  Saved := WriteTarget;
  WriteTarget := OutputFile(_PFileRec(@Output));
  if WriteTarget <> nil then
  begin
    for I := 0 to Count - 1 do
      TargetByte((OutputBuffer + I)^);
    _FWriteEnd(WriteTarget);
  end;
  WriteTarget := Saved;
  if not Owned then
    AtomicExchange(OutputOwner, 0);
end;

procedure WriteByte(B: Byte);
begin
  if StrCollecting then
  begin
    StrCollected := StrCollected + Char(B);
    Exit;
  end;
  if WriteTarget <> nil then
  begin
    TargetByte(B);
    Exit;
  end;
  if WritesOutput then
  begin
    WriteTarget := OutputFile(_PFileRec(@Output));
    if WriteTarget <> nil then
      TargetByte(B);
    WriteTarget := nil;
    Exit;
  end;
  if OutputBuffer = nil then
    OutputBuffer := HeapAlloc(GetProcessHeap, 0, OutputSize);
  if OutputCount = OutputSize then
    _WriteFlush;
  (OutputBuffer + OutputCount)^ := B;
  Inc(OutputCount);
end;

{ A code point as UTF-8, or in the code page Write's text goes to where it is another (WritePage; TargetCode). }
procedure WriteCode(Code: Cardinal);
begin
  if (Code >= $80) and (WritePage <> 65001) then
  begin
    TargetCode(Code);
    Exit;
  end;
  if Code < $80 then
    WriteByte(Code)
  else if Code < $800 then
  begin
    WriteByte($C0 or (Code shr 6));
    WriteByte($80 or (Code and $3F));
  end
  else if Code < $10000 then
  begin
    WriteByte($E0 or (Code shr 12));
    WriteByte($80 or ((Code shr 6) and $3F));
    WriteByte($80 or (Code and $3F));
  end
  else
  begin
    WriteByte($F0 or (Code shr 18));
    WriteByte($80 or ((Code shr 12) and $3F));
    WriteByte($80 or ((Code shr 6) and $3F));
    WriteByte($80 or (Code and $3F));
  end;
end;

procedure WriteSpaces(Count: Integer);
begin
  while Count > 0 do
  begin
    WriteByte(32);
    Dec(Count);
  end;
end;

{ A line's end: CR LF, LF alone in a file whose Flags have no tfCRLF (a device driver's that sets none, as Delphi's). }
procedure _WriteLine;
begin
  if (WriteTarget = nil) or (WriteTarget^.Flags and tfCRLF <> 0) then
    WriteByte(13);
  WriteByte(10);
end;

{ A character after the spaces that make up its width, none for a width below 2, Low(Integer)'s too, as dcc64 37.0's. }
procedure _WriteChar(C: Char; Width: Integer);
begin
  if Width > 1 then
    WriteSpaces(Width - 1);
  if (Ord(C) >= $D800) and (Ord(C) <= $DFFF) then
    WriteCode($FFFD)
  else
    WriteCode(Ord(C));
end;

{ A string's UTF-16 as code points: a surrogate pair as one, a surrogate alone as U+FFFD; after the spaces that make up
  its width, which counts the bytes its text takes where it goes (WriteBytes), as Delphi's Write pads a string: the width
  less the count in 32 bits, so that a width a little above Low(Integer) wraps to about 2^31 spaces, as dcc64 37.0's. }
procedure _WriteString(const S: string; Width: Integer);
var
  I, Count: Integer;
  Lead, Trail: Cardinal;
begin
  Count := Length(S);
  if Width <> 0 then
    WriteSpaces(Width - WriteBytes(S));
  I := 1;
  while I <= Count do
  begin
    Lead := Ord(S[I]);
    if (Lead >= $D800) and (Lead <= $DBFF) and (I < Count) and (Ord(S[I + 1]) >= $DC00) and (Ord(S[I + 1]) <= $DFFF) then
    begin
      Trail := Ord(S[I + 1]);
      WriteCode($10000 + ((Lead - $D800) shl 10) + (Trail - $DC00));
      Inc(I, 2);
    end
    else
    begin
      if (Lead >= $D800) and (Lead <= $DFFF) then
        WriteCode($FFFD)
      else
        WriteCode(Lead);
      Inc(I);
    end;
  end;
end;

{ An AnsiChar padded as a string only where its width is above 0, so that Low(Integer) writes it alone, as dcc64 37.0's. }
procedure _WriteAnsiChar(const S: string; Width: Integer);
begin
  if Width > 0 then
    _WriteString(S, Width)
  else
    _WriteString(S, 0);
end;

procedure _WriteBoolean(B: Boolean; Width: Integer);
begin
  if B then
    _WriteString('TRUE', Width)
  else
    _WriteString('FALSE', Width);
end;

{ Count digits of N, with leading zeros. }
procedure WriteDigits(N: UInt64; Count: Integer);
var
  Divisor: UInt64;
  I: Integer;
begin
  Divisor := 1;
  for I := 2 to Count do
    Divisor := Divisor * 10;
  while Divisor > 0 do
  begin
    WriteByte(48 + N div Divisor mod 10);
    Divisor := Divisor div 10;
  end;
end;

function DigitCount(N: UInt64): Integer;
begin
  Result := 1;
  while N >= 10 do
  begin
    N := N div 10;
    Inc(Result);
  end;
end;

procedure WriteMagnitude(Magnitude: UInt64; Negative: Boolean; Width: Integer);
var
  Count: Integer;
begin
  Count := DigitCount(Magnitude);
  if Negative then
    Inc(Count);
  WriteSpaces(Width - Count);
  if Negative then
    WriteByte(Ord('-'));
  WriteDigits(Magnitude, DigitCount(Magnitude));
end;

procedure _WriteInteger(Value: Int64; Width: Integer);
var
  Magnitude: UInt64;
begin
  if Value < 0 then
    Magnitude := UInt64(-(Value + 1)) + 1
  else
    Magnitude := Value;
  WriteMagnitude(Magnitude, Value < 0, Width);
end;

procedure _WriteUnsigned(Value: UInt64; Width: Integer);
begin
  WriteMagnitude(Value, False, Width);
end;

{ 10 to the power N, N from 0: exact up to 10^22. }
function Power10(N: Integer): Double;
var
  Factor: Double;
begin
  Result := 1;
  Factor := 10;
  while N > 0 do
  begin
    if Odd(N) then
      Result := Result * Factor;
    Factor := Factor * Factor;
    N := N shr 1;
  end;
end;

{ X times 10 to the power N, by one multiplication or division where N is within 300. }
function Scale(X: Double; N: Integer): Double;
begin
  if N > 300 then
  begin
    X := X * Power10(300);
    N := N - 300;
  end
  else if N < -300 then
  begin
    X := X / Power10(300);
    N := N + 300;
  end;
  if N >= 0 then
    Result := X * Power10(N)
  else
    Result := X / Power10(-N);
end;

{ The power of ten of X's first digit, for X above 0, near enough for Significant to correct. }
function Exponent10(X: Double): Integer;
begin
  Result := 0;
  while X >= 10 do
  begin
    X := X / 10;
    Inc(Result);
  end;
  while X < 1 do
  begin
    X := X * 10;
    Dec(Result);
  end;
end;

{ Natural numbers of BigLimbs 32-bit limbs, the least significant first: wide enough for a double's exact value times
  the powers of ten its conversions to text ask for (at most 2^1024 times 10^-294, 2^-1074 times 10^338, and 2^1074
  shifted by 61 bits), so that its digits are exact rather than those of a scaled double. }
const
  BigLimbs = 40;

type
  TBigNatural = array[0..BigLimbs - 1] of Cardinal;

procedure BigSet(var A: array of Cardinal; Value: UInt64);
var
  I: Integer;
begin
  for I := 0 to High(A) do
    A[I] := 0;
  A[0] := Cardinal(Value and $FFFFFFFF);
  A[1] := Cardinal(Value shr 32);
end;

procedure BigMultiply(var A: array of Cardinal; Factor: Cardinal);
var
  Product, Carry: UInt64;
  I: Integer;
begin
  Carry := 0;
  for I := 0 to High(A) do
  begin
    Product := UInt64(A[I]) * Factor + Carry;
    A[I] := Cardinal(Product and $FFFFFFFF);
    Carry := Product shr 32;
  end;
end;

{ A times 5 to the power N, N from 0: 5^13 is the greatest power of five in a limb. }
procedure BigMultiplyPower5(var A: array of Cardinal; N: Integer);
var
  Factor: Cardinal;
begin
  while N >= 13 do
  begin
    BigMultiply(A, 1220703125);
    Dec(N, 13);
  end;
  Factor := 1;
  while N > 0 do
  begin
    Factor := Factor * 5;
    Dec(N);
  end;
  if Factor > 1 then
    BigMultiply(A, Factor);
end;

{ A shifted left by N bits, N from 0. }
procedure BigShiftLeft(var A: array of Cardinal; N: Integer);
var
  Limbs, Bits, I: Integer;
  Value: UInt64;
begin
  Limbs := N div 32;
  Bits := N mod 32;
  for I := High(A) downto 0 do
  begin
    Value := 0;
    if I - Limbs >= 0 then
      Value := UInt64(A[I - Limbs]) shl Bits;
    if I - Limbs - 1 >= 0 then
      Value := Value or (UInt64(A[I - Limbs - 1]) shr (32 - Bits));
    A[I] := Cardinal(Value and $FFFFFFFF);
  end;
end;

procedure BigShiftRight1(var A: array of Cardinal);
var
  I: Integer;
begin
  for I := 0 to High(A) - 1 do
    A[I] := Cardinal(((UInt64(A[I]) or (UInt64(A[I + 1]) shl 32)) shr 1) and $FFFFFFFF);
  A[High(A)] := A[High(A)] shr 1;
end;

{ A and B of one length. }
function BigCompare(const A, B: array of Cardinal): Integer;
var
  I: Integer;
begin
  for I := High(A) downto 0 do
    if A[I] <> B[I] then
    begin
      if A[I] > B[I] then
        Exit(1);
      Exit(-1);
    end;
  Result := 0;
end;

{ A minus B, B not above A. }
procedure BigSubtract(var A: array of Cardinal; const B: array of Cardinal);
var
  Difference, Borrow: Int64;
  I: Integer;
begin
  Borrow := 0;
  for I := 0 to High(A) do
  begin
    Difference := Int64(A[I]) - Int64(B[I]) - Borrow;
    if Difference < 0 then
    begin
      Difference := Difference + $100000000;
      Borrow := 1;
    end
    else
      Borrow := 0;
    A[I] := Cardinal(Difference);
  end;
end;

{ X, finite and not below 0, times 10 to the power N, rounded to an integer a half away from zero (as Delphi's
  conversion to text rounds) where Rounded, or down, exactly: X is M times 2^E (M and E of its bits, a subnormal's too),
  so X times 10^N is the fraction M 5^N 2^(E+N), whose quotient a long division of 61 bits finds; the result must be
  below 2^61. }
function ScaleInteger(X: Double; N: Integer; Rounded: Boolean): UInt64;
var
  Bits, Mantissa: UInt64;
  Exponent, Shift, B: Integer;
  Numerator, Denominator: TBigNatural;
begin
  Result := 0;
  if X = 0 then
    Exit;
  Bits := PUInt64(@X)^;
  Exponent := Integer((Bits shr 52) and $7FF);
  Mantissa := Bits and $FFFFFFFFFFFFF;
  if Exponent = 0 then
    Exponent := 1
  else
    Mantissa := Mantissa or (UInt64(1) shl 52);
  Exponent := Exponent - 1075;
  BigSet(Numerator, Mantissa);
  BigSet(Denominator, 1);
  if N >= 0 then
    BigMultiplyPower5(Numerator, N)
  else
    BigMultiplyPower5(Denominator, -N);
  Shift := Exponent + N;
  if Shift >= 0 then
    BigShiftLeft(Numerator, Shift)
  else
    BigShiftLeft(Denominator, -Shift);
  BigShiftLeft(Denominator, 60);
  for B := 60 downto 0 do
  begin
    if BigCompare(Numerator, Denominator) >= 0 then
    begin
      BigSubtract(Numerator, Denominator);
      Result := Result or (UInt64(1) shl B);
    end;
    if B > 0 then
      BigShiftRight1(Denominator);
  end;
  if not Rounded then
    Exit;
  BigShiftLeft(Numerator, 1);
  if BigCompare(Numerator, Denominator) >= 0 then
    Inc(Result);
end;

function ScaleRound(X: Double; N: Integer): UInt64;
begin
  Result := ScaleInteger(X, N, True);
end;

{ The power of ten of X's first digit, for X above 0, exactly: 10^K <= X < 10^(K+1). }
function DecimalExponent(X: Double): Integer;
var
  Leading: UInt64;
begin
  Result := Exponent10(X);
  Leading := ScaleInteger(X, 16 - Result, False);
  if Leading >= 100000000000000000 then
    Inc(Result)
  else if Leading < 10000000000000000 then
    Dec(Result);
end;

{ X, above 0, to Digits significant digits (at most 17), rounded exactly, a half away from zero: X is about Mantissa
  times 10 to the power Exponent - Digits + 1, and Mantissa has exactly Digits digits. Exponent10's estimate may be one
  off, which the Mantissa's digits correct. }
procedure Significant(X: Double; Digits: Integer; var Mantissa: UInt64; var Exponent: Integer);
var
  Limit: UInt64;
  I: Integer;
begin
  Limit := 1;
  for I := 1 to Digits do
    Limit := Limit * 10;
  Exponent := Exponent10(X);
  Mantissa := ScaleRound(X, Digits - 1 - Exponent);
  if Mantissa >= Limit then
  begin
    Inc(Exponent);
    Mantissa := ScaleRound(X, Digits - 1 - Exponent);
  end
  else if Mantissa < Limit div 10 then
  begin
    Dec(Exponent);
    Mantissa := ScaleRound(X, Digits - 1 - Exponent);
  end;
end;

procedure _Significant(X: Double; Digits: Integer; var Mantissa: UInt64; var Exponent: Integer);
begin
  Significant(X, Digits, Mantissa, Exponent);
end;

function _ScaleRound(X: Double; N: Integer): UInt64;
begin
  Result := ScaleRound(X, N);
end;

function _DecimalExponent(X: Double): Integer;
begin
  Result := DecimalExponent(X);
end;

function _Scale10(X: Double; N: Integer): Double;
begin
  Result := Scale(X, N);
end;

{ Natural numbers for the conversion of a text to a real: its digits (at most _ReadDigits + 1, 2,595 bits) and 10 to the
  power of their exponent (at most 10^1105, 3,671 bits), each shifted by up to 56 bits more. }
const
  ReadLimbs = 120;

type
  TBigReading = array[0..ReadLimbs - 1] of Cardinal;

{ The bits A needs: 0 for 0. }
function BigBitLength(const A: array of Cardinal): Integer;
var
  I: Integer;
  Top: Cardinal;
begin
  for I := High(A) downto 0 do
    if A[I] <> 0 then
    begin
      Result := I * 32;
      Top := A[I];
      while Top <> 0 do
      begin
        Inc(Result);
        Top := Top shr 1;
      end;
      Exit;
    end;
  Result := 0;
end;

procedure BigAdd(var A: array of Cardinal; Value: Cardinal);
var
  Sum: UInt64;
  I: Integer;
begin
  Sum := Value;
  I := 0;
  while (Sum <> 0) and (I <= High(A)) do
  begin
    Sum := Sum + A[I];
    A[I] := Cardinal(Sum and $FFFFFFFF);
    Sum := Sum shr 32;
    Inc(I);
  end;
end;

function RealOfBits(Bits: UInt64): Double;
begin
  PUInt64(@Result)^ := Bits;
end;

procedure _StartDigits(var D: _TDigits);
begin
  D.Count := 0;
  D.Exponent := 0;
  D.Sticky := False;
end;

{ A digit of the text, of its fraction where Fraction: zeros before the first significant digit only move the point. }
procedure _AddDigit(var D: _TDigits; Digit: Integer; Fraction: Boolean);
begin
  if (D.Count = 0) and (Digit = 0) then
  begin
    if Fraction then
      Dec(D.Exponent);
  end
  else if D.Count < _ReadDigits then
  begin
    D.Digits[D.Count] := Byte(Digit);
    Inc(D.Count);
    if Fraction then
      Dec(D.Exponent);
  end
  else
  begin
    if Digit <> 0 then
      D.Sticky := True;
    if not Fraction then
      Inc(D.Exponent);
  end;
end;

{ The digits times 10^Exponent are the fraction Numerator / Denominator of two naturals, whose quotient a long division
  finds to 54 bits or more, scaled by 2^Shift, its remainder telling whether anything is left (Sticky): rounded to the
  53 bits of a double, or to a subnormal's multiple of 2^-1074, a half to the even one. A digit 1 after the kept digits
  stands for the digits left out that are not 0: above the kept digits, and below the next of them. }
function _DigitsToReal(var D: _TDigits): Double;
var
  Numerator, Denominator: TBigReading;
  Count, Exponent, I, Shift, Top, Rest, B: Integer;
  Chunk, Scale: Cardinal;
  Quotient, Mantissa, Low, Half: UInt64;
  Sticky, Up: Boolean;
begin
  Result := 0;
  Count := D.Count;
  Exponent := D.Exponent;
  if Count = 0 then
    Exit;
  if D.Sticky then
  begin
    D.Digits[Count] := 1;
    Inc(Count);
    Dec(Exponent);
  end;
  while D.Digits[Count - 1] = 0 do
  begin
    Dec(Count);
    Inc(Exponent);
  end;
  { The value is at least 10^(Count + Exponent - 1) and below 10^(Count + Exponent). }
  if Count + Exponent > 310 then
    Exit(RealOfBits($7FF0000000000000));
  if Count + Exponent < -324 then
    Exit;
  BigSet(Numerator, 0);
  I := 0;
  while I < Count do
  begin
    Chunk := 0;
    Scale := 1;
    while (I < Count) and (Scale < 1000000000) do
    begin
      Chunk := Chunk * 10 + D.Digits[I];
      Scale := Scale * 10;
      Inc(I);
    end;
    BigMultiply(Numerator, Scale);
    BigAdd(Numerator, Chunk);
  end;
  BigSet(Denominator, 1);
  if Exponent >= 0 then
  begin
    BigMultiplyPower5(Numerator, Exponent);
    BigShiftLeft(Numerator, Exponent);
  end
  else
  begin
    BigMultiplyPower5(Denominator, -Exponent);
    BigShiftLeft(Denominator, -Exponent);
  end;
  { The quotient times 2^Shift is from 2^54 to below 2^56. }
  Shift := 55 - (BigBitLength(Numerator) - BigBitLength(Denominator));
  if Shift >= 0 then
    BigShiftLeft(Numerator, Shift)
  else
    BigShiftLeft(Denominator, -Shift);
  BigShiftLeft(Denominator, 56);
  Quotient := 0;
  for B := 56 downto 0 do
  begin
    if BigCompare(Numerator, Denominator) >= 0 then
    begin
      BigSubtract(Numerator, Denominator);
      Quotient := Quotient or (UInt64(1) shl B);
    end;
    if B > 0 then
      BigShiftRight1(Denominator);
  end;
  Sticky := BigBitLength(Numerator) <> 0;
  { From 2^53 to below 2^54: the value is Quotient times 2^-Shift and a little more where Sticky. }
  while Quotient >= UInt64(1) shl 54 do
  begin
    if (Quotient and 1) <> 0 then
      Sticky := True;
    Quotient := Quotient shr 1;
    Dec(Shift);
  end;
  { The power of two of its first bit. }
  Top := 53 - Shift;
  if Top > 1023 then
    Exit(RealOfBits($7FF0000000000000));
  if Top >= -1022 then
  begin
    Mantissa := Quotient shr 1;
    Up := ((Quotient and 1) <> 0) and (Sticky or ((Mantissa and 1) <> 0));
    if Up then
    begin
      Inc(Mantissa);
      if Mantissa = UInt64(1) shl 53 then
      begin
        Mantissa := UInt64(1) shl 52;
        Inc(Top);
        if Top > 1023 then
          Exit(RealOfBits($7FF0000000000000));
      end;
    end;
    Result := RealOfBits((UInt64(Top + 1023) shl 52) or (Mantissa and $FFFFFFFFFFFFF));
  end
  else
  begin
    { A subnormal, a multiple of 2^-1074: Quotient shifted right by Rest bits, 2 or more; from 55 on, below half the
      least subnormal. A carry into bit 52 makes the least normal double, as its bits say. }
    Rest := Shift - 1074;
    if Rest >= 55 then
      Exit;
    Mantissa := Quotient shr Rest;
    Low := Quotient and ((UInt64(1) shl Rest) - 1);
    Half := UInt64(1) shl (Rest - 1);
    Up := (Low > Half) or ((Low = Half) and (Sticky or ((Mantissa and 1) <> 0)));
    if Up then
      Inc(Mantissa);
    Result := RealOfBits(Mantissa);
  end;
end;

{ Write's digits of a real, as dcc64 37.0 makes them (TO-DO-PAS "Native Pascal: Write of a Real With More Than 17
  Significant Digits", from its probes; written for Native Pascal): not the real's exact digits but those of the real
  scaled to from 1 to below 16 by powers of ten, each step rounded to a double, then times 1E17 rounded to a double, an
  integer of 18 or 19 digits, of which Write shows 18 at most. }
type
  TRealDigits = array[0..18] of Byte;

{ X, finite and above 0, times 10 to the power N, rounded to the nearest double, a half to the even one: X is M times
  2^E (of its bits, a subnormal's too), so the value is the fraction M 5^N 2^(E+N), whose quotient a long division finds
  to 57 bits, its remainder telling whether anything is left. For RealDigits' steps, whose results are normal doubles. }
function TimesPower10(X: Double; N: Integer): Double;
var
  Numerator, Denominator: TBigNatural;
  Bits, Mantissa, Quotient: UInt64;
  Exponent, Shift, B: Integer;
  Sticky, Up: Boolean;
begin
  Bits := PUInt64(@X)^;
  Exponent := Integer((Bits shr 52) and $7FF);
  Mantissa := Bits and $FFFFFFFFFFFFF;
  if Exponent = 0 then
    Exponent := 1
  else
    Mantissa := Mantissa or (UInt64(1) shl 52);
  Exponent := Exponent - 1075 + N;
  BigSet(Numerator, Mantissa);
  BigSet(Denominator, 1);
  if N >= 0 then
    BigMultiplyPower5(Numerator, N)
  else
    BigMultiplyPower5(Denominator, -N);
  { The quotient times 2^Shift is from 2^54 to below 2^56. }
  Shift := 55 - (BigBitLength(Numerator) - BigBitLength(Denominator));
  if Shift >= 0 then
    BigShiftLeft(Numerator, Shift)
  else
    BigShiftLeft(Denominator, -Shift);
  BigShiftLeft(Denominator, 56);
  Quotient := 0;
  for B := 56 downto 0 do
  begin
    if BigCompare(Numerator, Denominator) >= 0 then
    begin
      BigSubtract(Numerator, Denominator);
      Quotient := Quotient or (UInt64(1) shl B);
    end;
    if B > 0 then
      BigShiftRight1(Denominator);
  end;
  Sticky := BigBitLength(Numerator) <> 0;
  while Quotient >= UInt64(1) shl 54 do
  begin
    if (Quotient and 1) <> 0 then
      Sticky := True;
    Quotient := Quotient shr 1;
    Dec(Shift);
  end;
  { The value is Quotient, from 2^53 to below 2^54, times 2^(Exponent - Shift): Mantissa times 2^Exponent. }
  Mantissa := Quotient shr 1;
  Exponent := Exponent - Shift + 1;
  Up := ((Quotient and 1) <> 0) and (Sticky or ((Mantissa and 1) <> 0));
  if Up then
  begin
    Inc(Mantissa);
    if Mantissa = UInt64(1) shl 53 then
    begin
      Mantissa := UInt64(1) shl 52;
      Inc(Exponent);
    end;
  end;
  Result := RealOfBits((UInt64(Exponent + 1075) shl 52) or (Mantissa and $FFFFFFFFFFFFF));
end;

function _TimesPower10(X: Double; N: Integer): Double;
begin
  if N = 0 then
    Result := X
  else if N > 22 then
    Result := TimesPower10(X, N)
  else if N >= 0 then
    Result := X * Power10(N)
  else if N >= -22 then
    Result := X / Power10(-N)
  else
    Result := TimesPower10(X, N);
end;

{ X times or divided by (Down) 10 to the power Power, rounded to a double: by the processor where the power is a double. }
function ScaledStep(X: Double; Power: Integer; Down: Boolean): Double;
begin
  if Power = 0 then
    Result := X
  else if Power <= 22 then
  begin
    if Down then
      Result := X / Power10(Power)
    else
      Result := X * Power10(Power);
  end
  else if Down then
    Result := TimesPower10(X, -Power)
  else
    Result := TimesPower10(X, Power);
end;

{ X, finite and not 0, as Write's digits: its magnitude scaled by 10 to the power of an estimate of its first digit's
  power from its binary exponent E (its bits' exponent less 1023, a subnormal's -1023), (E * 1233) div 4096 rounded
  down, in up to three steps (10^(K mod 32), 10^(32 (K div 32 mod 8)), 10^256 for K of the estimate's magnitude), each
  rounded to a double, until the estimate is 0, which it is from 1 to below 16; then times 1E17, rounded to a double.
  Digit[0..Count - 1] are its 18 or 19 digits, Exponent the power of ten of the first. }
procedure RealDigits(X: Double; var Digit: TRealDigits; var Count, Exponent: Integer);
var
  Estimate, K, I: Integer;
  Scaled: UInt64;
begin
  X := Abs(X);
  Exponent := 0;
  repeat
    Estimate := (Integer((PUInt64(@X)^ shr 52) and $7FF) - 1023) * 1233;
    if Estimate >= 0 then
      Estimate := Estimate div 4096
    else
      Estimate := -((4095 - Estimate) div 4096);
    if Estimate = 0 then
      Break;
    K := Abs(Estimate);
    X := ScaledStep(X, K mod 32, Estimate > 0);
    X := ScaledStep(X, 32 * (K div 32 mod 8), Estimate > 0);
    X := ScaledStep(X, 256 * (K div 256), Estimate > 0);
    Inc(Exponent, Estimate);
  until False;
  Scaled := UInt64(Trunc(X * 1E17));
  Count := DigitCount(Scaled);
  for I := Count - 1 downto 0 do
  begin
    Digit[I] := Byte(Scaled mod 10);
    Scaled := Scaled div 10;
  end;
  Exponent := Exponent + Count - 18;
end;

{ Digit[0..Kept - 1] rounded by Digit[Kept], a half up; a carry past the first makes it 1 and Exponent one more. The
  digits kept: Kept, or 1 where a carry made one of none. }
function RoundDigits(var Digit: TRealDigits; Kept: Integer; var Exponent: Integer): Integer;
var
  I: Integer;
begin
  Result := Kept;
  if Digit[Kept] < 5 then
    Exit;
  I := Kept - 1;
  while (I >= 0) and (Digit[I] = 9) do
  begin
    Digit[I] := 0;
    Dec(I);
  end;
  if I >= 0 then
    Inc(Digit[I])
  else
  begin
    Digit[0] := 1;
    Inc(Exponent);
    if Result = 0 then
      Result := 1;
  end;
end;

{ -d.ddddE+dddd, or a space for the sign of a number not below zero (-0.0's too): Shown digits after the point, at
  most 17, the digits asked for rounded a half up from RealDigits' (those of 19 digits not rounded where 19 or more are
  asked for), right-aligned in Width. }
procedure WriteScientific(Value: Double; Width, Shown: Integer);
var
  Digit: TRealDigits;
  Count, Exponent, Kept, I: Integer;
begin
  Kept := Shown + 1;
  Count := 0;
  Exponent := 0;
  if Value <> 0 then
  begin
    RealDigits(Value, Digit, Count, Exponent);
    if Kept < Count then
      Count := RoundDigits(Digit, Kept, Exponent);
  end;
  if Kept > 18 then
    Kept := 18;
  WriteSpaces(Width - (Kept + 8));
  if Value < 0 then
    WriteByte(Ord('-'))
  else
    WriteByte(32);
  for I := 0 to Kept - 1 do
  begin
    if I = 1 then
      WriteByte(Ord('.'));
    if I < Count then
      WriteByte(48 + Digit[I])
    else
      WriteByte(48);
  end;
  WriteByte(Ord('E'));
  if Exponent < 0 then
    WriteByte(Ord('-'))
  else
    WriteByte(Ord('+'));
  WriteDigits(Abs(Exponent), 4);
end;

{ -ddd.dd: Decimals digits after the point, right-aligned in Width; the sign of any negative value, one that rounds to
  0 too (-0.0000001:0:4 is -0.0000, as dcc64's), but none for -0.0. RealDigits'
  digits of 19 are first rounded to 18, keeping the 19th, which rounds them again where the value's 18th digit is the
  last asked for, as dcc64's do; then rounded a half up at the last digit asked for; those beyond the 18th zeros. }
procedure WriteFixed(Value: Double; Width, Decimals: Integer);
var
  Digit: TRealDigits;
  Count, Exponent, Kept, Total, Field, Position, I: Integer;
  Negative: Boolean;
begin
  Count := 0;
  Exponent := 0;
  if Value <> 0 then
  begin
    RealDigits(Value, Digit, Count, Exponent);
    if Count = 19 then
      RoundDigits(Digit, 18, Exponent);
    Kept := Exponent + 1 + Decimals;
    if Kept < 0 then
      Count := 0
    else if Kept < Count then
      Count := RoundDigits(Digit, Kept, Exponent);
    if Count > 18 then
      Count := 18;
  end;
  Negative := Value < 0;
  if Exponent < 0 then
    Total := 1
  else
    Total := Exponent + 1;
  Field := Total;
  if Decimals > 0 then
    Inc(Field, Decimals + 1);
  if Negative then
    Inc(Field);
  WriteSpaces(Width - Field);
  if Negative then
    WriteByte(Ord('-'));
  for Position := Total - 1 downto -Decimals do
  begin
    if Position = -1 then
      WriteByte(Ord('.'));
    I := Exponent - Position;
    if (I >= 0) and (I < Count) then
      WriteByte(48 + Digit[I])
    else
      WriteByte(48);
  end;
end;

{ Delphi's Write of a real, as dcc64 37.0 writes it: scientific notation in Width (23 where the program gives none, which
  the compiler passes), with Width - 9 digits after the point (at least 1, at most 17, the field padded beyond them), a
  negative Width as 0; fixed notation with Decimals, from 2^-116 to 2^119 and 0, scientific beyond them. NaN and the
  infinities as Nan, +Inf and -Inf, right-aligned in the width. }
{ EIntOverflow raised in the middle of a Write (_WriteReal): what is written after it goes no longer to the file or to
  Str's string the Write was writing to. }
procedure WriteOverflow;
begin
  WriteTarget := nil;
  StrCollecting := False;
  Error(reIntOverflow);
end;

procedure _WriteReal(Value: Double; Width, Decimals: Integer);
var
  Shown: Integer;
  Magnitude: UInt64;
begin
  if Value - Value <> 0 then
  begin
    { The width less the text's length checked as an integer's subtraction, EIntOverflow (runtime error 215 without
      SysUtils) where it is below Low(Integer), as dcc64 37.0's. }
    if Value <> Value then
    begin
      if Width < Low(Integer) + 3 then
        WriteOverflow;
      _WriteString('Nan', Width);
    end
    else
    begin
      if Width < Low(Integer) + 4 then
        WriteOverflow;
      if Value > 0 then
        _WriteString('+Inf', Width)
      else
        _WriteString('-Inf', Width);
    end;
    Exit;
  end;
  Magnitude := PUInt64(@Value)^ and $7FFFFFFFFFFFFFFF;
  if (Decimals >= 0) and ((Magnitude = 0) or (Magnitude >= $38B0000000000000) and (Magnitude <= $4760000000000000)) then
    WriteFixed(Value, Width, Decimals)
  else
  begin
    { One digit after the point for a width below 10, Low(Integer)'s too, whose spaces Width - 10 then wraps to about
      2^31, as dcc64 37.0's. }
    if Width < 10 then
      Shown := 1
    else
      Shown := Width - 9;
    WriteScientific(Value, Width, Shown);
  end;
end;

{ Delphi's Write of a Currency or a Comp, of Value, its units times 10^Scale (4 for a Currency's ten-thousandths, 0 for
  a Comp), as dcc64 37.0 writes them: their exact digits; in fixed notation with Decimals those after the point cut, not
  rounded, the sign kept for a value they make 0, zeros beyond Scale; in scientific notation in Width (23 where the
  program gives none, which the compiler passes) with Width - 9 digits after the point (at least 1, as many as asked
  for), rounded a half to the even digit. }
procedure WriteExact(Value: Int64; Scale, Width, Decimals: Integer);
var
  Digit: TRealDigits;
  Magnitude, Whole, Unity, Divisor: UInt64;
  Count, Exponent, Kept, Field, I: Integer;
  Negative, Even: Boolean;
begin
  Negative := Value < 0;
  if Negative then
    Magnitude := UInt64(-(Value + 1)) + 1
  else
    Magnitude := Value;
  if Decimals >= 0 then
  begin
    Unity := 1;
    for I := 1 to Scale do
      Unity := Unity * 10;
    Whole := Magnitude div Unity;
    Field := DigitCount(Whole);
    if Decimals > 0 then
      Inc(Field, Decimals + 1);
    if Negative then
      Inc(Field);
    { A width whose spaces would wrap past Low(Integer) ends the process as dcc64 37.0's program ends there, which no
      handler sees: nothing more written, the buffers not written out, Windows' code of an access violation. }
    if Width < Low(Integer) + Field then
      _Terminate(Integer($C0000005));
    WriteSpaces(Width - Field);
    if Negative then
      WriteByte(Ord('-'));
    WriteDigits(Whole, DigitCount(Whole));
    if Decimals > 0 then
      WriteByte(Ord('.'));
    Divisor := Unity div 10;
    for I := 1 to Decimals do
    begin
      if Divisor > 0 then
        WriteByte(48 + Magnitude mod Unity div Divisor mod 10)
      else
        WriteByte(48);
      Divisor := Divisor div 10;
    end;
    Exit;
  end;
  { Two digits for a width below 10, Low(Integer)'s too, whose spaces Width - 10 then wraps to about 2^31, as dcc64
    37.0's. }
  if Width < 10 then
    Kept := 2
  else
    Kept := Width - 8;
  Count := 0;
  Exponent := 0;
  if Magnitude <> 0 then
  begin
    Count := DigitCount(Magnitude);
    Exponent := Count - 1 - Scale;
    for I := Count - 1 downto 0 do
    begin
      Digit[I] := Byte(Magnitude mod 10);
      Magnitude := Magnitude div 10;
    end;
    if Kept < Count then
    begin
      { A half to the even digit: down where the last kept is even and only zeros follow the 5. }
      Even := (Digit[Kept] = 5) and not Odd(Digit[Kept - 1]);
      for I := Kept + 1 to Count - 1 do
        if Digit[I] <> 0 then
          Even := False;
      if Even then
        Count := Kept
      else
        Count := RoundDigits(Digit, Kept, Exponent);
    end;
  end;
  WriteSpaces(Width - (Kept + 8));
  if Negative then
    WriteByte(Ord('-'))
  else
    WriteByte(32);
  for I := 0 to Kept - 1 do
  begin
    if I = 1 then
      WriteByte(Ord('.'));
    if I < Count then
      WriteByte(48 + Digit[I])
    else
      WriteByte(48);
  end;
  WriteByte(Ord('E'));
  if Exponent < 0 then
    WriteByte(Ord('-'))
  else
    WriteByte(Ord('+'));
  WriteDigits(Abs(Exponent), 4);
end;

{ Delphi's Write of a Currency, of Value, its ten-thousandths: its exact digits (WriteExact). }
procedure _WriteCurrency(Value: Int64; Width, Decimals: Integer);
begin
  WriteExact(Value, 4, Width, Decimals);
end;

{ Delphi's Write of a Comp, of Value, its Int64: its exact digits (WriteExact), as dcc64 37.0 writes them, not its
  Double's. }
procedure _WriteComp(Value: Int64; Width, Decimals: Integer);
begin
  WriteExact(Value, 0, Width, Decimals);
end;

{ Round: to the nearest integer, a half to the even one. }
function _Round(X: Double): Int64;
var
  Fraction: Double;
begin
  { Trunc gives Low(Int64) beyond Int64's range, for NaN and for an infinity, and so does Round, as Delphi's; of a real
    within the range only -2^63 itself, which needs no rounding (TO-DO-PAS "Native Pascal: Trunc and Round of a Real Beyond
    Int64, NaN or Infinity"). }
  Result := Trunc(X);
  if Result = Low(Int64) then
    Exit;
  Fraction := X - Result;
  if (Fraction > 0.5) or (Fraction = 0.5) and Odd(Result) then
    Inc(Result)
  else if (Fraction < -0.5) or (Fraction = -0.5) and Odd(Result) then
    Dec(Result);
end;

{ ExitCode set, the program finalized, then Output and ErrOutput written out and the process ended with ExitCode, which a
  finalization section may change, as Delphi's Halt does. }
procedure _Halt(Code: Integer);
begin
  ExitCode := Code;
  _WriteFlush;
  _Finalize;
  _WriteFlush;
  FlushStandard;
  ExitProcess(ExitCode);
end;

{$IFDEF POSIX}
function TerminateProcess(Process: Pointer; Code: Cardinal): LongBool;
begin
  _posix_exit(Integer(Code));
  Result := True;
end;

function GetCurrentProcess: Pointer;
begin
  Result := Pointer(-1);
end;
{$ELSE}
function TerminateProcess(Process: Pointer; Code: Cardinal): LongBool; stdcall; external 'kernel32.dll' name 'TerminateProcess';
function GetCurrentProcess: Pointer; stdcall; external 'kernel32.dll' name 'GetCurrentProcess';
{$ENDIF}

procedure _Terminate(Code: Integer);
begin
  TerminateProcess(GetCurrentProcess, Cardinal(Code));
end;

var
  { The object of a crash and Windows' code for it (_Crash). }
  CrashObject: TObject;
  CrashCode: Integer;

procedure _Crash(E: TObject; Code: Integer);
begin
  CrashObject := E;
  CrashCode := Code;
end;

function _Crashed(E: TObject): Boolean;
begin
  Result := (E <> nil) and (E = CrashObject);
end;

procedure _DllNotify(Reason: Integer);
begin
  if Assigned(DllProcEx) then
    DllProcEx(Reason, nil)
  else if Assigned(DllProc) then
    DllProc(Reason);
end;

procedure _AbstractError;
begin
  if Assigned(_AbstractErrorProc) then
    _AbstractErrorProc;
  WriteRuntimeError(210);
  _Halt(210);
end;

procedure _StrStart;
begin
  StrCollecting := True;
  StrCollected := '';
end;

function _StrEnd: string;
begin
  StrCollecting := False;
  Result := StrCollected;
  StrCollected := '';
end;

{ A hexadecimal digit's value, -1 for another character. }
function HexDigitValue(C: Char): Integer;
begin
  case C of
    '0'..'9': Result := Ord(C) - Ord('0');
    'A'..'F': Result := Ord(C) - Ord('A') + 10;
    'a'..'f': Result := Ord(C) - Ord('a') + 10;
  else
    Result := -1;
  end;
end;

{ Whether Val's text has ended at I: past S's end, or at a #0, where dcc64 37.0's Val stops. }
function ValEnded(const S: string; I: Integer): Boolean;
begin
  Result := (I > Length(S)) or (S[I] = #0);
end;

{ The start of Val's integer: S's leading spaces skipped, its sign (Negative) and a hexadecimal prefix ($, x, X, 0x or
  0X: Hex); I then at its first digit. }
procedure ValIntegerStart(const S: string; var I: Integer; var Negative, Hex: Boolean);
begin
  Negative := False;
  Hex := False;
  I := 1;
  while (I <= Length(S)) and (S[I] = ' ') do
    Inc(I);
  if (I <= Length(S)) and ((S[I] = '-') or (S[I] = '+')) then
  begin
    Negative := S[I] = '-';
    Inc(I);
  end;
  if (I <= Length(S)) and ((S[I] = '$') or (S[I] = 'x') or (S[I] = 'X')) then
  begin
    Hex := True;
    Inc(I);
  end
  else if (I < Length(S)) and (S[I] = '0') and ((S[I + 1] = 'x') or (S[I + 1] = 'X')) then
  begin
    Hex := True;
    Inc(I, 2);
  end;
end;

{ Val's integer, as dcc64 37.0 reads one (TO-DO-PAS "Native Pascal: Val's Value After an Error"), in 32 bits, or 64
  where Wide: before each digit, an error where the number has more than its bits less 4 (hexadecimal) or is above a
  tenth of its type's greatest value (decimal); after a decimal digit, an error where it is beyond the type's greatest
  value (its lowest's magnitude, after a minus sign); Code the position of the digit in error, of a character after the
  digits, or one past them where there are none; the bits read before the error, negated after a minus sign. }
function _ValInteger(const S: string; var Code: Integer; Wide: Boolean): Int64;
var
  I, Digit, Count: Integer;
  Negative, Hex: Boolean;
  Value, HexLimit, DecimalLimit, Lowest: UInt64;
begin
  if Wide then
  begin
    HexLimit := $0FFFFFFFFFFFFFFF;
    DecimalLimit := 922337203685477580;
    Lowest := $8000000000000000;
  end
  else
  begin
    HexLimit := $0FFFFFFF;
    DecimalLimit := 214748364;
    Lowest := $80000000;
  end;
  ValIntegerStart(S, I, Negative, Hex);
  Value := 0;
  Count := 0;
  Code := 0;
  while not ValEnded(S, I) do
  begin
    Digit := HexDigitValue(S[I]);
    if (Digit < 0) or not Hex and (Digit > 9) then
      Break;
    if Hex then
    begin
      if Value > HexLimit then
      begin
        Code := I;
        Break;
      end;
      Value := Value shl 4 or UInt64(Digit);
    end
    else
    begin
      if Value > DecimalLimit then
      begin
        Code := I;
        Break;
      end;
      Value := Value * 10 + UInt64(Digit);
      if (Value >= Lowest) and not (Negative and (Value = Lowest)) then
      begin
        Code := I;
        Break;
      end;
    end;
    Inc(Count);
    Inc(I);
  end;
  if (Code = 0) and (not ValEnded(S, I) or (Count = 0)) then
    Code := I;
  if Wide then
    Result := Int64(Value)
  else
    Result := Integer(Cardinal(Value));
  if Negative then
    Result := Int64(not UInt64(Result) + 1);
end;

{ Val's UInt64, as dcc64 37.0 reads one: before each digit, an error where the number has more than 60 bits
  (hexadecimal), or where the digit would take it beyond High(UInt64) (decimal); after a minus sign, an error at its
  first digit other than 0, the value 0. }
function _ValUnsigned(const S: string; var Code: Integer): UInt64;
var
  I, Digit, Count: Integer;
  Negative, Hex: Boolean;
begin
  ValIntegerStart(S, I, Negative, Hex);
  Result := 0;
  Count := 0;
  Code := 0;
  while not ValEnded(S, I) do
  begin
    Digit := HexDigitValue(S[I]);
    if (Digit < 0) or not Hex and (Digit > 9) then
      Break;
    if Negative and (Digit <> 0) or Hex and (Result > $0FFFFFFFFFFFFFFF)
      or not Hex and ((Result > 1844674407370955161) or (Result = 1844674407370955161) and (Digit > 5)) then
    begin
      Code := I;
      Break;
    end;
    if Hex then
      Result := Result shl 4 or UInt64(Digit)
    else
      Result := Result * 10 + UInt64(Digit);
    Inc(Count);
    Inc(I);
  end;
  if (Code = 0) and (not ValEnded(S, I) or (Count = 0)) then
    Code := I;
end;

{ Val's real, as dcc64 37.0 reads one (TO-DO-PAS "Native Pascal: Val's Value After an Error"): digits, a point and
  digits, and an exponent, each of them optional ('.' and 'e5' are 0); an error where an exponent has no digits, at a
  character after the number, or where nothing follows the sign; the value read before the error (an exponent without
  digits not applied). }
function _ValReal(const S: string; var Code: Integer): Double;
var
  I, Start, Power: Integer;
  Negative, NegativePower: Boolean;
  Digits: _TDigits;
begin
  I := 1;
  while (I <= Length(S)) and (S[I] = ' ') do
    Inc(I);
  Negative := False;
  if (I <= Length(S)) and ((S[I] = '-') or (S[I] = '+')) then
  begin
    Negative := S[I] = '-';
    Inc(I);
  end;
  Start := I;
  Code := 0;
  _StartDigits(Digits);
  while (I <= Length(S)) and (S[I] >= '0') and (S[I] <= '9') do
  begin
    _AddDigit(Digits, Ord(S[I]) - Ord('0'), False);
    Inc(I);
  end;
  if (I <= Length(S)) and (S[I] = '.') then
  begin
    Inc(I);
    while (I <= Length(S)) and (S[I] >= '0') and (S[I] <= '9') do
    begin
      _AddDigit(Digits, Ord(S[I]) - Ord('0'), True);
      Inc(I);
    end;
  end;
  if (I <= Length(S)) and ((S[I] = 'E') or (S[I] = 'e')) then
  begin
    Inc(I);
    NegativePower := False;
    if (I <= Length(S)) and ((S[I] = '-') or (S[I] = '+')) then
    begin
      NegativePower := S[I] = '-';
      Inc(I);
    end;
    if (I > Length(S)) or (S[I] < '0') or (S[I] > '9') then
      Code := I
    else
    begin
      Power := 0;
      while (I <= Length(S)) and (S[I] >= '0') and (S[I] <= '9') do
      begin
        if Power < 100000 then
          Power := Power * 10 + Ord(S[I]) - Ord('0');
        Inc(I);
      end;
      if NegativePower then
        Power := -Power;
      Digits.Exponent := Digits.Exponent + Power;
    end;
  end;
  if (Code = 0) and (not ValEnded(S, I) or (I = Start)) then
    Code := I;
  Result := _DigitsToReal(Digits);
  if Negative then
    Result := -Result;
end;

{ An Int64's magnitude, Low(Int64)'s included. }
function _Magnitude(A: Int64): UInt64;
begin
  if A < 0 then
    Result := UInt64(-(A + 1)) + 1
  else
    Result := UInt64(A);
end;

{ The magnitude's 128-bit product in four 32-bit parts, divided by 10000 part by part from the highest; Overflow where
  the rounded product is beyond an Int64, which the result then wraps. }
function CurrProduct(A, B: Int64; var Overflow: Boolean): Int64;
var
  X, Y, LowLow, HighLow, LowHigh, HighHigh, Cross, Upper, Lower, Rest, Part, Quotient, Limit: UInt64;
  Parts: array[0..3] of UInt64;
  I: Integer;
begin
  Overflow := False;
  X := _Magnitude(A);
  Y := _Magnitude(B);
  LowLow := (X and $FFFFFFFF) * (Y and $FFFFFFFF);
  HighLow := (X shr 32) * (Y and $FFFFFFFF);
  LowHigh := (X and $FFFFFFFF) * (Y shr 32);
  HighHigh := (X shr 32) * (Y shr 32);
  Cross := (LowLow shr 32) + (HighLow and $FFFFFFFF) + LowHigh;
  Upper := (HighLow shr 32) + (Cross shr 32) + HighHigh;
  Lower := (Cross shl 32) or (LowLow and $FFFFFFFF);
  Parts[0] := Upper shr 32;
  Parts[1] := Upper and $FFFFFFFF;
  Parts[2] := Lower shr 32;
  Parts[3] := Lower and $FFFFFFFF;
  Rest := 0;
  Quotient := 0;
  for I := 0 to 3 do
  begin
    Part := (Rest shl 32) or Parts[I];
    if Quotient shr 32 <> 0 then
      Overflow := True;
    Quotient := (Quotient shl 32) or (Part div 10000);
    Rest := Part mod 10000;
  end;
  if (Rest > 5000) or (Rest = 5000) and Odd(Quotient) then
  begin
    Inc(Quotient);
    if Quotient = 0 then
      Overflow := True;
  end;
  Limit := UInt64(1) shl 63;
  if (A < 0) = (B < 0) then
    Dec(Limit);
  if Quotient > Limit then
    Overflow := True;
  if (A < 0) <> (B < 0) then
    Quotient := not Quotient + 1;
  Result := Int64(Quotient);
end;

function _CurrMul(A, B: Int64): Int64;
var
  Overflow: Boolean;
begin
  Result := CurrProduct(A, B, Overflow);
end;

{ Low(Int64) divided by -1: the failure of an integer division whose quotient is beyond an Int64, the processor's, as
  dcc64 37.0's calls fail where a Currency product or an integer's quotient by a Currency is beyond one (EIntOverflow
  with SysUtils, the program's end without it). }
function QuotientOverflow: Int64;
var
  Least, Divisor: Int64;
begin
  Least := -9223372036854775807 - 1;
  Divisor := -1;
  Result := Least div Divisor;
end;

function _CurrMulChecked(A, B: Int64): Int64;
var
  Overflow: Boolean;
begin
  Result := CurrProduct(A, B, Overflow);
  if Overflow then
    Result := QuotientOverflow;
end;

function _ScaledDiv(A, B: Int64; Scale: Integer): Double;
begin
  if B = 0 then
    Error(reZeroDivide);
  Result := A / B;
  if Scale > 0 then
    Result := Result * 10000
  else if Scale < 0 then
    Result := Result / 10000;
end;

{ A by B, B of 0 an integer division by 0, as the processor's (EDivByZero with SysUtils, the program's end without it). }
function _IntCurrDiv(A, B: Int64): Int64;
var
  X, D, Hi, Lo, LowPart, HighPart, Q, R, Limit: UInt64;
  Carry: Boolean;
  I: Integer;
begin
  if B = 0 then
    Exit(A div B);
  X := _Magnitude(A);
  D := _Magnitude(B);
  { X times 10^8, A's ten-thousandths times 10000, in 128 bits. }
  LowPart := (X and $FFFFFFFF) * 100000000;
  HighPart := (X shr 32) * 100000000;
  Lo := LowPart + (HighPart shl 32);
  Hi := HighPart shr 32;
  if Lo < LowPart then
    Inc(Hi);
  if Hi >= D then
    Exit(QuotientOverflow);
  { The 128 bits divided by D a bit at a time. }
  Q := 0;
  R := 0;
  for I := 127 downto 0 do
  begin
    Carry := R shr 63 <> 0;
    if I >= 64 then
      R := (R shl 1) or ((Hi shr (I - 64)) and 1)
    else
      R := (R shl 1) or ((Lo shr I) and 1);
    Q := Q shl 1;
    if Carry or (R >= D) then
    begin
      R := R - D;
      Q := Q or 1;
    end;
  end;
  Limit := UInt64(1) shl 63;
  if (A < 0) = (B < 0) then
    Dec(Limit);
  if (B > 0) and ((R > D - R) or (R = D - R) and Odd(Q)) then
  begin
    if Q >= Limit then
      Exit(QuotientOverflow);
    Inc(Q);
  end;
  if Q > Limit then
    Exit(QuotientOverflow);
  if (A < 0) <> (B < 0) then
    Q := not Q + 1;
  Result := Int64(Q);
end;

function _RangeFill(Elements: PByte; Size, Index: Integer; Low, High: Int64): Integer;
var
  Value: Int64;
  Place: PByte;
  I: Integer;
begin
  Result := Index;
  if Low > High then
    Exit;
  Value := Low;
  while True do
  begin
    Place := Elements + Result * Size;
    for I := 0 to Size - 1 do
      Place[I] := Byte(Value shr (8 * I));
    Inc(Result);
    if Value = High then
      Break;
    Inc(Value);
  end;
end;

function _CurrRound(A: Int64): Int64;
var
  Rest: Int64;
begin
  Result := A div 10000;
  Rest := A mod 10000;
  if Rest < 0 then
    Rest := -Rest;
  if (Rest > 5000) or (Rest = 5000) and Odd(Result) then
    if A < 0 then
      Dec(Result)
    else
      Inc(Result);
end;

{ S read as _ValReal reads a real, its double in ten-thousandths: times 10000, rounded as Round rounds it, a half to the
  even integer, Low(Int64) beyond an Int64's range, as dcc64 37.0's Val of a Currency gives it (TO-DO-PAS "Native
  Pascal: Val's Value After an Error": '0.00015' 0.0001, '1E15' and '922337203685477.5807' the lowest Currency). }
function _ValCurrency(const S: string; var Code: Integer): Int64;
begin
  Result := Round(_ValReal(S, Code) * 10000.0);
end;

procedure _IntfCastError;
begin
  WriteRuntimeError(228);
  _Halt(228);
end;

type
  { A class no object is of: what _AsClass casts an object to where it must fail, so that the failure is the compiler's
    own of a class typecast. }
  _TNoInstance = class(TObject);

function _IsClass(Instance: TObject; AClass: TClass): Boolean;
begin
  Result := (Instance <> nil) and Instance.InheritsFrom(AClass);
end;

function _AsClass(Instance: TObject; AClass: TClass): TObject;
begin
  if (Instance <> nil) and not Instance.InheritsFrom(AClass) then
    Result := Instance as _TNoInstance
  else
    Result := Instance;
end;

procedure _CheckSafeCall(ErrorCode: HRESULT);
begin
  if ErrorCode < 0 then
    _SafeCallError(ErrorCode);
end;

procedure _SafeCallError(ErrorCode: HRESULT);
begin
  if Assigned(SafeCallErrorProc) then
    SafeCallErrorProc(ErrorCode, nil);
  if Assigned(_SafeCallErrorProc) then
    _SafeCallErrorProc(ErrorCode);
  WriteRuntimeError(229);
  _Halt(229);
end;

procedure _RunError(Code: Integer);
begin
  WriteRuntimeError(Code);
  _Halt(Code);
end;

const
  { Each TRuntimeError's runtime error, as dcc64 37.0's programs end with it without SysUtils. }
  RuntimeErrorCodes: array[TRuntimeError] of Byte = (0, 203, 204, 200, 201, 215, 207, 200, 205, 206, 219, 216, 218, 217, 202,
    220, 221, 222, 223, 224, 225, 227, 0, 228, 229, 235, 236, 237, 238);

procedure Error(errorCode: TRuntimeError);
var
  Kind: Integer;
begin
  Kind := Ord(errorCode) and $7F;
  if Assigned(_ErrorProc) then
    _ErrorProc(Kind);
  if Kind <= Ord(High(TRuntimeError)) then
    _RunError(RuntimeErrorCodes[TRuntimeError(Kind)])
  else
    _RunError(Kind);
end;

type
  { A dynamic array's place, of any element type: the platform counts every array alike, its descriptor releasing its
    elements (Documents/architecture/strings-and-lifetime-v1-draft.md, section 7). }
  _PBytes = ^_TBytes;

{ The element I of an array at P, of Size bytes each. }
function ElementAt(P: Pointer; I: NativeUInt; Size: Integer): Pointer;
begin
  Result := Pointer(NativeUInt(P) + I * NativeUInt(Size));
end;

{ The kind of a type whose elements CopyArray, InitializeArray and FinalizeArray take, as its type information tells it,
  and their size: a record's, a static array's and a managed record's its layout's; reInvalidPtr's error for a type that
  is not managed, and for a static array without a layout (of elements neither records nor managed),
  rePlatformNotImplemented's for a record without one (another language's). }
function ManagedKind(TypeInfo: Pointer; var Size: Integer): TTypeKind;
var
  Info: _PTypeInfo;
begin
  Info := _PTypeInfo(TypeInfo);
  Result := Info^.Kind;
  case Result of
    tkUString, tkLString, tkWString, tkInterface, tkDynArray:
      Size := SizeOf(Pointer);
    tkVariant:
      Size := SizeOf(Variant);
    tkRecord, tkArray, tkMRecord:
      if Info^.TypeData.HasLayout then
        Size := Info^.TypeData.LayoutSize
      else if Result = tkArray then
        Error(reInvalidPtr)
      else
        Error(rePlatformNotImplemented);
  else
    Error(reInvalidPtr);
  end;
end;

{ Whether a kind's elements go by their type information's layout (ManagedKind). }
function LaidOutKind(Kind: TTypeKind): Boolean;
begin
  Result := Kind in [tkRecord, tkArray, tkMRecord];
end;

{ An element made empty where it is managed: its reference released, nil left in its place. }
procedure FinalizeElement(P: Pointer; Kind: TTypeKind);
begin
  case Kind of
    tkUString: PUnicodeString(P)^ := '';
    tkLString: PRawByteString(P)^ := '';
    tkWString: PWideString(P)^ := '';
    tkInterface: PInterface(P)^ := nil;
    tkDynArray: _PBytes(P)^ := nil;
    tkVariant:
      begin
        PVarData(P)^.VRef := nil;
        PVarData(P)^.VInt64 := 0;
        PVarData(P)^.VType := 0;
      end;
  end;
end;

procedure CopyArray(Dest, Source, TypeInfo: Pointer; Count: NativeInt);
var
  Kind: TTypeKind;
  Size: Integer;
  I: NativeInt;
  D, S: Pointer;
  Assigner: _TLayoutCopy;
begin
  if Count <= 0 then
    Exit;
  Kind := ManagedKind(TypeInfo, Size);
  if LaidOutKind(Kind) then
  begin
    { A value holding nothing managed copied as bytes. }
    Assigner := _PTypeInfo(TypeInfo)^.TypeData.LayoutCopy;
    if not Assigned(Assigner) then
      Move(Source^, Dest^, Count * Size)
    else
      for I := 0 to Count - 1 do
        Assigner(ElementAt(Dest, NativeUInt(I), Size), ElementAt(Source, NativeUInt(I), Size));
    Exit;
  end;
  for I := 0 to Count - 1 do
  begin
    D := ElementAt(Dest, NativeUInt(I), Size);
    S := ElementAt(Source, NativeUInt(I), Size);
    case Kind of
      tkUString: PUnicodeString(D)^ := PUnicodeString(S)^;
      tkLString: PRawByteString(D)^ := PRawByteString(S)^;
      tkWString: PWideString(D)^ := PWideString(S)^;
      tkInterface: PInterface(D)^ := PInterface(S)^;
      tkDynArray: _PBytes(D)^ := _PBytes(S)^;
      tkVariant: PVariant(D)^ := PVariant(S)^;
    end;
  end;
end;

procedure InitializeArray(P, TypeInfo: Pointer; ElemCount: NativeUInt);
var
  Kind: TTypeKind;
  Size: Integer;
  I: NativeUInt;
  Starter: _TLayoutPlace;
begin
  if ElemCount = 0 then
    Exit;
  Kind := ManagedKind(TypeInfo, Size);
  if not LaidOutKind(Kind) then
    FillChar(P^, ElemCount * NativeUInt(Size), 0)
  else
  begin
    Starter := _PTypeInfo(TypeInfo)^.TypeData.LayoutInitialize;
    if Assigned(Starter) then
      for I := 0 to ElemCount - 1 do
        Starter(ElementAt(P, I, Size));
  end;
end;

procedure FinalizeArray(P, TypeInfo: Pointer; Count: NativeUInt);
var
  Kind: TTypeKind;
  Size: Integer;
  I: NativeUInt;
  Ender: _TLayoutPlace;
begin
  if Count = 0 then
    Exit;
  Kind := ManagedKind(TypeInfo, Size);
  if not LaidOutKind(Kind) then
  begin
    for I := 0 to Count - 1 do
      FinalizeElement(ElementAt(P, I, Size), Kind);
    Exit;
  end;
  Ender := _PTypeInfo(TypeInfo)^.TypeData.LayoutFinalize;
  if Assigned(Ender) then
    for I := 0 to Count - 1 do
      Ender(ElementAt(P, I, Size));
end;

procedure MoveChars(const Source; var Dest; Length: Integer);
begin
  if Length > 0 then
    Move(Source, Dest, Length * SizeOf(Char));
end;

procedure Mark;
begin
  Error(reInvalidPtr);
end;

procedure Release;
begin
  Error(reInvalidPtr);
end;

function _Real48ToDouble(const Value: Real48): Double;
var
  Bytes: PByte;
  Fraction, Bits: UInt64;
  I: Integer;
begin
  Bytes := PByte(@Value);
  if Bytes^ = 0 then
    Exit(0);
  Fraction := 0;
  for I := 5 downto 1 do
    Fraction := (Fraction shl 8) or PByte(NativeUInt(Bytes) + NativeUInt(I))^;
  Bits := ((Fraction and $8000000000) shl 24) or (UInt64(Bytes^ - 129 + 1023) shl 52) or ((Fraction and $7FFFFFFFFF) shl 13);
  Result := PDouble(@Bits)^;
end;

{ A value below Real48's range keeps its sign and its rounded fraction with the exponent's byte 0, which reads as 0, as
  dcc64 37.0 writes it: -0 and a minus sign read alone give 0 with the sign bit set (TO-DO-PAS "Native Pascal: A Real48
  Read From a Minus Sign Alone, as dcc64"). }
function _DoubleToReal48(Value: Double): Real48;
var
  Made: Real48;
  Bytes: PByte;
  Bits, Fraction, Rest: UInt64;
  Exponent, I: Integer;
begin
  Bits := PUInt64(@Value)^;
  Bytes := PByte(@Made);
  Exponent := Integer((Bits shr 52) and $7FF);
  if Exponent = $7FF then
  begin
    if Assigned(_OverflowErrorProc) then
      _OverflowErrorProc;
    _RunError(205);
  end;
  Fraction := (Bits and $FFFFFFFFFFFFF) shr 13;
  Rest := Bits and $1FFF;
  if (Rest > $1000) or ((Rest = $1000) and (Fraction and 1 = 1)) then
    Inc(Fraction);
  if Fraction = $8000000000 then
  begin
    Fraction := 0;
    Inc(Exponent);
  end;
  Exponent := Exponent - 1023 + 129;
  if Exponent > 255 then
  begin
    if Assigned(_OverflowErrorProc) then
      _OverflowErrorProc;
    _RunError(205);
  end;
  if Exponent < 0 then
    Exponent := 0;
  Bytes^ := Exponent;
  Fraction := Fraction or ((Bits shr 63) shl 39);
  for I := 1 to 5 do
  begin
    PByte(NativeUInt(Bytes) + NativeUInt(I))^ := Byte(Fraction and $FF);
    Fraction := Fraction shr 8;
  end;
  Result := Made;
end;

{ [Weak] references: each place and its object, in the order they were set, the last moved into a removed one's index;
  threads change them under WeakLock, a system lock (TO-DO-PAS "Native Pascal: Threads"). }
var
  _WeakSlots: array of _PObject;
  _WeakObjects: array of TObject;
  WeakLock: Pointer;

{$IFDEF POSIX}
procedure AcquireSRWLockExclusive(Lock: Pointer);
begin
  _posix_unfair_lock(PInteger(Lock));
end;

procedure ReleaseSRWLockExclusive(Lock: Pointer);
begin
  _posix_unfair_unlock(PInteger(Lock));
end;
{$ELSE}
procedure AcquireSRWLockExclusive(Lock: Pointer); stdcall; external 'kernel32.dll' name 'AcquireSRWLockExclusive';
procedure ReleaseSRWLockExclusive(Lock: Pointer); stdcall; external 'kernel32.dll' name 'ReleaseSRWLockExclusive';
{$ENDIF}

procedure _WeakRemove(I: Integer);
begin
  Dec(_WeakCount);
  _WeakSlots[I] := _WeakSlots[_WeakCount];
  _WeakObjects[I] := _WeakObjects[_WeakCount];
end;

procedure _WeakAssign(Slot: _PObject; Obj: TObject);
var
  I: Integer;
begin
  AcquireSRWLockExclusive(@WeakLock);
  I := 0;
  while (I < _WeakCount) and (_WeakSlots[I] <> Slot) do
    Inc(I);
  if I < _WeakCount then
    _WeakRemove(I);
  Slot^ := Obj;
  if Obj <> nil then
  begin
    if _WeakCount = Length(_WeakSlots) then
    begin
      SetLength(_WeakSlots, 2 * _WeakCount + 8);
      SetLength(_WeakObjects, 2 * _WeakCount + 8);
    end;
    _WeakSlots[_WeakCount] := Slot;
    _WeakObjects[_WeakCount] := Obj;
    Inc(_WeakCount);
  end;
  ReleaseSRWLockExclusive(@WeakLock);
end;

procedure _WeakClear(Obj: TObject);
var
  I: Integer;
begin
  { Every object freed comes here (TObject's FreeInstance and CleanupInstance): none to look for where no [Weak] reference
    is held. }
  if _WeakCount = 0 then
    Exit;
  AcquireSRWLockExclusive(@WeakLock);
  I := 0;
  while I < _WeakCount do
    if _WeakObjects[I] = Obj then
    begin
      _WeakSlots[I]^ := nil;
      _WeakRemove(I);
    end
    else
      Inc(I);
  ReleaseSRWLockExclusive(@WeakLock);
end;

{ Method references as IInterfaces (_IntfFromRef): each delegate an interface refers to and the object that holds it,
  counted, in _RefHolders, the last moved into a removed one's index; threads find and remove them under RefHolderLock, a
  system lock, under which an object's count comes to 0, so that _IntfFromRef never gives one being destroyed. }
var
  _RefHolders: array of _TRefHolder;
  _RefHolderCount: Integer;
  RefHolderLock: Pointer;

{ The object taken out of _RefHolders as its count comes to 0, and destroyed once the lock is let go, since the reference
  it releases may release others. }
function _TRefHolder._Release: Integer;
var
  Last: _TRefHolder;
begin
  AcquireSRWLockExclusive(@RefHolderLock);
  Result := AtomicDecrement(FRefCount);
  if Result = 0 then
  begin
    Dec(_RefHolderCount);
    Last := _RefHolders[_RefHolderCount];
    _RefHolders[Index] := Last;
    Last.Index := Index;
    _RefHolders[_RefHolderCount] := nil;
  end;
  ReleaseSRWLockExclusive(@RefHolderLock);
  if Result = 0 then
    Destroy;
end;

function _IntfFromRef(Reference: Pointer): IInterface;
begin
  Result := _IntfFromRefOf(Reference, _TRefHolder);
end;

function _IntfFromRefOf(Reference: Pointer; Holder: _TRefHolderClass): IInterface;
var
  I: Integer;
  Held: _TRefHolder;
begin
  Result := nil;
  if Reference = nil then
    Exit;
  AcquireSRWLockExclusive(@RefHolderLock);
  I := 0;
  while (I < _RefHolderCount) and (_RefHolders[I].Key <> Reference) do
    Inc(I);
  if I < _RefHolderCount then
    Held := _RefHolders[I]
  else
  begin
    Held := Holder.Create;
    Held.Key := Reference;
    Held.Reference := _TRefHeld(Reference);
    if _RefHolderCount = Length(_RefHolders) then
      SetLength(_RefHolders, 2 * _RefHolderCount + 8);
    Held.Index := _RefHolderCount;
    _RefHolders[_RefHolderCount] := Held;
    Inc(_RefHolderCount);
  end;
  { Counted under the lock, so that no _Release takes the object away meanwhile. }
  Result := Held;
  ReleaseSRWLockExclusive(@RefHolderLock);
end;

function _RefFromIntf(const Intf: IInterface): Pointer;
var
  Obj: TObject;
begin
  Result := nil;
  if Intf = nil then
    Exit;
  Obj := Intf as TObject;
  if Obj is _TRefHolder then
    Result := _TRefHolder(Obj).Key;
end;

{ Exceptions (TO-DO-PAS "Native Pascal: Exceptions"; "Native Pascal: ExceptAddr and ExceptObject in a finally an Exception
  Passes Through"). }

type
  { An exception raised or being handled: its object, its address, whether a handler handles it, and whether the program
    acquired it, which its handler then does not free and ExceptObject does not give. }
  TRaisedException = record
    Raised: TObject;
    Address: Pointer;
    Handled: Boolean;
    Kept: Boolean;
  end;

threadvar
  { The exceptions raised or being handled, the latest last, and how many. }
  RaiseList: array[0..63] of TRaisedException;
  RaiseCount: Integer;

{ E recorded, raised or handled. Where every place is taken, the oldest is dropped: a handler nested deeper than that
  loses the outermost's, as does one that another language's code handled, which is never taken out. }
procedure RecordRaised(E: TObject; Address: Pointer; Handled, Kept: Boolean);
var
  I: Integer;
begin
  if RaiseCount > High(RaiseList) then
  begin
    for I := 1 to High(RaiseList) do
      RaiseList[I - 1] := RaiseList[I];
    RaiseCount := High(RaiseList);
  end;
  RaiseList[RaiseCount].Raised := E;
  RaiseList[RaiseCount].Address := Address;
  RaiseList[RaiseCount].Handled := Handled;
  RaiseList[RaiseCount].Kept := Kept;
  Inc(RaiseCount);
end;

{ Where E is last recorded, handled or raised; -1 where it is not. }
function RaisedAt(E: TObject; Handled: Boolean): Integer;
var
  I: Integer;
begin
  for I := RaiseCount - 1 downto 0 do
    if (RaiseList[I].Raised = E) and (RaiseList[I].Handled = Handled) then
      Exit(I);
  Result := -1;
end;

function ExceptObject: TObject;
begin
  Result := nil;
  if RaiseCount > 0 then
    if not RaiseList[RaiseCount - 1].Kept then
      Result := RaiseList[RaiseCount - 1].Raised;
end;

function ExceptAddr: Pointer;
begin
  Result := nil;
  if RaiseCount > 0 then
    Result := RaiseList[RaiseCount - 1].Address;
end;

function _ExceptionRaised(E: TObject; At: Int64): Boolean;
begin
  Result := False;
end;

function _ExceptionCaught(E: TObject; At: Int64): Boolean;
begin
  Result := False;
end;

function _ExceptionReleased(E: TObject): Boolean;
begin
  Result := False;
end;

function _ExceptionAcquired(E: TObject): Boolean;
begin
  Result := False;
end;

function _ExceptionUnacquired(E: TObject): Boolean;
begin
  Result := False;
end;

procedure _ClearRaised(E: TObject);
var
  I: Integer;
begin
  I := RaisedAt(E, False);
  if I >= 0 then
  begin
    while I < RaiseCount - 1 do
    begin
      RaiseList[I] := RaiseList[I + 1];
      Inc(I);
    end;
    Dec(RaiseCount);
  end;
end;

function AcquireExceptionObject: TObject;
begin
  Result := ExceptObject;
  if Result <> nil then
  begin
    RaiseList[RaiseCount - 1].Kept := True;
    _ExceptionAcquired(Result);
  end;
end;

procedure ReleaseExceptionObject;
begin
  if RaiseCount > 0 then
  begin
    RaiseList[RaiseCount - 1].Kept := False;
    _ExceptionUnacquired(RaiseList[RaiseCount - 1].Raised);
  end;
end;

function _TryCount: Integer;
begin
  Result := RaiseCount;
end;

procedure _HandlerStarts(E: TObject; Count: Integer; At: Int64);
var
  I: Integer;
  Address: Pointer;
  Kept: Boolean;
begin
  Address := nil;
  Kept := False;
  if Count > RaiseCount then
    Count := RaiseCount;
  for I := RaiseCount - 1 downto Count do
    if (RaiseList[I].Raised = E) and not RaiseList[I].Handled then
    begin
      Address := RaiseList[I].Address;
      Kept := RaiseList[I].Kept;
      Break;
    end;
  RaiseCount := Count;
  RecordRaised(E, Address, True, Kept);
  _ExceptionCaught(E, At);
end;

procedure _HandlerEnds(E: TObject);
var
  I: Integer;
  Kept: Boolean;
begin
  Kept := False;
  I := RaisedAt(E, True);
  if I >= 0 then
  begin
    Kept := RaiseList[I].Kept;
    while I < RaiseCount - 1 do
    begin
      RaiseList[I] := RaiseList[I + 1];
      Inc(I);
    end;
    Dec(RaiseCount);
  end;
  if _ExceptionReleased(E) then
    Exit;
  if not Kept and (RaisedAt(E, False) < 0) and (RaisedAt(E, True) < 0) then
    _FreeObject(E);
end;

function _NotTObject(Obj: TObject): Boolean;
begin
  Result := (_ClassParentOf(TObject) <> nil) and (Obj <> nil) and not (Obj is TObject);
end;

procedure _Reraise(E: TObject);
var
  I: Integer;
begin
  I := RaisedAt(E, True);
  if I >= 0 then
    RecordRaised(E, RaiseList[I].Address, False, False)
  else
    RecordRaised(E, nil, False, False);
  _ExceptionRaised(E, _StackAvailable);
end;

procedure _Unhandled;
begin
  RaiseCount := 0;
end;

function _UnhandledException(E: TObject): Integer;
begin
  { A crash's object: the process ended with its code (_Crash). }
  if _Crashed(E) then
    _Terminate(CrashCode);
  { Nothing raised is handled after it: a library's thread goes on. }
  _Unhandled;
  if Assigned(_UnhandledProc) then
    Exit(_UnhandledProc(E));
  WriteRuntimeError(217);
  _WriteFlush;
  Result := 217;
end;

function _Raising(E: TObject; Skip: Integer; At: Boolean; Address: Pointer): TObject;
var
  Frames: array[0..59] of Pointer;
  Count: Integer;
begin
  Result := E;
  if E = nil then
    Exit;
  if Assigned(_RaisingProc) then
    Count := RtlCaptureStackBackTrace(Skip, 60, @Frames[0], nil)
  else if At then
    Count := 0
  else
    Count := RtlCaptureStackBackTrace(Skip, 1, @Frames[0], nil);
  if not At then
    if Count > 0 then
      Address := Frames[0]
    else
      Address := nil;
  if Assigned(_RaisingProc) then
    _RaisingProc(E, Address, @Frames[0], Count);
  RecordRaised(E, Address, False, False);
  _ExceptionRaised(E, _StackAvailable);
end;

function ReturnAddress: Pointer;
var
  Frame: Pointer;
begin
  Result := nil;
  if RtlCaptureStackBackTrace(2, 1, @Frame, nil) = 1 then
    Result := Frame;
end;

function _ReturnAddress(Anchor: PPointer): Pointer;
begin
  Result := nil;
  if RtlCaptureStackBackTrace(2, 1, Anchor, nil) = 1 then
    Result := Anchor^;
end;

{ Strings (TO-DO-PAS "Native Pascal: Strings, Arrays and Sets"). Some of HNIR's operations, which Pascal has no syntax
  for, are declared external to '$hnir': the compiler puts the operation where they are called. _StringOf is Count
  characters of S from Start (from 0), a new string; _CharsOf the same of an array of characters; _NewChars an array of
  Count characters #0. _StrUnique makes S its own, copied where it is shared or a literal, and gives its characters to
  write in place; _StrUniqueLength also gives it Count characters, cut where it is when it is its own, the new ones #0
  (TO-DO-PAS "Platform: A String's Characters Written in Place"). }

type
  _TChars = array of Char;

function _StringOf(const S: string; Start, Count: Integer): string; external '$hnir' name 'string-of';
function _CharsOf(const Chars: _TChars; Start, Count: Integer): string; external '$hnir' name 'string-of';
function _NewChars(Count: Integer): _TChars; external '$hnir' name 'new-array';
function _StrUnique(var S: string): PChar; external '$hnir' name 'unique-string';
function _StrUniqueLength(var S: string; Count: Integer): PChar; external '$hnir' name 'unique-string';

const
  NoChars: Char = #0;

{ Count characters of S from Start (from 0); the empty string for none, nil's too. }
function Part(const S: string; Start, Count: Integer): string;
begin
  if Count <= 0 then
    Result := ''
  else
    Result := _StringOf(S, Start, Count);
end;

function StringOfChar(Ch: Char; Count: Integer): string;
var
  Chars: _TChars;
  I: Integer;
begin
  if Count <= 0 then
    Exit('');
  Chars := _NewChars(Count);
  for I := 0 to Count - 1 do
    Chars[I] := Ch;
  Result := _CharsOf(Chars, 0, Count);
end;

function StringOfChar(Ch: AnsiChar; Count: Integer): AnsiString;
var
  I: Integer;
begin
  if Count <= 0 then
    Exit('');
  SetLength(Result, Count);
  for I := 1 to Count do
    Result[I] := Ch;
end;

function _StrOfChar(C: Char): string;
begin
  Result := StringOfChar(C, 1);
end;

function _StrCompare(const A, B: string): Integer;
var
  I, Count: Integer;
begin
  Count := Length(A);
  if Length(B) < Count then
    Count := Length(B);
  for I := 1 to Count do
    if A[I] <> B[I] then
      Exit(Ord(A[I]) - Ord(B[I]));
  Result := Length(A) - Length(B);
end;

{ S[Index] := C, written in place where S is its own: made its own first, though the character is already there, as
  dcc64 37.0 makes it (TO-DO-PAS "Native Pascal: What Section 16, Item 155 Still Lists of String Counts, as dcc64"), and
  reading S[Index] then fails an index outside S, as HNIR checks it. }
procedure _StrSetChar(var S: string; Index: Integer; C: Char);
var
  Chars: PChar;
begin
  Chars := _StrUnique(S);
  if S[Index] <> C then
    Chars[Index - 1] := C;
end;

{ The characters kept, the new ones #0; S cut where it is when it is its own. }
procedure _StrSetLength(var S: string; Count: Integer);
begin
  if Count <= 0 then
    S := ''
  else
    _StrUniqueLength(S, Count);
end;

{ The parameter of the command line at P, after the spaces and control characters there, its quotes left out, and P
  after it; False where none is left. }
function NextParam(var P: PChar; var Param: string): Boolean;
var
  Quoted: Boolean;
begin
  while (P^ <> #0) and (P^ <= ' ') do
    Inc(P);
  if P^ = #0 then
    Exit(False);
  Param := '';
  Quoted := False;
  while (P^ <> #0) and (Quoted or (P^ > ' ')) do
  begin
    if P^ = '"' then
      Quoted := not Quoted
    else
      Param := Param + P^;
    Inc(P);
  end;
  Result := True;
end;

function ParamCount: Integer;
var
  P: PChar;
  Param: string;
begin
  P := GetCommandLineW;
  Result := 0;
  { The program's name first, which is not counted. }
  if NextParam(P, Param) then
    while NextParam(P, Param) do
      Inc(Result);
end;

function ParamStr(Index: Integer): string;
const
  Longest = 32768;
var
  P: PChar;
  Param: string;
  I: Integer;
begin
  Result := '';
  if Index = 0 then
  begin
    P := _StrUniqueLength(Result, Longest);
    SetLength(Result, Integer(GetModuleFileNameW(nil, P, Longest)));
    Exit;
  end;
  if Index < 0 then
    Exit;
  P := GetCommandLineW;
  for I := 0 to Index do
    if not NextParam(P, Param) then
      Exit;
  Result := Param;
end;

{ Random numbers (TO-DO-PAS "Native Pascal: System's Random"). }
{$IFDEF POSIX}
function QueryPerformanceCounter(var Count: Int64): LongBool;
var
  Ts: _TPosixTimeSpec;
begin
  Ts.Sec := 0;
  Ts.NSec := 0;
  _posix_clock_gettime({$IFDEF LINUX}1{$ELSE}6{$ENDIF}, @Ts);
  Count := Ts.Sec * 1000000000 + Ts.NSec;
  Result := True;
end;
{$ELSE}
function QueryPerformanceCounter(var Count: Int64): LongBool; stdcall; external 'kernel32.dll' name 'QueryPerformanceCounter';
{$ENDIF}

function DefaultRandom32: UInt32;
begin
  Result := UInt32(UInt64(UInt32(RandSeed)) * 134775813 + 1);
  RandSeed := Integer(Result);
end;

procedure DefaultRandomize(NewSeed: UInt64);
begin
  RandSeed := Integer(UInt32(NewSeed) xor UInt32(NewSeed shr 32));
end;

procedure Randomize;
var
  Counter: Int64;
  Mixed: UInt64;
begin
  QueryPerformanceCounter(Counter);
  Mixed := UInt32(Random(MaxInt));
  RandomizeProc(UInt64(Counter) xor (Mixed shl 32));
end;

function Random(const ARange: Integer): Integer;
var
  Step, Range: UInt64;
begin
  Step := Random32Proc();
  Range := UInt32(ARange);
  Result := Integer((Step * Range) shr 32);
end;

function Random: Extended;
var
  Step: UInt32;
begin
  Step := Random32Proc();
  Result := Step / 4294967296.0;
end;

{ Index below 1 counts as 1; Count is cut to the characters there are. }
function _StrCopy(const S: string; Index, Count: Integer): string;
begin
  if Index < 1 then
    Index := 1;
  if Count > Length(S) - Index + 1 then
    Count := Length(S) - Index + 1;
  Result := Part(S, Index - 1, Count);
end;

procedure _StrDelete(var S: string; Index, Count: Integer);
var
  Total, I: Integer;
  Chars: PChar;
begin
  Total := Length(S);
  if (Index < 1) or (Index > Total) or (Count <= 0) then
    Exit;
  if Count > Total - Index + 1 then
    Count := Total - Index + 1;
  if Count = Total then
  begin
    S := '';
    Exit;
  end;
  { The characters after the deleted ones moved down, then S cut, in place where S is its own. }
  Chars := _StrUnique(S);
  for I := Index - 1 to Total - Count - 1 do
    Chars[I] := Chars[I + Count];
  _StrUniqueLength(S, Total - Count);
end;

{ Index below 1 inserts at the start, beyond the end at the end. }
procedure _StrInsert(const Source: string; var S: string; Index: Integer);
var
  Kept: string;
  Total, Count, I: Integer;
  Chars: PChar;
begin
  Count := Length(Source);
  if Count = 0 then
    Exit;
  Total := Length(S);
  if Index < 1 then
    Index := 1
  else if Index > Total + 1 then
    Index := Total + 1;
  { Source held, as it may be S itself, which the longer string replaces; then S grown once, the characters from Index
    moved up, and Source's put there. }
  Kept := Source;
  Chars := _StrUniqueLength(S, Total + Count);
  for I := Total - 1 downto Index - 1 do
    Chars[I + Count] := Chars[I];
  for I := 0 to Count - 1 do
    Chars[Index - 1 + I] := Kept[I + 1];
end;

function _StrPos(const SubStr, S: string; Offset: Integer): Integer;
var
  I, J, Count: Integer;
begin
  Count := Length(SubStr);
  if (Count = 0) or (Offset < 1) then
    Exit(0);
  for I := Offset to Length(S) - Count + 1 do
  begin
    J := 1;
    while (J <= Count) and (S[I + J - 1] = SubStr[J]) do
      Inc(J);
    if J > Count then
      Exit(I);
  end;
  Result := 0;
end;

function _StrOfChars(P: PChar; Count: Integer): string;
var
  Chars: _TChars;
  I: Integer;
begin
  if (P = nil) or (Count <= 0) then
    Exit('');
  Chars := _NewChars(Count);
  for I := 0 to Count - 1 do
    Chars[I] := P[I];
  Result := _CharsOf(Chars, 0, Count);
end;

function _StrOfPChar(P: PChar): string;
var
  Count: Integer;
begin
  Count := 0;
  if P <> nil then
    while P[Count] <> #0 do
      Inc(Count);
  Result := _StrOfChars(P, Count);
end;

function _StrOfCharArray(P: PChar; Count: Integer): string;
var
  Used: Integer;
begin
  Used := 0;
  while (Used < Count) and (P[Used] <> #0) do
    Inc(Used);
  Result := _StrOfChars(P, Used);
end;

function _CharArrayCompare(A, B: PByte; Count: Integer; Wide: Boolean): Integer;
var
  I, X, Y: Integer;
begin
  for I := 0 to Count - 1 do
  begin
    if Wide then
    begin
      X := Ord(PChar(A)[I]);
      Y := Ord(PChar(B)[I]);
    end
    else
    begin
      X := A[I];
      Y := B[I];
    end;
    if X <> Y then
      Exit(X - Y);
  end;
  Result := 0;
end;

function _OpenCharsCompare(A: PByte; ACount: Integer; B: PByte; BCount: Integer): Integer;
var
  I, X, Y: Integer;
begin
  for I := 0 to 3 do
  begin
    X := 0;
    Y := 0;
    if I < ACount then
      X := A[I];
    if I < BCount then
      Y := B[I];
    if X <> Y then
      Exit(X - Y);
  end;
  Result := 0;
end;

{ The string's characters, which end with #0, or a #0 for the empty string. They are read only: HNIR's strings never change. }
function _PCharOf(const S: string): PChar;
begin
  if Length(S) = 0 then
    Result := @NoChars
  else
    Result := @S[1];
end;

procedure _Move(Source, Dest: PByte; Count: NativeInt);
var
  I: NativeInt;
begin
  if (Count <= 0) or (Source = Dest) then
    Exit;
  if NativeUInt(Dest) < NativeUInt(Source) then
    for I := 0 to Count - 1 do
      Dest[I] := Source[I]
  else
    for I := Count - 1 downto 0 do
      Dest[I] := Source[I];
end;

procedure _FillChar(Dest: PByte; Count: NativeInt; Value: Byte);
var
  I: NativeInt;
begin
  for I := 0 to Count - 1 do
    Dest[I] := Value;
end;

function _AtomicAdd8(Target: PByte; Amount: Int64): Byte;
var
  Old: Byte;
begin
  repeat
    Old := Target^;
    Result := Byte(Old + Amount);
  until AtomicCmpExchange(Target^, Result, Old) = Old;
end;

function _AtomicAdd16(Target: PWord; Amount: Int64): Word;
var
  Old: Word;
begin
  repeat
    Old := Target^;
    Result := Word(Old + Amount);
  until AtomicCmpExchange(Target^, Result, Old) = Old;
end;

{ Runtime error 203, as Delphi's without SysUtils where there is no memory. }
procedure _OutOfMemory;
begin
  WriteRuntimeError(203);
  _Halt(203);
end;

function _GetMem(Size: NativeInt): Pointer;
begin
  Result := nil;
  if Size <= 0 then
    Exit;
  Result := HeapAlloc(GetProcessHeap, 0, NativeUInt(Size));
  if Result = nil then
    _OutOfMemory;
end;

procedure _FreeMem(P: Pointer);
begin
  if P <> nil then
    HeapFree(GetProcessHeap, 0, P);
end;

function _ReallocMem(P: Pointer; Size: NativeInt): Pointer;
begin
  if P = nil then
    Exit(_GetMem(Size));
  if Size <= 0 then
  begin
    _FreeMem(P);
    Exit(nil);
  end;
  Result := HeapReAlloc(GetProcessHeap, 0, P, NativeUInt(Size));
  if Result = nil then
    _OutOfMemory;
end;

{ Byte strings (TO-DO-PAS "Native Pascal: AnsiString, RawByteString and ShortString"). _NewBytes is HNIR's new array of
  Count bytes 0; _Bytes and _RawOf a RawByteString as its array of bytes and back, which HNIR holds alike. }

function _NewBytes(Count: Integer): _TBytes; external '$hnir' name 'new-array';
function _Bytes(const S: RawByteString): _TBytes; external '$hnir' name 'as-is';
function _RawOf(const Bytes: _TBytes): RawByteString; external '$hnir' name 'as-is';

{$IFDEF POSIX}
function MultiByteToWideChar(CodePage, Flags: Cardinal; Source: Pointer; SourceCount: Integer; Dest: Pointer; DestCount: Integer): Integer;
var
  I: Integer;
begin
  if (CodePage = 65001) or (CodePage = 0) then
    Exit(_PosixUtf8ToUtf16(PByte(Source), SourceCount, PWideChar(Dest), DestCount));
  if SourceCount < 0 then
  begin
    SourceCount := 0;
    while (PByte(Source) + SourceCount)^ <> 0 do Inc(SourceCount);
  end;
  if Dest <> nil then
    for I := 0 to SourceCount - 1 do
      if I < DestCount then (PWideChar(Dest) + I)^ := WideChar((PByte(Source) + I)^);
  Result := SourceCount;
end;

function WideCharToMultiByte(CodePage, Flags: Cardinal; Source: Pointer; SourceCount: Integer; Dest: Pointer; DestCount: Integer;
  DefaultChar, UsedDefaultChar: Pointer): Integer;
var
  I: Integer;
  C: Word;
begin
  if UsedDefaultChar <> nil then PInteger(UsedDefaultChar)^ := 0;
  if (CodePage = 65001) or (CodePage = 0) then
    Exit(_PosixUtf16ToUtf8(PWideChar(Source), SourceCount, PByte(Dest), DestCount));
  if SourceCount < 0 then
  begin
    SourceCount := 0;
    while (PWideChar(Source) + SourceCount)^ <> #0 do Inc(SourceCount);
  end;
  if Dest <> nil then
    for I := 0 to SourceCount - 1 do
      if I < DestCount then
      begin
        C := Word((PWideChar(Source) + I)^);
        if C < 256 then (PByte(Dest) + I)^ := Byte(C)
        else (PByte(Dest) + I)^ := Ord('?');
      end;
  Result := SourceCount;
end;

function GetACP: Cardinal;
begin
  Result := 65001;
end;
{$ELSE}
function MultiByteToWideChar(CodePage, Flags: Cardinal; Source: Pointer; SourceCount: Integer; Dest: Pointer; DestCount: Integer): Integer;
  stdcall; external 'kernel32.dll' name 'MultiByteToWideChar';
function WideCharToMultiByte(CodePage, Flags: Cardinal; Source: Pointer; SourceCount: Integer; Dest: Pointer; DestCount: Integer;
  DefaultChar, UsedDefaultChar: Pointer): Integer; stdcall; external 'kernel32.dll' name 'WideCharToMultiByte';
function GetACP: Cardinal; stdcall; external 'kernel32.dll' name 'GetACP';
{$ENDIF}

const
  NoBytes: Byte = 0;

{ The code page a string is made in: DefaultSystemCodePage for 0 (CP_ACP) and for RawByteString's $FFFF, the system's
  where it is 0 (before System's initialization sets it, or set so). }
function RealCodePage(CodePage: Word): Word;
begin
  if (CodePage <> 0) and (CodePage <> $FFFF) then
    Result := CodePage
  else if DefaultSystemCodePage <> 0 then
    Result := Word(DefaultSystemCodePage)
  else
    Result := GetACP;
end;

procedure SetMultiByteConversionCodePage(CodePage: Integer);
begin
  DefaultSystemCodePage := CodePage;
end;

{ A byte string's count of characters, 0 for nil. }
function Size(const S: _TBytes): Integer;
begin
  if S = nil then
    Result := 0
  else
    Result := Length(S) - 3;
end;

{ A new string of Count bytes 0 in a code page; nil for none. }
function NewString(Count: Integer; CodePage: Word): _TBytes;
begin
  if Count <= 0 then
    Exit(nil);
  Result := _NewBytes(Count + 3);
  Result[Count + 1] := CodePage and $FF;
  Result[Count + 2] := CodePage shr 8;
end;

{ A copy of a string with another code page and the same bytes. }
function WithCodePage(const S: _TBytes; CodePage: Word): _TBytes;
var
  Count: Integer;
begin
  Count := Size(S);
  Result := NewString(Count, CodePage);
  if Count > 0 then
    Move(S[0], Result[0], Count);
end;

function StringCodePage(const S: RawByteString): Word;
begin
  Result := _LStrCodePage(_Bytes(S), RealCodePage(0));
end;

function StringCodePage(const S: string): Word;
begin
  Result := 1200;
end;

procedure SetCodePage(var S: RawByteString; CodePage: Word; Convert: Boolean);
begin
  if Convert then
    S := _RawOf(_LStrConvert(_Bytes(S), CodePage))
  else
    S := _RawOf(WithCodePage(_Bytes(S), RealCodePage(CodePage)));
end;

{ The count of a counted string or array of bytes from the address of its first element: the platform keeps it in the 4
  bytes right after the descriptor (8 before data on 64-bit, 12 before data on 32-bit where descriptor is 4 bytes and
  length+pad follow); negative for a literal, which no count changes, given as -1; 0 for nil. }
const
  _RefCountBackOffset = {$IFDEF CPU32BITS}12{$ELSE}8{$ENDIF};

function CountBefore(First: PByte): Longint;
begin
  if First = nil then
    Exit(0);
  Result := PInteger(NativeUInt(First) - _RefCountBackOffset)^;
  if Result < 0 then
    Result := -1;
end;

{ Whether the count before a counted string's or array's first element (CountBefore) is the platform's count of a literal,
  -1073741824 (_LStrLiteral's), which its retains and releases leave as it is; not the other negative count that --trace
  gives a freed object, whose retain it reports. }
function IsLiteral(First: PByte): Boolean;
begin
  Result := (First <> nil) and (PInteger(NativeUInt(First) - _RefCountBackOffset)^ = -1073741824);
end;

function StringRefCount(const S: RawByteString): Longint;
begin
  Result := CountBefore(PByte(Pointer(S)));
end;

{ The count before the first byte (CountBefore) made the platform's count of a literal, a negative one that its
  retains and releases leave as it is, so that the string lives as long as the program. }
procedure _LStrLiteral(const S: _TBytes);
begin
  if S <> nil then
    PInteger(NativeUInt(@S[0]) - _RefCountBackOffset)^ := -1073741824;
end;

function StringRefCount(const S: UnicodeString): Longint;
begin
  Result := CountBefore(PByte(Pointer(S)));
end;

function _StrOwnedCopy(const S: string): string;
begin
  if IsLiteral(PByte(Pointer(S))) then
    Result := _StrOfChars(_PCharOf(S), Length(S))
  else
    Result := S;
end;

function _LStrOwnedCopy(const S: _TBytes): _TBytes;
begin
  if IsLiteral(PByte(Pointer(S))) then
    Result := _LStrCopy(S, 1, MaxInt)
  else
    Result := S;
end;

function UTF8Encode(const S: string): RawByteString;
begin
  Result := _RawOf(_LStrFromUStr(S, 65001));
end;

function UTF8ToString(const S: RawByteString): string;
begin
  Result := _UStrFromLStr(WithCodePage(_Bytes(S), 65001));
end;

function _LStrCodePage(const S: _TBytes; Fallback: Word): Word;
begin
  if S = nil then
    Result := Fallback
  else
    Result := S[Length(S) - 2] or (S[Length(S) - 1] shl 8);
end;

function _LStrFromUStr(const S: string; CodePage: Word): _TBytes;
var
  Page: Word;
  Count: Integer;
begin
  if Length(S) = 0 then
    Exit(nil);
  Page := RealCodePage(CodePage);
  Count := WideCharToMultiByte(Page, 0, @S[1], Length(S), nil, 0, nil, nil);
  Result := NewString(Count, Page);
  if Count > 0 then
    WideCharToMultiByte(Page, 0, @S[1], Length(S), @Result[0], Count, nil, nil);
end;

function _UStrFromLStr(const S: _TBytes): string;
var
  Count, Made: Integer;
  Page: Word;
  Chars: _TChars;
begin
  Count := Size(S);
  if Count = 0 then
    Exit('');
  Page := _LStrCodePage(S, 0);
  Made := MultiByteToWideChar(Page, 0, @S[0], Count, nil, 0);
  if Made <= 0 then
    Exit('');
  Chars := _NewChars(Made);
  MultiByteToWideChar(Page, 0, @S[0], Count, @Chars[0], Made);
  Result := _CharsOf(Chars, 0, Made);
end;

{ The string itself where it is in the code page already, or a RawByteString is wanted. }
function _LStrConvert(const S: _TBytes; CodePage: Word): _TBytes;
begin
  if (S = nil) or (CodePage = $FFFF) or (_LStrCodePage(S, 0) = RealCodePage(CodePage)) then
    Result := S
  else
    Result := _LStrFromUStr(_UStrFromLStr(S), CodePage);
end;

{ An AnsiChar's byte as it is, in the code page given (a UTF8String's and an AnsiString(1251)'s too), as dcc64 37.0
  converts it (TO-DO-PAS "Native Pascal: Character Literals #128 to #255 as AnsiChar Values"). }
function _LStrOfChar(C: Byte; CodePage: Word): _TBytes;
begin
  Result := NewString(1, RealCodePage(CodePage));
  Result[0] := C;
end;

{ The bytes are taken as they are, in the code page given. }
function _LStrFromChars(P: PByte; Count: Integer; CodePage: Word): _TBytes;
begin
  if (P = nil) or (Count <= 0) then
    Exit(nil);
  Result := NewString(Count, RealCodePage(CodePage));
  Move(P^, Result[0], Count);
end;

function _LStrFromPChar(P: PByte; CodePage: Word): _TBytes;
var
  Count: Integer;
begin
  Count := 0;
  if P <> nil then
    while P[Count] <> 0 do
      Inc(Count);
  Result := _LStrFromChars(P, Count, CodePage);
end;

function _LStrOfCharArray(P: PByte; Count: Integer; CodePage: Word): _TBytes;
var
  Used: Integer;
begin
  Used := 0;
  while (Used < Count) and (P[Used] <> 0) do
    Inc(Used);
  Result := _LStrFromChars(P, Used, CodePage);
end;

{ The string's bytes, which end with #0, or a #0 for the empty string. }
function _LStrPChar(const S: _TBytes): PByte;
begin
  if S = nil then
    Result := @NoBytes
  else
    Result := @S[0];
end;

function _LStrCat(const A, B: _TBytes): _TBytes;
var
  CountA, CountB: Integer;
begin
  CountA := Size(A);
  CountB := Size(B);
  if CountB = 0 then
    Exit(A);
  if CountA = 0 then
    Exit(B);
  Result := NewString(CountA + CountB, _LStrCodePage(A, 0));
  Move(A[0], Result[0], CountA);
  Move(B[0], Result[CountA], CountB);
end;

function _LStrCompare(const A, B: _TBytes): Integer;
var
  I, Count: Integer;
begin
  Count := Size(A);
  if Size(B) < Count then
    Count := Size(B);
  for I := 0 to Count - 1 do
    if A[I] <> B[I] then
      Exit(A[I] - B[I]);
  Result := Size(A) - Size(B);
end;

procedure _LStrSetChar(var S: _TBytes; Index: Integer; C: Byte);
begin
  S := WithCodePage(S, _LStrCodePage(S, 0));
  S[Index - 1] := C;
end;

{ The characters kept, the new ones #0; a new string's code page is CodePage's, where S was nil. }
procedure _LStrSetLength(var S: _TBytes; Count: Integer; CodePage: Word);
var
  Made: _TBytes;
  Kept: Integer;
begin
  Kept := Size(S);
  if Count < Kept then
    Kept := Count;
  Made := NewString(Count, _LStrCodePage(S, RealCodePage(CodePage)));
  if Kept > 0 then
    Move(S[0], Made[0], Kept);
  S := Made;
end;

{ Index below 1 counts as 1; Count is cut to the characters there are. }
function _LStrCopy(const S: _TBytes; Index, Count: Integer): _TBytes;
begin
  if Index < 1 then
    Index := 1;
  if Count > Size(S) - Index + 1 then
    Count := Size(S) - Index + 1;
  if Count <= 0 then
    Exit(nil);
  Result := NewString(Count, _LStrCodePage(S, 0));
  Move(S[Index - 1], Result[0], Count);
end;

procedure _LStrDelete(var S: _TBytes; Index, Count: Integer);
var
  Total: Integer;
begin
  Total := Size(S);
  if (Index < 1) or (Index > Total) or (Count <= 0) then
    Exit;
  if Count > Total - Index + 1 then
    Count := Total - Index + 1;
  S := _LStrCat(_LStrCopy(S, 1, Index - 1), _LStrCopy(S, Index + Count, Total));
end;

{ Index below 1 inserts at the start, beyond the end at the end. }
procedure _LStrInsert(const Source: _TBytes; var S: _TBytes; Index: Integer);
var
  Total: Integer;
begin
  Total := Size(S);
  if Index < 1 then
    Index := 1
  else if Index > Total + 1 then
    Index := Total + 1;
  S := _LStrCat(_LStrCat(_LStrCopy(S, 1, Index - 1), Source), _LStrCopy(S, Index, Total));
end;

function _LStrPos(const SubStr, S: _TBytes; Offset: Integer): Integer;
var
  I, J, Count: Integer;
begin
  Count := Size(SubStr);
  if (Count = 0) or (Offset < 1) then
    Exit(0);
  for I := Offset to Size(S) - Count + 1 do
  begin
    J := 0;
    while (J < Count) and (S[I - 1 + J] = SubStr[J]) do
      Inc(J);
    if J = Count then
      Exit(I);
  end;
  Result := 0;
end;

{ Short strings (TO-DO-PAS "Native Pascal: AnsiString, RawByteString and ShortString"). }

function _UStrFromSStr(P: PByte): string;
begin
  Result := _UStrFromLStr(_LStrFromChars(P + 1, P[0], 0));
end;

{ A short string's bytes and a byte string's go to each other as they are, unconverted, the byte string in the code page
  given (a UTF8String's, an AnsiString(1251)'s too), as dcc64 37.0 copies them (TO-DO-PAS "Native Pascal: ShortString
  Bytes Into Another Code Page"). }
function _LStrFromSStr(P: PByte; CodePage: Word): _TBytes;
begin
  Result := _LStrFromChars(P + 1, P[0], CodePage);
end;

procedure _SStrFromLStr(P: PByte; MaxLength: Integer; const S: _TBytes);
var
  Count: Integer;
begin
  Count := Size(S);
  if Count > MaxLength then
    Count := MaxLength;
  P[0] := Count;
  if Count > 0 then
    Move(S[0], P[1], Count);
end;

procedure _SStrFromUStr(P: PByte; MaxLength: Integer; const S: string);
begin
  _SStrFromLStr(P, MaxLength, _LStrFromUStr(S, 0));
end;

procedure _SStrAssign(P: PByte; MaxLength: Integer; Source: PByte);
var
  Count: Integer;
begin
  Count := Source[0];
  if Count > MaxLength then
    Count := MaxLength;
  P[0] := Count;
  if Count > 0 then
    Move(Source[1], P[1], Count);
end;

procedure _SStrDelete(P: PByte; Index, Count: Integer);
var
  Total: Integer;
begin
  Total := P[0];
  if (Index < 1) or (Index > Total) or (Count <= 0) then
    Exit;
  if Count > Total - Index + 1 then
    Count := Total - Index + 1;
  if Total - Index + 1 - Count > 0 then
    Move(P[Index + Count], P[Index], Total - Index + 1 - Count);
  P[0] := Total - Count;
end;

procedure _SStrInsert(const Source: _TBytes; P: PByte; MaxLength, Index: Integer);
var
  Bytes: _TBytes;
begin
  Bytes := _LStrFromSStr(P, 0);
  _LStrInsert(Source, Bytes, Index);
  _SStrFromLStr(P, MaxLength, Bytes);
end;

{ Sets (TO-DO-PAS "Native Pascal: Strings, Arrays and Sets"). }

procedure _SetOp(Op: Integer; Dest, A, B: PByte; Size: Integer);
var
  I: Integer;
begin
  for I := 0 to Size - 1 do
    case Op of
      0: Dest[I] := A[I] or B[I];
      1: Dest[I] := A[I] and not B[I];
    else
      Dest[I] := A[I] and B[I];
    end;
end;

function _SetEqual(A, B: PByte; Size: Integer): Boolean;
var
  I: Integer;
begin
  for I := 0 to Size - 1 do
    if A[I] <> B[I] then
      Exit(False);
  Result := True;
end;

{ Whether every element of A is in B. }
function _SetSubset(A, B: PByte; Size: Integer): Boolean;
var
  I: Integer;
begin
  for I := 0 to Size - 1 do
    if A[I] and not B[I] <> 0 then
      Exit(False);
  Result := True;
end;

procedure _SetCopy(Dest: PByte; DestBase, DestSize: Integer; Source: PByte; SourceBase, SourceSize: Integer);
var
  I, From: Integer;
begin
  for I := 0 to DestSize - 1 do
  begin
    From := I + (DestBase - SourceBase) div 8;
    if (From >= 0) and (From < SourceSize) then
      Dest[I] := Source[From]
    else
      Dest[I] := 0;
  end;
end;

procedure _SetAddRange(Dest: PByte; Size, Low, High: Integer);
var
  I: Integer;
begin
  if Low < 0 then
    Low := 0;
  if High > Size * 8 - 1 then
    High := Size * 8 - 1;
  for I := Low to High do
    Dest[I shr 3] := Dest[I shr 3] or (1 shl (I and 7));
end;

{ The bits Low to High of 64, cut to them; none where Low is beyond High. }
function _SetRangeBits(Low, High: Integer): UInt64;
begin
  if Low < 0 then
    Low := 0;
  if High > 63 then
    High := 63;
  if Low > High then
    Exit(0);
  Result := (UInt64(-1) shr (63 - High + Low)) shl Low;
end;

{ The element Offset from the set's base put in or taken out; nothing for one outside the set. }
procedure _SetInclude(Dest: PByte; Size, Offset: Integer);
begin
  if (Offset >= 0) and (Offset < Size * 8) then
    Dest[Offset shr 3] := Dest[Offset shr 3] or (1 shl (Offset and 7));
end;

procedure _SetExclude(Dest: PByte; Size, Offset: Integer);
begin
  if (Offset >= 0) and (Offset < Size * 8) then
    Dest[Offset shr 3] := Dest[Offset shr 3] and not (1 shl (Offset and 7));
end;

{ Type information (TO-DO-PAS "Native Pascal: Attributes and Run-Time Type Information"). }

procedure _InitTypeInfo(Info: _PTypeInfo; Kind: TTypeKind; const Name: string; MinValue, MaxValue: Int64; const Names: string);
begin
  Info^.Kind := Kind;
  Info^.Name := ShortString(Name);
  Info^.TypeData.MinInt64Value := MinValue;
  Info^.TypeData.MaxInt64Value := MaxValue;
  Info^.TypeData.MinValue := Integer(MinValue);
  Info^.TypeData.MaxValue := Integer(MaxValue);
  if Names = '' then
    Info^.TypeData.NameList := nil
  else
    Info^.TypeData.NameList := PChar(Names);
end;

procedure _InitClassTypeInfo(Info: _PTypeInfo; ClassType: TClass; Parent: _PTypeInfo; const UnitName: string; PropCount, OwnCount: Integer);
begin
  Info^.TypeData.ClassType := ClassType;
  Info^.TypeData.Parent := Parent;
  if Parent = nil then
    Info^.TypeData.ParentInfo := nil
  else
    Info^.TypeData.ParentInfo := @Info^.TypeData.Parent;
  Info^.TypeData.PropCount := SmallInt(PropCount);
  Info^.TypeData.UnitName := ShortString(UnitName);
  Info^.TypeData.OwnPropCount := OwnCount;
  if OwnCount > 0 then
    Info^.TypeData.OwnProps := AllocMem(OwnCount * SizeOf(_TPropInfo));
end;

procedure _InitPropInfo(Info: _PTypeInfo; Index: Integer; const Name: string; PropType: _PTypeInfo; Size, Sub, PropIndex, Default, NameIndex: Integer;
  Getter, Setter: _TPropAccess; StoredKind: Integer; Stored: _TPropStored);
var
  Prop: _PPropInfo;
begin
  Prop := Info^.TypeData.OwnProps;
  Inc(Prop, Index);
  Prop^.TypeInfo := PropType;
  if PropType <> nil then
    Prop^.PropType := @Prop^.TypeInfo;
  Prop^.Name := ShortString(Name);
  Prop^.Size := Size;
  Prop^.Sub := Byte(Sub);
  Prop^.Index := PropIndex;
  Prop^.Default := Default;
  Prop^.NameIndex := SmallInt(NameIndex);
  Prop^.Getter := Getter;
  Prop^.Setter := Setter;
  if Assigned(Getter) then
    Prop^.GetProc := Prop;
  if Assigned(Setter) then
    Prop^.SetProc := Prop;
  if StoredKind = 2 then
    Prop^.Stored := Stored;
  if StoredKind <> 0 then
    Prop^.StoredProc := Prop;
end;

procedure _InitSetTypeInfo(Info, Element: _PTypeInfo);
begin
  Info^.TypeData.Comp := Element;
  if Element <> nil then
    Info^.TypeData.CompType := @Info^.TypeData.Comp;
end;

procedure _InitLayoutTypeInfo(Info: _PTypeInfo; Size: Integer);
begin
  Info^.TypeData.HasLayout := True;
  Info^.TypeData.LayoutSize := Size;
end;

procedure _InitManagedLayout(Info: _PTypeInfo; Copy: _TLayoutCopy; Initialize, Finalize: _TLayoutPlace);
begin
  Info^.TypeData.LayoutCopy := Copy;
  Info^.TypeData.LayoutInitialize := Initialize;
  Info^.TypeData.LayoutFinalize := Finalize;
end;

procedure _InitClassMethods(Info: _PTypeInfo; Count: Integer);
begin
  Info^.TypeData.OwnMethodCount := Count;
  if Count > 0 then
    Info^.TypeData.OwnMethods := AllocMem(Count * SizeOf(_TMethodEntry));
end;

procedure _InitMethodInfo(Info: _PTypeInfo; Index: Integer; const Name: string; Code: Pointer);
var
  Entry: _PMethodEntry;
begin
  Entry := Info^.TypeData.OwnMethods;
  Inc(Entry, Index);
  Entry^.Name := ShortString(Name);
  Entry^.Code := Code;
end;

type
  _PMethodCodeEntry = ^_TMethodCodeEntry;
  _TMethodCodeEntry = record
    Code, MethodCode: Pointer;
    Next: _PMethodCodeEntry;
  end;

var
  { The routines' addresses _InitMethodCode recorded, the last first; never freed, since a method pointer may be made
    of a TMethod until the program ends. }
  _MethodCodes: _PMethodCodeEntry;

procedure _InitMethodCode(Code, MethodCode: Pointer);
var
  Entry: _PMethodCodeEntry;
begin
  Entry := _MethodCodes;
  while Entry <> nil do
  begin
    if Entry^.Code = Code then
      Exit;
    Entry := Entry^.Next;
  end;
  Entry := AllocMem(SizeOf(_TMethodCodeEntry));
  Entry^.Code := Code;
  Entry^.MethodCode := MethodCode;
  Entry^.Next := _MethodCodes;
  _MethodCodes := Entry;
end;

function _MethodCode(Code: Pointer): Pointer;
var
  Entry: _PMethodCodeEntry;
begin
  Entry := _MethodCodes;
  while Entry <> nil do
  begin
    if Entry^.Code = Code then
      Exit(Entry^.MethodCode);
    Entry := Entry^.Next;
  end;
  Result := Code;
end;

function _RoutineCode(Code: Pointer): Pointer;
var
  Entry: _PMethodCodeEntry;
begin
  Entry := _MethodCodes;
  while Entry <> nil do
  begin
    if Entry^.MethodCode = Code then
      Exit(Entry^.Code);
    Entry := Entry^.Next;
  end;
  Result := Code;
end;

const
  _DelegateBucketCount = 1024;

var
  { The routines' addresses _InitDelegateCode recorded, each with the code of a delegate of the routine in its
    MethodCode, in the chain of that code's bucket (_DelegateBucket), the last first; never freed (TO-DO-PAS "Native
    Pascal: System's Delegate Codes Looked Up by Hash": a .nlib build records every such routine's from the start). }
  _DelegateCodes: array[0.._DelegateBucketCount - 1] of _PMethodCodeEntry;
  { The same, each routine's address once, with the code of the first delegate recorded for it, in the chain of the
    address's bucket (_RoutineDelegateCode). }
  _RoutineDelegateCodes: array[0.._DelegateBucketCount - 1] of _PMethodCodeEntry;

{ The bucket of a delegate's code: its address's bits above the alignment of code, folded. }
function _DelegateBucket(DelegateCode: Pointer): Integer;
var
  Bits: NativeUInt;
begin
  Bits := NativeUInt(DelegateCode) shr 4;
  Result := Integer((Bits xor (Bits shr 10) xor (Bits shr 20)) and (_DelegateBucketCount - 1));
end;

procedure _InitDelegateCode(Code, DelegateCode: Pointer);
var
  Entry: _PMethodCodeEntry;
  Bucket: Integer;
begin
  Bucket := _DelegateBucket(DelegateCode);
  Entry := _DelegateCodes[Bucket];
  while Entry <> nil do
  begin
    if Entry^.MethodCode = DelegateCode then
      Exit;
    Entry := Entry^.Next;
  end;
  Entry := AllocMem(SizeOf(_TMethodCodeEntry));
  Entry^.Code := Code;
  Entry^.MethodCode := DelegateCode;
  Entry^.Next := _DelegateCodes[Bucket];
  _DelegateCodes[Bucket] := Entry;
  if _RoutineDelegateCode(Code) <> nil then
    Exit;
  Bucket := _DelegateBucket(Code);
  Entry := AllocMem(SizeOf(_TMethodCodeEntry));
  Entry^.Code := Code;
  Entry^.MethodCode := DelegateCode;
  Entry^.Next := _RoutineDelegateCodes[Bucket];
  _RoutineDelegateCodes[Bucket] := Entry;
end;

function _RoutineDelegateCode(Code: Pointer): Pointer;
var
  Entry: _PMethodCodeEntry;
begin
  Entry := _RoutineDelegateCodes[_DelegateBucket(Code)];
  while Entry <> nil do
  begin
    if Entry^.Code = Code then
      Exit(Entry^.MethodCode);
    Entry := Entry^.Next;
  end;
  Result := nil;
end;

function _ProceduralCode(Code, Target: Pointer): Pointer;
var
  Entry: _PMethodCodeEntry;
begin
  if Code = nil then
    Exit(nil);
  Entry := _DelegateCodes[_DelegateBucket(Code)];
  while Entry <> nil do
  begin
    if Entry^.MethodCode = Code then
      Exit(Entry^.Code);
    Entry := Entry^.Next;
  end;
  if Target <> nil then
    Exit(Target);
  Result := Code;
end;

procedure _InitClassFields(Info: _PTypeInfo; Count: Integer);
begin
  Info^.TypeData.OwnFieldCount := Count;
  if Count > 0 then
    Info^.TypeData.OwnFields := AllocMem(Count * SizeOf(_TFieldEntry));
end;

procedure _InitFieldInfo(Info: _PTypeInfo; Index: Integer; const Name: string; FieldClass: TClass; Access: _TPropAccess);
var
  Entry: _PFieldEntry;
begin
  Entry := Info^.TypeData.OwnFields;
  Inc(Entry, Index);
  Entry^.Name := ShortString(Name);
  Entry^.FieldClass := FieldClass;
  Entry^.Access := Access;
end;

function _FieldClassOf(AClass: TClass; const ClassName: string): TClass;
var
  Info: _PTypeInfo;
  Entry: _PFieldEntry;
  I: Integer;
begin
  Info := _ClassInfoOf(AClass);
  if Info <> nil then
  begin
    Entry := Info^.TypeData.OwnFields;
    for I := 1 to Info^.TypeData.OwnFieldCount do
    begin
      if (Entry^.FieldClass <> nil) and Entry^.FieldClass.ClassNameIs(ClassName) then
        Exit(Entry^.FieldClass);
      Inc(Entry);
    end;
  end;
  Result := nil;
end;

procedure _InitClassVariants(Info: _PTypeInfo; Count: Integer);
begin
  Info^.TypeData.OwnVariantRunCount := Count;
  if Count > 0 then
    Info^.TypeData.OwnVariantRuns := AllocMem(Count * SizeOf(_TVariantRun));
end;

procedure _InitVariantRun(Info: _PTypeInfo; Index: Integer; Offset: NativeInt; Count, Stride: Integer);
var
  Run: _PVariantRun;
begin
  Run := Info^.TypeData.OwnVariantRuns;
  Inc(Run, Index);
  Run^.Offset := Offset;
  Run^.Count := Count;
  Run^.Stride := Stride;
end;

procedure _RttiType(Info: _PTypeInfo; Rtti: _PRtti; const QualifiedName: string; Size, Flags, Sub, Count: Integer; Copy: _TRttiCopy;
  Clear: _TRttiClear; Parent, Element: _PTypeInfo; ClassRef: TClass; Attributes: _TRttiAttributes);
begin
  Rtti^.QualifiedName := QualifiedName;
  Rtti^.Size := Size;
  Rtti^.Flags := Flags;
  Rtti^.Sub := Sub;
  Rtti^.Count := Count;
  Rtti^.Copy := Copy;
  Rtti^.Clear := Clear;
  Rtti^.Parent := Parent;
  Rtti^.Element := Element;
  Rtti^.ClassRef := ClassRef;
  Rtti^.Attributes := Attributes;
  Rtti^.Next := _RttiTypes;
  Info^.Rtti := Rtti;
  _RttiTypes := Info;
end;

procedure _RttiGuid(Rtti: _PRtti; const Guid: TGUID);
begin
  Rtti^.Guid := Guid;
  Rtti^.Flags := Rtti^.Flags or _RttiHasGuid;
end;

procedure _RttiArray(Rtti: _PRtti; ArrayLength: _TRttiArrayLength; ArrayElement: _TRttiArrayElement);
begin
  Rtti^.ArrayLength := ArrayLength;
  Rtti^.ArrayElement := ArrayElement;
end;

procedure _RttiField(Rtti: _PRtti; const Name: string; TypeInfo: _PTypeInfo; Visibility: Byte; Offset: Integer; Address: _TRttiAddress;
  Attributes: _TRttiAttributes);
var
  I: Integer;
begin
  I := Length(Rtti^.Fields);
  SetLength(Rtti^.Fields, I + 1);
  Rtti^.Fields[I].Name := Name;
  Rtti^.Fields[I].TypeInfo := TypeInfo;
  Rtti^.Fields[I].Visibility := Visibility;
  Rtti^.Fields[I].Offset := Offset;
  Rtti^.Fields[I].Address := Address;
  Rtti^.Fields[I].Attributes := Attributes;
end;

procedure _RttiProperty(Rtti: _PRtti; const Name: string; TypeInfo: _PTypeInfo; Visibility: Byte; Getter, Setter: _TRttiAccess;
  Attributes: _TRttiAttributes);
var
  I: Integer;
begin
  I := Length(Rtti^.Properties);
  SetLength(Rtti^.Properties, I + 1);
  Rtti^.Properties[I].Name := Name;
  Rtti^.Properties[I].TypeInfo := TypeInfo;
  Rtti^.Properties[I].Visibility := Visibility;
  Rtti^.Properties[I].Getter := Getter;
  Rtti^.Properties[I].Setter := Setter;
  Rtti^.Properties[I].Attributes := Attributes;
end;

procedure _RttiMethod(Rtti: _PRtti; const Name: string; Kind, Visibility, Flags: Byte; ReturnType: _PTypeInfo; Invoke: _TRttiInvoke;
  Attributes: _TRttiAttributes);
var
  I: Integer;
begin
  I := Length(Rtti^.Methods);
  SetLength(Rtti^.Methods, I + 1);
  Rtti^.Methods[I].Name := Name;
  Rtti^.Methods[I].Kind := Kind;
  Rtti^.Methods[I].Visibility := Visibility;
  Rtti^.Methods[I].Flags := Flags;
  Rtti^.Methods[I].ReturnType := ReturnType;
  Rtti^.Methods[I].Invoke := Invoke;
  Rtti^.Methods[I].Attributes := Attributes;
end;

procedure _RttiParameter(Rtti: _PRtti; const Name: string; TypeInfo: _PTypeInfo; Flags: Byte);
var
  M, I: Integer;
begin
  M := High(Rtti^.Methods);
  I := Length(Rtti^.Methods[M].Parameters);
  SetLength(Rtti^.Methods[M].Parameters, I + 1);
  Rtti^.Methods[M].Parameters[I].Name := Name;
  Rtti^.Methods[M].Parameters[I].TypeInfo := TypeInfo;
  Rtti^.Methods[M].Parameters[I].Flags := Flags;
end;

function _RttiDescribed(Info: _PTypeInfo): Boolean;
begin
  Result := Info^.Rtti <> nil;
end;


{ Files (TO-DO-PAS "Native Pascal: Text Files, Read and ReadLn"). }

const
  GenericRead = Cardinal($80000000);
  GenericWrite = $40000000;
  OpenExisting = 3;
  CreateAlways = 2;
  StdInputHandle = Cardinal(-10);
  StdErrorHandle = Cardinal(-12);

{$IFDEF POSIX}
function CreateFileW(Name: PChar; Access, Share: Cardinal; Security: Pointer; Creation, Flags: Cardinal; Template: Pointer): Pointer;
var
  Buf: array[0..1023] of Byte;
  PFlags, Fd: Integer;
begin
  if ((Access and GenericRead) <> 0) and ((Access and GenericWrite) <> 0) then PFlags := 2
  else if (Access and GenericWrite) <> 0 then PFlags := 1
  else PFlags := 0;
{$IFDEF LINUX}
  if Creation = CreateAlways then PFlags := PFlags or $0040 or $0200
  else if Creation = 1 then PFlags := PFlags or $0040 or $0080
  else if Creation = 4 then PFlags := PFlags or $0040
  else if Creation = 5 then PFlags := PFlags or $0200;
{$ELSE}
  if Creation = CreateAlways then PFlags := PFlags or $0200 or $0400
  else if Creation = 1 then PFlags := PFlags or $0200 or $0800
  else if Creation = 4 then PFlags := PFlags or $0200
  else if Creation = 5 then PFlags := PFlags or $0400;
{$ENDIF}
  Fd := _posix_open(_PosixPathBuf(Name, @Buf[0], 1024), PFlags, $1B6);
  if Fd < 0 then Result := Pointer(-1)
  else Result := Pointer(NativeInt(Fd));
end;

function ReadFile(Handle: Pointer; Buffer: Pointer; Count: Cardinal; Done: PCardinal; Overlapped: Pointer): LongBool;
var
  N: NativeInt;
begin
  N := _posix_read(Integer(NativeInt(Handle)), Buffer, NativeUInt(Count));
  if N < 0 then
  begin
    if Done <> nil then Done^ := 0;
    Exit(False);
  end;
  if Done <> nil then Done^ := Cardinal(N);
  Result := True;
end;

function CloseHandle(Handle: Pointer): LongBool;
begin
  Result := _posix_close(Integer(NativeInt(Handle))) = 0;
end;

function SetFilePointerEx(Handle: Pointer; Distance: Int64; NewPosition: PInt64; Method: Cardinal): LongBool;
var
  Pos: Int64;
begin
  Pos := _posix_lseek(Integer(NativeInt(Handle)), Distance, Integer(Method));
  if Pos < 0 then Exit(False);
  if NewPosition <> nil then NewPosition^ := Pos;
  Result := True;
end;

function GetFileSizeEx(Handle: Pointer; Size: PInt64): LongBool;
var
  St: _TDarwinStat;
begin
  FillChar(St, SizeOf(St), 0);
  if _posix_fstat(Integer(NativeInt(Handle)), @St) <> 0 then Exit(False);
  if Size <> nil then Size^ := St.Size;
  Result := True;
end;

function DeleteFileW(Name: PChar): LongBool;
var
  Buf: array[0..1023] of Byte;
begin
  Result := _posix_unlink(_PosixPathBuf(Name, @Buf[0], 1024)) = 0;
end;

function MoveFileW(Name, NewName: PChar): LongBool;
var
  Buf1, Buf2: array[0..1023] of Byte;
begin
  Result := _posix_rename(_PosixPathBuf(Name, @Buf1[0], 1024), _PosixPathBuf(NewName, @Buf2[0], 1024)) = 0;
end;

function SetEndOfFile(Handle: Pointer): LongBool;
var
  Pos: Int64;
begin
  Pos := _posix_lseek(Integer(NativeInt(Handle)), 0, 1);
  if Pos < 0 then Exit(False);
  Result := _posix_ftruncate(Integer(NativeInt(Handle)), Pos) = 0;
end;

function SetCurrentDirectoryW(Name: PChar): LongBool;
var
  Buf: array[0..1023] of Byte;
begin
  Result := _posix_chdir(_PosixPathBuf(Name, @Buf[0], 1024)) = 0;
end;

function CreateDirectoryW(Name: PChar; Security: Pointer): LongBool;
var
  Buf: array[0..1023] of Byte;
begin
  Result := _posix_mkdir(_PosixPathBuf(Name, @Buf[0], 1024), $1FF) = 0;
end;

function RemoveDirectoryW(Name: PChar): LongBool;
var
  Buf: array[0..1023] of Byte;
begin
  Result := _posix_rmdir(_PosixPathBuf(Name, @Buf[0], 1024)) = 0;
end;

function GetCurrentDirectoryW(Count: Cardinal; Buffer: PChar): Cardinal;
var
  Buf: array[0..1023] of Byte;
  Len: Integer;
begin
  if _posix_getcwd(@Buf[0], 1024) = nil then Exit(0);
  Len := _PosixUtf8ToUtf16(@Buf[0], -1, Buffer, Integer(Count) - 1);
  if (Buffer <> nil) and (Len < Integer(Count)) then (Buffer + Len)^ := #0;
  Result := Cardinal(Len);
end;

function GetFullPathNameW(Name: PChar; Count: Cardinal; Buffer: PChar; FilePart: Pointer): Cardinal;
var
  InBuf, OutBuf: array[0..1023] of Byte;
  P: PByte;
  Len: Integer;
begin
  P := _posix_realpath(_PosixPathBuf(Name, @InBuf[0], 1024), @OutBuf[0]);
  if P = nil then P := @InBuf[0];
  Len := _PosixUtf8ToUtf16(P, -1, Buffer, Integer(Count) - 1);
  if (Buffer <> nil) and (Len < Integer(Count)) then (Buffer + Len)^ := #0;
  Result := Cardinal(Len);
end;

function GetFileType(Handle: Pointer): Cardinal;
begin
  if _posix_isatty(Integer(NativeInt(Handle))) <> 0 then Result := 2
  else Result := 1;
end;
{$ELSE}
function CreateFileW(Name: PChar; Access, Share: Cardinal; Security: Pointer; Creation, Flags: Cardinal; Template: Pointer): Pointer;
  stdcall; external 'kernel32.dll' name 'CreateFileW';
function ReadFile(Handle: Pointer; Buffer: Pointer; Count: Cardinal; Done: PCardinal; Overlapped: Pointer): LongBool; stdcall;
  external 'kernel32.dll' name 'ReadFile';
function CloseHandle(Handle: Pointer): LongBool; stdcall; external 'kernel32.dll' name 'CloseHandle';
function SetFilePointerEx(Handle: Pointer; Distance: Int64; NewPosition: PInt64; Method: Cardinal): LongBool; stdcall;
  external 'kernel32.dll' name 'SetFilePointerEx';
function GetFileSizeEx(Handle: Pointer; Size: PInt64): LongBool; stdcall; external 'kernel32.dll' name 'GetFileSizeEx';
function DeleteFileW(Name: PChar): LongBool; stdcall; external 'kernel32.dll' name 'DeleteFileW';
function MoveFileW(Name, NewName: PChar): LongBool; stdcall; external 'kernel32.dll' name 'MoveFileW';
function SetEndOfFile(Handle: Pointer): LongBool; stdcall; external 'kernel32.dll' name 'SetEndOfFile';
function SetCurrentDirectoryW(Name: PChar): LongBool; stdcall; external 'kernel32.dll' name 'SetCurrentDirectoryW';
function CreateDirectoryW(Name: PChar; Security: Pointer): LongBool; stdcall; external 'kernel32.dll' name 'CreateDirectoryW';
function RemoveDirectoryW(Name: PChar): LongBool; stdcall; external 'kernel32.dll' name 'RemoveDirectoryW';
function GetCurrentDirectoryW(Count: Cardinal; Buffer: PChar): Cardinal; stdcall;
  external 'kernel32.dll' name 'GetCurrentDirectoryW';
function GetFullPathNameW(Name: PChar; Count: Cardinal; Buffer: PChar; FilePart: Pointer): Cardinal; stdcall;
  external 'kernel32.dll' name 'GetFullPathNameW';
function GetFileType(Handle: Pointer): Cardinal; stdcall; external 'kernel32.dll' name 'GetFileType';
{$ENDIF}

const
  FileTypeChar = 2;

{ A text file's own functions, which AssignFile (OpenFunc) and the file's opening set (TextFunctions), as Delphi's System
  sets its own (TO-DO-PAS "Native Pascal: finally Parts Run Before a Crash Without SysUtils, and the Standard Files'
  InOutFunc and FlushFunc, as dcc64"): System's routines read and write such a file themselves, and call a text file's
  functions where a program set its OpenFunc, a device driver's (IsDriver); a program may call them, as dcc64 37.0's
  programs call Delphi's. }
function TextOpen(var F: TTextRec): Integer; forward;
function TextIn(var F: TTextRec): Integer; forward;
function TextOut(var F: TTextRec): Integer; forward;
function TextFlush(var F: TTextRec): Integer; forward;
function TextClose(var F: TTextRec): Integer; forward;

{ A text file's functions System's own as it is opened in Mode, InOutFunc as the mode reads or writes, set before the
  file is opened, an open that fails leaving them, as dcc64 37.0's. }
procedure TextFunctions(F: _PFileRec; Mode: Integer);
begin
  F^.OpenFunc := @TextOpen;
  if Mode = fmInput then
    F^.InOutFunc := @TextIn
  else
    F^.InOutFunc := @TextOut;
  F^.FlushFunc := @TextFlush;
  F^.CloseFunc := @TextClose;
end;

{ Whether a text file's functions are a device driver's: its OpenFunc set by a program, not System's TextOpen. }
function IsDriver(F: _PFileRec): Boolean;
begin
  Result := (F^.OpenFunc <> nil) and (F^.OpenFunc <> @TextOpen);
end;

{ Whether System calls a text file's InOutFunc, FlushFunc or CloseFunc where it would do their work itself: a device
  driver's (IsDriver), or one a program set beside System's OpenFunc, as dcc64 37.0 calls them (TO-DO-PAS "Native Pascal:
  A Text File's Own InOutFunc and FlushFunc Called Beside System's OpenFunc, as dcc64"). }
function CallsInOut(F: _PFileRec): Boolean;
begin
  Result := IsDriver(F) or (F^.InOutFunc <> nil) and (F^.InOutFunc <> @TextIn) and (F^.InOutFunc <> @TextOut);
end;

function CallsFlush(F: _PFileRec): Boolean;
begin
  Result := IsDriver(F) or (F^.FlushFunc <> nil) and (F^.FlushFunc <> @TextFlush);
end;

function CallsClose(F: _PFileRec): Boolean;
begin
  Result := IsDriver(F) or (F^.CloseFunc <> nil) and (F^.CloseFunc <> @TextClose);
end;

function IsStandard(F: _PFileRec): Boolean;
begin
  Result := (F = _PFileRec(@Input)) or (F = _PFileRec(@Output)) or (F = _PFileRec(@ErrOutput));
end;

{ Whether a file is Input, Output or ErrOutput never opened: closed (0 in a program that is no console's) and without
  functions, as dcc64 37.0's are until their first use (TO-DO-PAS "Native Pascal: The Standard Files Opened on First
  Use, as dcc64"). }
function StandardUnopened(F: _PFileRec): Boolean;
begin
  Result := IsStandard(F) and (F^.OpenFunc = nil) and ((F^.Mode = 0) or (F^.Mode = fmClosed));
end;

{ Input, Output and ErrOutput opened at their first use where they never were, as dcc64 37.0 opens them: the console's
  handles, as UTF-8 where SetTextCodePage gave no other code page, in the buffer SetTextBuf gave, else their own. }
procedure OpenStandard(F: _PFileRec);
begin
  if not StandardUnopened(F) then
    Exit;
  F^.IsText := True;
  F^.IsDevice := True;
  if F^.CodePage = 0 then
    F^.CodePage := CP_UTF8;
  F^.Flags := tfCRLF;
  F^.RecSize := 1;
  F^.Name := '';
  if F = _PFileRec(@Input) then
  begin
    F^.Handle := THandle(GetStdHandle(StdInputHandle));
    F^.Mode := fmInput;
  end
  else
  begin
    if F = _PFileRec(@ErrOutput) then
      F^.Handle := THandle(GetStdHandle(StdErrorHandle))
    else
      F^.Handle := THandle(GetStdHandle(StdOutputHandle));
    F^.Mode := fmOutput;
  end;
  F^.CharDevice := GetFileType(Pointer(F^.Handle)) = FileTypeChar;
  if F^.BufPtr = nil then
  begin
    F^.BufPtr := PAnsiChar(@F^.Buffer);
    F^.BufSize := SizeOf(TTextBuf);
  end;
  F^.BufPos := 0;
  F^.BufEnd := 0;
  F^.DecodedCount := 0;
  TextFunctions(F, F^.Mode);
end;

function FlushBuffer(F: _PFileRec): Integer; forward;

procedure FlushStandard;
begin
  if _PFileRec(@Output)^.Mode = fmOutput then
    FlushBuffer(_PFileRec(@Output));
  if _PFileRec(@ErrOutput)^.Mode = fmOutput then
    FlushBuffer(_PFileRec(@ErrOutput));
end;

{ A file to write to, checked: nil where it is not open for output (105, 103). Output and ErrOutput never opened are
  opened by the first byte written to them (TargetByte), as dcc64 37.0 opens them, a Write of nothing leaving them
  closed; Input is opened for reading (105). }
function OutputFile(F: _PFileRec): _PFileRec;
begin
  Result := nil;
  if (F <> _PFileRec(@Input)) and StandardUnopened(F) then
    Exit(F);
  if IsStandard(F) then
    OpenStandard(F);
  if (F^.Mode = fmOutput) or (F^.Mode = fmInOut) and not F^.IsText then
    Result := F
  else if (F^.Mode = fmInput) or (F^.Mode = fmInOut) then
    InOutRes := 105
  else
    InOutRes := 103;
end;

{ A text file to read from, checked: Input for nil; nil where it is not open for input (104, a closed or an unassigned
  one's too, as dcc64 37.0's). }
function InputFile(F: _PFileRec): _PFileRec;
begin
  Result := nil;
  if F = nil then
    F := _PFileRec(@Input);
  if IsStandard(F) then
    OpenStandard(F);
  if (F^.Mode = fmInput) or (F^.Mode = fmInOut) then
    Result := F
  else
    InOutRes := 104;
end;

{ A device driver's function called: its result, 0 for none, a non-zero one the I/O error's code. }
function DriverCall(F: _PFileRec; Func: Pointer): Integer;
begin
  Result := 0;
  if Func = nil then
    Exit;
  Result := TTextIOFunc(Func)(F^);
  if Result <> 0 then
    InOutRes := Result;
end;

{ A text file's buffer written to its handle, BufPos 0 after it: 101 where Windows writes less, 0 where it succeeds. }
function WriteBuffer(F: _PFileRec): Integer;
var
  Written: Cardinal;
begin
  Result := 0;
  if (F^.BufPtr <> nil) and (F^.BufPos > 0) and (F^.Mode = fmOutput) then
  begin
    if not WriteFile(Pointer(F^.Handle), F^.BufPtr, F^.BufPos, @Written, nil) or (Integer(Written) <> F^.BufPos) then
    begin
      Result := 101;
      InOutRes := 101;
    end;
    F^.BufPos := 0;
  end;
end;

{ A text file's buffer emptied: written to its handle (WriteBuffer); a device driver's given to its InOutFunc, however
  much it holds, as Delphi's, and so one a program set (CallsInOut). The I/O error's code, 0 where it succeeds. }
function FlushBuffer(F: _PFileRec): Integer;
begin
  Result := 0;
  if CallsInOut(F) then
  begin
    if (F^.Mode = fmOutput) or (F^.Mode = fmInOut) then
      Result := DriverCall(F, F^.InOutFunc);
    Exit;
  end;
  Result := WriteBuffer(F);
end;

{ A byte into the file's buffer, emptied once it is full; 101 where it is full still (a device driver's InOutFunc that
  left it so, or no buffer). Output or ErrOutput opened first where it never was (OutputFile). No WriteTarget while an
  InOutFunc a program set (CallsInOut) runs, which may write to another file or to Output, kept after it. }
procedure TargetByte(B: Byte);
var
  Target: _PFileRec;
begin
  if WriteTarget^.OpenFunc = nil then
    OpenStandard(WriteTarget);
  if WriteTarget^.BufPos >= WriteTarget^.BufSize then
  begin
    InOutRes := 101;
    Exit;
  end;
  PByte(WriteTarget^.BufPtr + WriteTarget^.BufPos)^ := B;
  Inc(WriteTarget^.BufPos);
  if WriteTarget^.BufPos >= WriteTarget^.BufSize then
  begin
    Target := WriteTarget;
    WriteTarget := nil;
    FlushBuffer(Target);
    WriteTarget := Target;
  end;
end;

{ A code point in the code page Write's text goes to (WritePage), as Windows converts it. }
procedure TargetCode(Code: Cardinal);
var
  Units: array[0..1] of Char;
  Bytes: array[0..7] of Byte;
  Count, Made, I: Integer;
begin
  if Code >= $10000 then
  begin
    Units[0] := Char($D800 + ((Code - $10000) shr 10));
    Units[1] := Char($DC00 + ((Code - $10000) and $3FF));
    Count := 2;
  end
  else
  begin
    Units[0] := Char(Code);
    Count := 1;
  end;
  Made := WideCharToMultiByte(WritePage, 0, @Units[0], Count, @Bytes[0], 8, nil, nil);
  for I := 0 to Made - 1 do
    WriteByte(Bytes[I]);
end;

{ The code page Write's text goes to: its file's, and for Write without a file Output's, UTF-8 unless SetTextCodePage
  gave it another, as dcc64 37.0's Write converts to Output's (TO-DO-PAS "Native Pascal: WriteLn of an AnsiString's
  Non-ASCII Bytes"); UTF-8 for Str's text and where Output was never opened, Output's and ErrOutput's as they will be
  opened (OpenStandard) where they never were. }
function WritePage: Word;
begin
  if WriteTarget <> nil then
  begin
    Result := WriteTarget^.CodePage;
    if (Result = 0) and StandardUnopened(WriteTarget) then
      Result := CP_UTF8;
  end
  else if StrCollecting or (_PFileRec(@Output)^.Mode = 0) or (_PFileRec(@Output)^.CodePage = 0) and StandardUnopened(_PFileRec(@Output)) then
    Result := CP_UTF8
  else
    Result := _PFileRec(@Output)^.CodePage;
end;

{ The bytes a string's text takes in the code page Write's text goes to (WritePage), which its width counts, as dcc64
  37.0's Write pads a string (TO-DO-PAS "Native Pascal: WriteLn of an AnsiString's Non-ASCII Bytes"): UTF-8's (a
  surrogate pair's 4, a surrogate alone's 3, U+FFFD's), or another code page's as Windows converts the text. }
function WriteBytes(const S: string): Integer;
var
  Page: Word;
  I, Count, Code: Integer;
begin
  Count := Length(S);
  Page := WritePage;
  if Page <> CP_UTF8 then
  begin
    if Count = 0 then
      Result := 0
    else
      Result := WideCharToMultiByte(Page, 0, PChar(S), Count, nil, 0, nil, nil);
    Exit;
  end;
  Result := 0;
  I := 1;
  while I <= Count do
  begin
    Code := Ord(S[I]);
    if Code < $80 then
      Inc(Result)
    else if Code < $800 then
      Inc(Result, 2)
    else if (Code >= $D800) and (Code <= $DBFF) and (I < Count) and (Ord(S[I + 1]) >= $DC00) and (Ord(S[I + 1]) <= $DFFF) then
    begin
      Inc(Result, 4);
      Inc(I);
    end
    else
      Inc(Result, 3);
    Inc(I);
  end;
end;

{ Write's routines for a file: the console's, its text sent to the file's buffer. }
procedure _FWriteChar(F: _PFileRec; C: Char; Width: Integer);
begin
  WriteTarget := OutputFile(F);
  if WriteTarget <> nil then
    _WriteChar(C, Width);
  WriteTarget := nil;
end;

procedure _FWriteString(F: _PFileRec; const S: string; Width: Integer);
begin
  WriteTarget := OutputFile(F);
  if WriteTarget <> nil then
    _WriteString(S, Width);
  WriteTarget := nil;
end;

procedure _FWriteAnsiChar(F: _PFileRec; const S: string; Width: Integer);
begin
  WriteTarget := OutputFile(F);
  if WriteTarget <> nil then
    _WriteAnsiChar(S, Width);
  WriteTarget := nil;
end;

procedure _FWriteBoolean(F: _PFileRec; B: Boolean; Width: Integer);
begin
  WriteTarget := OutputFile(F);
  if WriteTarget <> nil then
    _WriteBoolean(B, Width);
  WriteTarget := nil;
end;

procedure _FWriteInteger(F: _PFileRec; Value: Int64; Width: Integer);
begin
  WriteTarget := OutputFile(F);
  if WriteTarget <> nil then
    _WriteInteger(Value, Width);
  WriteTarget := nil;
end;

procedure _FWriteUnsigned(F: _PFileRec; Value: UInt64; Width: Integer);
begin
  WriteTarget := OutputFile(F);
  if WriteTarget <> nil then
    _WriteUnsigned(Value, Width);
  WriteTarget := nil;
end;

procedure _FWriteReal(F: _PFileRec; Value: Double; Width, Decimals: Integer);
begin
  WriteTarget := OutputFile(F);
  if WriteTarget <> nil then
    _WriteReal(Value, Width, Decimals);
  WriteTarget := nil;
end;

procedure _FWriteCurrency(F: _PFileRec; Value: Int64; Width, Decimals: Integer);
begin
  WriteTarget := OutputFile(F);
  if WriteTarget <> nil then
    _WriteCurrency(Value, Width, Decimals);
  WriteTarget := nil;
end;

procedure _FWriteComp(F: _PFileRec; Value: Int64; Width, Decimals: Integer);
begin
  WriteTarget := OutputFile(F);
  if WriteTarget <> nil then
    _WriteComp(Value, Width, Decimals);
  WriteTarget := nil;
end;

procedure _FWriteLine(F: _PFileRec);
begin
  WriteTarget := OutputFile(F);
  if WriteTarget <> nil then
    _WriteLine;
  WriteTarget := nil;
end;

{ The end of a Write to a file: a character device's written out at once, as Delphi's, and where the program does not
  hold its output (_HoldOutput), the console's however it is redirected; a device driver's FlushFunc called, and one a
  program set (CallsFlush). }
procedure _FWriteEnd(F: _PFileRec);
begin
  if CallsFlush(F) then
  begin
    if (F^.Mode = fmOutput) or (F^.Mode = fmInOut) then
      DriverCall(F, F^.FlushFunc);
  end
  else
    TextFlush(F^);
end;

function IOResult: Integer;
begin
  Result := InOutRes;
  InOutRes := 0;
end;

procedure _IOCheck;
var
  Code: Integer;
begin
  if InOutRes = 0 then
    Exit;
  Code := InOutRes;
  InOutRes := 0;
  if Assigned(_IOErrorProc) then
    _IOErrorProc(Code)
  else
  begin
    WriteRuntimeError(Code);
    _Halt(Code);
  end;
end;

procedure _AssignFile(F: _PFileRec; const Name: string; CodePage: Word);
begin
  F^.Handle := 0;
  F^.Mode := fmClosed;
  F^.RecSize := 128;
  { Without a code page, DefaultSystemCodePage, as dcc64 37.0's AssignFile gives a file (GetTextCodePage). }
  if CodePage = 0 then
    F^.CodePage := RealCodePage(0)
  else
    F^.CodePage := CodePage;
  F^.IsText := False;
  F^.IsDevice := False;
  F^.CharDevice := False;
  if DefaultTextLineBreakStyle = tlbsCRLF then
    F^.Flags := tfCRLF
  else
    F^.Flags := 0;
  F^.Name := Name;
  F^.BufPtr := PAnsiChar(@F^.Buffer);
  F^.BufSize := SizeOf(TTextBuf);
  F^.BufPos := 0;
  F^.BufEnd := 0;
  F^.DecodedCount := 0;
  F^.OpenFunc := @TextOpen;
  F^.InOutFunc := nil;
  F^.FlushFunc := nil;
  F^.CloseFunc := nil;
end;

{ Reset, Rewrite and Append of a text file whose device driver a program set (OpenFunc, its Mode closed or open): closed
  first where it is open, then opened by its OpenFunc in Mode, as Delphi's; False for any other file. }
function DriverOpened(F: _PFileRec; Mode: Integer): Boolean;
begin
  Result := IsDriver(F) and (F^.Mode >= fmClosed) and (F^.Mode <= fmInOut);
  if not Result then
    Exit;
  if F^.Mode <> fmClosed then
    _CloseFile(F);
  F^.Mode := Mode;
  F^.IsText := True;
  F^.IsDevice := False;
  F^.CharDevice := False;
  F^.RecSize := 1;
  F^.DecodedCount := 0;
  DriverCall(F, F^.OpenFunc);
end;

{ A file opened as asked, closed first where it is open; the console's for a name of ''; Windows' error where it fails
  (2 for a file not found, 3 for a path, 5 for access denied, 32 for a file another open denies); 102 where AssignFile was
  not called. A text file is shared for reading only, as dcc64 37.0 opens it (TO-DO-PAS "Native Pascal: A Text File Being
  Rewritten Opened by No Other Reader"): while one is open, no other open that writes it succeeds, and while one is
  written, no other text file's (32); a typed or an untyped file is shared for reading and writing. }
procedure OpenFile(F: _PFileRec; Kind, RecSize: Integer; Access, Creation: Cardinal; Mode: Integer);
var
  Handle: Pointer;
  Share: Cardinal;
begin
  if F^.Mode = 0 then
  begin
    InOutRes := 102;
    Exit;
  end;
  { Closed first, Mode fmClosed after it though a CloseFunc a program set left it open, as dcc64 37.0's. }
  if F^.Mode <> fmClosed then
  begin
    _CloseFile(F);
    F^.Mode := fmClosed;
  end;
  F^.IsText := Kind = 0;
  if Kind = 0 then
    F^.RecSize := 1
  else if RecSize > 0 then
    F^.RecSize := RecSize
  else
    F^.RecSize := 128;
  if F^.IsText then
    TextFunctions(F, Mode);
  if F^.Name = '' then
  begin
    F^.IsDevice := True;
    if Mode = fmInput then
      Handle := GetStdHandle(StdInputHandle)
    else
      Handle := GetStdHandle(StdOutputHandle);
  end
  else
  begin
    F^.IsDevice := False;
    if Kind = 0 then
      Share := 1
    else
      Share := 3;
    Handle := CreateFileW(PChar(F^.Name), Access, Share, nil, Creation, $80, nil);
    if NativeInt(Handle) = -1 then
    begin
      InOutRes := GetLastError;
      Exit;
    end;
  end;
  F^.Handle := THandle(Handle);
  F^.Mode := Mode;
  F^.CharDevice := F^.IsText and (GetFileType(Handle) = FileTypeChar);
  if F^.IsText and (F^.BufPtr = nil) then
  begin
    F^.BufPtr := PAnsiChar(@F^.Buffer);
    F^.BufSize := SizeOf(TTextBuf);
  end;
  F^.BufPos := 0;
  F^.BufEnd := 0;
  F^.DecodedCount := 0;
end;

{ Reset of a typed or an untyped file by FileMode's low two bits, as dcc64 37.0's (TO-DO-PAS "Native Pascal: A Typed File
  Reset With FileMode 0 Opened for Reading"): 0 for reading (fmInput), 1 for writing (fmOutput), 2 and 3 for both
  (fmInOut). }
procedure _ResetFile(F: _PFileRec; Kind, RecSize: Integer);
begin
  if (Kind = 0) and DriverOpened(F, fmInput) then
    Exit;
  if Kind = 0 then
    OpenFile(F, Kind, RecSize, GenericRead, OpenExisting, fmInput)
  else if FileMode and 3 = 0 then
    OpenFile(F, Kind, RecSize, GenericRead, OpenExisting, fmInput)
  else if FileMode and 3 = 1 then
    OpenFile(F, Kind, RecSize, GenericWrite, OpenExisting, fmOutput)
  else
    OpenFile(F, Kind, RecSize, GenericRead or GenericWrite, OpenExisting, fmInOut);
end;

procedure _RewriteFile(F: _PFileRec; Kind, RecSize: Integer);
begin
  if (Kind = 0) and DriverOpened(F, fmOutput) then
    Exit;
  if Kind = 0 then
    OpenFile(F, Kind, RecSize, GenericWrite, CreateAlways, fmOutput)
  else
    OpenFile(F, Kind, RecSize, GenericRead or GenericWrite, CreateAlways, fmInOut);
end;

procedure _AppendFile(F: _PFileRec);
begin
  if DriverOpened(F, fmInOut) then
    Exit;
  OpenFile(F, 0, 1, GenericWrite, OpenExisting, fmOutput);
  if (F^.Mode = fmOutput) and not F^.IsDevice then
    SetFilePointerEx(Pointer(F^.Handle), 0, nil, 2);
end;

procedure _CloseFile(F: _PFileRec);
var
  Code: Integer;
begin
  { Input never opened left as it is, without an error, where Output and ErrOutput never opened are 103, as dcc64
    37.0's (TO-DO-PAS "Native Pascal: The Standard Files Opened on First Use, as dcc64"). }
  if (F = _PFileRec(@Input)) and StandardUnopened(F) then
    Exit;
  if (F^.Mode <> fmInput) and (F^.Mode <> fmOutput) and (F^.Mode <> fmInOut) then
  begin
    InOutRes := 103;
    Exit;
  end;
  Code := FlushBuffer(F);
  { A device driver's, and a file whose InOutFunc or CloseFunc a program set (CallsInOut, CallsClose): its CloseFunc after
    InOutFunc, unless that failed, which leaves the file open; its Mode as CloseFunc leaves it, as Delphi's. }
  if CallsInOut(F) or CallsClose(F) then
  begin
    if Code <> 0 then
      Exit;
    if CallsClose(F) then
    begin
      DriverCall(F, F^.CloseFunc);
      Exit;
    end;
  end;
  { Input, Output and ErrOutput open on the console stay open, their buffers written out, as dcc64 37.0's. }
  if IsStandard(F) and F^.IsDevice then
    Exit;
  if not F^.IsDevice then
    CloseHandle(Pointer(F^.Handle));
  F^.Mode := fmClosed;
end;

{ Erase and Rename: Windows' error, 102 where AssignFile was not called, as dcc64 37.0's. }
procedure _EraseFile(F: _PFileRec);
begin
  if F^.Mode = 0 then
    InOutRes := 102
  else if not DeleteFileW(PChar(F^.Name)) then
    InOutRes := GetLastError;
end;

procedure _RenameFile(F: _PFileRec; const NewName: string);
begin
  if F^.Mode = 0 then
    InOutRes := 102
  else if MoveFileW(PChar(F^.Name), PChar(NewName)) then
    F^.Name := NewName
  else
    InOutRes := GetLastError;
end;

function Flush(var T: Text): Integer;
var
  F: _PFileRec;
begin
  Result := 0;
  F := _PFileRec(@T);
  { Input, Output or ErrOutput never opened left so, without an error, as dcc64 37.0's. }
  if StandardUnopened(F) then
    Exit;
  if (F^.Mode = fmOutput) or (F^.Mode = fmInOut) then
    Result := FlushBuffer(F)
  else if F^.Mode <> fmInput then
  begin
    Result := 103;
    InOutRes := 103;
  end;
end;

{ A folder's routine's failure: Windows' error as the I/O error (the routines run while one is set, as the file routines
  do). Each overload calls Windows itself, none the other: the compiler calls _IOCheck after a call of any of them, in
  System too (Lowerer.Files.cs' IsIOChecked). }
procedure FolderError(Done: LongBool);
begin
  if not Done then
    InOutRes := GetLastError;
end;

procedure ChDir(const S: string);
begin
  FolderError(SetCurrentDirectoryW(PChar(S)));
end;

procedure ChDir(P: PChar);
begin
  FolderError(SetCurrentDirectoryW(P));
end;

procedure MkDir(const S: string);
begin
  FolderError(CreateDirectoryW(PChar(S), nil));
end;

procedure MkDir(P: PChar);
begin
  FolderError(CreateDirectoryW(P, nil));
end;

procedure RmDir(const S: string);
begin
  FolderError(RemoveDirectoryW(PChar(S)));
end;

procedure RmDir(P: PChar);
begin
  FolderError(RemoveDirectoryW(P));
end;

function _GetDir(Drive: Integer): string;
var
  Buffer: array[0..1023] of Char;
  Name: string;
  Count: Integer;
begin
  if Drive = 0 then
    Count := Integer(GetCurrentDirectoryW(Length(Buffer), @Buffer[0]))
  else
  begin
    Name := Char(Drive + 64) + ':';
    Count := Integer(GetFullPathNameW(PChar(Name), Length(Buffer), @Buffer[0], nil));
  end;
  if (Count <= 0) or (Count >= Length(Buffer)) then
    Exit('');
  SetString(Result, PChar(@Buffer[0]), Count);
end;

procedure SetLineBreakStyle(var T: Text; Style: TTextLineBreakStyle);
var
  F: _PFileRec;
begin
  F := _PFileRec(@T);
  if F^.Mode <> fmClosed then
    InOutRes := 107
  else if Style = tlbsCRLF then
    F^.Flags := F^.Flags or tfCRLF
  else
    F^.Flags := F^.Flags and not tfCRLF;
end;

procedure SetTextCodePage(var T: Text; CodePage: Word);
begin
  _PFileRec(@T)^.CodePage := CodePage;
end;

function GetTextCodePage(var T: Text): Word;
begin
  Result := _PFileRec(@T)^.CodePage;
end;

{ A text file's buffer filled from its handle, BufPos 0, BufEnd the bytes read, 0 at the file's end, as dcc64 37.0's
  InOutFunc leaves it. }
procedure FillBuffer(F: _PFileRec);
var
  Count: Cardinal;
begin
  F^.BufPos := 0;
  F^.BufEnd := 0;
  if not ReadFile(Pointer(F^.Handle), F^.BufPtr, F^.BufSize, @Count, nil) then
    Count := 0;
  F^.BufEnd := Count;
end;

{ The next byte of a text file; read into its buffer where it is used up (FillBuffer, or the InOutFunc a program set,
  CallsInOut), a device driver's filled by its InOutFunc (-1, its end, where that leaves none). At the file's end the
  buffer holds a #26, BufEnd 1, as dcc64 37.0's reads leave it (TO-DO-PAS "Native Pascal: A Text File's Buffer at Its End
  and Output's Buffer for Write Without a File"), which they take as the #26 a file holds. }
function PeekByte(F: _PFileRec): Integer;
begin
  if F^.BufPos >= F^.BufEnd then
  begin
    if IsDriver(F) then
    begin
      if (DriverCall(F, F^.InOutFunc) <> 0) or (F^.BufPos >= F^.BufEnd) then
        Exit(-1);
    end
    else
    begin
      if CallsInOut(F) then
        DriverCall(F, F^.InOutFunc)
      else
        FillBuffer(F);
      if F^.BufPos >= F^.BufEnd then
      begin
        F^.BufPtr^ := #26;
        F^.BufPos := 0;
        F^.BufEnd := 1;
      end;
    end;
  end;
  Result := PByte(F^.BufPtr + F^.BufPos)^;
end;

{ OpenFunc: the file opened for its Mode, as Reset, Rewrite and Append open it (fmInOut for writing at its end, Mode
  fmOutput after it), its I/O error's code given, InOutRes left. }
function TextOpen(var F: TTextRec): Integer;
var
  Mode, Kept: Integer;
begin
  Mode := F.Mode;
  F.Mode := fmClosed;
  Kept := InOutRes;
  InOutRes := 0;
  if Mode = fmInput then
    OpenFile(@F, 0, 1, GenericRead, OpenExisting, fmInput)
  else if Mode = fmOutput then
    OpenFile(@F, 0, 1, GenericWrite, CreateAlways, fmOutput)
  else
  begin
    OpenFile(@F, 0, 1, GenericWrite, OpenExisting, fmOutput);
    if (F.Mode = fmOutput) and not F.IsDevice then
      SetFilePointerEx(Pointer(F.Handle), 0, nil, 2);
  end;
  Result := InOutRes;
  InOutRes := Kept;
end;

{ InOutFunc of a file open for input: its buffer filled (FillBuffer). }
function TextIn(var F: TTextRec): Integer;
begin
  FillBuffer(@F);
  Result := 0;
end;

{ InOutFunc of a file open for output: its buffer written out (WriteBuffer). }
function TextOut(var F: TTextRec): Integer;
begin
  Result := WriteBuffer(@F);
end;

{ FlushFunc, which ends each Write and WriteLn: a character device's buffer written out at once, as Delphi's, and where
  the program does not hold its output (_HoldOutput), the console's however it is redirected; any other file's left. }
function TextFlush(var F: TTextRec): Integer;
begin
  Result := 0;
  if (F.CharDevice or F.IsDevice and not HoldingOutput) and (F.Mode = fmOutput) then
    Result := WriteBuffer(@F);
end;

{ CloseFunc: the file's handle closed, its buffer left, Mode fmClosed. }
function TextClose(var F: TTextRec): Integer;
begin
  if not F.IsDevice then
    CloseHandle(Pointer(F.Handle));
  F.Mode := fmClosed;
  Result := 0;
end;

{ False while a text file in UTF-8 holds characters decoded and not yet read (ReadSequence), else at a #26 and at the
  end. }
function _Eof(F: _PFileRec): Boolean;
var
  B: Integer;
begin
  F := InputFile(F);
  if F = nil then
    Exit(True);
  if F^.DecodedCount > 0 then
    Exit(False);
  B := PeekByte(F);
  Result := (B < 0) or (B = 26);
end;

{ True at a #26, at the end and at the character that ends a line by the file's line break style, CR where its Flags
  have tfCRLF, LF where they do not, as dcc64 37.0's Eoln takes them (TO-DO-PAS "Native Pascal: A UTF-8 Text File's
  Characters Beyond the BMP, ToJSON's Escapes and System's Code Page Constants, as dcc64"): the first of the characters a
  text file in UTF-8 holds decoded (ReadSequence), else the next byte. }
function _Eoln(F: _PFileRec): Boolean;
var
  B, LineEnd: Integer;
begin
  F := InputFile(F);
  if F = nil then
    Exit(True);
  if F^.DecodedCount > 0 then
    B := Ord(F^.Decoded[0])
  else
    B := PeekByte(F);
  if F^.Flags and tfCRLF <> 0 then
    LineEnd := 13
  else
    LineEnd := 10;
  Result := (B < 0) or (B = 26) or (B = LineEnd);
end;

{ Bytes in a text file's code page as a string. }
function DecodeBytes(F: _PFileRec; const Bytes: array of Byte; Count: Integer): string;
var
  Made: Integer;
begin
  Result := '';
  if Count = 0 then
    Exit;
  SetLength(Result, Count);
  Made := MultiByteToWideChar(F^.CodePage, 0, @Bytes[0], Count, _StrUnique(Result), Count);
  SetLength(Result, Made);
end;

{ The characters of a text file in UTF-8 that one read decodes and another takes, as dcc64 37.0 keeps them (TO-DO-PAS
  "Native Pascal: A UTF-8 Text File's Characters Beyond the BMP, ToJSON's Escapes and System's Code Page Constants, as
  dcc64"), the file's Decoded, DecodedCount of them, of a kind that says which reads take them: DecodedChar, what follows
  the character a Char's Read took of a sequence (the second half of a pair, a byte after a sequence cut short), which a
  Char's Read takes and every other read drops; DecodedAll, a sequence cut short by a #26 (ReadSequence's Ended) that
  stopped ReadLn, a read of a number or an AnsiChar's Read, which every read takes; DecodedAnsi, what follows a character
  a read of a number or an AnsiChar's took of those, and the second half of a pair an AnsiChar's Read took the first of,
  which those and a string's Read take and a Char's Read drops; DecodedFresh and DecodedEnded, a sequence PeekAnsi read,
  and one cut short, which gives the end first. While they hold any, Eof is False and Eoln looks at the first. }
const
  DecodedChar = 1;
  DecodedAll = 2;
  DecodedAnsi = 3;
  DecodedFresh = 4;
  DecodedEnded = 5;

{ The bytes a UTF-8 sequence takes by its first: 2 for $C2 to $DF, 3 for $E0 to $EF, 4 for $F0 to $F4, 1 for any other,
  as dcc64 37.0 reads a text file in UTF-8. }
function SequenceLength(B: Integer): Integer;
begin
  if (B >= $C2) and (B <= $DF) then
    Result := 2
  else if (B >= $E0) and (B <= $EF) then
    Result := 3
  else if (B >= $F0) and (B <= $F4) then
    Result := 4
  else
    Result := 1;
end;

{ A UTF-8 sequence of a text file from its first byte, Lead, read already: the bytes its first says it takes, whatever
  they are, decoded as Windows decodes them (U+FFFD for what is not UTF-8), as dcc64 37.0 reads one. A #26 among them,
  the file's or its end's, is left where it is and stands for the bytes after it too (Ended). }
function ReadSequence(F: _PFileRec; Lead: Integer; var Ended: Boolean): string;
var
  Bytes: array[0..3] of Byte;
  Count, Wanted, B: Integer;
begin
  Bytes[0] := Lead;
  Count := 1;
  Ended := False;
  Wanted := SequenceLength(Lead);
  while Count < Wanted do
  begin
    B := 26;
    if not Ended then
    begin
      B := PeekByte(F);
      if B < 0 then
        B := 26;
      Ended := B = 26;
      if not Ended then
        Inc(F^.BufPos);
    end;
    Bytes[Count] := B;
    Inc(Count);
  end;
  Result := DecodeBytes(F, Bytes, Count);
  if Result = '' then
    Result := #$FFFD;
end;

{ The characters of S from its From-th kept as the file's decoded ones, of Kind. }
procedure KeepDecoded(F: _PFileRec; const S: string; From: Integer; Kind: Byte);
var
  I: Integer;
begin
  F^.DecodedCount := 0;
  F^.DecodedKind := Kind;
  for I := From to Length(S) do
    if F^.DecodedCount < 4 then
    begin
      F^.Decoded[F^.DecodedCount] := S[I];
      Inc(F^.DecodedCount);
    end;
end;

{ The first of the file's decoded characters dropped, the others after it of Kind. }
procedure DropDecoded(F: _PFileRec; Kind: Byte);
var
  I: Integer;
begin
  for I := 1 to F^.DecodedCount - 1 do
    F^.Decoded[I - 1] := F^.Decoded[I];
  F^.DecodedCount := F^.DecodedCount - 1;
  F^.DecodedKind := Kind;
end;

{ The first of the file's decoded characters, taken, the others after it of Kind. }
function TakeDecoded(F: _PFileRec; Kind: Byte): Char;
begin
  Result := F^.Decoded[0];
  DropDecoded(F, Kind);
end;

{ A character as the system's ANSI code page writes it, Windows' nearest ('ı' as 'i', a fullwidth '１' as '1'), '?'
  where there is none, as dcc64 37.0's reads of an AnsiChar and of a number take a character of a text file in UTF-8. }
function AnsiOf(C: Char): Char;
var
  B: Byte;
begin
  if Ord(C) < $80 then
    Exit(C);
  B := Ord('?');
  if WideCharToMultiByte(RealCodePage(0), 0, @C, 1, @B, 1, nil, nil) <> 1 then
    B := Ord('?');
  Result := Char(B);
end;

{ The next character of a text file in UTF-8 as an AnsiChar's Read and a read of a number take it, as dcc64 37.0's do,
  not taken: the first of the decoded ones those reads take (a Char's Read's dropped), else the next byte's, else the
  sequence it begins, read and kept (DecodedFresh), its first character as the ANSI code page writes it (AnsiOf); #26 at
  the end, and for a sequence cut short by a #26, which is kept (DecodedEnded). }
function PeekAnsi(F: _PFileRec): Char;
var
  B: Integer;
  S: string;
  Ended: Boolean;
begin
  if (F^.DecodedCount > 0) and (F^.DecodedKind = DecodedChar) then
    F^.DecodedCount := 0;
  if F^.DecodedCount > 0 then
  begin
    if F^.DecodedKind = DecodedEnded then
      Exit(#26);
    Exit(AnsiOf(F^.Decoded[0]));
  end;
  B := PeekByte(F);
  if B < 0 then
    Exit(#26);
  if B < $80 then
    Exit(Char(B));
  Inc(F^.BufPos);
  S := ReadSequence(F, B, Ended);
  if Ended then
  begin
    KeepDecoded(F, S, 1, DecodedEnded);
    Exit(#26);
  end;
  KeepDecoded(F, S, 1, DecodedFresh);
  Result := AnsiOf(S[1]);
end;

{ The character PeekAnsi gave, taken: a byte; the first of the decoded ones, the others left for an AnsiChar's Read, a
  read of a number and a string's Read (DecodedAnsi); of a sequence PeekAnsi read, its first character, the others
  dropped but the second half of a pair, kept as the ANSI code page writes it; of one cut short, the #26 after it. }
procedure TakeAnsi(F: _PFileRec);
begin
  if (F^.DecodedCount = 0) or (F^.DecodedKind = DecodedEnded) then
  begin
    if F^.DecodedCount > 0 then
      F^.DecodedKind := DecodedAll;
    if PeekByte(F) >= 0 then
      Inc(F^.BufPos);
  end
  else if F^.DecodedKind = DecodedFresh then
  begin
    if (F^.DecodedCount >= 2) and (F^.Decoded[0] >= #$D800) and (F^.Decoded[0] <= #$DBFF) and (F^.Decoded[1] >= #$DC00)
      and (F^.Decoded[1] <= #$DFFF) then
    begin
      F^.Decoded[0] := AnsiOf(F^.Decoded[1]);
      F^.DecodedCount := 1;
      F^.DecodedKind := DecodedAnsi;
    end
    else
      F^.DecodedCount := 0;
  end
  else
    DropDecoded(F, DecodedAnsi);
end;

{ A Char's or an AnsiChar's Read (Wide False) of a text file. A Char's read of a #26 skips the byte after it too, past
  the buffer's end where the #26 ends it, as dcc64 37.0's. In UTF-8 a Char's Read takes the decoded characters a Char's
  Read or a stopped read left (DecodedChar, DecodedAll), else reads the sequence a byte from $80 begins (ReadSequence),
  takes its first character and keeps the others for the next Char's Read, as dcc64 37.0's does: a character outside
  the BMP is its two halves, a sequence cut short U+FFFD and what Windows makes of the bytes it took; an AnsiChar's Read
  takes the character PeekAnsi gives (TO-DO-PAS "Native Pascal: A UTF-8 Text File's Characters Beyond the BMP, ToJSON's
  Escapes and System's Code Page Constants, as dcc64"). }
function _ReadChar(F: _PFileRec; Wide: Boolean): Char;
var
  B: Integer;
  Bytes: array[0..0] of Byte;
  S: string;
  Ended: Boolean;
begin
  F := InputFile(F);
  if F = nil then
    Exit(#0);
  if (F^.CodePage = CP_UTF8) and not Wide then
  begin
    Result := PeekAnsi(F);
    TakeAnsi(F);
    Exit;
  end;
  if (F^.CodePage = CP_UTF8) and (F^.DecodedCount > 0) then
  begin
    if F^.DecodedKind <> DecodedAnsi then
      Exit(TakeDecoded(F, DecodedChar));
    F^.DecodedCount := 0;
  end;
  B := PeekByte(F);
  if B < 0 then
    Exit(#26);
  Inc(F^.BufPos);
  if (B = 26) and Wide then
    Inc(F^.BufPos);
  if B < $80 then
    Exit(Char(B));
  if F^.CodePage = CP_UTF8 then
  begin
    S := ReadSequence(F, B, Ended);
    KeepDecoded(F, S, 2, DecodedChar);
    Exit(S[1]);
  end;
  Bytes[0] := B;
  S := DecodeBytes(F, Bytes, 1);
  if S = '' then
    Result := '?'
  else
    Result := S[1];
end;

{ The characters before the end of the line, which is left: in UTF-8 after the decoded ones a stopped read, a read of
  a number or an AnsiChar's Read left (a Char's Read's dropped), as dcc64 37.0's (TO-DO-PAS "Native Pascal: A UTF-8 Text
  File's Characters Beyond the BMP, ToJSON's Escapes and System's Code Page Constants, as dcc64"). }
function _ReadString(F: _PFileRec): string;
var
  Bytes: array of Byte;
  Count, B, I: Integer;
  Kept: string;
begin
  Result := '';
  F := InputFile(F);
  if F = nil then
    Exit;
  Kept := '';
  if (F^.DecodedCount > 0) and (F^.DecodedKind <> DecodedChar) then
    for I := 0 to F^.DecodedCount - 1 do
      Kept := Kept + F^.Decoded[I];
  F^.DecodedCount := 0;
  Count := 0;
  SetLength(Bytes, 64);
  while True do
  begin
    B := PeekByte(F);
    if (B < 0) or (B = 26) or (B = 13) or (B = 10) then
      Break;
    if Count = Length(Bytes) then
      SetLength(Bytes, Count * 2);
    Bytes[Count] := B;
    Inc(Count);
    Inc(F^.BufPos);
  end;
  Result := Kept + DecodeBytes(F, Bytes, Count);
end;

{ The next word of a text file after the blanks and line ends before it, for Read of a number; '' at its end. Its first
  Limit characters only, the rest left for the next read, as dcc64 37.0 reads 32 of an integer's and 64 of a real's
  (TO-DO-PAS "Native Pascal: A Number Read From a Text File Whose Word Is Not a Number, as dcc64"). In UTF-8 its
  characters are those PeekAnsi gives, as the ANSI code page writes them, a sequence cut short by a #26 ending it as the
  end does (kept for the next read, DecodedAll), and the end drops the decoded characters it finds, as dcc64 37.0's
  (TO-DO-PAS "Native Pascal: A UTF-8 Text File's Characters Beyond the BMP, ToJSON's Escapes and System's Code Page
  Constants, as dcc64"). }
function ReadWord(F: _PFileRec; Limit: Integer): string;
var
  B: Integer;
  C: Char;
begin
  Result := '';
  if F^.CodePage = CP_UTF8 then
  begin
    C := PeekAnsi(F);
    while (C <> #26) and (C <= ' ') do
    begin
      TakeAnsi(F);
      C := PeekAnsi(F);
    end;
    if (C = #26) and (F^.DecodedKind <> DecodedEnded) then
      F^.DecodedCount := 0;
    while (C > ' ') and (Length(Result) < Limit) do
    begin
      Result := Result + C;
      TakeAnsi(F);
      C := PeekAnsi(F);
    end;
    if (F^.DecodedCount > 0) and (F^.DecodedKind = DecodedEnded) then
      F^.DecodedKind := DecodedAll;
    Exit;
  end;
  B := PeekByte(F);
  while (B >= 0) and (B <> 26) and (B <= 32) do
  begin
    Inc(F^.BufPos);
    B := PeekByte(F);
  end;
  while (B > 32) and (Length(Result) < Limit) do
  begin
    Result := Result + Char(B);
    Inc(F^.BufPos);
    B := PeekByte(F);
  end;
end;

{ The kinds of integer a text file's Read gives, as dcc64 37.0's: within 32 bits, within 64, and unsigned within 64. }
const
  ReadsInt32 = 0;
  ReadsInt64 = 1;
  ReadsUInt64 = 2;

{ An integer's word as dcc64 37.0's Read takes it (TO-DO-PAS "Native Pascal: A Number Read From a Text File Whose Word
  Is Not a Number, as dcc64"), into Value's bits (Kind's 32 or 64), False where it is not one: a sign, then hexadecimal
  digits after $, x or 0x, else decimal ones; the value of the digits before a character that is no digit, the sign
  applied, where a word has one; nothing after the sign or a prefix 0. Decimal digits stop before the one that would
  overflow the signed product by 10 (300000000 of 3000000000 in 32 bits), the sum wrapping, and the value is no number
  where its sign is not the word's (2147483648 in 32 bits, -2147483648 of it); unsigned, before the one that would
  overflow the value; hexadecimal digits, before the one past the type's bits, wrapping into the sign ($FFFFFFFF -1 in 32
  bits). An unsigned value of a word with a minus is 0 but for -0. }
function IntegerOfWord(const S: string; Kind: Integer; var Value: UInt64): Boolean;
var
  I, Digit: Integer;
  Negative, Hex: Boolean;
  V, HexLimit: UInt64;
begin
  V := 0;
  I := 1;
  Negative := False;
  if (I <= Length(S)) and ((S[I] = '-') or (S[I] = '+')) then
  begin
    Negative := S[I] = '-';
    Inc(I);
  end;
  Hex := False;
  if (I <= Length(S)) and ((S[I] = '$') or (S[I] = 'x') or (S[I] = 'X')) then
  begin
    Hex := True;
    Inc(I);
  end
  else if (I < Length(S)) and (S[I] = '0') and ((S[I + 1] = 'x') or (S[I + 1] = 'X')) then
  begin
    Hex := True;
    Inc(I, 2);
  end;
  if Kind = ReadsInt32 then
    HexLimit := $0FFFFFFF
  else
    HexLimit := $0FFFFFFFFFFFFFFF;
  Result := I <= Length(S);
  while I <= Length(S) do
  begin
    case S[I] of
      '0'..'9': Digit := Ord(S[I]) - Ord('0');
      'a'..'f': Digit := Ord(S[I]) - Ord('a') + 10;
      'A'..'F': Digit := Ord(S[I]) - Ord('A') + 10;
    else
      Digit := 16;
    end;
    if (Digit > 15) or (Digit > 9) and not Hex then
    begin
      Result := False;
      Break;
    end;
    if Hex then
    begin
      if V > HexLimit then
      begin
        Result := False;
        Break;
      end;
      V := V * 16 + UInt64(Digit);
    end
    else if Kind = ReadsInt32 then
    begin
      if (Integer(V) > 214748364) or (Integer(V) < -214748364) then
      begin
        Result := False;
        Break;
      end;
      V := UInt64(Cardinal(Int64(Integer(V)) * 10 + Digit));
    end
    else if Kind = ReadsInt64 then
    begin
      if (Int64(V) > 922337203685477580) or (Int64(V) < -922337203685477580) then
      begin
        Result := False;
        Break;
      end;
      V := V * 10 + UInt64(Digit);
    end
    else
    begin
      if V > (High(UInt64) - UInt64(Digit)) div 10 then
      begin
        Result := False;
        Break;
      end;
      V := V * 10 + UInt64(Digit);
    end;
    Inc(I);
  end;
  if Kind = ReadsUInt64 then
  begin
    if Negative and (V <> 0) then
    begin
      V := 0;
      Result := False;
    end;
  end
  else if Kind = ReadsInt32 then
  begin
    if Negative then
      V := UInt64(Cardinal(-Int64(Integer(V))));
    if not Hex and (not Negative and (Integer(V) < 0) or Negative and (Integer(V) > 0)) then
      Result := False;
  end
  else
  begin
    if Negative then
      V := 0 - V;
    if not Hex and (not Negative and (Int64(V) < 0) or Negative and (Int64(V) > 0)) then
      Result := False;
  end;
  Value := V;
end;

{ The integer a text file's next word gives, of Kind, its first 32 characters read as dcc64 37.0 reads them; 0 at the
  end, I/O error 106 where it is not one. }
function ReadIntegerOf(F: _PFileRec; Kind: Integer): UInt64;
var
  S: string;
begin
  Result := 0;
  F := InputFile(F);
  if F = nil then
    Exit;
  S := ReadWord(F, 32);
  if (S <> '') and not IntegerOfWord(S, Kind, Result) then
    InOutRes := 106;
end;

function _ReadInteger32(F: _PFileRec): Integer;
begin
  Result := Integer(ReadIntegerOf(F, ReadsInt32));
end;

function _ReadInteger(F: _PFileRec): Int64;
begin
  Result := Int64(ReadIntegerOf(F, ReadsInt64));
end;

function _ReadUnsigned(F: _PFileRec): UInt64;
begin
  Result := ReadIntegerOf(F, ReadsUInt64);
end;

{ A real's word, its first 64 characters, as dcc64 37.0's Read takes it (TO-DO-PAS "Native Pascal: A Number Read From a
  Text File Whose Word Is Not a Number, as dcc64"): a sign, digits with a point among them or none (. and e5 are 0), an
  exponent after E of at least one digit, its value wrapping in 32 bits; the value of the start that is one, the sign
  applied (-0 for - alone), with I/O error 106 where the word is more, the sign alone, or E without a digit. The digits'
  value is the double nearest them (_DigitsToReal), an infinity above the greatest, and an infinity too where the
  exponent less the fraction's digits is 632 or more, of zero digits as of others, as dcc64 37.0 gives it. }
function _ReadReal(F: _PFileRec): Double;
var
  S: string;
  I, Exponent: Integer;
  Digits: _TDigits;
  Negative, ExponentNegative, Number: Boolean;
begin
  Result := 0;
  F := InputFile(F);
  if F = nil then
    Exit;
  S := ReadWord(F, 64);
  if S = '' then
    Exit;
  I := 1;
  Negative := False;
  if (S[I] = '-') or (S[I] = '+') then
  begin
    Negative := S[I] = '-';
    Inc(I);
  end;
  Number := I <= Length(S);
  _StartDigits(Digits);
  while (I <= Length(S)) and (S[I] >= '0') and (S[I] <= '9') do
  begin
    _AddDigit(Digits, Ord(S[I]) - Ord('0'), False);
    Inc(I);
  end;
  if (I <= Length(S)) and (S[I] = '.') then
  begin
    Inc(I);
    while (I <= Length(S)) and (S[I] >= '0') and (S[I] <= '9') do
    begin
      _AddDigit(Digits, Ord(S[I]) - Ord('0'), True);
      Inc(I);
    end;
  end;
  if (I <= Length(S)) and ((S[I] = 'e') or (S[I] = 'E')) then
  begin
    Inc(I);
    ExponentNegative := False;
    if (I <= Length(S)) and ((S[I] = '-') or (S[I] = '+')) then
    begin
      ExponentNegative := S[I] = '-';
      Inc(I);
    end;
    if (I <= Length(S)) and (S[I] >= '0') and (S[I] <= '9') then
    begin
      Exponent := 0;
      while (I <= Length(S)) and (S[I] >= '0') and (S[I] <= '9') do
      begin
        Exponent := Integer(Int64(Exponent) * 10 + Ord(S[I]) - Ord('0'));
        Inc(I);
      end;
      if ExponentNegative then
        Exponent := Integer(-Int64(Exponent));
      Digits.Exponent := Integer(Int64(Digits.Exponent) + Exponent);
    end
    else
      Number := False;
  end;
  if I <= Length(S) then
    Number := False;
  if Digits.Exponent >= 632 then
    Result := RealOfBits($7FF0000000000000)
  else
  begin
    if Digits.Exponent < -1000 then
      Digits.Exponent := -1000;
    Result := _DigitsToReal(Digits);
  end;
  if Negative then
    Result := -Result;
  if not Number then
    InOutRes := 106;
end;

{ The rest of the line and its end, CR LF, LF or CR; a #26 the file holds ends it, skipped, as dcc64 37.0's ReadLn skips
  it (TO-DO-PAS "Native Pascal: Read of a Char After #26 as dcc64's"). In UTF-8 the decoded characters are dropped and a
  byte from $80 begins a sequence read whole (ReadSequence), the bytes it takes not looked at; one cut short by a #26
  ends the line, the #26 skipped and the sequence kept for the next read (DecodedAll), as dcc64 37.0's ReadLn (TO-DO-PAS
  "Native Pascal: A UTF-8 Text File's Characters Beyond the BMP, ToJSON's Escapes and System's Code Page Constants, as
  dcc64"). }
procedure _ReadLine(F: _PFileRec);
var
  B: Integer;
  S: string;
  Ended: Boolean;
begin
  F := InputFile(F);
  if F = nil then
    Exit;
  F^.DecodedCount := 0;
  B := PeekByte(F);
  while (B >= 0) and (B <> 26) and (B <> 13) and (B <> 10) do
  begin
    Inc(F^.BufPos);
    if (B >= $80) and (F^.CodePage = CP_UTF8) then
    begin
      S := ReadSequence(F, B, Ended);
      if Ended then
      begin
        KeepDecoded(F, S, 1, DecodedAll);
        if PeekByte(F) = 26 then
          Inc(F^.BufPos);
        Exit;
      end;
    end;
    B := PeekByte(F);
  end;
  if B = 26 then
  begin
    Inc(F^.BufPos);
    Exit;
  end;
  if B = 13 then
  begin
    Inc(F^.BufPos);
    B := PeekByte(F);
  end;
  if B = 10 then
    Inc(F^.BufPos);
end;

{ A typed or an untyped file to read or write records of, checked: nil where it is not open for what Wanted asks
  (fmInput reading, a file Reset with FileMode 0 or 2; fmOutput writing, FileMode 1 or 2, or Rewrite; fmInOut anything
  of an open file), Code then the I/O error, as dcc64 37.0 gives it (TO-DO-PAS "Native Pascal: A Typed File Reset With
  FileMode 0 Opened for Reading"): 5 for a typed file's Write, 103 for the others. }
function RecordFile(F: _PFileRec; Wanted, Code: Integer): _PFileRec;
begin
  Result := nil;
  if not F^.IsText and ((F^.Mode = fmInOut) or (F^.Mode = fmInput) and (Wanted <> fmOutput)
    or (F^.Mode = fmOutput) and (Wanted <> fmInput)) then
    Result := F
  else
    InOutRes := Code;
end;

procedure _ReadRecord(F: _PFileRec; Data: PByte);
var
  Count: Cardinal;
begin
  F := RecordFile(F, fmInput, 103);
  if F = nil then
    Exit;
  if not ReadFile(Pointer(F^.Handle), Data, F^.RecSize, @Count, nil) or (Integer(Count) <> F^.RecSize) then
    InOutRes := 100;
end;

procedure _WriteRecord(F: _PFileRec; Data: PByte);
var
  Count: Cardinal;
begin
  F := RecordFile(F, fmOutput, 5);
  if F = nil then
    Exit;
  if not WriteFile(Pointer(F^.Handle), Data, F^.RecSize, @Count, nil) or (Integer(Count) <> F^.RecSize) then
    InOutRes := 101;
end;

{ Count records read; with Done, how many were, else 100 where fewer; Done left as it is where the file is not open
  for reading, as dcc64 37.0 leaves it. }
procedure _BlockRead(F: _PFileRec; Data: PByte; Count: Integer; Done: PInteger);
var
  Read: Cardinal;
begin
  F := RecordFile(F, fmInput, 103);
  if F = nil then
    Exit;
  if not ReadFile(Pointer(F^.Handle), Data, Cardinal(Count * F^.RecSize), @Read, nil) then
    Read := 0;
  if Done <> nil then
    Done^ := Integer(Read) div F^.RecSize
  else if Integer(Read) <> Count * F^.RecSize then
    InOutRes := 100;
end;

procedure _BlockWrite(F: _PFileRec; Data: PByte; Count: Integer; Done: PInteger);
var
  Written: Cardinal;
begin
  F := RecordFile(F, fmOutput, 103);
  if F = nil then
    Exit;
  if not WriteFile(Pointer(F^.Handle), Data, Cardinal(Count * F^.RecSize), @Written, nil) then
    Written := 0;
  if Done <> nil then
    Done^ := Integer(Written) div F^.RecSize
  else if Integer(Written) <> Count * F^.RecSize then
    InOutRes := 101;
end;

procedure _Seek(F: _PFileRec; N: Int64);
begin
  F := RecordFile(F, fmInOut, 103);
  if F = nil then
    Exit;
  if not SetFilePointerEx(Pointer(F^.Handle), N * F^.RecSize, nil, 0) then
    InOutRes := GetLastError;
end;

{ The size of a file's records for FilePos and FileSize: a typed or an untyped file's RecSize where it is open
  (RecordFile), an open text file's buffer's size, as dcc64 37.0 counts them (SetTextBuf's 1000 bytes: 2500 bytes written
  are two; a buffer of 0 bytes divides by zero); -1 and 103 for a file not open. }
function RecordUnit(F: _PFileRec): Integer;
begin
  if F^.IsText and (F^.Mode >= fmInput) and (F^.Mode <= fmInOut) then
    Exit(F^.BufSize);
  if RecordFile(F, fmInOut, 103) = nil then
    Exit(-1);
  Result := F^.RecSize;
end;

function _FileSize(F: _PFileRec): Int64;
var
  Size: Int64;
  Records: Integer;
begin
  Result := -1;
  Records := RecordUnit(F);
  if Records < 0 then
    Exit;
  if GetFileSizeEx(Pointer(F^.Handle), @Size) then
    Result := Size div Records
  else
    InOutRes := GetLastError;
end;

function _FilePos(F: _PFileRec): Int64;
var
  Position: Int64;
  Records: Integer;
begin
  Result := -1;
  Records := RecordUnit(F);
  if Records < 0 then
    Exit;
  if SetFilePointerEx(Pointer(F^.Handle), 0, @Position, 1) then
    Result := Position div Records
  else
    InOutRes := GetLastError;
end;

function _RecordEof(F: _PFileRec): Boolean;
begin
  if RecordFile(F, fmInOut, 103) = nil then
    Exit(True);
  Result := _FilePos(F) >= _FileSize(F);
end;

procedure _Truncate(F: _PFileRec);
begin
  { A file Reset to read alone (FileMode 0) is not open for writing: 103, as dcc64 37.0's. }
  F := RecordFile(F, fmOutput, 103);
  if F = nil then
    Exit;
  if not SetEndOfFile(Pointer(F^.Handle)) then
    InOutRes := GetLastError;
end;

{ A text file's buffer given; Input, Output and ErrOutput never opened left so, opened in it at their first use, as dcc64
  37.0's (OpenStandard). }
procedure _SetTextBuf(F: _PFileRec; Buffer: PByte; Size: Integer);
begin
  F^.BufPtr := PAnsiChar(Buffer);
  F^.BufSize := Size;
  F^.BufPos := 0;
  F^.BufEnd := 0;
end;

{ A text file for SeekEof and SeekEoln: Input for nil; nil where it is not open for input (104). }
function SeekFile(F: _PFileRec): _PFileRec;
begin
  Result := nil;
  if F = nil then
    F := _PFileRec(@Input);
  if IsStandard(F) then
    OpenStandard(F);
  if F^.Mode = fmInput then
    Result := F
  else
    InOutRes := 104;
end;

function _SeekEof(F: _PFileRec): Boolean;
var
  B: Integer;
begin
  F := SeekFile(F);
  if F = nil then
    Exit(True);
  while True do
  begin
    B := PeekByte(F);
    if (B < 0) or (B = 26) then
      Exit(True);
    if (B <> 32) and (B <> 9) and (B <> 13) and (B <> 10) then
      Exit(False);
    Inc(F^.BufPos);
  end;
end;

function _SeekEoln(F: _PFileRec): Boolean;
var
  B: Integer;
begin
  F := SeekFile(F);
  if F = nil then
    Exit(True);
  while True do
  begin
    B := PeekByte(F);
    if (B < 0) or (B = 26) or (B = 13) or (B = 10) then
      Exit(True);
    if (B <> 32) and (B <> 9) then
      Exit(False);
    Inc(F^.BufPos);
  end;
end;

{ Threads (TO-DO-PAS "Native Pascal: Threads"). A thread BeginThread starts begins at ThreadStart, whose address Windows
  calls (TO-DO-PAS "Native Pascal: A Routine's Address as a Pointer"), with the TThreadStart that holds the function and
  its parameter; where an exception leaves the function, the address's thunk ends the program. A thread's end frees its
  console buffer (EndOfThread). }

{$IFDEF POSIX}
function CreateThread(Security: Pointer; StackSize: NativeUInt; Start: Pointer; Parameter: Pointer; Flags: Cardinal;
  ThreadId: Pointer): THandle;
var
  Th: NativeUInt;
begin
  Th := 0;
  if _posix_pthread_create(@Th, nil, Start, Parameter) <> 0 then
    Exit(0);
  if ThreadId <> nil then PCardinal(ThreadId)^ := Cardinal(Th);
  Result := THandle(Th);
end;

procedure ExitThread(Code: Cardinal);
begin
  _posix_exit(Integer(Code));
end;

function GetCurrentThreadId: Cardinal;
begin
  Result := CurrentThreadId;
end;
{$ELSE}
function CreateThread(Security: Pointer; StackSize: NativeUInt; Start: Pointer; Parameter: Pointer; Flags: Cardinal;
  ThreadId: Pointer): THandle; stdcall; external 'kernel32.dll' name 'CreateThread';
procedure ExitThread(Code: Cardinal); stdcall; external 'kernel32.dll' name 'ExitThread';
function GetCurrentThreadId: Cardinal; stdcall; external 'kernel32.dll' name 'GetCurrentThreadId';
{$ENDIF}

type
  TThreadStart = class
    Func: TThreadFunc;
    Parameter: Pointer;
  end;

procedure EndOfThread;
begin
  _WriteFlush;
  if OutputBuffer <> nil then
  begin
    HeapFree(GetProcessHeap, 0, OutputBuffer);
    OutputBuffer := nil;
  end;
end;

function ThreadStart(Start: Pointer): Cardinal; stdcall;
var
  Started: TThreadStart;
  Func: TThreadFunc;
  Parameter: Pointer;
begin
  Started := TThreadStart(Start);
  Func := Started.Func;
  Parameter := Started.Parameter;
  Started.Free;
  Result := Cardinal(Func(Parameter));
  EndOfThread;
end;

function BeginThread(SecurityAttributes: Pointer; StackSize: LongWord; ThreadFunc: TThreadFunc; Parameter: Pointer;
  CreationFlags: LongWord; var ThreadId: TThreadID): THandle;
var
  Started: TThreadStart;
begin
  Started := TThreadStart.Create;
  Started.Func := ThreadFunc;
  Started.Parameter := Parameter;
  IsMultiThread := True;
  Result := CreateThread(SecurityAttributes, StackSize, @ThreadStart, Pointer(Started), CreationFlags, @ThreadId);
  if Result = 0 then
    Started.Free;
end;

procedure EndThread(ExitCode: Integer);
begin
  EndOfThread;
  ExitThread(Cardinal(ExitCode));
end;

{ Monitors (TO-DO-PAS "Native Pascal: Threads"). Each monitor in use is a TMonitorRec in the list of its stripe of
  MonitorStripes, chosen by its object's address; the stripe's lock guards the list and its monitors' Users, the threads
  that hold, take or wait on one, and a monitor goes when it has none. The monitor's own lock guards the rest: a thread
  that takes it waits on Freed, a condition variable, while another holds it; a Wait takes a ticket and waits on Pulsed
  until its ticket is released: a Pulse releases the oldest ticket, PulseAll every one, so that a thread that waits
  after a Pulse does not take it from one that waited before, as NativeCore's monitors do. A ticket whose wait timed out
  may take a later Pulse. }

{$IFDEF POSIX}
function GetTickCount64: UInt64;
var
  Ts: _TPosixTimeSpec;
begin
  Ts.Sec := 0;
  Ts.NSec := 0;
  _posix_clock_gettime({$IFDEF LINUX}1{$ELSE}6{$ENDIF}, @Ts);
  Result := UInt64(Ts.Sec) * 1000 + UInt64(Ts.NSec div 1000000);
end;

function SleepConditionVariableSRW(Condition, Lock: Pointer; Milliseconds, Flags: Cardinal): LongBool;
var
  Start, Now: UInt64;
  Gen: Integer;
  Req: _TPosixTimeSpec;
begin
  Gen := PInteger(Condition)^;
  Start := GetTickCount64;
  ReleaseSRWLockExclusive(Lock);
  Req.Sec := 0;
  Req.NSec := 1000000;
  Result := False;
  while True do
  begin
    if PInteger(Condition)^ <> Gen then
    begin
      Result := True;
      Break;
    end;
    if Milliseconds <> Cardinal(-1) then
    begin
      Now := GetTickCount64;
      if Now - Start >= Milliseconds then
        Break;
    end;
    _posix_nanosleep(@Req, nil);
  end;
  AcquireSRWLockExclusive(Lock);
end;

procedure WakeConditionVariable(Condition: Pointer);
begin
  AtomicIncrement(PInteger(Condition)^);
end;

procedure WakeAllConditionVariable(Condition: Pointer);
begin
  AtomicIncrement(PInteger(Condition)^);
end;
{$ELSE}
function SleepConditionVariableSRW(Condition, Lock: Pointer; Milliseconds, Flags: Cardinal): LongBool; stdcall;
  external 'kernel32.dll' name 'SleepConditionVariableSRW';
procedure WakeConditionVariable(Condition: Pointer); stdcall; external 'kernel32.dll' name 'WakeConditionVariable';
procedure WakeAllConditionVariable(Condition: Pointer); stdcall; external 'kernel32.dll' name 'WakeAllConditionVariable';
function GetTickCount64: UInt64; stdcall; external 'kernel32.dll' name 'GetTickCount64';
{$ENDIF}

type
  PMonitorRec = ^TMonitorRec;
  TMonitorRec = record
    Obj: Pointer;
    Next: PMonitorRec;
    Users: Integer;
    Lock: Pointer;
    Freed: Pointer;
    Pulsed: Pointer;
    Owner: Cardinal;
    Recursion: Integer;
    NextTicket: Int64;
    Released: Int64;
  end;

  TMonitorStripe = record
    Lock: Pointer;
    First: PMonitorRec;
  end;

var
  MonitorStripes: array[0..63] of TMonitorStripe;

function StripeOf(Obj: Pointer): Integer;
begin
  Result := Integer((NativeUInt(Obj) shr 4) and 63);
end;

{ An object's monitor, made where it has none, with one user more. }
function UseMonitor(Obj: Pointer): PMonitorRec;
var
  Stripe: Integer;
begin
  Stripe := StripeOf(Obj);
  AcquireSRWLockExclusive(@MonitorStripes[Stripe].Lock);
  Result := MonitorStripes[Stripe].First;
  while (Result <> nil) and (Result^.Obj <> Obj) do
    Result := Result^.Next;
  if Result = nil then
  begin
    GetMem(Result, SizeOf(TMonitorRec));
    FillChar(Result^, SizeOf(TMonitorRec), 0);
    Result^.Obj := Obj;
    Result^.Next := MonitorStripes[Stripe].First;
    MonitorStripes[Stripe].First := Result;
  end;
  Inc(Result^.Users);
  ReleaseSRWLockExclusive(@MonitorStripes[Stripe].Lock);
end;

{ One user fewer of a monitor, which goes when it has none. }
procedure UnuseMonitor(M: PMonitorRec);
var
  Stripe: Integer;
  P: PMonitorRec;
begin
  Stripe := StripeOf(M^.Obj);
  AcquireSRWLockExclusive(@MonitorStripes[Stripe].Lock);
  Dec(M^.Users);
  if M^.Users = 0 then
  begin
    if MonitorStripes[Stripe].First = M then
      MonitorStripes[Stripe].First := M^.Next
    else
    begin
      P := MonitorStripes[Stripe].First;
      while P^.Next <> M do
        P := P^.Next;
      P^.Next := M^.Next;
    end;
    FreeMem(M);
  end;
  ReleaseSRWLockExclusive(@MonitorStripes[Stripe].Lock);
end;

{ The monitor of an object that the calling thread holds; nil where it holds none, after _MonitorErrorProc. }
function HeldMonitor(Obj: Pointer): PMonitorRec;
var
  Stripe: Integer;
begin
  Stripe := StripeOf(Obj);
  AcquireSRWLockExclusive(@MonitorStripes[Stripe].Lock);
  Result := MonitorStripes[Stripe].First;
  while (Result <> nil) and (Result^.Obj <> Obj) do
    Result := Result^.Next;
  ReleaseSRWLockExclusive(@MonitorStripes[Stripe].Lock);
  if (Result <> nil) and (Result^.Owner = GetCurrentThreadId) then
    Exit;
  Result := nil;
  if Assigned(_MonitorErrorProc) then
    _MonitorErrorProc;
  _RunError(217);
end;

{ Under the monitor's lock: waits until no thread holds it, then holds it; False where Timeout milliseconds pass first. }
function TakeMonitor(M: PMonitorRec; Timeout: Cardinal): Boolean;
var
  Deadline, Now: UInt64;
begin
  Deadline := GetTickCount64 + Timeout;
  while M^.Owner <> 0 do
    if Timeout = INFINITE then
      SleepConditionVariableSRW(@M^.Freed, @M^.Lock, INFINITE, 0)
    else
    begin
      Now := GetTickCount64;
      if Now >= Deadline then
        Exit(False);
      SleepConditionVariableSRW(@M^.Freed, @M^.Lock, Cardinal(Deadline - Now), 0);
    end;
  M^.Owner := GetCurrentThreadId;
  Result := True;
end;

function MonitorEnter(const AObject: TObject; Timeout: Cardinal): Boolean;
var
  M: PMonitorRec;
  Again: Boolean;
begin
  M := UseMonitor(Pointer(AObject));
  AcquireSRWLockExclusive(@M^.Lock);
  Again := M^.Owner = GetCurrentThreadId;
  if Again then
  begin
    Inc(M^.Recursion);
    Result := True;
  end
  else
  begin
    Result := TakeMonitor(M, Timeout);
    if Result then
      M^.Recursion := 1;
  end;
  ReleaseSRWLockExclusive(@M^.Lock);
  { A thread that holds the monitor is one user, however often it entered. }
  if Again or not Result then
    UnuseMonitor(M);
end;

function MonitorTryEnter(const AObject: TObject): Boolean;
begin
  Result := MonitorEnter(AObject, 0);
end;

procedure MonitorExit(const AObject: TObject);
var
  M: PMonitorRec;
  Left: Boolean;
begin
  M := HeldMonitor(Pointer(AObject));
  if M = nil then
    Exit;
  AcquireSRWLockExclusive(@M^.Lock);
  Dec(M^.Recursion);
  Left := M^.Recursion = 0;
  if Left then
  begin
    M^.Owner := 0;
    WakeConditionVariable(@M^.Freed);
  end;
  ReleaseSRWLockExclusive(@M^.Lock);
  if Left then
    UnuseMonitor(M);
end;

function MonitorWait(const AObject: TObject; Timeout: Cardinal): Boolean;
var
  M: PMonitorRec;
  Recursion: Integer;
  Ticket: Int64;
  Deadline, Now: UInt64;
begin
  M := HeldMonitor(Pointer(AObject));
  if M = nil then
    Exit(False);
  AcquireSRWLockExclusive(@M^.Lock);
  Recursion := M^.Recursion;
  M^.Owner := 0;
  M^.Recursion := 0;
  WakeConditionVariable(@M^.Freed);
  Ticket := M^.NextTicket;
  Inc(M^.NextTicket);
  Result := True;
  Deadline := GetTickCount64 + Timeout;
  while Ticket >= M^.Released do
    if Timeout = INFINITE then
      SleepConditionVariableSRW(@M^.Pulsed, @M^.Lock, INFINITE, 0)
    else
    begin
      Now := GetTickCount64;
      if Now >= Deadline then
      begin
        Result := False;
        Break;
      end;
      SleepConditionVariableSRW(@M^.Pulsed, @M^.Lock, Cardinal(Deadline - Now), 0);
    end;
  TakeMonitor(M, INFINITE);
  M^.Recursion := Recursion;
  ReleaseSRWLockExclusive(@M^.Lock);
end;

procedure MonitorPulse(const AObject: TObject);
var
  M: PMonitorRec;
begin
  M := HeldMonitor(Pointer(AObject));
  if M = nil then
    Exit;
  AcquireSRWLockExclusive(@M^.Lock);
  if M^.Released < M^.NextTicket then
    Inc(M^.Released);
  WakeAllConditionVariable(@M^.Pulsed);
  ReleaseSRWLockExclusive(@M^.Lock);
end;

procedure MonitorPulseAll(const AObject: TObject);
var
  M: PMonitorRec;
begin
  M := HeldMonitor(Pointer(AObject));
  if M = nil then
    Exit;
  AcquireSRWLockExclusive(@M^.Lock);
  M^.Released := M^.NextTicket;
  WakeAllConditionVariable(@M^.Pulsed);
  ReleaseSRWLockExclusive(@M^.Lock);
end;

class procedure TMonitor.Enter(const AObject: TObject);
begin
  MonitorEnter(AObject, INFINITE);
end;

class function TMonitor.Enter(const AObject: TObject; Timeout: Cardinal): Boolean;
begin
  Result := MonitorEnter(AObject, Timeout);
end;

class procedure TMonitor.Exit(const AObject: TObject);
begin
  MonitorExit(AObject);
end;

class function TMonitor.TryEnter(const AObject: TObject): Boolean;
begin
  Result := MonitorEnter(AObject, 0);
end;

class function TMonitor.Wait(const AObject: TObject; Timeout: Cardinal): Boolean;
begin
  Result := MonitorWait(AObject, Timeout);
end;

class procedure TMonitor.Pulse(const AObject: TObject);
begin
  MonitorPulse(AObject);
end;

class procedure TMonitor.PulseAll(const AObject: TObject);
begin
  MonitorPulseAll(AObject);
end;

{ The program's module and its start (TO-DO-PAS "Native Pascal: System's and System.Types' Declarations for Delphi's
  Windows Units"). }
type
  _TStartupInfo = record
    cb: Cardinal;
    lpReserved, lpDesktop, lpTitle: PChar;
    dwX, dwY, dwXSize, dwYSize, dwXCountChars, dwYCountChars, dwFillAttribute, dwFlags: Cardinal;
    wShowWindow, cbReserved2: Word;
    lpReserved2: Pointer;
    hStdInput, hStdOutput, hStdError: THandle;
  end;

{$IFDEF POSIX}
procedure GetStartupInfoW(var Info: _TStartupInfo);
begin
  FillChar(Info, SizeOf(Info), 0);
end;

function GetModuleHandleW(ModuleName: PChar): HINST;
begin
  Result := 0;
end;

function LoadStringW(Instance: HINST; Identifier: Cardinal; Buffer: Pointer; BufferMax: Integer): Integer;
begin
  Result := 0;
end;
{$ELSE}
procedure GetStartupInfoW(var Info: _TStartupInfo); stdcall; external 'kernel32.dll' name 'GetStartupInfoW';
function GetModuleHandleW(ModuleName: PChar): HINST; stdcall; external 'kernel32.dll' name 'GetModuleHandleW';
function LoadStringW(Instance: HINST; Identifier: Cardinal; Buffer: Pointer; BufferMax: Integer): Integer; stdcall;
  external 'user32.dll' name 'LoadStringW';
{$ENDIF}

var
  ProgramModule: TLibModule;

{ How the program was asked to show its first window: its STARTUPINFO's wShowWindow where its flags give one
  (STARTF_USESHOWWINDOW), else SW_SHOWDEFAULT, as Delphi's. }
function StartupCmdShow: Integer;
var
  Info: _TStartupInfo;
begin
  FillChar(Info, SizeOf(Info), 0);
  Info.cb := SizeOf(Info);
  GetStartupInfoW(Info);
  if Info.dwFlags and 1 <> 0 then
    Result := Info.wShowWindow
  else
    Result := 10;
end;

{ Whether an image is a console program: the subsystem its optional header names, IMAGE_SUBSYSTEM_WINDOWS_CUI (3), at 68
  bytes into that header, after the PE signature and the file header, where its offset (e_lfanew) says. }
function ConsoleImage(Image: HINST): Boolean;
{$IFNDEF POSIX}
var
  Header: NativeUInt;
{$ENDIF}
begin
{$IFDEF POSIX}
  Result := True;
{$ELSE}
  Header := Image + NativeUInt(PInteger(Image + $3C)^);
  Result := PWord(Header + 4 + 20 + 68)^ = 3;
{$ENDIF}
end;

procedure EnumModules(Func: TEnumModuleFunc; Data: Pointer);
var
  Module: PLibModule;
begin
  Module := LibModuleList;
  while Module <> nil do
  begin
    if not Func(NativeInt(Module^.Instance), Data) then
      Exit;
    Module := Module^.Next;
  end;
end;

function FindResourceHInstance(Instance: HINST): HINST;
var
  Module: PLibModule;
begin
  Module := LibModuleList;
  while Module <> nil do
  begin
    if (Instance = Module^.Instance) or (Instance = Module^.CodeInstance) or (Instance = Module^.DataInstance) then
      Exit(Module^.ResInstance);
    Module := Module^.Next;
  end;
  Result := Instance;
end;

function LoadResString(ResStringRec: PResStringRec): string;
var
  Characters: PChar;
  Count: Integer;
begin
  if ResStringRec = nil then
    Exit('');
  if ResStringRec^.Module = nil then
    Exit(string(PChar(ResStringRec^.Identifier)));
  { BufferMax 0: Windows gives the string's address in its resource, and its length, without copying it. }
  Characters := nil;
  Count := LoadStringW(FindResourceHInstance(ResStringRec^.Module^), Cardinal(ResStringRec^.Identifier), @Characters, 0);
  if (Count <= 0) or (Characters = nil) then
    Exit('');
  SetLength(Result, Count);
  Move(Characters^, Result[1], Count * SizeOf(Char));
end;

function AllocMem(Size: NativeInt): Pointer;
begin
  Result := _GetMem(Size);
  if Result <> nil then
    _FillChar(Result, Size, 0);
end;

function GetMemory(Size: NativeInt): Pointer;
begin
  Result := _GetMem(Size);
end;

function FreeMemory(P: Pointer): Integer;
begin
  if P <> nil then
    _FreeMem(P);
  Result := 0;
end;

function ReallocMemory(P: Pointer; Size: NativeInt): Pointer;
begin
  Result := _ReallocMem(P, Size);
end;

function UnicodeFromLocaleChars(CodePage, Flags: Cardinal; LocaleStr: PAnsiChar; LocaleStrLen: Integer; UnicodeStr: PWideChar;
  UnicodeStrLen: Integer): Integer;
begin
  Result := MultiByteToWideChar(CodePage, Flags, LocaleStr, LocaleStrLen, UnicodeStr, UnicodeStrLen);
end;

function LocaleCharsFromUnicode(CodePage, Flags: Cardinal; UnicodeStr: PWideChar; UnicodeStrLen: Integer; LocaleStr: PAnsiChar;
  LocaleStrLen: Integer; DefaultChar: PAnsiChar; UsedDefaultChar: PLongBool): Integer;
begin
  Result := WideCharToMultiByte(CodePage, Flags, UnicodeStr, UnicodeStrLen, LocaleStr, LocaleStrLen, DefaultChar, UsedDefaultChar);
end;

function UTF8EncodeToShortString(const S: string): ShortString;
var
  Bytes: RawByteString;
  Count, I: Integer;
begin
  Bytes := UTF8Encode(S);
  Count := Length(Bytes);
  { More than 255 bytes: none, as dcc64 37.0's program gives them; 255: cut before the character whose bytes would pass
    254, a continuation byte (10xxxxxx) belonging to the one before it (TO-DO-PAS "Native Pascal: UTF8EncodeToShortString
    of a Text Too Long for a Short String, Empty as dcc64's", its probes). }
  if Count > 255 then
    Count := 0
  else if Count = 255 then
  begin
    Count := 254;
    while (Count > 0) and (Ord(Bytes[Count + 1]) and $C0 = $80) do
      Dec(Count);
  end;
  SetLength(Result, Count);
  for I := 1 to Count do
    Result[I] := Bytes[I];
end;

function UTF8EncodeToShortString(const S: RawByteString): ShortString;
begin
  Result := UTF8EncodeToShortString(string(S));
end;

function UTF8ToWideString(const S: RawByteString): WideString;
begin
  Result := UTF8ToString(S);
end;

function UTF8Decode(const S: RawByteString): WideString;
begin
  Result := UTF8ToString(S);
end;

initialization
  DefaultSystemCodePage := GetACP;
  MainThreadID := GetCurrentThreadId;
  MainInstance := GetModuleHandleW(nil);
  CmdShow := StartupCmdShow;
  IsConsole := ConsoleImage(HInstance);
  { A console program's Input, Output and ErrOutput closed, without functions, until their first use opens them, as
    dcc64 37.0's (OpenStandard; TO-DO-PAS "Native Pascal: The Standard Files Opened on First Use, as dcc64"). }
  if IsConsole then
  begin
    _PFileRec(@Input)^.Mode := fmClosed;
    _PFileRec(@Output)^.Mode := fmClosed;
    _PFileRec(@ErrOutput)^.Mode := fmClosed;
  end;
  ProgramModule.Instance := HInstance;
  ProgramModule.CodeInstance := HInstance;
  ProgramModule.DataInstance := HInstance;
  ProgramModule.ResInstance := HInstance;
  LibModuleList := @ProgramModule;

finalization
  { What the output buffer holds written, the last of the program's finalizers, so that a program that is not Pascal's
    loses nothing that Pascal code wrote ("Across" slice 3, Documents/architecture/pascal-csharp-across-draft.md, section
    5.2). }
  _WriteFlush;
  FlushStandard;

end.
