unit System.Classes;

{ Delphi's System.Classes, as far as Native Pascal has it (TO-DO-PAS "Native Pascal: The Run-Time Library", its third
  part): TPersistent; TList, a list of pointers; TStrings and TStringList, lists of strings with objects, names and
  values, their text, their comma and delimited texts, sorting, and their files in an encoding; TStream and its handle,
  file, memory, bytes and string streams; TComponent, its owner, its components and their names. What the VCL names of
  it besides its frameworks (TO-DO-PAS "System.Classes for the VCL: Its Types, Constants and Small Classes"): the types
  of alignments, shift states, shortcuts and help, TWndMethod, TBits, TThreadList, TInterfacedPersistent, TRecall,
  IStreamPersist, TResourceStream, TStreamAdapter, and integers' identifiers (IdentToInt, RegisterIntegerConsts). Its
  observers (TO-DO-PAS "System.Classes for the VCL: Observers"): IInterfaceList, TInterfaceList, TObservers,
  TLinkObservers, TObserverMapping and TComponent.Observers. Its asynchronous calls and login credentials (TO-DO-PAS
  "System.Classes for the VCL: Asynchronous Results and Login Credentials"): TBaseAsyncResult, TComponent.BeginInvoke and
  EndInvoke, TLoginCredentialService. Written for Native Pascal: nothing in it is copied from Delphi's or Free Pascal's run-time libraries. }

interface

uses
{$IFDEF MSWINDOWS}
  Winapi.Windows, Winapi.Messages, Winapi.ActiveX,
{$ENDIF}
  System.Generics.Defaults, System.Generics.Collections, System.Types,
  System.SysUtils, System.TypInfo;

{$IFDEF POSIX}
type
  HWND = NativeUInt;
  WPARAM = NativeUInt;
  LPARAM = NativeInt;
  LRESULT = NativeInt;
  Largeint = Int64;
  LargeUInt = UInt64;
  TMessage = record
    Msg: Cardinal;
    WParam: WPARAM;
    LParam: LPARAM;
    Result: LRESULT;
  end;
  TFileTime = record
    dwLowDateTime: DWORD;
    dwHighDateTime: DWORD;
  end;
  TStatStg = record
    pwcsName: PChar;
    dwType: DWORD;
    cbSize: Largeint;
    mtime: TFileTime;
    ctime: TFileTime;
    atime: TFileTime;
    grfMode: DWORD;
    grfLocksSupported: DWORD;
    clsid: TGUID;
    grfStateBits: DWORD;
    reserved: DWORD;
  end;
  PHandle = ^THandle;
  IStream = interface(IUnknown)
    ['{0000000C-0000-0000-C000-000000000046}']
    function Read(pv: Pointer; cb: FixedUInt; pcbRead: PFixedUInt): HResult; stdcall;
    function Write(pv: Pointer; cb: FixedUInt; pcbWritten: PFixedUInt): HResult; stdcall;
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
const
  S_OK = HResult(0);
  E_FAIL = HResult($80004005);
  E_NOTIMPL = HResult($80004001);
  E_UNEXPECTED = HResult($8000FFFF);
  STG_E_INVALIDFUNCTION = HResult($80030001);
  STG_E_INVALIDPOINTER = HResult($80030009);
  STG_E_REVERTED = HResult($80030102);
  LOCK_WRITE = 1;
  STGTY_STREAM = 2;
  STREAM_SEEK_SET = 0;
  STREAM_SEEK_CUR = 1;
  STREAM_SEEK_END = 2;
  STATFLAG_NONAME = 1;
{$ENDIF}

const
  { TFileStream's mode that makes the file, or empties it, as Delphi's; its low byte what other handles may do. }
  fmCreate = $FF00;

  { A shortcut's modifiers, added to its key's virtual-key code (TShortCut), as Delphi's. }
  scCommand = $1000;
  scShift = $2000;
  scCtrl = $4000;
  scAlt = $8000;
  scNone = 0;

  { TStream.Seek's origins as numbers. }
  soFromBeginning = 0;
  soFromCurrent = 1;
  soFromEnd = 2;

  { The most items of a TList. }
  MaxListSize = MaxInt div 16;

type
  TSeekOrigin = (soBeginning, soCurrent, soEnd);
  TDuplicates = (dupIgnore, dupAccept, dupError);
  TListNotification = (lnAdded, lnExtracted, lnDeleted);
  TListAssignOp = (laCopy, laAnd, laOr, laXor, laSrcUnique, laDestUnique);
  TOperation = (opInsert, opRemove);
  TComponentStateItem = (csLoading, csReading, csWriting, csDestroying, csDesigning, csAncestor, csUpdating, csFixups,
    csFreeNotification, csInline, csDesignInstance);
  TComponentState = set of TComponentStateItem;
  TComponentStyleItem = (csInheritable, csCheckPropAvail, csSubComponent, csTransient);
  TComponentStyle = set of TComponentStyleItem;
  TComponentName = type string;
  { A component's place on a form's designer, which the program does not read. }
  TDesignInfo = Int32;

  TNotifyEvent = procedure(Sender: TObject) of object;
  TGetStrProc = procedure(const S: string) of object;
  { A window procedure of a method (MakeObjectInstance's, a control's WndProc). }
  TWndMethod = procedure(var Message: TMessage) of object;

  { Text's alignments, across and down, and its reading order, as Delphi's. }
  TAlignment = (taLeftJustify, taRightJustify, taCenter);
  TLeftRight = TAlignment.taLeftJustify..TAlignment.taRightJustify;
  TBiDiMode = (bdLeftToRight, bdRightToLeft, bdRightToLeftNoAlign, bdRightToLeftReadingOnly);
  TVerticalAlignment = (taAlignTop, taAlignBottom, taVerticalCenter);
  TTopBottom = TVerticalAlignment.taAlignTop..TVerticalAlignment.taAlignBottom;

  { The keys and buttons held during a keyboard's or a mouse's event, as Delphi's: a set of two bytes. }
  TShiftStateItem = (ssShift, ssAlt, ssCtrl, ssLeft, ssRight, ssMiddle, ssDouble, ssTouch, ssPen, ssCommand, ssHorizontal);
  TShiftState = set of TShiftStateItem;

  { A help topic's number, and whether help is found by keyword or by number. }
  THelpContext = -MaxInt..MaxInt;
  THelpType = (htKeyword, htContext);

  { A key's virtual-key code with its modifiers (scShift, scCtrl, scAlt). }
  TShortCut = Low(Word)..High(Word);

  { The exceptions of streams: a file not made or not opened (with the file's name and Windows' reason), bytes not read
    or not written; of string lists; of components' names. EListError is SysUtils'. }
  EStreamError = class(Exception);
  EFileStreamError = class(EStreamError);
  EFCreateError = class(EFileStreamError);
  EFOpenError = class(EFileStreamError);
  EFilerError = class(EStreamError);
  EReadError = class(EFilerError);
  EWriteError = class(EFilerError);
  EStringListError = class(Exception);
  EComponentError = class(Exception);
  { An operating system's resource exhausted (a window, a handle); a TBits index out of range; a resource not found. }
  EOutOfResources = class(EOutOfMemory);
  EBitsError = class(Exception);
  EResNotFound = class(Exception);
  { A class FindClass does not find among those registered. }
  EClassNotFound = class(EFilerError);
  { A stream that is not one of components; a method a stream names that its root does not have. }
  EInvalidImage = class(EFilerError);
  EMethodNotFound = class(EFilerError);

  TStream = class;
  TComponent = class;
  TFiler = class;
  TReader = class;
  TWriter = class;

  { An object that loads itself from a stream and saves itself to one, as Delphi's. }
  IStreamPersist = interface
    ['{B8CD12A3-267A-11D4-83DA-00C04F60B2DD}']
    procedure LoadFromStream(Stream: TStream);
    procedure SaveToStream(Stream: TStream);
  end;

  { The base of objects that copy themselves to one another, as Delphi's: Assign copies Source into this object, through
    Source's AssignTo where this class does not know Source's; EConvertError where neither does. Declared with the switch
    M on (TYPEINFO), as Delphi's: the members of its descendants' first section, which names no visibility, are published. }
{$M+}
  TPersistent = class(TObject)
  private
    procedure AssignError(Source: TPersistent);
  protected
    procedure AssignTo(Dest: TPersistent); virtual;
    procedure DefineProperties(Filer: TFiler); virtual;
    function GetOwner: TPersistent; virtual;
  public
    procedure Assign(Source: TPersistent); virtual;
    function GetNamePath: string; virtual;
  end;
{$M-}

  TPersistentClass = class of TPersistent;

  { A persistent object with interfaces, counted as its owner's (GetOwner's, when AfterConstruction finds one with
    interfaces) and not at all otherwise: its owner, or its creator, frees it, not its last reference. }
  TInterfacedPersistent = class(TPersistent, IInterface)
  private
    FOwnerInterface: IInterface;
  protected
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
  public
    function QueryInterface(const IID: TGUID; out Obj): HRESULT; virtual; stdcall;
    procedure AfterConstruction; override;
  end;

  { What a persistent object was, kept in a storage object of its class: Create and Store copy the reference object into
    the storage (Assign); Free copies the storage back into the reference object unless Forget let it go, and frees the
    storage. }
  TRecall = class(TObject)
  private
    FStorage: TPersistent;
    FReference: TPersistent;
  public
    constructor Create(AStorage, AReference: TPersistent);
    destructor Destroy; override;
    procedure Store;
    procedure Forget;
    property Reference: TPersistent read FReference;
  end;

  TList = class;

  TListSortCompare = function(Item1, Item2: Pointer): Integer;
  TListSortCompareFunc = reference to function(Item1, Item2: Pointer): Integer;
  TPointerList = array of Pointer;

  { A TList's items in order, for for-in. }
  TListEnumerator = class
  private
    FIndex: Integer;
    FList: TList;
  public
    constructor Create(AList: TList);
    function GetCurrent: Pointer;
    function MoveNext: Boolean;
    property Current: Pointer read GetCurrent;
  end;

  { A list of pointers, as Delphi's: EListError for an index, a capacity or a count out of range ('List index out of
    bounds (5)'); Notify told of each item added, extracted or deleted that is not nil. }
  TList = class(TObject)
  private
    FList: TPointerList;
    FCount: Integer;
    FCapacity: Integer;
  protected
    function Get(Index: Integer): Pointer;
    procedure Grow; virtual;
    procedure Put(Index: Integer; Item: Pointer);
    procedure Notify(Ptr: Pointer; Action: TListNotification); virtual;
    procedure SetCapacity(NewCapacity: Integer);
    procedure SetCount(NewCount: Integer);
  public
    type
      { Where IndexOfItem, ExtractItem and RemoveItem start to look: at the first item or at the last. }
      TDirection = System.Types.TDirection;
  public
    destructor Destroy; override;
    function Add(Item: Pointer): Integer;
    procedure Clear; virtual;
    procedure Delete(Index: Integer);
    class procedure Error(const Msg: string; Data: NativeInt); virtual;
    procedure Exchange(Index1, Index2: Integer);
    function Expand: TList;
    function Extract(Item: Pointer): Pointer;
    function ExtractItem(Item: Pointer; Direction: TDirection): Pointer;
    function First: Pointer;
    function GetEnumerator: TListEnumerator;
    function IndexOf(Item: Pointer): Integer;
    function IndexOfItem(Item: Pointer; Direction: TDirection): Integer;
    procedure Insert(Index: Integer; Item: Pointer);
    function Last: Pointer;
    procedure Move(CurIndex, NewIndex: Integer);
    function Remove(Item: Pointer): Integer;
    function RemoveItem(Item: Pointer; Direction: TDirection): Integer;
    procedure Pack;
    procedure Sort(Compare: TListSortCompare);
    procedure SortList(const Compare: TListSortCompareFunc);
    procedure Assign(ListA: TList; AOperator: TListAssignOp = laCopy; ListB: TList = nil);
    property Capacity: Integer read FCapacity write SetCapacity;
    property Count: Integer read FCount write SetCount;
    property Items[Index: Integer]: Pointer read Get write Put; default;
    property List: TPointerList read FList;
  end;

  { A list of pointers that threads share, each holding its lock (TMonitor's of an object of its own) while it reads or
    changes the list: LockList gives the list locked, UnlockList lets it go. Add keeps no duplicate unless Duplicates is
    dupAccept (dupError raises EListError). }
  TThreadList = class
  private
    FList: TList;
    FLock: TObject;
    FDuplicates: TDuplicates;
  public
    constructor Create;
    destructor Destroy; override;
    procedure Add(Item: Pointer);
    procedure Clear;
    function LockList: TList;
    procedure Remove(Item: Pointer);
    procedure RemoveItem(Item: Pointer; Direction: TList.TDirection);
    procedure UnlockList;
    property Duplicates: TDuplicates read FDuplicates write FDuplicates;
  end;

  { A list of interfaces, as Delphi's (TO-DO-PAS "System.Classes for the VCL: Observers"): Items, read and written by
    index, an index out of range EListError's ('List index out of bounds (%d) ...', ListIndexError's) where First, Last
    and Delete read it too; Add and Insert keep duplicates; Remove and RemoveItem the item's index, -1 where it is not in
    the list. }
  IInterfaceList = interface
    ['{285DEA8A-B865-11D1-AAA7-00C04FB17A72}']
    function Get(Index: Integer): IInterface;
    function GetCapacity: Integer;
    function GetCount: Integer;
    procedure Put(Index: Integer; const Item: IInterface);
    procedure SetCapacity(NewCapacity: Integer);
    procedure SetCount(NewCount: Integer);
    procedure Clear;
    procedure Delete(Index: Integer);
    procedure Exchange(Index1, Index2: Integer);
    function First: IInterface;
    function IndexOf(const Item: IInterface): Integer;
    function Add(const Item: IInterface): Integer;
    procedure Insert(Index: Integer; const Item: IInterface);
    function Last: IInterface;
    function Remove(const Item: IInterface): Integer;
    procedure Lock;
    procedure Unlock;
    property Capacity: Integer read GetCapacity write SetCapacity;
    property Count: Integer read GetCount write SetCount;
    property Items[Index: Integer]: IInterface read Get write Put; default;
  end;

  TInterfaceList = class;

  { A list of interfaces' items in order, for for-in. }
  TInterfaceListEnumerator = class
  private
    FIndex: Integer;
    FInterfaceList: TInterfaceList;
  public
    constructor Create(AInterfaceList: TInterfaceList);
    function GetCurrent: IInterface;
    function MoveNext: Boolean;
    property Current: IInterface read GetCurrent;
  end;

  IInterfaceListEx = interface(IInterfaceList)
    ['{FDB39D70-65B9-4995-9436-6084ACA05DB3}']
    function GetEnumerator: TInterfaceListEnumerator;
  end;

  { IInterfaceList's list, which threads share: each of its calls holds the list's lock (TMonitor's of an object of its
    own) while it reads or changes the list, and Lock and Unlock hold it across several. }
  TInterfaceList = class(TInterfacedObject, IInterfaceList, IInterfaceListEx)
  private
    FList: TList<IInterface>;
    FLock: TObject;
  protected
    function Get(Index: Integer): IInterface;
    function GetCapacity: Integer;
    function GetCount: Integer;
    procedure Put(Index: Integer; const Item: IInterface);
    procedure SetCapacity(NewCapacity: Integer);
    procedure SetCount(NewCount: Integer);
  public
    constructor Create;
    destructor Destroy; override;
    procedure Clear;
    procedure Delete(Index: Integer);
    procedure Exchange(Index1, Index2: Integer);
    function Expand: TInterfaceList;
    function First: IInterface;
    function IndexOf(const Item: IInterface): Integer;
    function IndexOfItem(const Item: IInterface; Direction: TList.TDirection): Integer;
    function Add(const Item: IInterface): Integer;
    procedure Insert(Index: Integer; const Item: IInterface);
    function Last: IInterface;
    function Remove(const Item: IInterface): Integer;
    function RemoveItem(const Item: IInterface; Direction: TList.TDirection): Integer;
    procedure Lock;
    procedure Unlock;
    function GetEnumerator: TInterfaceListEnumerator;
    property Capacity: Integer read GetCapacity write SetCapacity;
    property Count: Integer read GetCount write SetCount;
    property Items[Index: Integer]: IInterface read Get write Put; default;
  end;

  { An array of bits as long as Size, new bits False (but those of its last 32 that a smaller Size let go, as Delphi's):
    writing a bit beyond Size grows the array to it; reading one beyond it, or an index or a size below 0, raises
    EBitsError. OpenBit is the first False bit's index,
    Size where there is none. }
  TBits = class
  private
    FSize: Integer;
    FBits: TArray<Cardinal>;
    procedure Error;
    procedure SetSize(Value: Integer);
    procedure SetBit(Index: Integer; Value: Boolean);
    function GetBit(Index: Integer): Boolean;
  public
    function OpenBit: Integer;
    property Bits[Index: Integer]: Boolean read GetBit write SetBit; default;
    property Size: Integer read FSize write SetSize;
  end;

  TCollection = class;

  { An item of a collection, made by its collection's Add (as its ItemClass) or by Create with the collection, which then
    holds it and frees it; its ID the collection's next, never used again; Index its place; freeing it, or setting its
    Collection, takes it from its collection. Changed tells the collection, unless the collection is updating. }
  TCollectionItem = class(TPersistent)
  private
    FCollection: TCollection;
    FID: Integer;
    function GetIndex: Integer;
  protected
    procedure Changed(AllItems: Boolean);
    function GetOwner: TPersistent; override;
    function GetDisplayName: string; virtual;
    procedure SetCollection(Value: TCollection); virtual;
    procedure SetIndex(Value: Integer); virtual;
    procedure SetDisplayName(const Value: string); virtual;
  public
    constructor Create(Collection: TCollection); virtual;
    destructor Destroy; override;
    procedure Release; virtual;
    function GetNamePath: string; override;
    property Collection: TCollection read FCollection write SetCollection;
    property ID: Integer read FID;
    property Index: Integer read GetIndex write SetIndex;
    property DisplayName: string read GetDisplayName write SetDisplayName;
  end;

  TCollectionItemClass = class of TCollectionItem;
  { What a collection tells Notify of an item: cnAdded, cnExtracting (taken out, freed or not) and cnDeleting (about to be
    freed by Delete). }
  TCollectionNotification = System.Generics.Collections.TCollectionNotification;

  { A collection's items in order, for for-in. }
  TCollectionEnumerator = class
  private
    FIndex: Integer;
    FCollection: TCollection;
  public
    constructor Create(ACollection: TCollection);
    function GetCurrent: TCollectionItem;
    function MoveNext: Boolean;
    property Current: TCollectionItem read GetCurrent;
  end;

  { Items of one class (ItemClass), as Delphi's: Add, Insert, Delete, Clear; Notify told of each item added, taken out or
    deleted; Update told of an item changed (nil for all of them, after EndUpdate and after an item is added or taken
    out), unless BeginUpdate has been called more often than EndUpdate. GetNamePath is the owner's with the owner's
    published property that holds it (Form1.Items). }
  TCollection = class(TPersistent)
  private
    FItemClass: TCollectionItemClass;
    FItems: TList<TCollectionItem>;
    FUpdateCount: Integer;
    FNextID: Integer;
    FPropName: string;
    function GetCapacity: Integer;
    function GetCount: Integer;
    function GetPropName: string;
    function GetIsEmpty: Boolean;
    procedure InsertItem(Item: TCollectionItem);
    procedure RemoveItem(Item: TCollectionItem);
    procedure SetCapacity(Value: Integer);
  protected
    procedure Added(var Item: TCollectionItem); virtual;
    procedure Deleting(Item: TCollectionItem); virtual;
    property NextID: Integer read FNextID;
    procedure Notify(Item: TCollectionItem; Action: TCollectionNotification); virtual;
    function GetAttrCount: Integer; dynamic;
    function GetAttr(Index: Integer): string; dynamic;
    function GetItemAttr(Index, ItemIndex: Integer): string; dynamic;
    procedure Changed;
    function GetItem(Index: Integer): TCollectionItem;
    procedure SetItem(Index: Integer; Value: TCollectionItem);
    procedure SetItemName(Item: TCollectionItem); virtual;
    procedure Update(Item: TCollectionItem); virtual;
    property PropName: string read GetPropName write FPropName;
    property UpdateCount: Integer read FUpdateCount;
  public
    constructor Create(ItemClass: TCollectionItemClass);
    destructor Destroy; override;
    function Owner: TPersistent;
    function Add: TCollectionItem;
    procedure Assign(Source: TPersistent); override;
    procedure BeginUpdate; virtual;
    procedure Clear;
    procedure ClearAndResetID;
    procedure ResetID;
    procedure Delete(Index: Integer);
    procedure EndUpdate; virtual;
    procedure Sort(const AComparer: IComparer<TCollectionItem>);
    function FindItemID(ID: Integer): TCollectionItem;
    function GetEnumerator: TCollectionEnumerator;
    function GetNamePath: string; override;
    function Insert(Index: Integer): TCollectionItem;
    property Capacity: Integer read GetCapacity write SetCapacity;
    property Count: Integer read GetCount;
    property IsEmpty: Boolean read GetIsEmpty;
    property ItemClass: TCollectionItemClass read FItemClass;
    property Items[Index: Integer]: TCollectionItem read GetItem write SetItem;
  end;

  { A collection whose owner is given, for its name path. }
  TOwnedCollection = class(TCollection)
  private
    FOwner: TPersistent;
  protected
    function GetOwner: TPersistent; override;
  public
    constructor Create(AOwner: TPersistent; ItemClass: TCollectionItemClass);
  end;

  TStrings = class;

  { A TStrings' strings in order, for for-in. }
  TStringsEnumerator = class
  private
    FIndex: Integer;
    FStrings: TStrings;
  public
    constructor Create(AStrings: TStrings);
    function GetCurrent: string;
    function MoveNext: Boolean;
    property Current: string read GetCurrent;
  end;

  { The base of lists of strings, as Delphi's: each string with an object; a string Name=Value a name's value (Names,
    Values, ValueFromIndex); the strings as text, one a line (Text, LineBreak), and as a delimited text (DelimitedText,
    Delimiter, QuoteChar, StrictDelimiter; CommaText, with a comma and a double quote); the strings read from and written
    to streams and files in an encoding, its preamble first where it has one and WriteBOM is set, the default
    encoding Windows' ANSI code page's, as Delphi's on Windows. A descendant gives Get, GetCount, Insert, Delete and
    Clear, and the others where it keeps more. }
  TStrings = class(TPersistent)
  private
    FDefaultEncoding: TEncoding;
    FEncoding: TEncoding;
    FDelimiter: Char;
    FLineBreak: string;
    FQuoteChar: Char;
    FNameValueSeparator: Char;
    FStrictDelimiter: Boolean;
    FTrailingLineBreak: Boolean;
    FWriteBOM: Boolean;
    FUpdateCount: Integer;
    function GetCommaText: string;
    function GetDelimitedText: string;
    function GetName(Index: Integer): string;
    function GetValue(const Name: string): string;
    function GetValueFromIndex(Index: Integer): string;
    procedure SetCommaText(const Value: string);
    procedure SetDefaultEncoding(const Value: TEncoding);
    procedure SetDelimitedText(const Value: string);
    procedure SetValue(const Name, Value: string);
    procedure SetValueFromIndex(Index: Integer; const Value: string);
    procedure ReadData(Reader: TReader);
    procedure WriteData(Writer: TWriter);
  protected
    function CompareStrings(const S1, S2: string): Integer; virtual;
    procedure DefineProperties(Filer: TFiler); override;
    procedure Error(const Msg: string; Data: Integer);
    procedure IndexError(AIndex, AMaxIndex: Integer);
    function ExtractName(const S: string): string;
    function Get(Index: Integer): string; virtual; abstract;
    function GetCapacity: Integer; virtual;
    function GetCount: Integer; virtual; abstract;
    function GetObject(Index: Integer): TObject; virtual;
    function GetTextStr: string; virtual;
    procedure Put(Index: Integer; const S: string); virtual;
    procedure PutObject(Index: Integer; AObject: TObject); virtual;
    procedure SetCapacity(NewCapacity: Integer); virtual;
    procedure SetTextStr(const Value: string); virtual;
    procedure SetUpdateState(Updating: Boolean); virtual;
    { Protected and virtual, as Delphi's, which the VCL's TStrings override (Vcl.ComCtrls). }
    procedure SetEncoding(const Value: TEncoding); virtual;
    property UpdateCount: Integer read FUpdateCount;
  public
    constructor Create;
    destructor Destroy; override;
    function Add(const S: string): Integer; virtual;
    function AddObject(const S: string; AObject: TObject): Integer; virtual;
    function AddPair(const Name, Value: string): TStrings; overload;
    function AddPair(const Name, Value: string; AObject: TObject): TStrings; overload;
    procedure AddStrings(Strings: TStrings); overload; virtual;
    procedure AddStrings(const Strings: TArray<string>); overload;
    procedure Append(const S: string);
    procedure Assign(Source: TPersistent); override;
    procedure BeginUpdate;
    procedure Clear; virtual; abstract;
    procedure Delete(Index: Integer); virtual; abstract;
    procedure EndUpdate;
    function Equals(Strings: TStrings): Boolean; reintroduce; overload;
    procedure Exchange(Index1, Index2: Integer); virtual;
    function GetEnumerator: TStringsEnumerator;
    function IndexOf(const S: string): Integer; virtual;
    function IndexOfName(const Name: string): Integer; virtual;
    function IndexOfObject(AObject: TObject): Integer; virtual;
    procedure Insert(Index: Integer; const S: string); virtual; abstract;
    procedure InsertObject(Index: Integer; const S: string; AObject: TObject); virtual;
    procedure LoadFromFile(const FileName: string); overload; virtual;
    procedure LoadFromFile(const FileName: string; Encoding: TEncoding); overload; virtual;
    procedure LoadFromStream(Stream: TStream); overload; virtual;
    procedure LoadFromStream(Stream: TStream; Encoding: TEncoding); overload; virtual;
    procedure Move(CurIndex, NewIndex: Integer); virtual;
    procedure SaveToFile(const FileName: string); overload; virtual;
    procedure SaveToFile(const FileName: string; Encoding: TEncoding); overload; virtual;
    procedure SaveToStream(Stream: TStream); overload; virtual;
    procedure SaveToStream(Stream: TStream; Encoding: TEncoding); overload; virtual;
    function ToObjectArray: TArray<TObject>;
    function ToStringArray: TArray<string>;
    property Capacity: Integer read GetCapacity write SetCapacity;
    property CommaText: string read GetCommaText write SetCommaText;
    property Count: Integer read GetCount;
    property DefaultEncoding: TEncoding read FDefaultEncoding write SetDefaultEncoding;
    property Delimiter: Char read FDelimiter write FDelimiter;
    property DelimitedText: string read GetDelimitedText write SetDelimitedText;
    property Encoding: TEncoding read FEncoding;
    property LineBreak: string read FLineBreak write FLineBreak;
    property Names[Index: Integer]: string read GetName;
    property NameValueSeparator: Char read FNameValueSeparator write FNameValueSeparator;
    property Objects[Index: Integer]: TObject read GetObject write PutObject;
    property QuoteChar: Char read FQuoteChar write FQuoteChar;
    property StrictDelimiter: Boolean read FStrictDelimiter write FStrictDelimiter;
    property Strings[Index: Integer]: string read Get write Put; default;
    property Text: string read GetTextStr write SetTextStr;
    property TrailingLineBreak: Boolean read FTrailingLineBreak write FTrailingLineBreak;
    property ValueFromIndex[Index: Integer]: string read GetValueFromIndex write SetValueFromIndex;
    property Values[const Name: string]: string read GetValue write SetValue;
    property WriteBOM: Boolean read FWriteBOM write FWriteBOM;
  end;

  TStringList = class;

  TStringListSortCompare = function(List: TStringList; Index1, Index2: Integer): Integer;

  { A string list's item: its string and its object. }
  TStringItem = record
    FString: string;
    FObject: TObject;
  end;

  TStringItemList = array of TStringItem;

  { A list of strings with objects, as Delphi's: Sorted keeps them in CompareStrings' order (Windows' order of text in
    the invariant locale, without the letters' case unless CaseSensitive; ordinal with UseLocale False), Find a
    binary search of them, Duplicates what adding a string that is there does; OnChanging and OnChange told before and
    after each change, or once around BeginUpdate and EndUpdate; OwnsObjects frees the objects deleted with their
    strings. EStringListError for an index out of range, a string put into a sorted list, or a duplicate refused. }
  TStringList = class(TStrings)
  private
    FList: TStringItemList;
    FCount: Integer;
    FCapacity: Integer;
    FSorted: Boolean;
    FDuplicates: TDuplicates;
    FCaseSensitive: Boolean;
    FUseLocale: Boolean;
    FOwnsObject: Boolean;
    FOnChange: TNotifyEvent;
    FOnChanging: TNotifyEvent;
    procedure ExchangeItems(Index1, Index2: Integer);
    procedure Grow;
    procedure QuickSort(L, R: Integer; SCompare: TStringListSortCompare);
    procedure SetCaseSensitive(const Value: Boolean);
    procedure SetSorted(Value: Boolean);
    procedure SetUseLocale(const Value: Boolean);
  protected
    procedure Changed; virtual;
    procedure Changing; virtual;
    function CompareStrings(const S1, S2: string): Integer; override;
    function Get(Index: Integer): string; override;
    function GetCapacity: Integer; override;
    function GetCount: Integer; override;
    function GetObject(Index: Integer): TObject; override;
    procedure InsertItem(Index: Integer; const S: string; AObject: TObject); virtual;
    procedure Put(Index: Integer; const S: string); override;
    procedure PutObject(Index: Integer; AObject: TObject); override;
    procedure SetCapacity(NewCapacity: Integer); override;
    procedure SetUpdateState(Updating: Boolean); override;
  public
    constructor Create; overload;
    constructor Create(OwnsObjects: Boolean); overload;
    constructor Create(QuoteChar, Delimiter: Char); overload;
    constructor Create(Duplicates: TDuplicates; Sorted: Boolean; CaseSensitive: Boolean); overload;
    destructor Destroy; override;
    function Add(const S: string): Integer; override;
    function AddObject(const S: string; AObject: TObject): Integer; override;
    procedure Assign(Source: TPersistent); override;
    procedure Clear; override;
    procedure CustomSort(Compare: TStringListSortCompare); virtual;
    procedure Delete(Index: Integer); override;
    procedure Exchange(Index1, Index2: Integer); override;
    function Find(const S: string; var Index: Integer): Boolean; virtual;
    function IndexOf(const S: string): Integer; override;
    procedure Insert(Index: Integer; const S: string); override;
    procedure InsertObject(Index: Integer; const S: string; AObject: TObject); override;
    procedure Sort; virtual;
    property CaseSensitive: Boolean read FCaseSensitive write SetCaseSensitive;
    property Duplicates: TDuplicates read FDuplicates write FDuplicates;
    property OwnsObjects: Boolean read FOwnsObject write FOwnsObject;
    property Sorted: Boolean read FSorted write SetSorted;
    property UseLocale: Boolean read FUseLocale write SetUseLocale;
    property OnChange: TNotifyEvent read FOnChange write FOnChange;
    property OnChanging: TNotifyEvent read FOnChanging write FOnChanging;
  end;

  { The base of streams of bytes, as Delphi's: Read and Write the bytes they could, ReadBuffer and WriteBuffer all of them
    or EReadError and EWriteError; Seek moves the position, from the start, the position or the end; Size, the count of
    the stream's bytes; CopyFrom another stream's bytes, all of them from its start for a count of 0. }
  TStream = class(TObject)
  private
    function GetPosition: Int64;
    procedure SetPosition(const Pos: Int64);
  protected
    function GetSize: Int64; virtual;
    procedure SetSize(NewSize: Longint); overload; virtual;
    procedure SetSize(const NewSize: Int64); overload; virtual;
  public
    function Read(var Buffer; Count: Longint): Longint; overload; virtual; abstract;
    function Write(const Buffer; Count: Longint): Longint; overload; virtual; abstract;
    function Read(var Buffer: TBytes; Offset, Count: Longint): Longint; overload; virtual;
    function Write(const Buffer: TBytes; Offset, Count: Longint): Longint; overload; virtual;
    function Read(var Buffer: TBytes; Count: Longint): Longint; overload;
    function Write(const Buffer: TBytes; Count: Longint): Longint; overload;
    function Seek(Offset: Longint; Origin: Word): Longint; overload; virtual;
    function Seek(const Offset: Int64; Origin: TSeekOrigin): Int64; overload; virtual; abstract;
    procedure ReadBuffer(var Buffer; Count: Longint); overload;
    procedure ReadBuffer(var Buffer: TBytes; Count: Longint); overload;
    procedure ReadBuffer(var Buffer: TBytes; Offset, Count: Longint); overload;
    procedure WriteBuffer(const Buffer; Count: Longint); overload;
    procedure WriteBuffer(const Buffer: TBytes; Count: Longint); overload;
    procedure WriteBuffer(const Buffer: TBytes; Offset, Count: Longint); overload;
    function CopyFrom(const Source: TStream; Count: Int64 = 0): Int64;
    function ReadComponent(const Instance: TComponent): TComponent;
    function ReadComponentRes(const Instance: TComponent): TComponent;
    procedure WriteComponent(const Instance: TComponent);
    procedure WriteComponentRes(const ResName: string; const Instance: TComponent);
    procedure WriteDescendent(const Instance, Ancestor: TComponent);
    procedure WriteDescendentRes(const ResName: string; const Instance, Ancestor: TComponent);
    procedure WriteResourceHeader(const ResName: string; out FixupInfo: Integer);
    procedure FixupResourceHeader(FixupInfo: Integer);
    procedure ReadResHeader;
    property Position: Int64 read GetPosition write SetPosition;
    property Size: Int64 read GetSize write SetSize;
  end;

  { A stream of a handle's file, which it does not close. }
  THandleStream = class(TStream)
  protected
    FHandle: THandle;
    procedure SetSize(NewSize: Longint); override;
    procedure SetSize(const NewSize: Int64); override;
  public
    constructor Create(AHandle: THandle);
    function Read(var Buffer; Count: Longint): Longint; override;
    function Write(const Buffer; Count: Longint): Longint; override;
    function Seek(const Offset: Int64; Origin: TSeekOrigin): Int64; override;
    property Handle: THandle read FHandle;
  end;

  { A stream of a file it opens in a mode (SysUtils' fmOpenRead and the others), or makes with fmCreate, and closes:
    EFOpenError or EFCreateError where it cannot, both with dcc64 37.0's words ('Cannot create file "C:\Data\a.txt". The
    system cannot find the file specified'; TO-DO-PAS "Native Pascal: Bytes That Are Not UTF-8 Decoded as UTF-8, as
    dcc64", its probes). }
  TFileStream = class(THandleStream)
  private
    FFileName: string;
  public
    constructor Create(const AFileName: string; Mode: Word); overload;
    constructor Create(const AFileName: string; Mode: Word; Rights: Cardinal); overload;
    destructor Destroy; override;
    property FileName: string read FFileName;
  end;

  { A stream of bytes in memory, which its descendants keep. }
  TCustomMemoryStream = class(TStream)
  private
    FMemory: Pointer;
    FSize: NativeInt;
    FPosition: NativeInt;
  protected
    procedure SetPointer(Ptr: Pointer; const Size: NativeInt);
  public
    function Read(var Buffer; Count: Longint): Longint; override;
    function Seek(const Offset: Int64; Origin: TSeekOrigin): Int64; override;
    procedure SaveToStream(Stream: TStream); virtual;
    procedure SaveToFile(const FileName: string);
    property Memory: Pointer read FMemory;
  end;

  { A stream of bytes in memory it allocates, growing by 8 KB. }
  TMemoryStream = class(TCustomMemoryStream)
  private
    FCapacity: NativeInt;
    procedure SetCapacity(NewCapacity: NativeInt);
  protected
    function Realloc(var NewCapacity: NativeInt): Pointer; virtual;
    property Capacity: NativeInt read FCapacity write SetCapacity;
  public
    destructor Destroy; override;
    procedure Clear;
    procedure LoadFromStream(Stream: TStream);
    procedure LoadFromFile(const FileName: string);
    procedure SetSize(NewSize: Longint); override;
    procedure SetSize(const NewSize: Int64); override;
    function Write(const Buffer; Count: Longint): Longint; override;
  end;

  { A memory stream whose bytes are an array of bytes (Bytes, as long as its capacity). }
  TBytesStream = class(TMemoryStream)
  private
    FBytes: TBytes;
  protected
    function Realloc(var NewCapacity: NativeInt): Pointer; override;
  public
    constructor Create; overload;
    constructor Create(const ABytes: TBytes); overload;
    property Bytes: TBytes read FBytes;
  end;

  { A bytes stream of a string's characters in an encoding, the default Windows' ANSI code page's, as Delphi's on
    Windows: DataString its bytes as a string, ReadString and WriteString strings at its position. }
  TStringStream = class(TBytesStream)
  private
    FEncoding: TEncoding;
    FOwnsEncoding: Boolean;
    function GetDataString: string;
  public
    constructor Create; overload;
    constructor Create(const AString: string); overload;
    constructor Create(const AString: string; AEncoding: TEncoding; AOwnsEncoding: Boolean = True); overload;
    constructor Create(const ABytes: TBytes); overload;
    destructor Destroy; override;
    function ReadString(Count: Longint): string;
    procedure WriteString(const AString: string);
    property DataString: string read GetDataString;
    property Encoding: TEncoding read FEncoding;
  end;

  { A reader of text, character by character or line by line, as Delphi's: Peek and Read give a character's code, -1 at
    the end; Read and ReadBlock of an array the characters given, -1 where there were none; ReadLine a line without its
    end (CR, LF, or CR and LF), '' at the end; ReadToEnd the rest; Rewind reads again from the start. }
  TTextReader = class
  public
    procedure Close; virtual; abstract;
    function Peek: Integer; virtual; abstract;
    function Read: Integer; overload; virtual; abstract;
    function Read(var Buffer: TCharArray; Index, Count: Integer): Integer; overload; virtual; abstract;
    function ReadBlock(var Buffer: TCharArray; Index, Count: Integer): Integer; virtual; abstract;
    function ReadLine: string; virtual; abstract;
    function ReadToEnd: string; virtual; abstract;
    procedure Rewind; virtual; abstract;
  end;

  { A stream's text in an encoding, as dcc64 37.0's (TO-DO-PAS "Native Pascal: Bytes That Are Not UTF-8 Decoded as UTF-8,
    as dcc64", its probes): UTF-8 where no encoding is given, the byte order mark found (UTF-8's, UTF-16's or big-endian
    UTF-16's) where DetectBOM is True or no encoding is given, the encoding's own preamble skipped where the text begins
    with it, at the first read and after Rewind; read BufferSize bytes at a time (128 at least) and decoded a buffer at a
    time, so that bytes that are not UTF-8 raise EEncodingError where their buffer is first read, the last bytes of a
    buffer that may begin a character (its last continuation bytes and the byte before them where that is not ASCII)
    kept for the next. A file's reader opens it to read, others free to read it, and frees its stream; a stream's reader
    frees it after OwnStream. Close frees a stream it owns; after it, ReadLine and ReadToEnd give '', Peek and Read -1,
    and EndOfStream is True only where the stream's end had been read (until Rewind). EArgumentException where the
    stream or the encoding is nil; ERangeError for an array's index and count that do not fit, where there are
    characters to read (at the end, Read and ReadBlock give -1 first). }
  TStreamReader = class(TTextReader)
  private
    FStream: TStream;
    FOwnsStream: Boolean;
    FEncoding: TEncoding;
    FDetectBOM: Boolean;
    FBufferSize: Integer;
    FAtStart: Boolean;
    FClosed: Boolean;
    FEnded: Boolean;
    FKept: TBytes;
    FChars: string;
    FCharPos: Integer;
    function Fill: Boolean;
    function HasChars: Boolean;
    function GetEndOfStream: Boolean;
    procedure CheckArray(const Buffer: TCharArray; Index, Count: Integer);
  public
    constructor Create(Stream: TStream); overload;
    constructor Create(Stream: TStream; DetectBOM: Boolean); overload;
    constructor Create(Stream: TStream; Encoding: TEncoding; DetectBOM: Boolean = False; BufferSize: Integer = 4096);
      overload;
    constructor Create(const Filename: string); overload;
    constructor Create(const Filename: string; DetectBOM: Boolean); overload;
    constructor Create(const Filename: string; Encoding: TEncoding; DetectBOM: Boolean = False;
      BufferSize: Integer = 4096); overload;
    destructor Destroy; override;
    procedure Close; override;
    procedure DiscardBufferedData;
    procedure OwnStream;
    function Peek: Integer; override;
    function Read: Integer; overload; override;
    function Read(var Buffer: TCharArray; Index, Count: Integer): Integer; overload; override;
    function ReadBlock(var Buffer: TCharArray; Index, Count: Integer): Integer; override;
    function ReadLine: string; override;
    function ReadToEnd: string; override;
    procedure Rewind; override;
    property BaseStream: TStream read FStream;
    property CurrentEncoding: TEncoding read FEncoding;
    property EndOfStream: Boolean read GetEndOfStream;
  end;

  { A module's resource as a read-only memory stream: by name or by number, of a type (RT_RCDATA); EResNotFound where
    the module has none; writing raises EStreamError. }
  TResourceStream = class(TCustomMemoryStream)
  private
    HResInfo: THandle;
    HGlobal: THandle;
    procedure Initialize(Instance: THandle; Name, ResType: PChar; FromID: Boolean);
  public
    constructor Create(Instance: THandle; const ResName: string; ResType: PChar);
    constructor CreateFromID(Instance: THandle; ResID: Integer; ResType: PChar);
    destructor Destroy; override;
    function Write(const Buffer; Count: Longint): Longint; override;
  end;

  { Whether an adapter frees its stream (soOwned) or not (soReference). }
  TStreamOwnership = (soReference, soOwned);

  { A stream as COM's IStream, for what Windows reads and writes through one: reading, writing, seeking, sizing, copying
    and Stat go to the stream; Commit does nothing; Revert, LockRegion and UnlockRegion are not supported, nor is Clone. }
  TStreamAdapter = class(TInterfacedObject, IStream)
  private
    FStream: TStream;
    FOwnership: TStreamOwnership;
  public
    constructor Create(Stream: TStream; Ownership: TStreamOwnership = soReference);
    destructor Destroy; override;
    function Read(pv: Pointer; cb: FixedUInt; pcbRead: PFixedUInt): HResult; virtual; stdcall;
    function Write(pv: Pointer; cb: FixedUInt; pcbWritten: PFixedUInt): HResult; virtual; stdcall;
    function Seek(dlibMove: Largeint; dwOrigin: DWORD; out libNewPosition: LargeUInt): HResult; virtual; stdcall;
    function SetSize(libNewSize: LargeUInt): HResult; virtual; stdcall;
    function CopyTo(stm: IStream; cb: LargeUInt; out cbRead: LargeUInt; out cbWritten: LargeUInt): HResult; virtual; stdcall;
    function Commit(grfCommitFlags: DWORD): HResult; virtual; stdcall;
    function Revert: HResult; virtual; stdcall;
    function LockRegion(libOffset: LargeUInt; cb: LargeUInt; dwLockType: DWORD): HResult; virtual; stdcall;
    function UnlockRegion(libOffset: LargeUInt; cb: LargeUInt; dwLockType: DWORD): HResult; virtual; stdcall;
    function Stat(out statstg: TStatStg; grfStatFlag: DWORD): HResult; virtual; stdcall;
    function Clone(out stm: IStream): HResult; virtual; stdcall;
    property Stream: TStream read FStream;
    property StreamOwnership: TStreamOwnership read FOwnership write FOwnership;
  end;

  TComponentClass = class of TComponent;
  TBasicAction = class;
  { A procedure called with each of a component's children (TComponent.GetChildren). }
  TGetChildProc = procedure(Child: TComponent) of object;

  { The component that implements an interface (TComponent.IsImplementorOf, ReferenceInterface). }
  IInterfaceComponentReference = interface
    ['{E28B1858-EC86-4559-8FCD-6B4F824151ED}']
    function GetComponent: TComponent;
  end;

  { Observers (TO-DO-PAS "System.Classes for the VCL: Observers"), as Delphi's: what a component tells of its changes to
    those who watch it, such as the live bindings' links. An observer is an IObserver, Active while it watches; a single
    cast one (ISingleCastObserver) is the only one of its kind on a component, but for edit links that only read; a multi
    cast one (IMultiCastObserver) one of many. Their kinds are numbers (TObserverMapping's IDs). }
  IObserver = interface;
  TObserverToggleEvent = reference to procedure(const AObserver: IObserver; const Value: Boolean);

  IObserver = interface
    ['{B03253D8-7720-4B68-B10A-E3E79B91ECD3}']
    procedure Removed;
    function GetActive: Boolean;
    procedure SetActive(Value: Boolean);
    function GetOnObserverToggle: TObserverToggleEvent;
    procedure SetOnObserverToggle(AEvent: TObserverToggleEvent);
    property OnObserverToggle: TObserverToggleEvent read GetOnObserverToggle write SetOnObserverToggle;
    property Active: Boolean read GetActive write SetActive;
  end;

  ISingleCastObserver = interface(IObserver)
    ['{D0395F17-52AA-4515-93A5-5B292F03AA7B}']
  end;

  IMultiCastObserver = interface(IObserver)
    ['{C19CB01E-1233-4405-8A30-7987DF2C3690}']
  end;

  { How an edit link's field shows. }
  IEditFormatLink = interface
    ['{D1CE0112-FA41-4922-A9F1-D4641C02AA05}']
    function GetDisplayName: string;
    function GetDisplayWidth: Integer;
    function GetDisplayTextWidth: Integer;
    function GetReadOnly: Boolean;
    function GetVisible: Boolean;
    function GetCurrency: Boolean;
    function GetEditMask: string;
    function GetAlignment: TAlignment;
    function GetMaxLength: Integer;
    property DisplayName: string read GetDisplayName;
    property DisplayWidth: Integer read GetDisplayWidth;
    property DisplayTextWidth: Integer read GetDisplayTextWidth;
    property ReadOnly: Boolean read GetReadOnly;
    property Visible: Boolean read GetVisible;
    property Currency: Boolean read GetCurrency;
    property EditMask: string read GetEditMask;
    property Alignment: TAlignment read GetAlignment;
    property MaxLength: Integer read GetMaxLength;
  end;

  { What links an editing control to its value (TObserverMapping.EditLinkID). }
  IEditLinkObserver = interface(ISingleCastObserver)
    ['{E88C2705-7C5A-4E66-9B81-447D05D5E640}']
    procedure Update;
    function Edit: Boolean;
    procedure Reset;
    procedure Modified;
    function IsModified: Boolean;
    function IsValidChar(AKey: Char): Boolean;
    function IsRequired: Boolean;
    function GetIsReadOnly: Boolean;
    procedure SetIsReadOnly(Value: Boolean);
    property IsReadOnly: Boolean read GetIsReadOnly write SetIsReadOnly;
    function GetIsEditing: Boolean;
    property IsEditing: Boolean read GetIsEditing;
    procedure BeginUpdate;
    procedure EndUpdate;
    function GetUpdating: Boolean;
    property Updating: Boolean read GetUpdating;
    function GetFormatLink: IEditFormatLink;
    property FormatLink: IEditFormatLink read GetFormatLink;
  end;

  TObserverGetCurrentEvent = reference to function: TVarRec;

  { What links a grid to its values (TObserverMapping.EditGridLinkID). }
  IEditGridLinkObserver = interface(IEditLinkObserver)
    ['{A911B648-E1E5-4EEC-9FEE-D8E62FFA0E71}']
    function GetCurrent: TVarRec;
    property Current: TVarRec read GetCurrent;
    function GetOnObserverCurrent: TObserverGetCurrentEvent;
    procedure SetOnObserverCurrent(AEvent: TObserverGetCurrentEvent);
    property OnObserverCurrent: TObserverGetCurrentEvent read GetOnObserverCurrent write SetOnObserverCurrent;
  end;

  { What is told of a position's change (TObserverMapping.PositionLinkID); an observer may have either. }
  IPositionLinkObserver170 = interface
    ['{FA45CF0C-E8DB-4F9E-B53F-E072C94659F6}']
    procedure PosChanged;
  end;

  IPositionLinkObserver = interface(IPositionLinkObserver170)
    ['{E78B0035-6802-447C-A80A-0AEC04AD851F}']
    procedure PosChanging;
  end;

  { What is told of a control's value (TObserverMapping.ControlValueID). }
  IControlValueObserver = interface
    ['{61DAC12C-B950-43CA-86B5-43D8E78012E8}']
    procedure ValueModified;
    procedure ValueUpdate;
  end;

  { An observer that follows each change (Track): an edit link or a control's value updated as it changes. }
  IObserverTrack = interface
    ['{8B9F22C3-FDA3-45FD-99E1-5A88481A9F95}']
    function GetTrack: Boolean;
    property Track: Boolean read GetTrack;
  end;

  { What steps a control through values (TObserverMapping.IteratorLinkID). }
  IIteratorLinkObserver = interface
    ['{8429848A-4447-4211-93D2-745543C7AB57}']
    procedure StartFrom(APosition: Integer);
    function MoveNext: Boolean;
    procedure UpdateControlComponent(AControl: TComponent);
    procedure Finish;
  end;

  { A component's observers by their IDs (TComponent.Observers): AddObserver adds an IObserver for IDs that
    OnCanObserve allows (else EObserverException), a single cast one only where its ID has none, or where it is an edit
    link and the others of its ID that edit are none or it only reads, OnObserverAdded told of each; RemoveObserver takes
    it away. IsObserving is whether one of an ID's observers is Active, TryIsObserving which; GetSingleCastObserver an
    ID's single cast observer (its first observer), GetMultiCastObserver its active multi cast ones, EObserverException
    where there is none. }
  TObservers = class
  public type
    TCanObserveEvent = reference to function(const ID: Integer): Boolean;
    TObserverAddedEvent = reference to procedure(const ID: Integer; const Observer: IObserver);
  private
    FObservers: TDictionary<Integer, IInterfaceList>;
    FCanObserve: TCanObserveEvent;
    FObserverAdded: TObserverAddedEvent;
  public
    constructor Create;
    destructor Destroy; override;
    property OnCanObserve: TCanObserveEvent read FCanObserve write FCanObserve;
    property OnObserverAdded: TObserverAddedEvent read FObserverAdded write FObserverAdded;
    function CanObserve(const ID: Integer): Boolean; overload; virtual;
    procedure AddObserver(const ID: Integer; const AIntf: IInterface); overload; virtual;
    procedure AddObserver(const IDs: array of Integer; const AIntf: IInterface); overload; virtual;
    procedure RemoveObserver(const ID: Integer; const AIntf: IInterface); overload; virtual;
    procedure RemoveObserver(const IDs: array of Integer; const AIntf: IInterface); overload; virtual;
    function IsObserving(const ID: Integer): Boolean; overload; virtual;
    function TryIsObserving(const ID: Integer; out AIntf: IInterface): Boolean; virtual;
    function GetSingleCastObserver(const ID: Integer): IInterface; virtual;
    function GetMultiCastObserver(const ID: Integer): IInterfaceList; virtual;
  end;

  { What controls tell their observers, as Delphi's: an edit link's (EditLink...) and a grid's (EditGridLink...) calls,
    EObserverException where the observers have none; a position's change (PositionLink...), a control's value's
    (ControlValue...), and an iterator's steps (IteratorLink...) told to each of their observers that has the interface.
    ListSelectionChanged, AllowControlChange and ControlChanged tell a list's or a control's change to those it has. }
  TLinkObservers = class
  public
    class function GetEditGridLink(const AObservers: TObservers): IEditGridLinkObserver; static;
    class function GetEditLink(const AObservers: TObservers): IEditLinkObserver; static;
    class procedure EditLinkUpdate(const AObservers: TObservers); static;
    class function EditLinkTrackUpdate(const AObservers: TObservers): Boolean; static;
    class procedure EditLinkReset(const AObservers: TObservers); static;
    class procedure EditLinkModified(AObservers: TObservers); static;
    class function EditLinkIsModified(const AObservers: TObservers): Boolean; static;
    class function EditLinkIsValidChar(const AObservers: TObservers; AKey: Char): Boolean; static;
    class function EditLinkIsEditing(const AObservers: TObservers): Boolean; static;
    class function EditLinkEdit(const AObservers: TObservers): Boolean; static;
    class procedure EditLinkSetIsReadOnly(const AObservers: TObservers; AValue: Boolean); static;
    class function EditLinkIsReadOnly(const AObservers: TObservers): Boolean; static;
    class procedure EditGridLinkUpdate(const AObservers: TObservers); static;
    class procedure EditGridLinkReset(const AObservers: TObservers); static;
    class procedure EditGridLinkModified(const AObservers: TObservers); static;
    class function EditGridLinkIsModified(const AObservers: TObservers): Boolean; static;
    class function EditGridLinkIsValidChar(const AObservers: TObservers; AKey: Char): Boolean; static;
    class function EditGridLinkIsEditing(const AObservers: TObservers): Boolean; static;
    class function EditGridLinkEdit(const AObservers: TObservers): Boolean; static;
    class function EditGridLinkIsReadOnly(const AObservers: TObservers): Boolean; static;
    class procedure EditGridLinkSetIsReadOnly(const AObservers: TObservers; AValue: Boolean); static;
    class procedure PositionLinkPosChanged(const AObservers: TObservers); static;
    class procedure PositionLinkPosChanging(const AObservers: TObservers); static;
    class procedure ListSelectionChanged(const AObservers: TObservers); static;
    class procedure ControlValueUpdate(AObservers: TObservers); static;
    class procedure ControlValueModified(AObservers: TObservers); static;
    class function ControlValueTrackUpdate(const AObservers: TObservers): Boolean; static;
    class function AllowControlChange(const AControl: TComponent): Boolean; static;
    class procedure ControlChanged(const AControl: TComponent); static;
    class procedure IteratorLinkStartFrom(const AObservers: TObservers; APosition: Integer); static;
    class function IteratorLinkMoveNext(const AObservers: TObservers): Boolean; static;
    class procedure IteratorLinkUpdateControlComponent(const AObservers: TObservers; AControl: TComponent); static;
    class procedure IteratorLinkFinish(const AObservers: TObservers); static;
  end;

  { The observers' IDs: Delphi's own kinds below MappedID, and an ID above it for each other kind's name
    (GetObserverID, the same for the same name but for case). }
  TObserverMapping = class
  public const
    EditLinkID = 1;
    EditGridLinkID = 2;
    PositionLinkID = 3;
    ControlValueID = 4;
    IteratorLinkID = 5;
    MappedID = 100;
  private
    FMappings: TStringList;
    class var FInstance: TObserverMapping;
  protected
    class function Instance: TObserverMapping;
  public
    constructor Create;
    destructor Destroy; override;
    class destructor Destroy;
    class function GetObserverID(const Key: string): Integer;
  end;

  EObserverException = class(Exception);

  { A component's components in order, for for-in. }
  TComponentEnumerator = class
  private
    FIndex: Integer;
    FComponent: TComponent;
  public
    constructor Create(AComponent: TComponent);
    function GetCurrent: TComponent;
    function MoveNext: Boolean;
    property Current: TComponent read GetCurrent;
  end;

  { An asynchronous call's state and its dispatch, as Delphi's TBaseAsyncResult (TO-DO-PAS "System.Classes for the VCL:
    Asynchronous Results and Login Credentials"); a descendant's AsyncDispatch makes the call. Invoke schedules it
    (Schedule: TThread.Queue's, at once on the main thread) and gives its IAsyncResult, the result kept until the call
    completed. DoAsyncDispatch makes the call and completes it (Complete sets its AsyncWaitEvent): an exception of the call
    is raised again where it ran on the thread that invoked it (CompletedSynchronously), else kept for WaitForCompletion,
    which waits until the call completed and raises it. Cancel asks DoCancel (False here) unless it was cancelled and has
    not completed. Dispatch makes the call of a result a descendant's Schedule kept for later (the VCL's controls, in their
    window's thread). Create without a context raises ENoConstructException; Destroy of a result invoked and not completed
    cancels it and waits for it. Written for Native Pascal: its flags are bits of an integer, set by compare-and-exchange. }
  TBaseAsyncResult = class abstract(TInterfacedObject, IAsyncResult)
  private
    FContext: TObject;
    FFlags: Integer;
    FInvokingThread: TThreadID;
    FAsyncHandle: TMultiWaitEvent;
    procedure SetFlags(Flags: Integer);
    function GetAsyncContext: TObject;
    function GetAsyncWaitEvent: TMultiWaitEvent;
    function GetCompletedSynchronously: Boolean;
    function GetIsCompleted: Boolean;
    function GetIsCancelled: Boolean;
    property AsyncWaitEvent: TMultiWaitEvent read GetAsyncWaitEvent;
  protected
    FInvokingException: TObject;
    procedure AsyncDispatch; virtual; abstract;
    procedure Complete; virtual;
    procedure DoAsyncDispatch;
    procedure Schedule; virtual;
    constructor Create(const AContext: TObject); overload;
    property Context: TObject read FContext;
    function DoCancel: Boolean; virtual;
  public
    constructor Create; overload;
    destructor Destroy; override;
    function Cancel: Boolean;
    function Invoke: IAsyncResult;
    procedure WaitForCompletion;
    class procedure Dispatch(const AsyncResult: TBaseAsyncResult); reintroduce; static; inline;
    property IsCancelled: Boolean read GetIsCancelled;
  end;

  { The methods and the anonymous methods TComponent.BeginInvoke calls, as Delphi's: of the call's IAsyncResult, with an
    object as its result, with the parameters of an array of const. }
  TAsyncProcedureEvent = procedure (const ASyncResult: IAsyncResult) of object;
  TAsyncFunctionEvent = procedure (const ASyncResult: IAsyncResult; out Result: TObject) of object;
  TAsyncConstArrayProcedureEvent = procedure (const ASyncResult: IAsyncResult; const Params: array of const) of object;
  TAsyncConstArrayFunctionEvent = procedure (const ASyncResult: IAsyncResult; out Result: TObject; const Params: array of const) of object;
  TAsyncConstArrayProc = reference to procedure (const Params: array of const);
  TAsyncConstArrayFunc<TResult> = reference to function (const Params: array of const): TResult;
  TAsyncCallback = reference to procedure (const ASyncResult: IAsyncResult);
  TAsyncCallbackEvent = TAsyncProcedureEvent;

  { A component, as Delphi's: its owner frees it, and it frees the components it owns; a name (an identifier, unique
    among its owner's components but for case: EComponentError), FindComponent's; Notification told of each component
    inserted into or removed from its owner, and of each component it asked FreeNotification of that is freed; a Tag.
    Its interfaces are not counted (_AddRef and _Release give -1): its owner, or its creator, frees it. The VCL's parts
    of it (TO-DO-PAS "System.Classes for the VCL: Collections and Actions"): its children for streaming (GetChildren,
    GetChildOwner, GetChildParent, GetParentComponent, HasParent, SetParentComponent, SetChildOrder, none of its own),
    Loaded, Updating and Updated (its state's csLoading and csUpdating), ValidateContainer and ValidateInsert (asked
    before it is inserted), ExecuteAction and UpdateAction (by the action, where it handles this component), its
    style, its design state set down its components (SetDesigning, SetAncestor, SetInline). Its asynchronous calls
    (TO-DO-PAS "System.Classes for the VCL: Asynchronous Results and Login Credentials"): BeginInvoke of a procedure
    or a function, anonymous or a method, with the parameters of an array of const or without, its result scheduled by
    AsyncSchedule (TThread.Queue's; EInvalidOperation while the component is destroyed), which a descendant overrides
    (the VCL's controls, in their window's thread); EndInvoke and EndFunctionInvoke wait until the call completed and
    give its result. }
  TComponent = class(TPersistent, IInterface, IInterfaceComponentReference)
  protected type
    { The results of BeginInvoke's calls, as Delphi's: a component's, which its AsyncSchedule schedules; with the
      parameters of an array of const, which TAsyncConstArrayResult keeps (Native Pascal's FParams, the array copied, what
      its pointers reach copied with it, a PChar or a PWideChar as a string as Delphi's; a variant stays a variant and a
      currency a currency, which Delphi's TValues turn into their values' kinds); of a procedure or a function, anonymous
      or a method, whose result GetRetVal gives once the call completed. }
    TComponentAsyncResult = class(TBaseAsyncResult)
    private
      FComponent: TComponent;
    protected
      procedure Schedule; override;
      constructor Create(const AContext: TObject; const AComponent: TComponent);
    end;
    TAsyncConstArrayResult = class(TComponentAsyncResult)
    protected
      FParams: TArray<TVarRec>;
      constructor Create(const AContext: TObject; const AComponent: TComponent; const Params: array of const);
    public
      destructor Destroy; override;
    end;
    TAsyncConstArrayProcResult = class sealed(TAsyncConstArrayResult)
    private
      FAsyncProcedure: TAsyncConstArrayProc;
    protected
      procedure AsyncDispatch; override;
      constructor Create(const AAsyncProcedure: TAsyncConstArrayProc; const AContext: TObject; const AComponent: TComponent; const Params: array of const);
    end;
    TAsyncConstArrayFuncResult<TResult> = class sealed(TAsyncConstArrayResult)
    private
      FRetVal: TResult;
      FAsyncFunction: TAsyncConstArrayFunc<TResult>;
    protected
      constructor Create(const AAsyncFunction: TAsyncConstArrayFunc<TResult>; const AContext: TObject; const AComponent: TComponent; const Params: array of const);
      procedure AsyncDispatch; override;
      function GetRetVal: TResult;
    end;
    TAsyncConstArrayProcedureResult = class sealed(TAsyncConstArrayResult)
    private
      FAsyncProcedure: TAsyncConstArrayProcedureEvent;
    protected
      procedure AsyncDispatch; override;
      constructor Create(const AAsyncProcedure: TAsyncConstArrayProcedureEvent; const AContext: TObject; const AComponent: TComponent; const Params: array of const);
    end;
    TAsyncConstArrayFunctionResult = class sealed(TAsyncConstArrayResult)
    private
      FRetVal: TObject;
      FAsyncFunction: TAsyncConstArrayFunctionEvent;
    protected
      constructor Create(const AAsyncFunction: TAsyncConstArrayFunctionEvent; const AContext: TObject; const AComponent: TComponent; const Params: array of const);
      procedure AsyncDispatch; override;
      function GetRetVal: TObject;
    end;
    TAsyncProcedureResult = class sealed(TComponentAsyncResult)
    private
      FAsyncProcedure: TProc;
    protected
      constructor Create(const AAsyncProcedure: TProc; const AContext: TObject; const AComponent: TComponent);
      procedure AsyncDispatch; override;
    end;
    TAsyncFunctionResult<TResult> = class sealed(TComponentAsyncResult)
    private
      FRetVal: TResult;
      FAsyncFunction: TFunc<TResult>;
    protected
      constructor Create(const AAsyncFunction: TFunc<TResult>; const AContext: TObject; const AComponent: TComponent);
      procedure AsyncDispatch; override;
      function GetRetVal: TResult;
    end;
    TAsyncProcedureResultEvent = class sealed(TComponentAsyncResult)
    private
      FAsyncProcedure: TAsyncProcedureEvent;
    protected
      constructor Create(const AAsyncProcedure: TAsyncProcedureEvent; const AContext: TObject; const AComponent: TComponent);
      procedure AsyncDispatch; override;
    end;
    TAsyncFunctionResultEvent = class sealed(TComponentAsyncResult)
    private
      FRetVal: TObject;
      FAsyncFunction: TAsyncFunctionEvent;
    protected
      constructor Create(const AAsyncFunction: TAsyncFunctionEvent; const AContext: TObject; const AComponent: TComponent);
      procedure AsyncDispatch; override;
      function GetRetVal: TObject;
    end;
  private
    FOwner: TComponent;
    FName: TComponentName;
    FTag: NativeInt;
    FComponents: TList;
    FFreeNotifies: TList;
    FComponentState: TComponentState;
    FDesignInfo: TDesignInfo;
    FVCLComObject: Pointer;
    FObservers: TObservers;
    function GetComponent(AIndex: Integer): TComponent;
    function GetComponentCount: Integer;
    function GetComponentIndex: Integer;
    procedure Insert(AComponent: TComponent);
    procedure Remove(AComponent: TComponent);
    procedure RemoveNotification(AComponent: TComponent);
    procedure SetComponentIndex(Value: Integer);
    procedure SetReference(Enable: Boolean);
    function IInterfaceComponentReference.GetComponent = IntfGetComponent;
    function IntfGetComponent: TComponent;
    procedure ReadLeft(Reader: TReader);
    procedure ReadTop(Reader: TReader);
    procedure WriteLeft(Writer: TWriter);
    procedure WriteTop(Writer: TWriter);
  protected
    FComponentStyle: TComponentStyle;
    procedure ChangeName(const NewName: TComponentName);
    procedure DefineProperties(Filer: TFiler); override;
    procedure GetChildren(Proc: TGetChildProc; Root: TComponent); dynamic;
    function GetChildOwner: TComponent; dynamic;
    function GetChildParent: TComponent; dynamic;
    function GetOwner: TPersistent; override;
    procedure Loaded; virtual;
    procedure Notification(AComponent: TComponent; Operation: TOperation); virtual;
    procedure ReadState(Reader: TReader); virtual;
    procedure SetAncestor(Value: Boolean);
    procedure SetDesigning(Value: Boolean; SetChildren: Boolean = True);
    procedure SetInline(Value: Boolean);
    procedure SetDesignInstance(Value: Boolean);
    procedure SetName(const NewName: TComponentName); virtual;
    procedure SetChildOrder(Child: TComponent; Order: Integer); dynamic;
    procedure SetParentComponent(Value: TComponent); dynamic;
    procedure Updating; dynamic;
    procedure Updated; dynamic;
    procedure ValidateRename(AComponent: TComponent; const CurName, NewName: string); virtual;
    procedure ValidateContainer(AComponent: TComponent); dynamic;
    procedure ValidateInsert(AComponent: TComponent); dynamic;
    function QueryInterface(const IID: TGUID; out Obj): HResult; virtual; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    function CanObserve(const ID: Integer): Boolean; virtual;
    procedure ObserverAdded(const ID: Integer; const Observer: IObserver); virtual;
    function GetObservers: TObservers; virtual;
    procedure AsyncSchedule(const ASyncResult: TBaseAsyncResult); virtual;
  public
    constructor Create(AOwner: TComponent); virtual;
    destructor Destroy; override;
    procedure BeforeDestruction; override;
    procedure DestroyComponents;
    procedure Destroying;
    function ExecuteAction(Action: TBasicAction): Boolean; dynamic;
    function FindComponent(const AName: string): TComponent;
    procedure FreeNotification(AComponent: TComponent);
    procedure FreeOnRelease;
    function GetEnumerator: TComponentEnumerator;
    function GetParentComponent: TComponent; dynamic;
    function GetNamePath: string; override;
    function HasParent: Boolean; dynamic;
    procedure InsertComponent(AComponent: TComponent);
    procedure RemoveComponent(AComponent: TComponent);
    procedure RemoveFreeNotification(AComponent: TComponent);
    procedure SetSubComponent(IsSubComponent: Boolean);
    function UpdateAction(Action: TBasicAction): Boolean; virtual;
    procedure WriteState(Writer: TWriter); virtual;
    function IsImplementorOf(const I: IInterface): Boolean;
    function ReferenceInterface(const I: IInterface; Operation: TOperation): Boolean;
    function BeginInvoke(const AProc: TProc; const AContext: TObject = nil): IAsyncResult; overload;
    function BeginInvoke(const AProc: TAsyncProcedureEvent; const AContext: TObject = nil): IAsyncResult; overload;
    function BeginInvoke<TResult>(const AFunc: TFunc<TResult>; const AContext: TObject = nil): IAsyncResult; overload;
    function BeginInvoke(const AProc: TAsyncConstArrayProc; const Params: array of const; const AContext: TObject = nil): IAsyncResult; overload;
    function BeginInvoke<TResult>(const AFunc: TAsyncConstArrayFunc<TResult>; const Params: array of const; const AContext: TObject = nil): IAsyncResult; overload;
    function BeginInvoke(const AProc: TAsyncConstArrayProcedureEvent; const Params: array of const; const AContext: TObject = nil): IAsyncResult; overload;
    function BeginInvoke(const AFunc: TAsyncConstArrayFunctionEvent; const Params: array of const; const AContext: TObject = nil): IAsyncResult; overload;
    function BeginInvoke(const AFunc: TAsyncFunctionEvent; const AContext: TObject = nil): IAsyncResult; overload;
    procedure EndInvoke(const ASyncResult: IAsyncResult); overload;
    function EndInvoke<TResult>(const AsyncResult: IAsyncResult): TResult; overload;
    function EndFunctionInvoke(const AsyncResult: IAsyncResult): TObject;
    property ComponentCount: Integer read GetComponentCount;
    property ComponentIndex: Integer read GetComponentIndex write SetComponentIndex;
    property Components[Index: Integer]: TComponent read GetComponent;
    property ComponentState: TComponentState read FComponentState;
    property ComponentStyle: TComponentStyle read FComponentStyle;
    property DesignInfo: TDesignInfo read FDesignInfo write FDesignInfo;
    property Owner: TComponent read FOwner;
    property VCLComObject: Pointer read FVCLComObject write FVCLComObject;
    property Observers: TObservers read GetObservers;
  published
    property Name: TComponentName read FName write SetName stored False;
    property Tag: NativeInt read FTag write FTag default 0;
  end;

  { The error of a login credential service that is not registered. }
  ELoginCredentialError = class(Exception);

  { The services that ask for a user's login credentials, as Delphi's TLoginCredentialService (TO-DO-PAS "System.Classes
    for the VCL: Asynchronous Results and Login Credentials"), the VCL's dialogs registering theirs: a handler registered
    for a context's name (RegisterLoginHandler, again where the handler's last registration is of another context;
    UnregisterLoginHandler) is called with a callback to give the credentials to; GetLoginCredentialEvent gives the last
    registered of the context's name, the case ignored, else the last of the default context (''), else nil;
    GetLoginCredentials calls it with the callback, an anonymous function or the strings to set where it succeeds, and
    raises ELoginCredentialError where there is none. }
  TLoginCredentialService = class sealed
  public const
    Default = '';
    DefaultUsrPw = 'DefaultUsrPw';
    DefaultUsrPwDm = 'DefaultUsrPwDm';
  public type
    TLoginFunc = reference to function (const Username, Password, Domain: string): Boolean;
    TLoginEvent = procedure (Sender: TObject; const Username, Password, Domain: string; var Handled: Boolean) of object;
    TLoginCredentialEvent = procedure (Sender: TObject; Callback: TLoginEvent; var Success: Boolean) of object;
  strict private type
    TLoginCredentialEventObject = class
      Handler: TLoginCredentialEvent;
      constructor Create(const NewHandler: TLoginCredentialEvent);
    end;
    TLoginFuncProxy = class
    private
      FLoginFunc: TLoginFunc;
      procedure LoginEvent(Sender: TObject; const Username, Password, Domain: string; var Handled: Boolean);
    public
      constructor Create(const ALoginFunc: TLoginFunc);
    end;
  strict private class var
    FLoginHandlers: TStringList;
  strict private
    class constructor Create;
    class destructor Destroy;
    class function IndexOfHandler(const Context: TLoginCredentialEvent): Integer; static;
  public
    class procedure RegisterLoginHandler(const Context: string; const HandlerEvent: TLoginCredentialEvent); static;
    class procedure UnregisterLoginHandler(const Context: string; const HandlerEvent: TLoginCredentialEvent); static;
    class function GetLoginCredentialEvent(const Context: string): TLoginCredentialEvent; static;
    class function GetLoginCredentials(const Context: string; Sender: TObject; const Callback: TLoginEvent): Boolean; overload; static;
    class function GetLoginCredentials(const Context: string; const Callback: TLoginFunc): Boolean; overload; static;
    class function GetLoginCredentials(const Context: string; var Username, Password: string): Boolean; overload; static;
    class function GetLoginCredentials(const Context: string; var Username, Password, Domain: string): Boolean; overload; static;
  end;

  { What links a client (a control, a menu item) to an action: the action's changes told to the client (Change, OnChange),
    the action executed and updated for it. }
  TBasicActionLink = class(TObject)
  private
    FOnChange: TNotifyEvent;
    FAction: TBasicAction;
  protected
    procedure AssignClient(AClient: TObject); virtual;
    procedure Change; virtual;
    function IsOnExecuteLinked: Boolean; virtual;
    procedure SetAction(Value: TBasicAction); virtual;
    procedure SetOnExecute(Value: TNotifyEvent); virtual;
  public
    constructor Create(AClient: TObject); virtual;
    destructor Destroy; override;
    function Execute(AComponent: TComponent = nil): Boolean; virtual;
    function Update: Boolean; virtual;
    property Action: TBasicAction read FAction write SetAction;
    property OnChange: TNotifyEvent read FOnChange write FOnChange;
  end;

  TBasicActionLinkClass = class of TBasicActionLink;
  TActionEvent = procedure(Action: TBasicAction; var Handled: Boolean) of object;
  THintEvent = procedure(var HintStr: string; var CanShow: Boolean) of object;

  { An action, as Delphi's: Execute calls OnExecute, Update OnUpdate, each True where it is assigned; its links
    (RegisterChanges) told of its changes; ActionComponent the component that executes it meanwhile. }
  TBasicAction = class(TComponent)
  private
    FClients: TList<TBasicActionLink>;
    FActionComponent: TComponent;
    FOnChange: TNotifyEvent;
    FOnExecute: TNotifyEvent;
    FOnUpdate: TNotifyEvent;
    function GetClientCount: Integer;
    function GetClient(Index: Integer): TBasicActionLink;
    procedure SetActionComponent(const Value: TComponent);
  protected
    procedure Change; virtual;
    procedure SetOnExecute(Value: TNotifyEvent); virtual;
    property OnChange: TNotifyEvent read FOnChange write FOnChange;
    procedure Notification(AComponent: TComponent; Operation: TOperation); override;
    property ClientCount: Integer read GetClientCount;
    property Clients[Index: Integer]: TBasicActionLink read GetClient;
    procedure RegisterChanges(const Value: TBasicActionLink);
    procedure UnRegisterChanges(const Value: TBasicActionLink);
  public
    constructor Create(AOwner: TComponent); override;
    destructor Destroy; override;
    function Suspended: Boolean; virtual;
    function HandlesTarget(Target: TObject): Boolean; virtual;
    procedure UpdateTarget(Target: TObject); virtual;
    procedure ExecuteTarget(Target: TObject); virtual;
    function Execute: Boolean; dynamic;
    function Update: Boolean; virtual;
    property ActionComponent: TComponent read FActionComponent write SetActionComponent;
    property OnExecute: TNotifyEvent read FOnExecute write SetOnExecute;
    property OnUpdate: TNotifyEvent read FOnUpdate write FOnUpdate;
  end;

  TBasicActionClass = class of TBasicAction;

  { The streaming of components (TO-DO-PAS "System.Classes for the VCL: The Streaming of Components"), as Delphi's
    binary format has it: a stream begins with FilerSignature ('TPF0'); a component is its prefix (TFilerFlags, ORed
    with $F0, and the child's position where ffChildPos), its class's name and its name, each a byte of its UTF-8 length
    and the bytes, its properties until vaNull, each its name (a path through objects' properties, 'Font.Name') and its
    value, then its children until vaNull. A value is its TValueType's byte and its data, little-endian: integers in the
    fewest of 1, 2, 4 bytes (8 for vaInt64), a float as an 80-bit extended (vaExtended), a string of ASCII characters
    by a byte of its length (vaString) or four (vaLString), one of others in UTF-8 (vaUTF8String) or UTF-16
    (vaWString), whichever is shorter, an identifier (vaIdent: an enumeration's value, a component's name, a method's),
    a set its elements' names until an empty one, a list its values until vaNull, a collection its items, each a list
    of its properties. }
  TValueType = (vaNull, vaList, vaInt8, vaInt16, vaInt32, vaExtended, vaString, vaIdent, vaFalse, vaTrue, vaBinary,
    vaSet, vaLString, vaNil, vaCollection, vaSingle, vaCurrency, vaDate, vaWString, vaInt64, vaUTF8String, vaDouble);

  TFilerFlag = (ffInherited, ffChildPos, ffInline);
  TFilerFlags = set of TFilerFlag;

  TReaderProc = procedure(Reader: TReader) of object;
  TWriterProc = procedure(Writer: TWriter) of object;
  TStreamProc = procedure(Stream: TStream) of object;

  { What reads or writes components on a stream, through a buffer of BufSize bytes: Root, the component read or
    written as a whole, LookupRoot, the one its names are looked up in (a frame's inside its form), Ancestor, the
    component whose values a descendant's are written against, IgnoreChildren, whether a component's children are left
    out. DefineProperty and DefineBinaryProperty are what TPersistent.DefineProperties calls for values it writes and
    reads itself. }
  TFiler = class(TObject)
  private
    FStream: TStream;
    FBuffer: TBytes;
    FBufSize: NativeInt;
    FBufPos: NativeInt;
    FBufEnd: NativeInt;
    FRoot: TComponent;
    FLookupRoot: TComponent;
    FAncestor: TPersistent;
    FIgnoreChildren: Boolean;
  protected
    procedure SetRoot(Value: TComponent); virtual;
  public
    constructor Create(Stream: TStream; BufSize: Integer);
    destructor Destroy; override;
    procedure DefineProperty(const Name: string; ReadData: TReaderProc; WriteData: TWriterProc; HasData: Boolean); virtual; abstract;
    procedure DefineBinaryProperty(const Name: string; ReadData, WriteData: TStreamProc; HasData: Boolean); virtual; abstract;
    procedure FlushBuffer; virtual; abstract;
    property Root: TComponent read FRoot write SetRoot;
    property LookupRoot: TComponent read FLookupRoot;
    property Ancestor: TPersistent read FAncestor write FAncestor;
    property IgnoreChildren: Boolean read FIgnoreChildren write FIgnoreChildren;
  end;

  TFindMethodEvent = procedure(Reader: TReader; const MethodName: string; var Address: Pointer; var Error: Boolean) of object;
  TSetNameEvent = procedure(Reader: TReader; Component: TComponent; var Name: string) of object;
  TReferenceNameEvent = procedure(Reader: TReader; var Name: string) of object;
  TAncestorNotFoundEvent = procedure(Reader: TReader; const ComponentName: string; ComponentClass: TPersistentClass;
    var Component: TComponent) of object;
  TReadComponentsProc = procedure(Component: TComponent) of object;
  TReaderError = procedure(Reader: TReader; const Message: string; var Handled: Boolean) of object;
  TFindComponentClassEvent = procedure(Reader: TReader; const ClassName: string; var ComponentClass: TComponentClass) of object;
  TCreateComponentEvent = procedure(Reader: TReader; ComponentClass: TComponentClass; var Component: TComponent) of object;
  TFindMethodInstanceEvent = procedure(Reader: TReader; const MethodName: string; var AMethod: TMethod; var Error: Boolean) of object;
  TFindComponentInstanceEvent = procedure(Reader: TReader; const Name: string; var Instance: Pointer) of object;

  { Reads components, as Delphi's: ReadRootComponent a stream's root and its components, ReadComponent one component
    (made by its class, a root's published field's class or one registered, where it is not given), each value read
    into its published property, or by its DefineProperties; a reference to a component by its name set when the
    components it names are read (fixups), in the root first, else, where it names another root ('Form2.Button1'),
    when that root is loaded (GlobalFixupReferences); an event by its method's name, the root's published method.
    Loaded is called for each component read once all are. EReadError for a property the component does not have, a
    value of another kind than its property's, or a stream that is not one of components. }
  TReader = class(TFiler)
  private
    FOwner: TComponent;
    FParent: TComponent;
    FFixups: TList<TObject>;
    FLoaded: TList<TComponent>;
    FOnFindMethod: TFindMethodEvent;
    FOnFindMethodInstance: TFindMethodInstanceEvent;
    FOnSetName: TSetNameEvent;
    FOnReferenceName: TReferenceNameEvent;
    FOnAncestorNotFound: TAncestorNotFoundEvent;
    FOnError: TReaderError;
    FOnFindComponentClass: TFindComponentClassEvent;
    FOnCreateComponent: TCreateComponentEvent;
    FOnFindComponentInstance: TFindComponentInstanceEvent;
    FPropName: string;
    FCanHandleExcepts: Boolean;
    procedure DoFixupReferences;
    procedure FreeFixups;
    function GetFieldClass(const Instance: TObject; const ClassName: string): TPersistentClass;
    function GetPosition: NativeInt;
    procedure ReadBuffer;
    procedure ReadDataInner(const Instance: TComponent);
    function FindComponentClass(const ClassName: string): TComponentClass;
    procedure PropValueError;
    function ReadLength(Value: TValueType): Integer;
  protected
    function Error(const Message: string): Boolean; virtual;
    function FindAncestorComponent(const Name: string; ComponentClass: TPersistentClass): TComponent; virtual;
    function FindMethodInstance(Root: TComponent; const MethodName: string): TMethod; virtual;
    function FindMethod(Root: TComponent; const MethodName: string): Pointer; virtual;
    procedure SetName(Component: TComponent; var Name: string); virtual;
    procedure ReadProperty(AInstance: TPersistent);
    procedure ReadPropValue(const Instance: TPersistent; PropInfo: Pointer);
    procedure ReferenceName(var Name: string); virtual;
    procedure PropertyError(const Name: string);
    procedure ReadData(const Instance: TComponent);
    function ReadSet(SetType: Pointer): Integer;
    procedure SetPosition(Value: NativeInt);
    procedure SkipBytes(Count: Integer);
    procedure SkipSetBody;
    procedure SkipProperty;
    procedure SkipComponent(SkipHeader: Boolean);
    property PropName: string read FPropName;
    property CanHandleExceptions: Boolean read FCanHandleExcepts;
  public
    destructor Destroy; override;
    procedure BeginReferences;
    procedure CheckValue(Value: TValueType);
    procedure DefineProperty(const Name: string; ReadData: TReaderProc; WriteData: TWriterProc; HasData: Boolean); override;
    procedure DefineBinaryProperty(const Name: string; ReadData, WriteData: TStreamProc; HasData: Boolean); override;
    function EndOfList: Boolean;
    procedure EndReferences;
    procedure FixupReferences;
    procedure FlushBuffer; override;
    function NextValue: TValueType;
    procedure Read(var Buffer; Count: NativeInt); overload;
    procedure Read(Buffer: TBytes; Offset, Count: NativeInt); overload;
    procedure Read(Buffer: TBytes; Count: NativeInt); overload;
    function ReadBoolean: Boolean;
    function ReadChar: Char;
    function ReadWideChar: WideChar;
    procedure ReadCollection(const Collection: TCollection);
    function ReadComponent(Component: TComponent): TComponent;
    procedure ReadComponents(const AOwner, AParent: TComponent; Proc: TReadComponentsProc);
    function ReadFloat: Extended;
    function ReadSingle: Single;
    function ReadDouble: Double;
    function ReadCurrency: Currency;
    function ReadDate: TDateTime;
    function ReadIdent: string;
    function ReadInteger: Integer;
    function ReadInt64: Int64;
    procedure ReadListBegin;
    procedure ReadListEnd;
    procedure ReadPrefix(var Flags: TFilerFlags; var AChildPos: Integer); virtual;
    function ReadRootComponent(const Root: TComponent): TComponent;
    procedure ReadSignature;
    function ReadStr: string;
    function ReadString: string;
    function ReadWideString: string;
    function ReadValue: TValueType;
    function ReadVariant: Variant;
    procedure CopyValue(const Writer: TWriter);
    procedure SkipValue;
    property Owner: TComponent read FOwner write FOwner;
    property Parent: TComponent read FParent write FParent;
    property Position: NativeInt read GetPosition write SetPosition;
    property OnError: TReaderError read FOnError write FOnError;
    property OnFindMethod: TFindMethodEvent read FOnFindMethod write FOnFindMethod;
    property OnFindMethodInstance: TFindMethodInstanceEvent read FOnFindMethodInstance write FOnFindMethodInstance;
    property OnSetName: TSetNameEvent read FOnSetName write FOnSetName;
    property OnReferenceName: TReferenceNameEvent read FOnReferenceName write FOnReferenceName;
    property OnAncestorNotFound: TAncestorNotFoundEvent read FOnAncestorNotFound write FOnAncestorNotFound;
    property OnCreateComponent: TCreateComponentEvent read FOnCreateComponent write FOnCreateComponent;
    property OnFindComponentClass: TFindComponentClassEvent read FOnFindComponentClass write FOnFindComponentClass;
    property OnFindComponentInstance: TFindComponentInstanceEvent read FOnFindComponentInstance write FOnFindComponentInstance;
  end;

  TFindAncestorEvent = procedure(Writer: TWriter; Component: TComponent; const Name: string;
    var Ancestor, RootAncestor: TComponent) of object;
  TFindMethodNameEvent = procedure(Writer: TWriter; AMethod: TMethod; var MethodName: string) of object;
  TGetLookupInfoEvent = procedure(var Ancestor: TPersistent; var Root, LookupRoot, RootAncestor: TComponent) of object;

  { Writes components, as Delphi's: WriteRootComponent a root and the components it owns, WriteComponent one
    component, WriteDescendent a root against its ancestor's values; a published property where its value is not its
    default (an ordinal's default specifier, an empty string, a zero float, nil) and, against an ancestor, not the
    ancestor's; an object's properties by their path ('Font.Name'), a collection's items, a component by its name
    (its owner's before it where its owner is not the root, 'Owner' for the root), an event by its method's name in the
    root, then what DefineProperties defines. }
  TWriter = class(TFiler)
  private
    FRootAncestor: TComponent;
    FPropPath: string;
    FAncestorList: TList<TComponent>;
    FAncestorPos: Integer;
    FChildPos: Integer;
    FOnFindAncestor: TFindAncestorEvent;
    FOnFindMethodName: TFindMethodNameEvent;
    FUseQualifiedNames: Boolean;
    procedure AddAncestor(Component: TComponent);
    function GetPosition: NativeInt;
    procedure SetPosition(Value: NativeInt);
    procedure WriteBuffer;
    procedure WriteData(Instance: TComponent); virtual;
    procedure GetLookupInfo(var Ancestor: TPersistent; var Root, LookupRoot, RootAncestor: TComponent);
  protected
    function FindMethodName(AMethod: TMethod): string; virtual;
    procedure SetRoot(Value: TComponent); override;
    procedure WriteBinary(WriteData: TStreamProc);
    procedure WritePrefix(Flags: TFilerFlags; AChildPos: Integer);
    procedure WriteProperty(const Instance: TPersistent; PropInfo: PPropInfo);
    procedure WritePropName(const PropName: string);
    procedure WriteValue(Value: TValueType);
  public
    destructor Destroy; override;
    procedure DefineProperty(const Name: string; ReadData: TReaderProc; WriteData: TWriterProc; HasData: Boolean); override;
    procedure DefineBinaryProperty(const Name: string; ReadData, WriteData: TStreamProc; HasData: Boolean); override;
    procedure FlushBuffer; override;
    procedure Write(const Buffer; Count: NativeInt); overload;
    procedure Write(Buffer: TBytes; Offset, Count: NativeInt); overload;
    procedure Write(Buffer: TBytes; Count: NativeInt); overload;
    procedure WriteBoolean(Value: Boolean);
    procedure WriteCollection(const Value: TCollection);
    procedure WriteComponent(Component: TComponent);
    procedure WriteChar(Value: Char);
    procedure WriteWideChar(Value: WideChar);
    procedure WriteDescendent(const Root: TComponent; const AAncestor: TComponent);
    procedure WriteFloat(const Value: Extended);
    procedure WriteSingle(const Value: Single);
    procedure WriteDouble(const Value: Double);
    procedure WriteCurrency(const Value: Currency);
    procedure WriteDate(const Value: TDateTime);
    procedure WriteIdent(const Ident: string);
    procedure WriteInteger(Value: Integer); overload;
    procedure WriteInteger(Value: Int64); overload;
    procedure WriteListBegin;
    procedure WriteListEnd;
    procedure WriteProperties(const Instance: TPersistent);
    procedure WriteRootComponent(const Root: TComponent);
    procedure WriteSignature;
    procedure WriteStr(const Value: string);
    procedure WriteUTF8Str(const Value: string);
    procedure WriteString(const Value: string);
    procedure WriteWideString(const Value: string);
    procedure WriteVariant(const Value: Variant);
    property Position: NativeInt read GetPosition write SetPosition;
    property RootAncestor: TComponent read FRootAncestor write FRootAncestor;
    property OnFindAncestor: TFindAncestorEvent read FOnFindAncestor write FOnFindAncestor;
    property OnFindMethodName: TFindMethodNameEvent read FOnFindMethodName write FOnFindMethodName;
    property UseQualifiedNames: Boolean read FUseQualifiedNames write FUseQualifiedNames;
  end;

  { What a designer is told of a component's changes. }
  IDesignerNotify = interface
    ['{B971E807-E3A6-11D1-AAB1-00C04FB16FBC}']
    procedure Modified;
    procedure Notification(AnObject: TPersistent; Operation: TOperation);
    procedure CanInsertComponent(AComponent: TComponent);
  end;

  { A container of non-visual components, as Delphi's: Create reads its .dfm from its class's resources (each
    ancestor's up to TDataModule's first, InitInheritedComponent), CreateNew does not; OnCreate is called once it is
    made (AfterConstruction, through AddDataModule), OnDestroy before it is freed (BeforeDestruction, through
    RemoveDataModule); its components without a parent are its children for the streaming; its design size is written
    as Height and Width, its design offset as HorizontalOffset and VerticalOffset where not 0 and its PixelsPerInch
    where not 96 (against an ancestor, each where it differs), and read back. }
  TDataModule = class(TComponent)
  private
    FPixelsPerInch: Integer;
    FDesignSize: TPoint;
    FDesignOffset: TPoint;
    FOnCreate: TNotifyEvent;
    FOnDestroy: TNotifyEvent;
    procedure ReadHeight(Reader: TReader);
    procedure ReadPixelsPerInch(Reader: TReader);
    procedure ReadHorizontalOffset(Reader: TReader);
    procedure ReadVerticalOffset(Reader: TReader);
    procedure ReadWidth(Reader: TReader);
    procedure WriteWidth(Writer: TWriter);
    procedure WritePixelsPerInch(Writer: TWriter);
    procedure WriteHorizontalOffset(Writer: TWriter);
    procedure WriteVerticalOffset(Writer: TWriter);
    procedure WriteHeight(Writer: TWriter);
    procedure IgnoreIdent(Reader: TReader);
  protected
    procedure DoCreate; virtual;
    procedure DoDestroy; virtual;
    procedure DefineProperties(Filer: TFiler); override;
    procedure GetChildren(Proc: TGetChildProc; Root: TComponent); override;
    function HandleCreateException: Boolean; dynamic;
  public
    constructor Create(AOwner: TComponent); override;
    constructor CreateNew(AOwner: TComponent; Dummy: Integer = 0); virtual;
    destructor Destroy; override;
    procedure AfterConstruction; override;
    procedure BeforeDestruction; override;
    property DesignOffset: TPoint read FDesignOffset write FDesignOffset;
    property DesignSize: TPoint read FDesignSize write FDesignSize;
    property PixelsPerInch: Integer read FPixelsPerInch write FPixelsPerInch;
  published
    property OnCreate: TNotifyEvent read FOnCreate write FOnCreate;
    property OnDestroy: TNotifyEvent read FOnDestroy write FOnDestroy;
  end;

  TStreamOriginalFormat = (sofUnknown, sofBinary, sofText, sofUTF8Text);
  TActiveXRegType = (axrComponentOnly, axrIncludeDescendants);

var
  { Set by the VCL's Forms: what a data module tells the application of itself, and how it shows an exception. }
  AddDataModule: procedure(DataModule: TDataModule) of object = nil;
  RemoveDataModule: procedure(DataModule: TDataModule) of object = nil;
  ApplicationHandleException: procedure(Sender: TObject) of object = nil;
  ApplicationShowException: procedure(E: Exception) of object = nil;
  { A designer's registration of components. }
  RegisterComponentsProc: procedure(const Page: string; const ComponentClasses: array of TComponentClass) = nil;
  RegisterNoIconProc: procedure(const ComponentClasses: array of TComponentClass) = nil;
  RegisterNonActiveXProc: procedure(const ComponentClasses: array of TComponentClass; AxRegType: TActiveXRegType) = nil;
  CurrentGroup: Integer = -1;
  { The lock around the making and freeing of forms and data modules and the reading of components, which names
    components globally. }
  GlobalNameSpace: IReadWriteSync;

type

  { Threads (TO-DO-PAS "Native Pascal: Threads"), as Delphi's TThread. Create makes the system thread, held until Start
    (AfterConstruction starts it unless it is created suspended), which runs Execute unless the thread was terminated
    first; an exception that leaves Execute is kept as FatalException. Then DoTerminate calls OnTerminate in the main
    thread (Synchronize), the thread is Finished, ReturnValue is its exit code, and a thread that is FreeOnTerminate frees
    itself. Terminate sets Terminated, which Execute reads to end. WaitFor waits for the thread's end and gives its exit
    code; in the main thread it runs what threads synchronize or queue meanwhile. Synchronize runs a method or a
    procedure in the main thread and waits for it, at once where the main thread calls it; an exception it raises is
    raised again in the thread that synchronized. Queue runs one in the main thread without waiting. The main thread runs
    them when it calls CheckSynchronize or WaitFor, as a console program of Delphi's does. CurrentThread is the TThread
    of the thread that calls it, an ExternalThread for a thread TThread did not make. CreateAnonymousThread makes a
    suspended thread that runs a procedure and frees itself. }
  EThread = class(Exception);
  { An operation an object's state does not allow (a task started twice, System.Threading). }
  EInvalidOperation = class(Exception);
  { A thread's priority (TO-DO-PAS "Native Pascal: System.Threading and the Remaining Synchronization Objects"), Windows'
    THREAD_PRIORITY_IDLE (-15), _LOWEST (-2), _BELOW_NORMAL, _NORMAL, _ABOVE_NORMAL, _HIGHEST (2) and _TIME_CRITICAL (15). }
  TThreadPriority = (tpIdle, tpLowest, tpLower, tpNormal, tpHigher, tpHighest, tpTimeCritical);
  TThreadMethod = procedure of object;
  TThreadProcedure = reference to procedure;

  TThread = class
  private
    FHandle: THandle;
    FThreadID: TThreadID;
    FCreateSuspended: Boolean;
    FStarted: Boolean;
    FTerminated: Boolean;
    FFinished: Boolean;
    FFreeOnTerminate: Boolean;
    FExternalThread: Boolean;
    FReturnValue: Integer;
    FOnTerminate: TNotifyEvent;
    FFatalException: TObject;
    FSuspended: Boolean;
    procedure CallOnTerminate;
    class function GetCurrentThread: TThread; static;
    function GetPriority: TThreadPriority;
    procedure SetPriority(Value: TThreadPriority);
    procedure SetSuspended(Value: Boolean);
    class function GetProcessorCount: Integer; static;
  protected
    procedure Execute; virtual; abstract;
    procedure DoTerminate; virtual;
    procedure TerminatedSet; virtual;
    procedure Synchronize(AMethod: TThreadMethod); overload;
    procedure Synchronize(AThreadProc: TThreadProcedure); overload;
    procedure Queue(AMethod: TThreadMethod); overload;
    procedure Queue(AThreadProc: TThreadProcedure); overload;
    property ReturnValue: Integer read FReturnValue write FReturnValue;
    property Terminated: Boolean read FTerminated;
  public
    constructor Create; overload;
    constructor Create(CreateSuspended: Boolean); overload;
    destructor Destroy; override;
    procedure AfterConstruction; override;
    procedure Start;
    procedure Terminate;
    function WaitFor: Cardinal;
    class procedure Synchronize(AThread: TThread; AMethod: TThreadMethod); overload; static;
    class procedure Synchronize(AThread: TThread; AThreadProc: TThreadProcedure); overload; static;
    class procedure Queue(AThread: TThread; AMethod: TThreadMethod); overload; static;
    class procedure Queue(AThread: TThread; AThreadProc: TThreadProcedure); overload; static;
    class function CreateAnonymousThread(const ThreadProc: TProc): TThread; static;
    class procedure Sleep(Timeout: Integer); static;
    class procedure Yield; static;
    class function GetTickCount: Cardinal; static;
    { Windows' SuspendThread and ResumeThread: a thread suspended stops where it is, which may hold a lock another thread
      needs, as Delphi warns; Resume of a thread created suspended and not started starts it. }
    procedure Suspend;
    procedure Resume;
    { The calling thread's TThread: the thread's own, or an external one for a thread TThread did not make. }
    class property Current: TThread read GetCurrentThread;
    class property CurrentThread: TThread read GetCurrentThread;
    { The processors Windows runs the program's threads on, of all their groups. }
    class property ProcessorCount: Integer read GetProcessorCount;
    property Priority: TThreadPriority read GetPriority write SetPriority;
    property Suspended: Boolean read FSuspended write SetSuspended;
    property ExternalThread: Boolean read FExternalThread;
    property FatalException: TObject read FFatalException;
    property Finished: Boolean read FFinished;
    property FreeOnTerminate: Boolean read FFreeOnTerminate write FFreeOnTerminate;
    property Handle: THandle read FHandle;
    property Started: Boolean read FStarted;
    property ThreadID: TThreadID read FThreadID;
    property OnTerminate: TNotifyEvent read FOnTerminate write FOnTerminate;
  end;

{ Runs, in the main thread, what threads synchronize or queue (TThread), after waiting up to Timeout milliseconds for
  one where there is none; whether it ran any. EThread in another thread. }
function CheckSynchronize(Timeout: Integer = 0): Boolean;

var
  { What a thread that synchronizes or queues calls, with that TThread (nil where a class method's call names none),
    once its method waits for the main thread, so that a main thread waiting for its messages wakes to run
    CheckSynchronize (the VCL's TApplication sets it). }
  WakeMainThread: TNotifyEvent = nil;

type
  { An integer's identifier (a color's, clBlack, a cursor's), as a form's text names the integer. }
  TIdentMapEntry = record
    Value: Integer;
    Name: string;
  end;
  TIdentToInt = function(const Ident: string; var Int: Integer): Boolean;
  TIntToIdent = function(Int: Integer; var Ident: string): Boolean;

{ An identifier's integer in Map, the identifiers compared but for case, and an integer's identifier in Map; whether
  Map has it. }
function IdentToInt(const Ident: string; var Int: Integer; const Map: array of TIdentMapEntry): Boolean;
function IntToIdent(Int: Integer; var Ident: string; const Map: array of TIdentMapEntry): Boolean;

{ An integer type's identifiers (its type information, TypeInfo(TColor)): the functions that map them registered, and
  unregistered (every registration of the type with both); the function registered last for the type, nil where none
  is. }
procedure RegisterIntegerConsts(AIntegerType: Pointer; AIdentToInt: TIdentToInt; AIntToIdent: TIntToIdent);
procedure UnregisterIntegerConsts(AIntegerType: Pointer; AIdentToInt: TIdentToInt; AIntToIdent: TIntToIdent);
function FindIntToIdent(AIntegerType: Pointer): TIntToIdent;
function FindIdentToInt(AIntegerType: Pointer): TIdentToInt;

{ Whether a point is (-1, -1), the point that stands for none (a control's popup menu's position). }
function InvalidPoint(X, Y: Integer): Boolean; overload;
function InvalidPoint(const At: TPoint): Boolean; overload;
function InvalidPoint(const At: TSmallPoint): Boolean; overload;

{ System.Types' points and rectangles, which Delphi's System.Classes declares too. }
function Point(AX, AY: Integer): TPoint;
function SmallPoint(AX, AY: SmallInt): TSmallPoint;
function PointsEqual(const P1, P2: TPoint): Boolean; overload;
function PointsEqual(const P1, P2: TSmallPoint): Boolean; overload;
function Rect(ALeft, ATop, ARight, ABottom: Integer): TRect; overload;
function Rect(const ATopLeft, ABottomRight: TPoint): TRect; overload;
function Bounds(ALeft, ATop, AWidth, AHeight: Integer): TRect;

{ Classes registered by name (TO-DO-PAS "System.Classes for the VCL: Collections and Actions"), as a form's text names
  them, in groups as Delphi's: a class is registered in the group of its nearest ancestor among the groups' classes
  (TPersistent's at first; StartClassGroup starts one of a class, GroupDescendentsWith puts a class's descendants in
  another class's group), its ancestors with it; GetClass finds a class, or an alias, by name, case-insensitive, in the
  active groups (ActivateClassGroup activates the groups that hold a class, and gives the class it activated before),
  nil where none has it; FindClass raises EClassNotFound. A second class of a name in a group raises EFilerError. }
procedure RegisterClass(AClass: TPersistentClass);
procedure RegisterClasses(const AClasses: array of TPersistentClass);
procedure RegisterClassAlias(AClass: TPersistentClass; const Alias: string);
procedure UnRegisterClass(AClass: TPersistentClass);
procedure UnRegisterClasses(const AClasses: array of TPersistentClass);
function FindClass(const ClassName: string): TPersistentClass;
function GetClass(const AClassName: string): TPersistentClass;
procedure StartClassGroup(AClass: TPersistentClass);
procedure GroupDescendentsWith(AClass, AClassGroup: TPersistentClass);
function ActivateClassGroup(AClass: TPersistentClass): TPersistentClass;
function ActiveClassGroup: TPersistentClass;
function ClassGroupOf(AClass: TPersistentClass): TPersistentClass; overload;
function ClassGroupOf(Instance: TPersistent): TPersistentClass; overload;

type
  TFindGlobalComponent = function(const Name: string): TComponent;

{ The functions that find a component by name for the whole program (the forms'), the first one's that finds it. }
procedure RegisterFindGlobalComponentProc(AFindGlobalComponent: TFindGlobalComponent);
procedure UnregisterFindGlobalComponentProc(AFindGlobalComponent: TFindGlobalComponent);
function FindGlobalComponent(const Name: string): TComponent;

{ The streaming of components: the references of components read to other roots' components, set once those roots are
  read (GlobalFixupReferences) or dropped; several roots read at once, told Loaded together; a form's or data module's
  .dfm read from the program's resources; collections compared by what they write. }
function IsUniqueGlobalComponentName(const Name: string): Boolean;
function InitInheritedComponent(Instance: TComponent; RootAncestor: TClass): Boolean;
function InitComponentRes(const ResName: string; Instance: TComponent): Boolean;
function ReadComponentRes(const ResName: string; Instance: TComponent): TComponent;
function ReadComponentResEx(HInstance: THandle; const ResName: string): TComponent;
function ReadComponentResFile(const FileName: string; const Instance: TComponent): TComponent;
procedure WriteComponentResFile(const FileName: string; const Instance: TComponent);
procedure GlobalFixupReferences;
procedure GetFixupReferenceNames(const Root: TComponent; const Names: TStrings);
procedure GetFixupInstanceNames(const Root: TComponent; const ReferenceRootName: string; Names: TStrings);
procedure RedirectFixupReferences(const Root: TComponent; const OldRootName, NewRootName: string);
procedure RemoveFixupReferences(const Root: TComponent; const RootName: string);
procedure RemoveFixups(const Instance: TPersistent);
function FindNestedComponent(const Root: TComponent; const NamePath: string): TComponent;
procedure BeginGlobalLoading;
procedure NotifyGlobalLoading;
procedure EndGlobalLoading;
function CollectionsEqual(const C1, C2: TCollection; const Owner1, Owner2: TComponent): Boolean;
function GetUltimateOwner(const ACollectionItem: TCollectionItem): TPersistent; overload;
function GetUltimateOwner(const ACollection: TCollection): TPersistent; overload;
function GetUltimateOwner(const APersistent: TPersistent): TPersistent; overload;

{ Window procedures of methods (TO-DO-PAS "System.Classes for the VCL: Window Procedures of Methods"): MakeObjectInstance
  gives a window procedure that calls a method with the message as a TMessage and gives its Result back, until
  FreeObjectInstance; AllocateHWnd makes a hidden window whose messages go to a method (to DefWindowProc without one),
  DeallocateHWnd destroys it and frees its window procedure. }
function MakeObjectInstance(const AMethod: TWndMethod): Pointer;
procedure FreeObjectInstance(ObjectInstance: Pointer);
function AllocateHWnd(const AMethod: TWndMethod): HWND;
procedure DeallocateHWnd(Wnd: HWND);

{ Bytes as hexadecimal digits, two a byte, the high nibble first, in capitals, with nothing after them; and digits of
  either case as bytes, until BufSize bytes or a character that is not a digit: the bytes written. }
procedure BinToHex(Buffer: Pointer; Text: PWideChar; BufSize: Integer); overload;
procedure BinToHex(Buffer: PAnsiChar; Text: PAnsiChar; BufSize: Integer); overload;
function HexToBin(Text: PWideChar; Buffer: Pointer; BufSize: Integer): Integer; overload;
function HexToBin(Text: PAnsiChar; Buffer: PAnsiChar; BufSize: Integer): Integer; overload;

implementation

uses
  System.Variants, System.RTLConsts;

{$POINTERMATH ON}

const
  SListCapacityError = 'List capacity out of bounds (%d)';
  SListCountError = 'List count out of bounds (%d)';
  SSortedListError = 'Operation not allowed on sorted list';
  SDuplicateString = 'String list does not allow duplicates';
  SReadError = 'Stream read error';
  SWriteError = 'Stream write error';
  SMemoryStreamError = 'Out of memory while expanding memory stream';
  SFCreateErrorEx = 'Cannot create file "%s". %s';
  SReaderIndexNegative = 'Parameter DestinationIndex cannot be a negative value';
  SReaderCountNegative = 'Parameter Count cannot be a negative value';
  SReaderBufferExceeded = 'Input buffer exceeded for DestinationIndex = %d, Count = %d';
  SObserverNoInterface = 'The object does not implement the observer interface';
  SObserverUnsupported = 'Observer is not supported';
  SObserverMultipleSingleCast = 'Cannot have multiple single cast observers added to the observers collection';
  SObserverNoSinglecastFound = 'No single cast observer with ID %d was added to the observer collection';
  SObserverNoMulticastFound = 'No multi cast observer with ID %d was added to the observer collection';
  SObserverNotAvailable = 'Observer is not available';

  { A memory stream's capacity grows by this many bytes. }
  MemoryDelta = $2000;

  InvalidHandle = THandle(-1);

{$IFDEF POSIX}
function PosixLseek(Fd: Integer; Offset: Int64; Whence: Integer): Int64; cdecl; external 'libSystem.B.dylib' name 'lseek';
function PosixFtruncate(Fd: Integer; Length: Int64): Integer; cdecl; external 'libSystem.B.dylib' name 'ftruncate';

function SetEndOfFile(Handle: THandle): LongBool;
var
  Pos: Int64;
begin
  Pos := PosixLseek(Integer(Handle), 0, 1);
  if Pos < 0 then Exit(False);
  Result := PosixFtruncate(Integer(Handle), Pos) = 0;
end;

function FindResource(Instance: THandle; Name, ResType: PChar): THandle;
begin
  Result := 0;
end;

function LoadResource(Instance, ResInfo: THandle): THandle;
begin
  Result := 0;
end;

function LockResource(ResData: THandle): Pointer;
begin
  Result := nil;
end;

function SizeofResource(Instance, ResInfo: THandle): Cardinal;
begin
  Result := 0;
end;

function FreeResource(ResData: THandle): LongBool;
begin
  Result := True;
end;
{$ELSE}
function SetEndOfFile(Handle: THandle): LongBool; stdcall; external 'kernel32.dll' name 'SetEndOfFile';
{$ENDIF}

{ A list's next capacity, as Delphi's TList grows: by a quarter beyond 64 items, by 16 beyond 8, by 4 below. }
function GrownCapacity(Capacity: Integer): Integer;
begin
  if Capacity > 64 then
    Result := Capacity + Capacity div 4
  else if Capacity > 8 then
    Result := Capacity + 16
  else
    Result := Capacity + 4;
end;

{ TPersistent }

procedure TPersistent.Assign(Source: TPersistent);
begin
  if Source <> nil then
    Source.AssignTo(Self)
  else
    AssignError(nil);
end;

procedure TPersistent.AssignTo(Dest: TPersistent);
begin
  Dest.AssignError(Self);
end;

procedure TPersistent.AssignError(Source: TPersistent);
var
  SourceName: string;
begin
  if Source <> nil then
    SourceName := Source.ClassName
  else
    SourceName := 'nil';
  raise EConvertError.CreateFmt(SAssignError, [SourceName, ClassName]);
end;

function TPersistent.GetOwner: TPersistent;
begin
  Result := nil;
end;

function TPersistent.GetNamePath: string;
var
  OwnerPath: string;
begin
  Result := ClassName;
  if GetOwner <> nil then
  begin
    OwnerPath := GetOwner.GetNamePath;
    if OwnerPath <> '' then
      Result := OwnerPath + '.' + Result;
  end;
end;

{ TListEnumerator }

constructor TListEnumerator.Create(AList: TList);
begin
  inherited Create;
  FIndex := -1;
  FList := AList;
end;

function TListEnumerator.GetCurrent: Pointer;
begin
  Result := FList[FIndex];
end;

function TListEnumerator.MoveNext: Boolean;
begin
  Result := FIndex < FList.Count - 1;
  if Result then
    Inc(FIndex);
end;

{ TList }

destructor TList.Destroy;
begin
  Clear;
  inherited Destroy;
end;

class procedure TList.Error(const Msg: string; Data: NativeInt);
begin
  raise EListError.CreateFmt(Msg, [Data]);
end;

function TList.Add(Item: Pointer): Integer;
begin
  Result := FCount;
  if Result = FCapacity then
    Grow;
  FList[Result] := Item;
  Inc(FCount);
  if Item <> nil then
    Notify(Item, lnAdded);
end;

procedure TList.Clear;
begin
  SetCount(0);
  SetCapacity(0);
end;

procedure TList.Delete(Index: Integer);
var
  Item: Pointer;
  I: Integer;
begin
  if (Index < 0) or (Index >= FCount) then
    ListIndexError(Index, FCount - 1, Self);
  Item := FList[Index];
  Dec(FCount);
  for I := Index to FCount - 1 do
    FList[I] := FList[I + 1];
  FList[FCount] := nil;
  if Item <> nil then
    Notify(Item, lnDeleted);
end;

procedure TList.Exchange(Index1, Index2: Integer);
var
  Item: Pointer;
begin
  if (Index1 < 0) or (Index1 >= FCount) then
    ListIndexError(Index1, FCount - 1, Self);
  if (Index2 < 0) or (Index2 >= FCount) then
    ListIndexError(Index2, FCount - 1, Self);
  Item := FList[Index1];
  FList[Index1] := FList[Index2];
  FList[Index2] := Item;
end;

function TList.Expand: TList;
begin
  if FCount = FCapacity then
    Grow;
  Result := Self;
end;

function TList.Extract(Item: Pointer): Pointer;
begin
  Result := ExtractItem(Item, TDirection.FromBeginning);
end;

function TList.ExtractItem(Item: Pointer; Direction: TDirection): Pointer;
var
  Index: Integer;
begin
  Result := nil;
  Index := IndexOfItem(Item, Direction);
  if Index >= 0 then
  begin
    Result := Item;
    FList[Index] := nil;
    Delete(Index);
    Notify(Result, lnExtracted);
  end;
end;

function TList.First: Pointer;
begin
  Result := Get(0);
end;

function TList.Get(Index: Integer): Pointer;
begin
  if (Index < 0) or (Index >= FCount) then
    ListIndexError(Index, FCount - 1, Self);
  Result := FList[Index];
end;

function TList.GetEnumerator: TListEnumerator;
begin
  Result := TListEnumerator.Create(Self);
end;

procedure TList.Grow;
begin
  SetCapacity(GrownCapacity(FCapacity));
end;

function TList.IndexOf(Item: Pointer): Integer;
begin
  for Result := 0 to FCount - 1 do
    if FList[Result] = Item then
      Exit;
  Result := -1;
end;

function TList.IndexOfItem(Item: Pointer; Direction: TDirection): Integer;
begin
  if Direction = TDirection.FromBeginning then
    Exit(IndexOf(Item));
  for Result := FCount - 1 downto 0 do
    if FList[Result] = Item then
      Exit;
  Result := -1;
end;

procedure TList.Insert(Index: Integer; Item: Pointer);
var
  I: Integer;
begin
  if (Index < 0) or (Index > FCount) then
    ListIndexError(Index, FCount, Self);
  if FCount = FCapacity then
    Grow;
  for I := FCount downto Index + 1 do
    FList[I] := FList[I - 1];
  FList[Index] := Item;
  Inc(FCount);
  if Item <> nil then
    Notify(Item, lnAdded);
end;

function TList.Last: Pointer;
begin
  Result := Get(FCount - 1);
end;

procedure TList.Move(CurIndex, NewIndex: Integer);
var
  Item: Pointer;
begin
  if CurIndex = NewIndex then
    Exit;
  if (NewIndex < 0) or (NewIndex >= FCount) then
    ListIndexError(NewIndex, FCount - 1, Self);
  Item := Get(CurIndex);
  FList[CurIndex] := nil;
  Delete(CurIndex);
  Insert(NewIndex, nil);
  FList[NewIndex] := Item;
end;

procedure TList.Notify(Ptr: Pointer; Action: TListNotification);
begin
end;

procedure TList.Pack;
var
  I: Integer;
begin
  for I := FCount - 1 downto 0 do
    if FList[I] = nil then
      Delete(I);
end;

procedure TList.Put(Index: Integer; Item: Pointer);
var
  Old: Pointer;
begin
  if (Index < 0) or (Index >= FCount) then
    ListIndexError(Index, FCount - 1, Self);
  Old := FList[Index];
  if Item = Old then
    Exit;
  FList[Index] := Item;
  if Old <> nil then
    Notify(Old, lnDeleted);
  if Item <> nil then
    Notify(Item, lnAdded);
end;

function TList.Remove(Item: Pointer): Integer;
begin
  Result := RemoveItem(Item, TDirection.FromBeginning);
end;

function TList.RemoveItem(Item: Pointer; Direction: TDirection): Integer;
begin
  Result := IndexOfItem(Item, Direction);
  if Result >= 0 then
    Delete(Result);
end;

procedure TList.SetCapacity(NewCapacity: Integer);
begin
  if (NewCapacity < FCount) or (NewCapacity > MaxListSize) then
    Error(SListCapacityError, NewCapacity);
  if NewCapacity <> FCapacity then
  begin
    SetLength(FList, NewCapacity);
    FCapacity := NewCapacity;
  end;
end;

procedure TList.SetCount(NewCount: Integer);
var
  I: Integer;
begin
  if (NewCount < 0) or (NewCount > MaxListSize) then
    Error(SListCountError, NewCount);
  if NewCount > FCapacity then
    SetCapacity(NewCount);
  if NewCount > FCount then
  begin
    for I := FCount to NewCount - 1 do
      FList[I] := nil;
    FCount := NewCount;
  end
  else
    for I := FCount - 1 downto NewCount do
      Delete(I);
end;

{ The items from L to R in Compare's order: a quicksort. }
procedure SortPointers(var Items: TPointerList; L, R: Integer; const Compare: TListSortCompareFunc);
var
  I, J: Integer;
  Pivot, Item: Pointer;
begin
  while L < R do
  begin
    I := L;
    J := R;
    Pivot := Items[(L + R) shr 1];
    repeat
      while Compare(Items[I], Pivot) < 0 do
        Inc(I);
      while Compare(Items[J], Pivot) > 0 do
        Dec(J);
      if I <= J then
      begin
        if I <> J then
        begin
          Item := Items[I];
          Items[I] := Items[J];
          Items[J] := Item;
        end;
        Inc(I);
        Dec(J);
      end;
    until I > J;
    if J - L < R - I then
    begin
      if L < J then
        SortPointers(Items, L, J, Compare);
      L := I;
    end
    else
    begin
      if I < R then
        SortPointers(Items, I, R, Compare);
      R := J;
    end;
  end;
end;

procedure TList.Sort(Compare: TListSortCompare);
begin
  SortList(
    function(Item1, Item2: Pointer): Integer
    begin
      Result := Compare(Item1, Item2);
    end);
end;

procedure TList.SortList(const Compare: TListSortCompareFunc);
begin
  if FCount > 1 then
    SortPointers(FList, 0, FCount - 1, Compare);
end;

{ ListA's items copied (laCopy), or combined with this list's: only those in both (laAnd), those in either (laOr),
  those in one only (laXor), this list's not in ListA (laSrcUnique), ListA's not in this list (laDestUnique); with
  ListB, ListA copied first and ListB combined with it. }
procedure TList.Assign(ListA: TList; AOperator: TListAssignOp; ListB: TList);
var
  Source, Kept: TList;
  I: Integer;
begin
  if ListB <> nil then
  begin
    Assign(ListA);
    Source := ListB;
  end
  else
    Source := ListA;
  case AOperator of
    laCopy:
      begin
        Clear;
        Capacity := Source.Capacity;
        for I := 0 to Source.Count - 1 do
          Add(Source[I]);
      end;
    laAnd:
      for I := FCount - 1 downto 0 do
        if Source.IndexOf(FList[I]) < 0 then
          Delete(I);
    laOr:
      for I := 0 to Source.Count - 1 do
        if IndexOf(Source[I]) < 0 then
          Add(Source[I]);
    laXor:
      begin
        Kept := TList.Create;
        try
          for I := 0 to Source.Count - 1 do
            if IndexOf(Source[I]) < 0 then
              Kept.Add(Source[I]);
          for I := FCount - 1 downto 0 do
            if Source.IndexOf(FList[I]) >= 0 then
              Delete(I);
          for I := 0 to Kept.Count - 1 do
            Add(Kept[I]);
        finally
          Kept.Free;
        end;
      end;
    laSrcUnique:
      for I := FCount - 1 downto 0 do
        if Source.IndexOf(FList[I]) >= 0 then
          Delete(I);
    laDestUnique:
      begin
        Kept := TList.Create;
        try
          for I := Source.Count - 1 downto 0 do
            if IndexOf(Source[I]) < 0 then
              Kept.Add(Source[I]);
          Assign(Kept);
        finally
          Kept.Free;
        end;
      end;
  end;
end;

{ TStringsEnumerator }

constructor TStringsEnumerator.Create(AStrings: TStrings);
begin
  inherited Create;
  FIndex := -1;
  FStrings := AStrings;
end;

function TStringsEnumerator.GetCurrent: string;
begin
  Result := FStrings[FIndex];
end;

function TStringsEnumerator.MoveNext: Boolean;
begin
  Result := FIndex < FStrings.Count - 1;
  if Result then
    Inc(FIndex);
end;

{ TStrings }

constructor TStrings.Create;
begin
  inherited Create;
  FDefaultEncoding := TEncoding.Default;
  FLineBreak := sLineBreak;
  FDelimiter := ',';
  FQuoteChar := '"';
  FNameValueSeparator := '=';
  FTrailingLineBreak := True;
  FWriteBOM := True;
end;

destructor TStrings.Destroy;
begin
  if not TEncoding.IsStandardEncoding(FEncoding) then
    FEncoding.Free;
  if not TEncoding.IsStandardEncoding(FDefaultEncoding) then
    FDefaultEncoding.Free;
  inherited Destroy;
end;

function TStrings.Add(const S: string): Integer;
begin
  Result := GetCount;
  Insert(Result, S);
end;

function TStrings.AddObject(const S: string; AObject: TObject): Integer;
begin
  Result := Add(S);
  PutObject(Result, AObject);
end;

function TStrings.AddPair(const Name, Value: string): TStrings;
begin
  Add(Name + FNameValueSeparator + Value);
  Result := Self;
end;

function TStrings.AddPair(const Name, Value: string; AObject: TObject): TStrings;
begin
  AddObject(Name + FNameValueSeparator + Value, AObject);
  Result := Self;
end;

procedure TStrings.AddStrings(Strings: TStrings);
var
  I: Integer;
begin
  BeginUpdate;
  try
    for I := 0 to Strings.Count - 1 do
      AddObject(Strings[I], Strings.Objects[I]);
  finally
    EndUpdate;
  end;
end;

procedure TStrings.AddStrings(const Strings: TArray<string>);
var
  I: Integer;
begin
  BeginUpdate;
  try
    for I := 0 to High(Strings) do
      Add(Strings[I]);
  finally
    EndUpdate;
  end;
end;

procedure TStrings.Append(const S: string);
begin
  Add(S);
end;

procedure TStrings.Assign(Source: TPersistent);
var
  From: TStrings;
begin
  if Source is TStrings then
  begin
    From := TStrings(Source);
    BeginUpdate;
    try
      Clear;
      SetDefaultEncoding(From.FDefaultEncoding);
      SetEncoding(From.FEncoding);
      FNameValueSeparator := From.FNameValueSeparator;
      FQuoteChar := From.FQuoteChar;
      FDelimiter := From.FDelimiter;
      FLineBreak := From.FLineBreak;
      FStrictDelimiter := From.FStrictDelimiter;
      FTrailingLineBreak := From.FTrailingLineBreak;
      FWriteBOM := From.FWriteBOM;
      AddStrings(From);
    finally
      EndUpdate;
    end;
  end
  else
    inherited Assign(Source);
end;

procedure TStrings.BeginUpdate;
begin
  if FUpdateCount = 0 then
    SetUpdateState(True);
  Inc(FUpdateCount);
end;

procedure TStrings.EndUpdate;
begin
  Dec(FUpdateCount);
  if FUpdateCount = 0 then
    SetUpdateState(False);
end;

function TStrings.CompareStrings(const S1, S2: string): Integer;
begin
  Result := AnsiCompareText(S1, S2);
end;

procedure TStrings.Error(const Msg: string; Data: Integer);
begin
  raise EStringListError.CreateFmt(Msg, [Data]);
end;

{ An index outside 0..AMaxIndex: EStringListError of the list's range or emptiness (ListIndexErrorMsg), as Delphi 13's. }
procedure TStrings.IndexError(AIndex, AMaxIndex: Integer);
begin
  raise EStringListError.Create(ListIndexErrorMsg(AIndex, AMaxIndex, Self));
end;

function TStrings.Equals(Strings: TStrings): Boolean;
var
  I: Integer;
begin
  Result := False;
  if Strings = nil then
    Exit;
  if GetCount <> Strings.GetCount then
    Exit;
  for I := 0 to GetCount - 1 do
    if Get(I) <> Strings.Get(I) then
      Exit;
  Result := True;
end;

procedure TStrings.Exchange(Index1, Index2: Integer);
var
  TempObject: TObject;
  TempString: string;
begin
  BeginUpdate;
  try
    TempString := Strings[Index1];
    TempObject := Objects[Index1];
    Strings[Index1] := Strings[Index2];
    Objects[Index1] := Objects[Index2];
    Strings[Index2] := TempString;
    Objects[Index2] := TempObject;
  finally
    EndUpdate;
  end;
end;

function TStrings.ExtractName(const S: string): string;
var
  P: Integer;
begin
  P := Pos(FNameValueSeparator, S);
  if P > 0 then
    Result := Copy(S, 1, P - 1)
  else
    Result := '';
end;

function TStrings.GetCapacity: Integer;
begin
  Result := GetCount;
end;

function TStrings.GetCommaText: string;
var
  OldDelimiter, OldQuoteChar: Char;
  OldStrict: Boolean;
begin
  OldDelimiter := FDelimiter;
  OldQuoteChar := FQuoteChar;
  OldStrict := FStrictDelimiter;
  FDelimiter := ',';
  FQuoteChar := '"';
  FStrictDelimiter := False;
  try
    Result := GetDelimitedText;
  finally
    FDelimiter := OldDelimiter;
    FQuoteChar := OldQuoteChar;
    FStrictDelimiter := OldStrict;
  end;
end;

{ The strings joined by the delimiter, each in quotes (its quotes doubled) where it has the quote, the delimiter, or
  (unless StrictDelimiter) a space or a control character before any #0; one empty string as two quotes. }
function TStrings.GetDelimitedText: string;
var
  I, J: Integer;
  S: string;
  Quote: Boolean;
  C: Char;
begin
  if (GetCount = 1) and (Get(0) = '') then
    Exit(string(FQuoteChar) + FQuoteChar);
  Result := '';
  for I := 0 to GetCount - 1 do
  begin
    S := Get(I);
    Quote := False;
    for J := 1 to Length(S) do
    begin
      C := S[J];
      if C = #0 then
        Break;
      if (C = FQuoteChar) or (C = FDelimiter) or not FStrictDelimiter and (C <= ' ') then
      begin
        Quote := True;
        Break;
      end;
    end;
    if Quote then
      S := AnsiQuotedStr(S, FQuoteChar);
    if I > 0 then
      Result := Result + FDelimiter;
    Result := Result + S;
  end;
end;

function TStrings.GetEnumerator: TStringsEnumerator;
begin
  Result := TStringsEnumerator.Create(Self);
end;

function TStrings.GetName(Index: Integer): string;
begin
  Result := ExtractName(Get(Index));
end;

function TStrings.GetObject(Index: Integer): TObject;
begin
  Result := nil;
end;

{ The strings, each followed by LineBreak but for the last without TrailingLineBreak: their characters counted, then
  copied into one array. }
function TStrings.GetTextStr: string;
var
  I, Total, At, Count: Integer;
  S: string;
  Chars: array of Char;
begin
  Count := GetCount;
  Total := 0;
  for I := 0 to Count - 1 do
  begin
    Inc(Total, Length(Get(I)));
    if (I < Count - 1) or FTrailingLineBreak then
      Inc(Total, Length(FLineBreak));
  end;
  Result := '';
  if Total = 0 then
    Exit;
  SetLength(Chars, Total);
  At := 0;
  for I := 0 to Count - 1 do
  begin
    S := Get(I);
    if S <> '' then
      System.Move(PChar(S)^, Chars[At], Length(S) * SizeOf(Char));
    Inc(At, Length(S));
    if ((I < Count - 1) or FTrailingLineBreak) and (FLineBreak <> '') then
    begin
      System.Move(PChar(FLineBreak)^, Chars[At], Length(FLineBreak) * SizeOf(Char));
      Inc(At, Length(FLineBreak));
    end;
  end;
  SetString(Result, PChar(@Chars[0]), Total);
end;

function TStrings.GetValue(const Name: string): string;
var
  I: Integer;
begin
  I := IndexOfName(Name);
  if I >= 0 then
    Result := Copy(Get(I), Length(Name) + 2, MaxInt)
  else
    Result := '';
end;

function TStrings.GetValueFromIndex(Index: Integer): string;
var
  P: Integer;
begin
  Result := '';
  if Index < 0 then
    Exit;
  Result := Get(Index);
  P := Pos(FNameValueSeparator, Result);
  if P > 0 then
    System.Delete(Result, 1, P)
  else
    Result := '';
end;

function TStrings.IndexOf(const S: string): Integer;
begin
  for Result := 0 to GetCount - 1 do
    if CompareStrings(Get(Result), S) = 0 then
      Exit;
  Result := -1;
end;

function TStrings.IndexOfName(const Name: string): Integer;
var
  S: string;
  P: Integer;
begin
  for Result := 0 to GetCount - 1 do
  begin
    S := Get(Result);
    P := Pos(FNameValueSeparator, S);
    if (P > 0) and (CompareStrings(Copy(S, 1, P - 1), Name) = 0) then
      Exit;
  end;
  Result := -1;
end;

function TStrings.IndexOfObject(AObject: TObject): Integer;
begin
  for Result := 0 to GetCount - 1 do
    if GetObject(Result) = AObject then
      Exit;
  Result := -1;
end;

procedure TStrings.InsertObject(Index: Integer; const S: string; AObject: TObject);
begin
  Insert(Index, S);
  PutObject(Index, AObject);
end;

procedure TStrings.LoadFromFile(const FileName: string);
begin
  LoadFromFile(FileName, nil);
end;

procedure TStrings.LoadFromFile(const FileName: string; Encoding: TEncoding);
var
  Stream: TStream;
begin
  Stream := TFileStream.Create(FileName, fmOpenRead or fmShareDenyWrite);
  try
    LoadFromStream(Stream, Encoding);
  finally
    Stream.Free;
  end;
end;

procedure TStrings.LoadFromStream(Stream: TStream);
begin
  LoadFromStream(Stream, nil);
end;

{ The stream's bytes from its position as the strings' text: in the encoding given, after its preamble where they
  begin with it; without one, in the encoding whose preamble they begin with, or the default. }
procedure TStrings.LoadFromStream(Stream: TStream; Encoding: TEncoding);
var
  Buffer: TBytes;
  Size, Skipped: Integer;
begin
  BeginUpdate;
  try
    Size := Integer(Stream.Size - Stream.Position);
    SetLength(Buffer, Size);
    if Size > 0 then
      Stream.ReadBuffer(Buffer, Size);
    Skipped := TEncoding.GetBufferEncoding(Buffer, Encoding, FDefaultEncoding);
    SetEncoding(Encoding);
    SetTextStr(Encoding.GetString(Buffer, Skipped, Length(Buffer) - Skipped));
  finally
    EndUpdate;
  end;
end;

procedure TStrings.Move(CurIndex, NewIndex: Integer);
var
  TempObject: TObject;
  TempString: string;
begin
  if CurIndex = NewIndex then
    Exit;
  BeginUpdate;
  try
    TempString := Get(CurIndex);
    TempObject := GetObject(CurIndex);
    PutObject(CurIndex, nil);
    Delete(CurIndex);
    InsertObject(NewIndex, TempString, TempObject);
  finally
    EndUpdate;
  end;
end;

procedure TStrings.Put(Index: Integer; const S: string);
var
  TempObject: TObject;
begin
  TempObject := GetObject(Index);
  Delete(Index);
  InsertObject(Index, S, TempObject);
end;

procedure TStrings.PutObject(Index: Integer; AObject: TObject);
begin
end;

procedure TStrings.SaveToFile(const FileName: string);
begin
  SaveToFile(FileName, FEncoding);
end;

procedure TStrings.SaveToFile(const FileName: string; Encoding: TEncoding);
var
  Stream: TStream;
begin
  Stream := TFileStream.Create(FileName, fmCreate);
  try
    SaveToStream(Stream, Encoding);
  finally
    Stream.Free;
  end;
end;

procedure TStrings.SaveToStream(Stream: TStream);
begin
  SaveToStream(Stream, FEncoding);
end;

{ The text's bytes in the encoding given, or the default, after the encoding's preamble where WriteBOM is set. }
procedure TStrings.SaveToStream(Stream: TStream; Encoding: TEncoding);
var
  Buffer, Preamble: TBytes;
begin
  if Encoding = nil then
    Encoding := FDefaultEncoding;
  Buffer := Encoding.GetBytes(GetTextStr);
  if FWriteBOM then
  begin
    Preamble := Encoding.GetPreamble;
    if Length(Preamble) > 0 then
      Stream.WriteBuffer(Preamble, Length(Preamble));
  end;
  if Length(Buffer) > 0 then
    Stream.WriteBuffer(Buffer, Length(Buffer));
end;

procedure TStrings.SetCapacity(NewCapacity: Integer);
begin
end;

procedure TStrings.SetCommaText(const Value: string);
var
  OldDelimiter, OldQuoteChar: Char;
  OldStrict: Boolean;
begin
  OldDelimiter := FDelimiter;
  OldQuoteChar := FQuoteChar;
  OldStrict := FStrictDelimiter;
  FDelimiter := ',';
  FQuoteChar := '"';
  FStrictDelimiter := False;
  try
    SetDelimitedText(Value);
  finally
    FDelimiter := OldDelimiter;
    FQuoteChar := OldQuoteChar;
    FStrictDelimiter := OldStrict;
  end;
end;

procedure TStrings.SetDefaultEncoding(const Value: TEncoding);
begin
  if Value = FDefaultEncoding then
    Exit;
  if not TEncoding.IsStandardEncoding(FDefaultEncoding) then
    FDefaultEncoding.Free;
  if TEncoding.IsStandardEncoding(Value) then
    FDefaultEncoding := Value
  else if Value <> nil then
    FDefaultEncoding := Value.Clone
  else
    FDefaultEncoding := TEncoding.Default;
end;

{ The text read from a quote at P, P past its closing quote: its doubled quotes one; to the text's end where the quote
  is not closed. }
function ExtractQuoted(const Value: string; var P: Integer; Quote: Char): string;
var
  Start, Len: Integer;
begin
  Result := '';
  Len := Length(Value);
  Inc(P);
  Start := P;
  while P <= Len do
  begin
    if Value[P] = Quote then
    begin
      Result := Result + Copy(Value, Start, P - Start);
      if (P < Len) and (Value[P + 1] = Quote) then
      begin
        Result := Result + Quote;
        Inc(P, 2);
        Start := P;
      end
      else
      begin
        Inc(P);
        Exit;
      end;
    end
    else
      Inc(P);
  end;
  Result := Result + Copy(Value, Start, P - Start);
end;

{ The strings of a delimited text, as Delphi reads it: each in quotes, or up to the next delimiter (or, unless
  StrictDelimiter, the next space or control character); spaces and control characters between them skipped unless
  StrictDelimiter; a delimiter at the end an empty string after it; the text ending at a #0. }
procedure TStrings.SetDelimitedText(const Value: string);
var
  P, Len, Start: Integer;
  S: string;
begin
  BeginUpdate;
  try
    Clear;
    Len := Length(Value);
    P := 1;
    if not FStrictDelimiter then
      while (P <= Len) and (Value[P] >= #1) and (Value[P] <= ' ') do
        Inc(P);
    while (P <= Len) and (Value[P] <> #0) do
    begin
      if Value[P] = FQuoteChar then
        S := ExtractQuoted(Value, P, FQuoteChar)
      else
      begin
        Start := P;
        while (P <= Len) and (Value[P] <> #0) and (Value[P] <> FDelimiter) and (FStrictDelimiter or (Value[P] > ' ')) do
          Inc(P);
        S := Copy(Value, Start, P - Start);
      end;
      Add(S);
      if not FStrictDelimiter then
        while (P <= Len) and (Value[P] >= #1) and (Value[P] <= ' ') do
          Inc(P);
      if (P <= Len) and (Value[P] = FDelimiter) then
      begin
        if (P = Len) or (Value[P + 1] = #0) then
          Add('');
        repeat
          Inc(P);
        until FStrictDelimiter or (P > Len) or (Value[P] < #1) or (Value[P] > ' ');
      end;
    end;
  finally
    EndUpdate;
  end;
end;

procedure TStrings.SetEncoding(const Value: TEncoding);
begin
  if Value = FEncoding then
    Exit;
  if not TEncoding.IsStandardEncoding(FEncoding) then
    FEncoding.Free;
  if TEncoding.IsStandardEncoding(Value) then
    FEncoding := Value
  else if Value <> nil then
    FEncoding := Value.Clone
  else
    FEncoding := nil;
end;

{ The strings of a text, one a line: with LineBreak sLineBreak, a line ends at a CR, an LF, or a CR and an LF, as
  Delphi's; with another, at LineBreak. A line break at the text's end ends its last string. }
procedure TStrings.SetTextStr(const Value: string);
var
  P, Len, Start, Found: Integer;
begin
  BeginUpdate;
  try
    Clear;
    Len := Length(Value);
    P := 1;
    if (FLineBreak = sLineBreak) or (FLineBreak = '') then
      while P <= Len do
      begin
        Start := P;
        while (P <= Len) and (Value[P] <> #10) and (Value[P] <> #13) do
          Inc(P);
        Add(Copy(Value, Start, P - Start));
        if (P <= Len) and (Value[P] = #13) then
          Inc(P);
        if (P <= Len) and (Value[P] = #10) then
          Inc(P);
      end
    else
      while P <= Len do
      begin
        Found := Pos(FLineBreak, Value, P);
        if Found = 0 then
        begin
          Add(Copy(Value, P, MaxInt));
          Break;
        end;
        Add(Copy(Value, P, Found - P));
        P := Found + Length(FLineBreak);
      end;
  finally
    EndUpdate;
  end;
end;

procedure TStrings.SetUpdateState(Updating: Boolean);
begin
end;

procedure TStrings.SetValue(const Name, Value: string);
var
  I: Integer;
begin
  I := IndexOfName(Name);
  if Value <> '' then
  begin
    if I < 0 then
      I := Add('');
    Put(I, Name + FNameValueSeparator + Value);
  end
  else if I >= 0 then
    Delete(I);
end;

procedure TStrings.SetValueFromIndex(Index: Integer; const Value: string);
begin
  if Value <> '' then
  begin
    if Index < 0 then
      Index := Add('');
    Put(Index, GetName(Index) + FNameValueSeparator + Value);
  end
  else if Index >= 0 then
    Delete(Index);
end;

function TStrings.ToObjectArray: TArray<TObject>;
var
  I: Integer;
begin
  SetLength(Result, GetCount);
  for I := 0 to GetCount - 1 do
    Result[I] := GetObject(I);
end;

function TStrings.ToStringArray: TArray<string>;
var
  I: Integer;
begin
  SetLength(Result, GetCount);
  for I := 0 to GetCount - 1 do
    Result[I] := Get(I);
end;

{ TStringList }

constructor TStringList.Create;
begin
  inherited Create;
  FUseLocale := True;
end;

constructor TStringList.Create(OwnsObjects: Boolean);
begin
  inherited Create;
  FUseLocale := True;
  FOwnsObject := OwnsObjects;
end;

constructor TStringList.Create(QuoteChar, Delimiter: Char);
begin
  inherited Create;
  FUseLocale := True;
  FQuoteChar := QuoteChar;
  FDelimiter := Delimiter;
end;

constructor TStringList.Create(Duplicates: TDuplicates; Sorted: Boolean; CaseSensitive: Boolean);
begin
  inherited Create;
  FUseLocale := True;
  FDuplicates := Duplicates;
  FSorted := Sorted;
  FCaseSensitive := CaseSensitive;
end;

destructor TStringList.Destroy;
var
  I: Integer;
begin
  FOnChange := nil;
  FOnChanging := nil;
  if FOwnsObject then
    for I := 0 to FCount - 1 do
      FList[I].FObject.Free;
  FCount := 0;
  FList := nil;
  inherited Destroy;
end;

function TStringList.Add(const S: string): Integer;
begin
  Result := AddObject(S, nil);
end;

function TStringList.AddObject(const S: string; AObject: TObject): Integer;
begin
  if not FSorted then
    Result := FCount
  else if Find(S, Result) then
    case FDuplicates of
      dupIgnore: Exit;
      dupError: Error(SDuplicateString, 0);
    end;
  InsertItem(Result, S, AObject);
end;

procedure TStringList.Assign(Source: TPersistent);
begin
  inherited Assign(Source);
  if Source is TStringList then
  begin
    FCaseSensitive := TStringList(Source).FCaseSensitive;
    FDuplicates := TStringList(Source).FDuplicates;
    FSorted := TStringList(Source).FSorted;
    FUseLocale := TStringList(Source).FUseLocale;
  end;
end;

procedure TStringList.Changed;
begin
  if (UpdateCount = 0) and Assigned(FOnChange) then
    FOnChange(Self);
end;

procedure TStringList.Changing;
begin
  if (UpdateCount = 0) and Assigned(FOnChanging) then
    FOnChanging(Self);
end;

procedure TStringList.Clear;
var
  Owned: array of TObject;
  I: Integer;
begin
  if FCount = 0 then
    Exit;
  Changing;
  { The objects freed after the strings are gone, as Delphi's. }
  if FOwnsObject then
  begin
    SetLength(Owned, FCount);
    for I := 0 to FCount - 1 do
      Owned[I] := FList[I].FObject;
  end;
  FCount := 0;
  SetCapacity(0);
  for I := 0 to High(Owned) do
    Owned[I].Free;
  Changed;
end;

function TStringList.CompareStrings(const S1, S2: string): Integer;
begin
  if FUseLocale then
    if FCaseSensitive then
      Result := AnsiCompareStr(S1, S2)
    else
      Result := AnsiCompareText(S1, S2)
  else if FCaseSensitive then
    Result := CompareStr(S1, S2)
  else
    Result := CompareText(S1, S2);
end;

{ The list sorted by Compare, where it is not Sorted. }
procedure TStringList.CustomSort(Compare: TStringListSortCompare);
begin
  if not FSorted and (FCount > 1) then
  begin
    Changing;
    QuickSort(0, FCount - 1, Compare);
    Changed;
  end;
end;

procedure TStringList.Delete(Index: Integer);
var
  Obj: TObject;
  I: Integer;
begin
  if (Index < 0) or (Index >= FCount) then
    IndexError(Index, FCount - 1);
  Changing;
  Obj := FList[Index].FObject;
  Dec(FCount);
  for I := Index to FCount - 1 do
    FList[I] := FList[I + 1];
  FList[FCount].FString := '';
  FList[FCount].FObject := nil;
  if FOwnsObject then
    Obj.Free;
  Changed;
end;

procedure TStringList.Exchange(Index1, Index2: Integer);
begin
  if (Index1 < 0) or (Index1 >= FCount) then
    IndexError(Index1, FCount - 1);
  if (Index2 < 0) or (Index2 >= FCount) then
    IndexError(Index2, FCount - 1);
  Changing;
  ExchangeItems(Index1, Index2);
  Changed;
end;

procedure TStringList.ExchangeItems(Index1, Index2: Integer);
var
  Item: TStringItem;
begin
  Item := FList[Index1];
  FList[Index1] := FList[Index2];
  FList[Index2] := Item;
end;

{ Where S is in the sorted list, or would go: a binary search, the first of equal strings unless Duplicates is
  dupAccept. }
function TStringList.Find(const S: string; var Index: Integer): Boolean;
var
  L, H, I, C: Integer;
begin
  Result := False;
  L := 0;
  H := FCount - 1;
  while L <= H do
  begin
    I := (L + H) shr 1;
    C := CompareStrings(FList[I].FString, S);
    if C < 0 then
      L := I + 1
    else
    begin
      H := I - 1;
      if C = 0 then
      begin
        Result := True;
        if FDuplicates <> dupAccept then
          L := I;
      end;
    end;
  end;
  Index := L;
end;

function TStringList.Get(Index: Integer): string;
begin
  if (Index < 0) or (Index >= FCount) then
    IndexError(Index, FCount - 1);
  Result := FList[Index].FString;
end;

function TStringList.GetCapacity: Integer;
begin
  Result := FCapacity;
end;

function TStringList.GetCount: Integer;
begin
  Result := FCount;
end;

function TStringList.GetObject(Index: Integer): TObject;
begin
  if (Index < 0) or (Index >= FCount) then
    IndexError(Index, FCount - 1);
  Result := FList[Index].FObject;
end;

procedure TStringList.Grow;
begin
  SetCapacity(GrownCapacity(FCapacity));
end;

function TStringList.IndexOf(const S: string): Integer;
begin
  if not FSorted then
    Result := inherited IndexOf(S)
  else if not Find(S, Result) then
    Result := -1;
end;

procedure TStringList.Insert(Index: Integer; const S: string);
begin
  InsertObject(Index, S, nil);
end;

procedure TStringList.InsertItem(Index: Integer; const S: string; AObject: TObject);
var
  I: Integer;
begin
  Changing;
  if FCount = FCapacity then
    Grow;
  for I := FCount downto Index + 1 do
    FList[I] := FList[I - 1];
  FList[Index].FString := S;
  FList[Index].FObject := AObject;
  Inc(FCount);
  Changed;
end;

procedure TStringList.InsertObject(Index: Integer; const S: string; AObject: TObject);
begin
  if FSorted then
    Error(SSortedListError, 0);
  if (Index < 0) or (Index > FCount) then
    IndexError(Index, FCount);
  InsertItem(Index, S, AObject);
end;

procedure TStringList.Put(Index: Integer; const S: string);
begin
  if FSorted then
    Error(SSortedListError, 0);
  if (Index < 0) or (Index >= FCount) then
    IndexError(Index, FCount - 1);
  Changing;
  FList[Index].FString := S;
  Changed;
end;

procedure TStringList.PutObject(Index: Integer; AObject: TObject);
begin
  if (Index < 0) or (Index >= FCount) then
    IndexError(Index, FCount - 1);
  Changing;
  FList[Index].FObject := AObject;
  Changed;
end;

{ The items from L to R in SCompare's order: a quicksort, which keeps the pivot's index as items move. }
procedure TStringList.QuickSort(L, R: Integer; SCompare: TStringListSortCompare);
var
  I, J, P: Integer;
begin
  while L < R do
  begin
    I := L;
    J := R;
    P := (L + R) shr 1;
    repeat
      while SCompare(Self, I, P) < 0 do
        Inc(I);
      while SCompare(Self, J, P) > 0 do
        Dec(J);
      if I <= J then
      begin
        if I <> J then
        begin
          ExchangeItems(I, J);
          if P = I then
            P := J
          else if P = J then
            P := I;
        end;
        Inc(I);
        Dec(J);
      end;
    until I > J;
    if J - L < R - I then
    begin
      if L < J then
        QuickSort(L, J, SCompare);
      L := I;
    end
    else
    begin
      if I < R then
        QuickSort(I, R, SCompare);
      R := J;
    end;
  end;
end;

procedure TStringList.SetCapacity(NewCapacity: Integer);
begin
  if (NewCapacity < FCount) or (NewCapacity > MaxListSize) then
    Error(SListCapacityError, NewCapacity);
  if NewCapacity <> FCapacity then
  begin
    SetLength(FList, NewCapacity);
    FCapacity := NewCapacity;
  end;
end;

procedure TStringList.SetCaseSensitive(const Value: Boolean);
begin
  if Value = FCaseSensitive then
    Exit;
  FCaseSensitive := Value;
  if FSorted then
  begin
    FSorted := False;
    SetSorted(True);
  end;
end;

procedure TStringList.SetSorted(Value: Boolean);
begin
  if FSorted = Value then
    Exit;
  if Value then
    Sort;
  FSorted := Value;
end;

procedure TStringList.SetUpdateState(Updating: Boolean);
begin
  if Updating then
    Changing
  else
    Changed;
end;

procedure TStringList.SetUseLocale(const Value: Boolean);
begin
  if Value = FUseLocale then
    Exit;
  FUseLocale := Value;
  if FSorted then
  begin
    FSorted := False;
    SetSorted(True);
  end;
end;

function StringListCompareStrings(List: TStringList; Index1, Index2: Integer): Integer;
begin
  Result := List.CompareStrings(List.FList[Index1].FString, List.FList[Index2].FString);
end;

procedure TStringList.Sort;
begin
  CustomSort(StringListCompareStrings);
end;

{ TStream }

function TStream.GetPosition: Int64;
begin
  Result := Seek(0, soCurrent);
end;

procedure TStream.SetPosition(const Pos: Int64);
begin
  Seek(Pos, soBeginning);
end;

function TStream.GetSize: Int64;
var
  Pos: Int64;
begin
  Pos := Seek(0, soCurrent);
  Result := Seek(0, soEnd);
  Seek(Pos, soBeginning);
end;

procedure TStream.SetSize(NewSize: Longint);
begin
  SetSize(Int64(NewSize));
end;

procedure TStream.SetSize(const NewSize: Int64);
begin
end;

function TStream.Read(var Buffer: TBytes; Offset, Count: Longint): Longint;
begin
  if Count <= 0 then
    Exit(0);
  Result := Read(Buffer[Offset], Count);
end;

function TStream.Write(const Buffer: TBytes; Offset, Count: Longint): Longint;
begin
  if Count <= 0 then
    Exit(0);
  Result := Write(Buffer[Offset], Count);
end;

function TStream.Read(var Buffer: TBytes; Count: Longint): Longint;
begin
  Result := Read(Buffer, 0, Count);
end;

function TStream.Write(const Buffer: TBytes; Count: Longint): Longint;
begin
  Result := Write(Buffer, 0, Count);
end;

function TStream.Seek(Offset: Longint; Origin: Word): Longint;
begin
  Result := Longint(Seek(Int64(Offset), TSeekOrigin(Origin)));
end;

procedure TStream.ReadBuffer(var Buffer; Count: Longint);
begin
  if (Count <> 0) and (Read(Buffer, Count) <> Count) then
    raise EReadError.Create(SReadError);
end;

procedure TStream.ReadBuffer(var Buffer: TBytes; Count: Longint);
begin
  ReadBuffer(Buffer, 0, Count);
end;

procedure TStream.ReadBuffer(var Buffer: TBytes; Offset, Count: Longint);
begin
  if (Count <> 0) and (Read(Buffer, Offset, Count) <> Count) then
    raise EReadError.Create(SReadError);
end;

procedure TStream.WriteBuffer(const Buffer; Count: Longint);
begin
  if (Count <> 0) and (Write(Buffer, Count) <> Count) then
    raise EWriteError.Create(SWriteError);
end;

procedure TStream.WriteBuffer(const Buffer: TBytes; Count: Longint);
begin
  WriteBuffer(Buffer, 0, Count);
end;

procedure TStream.WriteBuffer(const Buffer: TBytes; Offset, Count: Longint);
begin
  if (Count <> 0) and (Write(Buffer, Offset, Count) <> Count) then
    raise EWriteError.Create(SWriteError);
end;

{ Count bytes of Source from its position, or all of them from its start for a Count of 0 or less, in pieces of at most
  60 KB; the count copied. }
function TStream.CopyFrom(const Source: TStream; Count: Int64): Int64;
const
  MaxBufSize = $F000;
var
  Buffer: TBytes;
  Piece: Integer;
begin
  if Count <= 0 then
  begin
    Source.Position := 0;
    Count := Source.Size;
  end;
  Result := Count;
  if Count > MaxBufSize then
    SetLength(Buffer, MaxBufSize)
  else
    SetLength(Buffer, Count);
  while Count <> 0 do
  begin
    if Count > Length(Buffer) then
      Piece := Length(Buffer)
    else
      Piece := Integer(Count);
    Source.ReadBuffer(Buffer, Piece);
    WriteBuffer(Buffer, Piece);
    Dec(Count, Piece);
  end;
end;

{ THandleStream }

constructor THandleStream.Create(AHandle: THandle);
begin
  inherited Create;
  FHandle := AHandle;
end;

function THandleStream.Read(var Buffer; Count: Longint): Longint;
begin
  Result := FileRead(FHandle, Buffer, LongWord(Count));
  if Result = -1 then
    Result := 0;
end;

function THandleStream.Write(const Buffer; Count: Longint): Longint;
begin
  Result := FileWrite(FHandle, Buffer, LongWord(Count));
  if Result = -1 then
    Result := 0;
end;

function THandleStream.Seek(const Offset: Int64; Origin: TSeekOrigin): Int64;
begin
  Result := FileSeek(FHandle, Offset, Ord(Origin));
end;

procedure THandleStream.SetSize(NewSize: Longint);
begin
  SetSize(Int64(NewSize));
end;

procedure THandleStream.SetSize(const NewSize: Int64);
begin
  Seek(NewSize, soBeginning);
  if not SetEndOfFile(FHandle) then
    RaiseLastOSError;
end;

{ TFileStream }

constructor TFileStream.Create(const AFileName: string; Mode: Word);
begin
  Create(AFileName, Mode, 0);
end;

constructor TFileStream.Create(const AFileName: string; Mode: Word; Rights: Cardinal);
var
  Share: LongWord;
  LastError: Integer;
begin
  if Mode and fmCreate = fmCreate then
  begin
    Share := Mode and $FF;
    if Share = $FF then
      Share := fmShareExclusive;
    inherited Create(FileCreate(AFileName, Share, Integer(Rights)));
    if FHandle = InvalidHandle then
    begin
      LastError := GetLastError;
      raise EFCreateError.CreateFmt(SFCreateErrorEx, [ExpandFileName(AFileName), SysErrorMessage(Cardinal(LastError))]);
    end;
  end
  else
  begin
    inherited Create(FileOpen(AFileName, Mode));
    if FHandle = InvalidHandle then
    begin
      LastError := GetLastError;
      raise EFOpenError.CreateFmt(SFCreateErrorEx, [ExpandFileName(AFileName), SysErrorMessage(Cardinal(LastError))]);
    end;
  end;
  FFileName := AFileName;
end;

destructor TFileStream.Destroy;
begin
  if (FHandle <> InvalidHandle) and (FHandle <> 0) then
    FileClose(FHandle);
  inherited Destroy;
end;

{ TCustomMemoryStream }

procedure TCustomMemoryStream.SetPointer(Ptr: Pointer; const Size: NativeInt);
begin
  FMemory := Ptr;
  FSize := Size;
end;

function TCustomMemoryStream.Read(var Buffer; Count: Longint): Longint;
begin
  Result := 0;
  if (FPosition < 0) or (Count <= 0) or (FPosition >= FSize) then
    Exit;
  Result := Longint(FSize - FPosition);
  if Result > Count then
    Result := Count;
  System.Move((PByte(FMemory) + FPosition)^, PByte(@Buffer)^, Result);
  Inc(FPosition, Result);
end;

function TCustomMemoryStream.Seek(const Offset: Int64; Origin: TSeekOrigin): Int64;
begin
  case Origin of
    soBeginning: FPosition := Offset;
    soCurrent: Inc(FPosition, Offset);
    soEnd: FPosition := FSize + Offset;
  end;
  Result := FPosition;
end;

procedure TCustomMemoryStream.SaveToStream(Stream: TStream);
begin
  if FSize > 0 then
    Stream.WriteBuffer(PByte(FMemory)^, Longint(FSize));
end;

procedure TCustomMemoryStream.SaveToFile(const FileName: string);
var
  Stream: TStream;
begin
  Stream := TFileStream.Create(FileName, fmCreate);
  try
    SaveToStream(Stream);
  finally
    Stream.Free;
  end;
end;

{ TMemoryStream }

destructor TMemoryStream.Destroy;
begin
  Clear;
  inherited Destroy;
end;

procedure TMemoryStream.Clear;
begin
  SetCapacity(0);
  FSize := 0;
  FPosition := 0;
end;

procedure TMemoryStream.LoadFromStream(Stream: TStream);
var
  Count: Int64;
begin
  Stream.Position := 0;
  Count := Stream.Size;
  SetSize(Count);
  if Count > 0 then
    Stream.ReadBuffer(PByte(FMemory)^, Longint(Count));
end;

procedure TMemoryStream.LoadFromFile(const FileName: string);
var
  Stream: TStream;
begin
  Stream := TFileStream.Create(FileName, fmOpenRead or fmShareDenyWrite);
  try
    LoadFromStream(Stream);
  finally
    Stream.Free;
  end;
end;

procedure TMemoryStream.SetCapacity(NewCapacity: NativeInt);
begin
  SetPointer(Realloc(NewCapacity), FSize);
  FCapacity := NewCapacity;
end;

procedure TMemoryStream.SetSize(NewSize: Longint);
begin
  SetSize(Int64(NewSize));
end;

procedure TMemoryStream.SetSize(const NewSize: Int64);
var
  OldPosition: NativeInt;
begin
  OldPosition := FPosition;
  SetCapacity(NativeInt(NewSize));
  FSize := NativeInt(NewSize);
  if OldPosition > NewSize then
    Seek(0, soEnd);
end;

{ The memory for a capacity, rounded up to MemoryDelta's multiple but where it is the size: allocated, reallocated or
  freed. }
function TMemoryStream.Realloc(var NewCapacity: NativeInt): Pointer;
begin
  if (NewCapacity > 0) and (NewCapacity <> FSize) then
    NewCapacity := (NewCapacity + (MemoryDelta - 1)) and not NativeInt(MemoryDelta - 1);
  Result := FMemory;
  if NewCapacity = FCapacity then
    Exit;
  if NewCapacity = 0 then
  begin
    FreeMem(Result);
    Result := nil;
  end
  else
  begin
    if FCapacity = 0 then
      GetMem(Result, NewCapacity)
    else
      ReallocMem(Result, NewCapacity);
    if Result = nil then
      raise EStreamError.Create(SMemoryStreamError);
  end;
end;

function TMemoryStream.Write(const Buffer; Count: Longint): Longint;
var
  Pos: NativeInt;
begin
  Result := 0;
  if (FPosition < 0) or (Count <= 0) then
    Exit;
  Pos := FPosition + Count;
  if Pos > FSize then
  begin
    if Pos > FCapacity then
      SetCapacity(Pos);
    FSize := Pos;
  end;
  System.Move(PByte(@Buffer)^, (PByte(FMemory) + FPosition)^, Count);
  FPosition := Pos;
  Result := Count;
end;

{ TBytesStream }

constructor TBytesStream.Create;
begin
  inherited Create;
end;

constructor TBytesStream.Create(const ABytes: TBytes);
begin
  inherited Create;
  FBytes := ABytes;
  if Length(FBytes) > 0 then
    SetPointer(@FBytes[0], Length(FBytes))
  else
    SetPointer(nil, 0);
  FCapacity := Length(FBytes);
end;

{ The array of bytes as long as the capacity, rounded as a memory stream's. }
function TBytesStream.Realloc(var NewCapacity: NativeInt): Pointer;
begin
  if (NewCapacity > 0) and (NewCapacity <> Size) then
    NewCapacity := (NewCapacity + (MemoryDelta - 1)) and not NativeInt(MemoryDelta - 1);
  if NewCapacity <> Length(FBytes) then
    SetLength(FBytes, NewCapacity);
  if Length(FBytes) > 0 then
    Result := @FBytes[0]
  else
    Result := nil;
end;

{ TStringStream }

constructor TStringStream.Create;
begin
  Create('', TEncoding.Default, False);
end;

constructor TStringStream.Create(const AString: string);
begin
  Create(AString, TEncoding.Default, False);
end;

constructor TStringStream.Create(const AString: string; AEncoding: TEncoding; AOwnsEncoding: Boolean);
begin
  FEncoding := AEncoding;
  FOwnsEncoding := AOwnsEncoding and not TEncoding.IsStandardEncoding(AEncoding);
  inherited Create(FEncoding.GetBytes(AString));
end;

constructor TStringStream.Create(const ABytes: TBytes);
begin
  inherited Create(ABytes);
  FEncoding := TEncoding.Default;
  FOwnsEncoding := False;
end;

destructor TStringStream.Destroy;
begin
  if FOwnsEncoding then
    FEncoding.Free;
  inherited Destroy;
end;

function TStringStream.GetDataString: string;
begin
  Result := FEncoding.GetString(Bytes, 0, Integer(Size));
end;

function TStringStream.ReadString(Count: Longint): string;
var
  Len: Integer;
begin
  Len := Integer(Size - Position);
  if Len > Count then
    Len := Count;
  if Len <= 0 then
    Exit('');
  Result := FEncoding.GetString(Bytes, Integer(Position), Len);
  Position := Position + Len;
end;

procedure TStringStream.WriteString(const AString: string);
var
  Buffer: TBytes;
begin
  Buffer := FEncoding.GetBytes(AString);
  if Length(Buffer) > 0 then
    WriteBuffer(Buffer, Length(Buffer));
end;

{ TStreamReader }

constructor TStreamReader.Create(Stream: TStream);
begin
  Create(Stream, TEncoding.UTF8, True);
end;

constructor TStreamReader.Create(Stream: TStream; DetectBOM: Boolean);
begin
  Create(Stream, TEncoding.UTF8, DetectBOM);
end;

constructor TStreamReader.Create(Stream: TStream; Encoding: TEncoding; DetectBOM: Boolean; BufferSize: Integer);
begin
  inherited Create;
  if Stream = nil then
    raise EArgumentException.CreateFmt(SParamIsNil, ['Stream']);
  if Encoding = nil then
    raise EArgumentException.CreateFmt(SParamIsNil, ['Encoding']);
  FStream := Stream;
  FEncoding := Encoding;
  FDetectBOM := DetectBOM;
  FBufferSize := BufferSize;
  if FBufferSize < 128 then
    FBufferSize := 128;
  FAtStart := True;
  FCharPos := 1;
end;

constructor TStreamReader.Create(const Filename: string);
begin
  Create(Filename, TEncoding.UTF8, True);
end;

constructor TStreamReader.Create(const Filename: string; DetectBOM: Boolean);
begin
  Create(Filename, TEncoding.UTF8, DetectBOM);
end;

constructor TStreamReader.Create(const Filename: string; Encoding: TEncoding; DetectBOM: Boolean; BufferSize: Integer);
var
  Stream: TStream;
begin
  Stream := TFileStream.Create(Filename, fmOpenRead or fmShareDenyWrite);
  try
    Create(Stream, Encoding, DetectBOM, BufferSize);
  except
    Stream.Free;
    raise;
  end;
  FOwnsStream := True;
end;

destructor TStreamReader.Destroy;
begin
  if FOwnsStream then
    FStream.Free;
  inherited Destroy;
end;

procedure TStreamReader.Close;
begin
  if FOwnsStream then
  begin
    FStream.Free;
    FStream := nil;
    FOwnsStream := False;
  end;
  DiscardBufferedData;
  FClosed := True;
end;

procedure TStreamReader.DiscardBufferedData;
begin
  FChars := '';
  FCharPos := 1;
  FKept := nil;
end;

procedure TStreamReader.OwnStream;
begin
  FOwnsStream := True;
end;

{ The count of a buffer's last bytes, from Start to Count, that may begin a character the next buffer ends, which the
  reader keeps for it: in UTF-8 the last continuation bytes and the byte before them where it is not ASCII; in UTF-16 an
  odd last byte. }
function KeptBytes(Encoding: TEncoding; const Buffer: TBytes; Start, Count: Integer): Integer;
var
  I: Integer;
begin
  Result := 0;
  case Encoding.CodePage of
    65001:
      begin
        I := Count - 1;
        while (I >= Start) and (Buffer[I] and $C0 = $80) do
          Dec(I);
        if (I >= Start) and (Buffer[I] >= $C0) then
          Dec(I);
        Result := Count - 1 - I;
      end;
    1200, 1201:
      Result := (Count - Start) and 1;
  end;
end;

{ The next buffers' characters after those not read yet, until one gives some: True where there are some, False at the
  stream's end or after Close. At the start, the byte order mark found where DetectBOM asks for it, and the encoding's
  preamble skipped; at the end, the bytes kept decoded. }
function TStreamReader.Fill: Boolean;
var
  Buffer: TBytes;
  Count, Kept, Start: Integer;
  Found: TEncoding;
  Text: string;
begin
  Result := False;
  if FClosed or (FStream = nil) then
    Exit;
  repeat
    Kept := Length(FKept);
    SetLength(Buffer, Kept + FBufferSize);
    if Kept > 0 then
      Move(FKept[0], Buffer[0], Kept);
    Count := FStream.Read(Buffer[Kept], FBufferSize);
    if Count <= 0 then
    begin
      Count := 0;
      FEnded := True;
    end;
    if (Count = 0) and (Kept = 0) then
      Exit;
    Inc(Count, Kept);
    SetLength(Buffer, Count);
    Start := 0;
    if FAtStart then
    begin
      FAtStart := False;
      if FDetectBOM then
      begin
        Found := nil;
        Start := TEncoding.GetBufferEncoding(Buffer, Found, FEncoding);
        FEncoding := Found;
      end;
      if Start = 0 then
      begin
        Found := FEncoding;
        Start := TEncoding.GetBufferEncoding(Buffer, Found);
      end;
    end;
    if Count = Kept then
      Kept := 0
    else
      Kept := KeptBytes(FEncoding, Buffer, Start, Count);
    FKept := Copy(Buffer, Count - Kept, Kept);
    Text := FEncoding.GetString(Buffer, Start, Count - Kept - Start);
  until Text <> '';
  if FCharPos > Length(FChars) then
    FChars := Text
  else
    FChars := Copy(FChars, FCharPos, MaxInt) + Text;
  FCharPos := 1;
  Result := True;
end;

function TStreamReader.HasChars: Boolean;
begin
  Result := (FCharPos <= Length(FChars)) or Fill;
end;

{ After Close, True only where the stream's end had been read. }
function TStreamReader.GetEndOfStream: Boolean;
begin
  if FCharPos <= Length(FChars) then
    Result := False
  else if FClosed then
    Result := FEnded
  else
    Result := not Fill;
end;

function TStreamReader.Peek: Integer;
begin
  if HasChars then
    Result := Ord(FChars[FCharPos])
  else
    Result := -1;
end;

function TStreamReader.Read: Integer;
begin
  Result := Peek;
  if Result >= 0 then
    Inc(FCharPos);
end;

procedure TStreamReader.CheckArray(const Buffer: TCharArray; Index, Count: Integer);
begin
  if Index < 0 then
    raise ERangeError.Create(SReaderIndexNegative);
  if Count < 0 then
    raise ERangeError.Create(SReaderCountNegative);
  if Length(Buffer) - Index < Count then
    raise ERangeError.CreateFmt(SReaderBufferExceeded, [Index, Count]);
end;

function TStreamReader.Read(var Buffer: TCharArray; Index, Count: Integer): Integer;
begin
  if not HasChars then
    Exit(-1);
  CheckArray(Buffer, Index, Count);
  Result := 0;
  while (Result < Count) and HasChars do
  begin
    Buffer[Index + Result] := FChars[FCharPos];
    Inc(FCharPos);
    Inc(Result);
  end;
end;

function TStreamReader.ReadBlock(var Buffer: TCharArray; Index, Count: Integer): Integer;
begin
  Result := Read(Buffer, Index, Count);
end;

function TStreamReader.ReadLine: string;
var
  I: Integer;
  Ending: Char;
begin
  Result := '';
  if not HasChars then
    Exit;
  while True do
  begin
    I := FCharPos;
    while (I <= Length(FChars)) and (FChars[I] <> #13) and (FChars[I] <> #10) do
      Inc(I);
    Result := Result + Copy(FChars, FCharPos, I - FCharPos);
    if I <= Length(FChars) then
    begin
      Ending := FChars[I];
      FCharPos := I + 1;
      if (Ending = #13) and HasChars and (FChars[FCharPos] = #10) then
        Inc(FCharPos);
      Exit;
    end;
    FCharPos := I;
    if not Fill then
      Exit;
  end;
end;

function TStreamReader.ReadToEnd: string;
begin
  Result := '';
  while HasChars do
  begin
    Result := Result + Copy(FChars, FCharPos, MaxInt);
    FCharPos := Length(FChars) + 1;
  end;
end;

procedure TStreamReader.Rewind;
begin
  DiscardBufferedData;
  if FStream <> nil then
    FStream.Position := 0;
  FAtStart := True;
  FEnded := False;
end;

{ TComponent }

constructor TComponent.Create(AOwner: TComponent);
begin
  inherited Create;
  FComponentStyle := [csInheritable];
  if AOwner <> nil then
    AOwner.InsertComponent(Self);
end;

destructor TComponent.Destroy;
var
  Other: TComponent;
begin
  Destroying;
  { The components this one asked to be told of when freed are told it goes, and forget it. }
  if FFreeNotifies <> nil then
  begin
    while (FFreeNotifies <> nil) and (FFreeNotifies.Count > 0) do
    begin
      Other := TComponent(FFreeNotifies.Last);
      FFreeNotifies.Delete(FFreeNotifies.Count - 1);
      Other.Notification(Self, opRemove);
    end;
    FreeAndNil(FFreeNotifies);
  end;
  DestroyComponents;
  if FOwner <> nil then
    FOwner.RemoveComponent(Self);
  FObservers.Free;
  inherited Destroy;
end;

{ A component's observers, made when first asked for; it allows none (CanObserve), and is told of each added
  (ObserverAdded). }
function TComponent.GetObservers: TObservers;
begin
  if FObservers = nil then
  begin
    FObservers := TObservers.Create;
    FObservers.OnCanObserve := CanObserve;
    FObservers.OnObserverAdded := ObserverAdded;
  end;
  Result := FObservers;
end;

function TComponent.CanObserve(const ID: Integer): Boolean;
begin
  Result := False;
end;

procedure TComponent.ObserverAdded(const ID: Integer; const Observer: IObserver);
begin
end;

procedure TComponent.BeforeDestruction;
begin
  if not (csDestroying in FComponentState) then
    Destroying;
  inherited BeforeDestruction;
end;

{ The owned components freed, the last first. }
procedure TComponent.DestroyComponents;
var
  Instance: TComponent;
begin
  while FComponents <> nil do
  begin
    Instance := TComponent(FComponents.Last);
    if csFreeNotification in Instance.FComponentState then
      RemoveComponent(Instance)
    else
      Remove(Instance);
    Instance.Destroy;
  end;
end;

procedure TComponent.Destroying;
var
  I: Integer;
begin
  if csDestroying in FComponentState then
    Exit;
  Include(FComponentState, csDestroying);
  if FComponents <> nil then
    for I := 0 to FComponents.Count - 1 do
      TComponent(FComponents[I]).Destroying;
end;

function TComponent.FindComponent(const AName: string): TComponent;
var
  I: Integer;
begin
  if (AName <> '') and (FComponents <> nil) then
    for I := 0 to FComponents.Count - 1 do
    begin
      Result := TComponent(FComponents[I]);
      if SameText(Result.FName, AName) then
        Exit;
    end;
  Result := nil;
end;

{ AComponent and this one each told when the other is freed; components of the same owner are anyway. }
procedure TComponent.FreeNotification(AComponent: TComponent);
begin
  if (FOwner = nil) or (AComponent.FOwner <> FOwner) then
  begin
    if FFreeNotifies = nil then
      FFreeNotifies := TList.Create;
    if FFreeNotifies.IndexOf(AComponent) < 0 then
    begin
      FFreeNotifies.Add(AComponent);
      AComponent.FreeNotification(Self);
    end;
  end;
  Include(FComponentState, csFreeNotification);
end;

function TComponent.GetComponent(AIndex: Integer): TComponent;
begin
  if FComponents = nil then
    ListIndexError(AIndex, -1, Self);
  Result := TComponent(FComponents[AIndex]);
end;

function TComponent.GetComponentCount: Integer;
begin
  if FComponents <> nil then
    Result := FComponents.Count
  else
    Result := 0;
end;

function TComponent.GetComponentIndex: Integer;
begin
  if (FOwner <> nil) and (FOwner.FComponents <> nil) then
    Result := FOwner.FComponents.IndexOf(Self)
  else
    Result := -1;
end;

function TComponent.GetNamePath: string;
begin
  Result := FName;
end;

function TComponent.GetOwner: TPersistent;
begin
  Result := FOwner;
end;

procedure TComponent.Insert(AComponent: TComponent);
begin
  if FComponents = nil then
    FComponents := TList.Create;
  FComponents.Add(AComponent);
  AComponent.FOwner := Self;
end;

procedure TComponent.InsertComponent(AComponent: TComponent);
begin
  AComponent.ValidateContainer(Self);
  ValidateRename(AComponent, '', AComponent.FName);
  Insert(AComponent);
  AComponent.SetReference(True);
  if csDesigning in FComponentState then
    AComponent.SetDesigning(True);
  Notification(AComponent, opInsert);
end;

{ Told of AComponent inserted or removed, or freed after FreeNotification: this one forgets it, and its own components
  are told. }
procedure TComponent.Notification(AComponent: TComponent; Operation: TOperation);
var
  I: Integer;
begin
  if (Operation = opRemove) and (AComponent <> nil) then
    RemoveFreeNotification(AComponent);
  if FComponents <> nil then
  begin
    I := FComponents.Count - 1;
    while I >= 0 do
    begin
      TComponent(FComponents[I]).Notification(AComponent, Operation);
      Dec(I);
      if (FComponents = nil) then
        Break;
      if I >= FComponents.Count then
        I := FComponents.Count - 1;
    end;
  end;
end;

procedure TComponent.Remove(AComponent: TComponent);
begin
  AComponent.FOwner := nil;
  FComponents.Remove(AComponent);
  if FComponents.Count = 0 then
    FreeAndNil(FComponents);
end;

procedure TComponent.RemoveComponent(AComponent: TComponent);
begin
  ValidateRename(AComponent, AComponent.FName, '');
  Notification(AComponent, opRemove);
  AComponent.SetReference(False);
  Remove(AComponent);
end;

procedure TComponent.RemoveFreeNotification(AComponent: TComponent);
begin
  RemoveNotification(AComponent);
  AComponent.RemoveNotification(Self);
end;

procedure TComponent.RemoveNotification(AComponent: TComponent);
begin
  if FFreeNotifies = nil then
    Exit;
  FFreeNotifies.Remove(AComponent);
  if FFreeNotifies.Count = 0 then
    FreeAndNil(FFreeNotifies);
end;

procedure TComponent.SetComponentIndex(Value: Integer);
var
  I, Count: Integer;
begin
  if (FOwner = nil) or (FOwner.FComponents = nil) then
    Exit;
  I := FOwner.FComponents.IndexOf(Self);
  if I < 0 then
    Exit;
  Count := FOwner.FComponents.Count;
  if Value < 0 then
    Value := 0;
  if Value >= Count then
    Value := Count - 1;
  if Value <> I then
  begin
    FOwner.FComponents.Delete(I);
    FOwner.FComponents.Insert(Value, Self);
  end;
end;

{ A new name: an identifier or empty (EComponentError), unique among the owner's components. }
procedure TComponent.SetName(const NewName: TComponentName);
begin
  if FName = NewName then
    Exit;
  if (NewName <> '') and not IsValidIdent(NewName) then
    raise EComponentError.CreateFmt(SInvalidName, [string(NewName)]);
  if FOwner <> nil then
    FOwner.ValidateRename(Self, FName, NewName)
  else
    ValidateRename(nil, FName, NewName);
  SetReference(False);
  ChangeName(NewName);
  SetReference(True);
end;

{ The owner's published field of this component's name set to it, or to nil (Enable False), as Delphi's: a form's field
  of each of its components, by TObject.FieldAddress (TO-DO-PAS "Native Pascal: TObject.FieldAddress and the Classes of
  Published Fields"), whatever the field's class. }
procedure TComponent.SetReference(Enable: Boolean);
var
  Field: ^TComponent;
begin
  if (FOwner = nil) or (FName = '') then
    Exit;
  Field := FOwner.FieldAddress(FName);
  if Field = nil then
    Exit;
  if Enable then
    Field^ := Self
  else
    Field^ := nil;
end;

procedure TComponent.ValidateRename(AComponent: TComponent; const CurName, NewName: string);
begin
  if (AComponent <> nil) and (NewName <> '') and not SameText(CurName, NewName) and (AComponent.FOwner = Self)
    and (FindComponent(NewName) <> nil) then
    raise EComponentError.CreateFmt(SDuplicateName, [NewName]);
end;

procedure TComponent.ChangeName(const NewName: TComponentName);
begin
  FName := NewName;
end;

procedure TComponent.GetChildren(Proc: TGetChildProc; Root: TComponent);
begin
end;

function TComponent.GetChildOwner: TComponent;
begin
  Result := nil;
end;

function TComponent.GetChildParent: TComponent;
begin
  Result := Self;
end;

function TComponent.GetParentComponent: TComponent;
begin
  Result := nil;
end;

function TComponent.HasParent: Boolean;
begin
  Result := False;
end;

procedure TComponent.SetParentComponent(Value: TComponent);
begin
end;

procedure TComponent.SetChildOrder(Child: TComponent; Order: Integer);
begin
end;

procedure TComponent.Loaded;
begin
  Exclude(FComponentState, csLoading);
end;

procedure TComponent.Updating;
begin
  Include(FComponentState, csUpdating);
end;

procedure TComponent.Updated;
begin
  Exclude(FComponentState, csUpdating);
end;

procedure TComponent.ValidateContainer(AComponent: TComponent);
begin
  AComponent.ValidateInsert(Self);
end;

procedure TComponent.ValidateInsert(AComponent: TComponent);
begin
end;

{ A state set down this component's components: csAncestor, csDesigning (with its children unless not asked), csInline
  and csDesignInstance on this one only. }
procedure TComponent.SetAncestor(Value: Boolean);
var
  I: Integer;
begin
  if Value then
    Include(FComponentState, csAncestor)
  else
    Exclude(FComponentState, csAncestor);
  for I := 0 to ComponentCount - 1 do
    Components[I].SetAncestor(Value);
end;

procedure TComponent.SetDesigning(Value: Boolean; SetChildren: Boolean);
var
  I: Integer;
begin
  if Value then
    Include(FComponentState, csDesigning)
  else
    Exclude(FComponentState, csDesigning);
  if SetChildren then
    for I := 0 to ComponentCount - 1 do
      Components[I].SetDesigning(Value);
end;

procedure TComponent.SetInline(Value: Boolean);
begin
  if Value then
    Include(FComponentState, csInline)
  else
    Exclude(FComponentState, csInline);
end;

procedure TComponent.SetDesignInstance(Value: Boolean);
begin
  if Value then
    Include(FComponentState, csDesignInstance)
  else
    Exclude(FComponentState, csDesignInstance);
end;

procedure TComponent.SetSubComponent(IsSubComponent: Boolean);
begin
  if IsSubComponent then
    Include(FComponentStyle, csSubComponent)
  else
    Exclude(FComponentStyle, csSubComponent);
end;

function TComponent.ExecuteAction(Action: TBasicAction): Boolean;
begin
  Result := Action.HandlesTarget(Self);
  if Result then
    Action.ExecuteTarget(Self);
end;

function TComponent.UpdateAction(Action: TBasicAction): Boolean;
begin
  Result := Action.HandlesTarget(Self);
  if Result then
    Action.UpdateTarget(Self);
end;

procedure TComponent.FreeOnRelease;
begin
end;

function TComponent.GetEnumerator: TComponentEnumerator;
begin
  Result := TComponentEnumerator.Create(Self);
end;

function TComponent.IntfGetComponent: TComponent;
begin
  Result := Self;
end;

function TComponent.IsImplementorOf(const I: IInterface): Boolean;
var
  Reference: IInterfaceComponentReference;
begin
  Result := (I <> nil) and Supports(I, IInterfaceComponentReference, Reference) and (Reference.GetComponent = Self);
end;

{ The component that implements I asked to tell this one when it is freed (opInsert), or not (opRemove); whether I is a
  component's. }
function TComponent.ReferenceInterface(const I: IInterface; Operation: TOperation): Boolean;
var
  Reference: IInterfaceComponentReference;
begin
  Result := (I <> nil) and Supports(I, IInterfaceComponentReference, Reference);
  if Result then
    if Operation = opInsert then
      Reference.GetComponent.FreeNotification(Self)
    else
      Reference.GetComponent.RemoveFreeNotification(Self);
end;

function TComponent.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  if GetInterface(IID, Obj) then
    Result := S_OK
  else
    Result := E_NOINTERFACE;
end;

function TComponent._AddRef: Integer;
begin
  Result := -1;
end;

function TComponent._Release: Integer;
begin
  Result := -1;
end;

{ TComponentEnumerator }

constructor TComponentEnumerator.Create(AComponent: TComponent);
begin
  inherited Create;
  FIndex := -1;
  FComponent := AComponent;
end;

function TComponentEnumerator.GetCurrent: TComponent;
begin
  Result := FComponent.Components[FIndex];
end;

function TComponentEnumerator.MoveNext: Boolean;
begin
  Result := FIndex < FComponent.ComponentCount - 1;
  if Result then
    Inc(FIndex);
end;

{ TBasicActionLink }

constructor TBasicActionLink.Create(AClient: TObject);
begin
  inherited Create;
  AssignClient(AClient);
end;

destructor TBasicActionLink.Destroy;
begin
  if FAction <> nil then
    FAction.UnRegisterChanges(Self);
  inherited Destroy;
end;

procedure TBasicActionLink.AssignClient(AClient: TObject);
begin
end;

procedure TBasicActionLink.Change;
begin
  if Assigned(FOnChange) then
    FOnChange(FAction);
end;

function TBasicActionLink.Execute(AComponent: TComponent): Boolean;
begin
  FAction.ActionComponent := AComponent;
  try
    Result := FAction.Execute;
  finally
    if FAction <> nil then
      FAction.ActionComponent := nil;
  end;
end;

function TBasicActionLink.IsOnExecuteLinked: Boolean;
begin
  Result := True;
end;

procedure TBasicActionLink.SetAction(Value: TBasicAction);
begin
  if Value = FAction then
    Exit;
  if FAction <> nil then
    FAction.UnRegisterChanges(Self);
  FAction := Value;
  if Value <> nil then
    Value.RegisterChanges(Self);
end;

procedure TBasicActionLink.SetOnExecute(Value: TNotifyEvent);
begin
end;

function TBasicActionLink.Update: Boolean;
begin
  // A suspended action (System.Actions' in a list not asNormal) is not updated through its links.
  if FAction.Suspended then
    Result := False
  else
    Result := FAction.Update;
end;

{ TBasicAction }

constructor TBasicAction.Create(AOwner: TComponent);
begin
  inherited Create(AOwner);
  FClients := TList<TBasicActionLink>.Create;
end;

destructor TBasicAction.Destroy;
begin
  inherited Destroy;
  if FClients <> nil then
  begin
    while FClients.Count > 0 do
      UnRegisterChanges(FClients.Last);
    FreeAndNil(FClients);
  end;
end;

procedure TBasicAction.Change;
begin
  if Assigned(FOnChange) then
    FOnChange(Self);
end;

procedure TBasicAction.SetOnExecute(Value: TNotifyEvent);
var
  I: Integer;
begin
  if TMethod(Value) = TMethod(FOnExecute) then
    Exit;
  for I := 0 to FClients.Count - 1 do
    FClients[I].SetOnExecute(Value);
  FOnExecute := Value;
  Change;
end;

procedure TBasicAction.Notification(AComponent: TComponent; Operation: TOperation);
begin
  inherited Notification(AComponent, Operation);
  if (Operation = opRemove) and (AComponent = FActionComponent) then
    FActionComponent := nil;
end;

function TBasicAction.GetClientCount: Integer;
begin
  Result := FClients.Count;
end;

function TBasicAction.GetClient(Index: Integer): TBasicActionLink;
begin
  Result := FClients[Index];
end;

procedure TBasicAction.RegisterChanges(const Value: TBasicActionLink);
begin
  Value.FAction := Self;
  FClients.Add(Value);
end;

procedure TBasicAction.UnRegisterChanges(const Value: TBasicActionLink);
var
  I: Integer;
begin
  for I := 0 to FClients.Count - 1 do
    if FClients[I] = Value then
    begin
      Value.FAction := nil;
      FClients.Delete(I);
      Exit;
    end;
end;

procedure TBasicAction.SetActionComponent(const Value: TComponent);
begin
  if Value = FActionComponent then
    Exit;
  if FActionComponent <> nil then
    FActionComponent.RemoveFreeNotification(Self);
  FActionComponent := Value;
  if FActionComponent <> nil then
    FActionComponent.FreeNotification(Self);
end;

function TBasicAction.Suspended: Boolean;
begin
  Result := False;
end;

function TBasicAction.HandlesTarget(Target: TObject): Boolean;
begin
  Result := False;
end;

procedure TBasicAction.UpdateTarget(Target: TObject);
begin
end;

procedure TBasicAction.ExecuteTarget(Target: TObject);
begin
end;

function TBasicAction.Execute: Boolean;
begin
  Result := Assigned(FOnExecute);
  if Result then
    FOnExecute(Self);
end;

function TBasicAction.Update: Boolean;
begin
  Result := Assigned(FOnUpdate);
  if Result then
    FOnUpdate(Self);
end;

{ Threads (TO-DO-PAS "Native Pascal: Threads"). A TThread's system thread is System's BeginThread's, made suspended and
  resumed by Start, which runs ThreadProc. What threads synchronize or queue is a list of TSyncItem, which the main thread
  runs (CheckSynchronize): a thread adds one under SyncLock, a system lock, and sets SyncEvent; one it synchronizes has
  an event the thread waits on until the main thread has run it. }

const
  CreateSuspendedFlag = 4;
  SThreadCreateError = 'Thread creation error: %s';
  SNoConstruct = 'Class %s is not intended to be constructed';
  SServiceNotFound = 'Specified Login Credential Service not found';

{$IFDEF POSIX}
type
  TPosixTimespec = record
    Sec: Int64;
    Nsec: Int64;
  end;
  PPosixEvent = ^TPosixEvent;
  TPosixEvent = record
    Lock: Cardinal;
    ManualReset: Boolean;
    Signaled: Boolean;
  end;

function PosixMalloc(Size: NativeUInt): Pointer; cdecl; external 'libSystem.B.dylib' name 'malloc';
procedure PosixFree(P: Pointer); cdecl; external 'libSystem.B.dylib' name 'free';
{$IFDEF LINUX}
function PosixErrnoPtr: PInteger; cdecl; external 'libc.so.6' name '__errno_location';
{$ELSE}
function PosixErrnoPtr: PInteger; cdecl; external 'libSystem.B.dylib' name '__error';
{$ENDIF}
function PosixClockGettime(ClockId: Integer; Tp: Pointer): Integer; cdecl; external 'libSystem.B.dylib' name 'clock_gettime';
function PosixNanosleep(Req, Rem: Pointer): Integer; cdecl; external 'libSystem.B.dylib' name 'nanosleep';
function PosixSchedYield: Integer; cdecl; external 'libSystem.B.dylib' name 'sched_yield';
function PosixPthreadSelf: Pointer; cdecl; external 'libSystem.B.dylib' name 'pthread_self';
function PosixPthreadJoin(Thread: Pointer; RetVal: Pointer): Integer; cdecl; external 'libSystem.B.dylib' name 'pthread_join';
function PosixPthreadDetach(Thread: Pointer): Integer; cdecl; external 'libSystem.B.dylib' name 'pthread_detach';
function PosixSysconf(Name: Integer): NativeInt; cdecl; external 'libSystem.B.dylib' name 'sysconf';
{$IFDEF LINUX}
procedure PosixUnfairLockLock(Lock: PCardinal);
begin
  while AtomicCmpExchange(Lock^, 1, 0) <> 0 do
    PosixSchedYield;
end;

procedure PosixUnfairLockUnlock(Lock: PCardinal);
begin
  AtomicExchange(Lock^, 0);
end;
{$ELSE}
procedure PosixUnfairLockLock(Lock: PCardinal); cdecl; external 'libSystem.B.dylib' name 'os_unfair_lock_lock';
procedure PosixUnfairLockUnlock(Lock: PCardinal); cdecl; external 'libSystem.B.dylib' name 'os_unfair_lock_unlock';
{$ENDIF}

function PosixTickMs: UInt64;
var
  Ts: TPosixTimespec;
begin
  Ts.Sec := 0;
  Ts.Nsec := 0;
  PosixClockGettime({$IFDEF LINUX}1{$ELSE}6{$ENDIF}, @Ts);
  Result := UInt64(Ts.Sec) * 1000 + UInt64(Ts.Nsec div 1000000);
end;

function CreateEventW(Attributes: Pointer; ManualReset, InitialState: LongBool; Name: PChar): THandle;
var
  Ev: PPosixEvent;
begin
  Ev := PPosixEvent(PosixMalloc(SizeOf(TPosixEvent)));
  if Ev = nil then Exit(0);
  FillChar(Ev^, SizeOf(TPosixEvent), 0);
  Ev^.ManualReset := ManualReset;
  Ev^.Signaled := InitialState;
  Result := THandle(NativeUInt(Ev));
end;

function SetEvent(Event: THandle): LongBool;
var
  Ev: PPosixEvent;
begin
  Ev := PPosixEvent(NativeUInt(Event));
  if Ev = nil then Exit(False);
  PosixUnfairLockLock(@Ev^.Lock);
  Ev^.Signaled := True;
  PosixUnfairLockUnlock(@Ev^.Lock);
  Result := True;
end;

function ResetEvent(Event: THandle): LongBool;
var
  Ev: PPosixEvent;
begin
  Ev := PPosixEvent(NativeUInt(Event));
  if Ev = nil then Exit(False);
  PosixUnfairLockLock(@Ev^.Lock);
  Ev^.Signaled := False;
  PosixUnfairLockUnlock(@Ev^.Lock);
  Result := True;
end;

function CloseHandle(Handle: THandle): LongBool;
var
  Ev: PPosixEvent;
begin
  Ev := PPosixEvent(NativeUInt(Handle));
  if Ev <> nil then
    PosixFree(Ev);
  Result := True;
end;

function WaitForSingleObject(Handle: THandle; Milliseconds: Cardinal): Cardinal;
var
  Ev: PPosixEvent;
  StartMs: UInt64;
  Signaled: Boolean;
  Ts: TPosixTimespec;
begin
  Ev := PPosixEvent(NativeUInt(Handle));
  if Ev = nil then Exit($FFFFFFFF);
  StartMs := PosixTickMs;
  while True do
  begin
    Signaled := False;
    PosixUnfairLockLock(@Ev^.Lock);
    if Ev^.Signaled then
    begin
      if not Ev^.ManualReset then
        Ev^.Signaled := False;
      Signaled := True;
    end;
    PosixUnfairLockUnlock(@Ev^.Lock);
    if Signaled then Exit(0);
    if Milliseconds = 0 then Exit(258);
    if (Milliseconds <> INFINITE) and (PosixTickMs - StartMs >= UInt64(Milliseconds)) then
      Exit(258);
    Ts.Sec := 0;
    Ts.Nsec := 1000000;
    PosixNanosleep(@Ts, nil);
  end;
end;

function WaitForMultipleObjects(Count: Cardinal; Handles: Pointer; WaitAll: LongBool; Milliseconds: Cardinal): Cardinal;
var
  StartMs: UInt64;
  I: Cardinal;
  H: THandle;
  Ts: TPosixTimespec;
begin
  if Count = 0 then Exit($FFFFFFFF);
  StartMs := PosixTickMs;
  while True do
  begin
    for I := 0 to Count - 1 do
    begin
      H := PHandle(NativeUInt(Handles) + NativeUInt(I) * SizeOf(THandle))^;
      if WaitForSingleObject(H, 0) = 0 then
        Exit(I);
    end;
    if Milliseconds = 0 then Exit(258);
    if (Milliseconds <> INFINITE) and (PosixTickMs - StartMs >= UInt64(Milliseconds)) then
      Exit(258);
    Ts.Sec := 0;
    Ts.Nsec := 1000000;
    PosixNanosleep(@Ts, nil);
  end;
end;

function ResumeThread(Thread: THandle): Cardinal;
begin
  Result := 0;
end;

function GetExitCodeThread(Thread: THandle; Code: Pointer): LongBool;
begin
  if Code <> nil then PCardinal(Code)^ := 0;
  Result := True;
end;

function GetCurrentThreadId: Cardinal;
begin
  Result := Cardinal(NativeUInt(PosixPthreadSelf) and $FFFFFFFF);
end;

function SwitchToThread: LongBool;
begin
  Result := PosixSchedYield = 0;
end;

function KernelTickCount: Cardinal;
begin
  Result := Cardinal(PosixTickMs and $FFFFFFFF);
end;

procedure KernelSleep(Milliseconds: Cardinal);
var
  Ts: TPosixTimespec;
begin
  Ts.Sec := Milliseconds div 1000;
  Ts.Nsec := Int64(Milliseconds mod 1000) * 1000000;
  PosixNanosleep(@Ts, nil);
end;

function KernelLastError: Cardinal;
begin
  Result := Cardinal(PosixErrnoPtr^);
end;

procedure AcquireSRWLockExclusive(Lock: Pointer);
begin
  PosixUnfairLockLock(PCardinal(Lock));
end;

procedure ReleaseSRWLockExclusive(Lock: Pointer);
begin
  PosixUnfairLockUnlock(PCardinal(Lock));
end;

function SetThreadPriority(Thread: THandle; Priority: Integer): LongBool;
begin
  Result := True;
end;

function GetThreadPriority(Thread: THandle): Integer;
begin
  Result := 0;
end;

function SuspendThread(Thread: THandle): Cardinal;
begin
  Result := Cardinal(-1);
end;

function GetActiveProcessorCount(Group: Word): Cardinal;
var
  N: NativeInt;
begin
  N := PosixSysconf({$IFDEF LINUX}84{$ELSE}58{$ENDIF}); { _SC_NPROCESSORS_ONLN }
  if N <= 0 then
    Result := 1
  else
    Result := Cardinal(N);
end;
{$ELSE}
function CreateEventW(Attributes: Pointer; ManualReset, InitialState: LongBool; Name: PChar): THandle; stdcall;
  external 'kernel32.dll' name 'CreateEventW';
function SetEvent(Event: THandle): LongBool; stdcall; external 'kernel32.dll' name 'SetEvent';
function ResetEvent(Event: THandle): LongBool; stdcall; external 'kernel32.dll' name 'ResetEvent';
function CloseHandle(Handle: THandle): LongBool; stdcall; external 'kernel32.dll' name 'CloseHandle';
function WaitForSingleObject(Handle: THandle; Milliseconds: Cardinal): Cardinal; stdcall;
  external 'kernel32.dll' name 'WaitForSingleObject';
function WaitForMultipleObjects(Count: Cardinal; Handles: Pointer; WaitAll: LongBool; Milliseconds: Cardinal): Cardinal;
  stdcall; external 'kernel32.dll' name 'WaitForMultipleObjects';
function ResumeThread(Thread: THandle): Cardinal; stdcall; external 'kernel32.dll' name 'ResumeThread';
function GetExitCodeThread(Thread: THandle; Code: Pointer): LongBool; stdcall; external 'kernel32.dll' name 'GetExitCodeThread';
function GetCurrentThreadId: Cardinal; stdcall; external 'kernel32.dll' name 'GetCurrentThreadId';
function SwitchToThread: LongBool; stdcall; external 'kernel32.dll' name 'SwitchToThread';
function KernelTickCount: Cardinal; stdcall; external 'kernel32.dll' name 'GetTickCount';
procedure KernelSleep(Milliseconds: Cardinal); stdcall; external 'kernel32.dll' name 'Sleep';
function KernelLastError: Cardinal; stdcall; external 'kernel32.dll' name 'GetLastError';
procedure AcquireSRWLockExclusive(Lock: Pointer); stdcall; external 'kernel32.dll' name 'AcquireSRWLockExclusive';
procedure ReleaseSRWLockExclusive(Lock: Pointer); stdcall; external 'kernel32.dll' name 'ReleaseSRWLockExclusive';
function SetThreadPriority(Thread: THandle; Priority: Integer): LongBool; stdcall; external 'kernel32.dll' name 'SetThreadPriority';
function GetThreadPriority(Thread: THandle): Integer; stdcall; external 'kernel32.dll' name 'GetThreadPriority';
function SuspendThread(Thread: THandle): Cardinal; stdcall; external 'kernel32.dll' name 'SuspendThread';
function GetActiveProcessorCount(Group: Word): Cardinal; stdcall; external 'kernel32.dll' name 'GetActiveProcessorCount';
{$ENDIF}

const
  ThreadPriorities: array[TThreadPriority] of Integer = (-15, -2, -1, 0, 1, 2, 15);
  AllProcessorGroups = $FFFF;

type
  { What a thread synchronizes or queues: a method or a procedure; the TThread Synchronize or Queue named, nil for none,
    which WakeMainThread is given; Done, the event the thread waits on, 0 for one queued; the exception it raised, which
    Synchronize raises again in the thread. }
  TSyncItem = class
    Method: TThreadMethod;
    Proc: TThreadProcedure;
    Thread: TThread;
    Done: THandle;
    FatalException: TObject;
    Next: TSyncItem;
    procedure Run;
  end;

  { The TThread of a thread TThread did not make (CurrentThread). }
  TExternalThread = class(TThread)
  protected
    procedure Execute; override;
  public
    constructor Create;
  end;

  { CreateAnonymousThread's. }
  TAnonymousThread = class(TThread)
  private
    FProc: TProc;
  protected
    procedure Execute; override;
  public
    constructor Create(const AProc: TProc);
  end;

var
  SyncFirst, SyncLast: TSyncItem;
  SyncLock: Pointer;
  SyncEvent: THandle;
  { The main thread's TThread where CurrentThread made one, freed at the end. }
  MainExternalThread: TThread;

threadvar
  { The thread's TThread, which ThreadProc sets, or CurrentThread makes. }
  CurrentThreadObject: TThread;

procedure TSyncItem.Run;
begin
  if Assigned(Method) then
    Method()
  else
    Proc();
end;

{ An item added for the main thread to run, which is woken (WakeMainThread) with the item's thread, taken first, since
  the main thread may run and free a queued item at once. }
procedure AddSyncItem(Item: TSyncItem);
var
  Thread: TThread;
begin
  Thread := Item.Thread;
  AcquireSRWLockExclusive(@SyncLock);
  if SyncLast = nil then
    SyncFirst := Item
  else
    SyncLast.Next := Item;
  SyncLast := Item;
  ReleaseSRWLockExclusive(@SyncLock);
  SetEvent(SyncEvent);
  if Assigned(WakeMainThread) then
    WakeMainThread(Thread);
end;

{ The first item for the main thread to run, taken off the list; nil where there is none. }
function TakeSyncItem: TSyncItem;
begin
  AcquireSRWLockExclusive(@SyncLock);
  Result := SyncFirst;
  if Result <> nil then
  begin
    SyncFirst := Result.Next;
    if SyncFirst = nil then
      SyncLast := nil;
  end;
  ReleaseSRWLockExclusive(@SyncLock);
end;

function CheckSynchronize(Timeout: Integer): Boolean;
var
  Item: TSyncItem;
begin
  if GetCurrentThreadId <> MainThreadID then
    raise EThread.CreateFmt(SCheckSynchronizeError, [GetCurrentThreadId]);
  if Timeout > 0 then
    WaitForSingleObject(SyncEvent, Timeout);
  ResetEvent(SyncEvent);
  Result := False;
  Item := TakeSyncItem;
  while Item <> nil do
  begin
    Result := True;
    if Item.Done <> 0 then
    begin
      try
        Item.Run;
      except
        Item.FatalException := AcquireExceptionObject;
      end;
      SetEvent(Item.Done);
    end
    else
      try
        Item.Run;
      finally
        Item.Free;
      end;
    Item := TakeSyncItem;
  end;
end;

{ Runs an item in the main thread: at once where it is the main thread, else added for the main thread to run, waiting
  until it has. }
procedure SynchronizeItem(Item: TSyncItem);
var
  Raised: TObject;
begin
  if GetCurrentThreadId = MainThreadID then
  begin
    try
      Item.Run;
    finally
      Item.Free;
    end;
    Exit;
  end;
  Item.Done := CreateEventW(nil, False, False, nil);
  AddSyncItem(Item);
  WaitForSingleObject(Item.Done, INFINITE);
  CloseHandle(Item.Done);
  Raised := Item.FatalException;
  Item.Free;
  if Raised <> nil then
    raise Raised;
end;

procedure QueueItem(Item: TSyncItem);
begin
  if GetCurrentThreadId = MainThreadID then
    try
      Item.Run;
    finally
      Item.Free;
    end
  else
    AddSyncItem(Item);
end;

{ A TThread's system thread: Execute, unless the thread was terminated before it started, then its end. }
function ThreadProc(Parameter: Pointer): Integer;
var
  Thread: TThread;
  FreeThread: Boolean;
begin
  Thread := TThread(Parameter);
  CurrentThreadObject := Thread;
{$IFDEF POSIX}
  while (not Thread.FStarted) and (not Thread.FTerminated) do
    KernelSleep(1);
{$ENDIF}
  if not Thread.FTerminated then
    try
      Thread.Execute;
    except
      Thread.FFatalException := AcquireExceptionObject;
    end;
  Result := Thread.FReturnValue;
  FreeThread := Thread.FFreeOnTerminate;
  Thread.DoTerminate;
  Thread.FFinished := True;
  CurrentThreadObject := nil;
  if FreeThread then
    Thread.Free;
end;

constructor TThread.Create;
begin
  Create(False);
end;

constructor TThread.Create(CreateSuspended: Boolean);
begin
  inherited Create;
  FCreateSuspended := CreateSuspended;
  FHandle := BeginThread(nil, 0, ThreadProc, Pointer(Self), CreateSuspendedFlag, FThreadID);
  if FHandle = 0 then
    raise EThread.CreateFmt(SThreadCreateError, [SysErrorMessage(KernelLastError)]);
end;

destructor TThread.Destroy;
begin
  if not FExternalThread and (FHandle <> 0) then
  begin
    if FThreadID <> GetCurrentThreadId then
    begin
      if not FStarted then
      begin
        { Never started: it ends without running Execute. }
        FFreeOnTerminate := False;
        FTerminated := True;
        FStarted := True;
        ResumeThread(FHandle);
      end
      else if not FFinished then
        Terminate;
      WaitFor;
    end;
{$IFDEF POSIX}
    if FHandle <> 0 then
    begin
      PosixPthreadDetach(Pointer(NativeUInt(FHandle)));
      FHandle := 0;
    end;
{$ELSE}
    CloseHandle(FHandle);
{$ENDIF}
  end;
  if CurrentThreadObject = Self then
    CurrentThreadObject := nil;
  { Any object Execute raised, a C# exception among them, which TObject's Free cannot free (System's _FreeObject). }
  _FreeObject(FFatalException);
  inherited Destroy;
end;

procedure TThread.AfterConstruction;
begin
  inherited AfterConstruction;
  if not FCreateSuspended and not FExternalThread then
    Start;
end;

procedure TThread.Start;
begin
  if FExternalThread or FStarted or FFinished then
    raise EThread.Create(SThreadStartError);
  FStarted := True;
  ResumeThread(FHandle);
end;

procedure TThread.Terminate;
begin
  if FExternalThread then
    raise EThread.Create(SThreadExternalTerminate);
  FTerminated := True;
  TerminatedSet;
end;

procedure TThread.TerminatedSet;
begin
end;

procedure TThread.CallOnTerminate;
begin
  FOnTerminate(Self);
end;

procedure TThread.DoTerminate;
begin
  if Assigned(FOnTerminate) then
    Synchronize(CallOnTerminate);
end;

function TThread.WaitFor: Cardinal;
{$IFNDEF POSIX}
var
  Handles: array[0..1] of THandle;
  Code: Cardinal;
{$ENDIF}
begin
  if FExternalThread then
    raise EThread.Create(SThreadExternalWait);
{$IFDEF POSIX}
  while not FFinished do
  begin
    if GetCurrentThreadId = MainThreadID then
      CheckSynchronize(1)
    else
      KernelSleep(1);
  end;
  if FHandle <> 0 then
  begin
    PosixPthreadJoin(Pointer(NativeUInt(FHandle)), nil);
    FHandle := 0;
  end;
  Result := FReturnValue;
{$ELSE}
  Handles[0] := FHandle;
  Handles[1] := SyncEvent;
  if GetCurrentThreadId = MainThreadID then
  begin
    while WaitForMultipleObjects(2, @Handles[0], False, INFINITE) = 1 do
      CheckSynchronize;
  end
  else
    WaitForSingleObject(FHandle, INFINITE);
  Code := 0;
  GetExitCodeThread(FHandle, @Code);
  Result := Code;
{$ENDIF}
end;

procedure TThread.Synchronize(AMethod: TThreadMethod);
begin
  Synchronize(Self, AMethod);
end;

procedure TThread.Synchronize(AThreadProc: TThreadProcedure);
begin
  Synchronize(Self, AThreadProc);
end;

procedure TThread.Queue(AMethod: TThreadMethod);
begin
  Queue(Self, AMethod);
end;

procedure TThread.Queue(AThreadProc: TThreadProcedure);
begin
  Queue(Self, AThreadProc);
end;

class procedure TThread.Synchronize(AThread: TThread; AMethod: TThreadMethod);
var
  Item: TSyncItem;
begin
  Item := TSyncItem.Create;
  Item.Method := AMethod;
  Item.Thread := AThread;
  SynchronizeItem(Item);
end;

class procedure TThread.Synchronize(AThread: TThread; AThreadProc: TThreadProcedure);
var
  Item: TSyncItem;
begin
  Item := TSyncItem.Create;
  Item.Proc := AThreadProc;
  Item.Thread := AThread;
  SynchronizeItem(Item);
end;

class procedure TThread.Queue(AThread: TThread; AMethod: TThreadMethod);
var
  Item: TSyncItem;
begin
  Item := TSyncItem.Create;
  Item.Method := AMethod;
  Item.Thread := AThread;
  QueueItem(Item);
end;

class procedure TThread.Queue(AThread: TThread; AThreadProc: TThreadProcedure);
var
  Item: TSyncItem;
begin
  Item := TSyncItem.Create;
  Item.Proc := AThreadProc;
  Item.Thread := AThread;
  QueueItem(Item);
end;

class function TThread.CreateAnonymousThread(const ThreadProc: TProc): TThread;
begin
  Result := TAnonymousThread.Create(ThreadProc);
end;

class procedure TThread.Sleep(Timeout: Integer);
begin
  KernelSleep(Cardinal(Timeout));
end;

class procedure TThread.Yield;
begin
  SwitchToThread;
end;

function TThread.GetPriority: TThreadPriority;
var
  Value: Integer;
  P: TThreadPriority;
begin
  Value := GetThreadPriority(FHandle);
  Result := tpNormal;
  for P := Low(TThreadPriority) to High(TThreadPriority) do
    if ThreadPriorities[P] = Value then
      Result := P;
end;

procedure TThread.SetPriority(Value: TThreadPriority);
begin
  if not SetThreadPriority(FHandle, ThreadPriorities[Value]) then
    raise EThread.CreateFmt('Cannot set thread priority (error %d)', [KernelLastError]);
end;

procedure TThread.Suspend;
begin
  if FExternalThread then
    raise EThread.Create('Cannot suspend an external thread');
  if SuspendThread(FHandle) = Cardinal(-1) then
    raise EThread.CreateFmt('Cannot suspend thread (error %d)', [KernelLastError]);
  FSuspended := True;
end;

procedure TThread.Resume;
begin
  if not FStarted then
    Start
  else if ResumeThread(FHandle) <= 1 then
    FSuspended := False;
end;

procedure TThread.SetSuspended(Value: Boolean);
begin
  if Value and not FSuspended then
    Suspend
  else if not Value and (FSuspended or not FStarted) then
    Resume;
end;

class function TThread.GetProcessorCount: Integer;
begin
  Result := GetActiveProcessorCount(AllProcessorGroups);
  if Result < 1 then
    Result := 1;
end;

class function TThread.GetTickCount: Cardinal;
begin
  Result := KernelTickCount;
end;

class function TThread.GetCurrentThread: TThread;
begin
  if CurrentThreadObject = nil then
  begin
    CurrentThreadObject := TExternalThread.Create;
    if GetCurrentThreadId = MainThreadID then
      MainExternalThread := CurrentThreadObject;
  end;
  Result := CurrentThreadObject;
end;

constructor TExternalThread.Create;
begin
  FExternalThread := True;
  FThreadID := GetCurrentThreadId;
  FStarted := True;
end;

procedure TExternalThread.Execute;
begin
end;

constructor TAnonymousThread.Create(const AProc: TProc);
begin
  inherited Create(True);
  FreeOnTerminate := True;
  FProc := AProc;
end;

procedure TAnonymousThread.Execute;
begin
  FProc();
end;

{ What the VCL names besides the frameworks (TO-DO-PAS "System.Classes for the VCL: Its Types, Constants and Small
  Classes") }

{ TInterfacedPersistent }

procedure TInterfacedPersistent.AfterConstruction;
begin
  inherited AfterConstruction;
  if GetOwner <> nil then
    GetOwner.GetInterface(IInterface, FOwnerInterface);
end;

function TInterfacedPersistent._AddRef: Integer;
begin
  if FOwnerInterface <> nil then
    Result := FOwnerInterface._AddRef
  else
    Result := -1;
end;

function TInterfacedPersistent._Release: Integer;
begin
  if FOwnerInterface <> nil then
    Result := FOwnerInterface._Release
  else
    Result := -1;
end;

function TInterfacedPersistent.QueryInterface(const IID: TGUID; out Obj): HRESULT;
begin
  if GetInterface(IID, Obj) then
    Result := S_OK
  else
    Result := E_NOINTERFACE;
end;

{ TRecall }

constructor TRecall.Create(AStorage, AReference: TPersistent);
begin
  inherited Create;
  FStorage := AStorage;
  FReference := AReference;
  Store;
end;

destructor TRecall.Destroy;
begin
  if FReference <> nil then
    FReference.Assign(FStorage);
  Forget;
  FStorage.Free;
  inherited Destroy;
end;

procedure TRecall.Store;
begin
  if FReference <> nil then
    FStorage.Assign(FReference);
end;

procedure TRecall.Forget;
begin
  FReference := nil;
end;

{ TThreadList }

constructor TThreadList.Create;
begin
  inherited Create;
  FLock := TObject.Create;
  FList := TList.Create;
  FDuplicates := dupIgnore;
end;

destructor TThreadList.Destroy;
begin
  LockList;
  try
    FreeAndNil(FList);
  finally
    UnlockList;
  end;
  FLock.Free;
  inherited Destroy;
end;

procedure TThreadList.Add(Item: Pointer);
begin
  LockList;
  try
    if (FDuplicates = dupAccept) or (FList.IndexOf(Item) = -1) then
      FList.Add(Item)
    else if FDuplicates = dupError then
      TList.Error(SDuplicateItem, NativeInt(Item));
  finally
    UnlockList;
  end;
end;

procedure TThreadList.Clear;
begin
  LockList;
  try
    FList.Clear;
  finally
    UnlockList;
  end;
end;

function TThreadList.LockList: TList;
begin
  TMonitor.Enter(FLock);
  Result := FList;
end;

procedure TThreadList.Remove(Item: Pointer);
begin
  RemoveItem(Item, TList.TDirection.FromBeginning);
end;

procedure TThreadList.RemoveItem(Item: Pointer; Direction: TList.TDirection);
begin
  LockList;
  try
    FList.RemoveItem(Item, Direction);
  finally
    UnlockList;
  end;
end;

procedure TThreadList.UnlockList;
begin
  TMonitor.Exit(FLock);
end;

{ TInterfaceList: a TList<IInterface> that each call reads or changes under the list's lock; an item let go of is set
  to nil first, so that it is released while the lock is held. }

constructor TInterfaceListEnumerator.Create(AInterfaceList: TInterfaceList);
begin
  inherited Create;
  FIndex := -1;
  FInterfaceList := AInterfaceList;
end;

function TInterfaceListEnumerator.GetCurrent: IInterface;
begin
  Result := FInterfaceList[FIndex];
end;

function TInterfaceListEnumerator.MoveNext: Boolean;
begin
  Result := FIndex + 1 < FInterfaceList.Count;
  if Result then
    Inc(FIndex);
end;

constructor TInterfaceList.Create;
begin
  inherited Create;
  FLock := TObject.Create;
  FList := TList<IInterface>.Create;
end;

destructor TInterfaceList.Destroy;
begin
  if FList <> nil then
    Clear;
  FList.Free;
  FLock.Free;
  inherited Destroy;
end;

procedure TInterfaceList.Lock;
begin
  TMonitor.Enter(FLock);
end;

procedure TInterfaceList.Unlock;
begin
  TMonitor.Exit(FLock);
end;

function TInterfaceList.Get(Index: Integer): IInterface;
begin
  Lock;
  try
    if (Index < 0) or (Index >= FList.Count) then
      ListIndexError(Index, FList.Count - 1, Self);
    Result := FList[Index];
  finally
    Unlock;
  end;
end;

procedure TInterfaceList.Put(Index: Integer; const Item: IInterface);
begin
  Lock;
  try
    if (Index < 0) or (Index >= FList.Count) then
      ListIndexError(Index, FList.Count - 1, Self);
    FList[Index] := Item;
  finally
    Unlock;
  end;
end;

function TInterfaceList.GetCapacity: Integer;
begin
  Lock;
  try
    Result := FList.Capacity;
  finally
    Unlock;
  end;
end;

procedure TInterfaceList.SetCapacity(NewCapacity: Integer);
begin
  Lock;
  try
    FList.Capacity := NewCapacity;
  finally
    Unlock;
  end;
end;

function TInterfaceList.GetCount: Integer;
begin
  Lock;
  try
    Result := FList.Count;
  finally
    Unlock;
  end;
end;

procedure TInterfaceList.SetCount(NewCount: Integer);
begin
  Lock;
  try
    FList.Count := NewCount;
  finally
    Unlock;
  end;
end;

procedure TInterfaceList.Clear;
var
  I: Integer;
begin
  Lock;
  try
    for I := 0 to FList.Count - 1 do
      FList[I] := nil;
    FList.Clear;
  finally
    Unlock;
  end;
end;

procedure TInterfaceList.Delete(Index: Integer);
begin
  Lock;
  try
    Put(Index, nil);
    FList.Delete(Index);
  finally
    Unlock;
  end;
end;

procedure TInterfaceList.Exchange(Index1, Index2: Integer);
begin
  Lock;
  try
    FList.Exchange(Index1, Index2);
  finally
    Unlock;
  end;
end;

function TInterfaceList.Expand: TInterfaceList;
begin
  Lock;
  try
    if FList.Count = FList.Capacity then
      FList.Capacity := GrownCapacity(FList.Capacity);
  finally
    Unlock;
  end;
  Result := Self;
end;

function TInterfaceList.First: IInterface;
begin
  Result := Get(0);
end;

function TInterfaceList.Last: IInterface;
begin
  Lock;
  try
    Result := Get(FList.Count - 1);
  finally
    Unlock;
  end;
end;

function TInterfaceList.IndexOf(const Item: IInterface): Integer;
begin
  Result := IndexOfItem(Item, TList.TDirection.FromBeginning);
end;

function TInterfaceList.IndexOfItem(const Item: IInterface; Direction: TList.TDirection): Integer;
begin
  Lock;
  try
    Result := FList.IndexOfItem(Item, Direction);
  finally
    Unlock;
  end;
end;

function TInterfaceList.Add(const Item: IInterface): Integer;
begin
  Lock;
  try
    Result := FList.Add(Item);
  finally
    Unlock;
  end;
end;

procedure TInterfaceList.Insert(Index: Integer; const Item: IInterface);
begin
  Lock;
  try
    FList.Insert(Index, Item);
  finally
    Unlock;
  end;
end;

function TInterfaceList.Remove(const Item: IInterface): Integer;
begin
  Result := RemoveItem(Item, TList.TDirection.FromBeginning);
end;

function TInterfaceList.RemoveItem(const Item: IInterface; Direction: TList.TDirection): Integer;
begin
  Lock;
  try
    Result := FList.IndexOfItem(Item, Direction);
    if Result >= 0 then
    begin
      FList[Result] := nil;
      FList.Delete(Result);
    end;
  finally
    Unlock;
  end;
end;

function TInterfaceList.GetEnumerator: TInterfaceListEnumerator;
begin
  Result := TInterfaceListEnumerator.Create(Self);
end;

{ TObservers: an ID's observers in a list of their own, in the order they were added; an ID whose last observer goes
  loses its list. }

constructor TObservers.Create;
begin
  inherited Create;
  FObservers := TDictionary<Integer, IInterfaceList>.Create;
end;

destructor TObservers.Destroy;
begin
  FObservers.Free;
  inherited Destroy;
end;

function TObservers.CanObserve(const ID: Integer): Boolean;
begin
  Result := Assigned(FCanObserve) and FCanObserve(ID);
end;

{ Whether the list has an edit link that edits, not one that only reads. }
function HasEditingLink(const List: IInterfaceList): Boolean;
var
  Link: IEditLinkObserver;
  I: Integer;
begin
  for I := 0 to List.Count - 1 do
    if Supports(List[I], IEditLinkObserver, Link) and not Link.IsReadOnly then
      Exit(True);
  Result := False;
end;

procedure TObservers.AddObserver(const ID: Integer; const AIntf: IInterface);
begin
  AddObserver([ID], AIntf);
end;

procedure TObservers.AddObserver(const IDs: array of Integer; const AIntf: IInterface);
var
  Observer: IObserver;
  Link: IEditLinkObserver;
  List: IInterfaceList;
  I: Integer;
begin
  if not Supports(AIntf, IObserver, Observer) then
    raise EObserverException.Create(SObserverNoInterface);
  for I := Low(IDs) to High(IDs) do
  begin
    if not CanObserve(IDs[I]) then
      raise EObserverException.Create(SObserverUnsupported);
    if not FObservers.TryGetValue(IDs[I], List) then
    begin
      List := TInterfaceList.Create;
      FObservers.Add(IDs[I], List);
    end
    else if Supports(AIntf, ISingleCastObserver) then
    begin
      { Beside others of its ID, a single cast observer only as an edit link that only reads, or that edits where no
        other one does. }
      if not Supports(AIntf, IEditLinkObserver, Link) or (not Link.IsReadOnly and HasEditingLink(List)) then
        raise EObserverException.Create(SObserverMultipleSingleCast);
    end;
    List.Add(AIntf);
    if Assigned(FObserverAdded) then
      FObserverAdded(IDs[I], Observer);
  end;
end;

procedure TObservers.RemoveObserver(const ID: Integer; const AIntf: IInterface);
begin
  RemoveObserver([ID], AIntf);
end;

procedure TObservers.RemoveObserver(const IDs: array of Integer; const AIntf: IInterface);
var
  List: IInterfaceList;
  I: Integer;
begin
  for I := Low(IDs) to High(IDs) do
    if FObservers.TryGetValue(IDs[I], List) then
    begin
      List.Remove(AIntf);
      if List.Count = 0 then
        FObservers.Remove(IDs[I]);
    end;
end;

{ An ID's first active observer, nil where it has none. }
function FirstActiveObserver(Observers: TDictionary<Integer, IInterfaceList>; ID: Integer): IInterface;
var
  List: IInterfaceList;
  Observer: IObserver;
  I: Integer;
begin
  if Observers.TryGetValue(ID, List) then
    for I := 0 to List.Count - 1 do
      if Supports(List[I], IObserver, Observer) and Observer.Active then
        Exit(List[I]);
  Result := nil;
end;

function TObservers.IsObserving(const ID: Integer): Boolean;
begin
  Result := FirstActiveObserver(FObservers, ID) <> nil;
end;

function TObservers.TryIsObserving(const ID: Integer; out AIntf: IInterface): Boolean;
begin
  AIntf := FirstActiveObserver(FObservers, ID);
  Result := AIntf <> nil;
end;

function TObservers.GetSingleCastObserver(const ID: Integer): IInterface;
var
  List: IInterfaceList;
  Observer: ISingleCastObserver;
begin
  { As Delphi 13's: the ID's first observer, where it is a single cast one, active or not, an edit link that only reads
    or not (Delphi's looks at the first again for each of the others, so that an edit link that edits after one that
    only reads is not the one it gives). }
  if FObservers.TryGetValue(ID, List) and (List.Count > 0) and Supports(List[0], ISingleCastObserver, Observer) then
    Exit(Observer);
  raise EObserverException.CreateFmt(SObserverNoSinglecastFound, [ID]);
end;

function TObservers.GetMultiCastObserver(const ID: Integer): IInterfaceList;
var
  List: IInterfaceList;
  Observer: IMultiCastObserver;
  I: Integer;
begin
  Result := TInterfaceList.Create;
  if FObservers.TryGetValue(ID, List) then
    for I := 0 to List.Count - 1 do
      if Supports(List[I], IMultiCastObserver, Observer) and Observer.Active then
        Result.Add(List[I]);
  if Result.Count = 0 then
    raise EObserverException.CreateFmt(SObserverNoMulticastFound, [ID]);
end;

{ TLinkObservers }

class function TLinkObservers.GetEditLink(const AObservers: TObservers): IEditLinkObserver;
begin
  if not AObservers.IsObserving(TObserverMapping.EditLinkID) then
    raise EObserverException.Create(SObserverNotAvailable);
  Result := AObservers.GetSingleCastObserver(TObserverMapping.EditLinkID) as IEditLinkObserver;
end;

class function TLinkObservers.GetEditGridLink(const AObservers: TObservers): IEditGridLinkObserver;
begin
  if not AObservers.IsObserving(TObserverMapping.EditGridLinkID) then
    raise EObserverException.Create(SObserverNotAvailable);
  Result := AObservers.GetSingleCastObserver(TObserverMapping.EditGridLinkID) as IEditGridLinkObserver;
end;

class procedure TLinkObservers.EditLinkUpdate(const AObservers: TObservers);
begin
  GetEditLink(AObservers).Update;
end;

class function TLinkObservers.EditLinkTrackUpdate(const AObservers: TObservers): Boolean;
var
  Link: IEditLinkObserver;
  Track: IObserverTrack;
begin
  Link := GetEditLink(AObservers);
  Result := Supports(Link, IObserverTrack, Track) and Track.Track;
  if Result then
    Link.Update;
end;

class procedure TLinkObservers.EditLinkReset(const AObservers: TObservers);
begin
  GetEditLink(AObservers).Reset;
end;

class procedure TLinkObservers.EditLinkModified(AObservers: TObservers);
begin
  GetEditLink(AObservers).Modified;
end;

class function TLinkObservers.EditLinkIsModified(const AObservers: TObservers): Boolean;
begin
  Result := GetEditLink(AObservers).IsModified;
end;

class function TLinkObservers.EditLinkIsValidChar(const AObservers: TObservers; AKey: Char): Boolean;
begin
  Result := GetEditLink(AObservers).IsValidChar(AKey);
end;

class function TLinkObservers.EditLinkIsEditing(const AObservers: TObservers): Boolean;
begin
  Result := GetEditLink(AObservers).IsEditing;
end;

class function TLinkObservers.EditLinkEdit(const AObservers: TObservers): Boolean;
begin
  Result := GetEditLink(AObservers).Edit;
end;

class procedure TLinkObservers.EditLinkSetIsReadOnly(const AObservers: TObservers; AValue: Boolean);
begin
  GetEditLink(AObservers).IsReadOnly := AValue;
end;

class function TLinkObservers.EditLinkIsReadOnly(const AObservers: TObservers): Boolean;
begin
  Result := GetEditLink(AObservers).IsReadOnly;
end;

class procedure TLinkObservers.EditGridLinkUpdate(const AObservers: TObservers);
begin
  GetEditGridLink(AObservers).Update;
end;

class procedure TLinkObservers.EditGridLinkReset(const AObservers: TObservers);
begin
  GetEditGridLink(AObservers).Reset;
end;

class procedure TLinkObservers.EditGridLinkModified(const AObservers: TObservers);
begin
  GetEditGridLink(AObservers).Modified;
end;

class function TLinkObservers.EditGridLinkIsModified(const AObservers: TObservers): Boolean;
begin
  Result := GetEditGridLink(AObservers).IsModified;
end;

class function TLinkObservers.EditGridLinkIsValidChar(const AObservers: TObservers; AKey: Char): Boolean;
begin
  Result := GetEditGridLink(AObservers).IsValidChar(AKey);
end;

class function TLinkObservers.EditGridLinkIsEditing(const AObservers: TObservers): Boolean;
begin
  Result := GetEditGridLink(AObservers).IsEditing;
end;

class function TLinkObservers.EditGridLinkEdit(const AObservers: TObservers): Boolean;
begin
  Result := GetEditGridLink(AObservers).Edit;
end;

class function TLinkObservers.EditGridLinkIsReadOnly(const AObservers: TObservers): Boolean;
begin
  Result := GetEditGridLink(AObservers).IsReadOnly;
end;

class procedure TLinkObservers.EditGridLinkSetIsReadOnly(const AObservers: TObservers; AValue: Boolean);
begin
  GetEditGridLink(AObservers).IsReadOnly := AValue;
end;

class procedure TLinkObservers.PositionLinkPosChanged(const AObservers: TObservers);
var
  List: IInterfaceList;
  Position: IPositionLinkObserver;
  Position170: IPositionLinkObserver170;
  I: Integer;
begin
  if not AObservers.IsObserving(TObserverMapping.PositionLinkID) then
    Exit;
  List := AObservers.GetMultiCastObserver(TObserverMapping.PositionLinkID);
  for I := 0 to List.Count - 1 do
    if Supports(List[I], IPositionLinkObserver, Position) then
      Position.PosChanged
    else if Supports(List[I], IPositionLinkObserver170, Position170) then
      Position170.PosChanged;
end;

class procedure TLinkObservers.PositionLinkPosChanging(const AObservers: TObservers);
var
  List: IInterfaceList;
  Position: IPositionLinkObserver;
  I: Integer;
begin
  if not AObservers.IsObserving(TObserverMapping.PositionLinkID) then
    Exit;
  List := AObservers.GetMultiCastObserver(TObserverMapping.PositionLinkID);
  for I := 0 to List.Count - 1 do
    if Supports(List[I], IPositionLinkObserver, Position) then
      Position.PosChanging;
end;

class procedure TLinkObservers.ListSelectionChanged(const AObservers: TObservers);
begin
  { A list's selection: an edit link that edits told of the change and its position's observers too, one that does not
    reset; without an edit link, the position's observers; and the value's observers. }
  if AObservers.IsObserving(TObserverMapping.EditLinkID) then
  begin
    if EditLinkIsEditing(AObservers) then
    begin
      EditLinkModified(AObservers);
      EditLinkTrackUpdate(AObservers);
      PositionLinkPosChanged(AObservers);
    end
    else
      EditLinkReset(AObservers);
  end
  else
    PositionLinkPosChanged(AObservers);
  if AObservers.IsObserving(TObserverMapping.ControlValueID) then
  begin
    ControlValueModified(AObservers);
    ControlValueTrackUpdate(AObservers);
  end;
end;

class procedure TLinkObservers.ControlValueUpdate(AObservers: TObservers);
var
  List: IInterfaceList;
  Value: IControlValueObserver;
  I: Integer;
begin
  List := AObservers.GetMultiCastObserver(TObserverMapping.ControlValueID);
  for I := 0 to List.Count - 1 do
    if Supports(List[I], IControlValueObserver, Value) then
      Value.ValueUpdate;
end;

class procedure TLinkObservers.ControlValueModified(AObservers: TObservers);
var
  List: IInterfaceList;
  Value: IControlValueObserver;
  I: Integer;
begin
  List := AObservers.GetMultiCastObserver(TObserverMapping.ControlValueID);
  for I := 0 to List.Count - 1 do
    if Supports(List[I], IControlValueObserver, Value) then
      Value.ValueModified;
end;

class function TLinkObservers.ControlValueTrackUpdate(const AObservers: TObservers): Boolean;
var
  List: IInterfaceList;
  Value: IControlValueObserver;
  Track: IObserverTrack;
  I: Integer;
begin
  Result := False;
  List := AObservers.GetMultiCastObserver(TObserverMapping.ControlValueID);
  for I := 0 to List.Count - 1 do
    if Supports(List[I], IControlValueObserver, Value) and Supports(Value, IObserverTrack, Track) and Track.Track then
    begin
      Value.ValueUpdate;
      Result := True;
    end;
end;

class function TLinkObservers.AllowControlChange(const AControl: TComponent): Boolean;
begin
  Result := not AControl.Observers.IsObserving(TObserverMapping.EditLinkID) or EditLinkEdit(AControl.Observers);
end;

class procedure TLinkObservers.ControlChanged(const AControl: TComponent);
var
  Observers: TObservers;
begin
  { A control's change: an edit link that lets it edit told of it, then the value's observers, then the position's. }
  Observers := AControl.Observers;
  if Observers.IsObserving(TObserverMapping.EditLinkID) and EditLinkEdit(Observers) then
  begin
    EditLinkModified(Observers);
    EditLinkUpdate(Observers);
  end;
  if Observers.IsObserving(TObserverMapping.ControlValueID) then
  begin
    ControlValueModified(Observers);
    ControlValueUpdate(Observers);
  end;
  PositionLinkPosChanged(Observers);
end;

class procedure TLinkObservers.IteratorLinkStartFrom(const AObservers: TObservers; APosition: Integer);
var
  List: IInterfaceList;
  Iterator: IIteratorLinkObserver;
  I: Integer;
begin
  List := AObservers.GetMultiCastObserver(TObserverMapping.IteratorLinkID);
  for I := 0 to List.Count - 1 do
    if Supports(List[I], IIteratorLinkObserver, Iterator) then
      Iterator.StartFrom(APosition);
end;

class function TLinkObservers.IteratorLinkMoveNext(const AObservers: TObservers): Boolean;
var
  List: IInterfaceList;
  Iterator: IIteratorLinkObserver;
  I: Integer;
begin
  { As Delphi's: True once one of them moves on, the later ones not asked then. }
  Result := False;
  List := AObservers.GetMultiCastObserver(TObserverMapping.IteratorLinkID);
  for I := 0 to List.Count - 1 do
    if not Result and Supports(List[I], IIteratorLinkObserver, Iterator) then
      Result := Iterator.MoveNext;
end;

class procedure TLinkObservers.IteratorLinkUpdateControlComponent(const AObservers: TObservers; AControl: TComponent);
var
  List: IInterfaceList;
  Iterator: IIteratorLinkObserver;
  I: Integer;
begin
  List := AObservers.GetMultiCastObserver(TObserverMapping.IteratorLinkID);
  for I := 0 to List.Count - 1 do
    if Supports(List[I], IIteratorLinkObserver, Iterator) then
      Iterator.UpdateControlComponent(AControl);
end;

class procedure TLinkObservers.IteratorLinkFinish(const AObservers: TObservers);
var
  List: IInterfaceList;
  Iterator: IIteratorLinkObserver;
  I: Integer;
begin
  List := AObservers.GetMultiCastObserver(TObserverMapping.IteratorLinkID);
  for I := 0 to List.Count - 1 do
    if Supports(List[I], IIteratorLinkObserver, Iterator) then
      Iterator.Finish;
end;

{ TObserverMapping: the names in a string list (their case ignored), a name's ID MappedID plus its place from 1. }

constructor TObserverMapping.Create;
begin
  inherited Create;
  FMappings := TStringList.Create;
end;

destructor TObserverMapping.Destroy;
begin
  FMappings.Free;
  inherited Destroy;
end;

class destructor TObserverMapping.Destroy;
begin
  FreeAndNil(FInstance);
end;

class function TObserverMapping.Instance: TObserverMapping;
begin
  if FInstance = nil then
    FInstance := TObserverMapping.Create;
  Result := FInstance;
end;

class function TObserverMapping.GetObserverID(const Key: string): Integer;
var
  Index: Integer;
begin
  Index := Instance.FMappings.IndexOf(Key);
  if Index < 0 then
    Index := Instance.FMappings.Add(Key);
  Result := MappedID + Index + 1;
end;

{ TBits: 32 bits a Cardinal, bit I of the array bit I mod 32 of its element I div 32. }

procedure TBits.Error;
begin
  raise EBitsError.Create(SBitsIndexError);
end;

procedure TBits.SetSize(Value: Integer);
begin
  if Value < 0 then
    Error;
  { As Delphi's: the bits let go within the last element kept stay as they were, and come back if the array grows again
    (dcc64's program sets bits 35 and 40, makes the array 35 bits long and then 70, and reads both True). }
  SetLength(FBits, (Value + 31) shr 5);
  FSize := Value;
end;

procedure TBits.SetBit(Index: Integer; Value: Boolean);
begin
  if Index < 0 then
    Error;
  if Index >= FSize then
    SetSize(Index + 1);
  if Value then
    FBits[Index shr 5] := FBits[Index shr 5] or (Cardinal(1) shl (Index and 31))
  else
    FBits[Index shr 5] := FBits[Index shr 5] and not (Cardinal(1) shl (Index and 31));
end;

function TBits.GetBit(Index: Integer): Boolean;
begin
  if (Index < 0) or (Index >= FSize) then
    Error;
  Result := FBits[Index shr 5] and (Cardinal(1) shl (Index and 31)) <> 0;
end;

function TBits.OpenBit: Integer;
begin
  for Result := 0 to FSize - 1 do
    if not GetBit(Result) then
      Exit;
  Result := FSize;
end;

{ TResourceStream }

constructor TResourceStream.Create(Instance: THandle; const ResName: string; ResType: PChar);
begin
  inherited Create;
  Initialize(Instance, PChar(ResName), ResType, False);
end;

constructor TResourceStream.CreateFromID(Instance: THandle; ResID: Integer; ResType: PChar);
begin
  inherited Create;
  Initialize(Instance, PChar(NativeUInt(ResID)), ResType, True);
end;

procedure TResourceStream.Initialize(Instance: THandle; Name, ResType: PChar; FromID: Boolean);

  procedure NotFound;
  begin
    if FromID then
      raise EResNotFound.CreateFmt(SResNotFound, [IntToStr(NativeUInt(Name))]);
    raise EResNotFound.CreateFmt(SResNotFound, [string(Name)]);
  end;

begin
  HResInfo := FindResource(Instance, Name, ResType);
  if HResInfo = 0 then
    NotFound;
  HGlobal := LoadResource(Instance, HResInfo);
  if HGlobal = 0 then
    NotFound;
  SetPointer(LockResource(HGlobal), SizeofResource(Instance, HResInfo));
end;

destructor TResourceStream.Destroy;
begin
  if HGlobal <> 0 then
    FreeResource(HGlobal);
  inherited Destroy;
end;

function TResourceStream.Write(const Buffer; Count: Longint): Longint;
begin
  raise EStreamError.Create(SCantWriteResourceStreamError);
end;

{ TStreamAdapter }

constructor TStreamAdapter.Create(Stream: TStream; Ownership: TStreamOwnership);
begin
  inherited Create;
  FStream := Stream;
  FOwnership := Ownership;
end;

destructor TStreamAdapter.Destroy;
begin
  if FOwnership = soOwned then
    FreeAndNil(FStream);
  inherited Destroy;
end;

function TStreamAdapter.Read(pv: Pointer; cb: FixedUInt; pcbRead: PFixedUInt): HResult;
var
  Count: Longint;
begin
  if pv = nil then
    Exit(STG_E_INVALIDPOINTER);
  Count := FStream.Read(PByte(pv)^, cb);
  if pcbRead <> nil then
    pcbRead^ := Count;
  Result := S_OK;
end;

function TStreamAdapter.Write(pv: Pointer; cb: FixedUInt; pcbWritten: PFixedUInt): HResult;
var
  Count: Longint;
begin
  if pv = nil then
    Exit(STG_E_INVALIDPOINTER);
  Count := FStream.Write(PByte(pv)^, cb);
  if pcbWritten <> nil then
    pcbWritten^ := Count;
  Result := S_OK;
end;

function TStreamAdapter.Seek(dlibMove: Largeint; dwOrigin: DWORD; out libNewPosition: LargeUInt): HResult;
var
  Position: Int64;
begin
  if dwOrigin > STREAM_SEEK_END then
    Exit(STG_E_INVALIDFUNCTION);
  Position := FStream.Seek(dlibMove, TSeekOrigin(dwOrigin));
  if @libNewPosition <> nil then
    libNewPosition := Position;
  Result := S_OK;
end;

function TStreamAdapter.SetSize(libNewSize: LargeUInt): HResult;
begin
  FStream.Size := libNewSize;
  if LargeUInt(FStream.Size) = libNewSize then
    Result := S_OK
  else
    Result := E_FAIL;
end;

function TStreamAdapter.CopyTo(stm: IStream; cb: LargeUInt; out cbRead: LargeUInt; out cbWritten: LargeUInt): HResult;
const
  MaxChunk = 65536;
var
  Buffer: TBytes;
  Chunk, Count: Integer;
  Written: FixedUInt;
  TotalRead, TotalWritten: LargeUInt;
begin
  Result := S_OK;
  TotalRead := 0;
  TotalWritten := 0;
  SetLength(Buffer, MaxChunk);
  while cb > 0 do
  begin
    if cb < MaxChunk then
      Chunk := cb
    else
      Chunk := MaxChunk;
    Count := FStream.Read(Buffer[0], Chunk);
    if Count = 0 then
      Break;
    Inc(TotalRead, Count);
    Written := 0;
    Result := stm.Write(@Buffer[0], Count, @Written);
    Inc(TotalWritten, Written);
    if (Result <> S_OK) or (Integer(Written) <> Count) then
      Break;
    Dec(cb, Count);
  end;
  if @cbRead <> nil then
    cbRead := TotalRead;
  if @cbWritten <> nil then
    cbWritten := TotalWritten;
end;

function TStreamAdapter.Commit(grfCommitFlags: DWORD): HResult;
begin
  Result := S_OK;
end;

function TStreamAdapter.Revert: HResult;
begin
  Result := STG_E_REVERTED;
end;

function TStreamAdapter.LockRegion(libOffset: LargeUInt; cb: LargeUInt; dwLockType: DWORD): HResult;
begin
  Result := STG_E_INVALIDFUNCTION;
end;

function TStreamAdapter.UnlockRegion(libOffset: LargeUInt; cb: LargeUInt; dwLockType: DWORD): HResult;
begin
  Result := STG_E_INVALIDFUNCTION;
end;

function TStreamAdapter.Stat(out statstg: TStatStg; grfStatFlag: DWORD): HResult;
begin
  if @statstg = nil then
    Exit(STG_E_INVALIDPOINTER);
  FillChar(statstg, SizeOf(statstg), 0);
  statstg.dwType := STGTY_STREAM;
  statstg.cbSize := FStream.Size;
  statstg.grfLocksSupported := LOCK_WRITE;
  Result := S_OK;
end;

function TStreamAdapter.Clone(out stm: IStream): HResult;
begin
  stm := nil;
  Result := E_NOTIMPL;
end;

{ Integers' identifiers }

type
  _TIntConsts = record
    IntegerType: Pointer;
    IdentToInt: TIdentToInt;
    IntToIdent: TIntToIdent;
  end;

var
  IntConsts: TArray<_TIntConsts>;

function IdentToInt(const Ident: string; var Int: Integer; const Map: array of TIdentMapEntry): Boolean;
var
  I: Integer;
begin
  for I := Low(Map) to High(Map) do
    if SameText(Map[I].Name, Ident) then
    begin
      Int := Map[I].Value;
      Exit(True);
    end;
  Result := False;
end;

function IntToIdent(Int: Integer; var Ident: string; const Map: array of TIdentMapEntry): Boolean;
var
  I: Integer;
begin
  for I := Low(Map) to High(Map) do
    if Map[I].Value = Int then
    begin
      Ident := Map[I].Name;
      Exit(True);
    end;
  Result := False;
end;

procedure RegisterIntegerConsts(AIntegerType: Pointer; AIdentToInt: TIdentToInt; AIntToIdent: TIntToIdent);
var
  Count: Integer;
begin
  Count := Length(IntConsts);
  SetLength(IntConsts, Count + 1);
  IntConsts[Count].IntegerType := AIntegerType;
  IntConsts[Count].IdentToInt := AIdentToInt;
  IntConsts[Count].IntToIdent := AIntToIdent;
end;

{ Every registration of the type with both functions removed, as Delphi's (TO-DO-PAS "Native Pascal:
  UnregisterIntegerConsts Removes Every Registration"); the others kept in their order. }
procedure UnregisterIntegerConsts(AIntegerType: Pointer; AIdentToInt: TIdentToInt; AIntToIdent: TIntToIdent);
var
  I, Kept: Integer;
  Entry: _TIntConsts;
begin
  Kept := 0;
  for I := 0 to High(IntConsts) do
  begin
    Entry := IntConsts[I];
    if (Entry.IntegerType <> AIntegerType) or (@Entry.IdentToInt <> @AIdentToInt) or
      (@Entry.IntToIdent <> @AIntToIdent) then
    begin
      IntConsts[Kept] := Entry;
      Inc(Kept);
    end;
  end;
  SetLength(IntConsts, Kept);
end;

function FindIntToIdent(AIntegerType: Pointer): TIntToIdent;
var
  I: Integer;
begin
  for I := High(IntConsts) downto 0 do
    if IntConsts[I].IntegerType = AIntegerType then
    begin
      Result := IntConsts[I].IntToIdent;
      Exit;
    end;
  Result := nil;
end;

function FindIdentToInt(AIntegerType: Pointer): TIdentToInt;
var
  I: Integer;
begin
  for I := High(IntConsts) downto 0 do
    if IntConsts[I].IntegerType = AIntegerType then
    begin
      Result := IntConsts[I].IdentToInt;
      Exit;
    end;
  Result := nil;
end;

function InvalidPoint(X, Y: Integer): Boolean;
begin
  Result := (X = -1) and (Y = -1);
end;

function InvalidPoint(const At: TPoint): Boolean;
begin
  Result := InvalidPoint(At.X, At.Y);
end;

function InvalidPoint(const At: TSmallPoint): Boolean;
begin
  Result := InvalidPoint(At.x, At.y);
end;

function Point(AX, AY: Integer): TPoint;
begin
  Result := System.Types.Point(AX, AY);
end;

function SmallPoint(AX, AY: SmallInt): TSmallPoint;
begin
  Result.x := AX;
  Result.y := AY;
end;

function PointsEqual(const P1, P2: TPoint): Boolean;
begin
  Result := (P1.X = P2.X) and (P1.Y = P2.Y);
end;

function PointsEqual(const P1, P2: TSmallPoint): Boolean;
begin
  Result := (P1.x = P2.x) and (P1.y = P2.y);
end;

function Rect(ALeft, ATop, ARight, ABottom: Integer): TRect;
begin
  Result := System.Types.Rect(ALeft, ATop, ARight, ABottom);
end;

function Rect(const ATopLeft, ABottomRight: TPoint): TRect;
begin
  Result := System.Types.Rect(ATopLeft.X, ATopLeft.Y, ABottomRight.X, ABottomRight.Y);
end;

function Bounds(ALeft, ATop, AWidth, AHeight: Integer): TRect;
begin
  Result := System.Types.Rect(ALeft, ATop, ALeft + AWidth, ATop + AHeight);
end;

{ Collections and actions (TO-DO-PAS "System.Classes for the VCL: Collections and Actions") }

const
  SInvalidProperty = 'Invalid property value';
  SClassNotFound = 'Class %s not found';
  SDuplicateClass = 'A class named %s already exists';
  SUnknownGroup = '%s not in a class registration group';

{ TCollectionItem }

constructor TCollectionItem.Create(Collection: TCollection);
begin
  inherited Create;
  SetCollection(Collection);
end;

destructor TCollectionItem.Destroy;
begin
  if FCollection <> nil then
    Release;
  inherited Destroy;
end;

procedure TCollectionItem.Release;
begin
  if FCollection <> nil then
    FCollection.RemoveItem(Self);
end;

procedure TCollectionItem.Changed(AllItems: Boolean);
begin
  if (FCollection <> nil) and (FCollection.FUpdateCount = 0) then
    if AllItems then
      FCollection.Update(nil)
    else
      FCollection.Update(Self);
end;

function TCollectionItem.GetIndex: Integer;
begin
  if FCollection <> nil then
    Result := FCollection.FItems.IndexOf(Self)
  else
    Result := -1;
end;

function TCollectionItem.GetDisplayName: string;
begin
  Result := ClassName;
end;

function TCollectionItem.GetNamePath: string;
begin
  if FCollection <> nil then
    Result := Format('%s[%d]', [FCollection.GetNamePath, Index])
  else
    Result := ClassName;
end;

function TCollectionItem.GetOwner: TPersistent;
begin
  Result := FCollection;
end;

procedure TCollectionItem.SetCollection(Value: TCollection);
begin
  if FCollection = Value then
    Exit;
  if FCollection <> nil then
    FCollection.RemoveItem(Self);
  if Value <> nil then
    Value.InsertItem(Self);
end;

procedure TCollectionItem.SetDisplayName(const Value: string);
begin
  Changed(False);
end;

procedure TCollectionItem.SetIndex(Value: Integer);
var
  Current: Integer;
begin
  Current := GetIndex;
  if (Current >= 0) and (Current <> Value) then
  begin
    FCollection.FItems.Move(Current, Value);
    Changed(True);
  end;
end;

{ TCollectionEnumerator }

constructor TCollectionEnumerator.Create(ACollection: TCollection);
begin
  inherited Create;
  FIndex := -1;
  FCollection := ACollection;
end;

function TCollectionEnumerator.GetCurrent: TCollectionItem;
begin
  Result := FCollection.Items[FIndex];
end;

function TCollectionEnumerator.MoveNext: Boolean;
begin
  Result := FIndex < FCollection.Count - 1;
  if Result then
    Inc(FIndex);
end;

{ TCollection }

constructor TCollection.Create(ItemClass: TCollectionItemClass);
begin
  inherited Create;
  FItemClass := ItemClass;
  FItems := TList<TCollectionItem>.Create;
end;

destructor TCollection.Destroy;
begin
  FUpdateCount := 1;
  if FItems <> nil then
    Clear;
  FItems.Free;
  inherited Destroy;
end;

function TCollection.Add: TCollectionItem;
begin
  Result := FItemClass.Create(Self);
  Added(Result);
end;

procedure TCollection.Added(var Item: TCollectionItem);
begin
end;

procedure TCollection.Deleting(Item: TCollectionItem);
begin
end;

procedure TCollection.Assign(Source: TPersistent);
var
  I: Integer;
begin
  if not (Source is TCollection) then
  begin
    inherited Assign(Source);
    Exit;
  end;
  BeginUpdate;
  try
    while FItems.Count > 0 do
      FItems.Last.Free;
    for I := 0 to TCollection(Source).FItems.Count - 1 do
      Add.Assign(TCollection(Source).FItems[I]);
  finally
    EndUpdate;
  end;
end;

procedure TCollection.BeginUpdate;
begin
  Inc(FUpdateCount);
end;

procedure TCollection.EndUpdate;
begin
  Dec(FUpdateCount);
  Changed;
end;

procedure TCollection.Changed;
begin
  if FUpdateCount = 0 then
    Update(nil);
end;

procedure TCollection.Clear;
begin
  if FItems.Count = 0 then
    Exit;
  BeginUpdate;
  try
    while FItems.Count > 0 do
      FItems.Last.Free;
  finally
    EndUpdate;
  end;
end;

procedure TCollection.ClearAndResetID;
begin
  Clear;
  FNextID := 0;
end;

procedure TCollection.ResetID;
var
  I: Integer;
begin
  for I := 0 to FItems.Count - 1 do
    FItems[I].FID := I;
  FNextID := FItems.Count;
end;

procedure TCollection.Delete(Index: Integer);
begin
  Notify(FItems[Index], cnDeleting);
  FItems[Index].Free;
end;

function TCollection.FindItemID(ID: Integer): TCollectionItem;
var
  I: Integer;
begin
  for I := 0 to FItems.Count - 1 do
  begin
    Result := FItems[I];
    if Result.FID = ID then
      Exit;
  end;
  Result := nil;
end;

function TCollection.GetAttrCount: Integer;
begin
  Result := 0;
end;

function TCollection.GetAttr(Index: Integer): string;
begin
  Result := '';
end;

function TCollection.GetItemAttr(Index, ItemIndex: Integer): string;
begin
  Result := Items[ItemIndex].DisplayName;
end;

function TCollection.GetCapacity: Integer;
begin
  Result := FItems.Capacity;
end;

procedure TCollection.SetCapacity(Value: Integer);
begin
  if Value <> FItems.Capacity then
    FItems.Capacity := Value;
end;

function TCollection.GetCount: Integer;
begin
  Result := FItems.Count;
end;

function TCollection.GetIsEmpty: Boolean;
begin
  Result := FItems.Count = 0;
end;

function TCollection.GetEnumerator: TCollectionEnumerator;
begin
  Result := TCollectionEnumerator.Create(Self);
end;

function TCollection.GetItem(Index: Integer): TCollectionItem;
begin
  Result := FItems[Index];
end;

procedure TCollection.SetItem(Index: Integer; Value: TCollectionItem);
begin
  FItems[Index].Assign(Value);
end;

function TCollection.GetNamePath: string;
var
  OwnerPath, Prop: string;
begin
  Result := ClassName;
  if GetOwner = nil then
    Exit;
  OwnerPath := GetOwner.GetNamePath;
  if OwnerPath = '' then
    Exit;
  Prop := PropName;
  if Prop = '' then
    Exit;
  Result := OwnerPath + '.' + Prop;
end;

{ The owner's published property of a class that holds this collection, found once. }
function TCollection.GetPropName: string;
var
  Owner: TPersistent;
  Props: PPropList;
  Count, I: Integer;
begin
  Result := FPropName;
  Owner := GetOwner;
  if (Result <> '') or (Owner = nil) or (Owner.ClassInfo = nil) then
    Exit;
  Count := GetPropList(Owner, Props);
  try
    for I := 0 to Count - 1 do
      if (Props^[I]^.PropType^.Kind = tkClass) and (GetObjectProp(Owner, Props^[I]) = Self) then
        FPropName := string(Props^[I]^.Name);
  finally
    if Count > 0 then
      FreeMem(Props);
  end;
  Result := FPropName;
end;

function TCollection.Insert(Index: Integer): TCollectionItem;
begin
  Result := Add;
  Result.Index := Index;
end;

procedure TCollection.InsertItem(Item: TCollectionItem);
begin
  if not (Item is FItemClass) then
    TList.Error(SInvalidProperty, 0);
  FItems.Add(Item);
  Item.FCollection := Self;
  Item.FID := FNextID;
  Inc(FNextID);
  SetItemName(Item);
  Notify(Item, cnAdded);
  Changed;
end;

procedure TCollection.RemoveItem(Item: TCollectionItem);
begin
  Notify(Item, cnExtracting);
  if Item = FItems.Last then
    FItems.Delete(FItems.Count - 1)
  else
    FItems.Remove(Item);
  Item.FCollection := nil;
  Changed;
end;

procedure TCollection.Notify(Item: TCollectionItem; Action: TCollectionNotification);
begin
  case Action of
    cnAdded:
      Added(Item);
    cnDeleting:
      Deleting(Item);
  end;
end;

function TCollection.Owner: TPersistent;
begin
  Result := GetOwner;
end;

procedure TCollection.SetItemName(Item: TCollectionItem);
begin
end;

procedure TCollection.Sort(const AComparer: IComparer<TCollectionItem>);
begin
  BeginUpdate;
  try
    FItems.Sort(AComparer);
  finally
    EndUpdate;
  end;
end;

procedure TCollection.Update(Item: TCollectionItem);
begin
end;

{ TOwnedCollection }

constructor TOwnedCollection.Create(AOwner: TPersistent; ItemClass: TCollectionItemClass);
begin
  FOwner := AOwner;
  inherited Create(ItemClass);
end;

function TOwnedCollection.GetOwner: TPersistent;
begin
  Result := FOwner;
end;

{ Classes registered by name: groups of classes, each of the classes whose descendants it holds (its first the one it was
  started for), with the classes registered in it by name and their aliases. }

type
  _TClassGroup = class
    GroupClasses: TArray<TPersistentClass>;
    Names: TArray<string>;
    Classes: TArray<TPersistentClass>;
    Active: Boolean;
    constructor Create(AClass: TPersistentClass);
    function BestClass(AClass: TPersistentClass): TPersistentClass;
    function InGroup(AClass: TPersistentClass): Boolean;
    function Find(const AName: string): TPersistentClass;
    function Registered(AClass: TPersistentClass): Boolean;
    procedure Add(const AName: string; AClass: TPersistentClass);
    procedure RegisterClass(AClass: TPersistentClass);
    procedure Remove(Index: Integer);
  end;

var
  ClassGroups: TArray<_TClassGroup>;
  ActiveGroupClass: TPersistentClass;
  ClassGroupsLock: TObject;
  GlobalComponentFinders: TArray<TFindGlobalComponent>;

constructor _TClassGroup.Create(AClass: TPersistentClass);
begin
  inherited Create;
  SetLength(GroupClasses, 1);
  GroupClasses[0] := AClass;
end;

{ The group's class nearest to AClass among its ancestors, nil where none is. }
function _TClassGroup.BestClass(AClass: TPersistentClass): TPersistentClass;
var
  I: Integer;
begin
  Result := nil;
  for I := 0 to High(GroupClasses) do
    if AClass.InheritsFrom(GroupClasses[I]) and ((Result = nil) or GroupClasses[I].InheritsFrom(Result)) then
      Result := GroupClasses[I];
end;

function _TClassGroup.InGroup(AClass: TPersistentClass): Boolean;
begin
  Result := BestClass(AClass) <> nil;
end;

{ A class by its name or an alias, the names compared but for case. }
function _TClassGroup.Find(const AName: string): TPersistentClass;
var
  I: Integer;
begin
  for I := 0 to High(Names) do
    if SameText(Names[I], AName) then
      Exit(Classes[I]);
  Result := nil;
end;

function _TClassGroup.Registered(AClass: TPersistentClass): Boolean;
var
  I: Integer;
begin
  for I := 0 to High(Classes) do
    if (Classes[I] = AClass) and SameText(Names[I], AClass.ClassName) then
      Exit(True);
  Result := False;
end;

procedure _TClassGroup.Add(const AName: string; AClass: TPersistentClass);
begin
  Names := Names + [AName];
  Classes := Classes + [AClass];
end;

procedure _TClassGroup.RegisterClass(AClass: TPersistentClass);
var
  Found: TPersistentClass;
begin
  Found := Find(AClass.ClassName);
  if Found = nil then
    Add(AClass.ClassName, AClass)
  else if Found <> AClass then
    raise EFilerError.CreateFmt(SDuplicateClass, [AClass.ClassName]);
end;

procedure _TClassGroup.Remove(Index: Integer);
var
  I: Integer;
begin
  for I := Index to High(Names) - 1 do
  begin
    Names[I] := Names[I + 1];
    Classes[I] := Classes[I + 1];
  end;
  SetLength(Names, Length(Names) - 1);
  SetLength(Classes, Length(Classes) - 1);
end;

{ The groups, TPersistent's made active the first time they are asked for; the caller holds the lock. }
function Groups: TArray<_TClassGroup>;
var
  First: _TClassGroup;
begin
  if ClassGroups = nil then
  begin
    First := _TClassGroup.Create(TPersistent);
    First.Active := True;
    ClassGroups := [First];
  end;
  Result := ClassGroups;
end;

{ The group whose class is AClass's nearest ancestor, the later of two of one class. }
function FindGroup(AClass: TPersistentClass): _TClassGroup;
var
  Group: _TClassGroup;
  Best, Current: TPersistentClass;
begin
  Result := nil;
  Best := nil;
  for Group in Groups do
  begin
    Current := Group.BestClass(AClass);
    if (Current <> nil) and ((Best = nil) or Current.InheritsFrom(Best)) then
    begin
      Result := Group;
      Best := Current;
    end;
  end;
end;

function AnyRegistered(AClass: TPersistentClass): Boolean;
var
  Group: _TClassGroup;
begin
  for Group in Groups do
    if Group.Registered(AClass) then
      Exit(True);
  Result := False;
end;

procedure RegisterClass(AClass: TPersistentClass);
var
  Group: _TClassGroup;
begin
  TMonitor.Enter(ClassGroupsLock);
  try
    while not AnyRegistered(AClass) do
    begin
      Group := FindGroup(AClass);
      if Group <> nil then
        Group.RegisterClass(AClass);
      if AClass = TPersistent then
        Break;
      AClass := TPersistentClass(AClass.ClassParent);
    end;
  finally
    TMonitor.Exit(ClassGroupsLock);
  end;
end;

procedure RegisterClasses(const AClasses: array of TPersistentClass);
var
  I: Integer;
begin
  for I := Low(AClasses) to High(AClasses) do
    RegisterClass(AClasses[I]);
end;

procedure RegisterClassAlias(AClass: TPersistentClass; const Alias: string);
var
  Group: _TClassGroup;
begin
  TMonitor.Enter(ClassGroupsLock);
  try
    Group := FindGroup(AClass);
    if Group <> nil then
    begin
      Group.RegisterClass(AClass);
      Group.Add(Alias, AClass);
    end;
  finally
    TMonitor.Exit(ClassGroupsLock);
  end;
end;

procedure UnRegisterClass(AClass: TPersistentClass);
var
  Group: _TClassGroup;
  I: Integer;
begin
  TMonitor.Enter(ClassGroupsLock);
  try
    for Group in Groups do
      for I := High(Group.Classes) downto 0 do
        if Group.Classes[I] = AClass then
          Group.Remove(I);
  finally
    TMonitor.Exit(ClassGroupsLock);
  end;
end;

procedure UnRegisterClasses(const AClasses: array of TPersistentClass);
var
  I: Integer;
begin
  for I := Low(AClasses) to High(AClasses) do
    UnRegisterClass(AClasses[I]);
end;

function GetClass(const AClassName: string): TPersistentClass;
var
  Group: _TClassGroup;
begin
  Result := nil;
  TMonitor.Enter(ClassGroupsLock);
  try
    for Group in Groups do
      if Group.Active then
      begin
        Result := Group.Find(AClassName);
        if Result <> nil then
          Exit;
      end;
  finally
    TMonitor.Exit(ClassGroupsLock);
  end;
end;

function FindClass(const ClassName: string): TPersistentClass;
begin
  Result := GetClass(ClassName);
  if Result = nil then
    raise EClassNotFound.CreateFmt(SClassNotFound, [ClassName]);
end;

procedure StartClassGroup(AClass: TPersistentClass);
var
  Group: _TClassGroup;
  I: Integer;
begin
  TMonitor.Enter(ClassGroupsLock);
  try
    for Group in Groups do
      for I := 0 to High(Group.GroupClasses) do
        if Group.GroupClasses[I] = AClass then
          Exit;
    ClassGroups := ClassGroups + [_TClassGroup.Create(AClass)];
  finally
    TMonitor.Exit(ClassGroupsLock);
  end;
end;

{ AClass's descendants put in AClassGroup's group, those registered in another group moved to it where it is now theirs. }
procedure GroupDescendentsWith(AClass, AClassGroup: TPersistentClass);
var
  Target, Group: _TClassGroup;
  I: Integer;
begin
  TMonitor.Enter(ClassGroupsLock);
  try
    Target := FindGroup(AClassGroup);
    if Target = nil then
      raise EFilerError.CreateFmt(SUnknownGroup, [AClassGroup.ClassName]);
    Target.GroupClasses := Target.GroupClasses + [AClass];
    for Group in Groups do
      if Group <> Target then
        for I := High(Group.Classes) downto 0 do
          if Group.Classes[I].InheritsFrom(AClass) and (FindGroup(Group.Classes[I]) = Target) then
          begin
            Target.RegisterClass(Group.Classes[I]);
            Group.Remove(I);
          end;
  finally
    TMonitor.Exit(ClassGroupsLock);
  end;
end;

function ActivateClassGroup(AClass: TPersistentClass): TPersistentClass;
var
  Group: _TClassGroup;
begin
  TMonitor.Enter(ClassGroupsLock);
  try
    Result := ActiveGroupClass;
    if ActiveGroupClass <> AClass then
    begin
      ActiveGroupClass := AClass;
      for Group in Groups do
        Group.Active := Group.InGroup(AClass);
    end;
  finally
    TMonitor.Exit(ClassGroupsLock);
  end;
end;

function ActiveClassGroup: TPersistentClass;
begin
  Result := ActiveGroupClass;
end;

function ClassGroupOf(AClass: TPersistentClass): TPersistentClass;
var
  Group: _TClassGroup;
begin
  TMonitor.Enter(ClassGroupsLock);
  try
    Group := FindGroup(AClass);
    if Group <> nil then
      Result := Group.GroupClasses[0]
    else
      Result := nil;
  finally
    TMonitor.Exit(ClassGroupsLock);
  end;
end;

function ClassGroupOf(Instance: TPersistent): TPersistentClass;
begin
  Result := nil;
  while Instance <> nil do
  begin
    Result := ClassGroupOf(TPersistentClass(Instance.ClassType));
    if Result <> nil then
      Exit;
    Instance := Instance.GetOwner;
  end;
end;

{ Components found by name for the whole program }

procedure RegisterFindGlobalComponentProc(AFindGlobalComponent: TFindGlobalComponent);
begin
  GlobalComponentFinders := GlobalComponentFinders + [AFindGlobalComponent];
end;

procedure UnregisterFindGlobalComponentProc(AFindGlobalComponent: TFindGlobalComponent);
var
  I, J: Integer;
begin
  for I := 0 to High(GlobalComponentFinders) do
    if @GlobalComponentFinders[I] = @AFindGlobalComponent then
    begin
      for J := I to High(GlobalComponentFinders) - 1 do
        GlobalComponentFinders[J] := GlobalComponentFinders[J + 1];
      SetLength(GlobalComponentFinders, Length(GlobalComponentFinders) - 1);
      Exit;
    end;
end;

function FindGlobalComponent(const Name: string): TComponent;
var
  I: Integer;
begin
  for I := 0 to High(GlobalComponentFinders) do
  begin
    Result := GlobalComponentFinders[I](Name);
    if Result <> nil then
      Exit;
  end;
  Result := nil;
end;

{ Hexadecimal digits }

const
  HexDigits: array[0..15] of Char = '0123456789ABCDEF';

procedure BinToHex(Buffer: Pointer; Text: PWideChar; BufSize: Integer);
var
  I: Integer;
begin
  for I := 0 to BufSize - 1 do
  begin
    Text[0] := HexDigits[PByte(Buffer)[I] shr 4];
    Text[1] := HexDigits[PByte(Buffer)[I] and 15];
    Inc(Text, 2);
  end;
end;

procedure BinToHex(Buffer: PAnsiChar; Text: PAnsiChar; BufSize: Integer);
var
  I: Integer;
begin
  for I := 0 to BufSize - 1 do
  begin
    Text[0] := AnsiChar(HexDigits[Byte(Buffer[I]) shr 4]);
    Text[1] := AnsiChar(HexDigits[Byte(Buffer[I]) and 15]);
    Inc(Text, 2);
  end;
end;

{ A hexadecimal digit's value, -1 for any other character. }
function HexValue(C: WideChar): Integer;
begin
  case C of
    '0'..'9': Result := Ord(C) - Ord('0');
    'A'..'F': Result := Ord(C) - Ord('A') + 10;
    'a'..'f': Result := Ord(C) - Ord('a') + 10;
  else
    Result := -1;
  end;
end;

function HexToBin(Text: PWideChar; Buffer: Pointer; BufSize: Integer): Integer;
var
  High, Low: Integer;
begin
  Result := 0;
  while Result < BufSize do
  begin
    High := HexValue(Text[0]);
    if High < 0 then
      Break;
    Low := HexValue(Text[1]);
    if Low < 0 then
      Break;
    PByte(Buffer)[Result] := High shl 4 or Low;
    Inc(Text, 2);
    Inc(Result);
  end;
end;

function HexToBin(Text: PAnsiChar; Buffer: PAnsiChar; BufSize: Integer): Integer;
var
  High, Low: Integer;
begin
  Result := 0;
  while Result < BufSize do
  begin
    High := HexValue(WideChar(Text[0]));
    if High < 0 then
      Break;
    Low := HexValue(WideChar(Text[1]));
    if Low < 0 then
      Break;
    Buffer[Result] := AnsiChar(High shl 4 or Low);
    Inc(Text, 2);
    Inc(Result);
  end;
end;

{ The streaming of components (TO-DO-PAS "System.Classes for the VCL: The Streaming of Components"). }

const
  { 'TPF0', the first four bytes of a stream of components. }
  FilerSignature: UInt32 = $30465054;

{ A Double as an 80-bit extended real, which holds it exactly, and back, rounded to the nearest (ties to even), as
  Delphi's Win64 TExtended80Rec converts them. }
function DoubleToExtended80(const Value: Double): TExtended80Rec;
var
  Bits, Fraction: UInt64;
  Exponent, Sign, Top: Integer;
begin
  Bits := PUInt64(@Value)^;
  Sign := Integer(Bits shr 63) shl 15;
  Exponent := Integer((Bits shr 52) and $7FF);
  Fraction := Bits and $FFFFFFFFFFFFF;
  if (Exponent = 0) and (Fraction = 0) then
  begin
    Result.Frac := 0;
    Result.Exp := Sign;
  end
  else if Exponent = $7FF then
  begin
    Result.Frac := UInt64($8000000000000000) or (Fraction shl 11);
    Result.Exp := Sign or $7FFF;
  end
  else if Exponent = 0 then
  begin
    { A denormal: its highest bit the extended's integer bit. }
    Top := 51;
    while Fraction and (UInt64(1) shl Top) = 0 do
      Dec(Top);
    Result.Frac := Fraction shl (63 - Top);
    Result.Exp := Sign or (Top - 1074 + 16383);
  end
  else
  begin
    Result.Frac := UInt64($8000000000000000) or (Fraction shl 11);
    Result.Exp := Sign or (Exponent - 1023 + 16383);
  end;
end;

function Extended80ToDouble(const Value: TExtended80Rec): Double;
var
  Bits, Mantissa, Rest, Half: UInt64;
  Exponent, Shift: Integer;
  Sign: UInt64;
begin
  Sign := UInt64(Value.Exp shr 15) shl 63;
  Exponent := Value.Exp and $7FFF;
  Mantissa := Value.Frac;
  if Exponent = $7FFF then
  begin
    if Mantissa shl 1 = 0 then
      Bits := Sign or (UInt64($7FF) shl 52)
    else
      Bits := Sign or (UInt64($7FF) shl 52) or (UInt64(1) shl 51) or ((Mantissa shl 1) shr 12);
  end
  else if Mantissa = 0 then
    Bits := Sign
  else
  begin
    { Normalized: the integer bit set. }
    while Mantissa and UInt64($8000000000000000) = 0 do
    begin
      Mantissa := Mantissa shl 1;
      Dec(Exponent);
    end;
    Exponent := Exponent - 16383 + 1023;
    if Exponent >= $7FF then
      Bits := Sign or (UInt64($7FF) shl 52)
    else
    begin
      { 11 bits dropped for a normal Double, more for a denormal one. }
      Shift := 11;
      if Exponent <= 0 then
      begin
        Shift := 12 - Exponent;
        Exponent := 0;
      end;
      if Shift > 64 then
        Bits := Sign
      else
      begin
        if Shift = 64 then
        begin
          Rest := Mantissa;
          Mantissa := 0;
        end
        else
        begin
          Rest := Mantissa and ((UInt64(1) shl Shift) - 1);
          Mantissa := Mantissa shr Shift;
        end;
        Half := UInt64(1) shl (Shift - 1);
        if (Rest > Half) or ((Rest = Half) and (Mantissa and 1 <> 0)) then
          Inc(Mantissa);
        { The integer bit of a normal Double is implied; a carry into bit 53 is the next exponent. }
        if Exponent = 0 then
          Bits := Sign or Mantissa
        else
        begin
          if Mantissa shr 53 <> 0 then
          begin
            Mantissa := Mantissa shr 1;
            Inc(Exponent);
          end;
          if Exponent >= $7FF then
            Bits := Sign or (UInt64($7FF) shl 52)
          else
            Bits := Sign or (UInt64(Exponent) shl 52) or (Mantissa and $FFFFFFFFFFFFF);
        end;
      end;
    end;
  end;
  Result := PDouble(@Bits)^;
end;

{ A reference to a component by its name, set once the component is read: the instance's property, the root it was
  read in, the name of the root it names (another one's, 'Form2' of 'Form2.Button1') and the component's name. }
type
  TPropFixup = class
  public
    FInstance: TPersistent;
    FInstanceRoot: TComponent;
    FPropInfo: PPropInfo;
    FRootName: string;
    FName: string;
    constructor Create(Instance: TPersistent; InstanceRoot: TComponent; PropInfo: PPropInfo; const RootName, Name: string);
    function MakeGlobalReference: Boolean;
    procedure ResolveReference(Reference: Pointer);
  end;

var
  { The references to other roots' components that wait for those roots (GlobalFixupReferences). }
  GlobalFixupList: TThreadList;

threadvar
  { The components read between BeginGlobalLoading and EndGlobalLoading, told Loaded at the end: each thread's own. }
  GlobalLoadedList: TList<TComponent>;

constructor TPropFixup.Create(Instance: TPersistent; InstanceRoot: TComponent; PropInfo: PPropInfo; const RootName,
  Name: string);
begin
  inherited Create;
  FInstance := Instance;
  FInstanceRoot := InstanceRoot;
  FPropInfo := PropInfo;
  FRootName := RootName;
  FName := Name;
end;

{ A name of another root's component ('Form2.Button1'): its root's name apart, True; False for a name without a dot. }
function TPropFixup.MakeGlobalReference: Boolean;
var
  Dot: Integer;
begin
  Dot := Pos('.', FName);
  Result := Dot > 0;
  if Result then
  begin
    FRootName := Copy(FName, 1, Dot - 1);
    Delete(FName, 1, Dot);
  end;
end;

procedure TPropFixup.ResolveReference(Reference: Pointer);
begin
  SetOrdProp(FInstance, FPropInfo, NativeInt(Reference));
end;

procedure ReadErrorText(const Message: string);
begin
  raise EReadError.Create(Message);
end;

{ A component by its path of names from Root ('Panel1.Button1'), each owned by the one before it; 'Owner' the one
  before it where none has that name. }
function FindNestedComponent(const Root: TComponent; const NamePath: string): TComponent;
var
  Current: TComponent;
  Name: string;
  Start, Stop: Integer;
begin
  Result := nil;
  if (NamePath = '') or (Root = nil) then
    Exit;
  Current := Root;
  Start := 1;
  while True do
  begin
    Stop := Start;
    while (Stop <= Length(NamePath)) and (NamePath[Stop] <> '.') and (NamePath[Stop] <> '-') do
      Inc(Stop);
    Name := Copy(NamePath, Start, Stop - Start);
    Result := Current.FindComponent(Name);
    if (Result = nil) and SameText(Name, 'Owner') then
      Result := Current;
    if (Result = nil) or (Stop > Length(NamePath)) then
      Exit;
    { '.', or '->' of a component's reference. }
    Start := Stop + 1;
    if (Start <= Length(NamePath)) and (NamePath[Start] = '>') then
      Inc(Start);
    Current := Result;
  end;
end;

const
  SInvalidPropertyPath = 'Invalid property path';
  SInvalidPropertyElement = 'Invalid property element: %s';
  SPropertyException = 'Error reading %s%s%s: %s';
  SUnknownProperty = 'Property %s does not exist';
  SReadOnlyProperty = 'Property is read-only';
  SAncestorNotFound = 'Ancestor for ''%s'' not found';
  { A Windows resource's type of data the program defines (RT_RCDATA), where a form's .dfm is. }
  ResourceTypeRCData = 10;
  { USER_DEFAULT_SCREEN_DPI, a data module's PixelsPerInch that is not written. }
  DefaultPixelsPerInch = 96;

{ The global fixups: those of another root's components, kept until that root is read. }

{ Removes the global fixups of the same instance's property: the last one read counts. }
procedure RemoveGlobalFixup(const Fixup: TPropFixup);
var
  List: TList;
  I: Integer;
begin
  List := GlobalFixupList.LockList;
  try
    for I := List.Count - 1 downto 0 do
      if (TPropFixup(List[I]).FInstance = Fixup.FInstance) and (TPropFixup(List[I]).FPropInfo = Fixup.FPropInfo) then
      begin
        TPropFixup(List[I]).Free;
        List.Delete(I);
      end;
  finally
    GlobalFixupList.UnlockList;
  end;
end;

{ Each global fixup whose root is now a global component that is not being read set to the component it names; one
  whose root is none kept while its property is nil, dropped otherwise. }
procedure GlobalFixupReferences;
var
  List: TList;
  Fixup: TPropFixup;
  Root: TComponent;
  I: Integer;
  Keep: Boolean;
begin
  if GlobalFixupList = nil then
    Exit;
  GlobalNameSpace.BeginWrite;
  try
    List := GlobalFixupList.LockList;
    try
      I := 0;
      while I < List.Count do
      begin
        Fixup := TPropFixup(List[I]);
        Root := FindGlobalComponent(Fixup.FRootName);
        if Root <> nil then
          Keep := csReading in Root.ComponentState
        else
          Keep := GetOrdProp(Fixup.FInstance, Fixup.FPropInfo) = 0;
        if Keep then
        begin
          Inc(I);
          Continue;
        end;
        if Root <> nil then
          Fixup.ResolveReference(FindNestedComponent(Root, Fixup.FName));
        List.Delete(I);
        Fixup.Free;
      end;
    finally
      GlobalFixupList.UnlockList;
    end;
  finally
    GlobalNameSpace.EndWrite;
  end;
end;

procedure RemoveFixupReferences(const Root: TComponent; const RootName: string);
var
  List: TList;
  I: Integer;
begin
  if GlobalFixupList = nil then
    Exit;
  List := GlobalFixupList.LockList;
  try
    for I := List.Count - 1 downto 0 do
      if ((Root = nil) or (TPropFixup(List[I]).FInstanceRoot = Root))
        and ((RootName = '') or SameText(RootName, TPropFixup(List[I]).FRootName)) then
      begin
        TPropFixup(List[I]).Free;
        List.Delete(I);
      end;
  finally
    GlobalFixupList.UnlockList;
  end;
end;

procedure RemoveFixups(const Instance: TPersistent);
var
  List: TList;
  I: Integer;
begin
  if GlobalFixupList = nil then
    Exit;
  List := GlobalFixupList.LockList;
  try
    for I := List.Count - 1 downto 0 do
      if TPropFixup(List[I]).FInstance = Instance then
      begin
        TPropFixup(List[I]).Free;
        List.Delete(I);
      end;
  finally
    GlobalFixupList.UnlockList;
  end;
end;

{ Whether Names has Name, whatever its letters' case. }
function HasName(const Names: TStrings; const Name: string): Boolean;
var
  I: Integer;
begin
  for I := 0 to Names.Count - 1 do
    if SameText(Names[I], Name) then
      Exit(True);
  Result := False;
end;

procedure GetFixupReferenceNames(const Root: TComponent; const Names: TStrings);
var
  List: TList;
  I: Integer;
begin
  List := GlobalFixupList.LockList;
  try
    for I := 0 to List.Count - 1 do
      if ((Root = nil) or (TPropFixup(List[I]).FInstanceRoot = Root)) and not HasName(Names, TPropFixup(List[I]).FRootName) then
        Names.Add(TPropFixup(List[I]).FRootName);
  finally
    GlobalFixupList.UnlockList;
  end;
end;

procedure GetFixupInstanceNames(const Root: TComponent; const ReferenceRootName: string; Names: TStrings);
var
  List: TList;
  I: Integer;
begin
  List := GlobalFixupList.LockList;
  try
    for I := 0 to List.Count - 1 do
      if (TPropFixup(List[I]).FInstanceRoot = Root) and SameText(ReferenceRootName, TPropFixup(List[I]).FRootName)
        and not HasName(Names, TPropFixup(List[I]).FName) then
        Names.Add(TPropFixup(List[I]).FName);
  finally
    GlobalFixupList.UnlockList;
  end;
end;

procedure RedirectFixupReferences(const Root: TComponent; const OldRootName, NewRootName: string);
var
  List: TList;
  I: Integer;
begin
  List := GlobalFixupList.LockList;
  try
    for I := 0 to List.Count - 1 do
      if ((Root = nil) or (TPropFixup(List[I]).FInstanceRoot = Root)) and SameText(OldRootName, TPropFixup(List[I]).FRootName) then
        TPropFixup(List[I]).FRootName := NewRootName;
  finally
    GlobalFixupList.UnlockList;
  end;
  GlobalFixupReferences;
end;

{ Loading of several roots at once (a form and its inherited ancestors' resources): the components read meanwhile
  told Loaded together (NotifyGlobalLoading), each thread's own, nested. }
threadvar
  GlobalLoadedStack: TList<TList<TComponent>>;

procedure BeginGlobalLoading;
begin
  if GlobalLoadedStack = nil then
    GlobalLoadedStack := TList<TList<TComponent>>.Create;
  GlobalLoadedStack.Add(GlobalLoadedList);
  GlobalLoadedList := TList<TComponent>.Create;
end;

procedure NotifyGlobalLoading;
var
  I: Integer;
begin
  for I := 0 to GlobalLoadedList.Count - 1 do
    GlobalLoadedList[I].Loaded;
end;

procedure EndGlobalLoading;
begin
  GlobalLoadedList.Free;
  GlobalLoadedList := GlobalLoadedStack.Last;
  GlobalLoadedStack.Delete(GlobalLoadedStack.Count - 1);
  if GlobalLoadedStack.Count = 0 then
    FreeAndNil(GlobalLoadedStack);
end;

function IsUniqueGlobalComponentName(const Name: string): Boolean;
begin
  Result := FindGlobalComponent(Name) = nil;
end;

{ A resource's component read into Instance (made where it is nil): False where the module has no RT_RCDATA resource
  of the name. }
function ReadResourceComponent(const ResName: string; Module: THandle; var Instance: TComponent): Boolean;
var
  Resource: TResourceStream;
begin
  if Module = 0 then
    Module := HInstance;
  Result := FindResource(Module, PChar(ResName), PChar(NativeUInt(ResourceTypeRCData))) <> 0;
  if not Result then
    Exit;
  Resource := TResourceStream.Create(Module, ResName, PChar(NativeUInt(ResourceTypeRCData)));
  try
    Instance := Resource.ReadComponent(Instance);
  finally
    Resource.Free;
  end;
end;

{ A form's or data module's .dfm, each ancestor class's below RootAncestor first, each the resource of its class's
  name; False where none of them has one. }
function InitInheritedComponent(Instance: TComponent; RootAncestor: TClass): Boolean;

  function ReadClass(AClass: TClass): Boolean;
  var
    Component: TComponent;
  begin
    if (AClass = TComponent) or (AClass = RootAncestor) or (AClass = nil) then
      Exit(False);
    Result := ReadClass(AClass.ClassParent);
    Component := Instance;
    Result := ReadResourceComponent(AClass.ClassName, HInstance, Component) or Result;
  end;

begin
  GlobalNameSpace.BeginWrite;
  try
    if Instance.ComponentState * [csLoading, csInline] = [] then
    begin
      BeginGlobalLoading;
      try
        Result := ReadClass(Instance.ClassType);
        NotifyGlobalLoading;
      finally
        EndGlobalLoading;
      end;
    end
    else
      Result := ReadClass(Instance.ClassType);
  finally
    GlobalNameSpace.EndWrite;
  end;
end;

function InitComponentRes(const ResName: string; Instance: TComponent): Boolean;
begin
  Result := ReadResourceComponent(ResName, HInstance, Instance);
end;

function ReadComponentRes(const ResName: string; Instance: TComponent): TComponent;
begin
  if not ReadResourceComponent(ResName, HInstance, Instance) then
    raise EResNotFound.CreateFmt(SResNotFound, [ResName]);
  Result := Instance;
end;

function ReadComponentResEx(HInstance: THandle; const ResName: string): TComponent;
begin
  Result := nil;
  if not ReadResourceComponent(ResName, HInstance, Result) then
    raise EResNotFound.CreateFmt(SResNotFound, [ResName]);
end;

function ReadComponentResFile(const FileName: string; const Instance: TComponent): TComponent;
var
  Stream: TFileStream;
begin
  Stream := TFileStream.Create(FileName, fmOpenRead or fmShareDenyWrite);
  try
    Result := Stream.ReadComponentRes(Instance);
  finally
    Stream.Free;
  end;
end;

procedure WriteComponentResFile(const FileName: string; const Instance: TComponent);
var
  Stream: TFileStream;
begin
  Stream := TFileStream.Create(FileName, fmCreate);
  try
    Stream.WriteComponentRes(Instance.ClassName, Instance);
  finally
    Stream.Free;
  end;
end;

{ Whether two collections of one class write the same items, each against its owner. }
function CollectionsEqual(const C1, C2: TCollection; const Owner1, Owner2: TComponent): Boolean;

  function Written(const Collection: TCollection; const Owner: TComponent): TBytes;
  var
    Stream: TBytesStream;
    Writer: TWriter;
  begin
    Stream := TBytesStream.Create;
    try
      Writer := TWriter.Create(Stream, 1024);
      try
        Writer.Root := Owner;
        Writer.WriteCollection(Collection);
      finally
        Writer.Free;
      end;
      Result := Copy(Stream.Bytes, 0, Stream.Size);
    finally
      Stream.Free;
    end;
  end;

var
  A, B: TBytes;
begin
  Result := False;
  if (C1 = nil) or (C2 = nil) or (C1.ClassType <> C2.ClassType) or (C1.Count <> C2.Count) then
    Exit;
  A := Written(C1, Owner1);
  B := Written(C2, Owner2);
  Result := (Length(A) = Length(B)) and ((Length(A) = 0) or CompareMem(@A[0], @B[0], Length(A)));
end;

{ The last owner up a persistent's owners (GetOwner), the persistent itself where it has none. }
function GetUltimateOwner(const APersistent: TPersistent): TPersistent;
var
  Owner: TPersistent;
begin
  Result := APersistent;
  if Result = nil then
    Exit;
  Owner := Result.GetOwner;
  while Owner <> nil do
  begin
    Result := Owner;
    Owner := Result.GetOwner;
  end;
end;

function GetUltimateOwner(const ACollection: TCollection): TPersistent;
begin
  if ACollection = nil then
    Result := nil
  else
    Result := GetUltimateOwner(ACollection.Owner);
end;

function GetUltimateOwner(const ACollectionItem: TCollectionItem): TPersistent;
begin
  if ACollectionItem = nil then
    Result := nil
  else
    Result := GetUltimateOwner(ACollectionItem.Collection);
end;

{ TFiler: a buffer of BufSize bytes over its stream. }

constructor TFiler.Create(Stream: TStream; BufSize: Integer);
begin
  inherited Create;
  FStream := Stream;
  SetLength(FBuffer, BufSize);
  FBufSize := BufSize;
end;

destructor TFiler.Destroy;
begin
  if FStream <> nil then
    FlushBuffer;
  inherited Destroy;
end;

procedure TFiler.SetRoot(Value: TComponent);
begin
  FRoot := Value;
end;

{ TReader: Position the stream's, less what the buffer holds unread. }

destructor TReader.Destroy;
begin
  FreeFixups;
  inherited Destroy;
end;

procedure TReader.PropValueError;
begin
  ReadErrorText(SInvalidPropertyValue);
end;

function TReader.GetPosition: NativeInt;
begin
  Result := FStream.Position - (FBufEnd - FBufPos);
end;

procedure TReader.SetPosition(Value: NativeInt);
begin
  FStream.Position := Value;
  FBufPos := 0;
  FBufEnd := 0;
end;

procedure TReader.FlushBuffer;
begin
  FStream.Position := Position;
  FBufPos := 0;
  FBufEnd := 0;
end;

{ The buffer filled anew from the stream; EReadError where the stream has no more. }
procedure TReader.ReadBuffer;
begin
  FBufEnd := FStream.Read(FBuffer, 0, Length(FBuffer));
  FBufPos := 0;
  if FBufEnd <= 0 then
  begin
    FBufEnd := 0;
    ReadErrorText(SReadError);
  end;
end;

procedure TReader.Read(var Buffer; Count: NativeInt);
var
  Target: PByte;
  Chunk: NativeInt;
begin
  Target := @Buffer;
  while Count > 0 do
  begin
    if FBufPos >= FBufEnd then
      ReadBuffer;
    Chunk := FBufEnd - FBufPos;
    if Chunk > Count then
      Chunk := Count;
    Move(FBuffer[FBufPos], Target^, Chunk);
    Inc(FBufPos, Chunk);
    Inc(Target, Chunk);
    Dec(Count, Chunk);
  end;
end;

procedure TReader.Read(Buffer: TBytes; Offset, Count: NativeInt);
begin
  if Count > 0 then
    Read(Buffer[Offset], Count);
end;

procedure TReader.Read(Buffer: TBytes; Count: NativeInt);
begin
  Read(Buffer, 0, Count);
end;

procedure TReader.SkipBytes(Count: Integer);
var
  Chunk: NativeInt;
begin
  while Count > 0 do
  begin
    if FBufPos >= FBufEnd then
      ReadBuffer;
    Chunk := FBufEnd - FBufPos;
    if Chunk > Count then
      Chunk := Count;
    Inc(FBufPos, Chunk);
    Dec(Count, Chunk);
  end;
end;

function TReader.ReadValue: TValueType;
var
  B: Byte;
begin
  Read(B, 1);
  Result := TValueType(B);
end;

function TReader.NextValue: TValueType;
begin
  Result := ReadValue;
  Dec(FBufPos);
end;

function TReader.EndOfList: Boolean;
begin
  Result := NextValue = vaNull;
end;

procedure TReader.CheckValue(Value: TValueType);
begin
  if NextValue <> Value then
  begin
    SkipValue;
    PropValueError;
  end;
  ReadValue;
end;

procedure TReader.ReadListBegin;
begin
  CheckValue(vaList);
end;

procedure TReader.ReadListEnd;
begin
  CheckValue(vaNull);
end;

procedure TReader.ReadSignature;
var
  Signature: UInt32;
begin
  Read(Signature, SizeOf(Signature));
  if Signature <> FilerSignature then
    ReadErrorText(SInvalidImage);
end;

procedure TReader.ReadPrefix(var Flags: TFilerFlags; var AChildPos: Integer);
var
  Prefix: Byte;
begin
  Flags := [];
  if Ord(NextValue) and $F0 = $F0 then
  begin
    Prefix := Ord(ReadValue);
    if Prefix and 1 <> 0 then
      Include(Flags, ffInherited);
    if Prefix and 2 <> 0 then
      Include(Flags, ffChildPos);
    if Prefix and 4 <> 0 then
      Include(Flags, ffInline);
    if ffChildPos in Flags then
      AChildPos := ReadInteger;
  end;
end;

function TReader.ReadInteger: Integer;
var
  I8: ShortInt;
  I16: SmallInt;
begin
  case ReadValue of
    vaInt8:
      begin
        Read(I8, 1);
        Result := I8;
      end;
    vaInt16:
      begin
        Read(I16, 2);
        Result := I16;
      end;
    vaInt32:
      Read(Result, 4);
  else
    begin
      Result := 0;
      PropValueError;
    end;
  end;
end;

function TReader.ReadInt64: Int64;
begin
  if NextValue = vaInt64 then
  begin
    ReadValue;
    Read(Result, 8);
  end
  else
    Result := ReadInteger;
end;

function TReader.ReadFloat: Extended;
var
  E: TExtended80Rec;
begin
  if NextValue = vaExtended then
  begin
    ReadValue;
    Read(E, 10);
    Result := Extended80ToDouble(E);
  end
  else
    Result := ReadDouble;
end;

function TReader.ReadDouble: Double;
begin
  if NextValue = vaDouble then
  begin
    ReadValue;
    Read(Result, 8);
  end
  else
    Result := ReadInt64;
end;

function TReader.ReadSingle: Single;
begin
  if NextValue = vaSingle then
  begin
    ReadValue;
    Read(Result, 4);
  end
  else
    Result := ReadInt64;
end;

function TReader.ReadCurrency: Currency;
begin
  if NextValue = vaCurrency then
  begin
    ReadValue;
    Read(Result, 8);
  end
  else
    Result := ReadInt64;
end;

function TReader.ReadDate: TDateTime;
var
  D: Double;
begin
  if NextValue = vaDate then
  begin
    ReadValue;
    Read(D, 8);
    Result := D;
  end
  else
    Result := ReadInt64;
end;

function TReader.ReadBoolean: Boolean;
begin
  case ReadValue of
    vaTrue:
      Result := True;
    vaFalse:
      Result := False;
  else
    begin
      Result := False;
      PropValueError;
    end;
  end;
end;

{ A string's length: a byte's for vaString, an Integer's for the others. }
function TReader.ReadLength(Value: TValueType): Integer;
var
  B: Byte;
begin
  if Value = vaString then
  begin
    Read(B, 1);
    Result := B;
  end
  else
    Read(Result, 4);
end;

function TReader.ReadString: string;
var
  Value: TValueType;
  Bytes: TBytes;
  Count: Integer;
begin
  Value := ReadValue;
  case Value of
    vaWString:
      begin
        Count := ReadLength(Value);
        SetLength(Result, Count);
        if Count > 0 then
          Read(Result[1], Count * 2);
      end;
    vaUTF8String, vaString, vaLString:
      begin
        Count := ReadLength(Value);
        SetLength(Bytes, Count);
        Read(Bytes, Count);
        { vaString's and vaLString's bytes in the ANSI code page, as Delphi's TEncoding.Default reads them. }
        if Value = vaUTF8String then
          Result := TEncoding.UTF8.GetString(Bytes)
        else
          Result := TEncoding.Default.GetString(Bytes);
      end;
  else
    begin
      Result := '';
      PropValueError;
    end;
  end;
end;

function TReader.ReadWideString: string;
begin
  Result := ReadString;
end;

function TReader.ReadChar: Char;
var
  Text: string;
begin
  Text := ReadString;
  if Length(Text) > 1 then
    PropValueError;
  if Text = '' then
    Result := #0
  else
    Result := Text[1];
end;

function TReader.ReadWideChar: WideChar;
begin
  Result := ReadChar;
end;

{ A name: a byte of its UTF-8 length and its bytes. }
function TReader.ReadStr: string;
var
  Count: Byte;
  Bytes: TBytes;
begin
  Read(Count, 1);
  SetLength(Bytes, Count);
  Read(Bytes, Count);
  Result := TEncoding.UTF8.GetString(Bytes);
end;

function TReader.ReadIdent: string;
begin
  case ReadValue of
    vaIdent:
      Result := ReadStr;
    vaFalse:
      Result := 'False';
    vaTrue:
      Result := 'True';
    vaNil:
      Result := 'nil';
    vaNull:
      Result := 'Null';
  else
    begin
      Result := '';
      PropValueError;
    end;
  end;
end;

procedure TReader.SkipSetBody;
begin
  while ReadStr <> '' do
    ;
end;

procedure TReader.SkipProperty;
begin
  ReadStr;
  SkipValue;
end;

procedure TReader.SkipValue;
var
  Count: Integer;
begin
  case ReadValue of
    vaList:
      begin
        while not EndOfList do
          SkipValue;
        ReadListEnd;
      end;
    vaInt8:
      SkipBytes(1);
    vaInt16:
      SkipBytes(2);
    vaInt32, vaSingle:
      SkipBytes(4);
    vaExtended:
      SkipBytes(10);
    vaString, vaIdent:
      ReadStr;
    vaBinary, vaLString, vaUTF8String:
      begin
        Read(Count, 4);
        SkipBytes(Count);
      end;
    vaWString:
      begin
        Read(Count, 4);
        SkipBytes(Count * 2);
      end;
    vaSet:
      SkipSetBody;
    vaCollection:
      begin
        while not EndOfList do
        begin
          if NextValue in [vaInt8, vaInt16, vaInt32] then
            SkipValue;
          SkipBytes(1);
          while not EndOfList do
            SkipProperty;
          ReadListEnd;
        end;
        ReadListEnd;
      end;
    vaCurrency, vaDate, vaInt64, vaDouble:
      SkipBytes(8);
  end;
end;

procedure TReader.SkipComponent(SkipHeader: Boolean);
var
  Flags: TFilerFlags;
  ChildPos: Integer;
begin
  if SkipHeader then
  begin
    ReadPrefix(Flags, ChildPos);
    ReadStr;
    ReadStr;
  end;
  while not EndOfList do
    SkipProperty;
  ReadListEnd;
  while not EndOfList do
    SkipComponent(True);
  ReadListEnd;
end;

function TReader.ReadVariant: Variant;
var
  Bytes: TBytes;
  Count, I: Integer;
begin
  case NextValue of
    vaNil, vaNull:
      begin
        if ReadValue = vaNil then
          VarClear(Result)
        else
          Result := Null;
      end;
    vaInt8, vaInt16, vaInt32:
      Result := ReadInteger;
    vaInt64:
      Result := ReadInt64;
    vaExtended:
      Result := ReadFloat;
    vaSingle:
      Result := ReadSingle;
    vaDouble:
      Result := ReadDouble;
    vaCurrency:
      Result := ReadCurrency;
    vaDate:
      Result := ReadDate;
    vaString, vaLString, vaWString, vaUTF8String:
      Result := ReadString;
    vaFalse, vaTrue:
      Result := ReadValue = vaTrue;
    vaBinary:
      begin
        ReadValue;
        Read(Count, 4);
        SetLength(Bytes, Count);
        Read(Bytes, Count);
        Result := VarArrayCreate([0, Count - 1], varByte);
        for I := 0 to Count - 1 do
          VarArrayPut(Result, Bytes[I], [I]);
      end;
  else
    ReadErrorText(SReadError);
  end;
end;

{ A value read and written as it is, by its type. }
procedure TReader.CopyValue(const Writer: TWriter);
var
  Bytes: TBytes;
  Count: Integer;
  Name: string;
  Flags: TFilerFlags;
  ChildPos: Integer;
begin
  case NextValue of
    vaNull:
      begin
        ReadValue;
        Writer.WriteValue(vaNull);
      end;
    vaList:
      begin
        ReadValue;
        Writer.WriteListBegin;
        while not EndOfList do
          CopyValue(Writer);
        ReadListEnd;
        Writer.WriteListEnd;
      end;
    vaInt8, vaInt16, vaInt32:
      Writer.WriteInteger(ReadInteger);
    vaInt64:
      Writer.WriteInteger(ReadInt64);
    vaExtended:
      Writer.WriteFloat(ReadFloat);
    vaSingle:
      Writer.WriteSingle(ReadSingle);
    vaDouble:
      Writer.WriteDouble(ReadDouble);
    vaCurrency:
      Writer.WriteCurrency(ReadCurrency);
    vaDate:
      Writer.WriteDate(ReadDate);
    vaString, vaLString, vaWString, vaUTF8String:
      Writer.WriteString(ReadString);
    vaIdent, vaFalse, vaTrue, vaNil:
      Writer.WriteIdent(ReadIdent);
    vaBinary:
      begin
        ReadValue;
        Read(Count, 4);
        SetLength(Bytes, Count);
        Read(Bytes, Count);
        Writer.WriteValue(vaBinary);
        Writer.Write(Count, 4);
        Writer.Write(Bytes, Count);
      end;
    vaSet:
      begin
        ReadValue;
        Writer.WriteValue(vaSet);
        repeat
          Name := ReadStr;
          Writer.WriteUTF8Str(Name);
        until Name = '';
      end;
    vaCollection:
      begin
        ReadValue;
        Writer.WriteValue(vaCollection);
        while not EndOfList do
        begin
          if NextValue in [vaInt8, vaInt16, vaInt32] then
            Writer.WriteInteger(ReadInteger);
          ReadListBegin;
          Writer.WriteListBegin;
          while not EndOfList do
          begin
            Writer.WriteUTF8Str(ReadStr);
            CopyValue(Writer);
          end;
          ReadListEnd;
          Writer.WriteListEnd;
        end;
        ReadListEnd;
        Writer.WriteListEnd;
      end;
  else
    begin
      { A component: its header, its properties and its children. }
      ReadPrefix(Flags, ChildPos);
      Writer.WritePrefix(Flags, ChildPos);
      Writer.WriteUTF8Str(ReadStr);
      Writer.WriteUTF8Str(ReadStr);
      while not EndOfList do
      begin
        Writer.WriteUTF8Str(ReadStr);
        CopyValue(Writer);
      end;
      ReadListEnd;
      Writer.WriteListEnd;
      while not EndOfList do
        CopyValue(Writer);
      ReadListEnd;
      Writer.WriteListEnd;
    end;
  end;
end;

function TReader.Error(const Message: string): Boolean;
begin
  Result := False;
  if Assigned(FOnError) then
    FOnError(Self, Message, Result);
end;

procedure TReader.PropertyError(const Name: string);
begin
  SkipValue;
  raise EReadError.CreateFmt(SUnknownProperty, [Name]);
end;

procedure TReader.DefineProperty(const Name: string; ReadData: TReaderProc; WriteData: TWriterProc; HasData: Boolean);
begin
  if SameText(Name, FPropName) and Assigned(ReadData) then
  begin
    ReadData(Self);
    FPropName := '';
  end;
end;

procedure TReader.DefineBinaryProperty(const Name: string; ReadData, WriteData: TStreamProc; HasData: Boolean);
var
  Data: TMemoryStream;
  Count: Integer;
begin
  if not SameText(Name, FPropName) or not Assigned(ReadData) then
    Exit;
  if ReadValue <> vaBinary then
  begin
    Dec(FBufPos);
    SkipValue;
    FCanHandleExcepts := True;
    PropValueError;
  end;
  Data := TMemoryStream.Create;
  try
    Read(Count, 4);
    Data.SetSize(Count);
    if Count > 0 then
      Read(Data.Memory^, Count);
    FCanHandleExcepts := True;
    ReadData(Data);
  finally
    Data.Free;
  end;
  FPropName := '';
end;

procedure TReader.FreeFixups;
var
  I: Integer;
begin
  if FFixups = nil then
    Exit;
  for I := 0 to FFixups.Count - 1 do
    FFixups[I].Free;
  FreeAndNil(FFixups);
end;

procedure TReader.BeginReferences;
begin
  FLoaded := TList<TComponent>.Create;
  try
    FFixups := TList<TObject>.Create;
  except
    FreeAndNil(FLoaded);
    raise;
  end;
end;

procedure TReader.FixupReferences;
var
  I: Integer;
begin
  DoFixupReferences;
  GlobalFixupReferences;
  for I := 0 to FLoaded.Count - 1 do
    FLoaded[I].Loaded;
end;

procedure TReader.EndReferences;
begin
  FreeFixups;
  FreeAndNil(FLoaded);
end;

procedure TReader.ReferenceName(var Name: string);
begin
  if Assigned(FOnReferenceName) then
    FOnReferenceName(Self, Name);
end;

{ Each reference read set to the component it names in its root, else kept for the root it names (a name with a dot),
  else set to nil, as Delphi's. }
procedure TReader.DoFixupReferences;
var
  I: Integer;
  Fixup: TPropFixup;
  Name: string;
  Reference: Pointer;
begin
  if FFixups = nil then
    Exit;
  try
    for I := 0 to FFixups.Count - 1 do
    begin
      Fixup := TPropFixup(FFixups[I]);
      Name := Fixup.FName;
      ReferenceName(Name);
      Reference := FindNestedComponent(Fixup.FInstanceRoot, Name);
      if (Reference = nil) and Assigned(FOnFindComponentInstance) then
        FOnFindComponentInstance(Self, Name, Reference);
      RemoveGlobalFixup(Fixup);
      if (Reference = nil) and Fixup.MakeGlobalReference then
      begin
        GlobalFixupList.Add(Fixup);
        FFixups[I] := nil;
      end
      else
        Fixup.ResolveReference(Reference);
    end;
  finally
    FreeFixups;
  end;
end;

function TReader.GetFieldClass(const Instance: TObject; const ClassName: string): TPersistentClass;
var
  Current: TClass;
  Found: TClass;
begin
  Current := Instance.ClassType;
  while (Current <> nil) and (Current <> TPersistent) do
  begin
    Found := _FieldClassOf(Current, ClassName);
    if (Found <> nil) and Found.InheritsFrom(TPersistent) then
      Exit(TPersistentClass(Found));
    Current := Current.ClassParent;
  end;
  Result := GetClass(ClassName);
end;

function TReader.FindComponentClass(const ClassName: string): TComponentClass;
var
  Found: TPersistentClass;
begin
  Found := GetFieldClass(Root, ClassName);
  if (Found = nil) and (FLookupRoot <> nil) and (FLookupRoot <> Root) then
    Found := GetFieldClass(FLookupRoot, ClassName);
  if (Found <> nil) and not Found.InheritsFrom(TComponent) then
    Found := nil;
  Result := TComponentClass(Found);
  if Assigned(FOnFindComponentClass) then
    FOnFindComponentClass(Self, ClassName, Result);
  if (Result = nil) or not Result.InheritsFrom(TComponent) then
    raise EClassNotFound.CreateFmt(SClassNotFound, [ClassName]);
end;

function TReader.FindAncestorComponent(const Name: string; ComponentClass: TPersistentClass): TComponent;
begin
  Result := nil;
  if FLookupRoot <> nil then
    Result := FLookupRoot.FindComponent(Name);
  if (Result = nil) and (FOwner <> nil) then
    Result := FOwner.FindComponent(Name);
  if (Result = nil) and Assigned(FOnAncestorNotFound) then
    FOnAncestorNotFound(Self, Name, ComponentClass, Result);
  if Result = nil then
    raise EReadError.CreateFmt(SAncestorNotFound, [Name]);
end;

function TReader.FindMethod(Root: TComponent; const MethodName: string): Pointer;
var
  Failed: Boolean;
begin
  Result := Root.MethodAddress(MethodName);
  Failed := Result = nil;
  if Assigned(FOnFindMethod) then
    FOnFindMethod(Self, MethodName, Result, Failed);
  if Failed then
    PropValueError;
end;

function TReader.FindMethodInstance(Root: TComponent; const MethodName: string): TMethod;
var
  Failed: Boolean;
begin
  Failed := True;
  if Assigned(FOnFindMethodInstance) then
  begin
    Result.Code := Root.MethodAddress(MethodName);
    Result.Data := Root;
    Failed := Result.Code = nil;
    FOnFindMethodInstance(Self, MethodName, Result, Failed);
  end;
  if Failed then
  begin
    Result.Data := Root;
    Result.Code := FindMethod(Root, MethodName);
  end;
end;

procedure TReader.SetName(Component: TComponent; var Name: string);
begin
  if Assigned(FOnSetName) then
    FOnSetName(Self, Component, Name);
  Component.Name := Name;
end;

{ A set's elements' names until an empty one, as the set's bits from its least element's byte, as Delphi lays it out
  (System.TypInfo's GetOrdProp). }
function TReader.ReadSet(SetType: Pointer): Integer;
var
  Comp: PTypeInfo;
  Name: string;
  Element, Base: Integer;
begin
  Result := 0;
  try
    if ReadValue <> vaSet then
      PropValueError;
    Comp := PTypeInfo(SetType)^.TypeData.Comp;
    Base := Comp^.TypeData.MinValue;
    if Base < 0 then
      Base := 0;
    Base := Base - Base mod 8;
    while True do
    begin
      Name := ReadStr;
      if Name = '' then
        Break;
      if Comp^.Kind = tkEnumeration then
        Element := GetEnumValue(Comp, Name)
      else
        Element := StrToIntDef(Name, -1);
      if (Element < Comp^.TypeData.MinValue) or (Element > Comp^.TypeData.MaxValue) or (Element - Base >= 32) then
        raise EReadError.CreateFmt(SInvalidPropertyElement, [Name]);
      Result := Result or (1 shl (Element - Base));
    end;
  except
    SkipSetBody;
    raise;
  end;
end;

procedure TReader.ReadCollection(const Collection: TCollection);
var
  Item: TPersistent;
begin
  Collection.BeginUpdate;
  try
    if not EndOfList then
      Collection.Clear;
    while not EndOfList do
    begin
      if NextValue in [vaInt8, vaInt16, vaInt32] then
        ReadInteger;
      Item := Collection.Add;
      ReadListBegin;
      while not EndOfList do
        ReadProperty(Item);
      ReadListEnd;
    end;
    ReadListEnd;
  finally
    Collection.EndUpdate;
  end;
end;

{ A property's value read into it by its type: an integer, or an identifier its type's IdentToInt knows; a character;
  an enumeration's name; a float; a string; a set; an object, nil, a collection's items, or a component's name
  (kept until the components are read); an event, nil or a method of the root; a variant; an Int64. }
procedure TReader.ReadPropValue(const Instance: TPersistent; PropInfo: Pointer);
var
  Info: PPropInfo;
  PropType: PTypeInfo;
  Method: TMethod;
  Value: Integer;
  Ident: string;
  IdentToInt: TIdentToInt;
  Current: TObject;
begin
  Info := PPropInfo(PropInfo);
  if Info^.SetProc = nil then
  begin
    Current := nil;
    if Info^.PropType^^.Kind = tkClass then
      Current := GetObjectProp(Instance, Info);
    if not ((Current is TComponent) and (csSubComponent in TComponent(Current).ComponentStyle)) then
      ReadErrorText(SReadOnlyProperty);
  end;
  PropType := Info^.PropType^;
  case PropType^.Kind of
    tkInteger:
      if NextValue = vaIdent then
      begin
        Ident := ReadIdent;
        IdentToInt := FindIdentToInt(PropType);
        if Assigned(IdentToInt) and IdentToInt(Ident, Value) then
          SetOrdProp(Instance, Info, Value)
        else
          PropValueError;
      end
      else
        SetOrdProp(Instance, Info, ReadInteger);
    tkChar, tkWChar:
      SetOrdProp(Instance, Info, Ord(ReadChar));
    tkEnumeration:
      begin
        Value := GetEnumValue(PropType, ReadIdent);
        if Value = -1 then
          PropValueError;
        SetOrdProp(Instance, Info, Value);
      end;
    tkFloat:
      SetFloatProp(Instance, Info, ReadFloat);
    tkString, tkLString, tkWString, tkUString:
      SetStrProp(Instance, Info, ReadString);
    tkSet:
      SetOrdProp(Instance, Info, ReadSet(PropType));
    tkClass:
      case NextValue of
        vaNil:
          begin
            ReadValue;
            SetOrdProp(Instance, Info, 0);
          end;
        vaCollection:
          begin
            ReadValue;
            ReadCollection(TCollection(GetObjectProp(Instance, Info)));
          end;
      else
        FFixups.Add(TPropFixup.Create(Instance, Root, Info, '', ReadIdent));
      end;
    tkMethod:
      if NextValue = vaNil then
      begin
        ReadValue;
        Method.Code := nil;
        Method.Data := nil;
        SetMethodProp(Instance, Info, Method);
      end
      else
      begin
        Method := FindMethodInstance(Root, ReadIdent);
        if Method.Code <> nil then
          SetMethodProp(Instance, Info, Method);
      end;
    tkVariant:
      SetVariantProp(Instance, Info, ReadVariant);
    tkInt64:
      SetInt64Prop(Instance, Info, ReadInt64);
  else
    PropValueError;
  end;
end;

{ A property by its path from the instance ('Font.Name'): each name but the last an object's property; a name the
  object has no published property of read by its DefineProperties, else EReadError; an error in it named with the
  component's name and the path. }
procedure TReader.ReadProperty(AInstance: TPersistent);
var
  Instance: TPersistent;
  PropInfo: PPropInfo;
  PropValue: TObject;
  PropPath, Name: string;
  Dot: Integer;
begin
  try
    PropPath := ReadStr;
    try
      Instance := AInstance;
      FCanHandleExcepts := True;
      Name := PropPath;
      Dot := Pos('.', Name);
      while Dot > 0 do
      begin
        FPropName := Copy(Name, 1, Dot - 1);
        PropInfo := GetPropInfo(Instance.ClassInfo, FPropName);
        if PropInfo = nil then
        begin
          FPropName := PropPath;
          FCanHandleExcepts := False;
          Instance.DefineProperties(Self);
          FCanHandleExcepts := True;
          if FPropName <> '' then
            PropertyError(FPropName);
          Exit;
        end;
        PropValue := nil;
        if PropInfo^.PropType^^.Kind = tkClass then
          PropValue := GetObjectProp(Instance, PropInfo);
        if not (PropValue is TPersistent) then
        begin
          SkipValue;
          ReadErrorText(SInvalidPropertyPath);
        end;
        Instance := TPersistent(PropValue);
        Delete(Name, 1, Dot);
        Dot := Pos('.', Name);
      end;
      FPropName := Name;
      PropInfo := GetPropInfo(Instance.ClassInfo, FPropName);
      if PropInfo <> nil then
        ReadPropValue(Instance, PropInfo)
      else
      begin
        FCanHandleExcepts := False;
        Instance.DefineProperties(Self);
        FCanHandleExcepts := True;
        if FPropName <> '' then
          PropertyError(FPropName);
      end;
    except
      on E: Exception do
      begin
        if (AInstance is TComponent) and (TComponent(AInstance).Name <> '') then
          Name := TComponent(AInstance).Name
        else
          Name := AInstance.ClassName;
        raise EReadError.CreateFmt(SPropertyException, [Name, '.', PropPath, E.Message]);
      end;
    end;
  except
    on E: Exception do
      if not FCanHandleExcepts or not Error(E.Message) then
        raise;
  end;
end;

procedure TReader.ReadDataInner(const Instance: TComponent);
var
  OldParent, OldOwner: TComponent;
begin
  while not EndOfList do
    ReadProperty(Instance);
  ReadListEnd;
  OldParent := Parent;
  OldOwner := Owner;
  Parent := Instance.GetChildParent;
  try
    Owner := Instance.GetChildOwner;
    if Owner = nil then
      Owner := Root;
    while not EndOfList do
      ReadComponent(nil);
    ReadListEnd;
  finally
    Parent := OldParent;
    Owner := OldOwner;
  end;
end;

procedure TReader.ReadData(const Instance: TComponent);
begin
  if FFixups = nil then
  begin
    FFixups := TList<TObject>.Create;
    try
      ReadDataInner(Instance);
      DoFixupReferences;
    finally
      FreeFixups;
    end;
  end
  else
    ReadDataInner(Instance);
end;

{ A component: its header, then, made (by OnCreateComponent, else by its class, with the reader's owner) unless it is
  given or is an ancestor's (ffInherited: the component of its name, FindAncestorComponent), named, its state and its
  children read (ReadState), placed among its parent's children (ffChildPos), and kept for Loaded; an error in making,
  naming or reading it handled by OnError where it is not raised again, the component skipped. }
function TReader.ReadComponent(Component: TComponent): TComponent;
var
  CompClass, CompName: string;
  Flags: TFilerFlags;
  ChildPos: Integer;
  OldParent, OldLookupRoot: TComponent;
  SubComponents: TArray<TComponent>;
  ComponentClass: TComponentClass;
  Created: Boolean;
  I: Integer;

  { The component freed where it was made here, the rest of it skipped, and the error handled where OnError handles
    it: False where it is raised again. }
  function Recover(var Instance: TComponent; E: Exception): Boolean;
  begin
    if Created then
      FreeAndNil(Instance);
    Instance := nil;
    SkipComponent(False);
    Result := Error(E.Message);
  end;

  procedure SetSubComponentState(State: TComponentStateItem; Add: Boolean);
  var
    J: Integer;
  begin
    for J := 0 to Length(SubComponents) - 1 do
      if Add then
        Include(SubComponents[J].FComponentState, State)
      else
        Exclude(SubComponents[J].FComponentState, State);
  end;

  procedure KeepLoaded;
  var
    J: Integer;
  begin
    for J := 0 to Length(SubComponents) - 1 do
      FLoaded.Add(SubComponents[J]);
    FLoaded.Add(Result);
  end;

begin
  ChildPos := 0;
  ReadPrefix(Flags, ChildPos);
  CompClass := ReadStr;
  CompName := ReadStr;
  OldParent := Parent;
  OldLookupRoot := FLookupRoot;
  Created := False;
  try
    Result := Component;
    if Result = nil then
    begin
      if ffInherited in Flags then
      begin
        try
          Result := FindAncestorComponent(CompName, FindComponentClass(CompClass));
          Parent := Result.GetParentComponent;
          if Parent = nil then
            Parent := Root;
        except
          on E: Exception do
            if not Recover(Result, E) then
              raise;
        end;
      end
      else
      begin
        try
          ComponentClass := FindComponentClass(CompClass);
          Result := nil;
          if Assigned(FOnCreateComponent) then
            FOnCreateComponent(Self, ComponentClass, Result);
          if Result = nil then
          begin
            Result := ComponentClass.Create(Owner);
            Created := True;
            if ffInline in Flags then
              Include(Result.FComponentState, csInline);
          end;
          Include(Result.FComponentState, csLoading);
        except
          on E: Exception do
            if not Recover(Result, E) then
              raise;
        end;
      end;
    end;
    if Result = nil then
      Exit;
    try
      SubComponents := nil;
      for I := 0 to Result.ComponentCount - 1 do
        if csSubComponent in Result.Components[I].ComponentStyle then
          SubComponents := SubComponents + [Result.Components[I]];
      Include(Result.FComponentState, csLoading);
      SetSubComponentState(csLoading, True);
      if not (ffInherited in Flags) then
      begin
        try
          Result.SetParentComponent(Parent);
          SetName(Result, CompName);
        except
          on E: Exception do
            if not Recover(Result, E) then
              raise;
        end;
        if Result = nil then
          Exit;
      end;
      if csInline in Result.ComponentState then
        FLookupRoot := Result;
      Include(Result.FComponentState, csReading);
      SetSubComponentState(csReading, True);
      Result.ReadState(Self);
      Exclude(Result.FComponentState, csReading);
      SetSubComponentState(csReading, False);
      if ffChildPos in Flags then
        Parent.SetChildOrder(Result, ChildPos);
      if not ((ffInherited in Flags) or (csInline in Result.ComponentState)) or (FLoaded.IndexOf(Result) < 0) then
        KeepLoaded;
    except
      if Created then
        Result.Free;
      raise;
    end;
  finally
    Parent := OldParent;
    FLookupRoot := OldLookupRoot;
  end;
end;

{ A name of the global namespace's not yet taken: Name, else Name_1, Name_2… }
function UniqueGlobalName(const Name: string): string;
var
  I: Integer;
begin
  Result := Name;
  I := 0;
  while not IsUniqueGlobalComponentName(Result) do
  begin
    Inc(I);
    Result := Format('%s_%d', [Name, I]);
  end;
end;

{ A root: the signature, its header, then the given component (renamed to a name no other root has, unless it is being
  designed) or one made of its registered class, read with its components; each told Loaded unless the reading is
  within BeginGlobalLoading, then the references to other roots set where they can be. }
function TReader.ReadRootComponent(const Root: TComponent): TComponent;
var
  Flags: TFilerFlags;
  ChildPos, I: Integer;
  Global: TList<TComponent>;
  Name: string;
begin
  ReadSignature;
  Result := nil;
  GlobalNameSpace.BeginWrite;
  try
    try
      ReadPrefix(Flags, ChildPos);
      if Root = nil then
      begin
        Result := TComponentClass(FindClass(ReadStr)).Create(nil);
        Result.Name := ReadStr;
      end
      else
      begin
        Result := Root;
        ReadStr;
        Name := ReadStr;
        if not (csDesigning in Result.ComponentState) then
        begin
          Include(Result.FComponentState, csLoading);
          Include(Result.FComponentState, csReading);
          Result.Name := UniqueGlobalName(Name);
        end;
      end;
      FRoot := Result;
      FLookupRoot := Result;
      Global := GlobalLoadedList;
      if Global <> nil then
        FLoaded := Global
      else
        FLoaded := TList<TComponent>.Create;
      try
        if FLoaded.IndexOf(FRoot) < 0 then
          FLoaded.Add(FRoot);
        FOwner := FRoot;
        Include(FRoot.FComponentState, csLoading);
        Include(FRoot.FComponentState, csReading);
        FRoot.ReadState(Self);
        Exclude(FRoot.FComponentState, csReading);
        if Global = nil then
          for I := 0 to FLoaded.Count - 1 do
            FLoaded[I].Loaded;
      finally
        if Global = nil then
          FLoaded.Free;
        FLoaded := nil;
      end;
      while True do
        try
          GlobalFixupReferences;
          Break;
        except
          on E: Exception do
            if not Error(E.Message) then
              raise;
        end;
    except
      RemoveFixupReferences(Root, '');
      if Root = nil then
        Result.Free;
      raise;
    end;
  finally
    GlobalNameSpace.EndWrite;
  end;
end;

procedure TReader.ReadComponents(const AOwner, AParent: TComponent; Proc: TReadComponentsProc);
var
  Component: TComponent;
begin
  Root := AOwner;
  Owner := AOwner;
  Parent := AParent;
  BeginReferences;
  try
    while not EndOfList do
    begin
      ReadSignature;
      Component := ReadComponent(nil);
      if Assigned(Proc) then
        Proc(Component);
    end;
    ReadListEnd;
    FixupReferences;
  finally
    EndReferences;
  end;
end;

{ TWriter: its buffer written to the stream when full, when flushed and when it is freed; Position the stream's and
  what the buffer holds, moved within the buffer where it can be. }

destructor TWriter.Destroy;
begin
  WriteBuffer;
  FStream := nil;
  inherited Destroy;
end;

procedure TWriter.WriteBuffer;
begin
  if FBufPos > 0 then
    FStream.WriteBuffer(FBuffer, FBufPos);
  FBufPos := 0;
end;

procedure TWriter.FlushBuffer;
begin
  WriteBuffer;
end;

function TWriter.GetPosition: NativeInt;
begin
  Result := FStream.Position + FBufPos;
end;

procedure TWriter.SetPosition(Value: NativeInt);
var
  StreamPosition: NativeInt;
begin
  StreamPosition := FStream.Position;
  if (Value >= StreamPosition) and (Value <= StreamPosition + FBufPos) then
    FBufPos := Value - StreamPosition
  else
  begin
    WriteBuffer;
    FStream.Position := Value;
  end;
end;

procedure TWriter.Write(const Buffer; Count: NativeInt);
var
  Source: PByte;
  Chunk: NativeInt;
begin
  Source := @Buffer;
  while Count > 0 do
  begin
    if FBufPos >= FBufSize then
      WriteBuffer;
    Chunk := FBufSize - FBufPos;
    if Chunk > Count then
      Chunk := Count;
    Move(Source^, FBuffer[FBufPos], Chunk);
    Inc(FBufPos, Chunk);
    Inc(Source, Chunk);
    Dec(Count, Chunk);
  end;
end;

procedure TWriter.Write(Buffer: TBytes; Offset, Count: NativeInt);
begin
  if Count > 0 then
    Write(Buffer[Offset], Count);
end;

procedure TWriter.Write(Buffer: TBytes; Count: NativeInt);
begin
  Write(Buffer, 0, Count);
end;

procedure TWriter.WriteValue(Value: TValueType);
var
  B: Byte;
begin
  B := Ord(Value);
  Write(B, 1);
end;

procedure TWriter.WriteListBegin;
begin
  WriteValue(vaList);
end;

procedure TWriter.WriteListEnd;
begin
  WriteValue(vaNull);
end;

procedure TWriter.WriteSignature;
begin
  Write(FilerSignature, SizeOf(FilerSignature));
end;

procedure TWriter.WritePrefix(Flags: TFilerFlags; AChildPos: Integer);
var
  Prefix: Byte;
begin
  if Flags = [] then
    Exit;
  Prefix := $F0;
  if ffInherited in Flags then
    Prefix := Prefix or 1;
  if ffChildPos in Flags then
    Prefix := Prefix or 2;
  if ffInline in Flags then
    Prefix := Prefix or 4;
  Write(Prefix, 1);
  if ffChildPos in Flags then
    WriteInteger(AChildPos);
end;

procedure TWriter.WriteInteger(Value: Integer);
var
  I8: ShortInt;
  I16: SmallInt;
begin
  if (Value >= -128) and (Value <= 127) then
  begin
    WriteValue(vaInt8);
    I8 := Value;
    Write(I8, 1);
  end
  else if (Value >= -32768) and (Value <= 32767) then
  begin
    WriteValue(vaInt16);
    I16 := Value;
    Write(I16, 2);
  end
  else
  begin
    WriteValue(vaInt32);
    Write(Value, 4);
  end;
end;

procedure TWriter.WriteInteger(Value: Int64);
begin
  if (Value >= Low(Integer)) and (Value <= High(Integer)) then
    WriteInteger(Integer(Value))
  else
  begin
    WriteValue(vaInt64);
    Write(Value, 8);
  end;
end;

procedure TWriter.WriteBoolean(Value: Boolean);
begin
  if Value then
    WriteValue(vaTrue)
  else
    WriteValue(vaFalse);
end;

procedure TWriter.WriteFloat(const Value: Extended);
var
  E: TExtended80Rec;
begin
  WriteValue(vaExtended);
  E := DoubleToExtended80(Value);
  Write(E, 10);
end;

procedure TWriter.WriteSingle(const Value: Single);
begin
  WriteValue(vaSingle);
  Write(Value, 4);
end;

procedure TWriter.WriteDouble(const Value: Double);
begin
  WriteValue(vaDouble);
  Write(Value, 8);
end;

procedure TWriter.WriteCurrency(const Value: Currency);
begin
  WriteValue(vaCurrency);
  Write(Value, 8);
end;

procedure TWriter.WriteDate(const Value: TDateTime);
var
  D: Double;
begin
  WriteValue(vaDate);
  D := Value;
  Write(D, 8);
end;

{ A name: a byte of its UTF-8 length (at most 255 bytes kept) and its bytes. }
procedure TWriter.WriteUTF8Str(const Value: string);
var
  Bytes: TBytes;
  Count: Byte;
begin
  Bytes := TEncoding.UTF8.GetBytes(Value);
  if Length(Bytes) > 255 then
    Count := 255
  else
    Count := Length(Bytes);
  Write(Count, 1);
  Write(Bytes, Count);
end;

procedure TWriter.WriteStr(const Value: string);
begin
  WriteUTF8Str(Value);
end;

{ A string as Delphi writes it: in UTF-8 where that is shorter than UTF-16, by a byte of its length (vaString) or
  four (vaLString) where it is all ASCII, else vaUTF8String; in UTF-16 (vaWString, its characters' count) otherwise. }
procedure TWriter.WriteString(const Value: string);
var
  Bytes: TBytes;
  Count, I: Integer;
  Ascii: Boolean;
  Short: Byte;
begin
  Bytes := TEncoding.UTF8.GetBytes(Value);
  Count := Length(Bytes);
  if Count < Length(Value) * 2 then
  begin
    Ascii := True;
    for I := 0 to Count - 1 do
      if Bytes[I] > 127 then
      begin
        Ascii := False;
        Break;
      end;
    if not Ascii then
    begin
      WriteValue(vaUTF8String);
      Write(Count, 4);
    end
    else if Count <= 255 then
    begin
      WriteValue(vaString);
      Short := Count;
      Write(Short, 1);
    end
    else
    begin
      WriteValue(vaLString);
      Write(Count, 4);
    end;
    Write(Bytes, Count);
  end
  else
  begin
    WriteValue(vaWString);
    Count := Length(Value);
    Write(Count, 4);
    if Count > 0 then
      Write(Value[1], Count * 2);
  end;
end;

procedure TWriter.WriteWideString(const Value: string);
begin
  WriteString(Value);
end;

procedure TWriter.WriteChar(Value: Char);
begin
  WriteString(Value);
end;

procedure TWriter.WriteWideChar(Value: WideChar);
begin
  WriteString(Value);
end;

{ An identifier: False, True, Null and nil as their own values, whatever their letters' case. }
procedure TWriter.WriteIdent(const Ident: string);
begin
  if SameText(Ident, 'False') then
    WriteValue(vaFalse)
  else if SameText(Ident, 'True') then
    WriteValue(vaTrue)
  else if SameText(Ident, 'Null') then
    WriteValue(vaNull)
  else if SameText(Ident, 'nil') then
    WriteValue(vaNil)
  else
  begin
    WriteValue(vaIdent);
    WriteUTF8Str(Ident);
  end;
end;

procedure TWriter.WriteVariant(const Value: Variant);
var
  Big: Int64;
begin
  if VarIsArray(Value) then
    raise EWriteError.Create(SWriteError);
  case VarType(Value) and varTypeMask of
    varEmpty:
      WriteValue(vaNil);
    varNull:
      WriteValue(vaNull);
    varOleStr, varString, varUString:
      WriteString(Value);
    varByte, varShortInt, varWord, varSmallInt, varInteger:
      WriteInteger(Integer(Value));
    varSingle:
      WriteSingle(Value);
    varDouble:
      WriteFloat(Value);
    varCurrency:
      WriteCurrency(Value);
    varDate:
      WriteDate(Value);
    varBoolean:
      WriteBoolean(Value);
    varUInt32, varInt64:
      begin
        Big := Value;
        WriteInteger(Big);
      end;
  else
    WriteString(Value);
  end;
end;

procedure TWriter.WriteBinary(WriteData: TStreamProc);
var
  Data: TMemoryStream;
  Count: Integer;
begin
  Data := TMemoryStream.Create;
  try
    WriteData(Data);
    WriteValue(vaBinary);
    Count := Data.Size;
    Write(Count, 4);
    if Count > 0 then
      Write(Data.Memory^, Count);
  finally
    Data.Free;
  end;
end;

procedure TWriter.WritePropName(const PropName: string);
begin
  WriteUTF8Str(FPropPath + PropName);
end;

procedure TWriter.DefineProperty(const Name: string; ReadData: TReaderProc; WriteData: TWriterProc; HasData: Boolean);
begin
  if HasData and Assigned(WriteData) then
  begin
    WritePropName(Name);
    WriteData(Self);
  end;
end;

procedure TWriter.DefineBinaryProperty(const Name: string; ReadData, WriteData: TStreamProc; HasData: Boolean);
begin
  if HasData and Assigned(WriteData) then
  begin
    WritePropName(Name);
    WriteBinary(WriteData);
  end;
end;

procedure TWriter.SetRoot(Value: TComponent);
begin
  inherited SetRoot(Value);
  FLookupRoot := Value;
end;

procedure TWriter.GetLookupInfo(var Ancestor: TPersistent; var Root, LookupRoot, RootAncestor: TComponent);
begin
  Ancestor := FAncestor;
  Root := FRoot;
  LookupRoot := FLookupRoot;
  RootAncestor := FRootAncestor;
end;

function TWriter.FindMethodName(AMethod: TMethod): string;
begin
  Result := '';
  if Assigned(FOnFindMethodName) then
    FOnFindMethodName(Self, AMethod, Result);
  if (Result = '') and (FLookupRoot <> nil) then
    Result := FLookupRoot.MethodName(AMethod.Code);
end;

procedure TWriter.AddAncestor(Component: TComponent);
begin
  FAncestorList.Add(Component);
end;

procedure TWriter.WriteCollection(const Value: TCollection);
var
  I: Integer;
  OldAncestor: TPersistent;
begin
  OldAncestor := FAncestor;
  FAncestor := nil;
  try
    WriteValue(vaCollection);
    if Value <> nil then
      for I := 0 to Value.Count - 1 do
      begin
        WriteListBegin;
        WriteProperties(Value.Items[I]);
        WriteListEnd;
      end;
    WriteListEnd;
  finally
    FAncestor := OldAncestor;
  end;
end;

{ Whether the root, against its ancestor's, writes against the ancestor's values. }
function AncestorIsValid(const Ancestor: TPersistent; const Root, RootAncestor: TComponent): Boolean;
begin
  Result := (Ancestor <> nil) and (RootAncestor <> nil) and (Root <> nil) and Root.InheritsFrom(RootAncestor.ClassType);
end;

{ A component's reference as the lookup root names it: its name where the root owns it, 'Owner' for the root, its
  owners' names before it where they are owned within the root, else its owner's name before it, or 'Name.Owner'. }
function ComponentReference(const Component, LookupRoot: TComponent): string;
var
  Owner: TComponent;
  Within: Boolean;
begin
  if Component.Owner = LookupRoot then
    Result := Component.Name
  else if Component = LookupRoot then
    Result := 'Owner'
  else if (Component.Owner <> nil) and (Component.Owner.Name <> '') and (Component.Name <> '') then
  begin
    Within := False;
    Owner := Component.Owner;
    while Owner <> nil do
    begin
      if Owner = LookupRoot then
      begin
        Within := True;
        Break;
      end;
      Owner := Owner.Owner;
    end;
    if Within then
      Result := ComponentReference(Component.Owner, LookupRoot) + '.' + Component.Name
    else
      Result := Component.Owner.Name + '.' + Component.Name;
  end
  else if Component.Name <> '' then
    Result := Component.Name + '.Owner'
  else
    Result := '';
end;

{ Whether a property's value is its default, which is not written: against an ancestor, the ancestor's value; else an
  ordinal's default specifier (none: always written), an empty string, a zero float, a nil or unnamed component, a
  method that is nil or not one of the root's; an object of another class is never its default (its properties are). }
function IsDefaultValue(Writer: TWriter; const Instance: TObject; PropInfo: PPropInfo): Boolean;
var
  Ancestor: TPersistent;
  Root, LookupRoot, RootAncestor: TComponent;
  Valid: Boolean;
  Value, AncestorValue: TObject;
  Method: TMethod;
  AncestorCode: Pointer;
  Name: string;
begin
  Writer.GetLookupInfo(Ancestor, Root, LookupRoot, RootAncestor);
  Valid := AncestorIsValid(Ancestor, Root, RootAncestor);
  Result := True;
  case PropInfo^.PropType^^.Kind of
    tkInteger, tkChar, tkWChar, tkEnumeration, tkSet:
      if Valid then
        Result := GetOrdProp(Instance, PropInfo) = GetOrdProp(Ancestor, PropInfo)
      else
        Result := (PropInfo^.Default <> Low(Integer)) and (GetOrdProp(Instance, PropInfo) = PropInfo^.Default);
    tkFloat:
      if Valid then
        Result := GetFloatProp(Instance, PropInfo) = GetFloatProp(Ancestor, PropInfo)
      else
        Result := (PropInfo^.Default <> Low(Integer)) and (GetFloatProp(Instance, PropInfo) = 0);
    tkInt64:
      if Valid then
        Result := GetInt64Prop(Instance, PropInfo) = GetInt64Prop(Ancestor, PropInfo)
      else
        Result := (PropInfo^.Default <> Low(Integer)) and (GetInt64Prop(Instance, PropInfo) = PropInfo^.Default);
    tkString, tkLString, tkWString, tkUString:
      if Valid then
        Result := GetStrProp(Instance, PropInfo) = GetStrProp(Ancestor, PropInfo)
      else
        Result := (PropInfo^.Default <> Low(Integer)) and (GetStrProp(Instance, PropInfo) = '');
    tkVariant:
      if Valid then
        Result := VarSameValue(GetVariantProp(Instance, PropInfo), GetVariantProp(Ancestor, PropInfo))
      else
        Result := (PropInfo^.Default <> Low(Integer)) and VarIsClear(GetVariantProp(Instance, PropInfo));
    tkClass:
      begin
        Value := GetObjectProp(Instance, PropInfo);
        AncestorValue := nil;
        if Valid then
        begin
          AncestorValue := GetObjectProp(Ancestor, PropInfo);
          { The ancestor's component of the same name, owned by the ancestor's root as this one by the root. }
          if (AncestorValue is TComponent) and (Value is TComponent) and (TComponent(AncestorValue).Owner = RootAncestor)
            and (TComponent(Value).Owner = Root) and SameText(TComponent(AncestorValue).Name, TComponent(Value).Name) then
            AncestorValue := Value;
        end;
        if Value = nil then
          Result := AncestorValue = nil
        else if Value is TPersistent then
        begin
          if (Value is TComponent) and not (csSubComponent in TComponent(Value).ComponentStyle) then
            Result := (Value = AncestorValue) or (TComponent(Value).Name = '')
          else
            Result := False;
        end;
      end;
    tkMethod:
      begin
        Method := GetMethodProp(Instance, PropInfo);
        AncestorCode := nil;
        if Valid then
          AncestorCode := GetMethodProp(Ancestor, PropInfo).Code;
        Name := '';
        if Method.Code <> nil then
          Name := Writer.FindMethodName(Method);
        Result := (Method.Code = AncestorCode) or ((Method.Code <> nil) and (Name = ''));
      end;
  end;
end;

{ A property written where it can be read and written (or holds a subcomponent) and its value is not its default:
  an integer (as its type's identifier where IntToIdent knows one), a character, an enumeration's name, a set's
  elements' names, a float, a string, an Int64, a variant; an object nil, a component by its reference, another
  object by its properties' paths, a collection's items after them; an event nil or by its method's name. }
procedure TWriter.WriteProperty(const Instance: TPersistent; PropInfo: PPropInfo);
var
  PropType: PTypeInfo;
  Value: TObject;
  Ordinal: Integer;
  Ident, Reference, SavedPath, Names: string;
  IntToIdent: TIntToIdent;
  OldAncestor: TPersistent;
  Valid: Boolean;
  Method: TMethod;
  Comma: Integer;
  Subcomponent: Boolean;
begin
  if PropInfo^.GetProc = nil then
    Exit;
  Subcomponent := False;
  if PropInfo^.PropType^^.Kind = tkClass then
  begin
    Value := GetObjectProp(Instance, PropInfo);
    Subcomponent := (Value is TComponent) and (csSubComponent in TComponent(Value).ComponentStyle);
  end;
  if (PropInfo^.SetProc = nil) and not Subcomponent then
    Exit;
  if IsDefaultValue(Self, Instance, PropInfo) then
    Exit;
  Valid := AncestorIsValid(FAncestor, FRoot, FRootAncestor);
  PropType := PropInfo^.PropType^;
  case PropType^.Kind of
    tkInteger:
      begin
        Ordinal := GetOrdProp(Instance, PropInfo);
        WritePropName(string(PropInfo^.Name));
        IntToIdent := FindIntToIdent(PropType);
        if Assigned(IntToIdent) and IntToIdent(Ordinal, Ident) then
          WriteIdent(Ident)
        else
          WriteInteger(Ordinal);
      end;
    tkChar, tkWChar:
      begin
        Ordinal := GetOrdProp(Instance, PropInfo);
        WritePropName(string(PropInfo^.Name));
        WriteChar(Char(Ordinal));
      end;
    tkEnumeration:
      begin
        Ordinal := GetOrdProp(Instance, PropInfo);
        WritePropName(string(PropInfo^.Name));
        WriteIdent(GetEnumName(PropType, Ordinal));
      end;
    tkSet:
      begin
        Ordinal := GetOrdProp(Instance, PropInfo);
        WritePropName(string(PropInfo^.Name));
        WriteValue(vaSet);
        Names := SetToString(PropType, Ordinal, False);
        while Names <> '' do
        begin
          Comma := Pos(',', Names);
          if Comma = 0 then
            Comma := Length(Names) + 1;
          WriteUTF8Str(Copy(Names, 1, Comma - 1));
          Delete(Names, 1, Comma);
        end;
        WriteUTF8Str('');
      end;
    tkFloat:
      begin
        WritePropName(string(PropInfo^.Name));
        WriteFloat(GetFloatProp(Instance, PropInfo));
      end;
    tkInt64:
      begin
        WritePropName(string(PropInfo^.Name));
        WriteInteger(GetInt64Prop(Instance, PropInfo));
      end;
    tkString, tkLString, tkWString, tkUString:
      begin
        WritePropName(string(PropInfo^.Name));
        WriteString(GetStrProp(Instance, PropInfo));
      end;
    tkVariant:
      begin
        WritePropName(string(PropInfo^.Name));
        WriteVariant(GetVariantProp(Instance, PropInfo));
      end;
    tkMethod:
      begin
        Method := GetMethodProp(Instance, PropInfo);
        WritePropName(string(PropInfo^.Name));
        if Method.Code = nil then
          WriteValue(vaNil)
        else
          WriteIdent(FindMethodName(Method));
      end;
    tkClass:
      begin
        Value := GetObjectProp(Instance, PropInfo);
        if Value = nil then
        begin
          WritePropName(string(PropInfo^.Name));
          WriteValue(vaNil);
        end
        else if Value is TPersistent then
          if (Value is TComponent) and not (csSubComponent in TComponent(Value).ComponentStyle) then
          begin
            Reference := ComponentReference(TComponent(Value), FLookupRoot);
            if Reference <> '' then
            begin
              WritePropName(string(PropInfo^.Name));
              WriteIdent(Reference);
            end;
          end
          else
          begin
            OldAncestor := FAncestor;
            SavedPath := FPropPath;
            try
              FPropPath := FPropPath + string(PropInfo^.Name) + '.';
              if Valid then
                FAncestor := TPersistent(GetObjectProp(FAncestor, PropInfo));
              WriteProperties(TPersistent(Value));
            finally
              FAncestor := OldAncestor;
              FPropPath := SavedPath;
            end;
            if (Value is TCollection) and (not Valid
              or not CollectionsEqual(TCollection(Value), TCollection(GetObjectProp(FAncestor, PropInfo)), FLookupRoot, FRootAncestor)) then
            begin
              WritePropName(string(PropInfo^.Name));
              SavedPath := FPropPath;
              try
                FPropPath := '';
                WriteCollection(TCollection(Value));
              finally
                FPropPath := SavedPath;
              end;
            end;
          end;
      end;
  end;
end;

{ An instance's published properties in their order, its ancestors' first, then what its DefineProperties defines. }
procedure TWriter.WriteProperties(const Instance: TPersistent);
var
  List: PPropList;
  Count, I: Integer;
begin
  Count := GetPropList(PTypeInfo(Instance.ClassInfo), List);
  if Count > 0 then
    try
      for I := 0 to Count - 1 do
        if (List^[I] <> nil) and IsStoredProp(Instance, List^[I]) then
          WriteProperty(Instance, List^[I]);
    finally
      FreeMem(List);
    end;
  Instance.DefineProperties(Self);
end;

{ A component: its prefix (ffInherited where it is its ancestor's, ffInline for a frame's, ffChildPos where its place
  differs from the ancestor's), its class's name (with its unit's where UseQualifiedNames) and its name, its
  properties, its children (GetChildren); one of the ancestor's with nothing of its own left out. }
procedure TWriter.WriteData(Instance: TComponent);
var
  PreviousPosition, PropertiesPosition: NativeInt;
  OldAncestorList: TList<TComponent>;
  OldAncestorPos, OldChildPos: Integer;
  OldRoot, OldRootAncestor: TComponent;
  Flags: TFilerFlags;
begin
  PreviousPosition := Position;
  Flags := [];
  if csInline in Instance.ComponentState then
  begin
    if (FAncestor <> nil) and (csAncestor in Instance.ComponentState) and (FAncestorList <> nil) then
      Include(Flags, ffInherited)
    else
      Include(Flags, ffInline);
  end
  else if FAncestor <> nil then
    Include(Flags, ffInherited);
  if (FAncestorList <> nil) and (FAncestorPos < FAncestorList.Count)
    and ((FAncestor = nil) or (FAncestorList[FAncestorPos] <> FAncestor)) then
    Include(Flags, ffChildPos);
  WritePrefix(Flags, FChildPos);
  if FUseQualifiedNames then
    WriteUTF8Str(Instance.UnitName + '.' + Instance.ClassName)
  else
    WriteUTF8Str(Instance.ClassName);
  WriteUTF8Str(Instance.Name);
  PropertiesPosition := Position;
  if (FAncestorList <> nil) and (FAncestorPos < FAncestorList.Count) then
  begin
    if FAncestor <> nil then
      Inc(FAncestorPos);
    Inc(FChildPos);
  end;
  WriteProperties(Instance);
  WriteListEnd;
  OldAncestorList := FAncestorList;
  OldAncestorPos := FAncestorPos;
  OldChildPos := FChildPos;
  OldRoot := FRoot;
  OldRootAncestor := FRootAncestor;
  try
    FAncestorList := nil;
    FAncestorPos := 0;
    FChildPos := 0;
    if not IgnoreChildren then
      try
        if FAncestor is TComponent then
        begin
          if csInline in TComponent(FAncestor).ComponentState then
            FRootAncestor := TComponent(FAncestor);
          FAncestorList := TList<TComponent>.Create;
          TComponent(FAncestor).GetChildren(AddAncestor, FRootAncestor);
        end;
        if csInline in Instance.ComponentState then
          FRoot := Instance;
        Instance.GetChildren(WriteComponent, FRoot);
      finally
        FreeAndNil(FAncestorList);
      end;
  finally
    FAncestorList := OldAncestorList;
    FAncestorPos := OldAncestorPos;
    FChildPos := OldChildPos;
    FRoot := OldRoot;
    FRootAncestor := OldRootAncestor;
  end;
  WriteListEnd;
  if (Instance <> FRoot) and (Flags = [ffInherited]) and (Position = PropertiesPosition + 2) then
    Position := PreviousPosition;
end;

procedure TWriter.WriteComponent(Component: TComponent);
var
  OldAncestor: TPersistent;
  OldRootAncestor: TComponent;
  AncestorComponent: TComponent;
  I: Integer;
begin
  if (csDestroying in Component.ComponentState) and (csDesigning in Component.ComponentState) then
    Exit;
  OldAncestor := FAncestor;
  OldRootAncestor := FRootAncestor;
  try
    Include(Component.FComponentState, csWriting);
    for I := 0 to Component.ComponentCount - 1 do
      if csSubComponent in Component.Components[I].ComponentStyle then
        Include(Component.Components[I].FComponentState, csWriting);
    if FAncestorList <> nil then
    begin
      FAncestor := nil;
      for I := 0 to FAncestorList.Count - 1 do
        if SameText(FAncestorList[I].Name, Component.Name) then
        begin
          FAncestor := FAncestorList[I];
          Break;
        end;
    end;
    if Assigned(FOnFindAncestor) and ((FAncestor = nil) or (FAncestor is TComponent)) then
    begin
      AncestorComponent := TComponent(FAncestor);
      FOnFindAncestor(Self, Component, Component.Name, AncestorComponent, FRootAncestor);
      FAncestor := AncestorComponent;
    end;
    Component.WriteState(Self);
    Exclude(Component.FComponentState, csWriting);
    for I := 0 to Component.ComponentCount - 1 do
      if csSubComponent in Component.Components[I].ComponentStyle then
        Exclude(Component.Components[I].FComponentState, csWriting);
  finally
    FAncestor := OldAncestor;
    FRootAncestor := OldRootAncestor;
  end;
end;

procedure TWriter.WriteDescendent(const Root: TComponent; const AAncestor: TComponent);
begin
  FRootAncestor := AAncestor;
  FAncestor := AAncestor;
  FRoot := Root;
  FLookupRoot := Root;
  WriteSignature;
  WriteComponent(Root);
end;

procedure TWriter.WriteRootComponent(const Root: TComponent);
begin
  WriteDescendent(Root, nil);
end;

{ TStream's components, as a root written or read with its signature, and in a Windows resource: a 16-bit .res
  entry's header (an upper-case name of ANSI characters) or a 32-bit one (another name), its size set once the
  component is written (FixupResourceHeader). }

function TStream.ReadComponent(const Instance: TComponent): TComponent;
var
  Reader: TReader;
begin
  Reader := TReader.Create(Self, 4096);
  try
    Result := Reader.ReadRootComponent(Instance);
  finally
    Reader.Free;
  end;
end;

function TStream.ReadComponentRes(const Instance: TComponent): TComponent;
begin
  ReadResHeader;
  Result := ReadComponent(Instance);
end;

procedure TStream.WriteDescendent(const Instance, Ancestor: TComponent);
var
  Writer: TWriter;
begin
  Writer := TWriter.Create(Self, 4096);
  try
    Writer.WriteDescendent(Instance, Ancestor);
  finally
    Writer.Free;
  end;
end;

procedure TStream.WriteComponent(const Instance: TComponent);
begin
  WriteDescendent(Instance, nil);
end;

procedure TStream.WriteDescendentRes(const ResName: string; const Instance, Ancestor: TComponent);
var
  FixupInfo: Integer;
begin
  WriteResourceHeader(ResName, FixupInfo);
  WriteDescendent(Instance, Ancestor);
  FixupResourceHeader(FixupInfo);
end;

procedure TStream.WriteComponentRes(const ResName: string; const Instance: TComponent);
begin
  WriteDescendentRes(ResName, Instance, nil);
end;

const
  { A 32-bit .res file's first, empty entry. }
  EmptyResEntry: array[0..31] of Byte = (0, 0, 0, 0, $20, 0, 0, 0, $FF, $FF, 0, 0, $FF, $FF, 0, 0, 0, 0, 0, 0, 0, 0,
    0, 0, 0, 0, 0, 0, 0, 0, 0, 0);

procedure TStream.WriteResourceHeader(const ResName: string; out FixupInfo: Integer);
var
  Name: string;
  NameBytes, Header: TBytes;
  Count, Size: Integer;
begin
  Name := AnsiUpperCase(ResName);
  NameBytes := TEncoding.UTF8.GetBytes(Name);
  if Length(NameBytes) > Length(ResName) then
  begin
    { A 32-bit entry: its data's size (fixed up), its header's size, RT_RCDATA, the name in UTF-16 (at most 63
      characters), then version, flags ($0000), language (US English) and characteristics. }
    NameBytes := TEncoding.Unicode.GetBytes(Name);
    Count := Length(NameBytes);
    if Count > 126 then
      Count := 126;
    SetLength(NameBytes, Count + 2);
    NameBytes[Count] := 0;
    NameBytes[Count + 1] := 0;
    WriteBuffer(EmptyResEntry, SizeOf(EmptyResEntry));
    FixupInfo := -(Position + 4);
    SetLength(Header, 12 + Length(NameBytes) + 16);
    FillChar(Header[0], Length(Header), 0);
    Size := 12 + Count + 2 + 16;
    Move(Size, Header[4], 4);
    Size := $000AFFFF;
    Move(Size, Header[8], 4);
    Move(NameBytes[0], Header[12], Length(NameBytes));
    Header[12 + Length(NameBytes) + 6] := $09;
    Header[12 + Length(NameBytes) + 7] := $04;
    WriteBuffer(Header, Length(Header));
  end
  else
  begin
    { A 16-bit entry: $FF and RT_RCDATA, the name (at most 64 bytes) and #0, its flags ($1030) and its size (fixed up). }
    Count := Length(NameBytes);
    if Count > 63 then
      Count := 64;
    SetLength(Header, 3 + Count + 1 + 6);
    FillChar(Header[0], Length(Header), 0);
    Header[0] := $FF;
    Header[1] := 10;
    if Count > 0 then
      Move(NameBytes[0], Header[3], Count);
    Header[3 + Count + 1] := $30;
    Header[3 + Count + 2] := $10;
    WriteBuffer(Header, Length(Header));
    FixupInfo := Position;
  end;
end;

procedure TStream.FixupResourceHeader(FixupInfo: Integer);
var
  ImageSize, HeaderSize: Integer;
begin
  if FixupInfo < 0 then
  begin
    ImageSize := Position - (-FixupInfo);
    Position := -FixupInfo;
    ReadBuffer(HeaderSize, 4);
    ImageSize := ImageSize - HeaderSize + 4;
    Position := -FixupInfo - 4;
    WriteBuffer(ImageSize, 4);
    Position := -FixupInfo + ImageSize + HeaderSize - 4;
  end
  else
  begin
    ImageSize := Position - FixupInfo;
    Position := FixupInfo - 4;
    WriteBuffer(ImageSize, 4);
    Position := FixupInfo + ImageSize;
  end;
end;

{ A .res entry's header skipped: a 32-bit file's (after its empty first entry) or a 16-bit one's; EInvalidImage for
  another. }
procedure TStream.ReadResHeader;
var
  Header: TBytes;
  Count, Size, Kind, I: Integer;
begin
  SetLength(Header, 256);
  FillChar(Header[0], 256, 0);
  Count := Read(Header, 0, 255);
  if (Count > Length(EmptyResEntry)) and CompareMem(@EmptyResEntry[0], @Header[0], Length(EmptyResEntry)) then
  begin
    Seek(Length(EmptyResEntry), soBeginning);
    Count := Read(Header, 0, 255);
    Move(Header[8], Kind, 4);
    if Kind <> $000AFFFF then
      raise EInvalidImage.Create(SInvalidImage);
    Move(Header[4], Size, 4);
    Seek(Int64(Size) - Count, soCurrent);
  end
  else if (Header[0] = $FF) and (Header[1] = 10) and (Header[2] = 0) then
  begin
    I := 3;
    while Header[I] <> 0 do
      Inc(I);
    Seek(Int64(I) - 3 + 10 - Count, soCurrent);
  end
  else
    raise EInvalidImage.Create(SInvalidImage);
end;

{ TPersistent, TComponent and TStrings in the streaming. }

procedure TPersistent.DefineProperties(Filer: TFiler);
begin
end;

{ A component's design position, its DesignInfo's low and high words, as Left and Top where they differ from its
  ancestor's (0 without one). }
procedure TComponent.DefineProperties(Filer: TFiler);
var
  Info: Integer;
begin
  Info := 0;
  if Filer.Ancestor is TComponent then
    Info := TComponent(Filer.Ancestor).FDesignInfo;
  Filer.DefineProperty('Left', ReadLeft, WriteLeft, Word(FDesignInfo) <> Word(Info));
  Filer.DefineProperty('Top', ReadTop, WriteTop, Word(Cardinal(FDesignInfo) shr 16) <> Word(Cardinal(Info) shr 16));
end;

procedure TComponent.ReadLeft(Reader: TReader);
begin
  FDesignInfo := Integer((Cardinal(FDesignInfo) and $FFFF0000) or Word(Reader.ReadInteger));
end;

procedure TComponent.ReadTop(Reader: TReader);
begin
  FDesignInfo := Integer((Cardinal(FDesignInfo) and $FFFF) or (Cardinal(Word(Reader.ReadInteger)) shl 16));
end;

procedure TComponent.WriteLeft(Writer: TWriter);
begin
  Writer.WriteInteger(Word(FDesignInfo));
end;

procedure TComponent.WriteTop(Writer: TWriter);
begin
  Writer.WriteInteger(Word(Cardinal(FDesignInfo) shr 16));
end;

procedure TComponent.ReadState(Reader: TReader);
begin
  Reader.ReadData(Self);
end;

procedure TComponent.WriteState(Writer: TWriter);
begin
  Writer.WriteData(Self);
end;

{ A string list's strings as Strings, a list of strings, where it has any (against an ancestor, where they differ). }
procedure TStrings.DefineProperties(Filer: TFiler);
var
  HasData: Boolean;
begin
  if Filer.Ancestor <> nil then
  begin
    HasData := True;
    if Filer.Ancestor is TStrings then
      HasData := not Equals(TStrings(Filer.Ancestor));
  end
  else
    HasData := Count > 0;
  Filer.DefineProperty('Strings', ReadData, WriteData, HasData);
end;

procedure TStrings.ReadData(Reader: TReader);
begin
  Reader.ReadListBegin;
  BeginUpdate;
  try
    Clear;
    while not Reader.EndOfList do
      Add(Reader.ReadString);
  finally
    EndUpdate;
  end;
  Reader.ReadListEnd;
end;

procedure TStrings.WriteData(Writer: TWriter);
var
  I: Integer;
begin
  Writer.WriteListBegin;
  for I := 0 to Count - 1 do
    Writer.WriteString(Get(I));
  Writer.WriteListEnd;
end;

{ TDataModule }

constructor TDataModule.Create(AOwner: TComponent);
begin
  GlobalNameSpace.BeginWrite;
  try
    CreateNew(AOwner);
    if (ClassType <> TDataModule) and not (csDesigning in ComponentState) then
      if not InitInheritedComponent(Self, TDataModule) then
        raise EResNotFound.CreateFmt(SResNotFound, [ClassName]);
  finally
    GlobalNameSpace.EndWrite;
  end;
end;

constructor TDataModule.CreateNew(AOwner: TComponent; Dummy: Integer);
begin
  inherited Create(AOwner);
  if Assigned(AddDataModule) and (Dummy >= 0) then
    AddDataModule(Self);
end;

procedure TDataModule.AfterConstruction;
begin
  DoCreate;
end;

procedure TDataModule.BeforeDestruction;
begin
  GlobalNameSpace.BeginWrite;
  Destroying;
  RemoveFixupReferences(Self, '');
  DoDestroy;
end;

destructor TDataModule.Destroy;
begin
  if not (csDestroying in ComponentState) then
    GlobalNameSpace.BeginWrite;
  try
    if Assigned(RemoveDataModule) then
      RemoveDataModule(Self);
    inherited Destroy;
  finally
    GlobalNameSpace.EndWrite;
  end;
end;

procedure TDataModule.DoCreate;
begin
  if Assigned(FOnCreate) then
    try
      FOnCreate(Self);
    except
      if not HandleCreateException then
        raise;
    end;
end;

procedure TDataModule.DoDestroy;
begin
  if Assigned(FOnDestroy) then
    try
      FOnDestroy(Self);
    except
      if Assigned(ApplicationHandleException) then
        ApplicationHandleException(Self);
    end;
end;

function TDataModule.HandleCreateException: Boolean;
begin
  Result := Assigned(ApplicationHandleException);
  if Result then
    ApplicationHandleException(Self);
end;

{ Its design size as Height and Width (against an ancestor, where they differ), its design offset as HorizontalOffset
  and VerticalOffset where not 0, PixelsPerInch where not 96; an old .dfm's OldCreateOrder read and dropped. }
procedure TDataModule.DefineProperties(Filer: TFiler);
var
  Ancestor: TDataModule;
  WriteHeightToo, WriteWidthToo, WriteHorizontal, WriteVertical: Boolean;
begin
  inherited DefineProperties(Filer);
  Ancestor := nil;
  if Filer.Ancestor is TDataModule then
    Ancestor := TDataModule(Filer.Ancestor);
  if Ancestor <> nil then
  begin
    WriteHeightToo := FDesignSize.Y <> Ancestor.FDesignSize.Y;
    WriteWidthToo := FDesignSize.X <> Ancestor.FDesignSize.X;
    WriteHorizontal := FDesignOffset.X <> Ancestor.FDesignOffset.X;
    WriteVertical := FDesignOffset.Y <> Ancestor.FDesignOffset.Y;
  end
  else
  begin
    WriteHeightToo := True;
    WriteWidthToo := True;
    WriteHorizontal := FDesignOffset.X <> 0;
    WriteVertical := FDesignOffset.Y <> 0;
  end;
  Filer.DefineProperty('Height', ReadHeight, WriteHeight, WriteHeightToo);
  Filer.DefineProperty('HorizontalOffset', ReadHorizontalOffset, WriteHorizontalOffset, WriteHorizontal);
  Filer.DefineProperty('VerticalOffset', ReadVerticalOffset, WriteVerticalOffset, WriteVertical);
  Filer.DefineProperty('Width', ReadWidth, WriteWidth, WriteWidthToo);
  Filer.DefineProperty('OldCreateOrder', IgnoreIdent, nil, False);
  Filer.DefineProperty('PixelsPerInch', ReadPixelsPerInch, WritePixelsPerInch, FPixelsPerInch <> DefaultPixelsPerInch);
end;

procedure TDataModule.IgnoreIdent(Reader: TReader);
begin
  Reader.ReadIdent;
end;

{ Its components without a parent of their own, as the root's children. }
procedure TDataModule.GetChildren(Proc: TGetChildProc; Root: TComponent);
var
  I: Integer;
begin
  inherited GetChildren(Proc, Root);
  if Root = Self then
    for I := 0 to ComponentCount - 1 do
      if not Components[I].HasParent then
        Proc(Components[I]);
end;

procedure TDataModule.ReadHeight(Reader: TReader);
begin
  FDesignSize.Y := Reader.ReadInteger;
end;

procedure TDataModule.ReadWidth(Reader: TReader);
begin
  FDesignSize.X := Reader.ReadInteger;
end;

procedure TDataModule.ReadHorizontalOffset(Reader: TReader);
begin
  FDesignOffset.X := Reader.ReadInteger;
end;

procedure TDataModule.ReadVerticalOffset(Reader: TReader);
begin
  FDesignOffset.Y := Reader.ReadInteger;
end;

procedure TDataModule.ReadPixelsPerInch(Reader: TReader);
begin
  FPixelsPerInch := Reader.ReadInteger;
end;

procedure TDataModule.WriteHeight(Writer: TWriter);
begin
  Writer.WriteInteger(FDesignSize.Y);
end;

procedure TDataModule.WriteWidth(Writer: TWriter);
begin
  Writer.WriteInteger(FDesignSize.X);
end;

procedure TDataModule.WriteHorizontalOffset(Writer: TWriter);
begin
  Writer.WriteInteger(FDesignOffset.X);
end;

procedure TDataModule.WriteVerticalOffset(Writer: TWriter);
begin
  Writer.WriteInteger(FDesignOffset.Y);
end;

procedure TDataModule.WritePixelsPerInch(Writer: TWriter);
begin
  Writer.WriteInteger(FPixelsPerInch);
end;

{ Window procedures of methods (TO-DO-PAS "System.Classes for the VCL: Window Procedures of Methods"). An object instance
  is a window procedure of a few instructions that puts the instance's address where the window's handle was (RCX, the
  first argument; a method's TMessage has no window) and jumps to StdWndProc, which calls the instance's method. The
  instances are made in pages of executable memory, those not in use kept in a list, under a lock. }
{$IFDEF MSWINDOWS}
type
  PObjectInstance = ^TObjectInstance;
  TObjectInstance = record
    Code: array[0..23] of Byte;
    Method: TWndMethod;
    Next: PObjectInstance;
  end;

const
  ObjectInstancePage = 4096;
  SOutOfObjectInstances = 'Out of system resources';
  UtilWindowClassName = 'TPUtilWindow';

var
  FreeObjectInstances: PObjectInstance;
  ObjectInstancesLock: TObject;

function StdWndProc(Instance: PObjectInstance; Msg: UINT; WParam: WPARAM; LParam: LPARAM): LRESULT; stdcall;
var
  Message: TMessage;
begin
  Message.Msg := Msg;
  Message.WParam := WParam;
  Message.LParam := LParam;
  Message.Result := 0;
  Instance^.Method(Message);
  Result := Message.Result;
end;
{$ELSE}
var
  ObjectInstancesLock: TObject;
{$ENDIF}

{$IFDEF POSIX}
function MakeObjectInstance(const AMethod: TWndMethod): Pointer;
begin
  Result := nil;
end;

procedure FreeObjectInstance(ObjectInstance: Pointer);
begin
end;

function AllocateHWnd(const AMethod: TWndMethod): HWND;
begin
  Result := 0;
end;

procedure DeallocateHWnd(Wnd: HWND);
begin
end;
{$ELSE}
function MakeObjectInstance(const AMethod: TWndMethod): Pointer;
var
  Page: Pointer;
  Instance: PObjectInstance;
  {$IFDEF CPUX86}
  Address32: Cardinal;
  {$ELSE}
  Address: UInt64;
  {$ENDIF}
  I: Integer;
begin
  TMonitor.Enter(ObjectInstancesLock);
  try
    if FreeObjectInstances = nil then
    begin
      Page := VirtualAlloc(nil, ObjectInstancePage, MEM_COMMIT or MEM_RESERVE, PAGE_EXECUTE_READWRITE);
      if Page = nil then
        raise EOutOfResources.Create(SOutOfObjectInstances);
      for I := ObjectInstancePage div SizeOf(TObjectInstance) - 1 downto 0 do
      begin
        Instance := PObjectInstance(NativeUInt(Page) + NativeUInt(I) * SizeOf(TObjectInstance));
        Instance^.Next := FreeObjectInstances;
        FreeObjectInstances := Instance;
      end;
    end;
    Instance := FreeObjectInstances;
    FreeObjectInstances := Instance^.Next;
  finally
    TMonitor.Exit(ObjectInstancesLock);
  end;
  {$IFDEF CPUX86}
  { mov dword ptr [esp+4], Instance; mov eax, StdWndProc; jmp eax; then int3s to the method. }
  Instance^.Code[0] := $C7;
  Instance^.Code[1] := $44;
  Instance^.Code[2] := $24;
  Instance^.Code[3] := $04;
  Address32 := Cardinal(NativeUInt(Instance));
  Move(Address32, Instance^.Code[4], 4);
  Instance^.Code[8] := $B8;
  Address32 := Cardinal(NativeUInt(@StdWndProc));
  Move(Address32, Instance^.Code[9], 4);
  Instance^.Code[13] := $FF;
  Instance^.Code[14] := $E0;
  for I := 15 to 23 do
    Instance^.Code[I] := $CC;
  {$ELSE}
  { mov rcx, Instance; mov rax, StdWndProc; jmp rax; then int3s to the method. }
  Instance^.Code[0] := $48;
  Instance^.Code[1] := $B9;
  Address := UInt64(Instance);
  Move(Address, Instance^.Code[2], 8);
  Instance^.Code[10] := $48;
  Instance^.Code[11] := $B8;
  Address := UInt64(@StdWndProc);
  Move(Address, Instance^.Code[12], 8);
  Instance^.Code[20] := $FF;
  Instance^.Code[21] := $E0;
  Instance^.Code[22] := $CC;
  Instance^.Code[23] := $CC;
  {$ENDIF}
  Instance^.Method := AMethod;
  Instance^.Next := nil;
  FlushInstructionCache(GetCurrentProcess, Instance, SizeOf(Instance^.Code));
  Result := Instance;
end;

procedure FreeObjectInstance(ObjectInstance: Pointer);
var
  Instance: PObjectInstance;
begin
  if ObjectInstance = nil then
    Exit;
  Instance := ObjectInstance;
  Instance^.Method := nil;
  TMonitor.Enter(ObjectInstancesLock);
  try
    Instance^.Next := FreeObjectInstances;
    FreeObjectInstances := Instance;
  finally
    TMonitor.Exit(ObjectInstancesLock);
  end;
end;

{ The hidden windows' class, TPUtilWindow as Delphi names it, whose procedure is DefWindowProc: registered again where
  another procedure has its name. }
function AllocateHWnd(const AMethod: TWndMethod): HWND;
var
  WindowClass, Registered: TWndClass;
  IsRegistered: Boolean;
begin
  IsRegistered := GetClassInfo(HInstance, UtilWindowClassName, Registered);
  if not IsRegistered or (Registered.lpfnWndProc <> @DefWindowProc) then
  begin
    if IsRegistered then
      Winapi.Windows.UnregisterClass(UtilWindowClassName, HInstance);
    FillChar(WindowClass, SizeOf(WindowClass), 0);
    WindowClass.lpfnWndProc := @DefWindowProc;
    WindowClass.hInstance := HInstance;
    WindowClass.lpszClassName := UtilWindowClassName;
    Winapi.Windows.RegisterClass(WindowClass);
  end;
  Result := CreateWindowEx(WS_EX_TOOLWINDOW, UtilWindowClassName, '', WS_POPUP, 0, 0, 0, 0, 0, 0, HInstance, nil);
  if Assigned(AMethod) then
    SetWindowLongPtr(Result, GWL_WNDPROC, LONG_PTR(MakeObjectInstance(AMethod)));
end;

procedure DeallocateHWnd(Wnd: HWND);
var
  Instance: Pointer;
begin
  Instance := Pointer(GetWindowLongPtr(Wnd, GWL_WNDPROC));
  DestroyWindow(Wnd);
  if Instance <> @DefWindowProc then
    FreeObjectInstance(Instance);
end;
{$ENDIF}

{ TBaseAsyncResult }

const
  { TBaseAsyncResult's flags: its call completed, ran on the thread that invoked it, was invoked, was cancelled. }
  AsyncCompleted = 1;
  AsyncSynchronous = 2;
  AsyncInvoked = 4;
  AsyncCancelled = 8;

constructor TBaseAsyncResult.Create;
begin
  raise ENoConstructException.CreateFmt(SNoConstruct, [ClassName]);
end;

constructor TBaseAsyncResult.Create(const AContext: TObject);
begin
  inherited Create;
  FContext := AContext;
end;

destructor TBaseAsyncResult.Destroy;
begin
  if (FFlags and (AsyncCompleted or AsyncSynchronous) = 0) and (FFlags and AsyncInvoked <> 0) then
  begin
    Cancel;
    WaitForCompletion;
  end;
  FAsyncHandle.Free;
  { Any object the invoked code raised, a C# exception among them, which TObject's Free cannot free (System's _FreeObject). }
  _FreeObject(FInvokingException);
  inherited;
end;

procedure TBaseAsyncResult.SetFlags(Flags: Integer);
var
  Old: Integer;
begin
  repeat
    Old := FFlags;
  until AtomicCmpExchange(FFlags, Old or Flags, Old) = Old;
end;

function TBaseAsyncResult.GetAsyncContext: TObject;
begin
  Result := FContext;
end;

function TBaseAsyncResult.GetAsyncWaitEvent: TMultiWaitEvent;
begin
  if FAsyncHandle = nil then
  begin
    TMonitor.Enter(Self);
    try
      if FAsyncHandle = nil then
        FAsyncHandle := TMultiWaitEvent.Create;
    finally
      TMonitor.Exit(Self);
    end;
    { Complete sets the event where it was made before the call completed; one made since is set here. }
    if GetIsCompleted then
      FAsyncHandle.SetEvent;
  end;
  Result := FAsyncHandle;
end;

function TBaseAsyncResult.GetCompletedSynchronously: Boolean;
begin
  Result := FFlags and AsyncSynchronous <> 0;
end;

function TBaseAsyncResult.GetIsCompleted: Boolean;
begin
  Result := FFlags and AsyncCompleted <> 0;
end;

function TBaseAsyncResult.GetIsCancelled: Boolean;
begin
  Result := FFlags and AsyncCancelled <> 0;
end;

procedure TBaseAsyncResult.Complete;
begin
  SetFlags(AsyncCompleted);
  if FAsyncHandle <> nil then
    FAsyncHandle.SetEvent;
end;

procedure TBaseAsyncResult.DoAsyncDispatch;
begin
  if FInvokingThread = GetCurrentThreadId then
    SetFlags(AsyncSynchronous);
  try
    try
      try
        AsyncDispatch;
      except
        if FFlags and AsyncSynchronous <> 0 then
          raise;
        FInvokingException := AcquireExceptionObject;
      end;
    finally
      Complete;
    end;
  finally
    { Invoke's reference, which kept the result until its call completed. }
    _Release;
  end;
end;

procedure TBaseAsyncResult.Schedule;
begin
  TThread.Queue(nil, DoAsyncDispatch);
end;

function TBaseAsyncResult.DoCancel: Boolean;
begin
  Result := False;
end;

function TBaseAsyncResult.Cancel: Boolean;
begin
  Result := (FFlags and (AsyncCancelled or AsyncCompleted) <> AsyncCancelled) and DoCancel;
  if Result then
    SetFlags(AsyncCancelled);
end;

function TBaseAsyncResult.Invoke: IAsyncResult;
begin
  SetFlags(AsyncInvoked);
  FInvokingThread := GetCurrentThreadId;
  _AddRef;
  Result := Self;
  Schedule;
end;

procedure TBaseAsyncResult.WaitForCompletion;
var
  Raised: TObject;
begin
  if FFlags and (AsyncCompleted or AsyncSynchronous) = 0 then
    AsyncWaitEvent.WaitFor(INFINITE);
  TMonitor.Enter(Self);
  Raised := FInvokingException;
  FInvokingException := nil;
  TMonitor.Exit(Self);
  if Raised <> nil then
    raise Raised;
end;

class procedure TBaseAsyncResult.Dispatch(const AsyncResult: TBaseAsyncResult);
begin
  AsyncResult.DoAsyncDispatch;
end;

{ TComponent's asynchronous calls }

constructor TComponent.TComponentAsyncResult.Create(const AContext: TObject; const AComponent: TComponent);
begin
  inherited Create(AContext);
  FComponent := AComponent;
end;

procedure TComponent.TComponentAsyncResult.Schedule;
begin
  FComponent.AsyncSchedule(Self);
  FComponent := nil;
end;

constructor TComponent.TAsyncConstArrayResult.Create(const AContext: TObject; const AComponent: TComponent; const Params: array of const);
var
  I: Integer;
begin
  inherited Create(AContext, AComponent);
  { The call runs later, where the caller's parameters may be gone: what their pointers reach is copied with them, into
    memory of New, and a PChar's or a PWideChar's characters become a string, as Delphi's copy (TValues) makes them. }
  SetLength(FParams, Length(Params));
  for I := 0 to High(Params) do
  begin
    FParams[I] := Params[I];
    case Params[I].VType of
      vtExtended:
        begin
          New(FParams[I].VExtended);
          FParams[I].VExtended^ := Params[I].VExtended^;
        end;
      vtCurrency:
        begin
          New(FParams[I].VCurrency);
          FParams[I].VCurrency^ := Params[I].VCurrency^;
        end;
      vtInt64:
        begin
          New(FParams[I].VInt64);
          FParams[I].VInt64^ := Params[I].VInt64^;
        end;
      vtString:
        begin
          New(FParams[I].VString);
          Move(Params[I].VString^, FParams[I].VString^, Length(Params[I].VString^) + 1);
        end;
      vtVariant:
        begin
          New(FParams[I].VVariant);
          FParams[I].VVariant^ := Params[I].VVariant^;
        end;
      vtPChar:
        begin
          FParams[I].VType := vtUnicodeString;
          FParams[I].VUnicodeString := string(AnsiString(Params[I].VPChar));
          FParams[I].VPChar := nil;
        end;
      vtPWideChar:
        begin
          FParams[I].VType := vtUnicodeString;
          FParams[I].VUnicodeString := string(Params[I].VPWideChar);
          FParams[I].VPWideChar := nil;
        end;
    end;
  end;
end;

destructor TComponent.TAsyncConstArrayResult.Destroy;
var
  I: Integer;
begin
  for I := 0 to High(FParams) do
    case FParams[I].VType of
      vtExtended: Dispose(FParams[I].VExtended);
      vtCurrency: Dispose(FParams[I].VCurrency);
      vtInt64: Dispose(FParams[I].VInt64);
      vtString: Dispose(FParams[I].VString);
      vtVariant: Dispose(FParams[I].VVariant);
    end;
  inherited;
end;

constructor TComponent.TAsyncConstArrayProcResult.Create(const AAsyncProcedure: TAsyncConstArrayProc; const AContext: TObject; const AComponent: TComponent; const Params: array of const);
begin
  inherited Create(AContext, AComponent, Params);
  FAsyncProcedure := AAsyncProcedure;
end;

procedure TComponent.TAsyncConstArrayProcResult.AsyncDispatch;
begin
  FAsyncProcedure(FParams);
end;

constructor TComponent.TAsyncConstArrayFuncResult<TResult>.Create(const AAsyncFunction: TAsyncConstArrayFunc<TResult>; const AContext: TObject; const AComponent: TComponent; const Params: array of const);
begin
  inherited Create(AContext, AComponent, Params);
  FAsyncFunction := AAsyncFunction;
end;

procedure TComponent.TAsyncConstArrayFuncResult<TResult>.AsyncDispatch;
begin
  FRetVal := FAsyncFunction(FParams);
end;

function TComponent.TAsyncConstArrayFuncResult<TResult>.GetRetVal: TResult;
begin
  WaitForCompletion;
  Result := FRetVal;
end;

constructor TComponent.TAsyncConstArrayProcedureResult.Create(const AAsyncProcedure: TAsyncConstArrayProcedureEvent; const AContext: TObject; const AComponent: TComponent; const Params: array of const);
begin
  inherited Create(AContext, AComponent, Params);
  FAsyncProcedure := AAsyncProcedure;
end;

procedure TComponent.TAsyncConstArrayProcedureResult.AsyncDispatch;
begin
  FAsyncProcedure(Self, FParams);
end;

constructor TComponent.TAsyncConstArrayFunctionResult.Create(const AAsyncFunction: TAsyncConstArrayFunctionEvent; const AContext: TObject; const AComponent: TComponent; const Params: array of const);
begin
  inherited Create(AContext, AComponent, Params);
  FAsyncFunction := AAsyncFunction;
end;

procedure TComponent.TAsyncConstArrayFunctionResult.AsyncDispatch;
begin
  FAsyncFunction(Self, FRetVal, FParams);
end;

function TComponent.TAsyncConstArrayFunctionResult.GetRetVal: TObject;
begin
  WaitForCompletion;
  Result := FRetVal;
end;

constructor TComponent.TAsyncProcedureResult.Create(const AAsyncProcedure: TProc; const AContext: TObject; const AComponent: TComponent);
begin
  if not Assigned(AAsyncProcedure) then
    raise EArgumentNilException.Create(SArgumentNil);
  inherited Create(AContext, AComponent);
  FAsyncProcedure := AAsyncProcedure;
end;

procedure TComponent.TAsyncProcedureResult.AsyncDispatch;
begin
  FAsyncProcedure();
end;

constructor TComponent.TAsyncFunctionResult<TResult>.Create(const AAsyncFunction: TFunc<TResult>; const AContext: TObject; const AComponent: TComponent);
begin
  inherited Create(AContext, AComponent);
  FAsyncFunction := AAsyncFunction;
end;

procedure TComponent.TAsyncFunctionResult<TResult>.AsyncDispatch;
begin
  FRetVal := FAsyncFunction();
end;

function TComponent.TAsyncFunctionResult<TResult>.GetRetVal: TResult;
begin
  WaitForCompletion;
  Result := FRetVal;
end;

constructor TComponent.TAsyncProcedureResultEvent.Create(const AAsyncProcedure: TAsyncProcedureEvent; const AContext: TObject; const AComponent: TComponent);
begin
  inherited Create(AContext, AComponent);
  FAsyncProcedure := AAsyncProcedure;
end;

procedure TComponent.TAsyncProcedureResultEvent.AsyncDispatch;
begin
  FAsyncProcedure(Self);
end;

constructor TComponent.TAsyncFunctionResultEvent.Create(const AAsyncFunction: TAsyncFunctionEvent; const AContext: TObject; const AComponent: TComponent);
begin
  inherited Create(AContext, AComponent);
  FAsyncFunction := AAsyncFunction;
end;

procedure TComponent.TAsyncFunctionResultEvent.AsyncDispatch;
begin
  FAsyncFunction(Self, FRetVal);
end;

function TComponent.TAsyncFunctionResultEvent.GetRetVal: TObject;
begin
  WaitForCompletion;
  Result := FRetVal;
end;

procedure TComponent.AsyncSchedule(const ASyncResult: TBaseAsyncResult);
begin
  if csDestroying in FComponentState then
    raise EInvalidOperation.Create(SBeginInvokeDestroying);
  TThread.Queue(nil, ASyncResult.DoAsyncDispatch);
end;

function TComponent.BeginInvoke(const AProc: TProc; const AContext: TObject): IAsyncResult;
begin
  Result := TAsyncProcedureResult.Create(AProc, AContext, Self).Invoke;
end;

function TComponent.BeginInvoke(const AProc: TAsyncProcedureEvent; const AContext: TObject): IAsyncResult;
begin
  Result := TAsyncProcedureResultEvent.Create(AProc, AContext, Self).Invoke;
end;

function TComponent.BeginInvoke<TResult>(const AFunc: TFunc<TResult>; const AContext: TObject): IAsyncResult;
begin
  Result := TAsyncFunctionResult<TResult>.Create(AFunc, AContext, Self).Invoke;
end;

function TComponent.BeginInvoke(const AProc: TAsyncConstArrayProc; const Params: array of const; const AContext: TObject): IAsyncResult;
begin
  Result := TAsyncConstArrayProcResult.Create(AProc, AContext, Self, Params).Invoke;
end;

function TComponent.BeginInvoke<TResult>(const AFunc: TAsyncConstArrayFunc<TResult>; const Params: array of const; const AContext: TObject): IAsyncResult;
begin
  Result := TAsyncConstArrayFuncResult<TResult>.Create(AFunc, AContext, Self, Params).Invoke;
end;

function TComponent.BeginInvoke(const AProc: TAsyncConstArrayProcedureEvent; const Params: array of const; const AContext: TObject): IAsyncResult;
begin
  Result := TAsyncConstArrayProcedureResult.Create(AProc, AContext, Self, Params).Invoke;
end;

function TComponent.BeginInvoke(const AFunc: TAsyncConstArrayFunctionEvent; const Params: array of const; const AContext: TObject): IAsyncResult;
begin
  Result := TAsyncConstArrayFunctionResult.Create(AFunc, AContext, Self, Params).Invoke;
end;

function TComponent.BeginInvoke(const AFunc: TAsyncFunctionEvent; const AContext: TObject): IAsyncResult;
begin
  Result := TAsyncFunctionResultEvent.Create(AFunc, AContext, Self).Invoke;
end;

procedure TComponent.EndInvoke(const ASyncResult: IAsyncResult);
begin
  (ASyncResult as TBaseAsyncResult).WaitForCompletion;
end;

function TComponent.EndInvoke<TResult>(const AsyncResult: IAsyncResult): TResult;
var
  Async: TObject;
begin
  Async := AsyncResult as TObject;
  if Async is TAsyncFunctionResult<TResult> then
    Result := TAsyncFunctionResult<TResult>(Async).GetRetVal
  else
    Result := (Async as TAsyncConstArrayFuncResult<TResult>).GetRetVal;
end;

function TComponent.EndFunctionInvoke(const AsyncResult: IAsyncResult): TObject;
var
  Async: TObject;
begin
  Async := AsyncResult as TObject;
  if Async is TAsyncFunctionResultEvent then
    Result := TAsyncFunctionResultEvent(Async).GetRetVal
  else
    Result := (Async as TAsyncConstArrayFunctionResult).GetRetVal;
end;

{ TLoginCredentialService }

constructor TLoginCredentialService.TLoginCredentialEventObject.Create(const NewHandler: TLoginCredentialEvent);
begin
  inherited Create;
  Handler := NewHandler;
end;

constructor TLoginCredentialService.TLoginFuncProxy.Create(const ALoginFunc: TLoginFunc);
begin
  inherited Create;
  FLoginFunc := ALoginFunc;
end;

procedure TLoginCredentialService.TLoginFuncProxy.LoginEvent(Sender: TObject; const Username, Password, Domain: string; var Handled: Boolean);
begin
  Handled := FLoginFunc(Username, Password, Domain);
end;

class constructor TLoginCredentialService.Create;
begin
  FLoginHandlers := TStringList.Create;
end;

class destructor TLoginCredentialService.Destroy;
var
  I: Integer;
begin
  for I := 0 to FLoginHandlers.Count - 1 do
    FLoginHandlers.Objects[I].Free;
  FreeAndNil(FLoginHandlers);
end;

class function TLoginCredentialService.IndexOfHandler(const Context: TLoginCredentialEvent): Integer;
begin
  Result := FLoginHandlers.Count - 1;
  while (Result >= 0) and (TMethod(TLoginCredentialEventObject(FLoginHandlers.Objects[Result]).Handler) <> TMethod(Context)) do
    Dec(Result);
end;

class procedure TLoginCredentialService.RegisterLoginHandler(const Context: string; const HandlerEvent: TLoginCredentialEvent);
var
  Index: Integer;
begin
  Index := IndexOfHandler(HandlerEvent);
  if (Index < 0) or not SameText(FLoginHandlers[Index], Context) then
    FLoginHandlers.AddObject(Context, TLoginCredentialEventObject.Create(HandlerEvent));
end;

class procedure TLoginCredentialService.UnregisterLoginHandler(const Context: string; const HandlerEvent: TLoginCredentialEvent);
var
  I: Integer;
begin
  for I := FLoginHandlers.Count - 1 downto 0 do
    if SameText(FLoginHandlers[I], Context) and (TMethod(TLoginCredentialEventObject(FLoginHandlers.Objects[I]).Handler) = TMethod(HandlerEvent)) then
    begin
      FLoginHandlers.Objects[I].Free;
      FLoginHandlers.Delete(I);
      Exit;
    end;
end;

class function TLoginCredentialService.GetLoginCredentialEvent(const Context: string): TLoginCredentialEvent;
var
  I: Integer;
begin
  for I := FLoginHandlers.Count - 1 downto 0 do
    if SameText(FLoginHandlers[I], Context) then
    begin
      Result := TLoginCredentialEventObject(FLoginHandlers.Objects[I]).Handler;
      Exit;
    end;
  for I := FLoginHandlers.Count - 1 downto 0 do
    if FLoginHandlers[I] = Default then
    begin
      Result := TLoginCredentialEventObject(FLoginHandlers.Objects[I]).Handler;
      Exit;
    end;
  Result := nil;
end;

class function TLoginCredentialService.GetLoginCredentials(const Context: string; Sender: TObject; const Callback: TLoginEvent): Boolean;
var
  Handler: TLoginCredentialEvent;
begin
  Handler := GetLoginCredentialEvent(Context);
  if not Assigned(Handler) then
    raise ELoginCredentialError.Create(SServiceNotFound);
  Result := True;
  Handler(Sender, Callback, Result);
end;

class function TLoginCredentialService.GetLoginCredentials(const Context: string; const Callback: TLoginFunc): Boolean;
var
  Proxy: TLoginFuncProxy;
begin
  Proxy := TLoginFuncProxy.Create(Callback);
  try
    Result := GetLoginCredentials(Context, Proxy, Proxy.LoginEvent);
  finally
    Proxy.Free;
  end;
end;

class function TLoginCredentialService.GetLoginCredentials(const Context: string; var Username, Password: string): Boolean;
var
  Domain: string;
begin
  Result := GetLoginCredentials(Context, Username, Password, Domain);
end;

class function TLoginCredentialService.GetLoginCredentials(const Context: string; var Username, Password, Domain: string): Boolean;
var
  GivenUsername, GivenPassword, GivenDomain: string;
begin
  Result := GetLoginCredentials(Context,
    function (const AUsername, APassword, ADomain: string): Boolean
    begin
      GivenUsername := AUsername;
      GivenPassword := APassword;
      GivenDomain := ADomain;
      Result := True;
    end);
  if Result then
  begin
    Username := GivenUsername;
    Password := GivenPassword;
    Domain := GivenDomain;
  end;
end;


initialization
  SyncEvent := CreateEventW(nil, True, False, nil);
  ClassGroupsLock := TObject.Create;
  GlobalNameSpace := TMultiReadExclusiveWriteSynchronizer.Create;
  GlobalFixupList := TThreadList.Create;
  ObjectInstancesLock := TObject.Create;

finalization
  MainExternalThread.Free;
  CloseHandle(SyncEvent);
  for var Group in ClassGroups do
    Group.Free;
  ClassGroupsLock.Free;
  RemoveFixupReferences(nil, '');
  FreeAndNil(GlobalFixupList);
  GlobalNameSpace := nil;
  ObjectInstancesLock.Free;

end.
