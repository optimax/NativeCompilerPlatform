unit System.SyncObjs;

{ Delphi's System.SyncObjs, as far as Native Pascal has it (TO-DO-PAS "Native Pascal: Threads"): the objects threads
  synchronize with. TCriticalSection, Windows' critical section, which one thread at a time holds, recursively; TEvent,
  Windows' event, set and reset by hand or reset by a wait it ends; TMutex and TSemaphore, Windows' own; WaitFor's
  result as TWaitResult, System.Types'; TInterlocked, the System unit's atomic operations as class functions. TMonitor is the System
  unit's. TSpinLock, TLightweightEvent, TLightweightSemaphore and TCountdownEvent (TO-DO-PAS "Native Pascal:
  System.Threading and the Remaining Synchronization Objects") wait in the process, on Windows' slim reader/writer lock
  and condition variable, or by spinning, not on objects of the system. Written for Native Pascal: nothing in it is copied from Delphi's or Free Pascal's run-time libraries. }

interface

uses
  System.Types, System.SysUtils;

type
  { System.Types' TWaitResult and its values, which Delphi's System.SyncObjs names as well. }
  TWaitResult = System.Types.TWaitResult;

const
  wrSignaled = System.Types.wrSignaled;
  wrTimeout = System.Types.wrTimeout;
  wrAbandoned = System.Types.wrAbandoned;
  wrError = System.Types.wrError;
  wrIOCompletion = System.Types.wrIOCompletion;

type
  ESyncObjectException = class(Exception);

  { Windows' CRITICAL_SECTION, which TCriticalSection holds. }
  TRTLCriticalSection = record
    DebugInfo: Pointer;
    LockCount: Integer;
    RecursionCount: Integer;
    OwningThread: THandle;
    LockSemaphore: THandle;
    SpinCount: NativeUInt;
  end;

  { An object threads synchronize with: Acquire waits for it (WaitFor without end), Release lets it go. }
  TSynchroObject = class
  public
    procedure Acquire; virtual;
    procedure Release; virtual;
    function WaitFor(Timeout: Cardinal = INFINITE): TWaitResult; virtual;
  end;

  { One of Windows' objects to wait on, by its handle, which Destroy closes. WaitFor's result is wrError where Windows
    failed, its error then LastError. }
  THandleObject = class(TSynchroObject)
  protected
    FHandle: THandle;
    FLastError: Integer;
  public
    destructor Destroy; override;
    function WaitFor(Timeout: Cardinal = INFINITE): TWaitResult; override;
    property LastError: Integer read FLastError;
    property Handle: THandle read FHandle;
  end;

  { Windows' event: set until it is reset where it is reset by hand (ManualReset), else until a wait it ends. Create with
    no arguments makes one reset by hand and not set. A name makes or opens the system's event of that name. }
  TEvent = class(THandleObject)
  public
    constructor Create(EventAttributes: Pointer; ManualReset, InitialState: Boolean; const Name: string;
      UseCOMWait: Boolean = False); overload;
    constructor Create(UseCOMWait: Boolean = False); overload;
    procedure SetEvent;
    procedure ResetEvent;
  end;

  TSimpleEvent = class(TEvent);

  { Windows' mutex, which one thread at a time holds, recursively, across processes where it has a name. }
  TMutex = class(THandleObject)
  public
    constructor Create(UseCOMWait: Boolean = False); overload;
    constructor Create(MutexAttributes: Pointer; InitialOwner: Boolean; const Name: string; UseCOMWait: Boolean = False); overload;
    procedure Acquire; override;
    procedure Release; override;
  end;

  { Windows' semaphore: a count that Acquire takes one of, waiting while it is 0, and Release gives back. Create with no
    arguments makes one of count 1 and greatest count 1. }
  TSemaphore = class(THandleObject)
  public
    constructor Create(UseCOMWait: Boolean = False); overload;
    constructor Create(SemaphoreAttributes: Pointer; AInitialCount, AMaximumCount: Integer; const Name: string;
      UseCOMWait: Boolean = False); overload;
    procedure Acquire; override;
    procedure Release; override;
  end;

  { Windows' critical section: one thread at a time holds it, recursively (Acquire or Enter, Release or Leave);
    TryEnter holds it where no other thread does. }
  TCriticalSection = class(TSynchroObject)
  protected
    FSection: TRTLCriticalSection;
  public
    constructor Create;
    destructor Destroy; override;
    procedure Acquire; override;
    procedure Release; override;
    function TryEnter: Boolean;
    procedure Enter;
    procedure Leave;
  end;

  { The System unit's atomic operations: Increment, Decrement and Add give the new value, Exchange and CompareExchange
    the old one, Read the value. CompareExchange stores Value where Target holds Comparand, comparing a real's or a
    Boolean's bytes, as Delphi's, and of a class T too (TO-DO-PAS "Native Pascal: The Run-Time Library's Overloads the VCL
    Calls"); Succeeded is whether it stored. Exchange of a class T exchanges a T, whose arguments give T one class (TO-DO-PAS
    "Native Pascal: TInterlocked.Exchange<T: class>"). }
  TInterlocked = class sealed
  public
    class function Increment(var Target: Integer): Integer; overload; static;
    class function Increment(var Target: Int64): Int64; overload; static;
    class function Decrement(var Target: Integer): Integer; overload; static;
    class function Decrement(var Target: Int64): Int64; overload; static;
    class function Add(var Target: Integer; Increment: Integer): Integer; overload; static;
    class function Add(var Target: Int64; Increment: Int64): Int64; overload; static;
    class function Exchange(var Target: Integer; Value: Integer): Integer; overload; static;
    class function Exchange(var Target: Int64; Value: Int64): Int64; overload; static;
    class function Exchange(var Target: Pointer; Value: Pointer): Pointer; overload; static;
    class function Exchange(var Target: TObject; Value: TObject): TObject; overload; static;
    class function Exchange<T: class>(var Target: T; Value: T): T; overload; static;
    class function CompareExchange(var Target: Pointer; Value, Comparand: Pointer): Pointer; overload; static;
    class function CompareExchange(var Target: Pointer; Value, Comparand: Pointer; out Succeeded: Boolean): Pointer; overload; static;
    class function CompareExchange(var Target: Integer; Value, Comparand: Integer): Integer; overload; static;
    class function CompareExchange(var Target: Integer; Value, Comparand: Integer; out Succeeded: Boolean): Integer; overload; static;
    class function CompareExchange(var Target: Cardinal; Value, Comparand: Cardinal): Cardinal; overload; static;
    class function CompareExchange(var Target: Cardinal; Value, Comparand: Cardinal; out Succeeded: Boolean): Cardinal; overload; static;
    class function CompareExchange(var Target: Int64; Value, Comparand: Int64): Int64; overload; static;
    class function CompareExchange(var Target: Int64; Value, Comparand: Int64; out Succeeded: Boolean): Int64; overload; static;
    class function CompareExchange(var Target: UInt64; Value, Comparand: UInt64): UInt64; overload; static;
    class function CompareExchange(var Target: UInt64; Value, Comparand: UInt64; out Succeeded: Boolean): UInt64; overload; static;
    class function CompareExchange(var Target: TObject; Value, Comparand: TObject): TObject; overload; static;
    class function CompareExchange(var Target: TObject; Value, Comparand: TObject; out Succeeded: Boolean): TObject; overload; static;
    class function CompareExchange(var Target: Double; Value, Comparand: Double): Double; overload; static;
    class function CompareExchange(var Target: Double; Value, Comparand: Double; out Succeeded: Boolean): Double; overload; static;
    class function CompareExchange(var Target: Single; Value, Comparand: Single): Single; overload; static;
    class function CompareExchange(var Target: Single; Value, Comparand: Single; out Succeeded: Boolean): Single; overload; static;
    class function CompareExchange(var Target: Boolean; Value, Comparand: Boolean): Boolean; overload; static;
    class function CompareExchange(var Target: Boolean; Value, Comparand: Boolean; out Succeeded: Boolean): Boolean; overload; static;
    class function CompareExchange<T: class>(var Target: T; Value, Comparand: T): T; overload; static;
    class function CompareExchange<T: class>(var Target: T; Value, Comparand: T; out Succeeded: Boolean): T; overload; static;
    class function Read(var Target: Int64): Int64; static;
  end;

  { A lock taken by spinning, not by waiting on Windows' objects, for what is held a short time: Enter spins until it
    takes the lock, TryEnter takes it where it is free (spinning up to Timeout milliseconds), Exit lets it go. Where
    Create enables thread tracking, the thread holding it cannot take it again (ELockRecursionException) and only that
    thread can let it go (ESyncObjectException). A record, as Delphi's: not to be copied while it is held. }
  TSpinLock = record
  private
    FLock: Integer;
    FOwner: Cardinal;
    FTracking: Boolean;
    function GetIsLocked: Boolean;
    function GetIsLockedByCurrentThread: Boolean;
  public
    constructor Create(EnableThreadTracking: Boolean);
    procedure Enter;
    procedure Exit(PublishNow: Boolean = True);
    function TryEnter: Boolean; overload;
    function TryEnter(Timeout: Cardinal): Boolean; overload;
    property IsLocked: Boolean read GetIsLocked;
    property IsLockedByCurrentThread: Boolean read GetIsLockedByCurrentThread;
    property IsThreadTrackingEnabled: Boolean read FTracking;
  end;

  ELockRecursionException = class(ESyncObjectException);

  { Windows' slim reader/writer lock and condition variable, which the lightweight objects wait with, in the process. }
  TSlimLock = record
    Lock: Pointer;
    Changed: Pointer;
  end;

  { An event in the process: set until ResetEvent, every waiter ended by SetEvent. }
  TLightweightEvent = class(TSynchroObject)
  private
    FSlim: TSlimLock;
    FSet: Boolean;
    FBlocked: Integer;
    FSpinCount: Integer;
    function GetIsSet: Boolean;
  public
    constructor Create; overload;
    constructor Create(InitialState: Boolean); overload;
    constructor Create(InitialState: Boolean; SpinCount: Integer); overload;
    procedure ResetEvent;
    procedure SetEvent;
    function WaitFor(Timeout: Cardinal = INFINITE): TWaitResult; override;
    property BlockedCount: Integer read FBlocked;
    property IsSet: Boolean read GetIsSet;
    property SpinCount: Integer read FSpinCount;
  end;

  { A semaphore in the process: a count that WaitFor takes one of, waiting while it is 0, and Release gives back (the
    count before returned), never above its greatest count (ESyncObjectException); TSynchroObject's Release, which it
    hides, leaves it as it is, as dcc64's. }
  TLightweightSemaphore = class(TSynchroObject)
  private
    FSlim: TSlimLock;
    FCount: Integer;
    FMaxCount: Integer;
    FBlocked: Integer;
  public
    constructor Create(AInitialCount: Integer; AMaxCount: Integer = MaxInt);
    function Release(AReleaseCount: Integer = 1): Integer; reintroduce;
    function WaitFor(Timeout: Cardinal = INFINITE): TWaitResult; override;
    property BlockedCount: Integer read FBlocked;
    property CurrentCount: Integer read FCount;
  end;

  { A count that Signal takes from and AddCount adds to, set when it reaches 0, which WaitFor waits for. Signal below 0,
    and AddCount where it is set, raise ESyncObjectException; TryAddCount returns False instead. }
  TCountdownEvent = class(TSynchroObject)
  private
    FSlim: TSlimLock;
    FCount: Integer;
    FInitialCount: Integer;
    function GetIsSet: Boolean;
  public
    constructor Create(Count: Integer);
    function Signal(Count: Integer = 1): Boolean;
    procedure AddCount(Count: Integer = 1);
    function TryAddCount(Count: Integer = 1): Boolean;
    procedure Reset; overload;
    procedure Reset(Count: Integer); overload;
    function WaitFor(Timeout: Cardinal = INFINITE): TWaitResult; override;
    property CurrentCount: Integer read FCount;
    property InitialCount: Integer read FInitialCount;
    property IsSet: Boolean read GetIsSet;
  end;

implementation

{$IFDEF POSIX}
type
  TPosixTimespec = record
    Sec: Int64;
    Nsec: Int64;
  end;
  PPosixSyncObj = ^TPosixSyncObj;
  TPosixSyncObj = record
    Kind: Integer; { 0 = Event, 1 = Mutex, 2 = Semaphore }
    Lock: Cardinal;
    ManualReset: Boolean;
    Signaled: Boolean;
    Owner: NativeUInt;
    Count: Integer;
    MaxCount: Integer;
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
  Obj: PPosixSyncObj;
begin
  Obj := PPosixSyncObj(PosixMalloc(SizeOf(TPosixSyncObj)));
  if Obj = nil then Exit(0);
  FillChar(Obj^, SizeOf(TPosixSyncObj), 0);
  Obj^.Kind := 0;
  Obj^.ManualReset := ManualReset;
  Obj^.Signaled := InitialState;
  Result := THandle(NativeUInt(Obj));
end;

function CreateMutexW(Attributes: Pointer; InitialOwner: LongBool; Name: PChar): THandle;
var
  Obj: PPosixSyncObj;
begin
  Obj := PPosixSyncObj(PosixMalloc(SizeOf(TPosixSyncObj)));
  if Obj = nil then Exit(0);
  FillChar(Obj^, SizeOf(TPosixSyncObj), 0);
  Obj^.Kind := 1;
  if InitialOwner then
  begin
    Obj^.Owner := NativeUInt(PosixPthreadSelf);
    Obj^.Count := 1;
  end;
  Result := THandle(NativeUInt(Obj));
end;

function CreateSemaphoreW(Attributes: Pointer; InitialCount, MaximumCount: Integer; Name: PChar): THandle;
var
  Obj: PPosixSyncObj;
begin
  Obj := PPosixSyncObj(PosixMalloc(SizeOf(TPosixSyncObj)));
  if Obj = nil then Exit(0);
  FillChar(Obj^, SizeOf(TPosixSyncObj), 0);
  Obj^.Kind := 2;
  Obj^.Count := InitialCount;
  Obj^.MaxCount := MaximumCount;
  Result := THandle(NativeUInt(Obj));
end;

function WinSetEvent(Event: THandle): LongBool;
var
  Obj: PPosixSyncObj;
begin
  Obj := PPosixSyncObj(NativeUInt(Event));
  if Obj = nil then Exit(False);
  PosixUnfairLockLock(@Obj^.Lock);
  Obj^.Signaled := True;
  PosixUnfairLockUnlock(@Obj^.Lock);
  Result := True;
end;

function WinResetEvent(Event: THandle): LongBool;
var
  Obj: PPosixSyncObj;
begin
  Obj := PPosixSyncObj(NativeUInt(Event));
  if Obj = nil then Exit(False);
  PosixUnfairLockLock(@Obj^.Lock);
  Obj^.Signaled := False;
  PosixUnfairLockUnlock(@Obj^.Lock);
  Result := True;
end;

function ReleaseMutex(Mutex: THandle): LongBool;
var
  Obj: PPosixSyncObj;
begin
  Obj := PPosixSyncObj(NativeUInt(Mutex));
  if Obj = nil then Exit(False);
  Result := False;
  PosixUnfairLockLock(@Obj^.Lock);
  if Obj^.Owner = NativeUInt(PosixPthreadSelf) then
  begin
    Dec(Obj^.Count);
    if Obj^.Count <= 0 then
    begin
      Obj^.Count := 0;
      Obj^.Owner := 0;
    end;
    Result := True;
  end;
  PosixUnfairLockUnlock(@Obj^.Lock);
end;

function ReleaseSemaphore(Semaphore: THandle; ReleaseCount: Integer; PreviousCount: Pointer): LongBool;
var
  Obj: PPosixSyncObj;
begin
  Obj := PPosixSyncObj(NativeUInt(Semaphore));
  if Obj = nil then Exit(False);
  Result := False;
  PosixUnfairLockLock(@Obj^.Lock);
  if PreviousCount <> nil then
    PInteger(PreviousCount)^ := Obj^.Count;
  if Obj^.Count + ReleaseCount <= Obj^.MaxCount then
  begin
    Inc(Obj^.Count, ReleaseCount);
    Result := True;
  end;
  PosixUnfairLockUnlock(@Obj^.Lock);
end;

function CloseHandle(Handle: THandle): LongBool;
var
  Obj: PPosixSyncObj;
begin
  Obj := PPosixSyncObj(NativeUInt(Handle));
  if Obj <> nil then
    PosixFree(Obj);
  Result := True;
end;

function WaitForSingleObject(Handle: THandle; Milliseconds: Cardinal): Cardinal;
var
  Obj: PPosixSyncObj;
  SelfId: NativeUInt;
  StartMs: UInt64;
  Acquired: Boolean;
  Ts: TPosixTimespec;
begin
  Obj := PPosixSyncObj(NativeUInt(Handle));
  if Obj = nil then Exit($FFFFFFFF);
  SelfId := NativeUInt(PosixPthreadSelf);
  StartMs := PosixTickMs;
  while True do
  begin
    Acquired := False;
    PosixUnfairLockLock(@Obj^.Lock);
    case Obj^.Kind of
      0:
        if Obj^.Signaled then
        begin
          if not Obj^.ManualReset then
            Obj^.Signaled := False;
          Acquired := True;
        end;
      1:
        if (Obj^.Owner = 0) or (Obj^.Owner = SelfId) then
        begin
          Obj^.Owner := SelfId;
          Inc(Obj^.Count);
          Acquired := True;
        end;
      2:
        if Obj^.Count > 0 then
        begin
          Dec(Obj^.Count);
          Acquired := True;
        end;
    end;
    PosixUnfairLockUnlock(@Obj^.Lock);
    if Acquired then Exit(0);
    if Milliseconds = 0 then Exit(258);
    if (Milliseconds <> INFINITE) and (PosixTickMs - StartMs >= UInt64(Milliseconds)) then
      Exit(258);
    Ts.Sec := 0;
    Ts.Nsec := 1000000;
    PosixNanosleep(@Ts, nil);
  end;
end;

function KernelLastError: Cardinal;
begin
  Result := Cardinal(PosixErrnoPtr^);
end;

type
  PRtlCs = ^TRTLCriticalSection;

procedure InitializeCriticalSection(Section: Pointer);
var
  Cs: PRtlCs;
begin
  Cs := PRtlCs(Section);
  FillChar(Cs^, SizeOf(TRTLCriticalSection), 0);
end;

procedure DeleteCriticalSection(Section: Pointer);
begin
end;

procedure EnterCriticalSection(Section: Pointer);
var
  Cs: PRtlCs;
  SelfId: THandle;
  Ts: TPosixTimespec;
begin
  Cs := PRtlCs(Section);
  SelfId := THandle(NativeUInt(PosixPthreadSelf));
  while True do
  begin
    PosixUnfairLockLock(PCardinal(@Cs^.LockCount));
    if (Cs^.OwningThread = 0) or (Cs^.OwningThread = SelfId) then
    begin
      Cs^.OwningThread := SelfId;
      Inc(Cs^.RecursionCount);
      PosixUnfairLockUnlock(PCardinal(@Cs^.LockCount));
      Exit;
    end;
    PosixUnfairLockUnlock(PCardinal(@Cs^.LockCount));
    Ts.Sec := 0;
    Ts.Nsec := 500000;
    PosixNanosleep(@Ts, nil);
  end;
end;

procedure LeaveCriticalSection(Section: Pointer);
var
  Cs: PRtlCs;
begin
  Cs := PRtlCs(Section);
  PosixUnfairLockLock(PCardinal(@Cs^.LockCount));
  Dec(Cs^.RecursionCount);
  if Cs^.RecursionCount <= 0 then
  begin
    Cs^.RecursionCount := 0;
    Cs^.OwningThread := 0;
  end;
  PosixUnfairLockUnlock(PCardinal(@Cs^.LockCount));
end;

function TryEnterCriticalSection(Section: Pointer): LongBool;
var
  Cs: PRtlCs;
  SelfId: THandle;
begin
  Cs := PRtlCs(Section);
  SelfId := THandle(NativeUInt(PosixPthreadSelf));
  PosixUnfairLockLock(PCardinal(@Cs^.LockCount));
  if (Cs^.OwningThread = 0) or (Cs^.OwningThread = SelfId) then
  begin
    Cs^.OwningThread := SelfId;
    Inc(Cs^.RecursionCount);
    Result := True;
  end
  else
    Result := False;
  PosixUnfairLockUnlock(PCardinal(@Cs^.LockCount));
end;
{$ELSE}
function CreateEventW(Attributes: Pointer; ManualReset, InitialState: LongBool; Name: PChar): THandle; stdcall;
  external 'kernel32.dll' name 'CreateEventW';
function CreateMutexW(Attributes: Pointer; InitialOwner: LongBool; Name: PChar): THandle; stdcall;
  external 'kernel32.dll' name 'CreateMutexW';
function CreateSemaphoreW(Attributes: Pointer; InitialCount, MaximumCount: Integer; Name: PChar): THandle; stdcall;
  external 'kernel32.dll' name 'CreateSemaphoreW';
function WinSetEvent(Event: THandle): LongBool; stdcall; external 'kernel32.dll' name 'SetEvent';
function WinResetEvent(Event: THandle): LongBool; stdcall; external 'kernel32.dll' name 'ResetEvent';
function ReleaseMutex(Mutex: THandle): LongBool; stdcall; external 'kernel32.dll' name 'ReleaseMutex';
function ReleaseSemaphore(Semaphore: THandle; ReleaseCount: Integer; PreviousCount: Pointer): LongBool; stdcall;
  external 'kernel32.dll' name 'ReleaseSemaphore';
function CloseHandle(Handle: THandle): LongBool; stdcall; external 'kernel32.dll' name 'CloseHandle';
function WaitForSingleObject(Handle: THandle; Milliseconds: Cardinal): Cardinal; stdcall;
  external 'kernel32.dll' name 'WaitForSingleObject';
function KernelLastError: Cardinal; stdcall; external 'kernel32.dll' name 'GetLastError';
procedure InitializeCriticalSection(Section: Pointer); stdcall; external 'kernel32.dll' name 'InitializeCriticalSection';
procedure DeleteCriticalSection(Section: Pointer); stdcall; external 'kernel32.dll' name 'DeleteCriticalSection';
procedure EnterCriticalSection(Section: Pointer); stdcall; external 'kernel32.dll' name 'EnterCriticalSection';
procedure LeaveCriticalSection(Section: Pointer); stdcall; external 'kernel32.dll' name 'LeaveCriticalSection';
function TryEnterCriticalSection(Section: Pointer): LongBool; stdcall; external 'kernel32.dll' name 'TryEnterCriticalSection';
{$ENDIF}

{ A name for Windows: nil for none. }
function NameOf(const Name: string): PChar;
begin
  if Name = '' then
    Result := nil
  else
    Result := PChar(Name);
end;

{ A handle Windows made, else ESyncObjectException with Windows' reason. }
function Made(Handle: THandle): THandle;
begin
  if Handle = 0 then
    raise ESyncObjectException.Create(SysErrorMessage(KernelLastError));
  Result := Handle;
end;

{ TSynchroObject }

procedure TSynchroObject.Acquire;
begin
  WaitFor(INFINITE);
end;

procedure TSynchroObject.Release;
begin
end;

function TSynchroObject.WaitFor(Timeout: Cardinal): TWaitResult;
begin
  Result := wrError;
end;

{ THandleObject }

destructor THandleObject.Destroy;
begin
  if FHandle <> 0 then
    CloseHandle(FHandle);
  inherited Destroy;
end;

function THandleObject.WaitFor(Timeout: Cardinal): TWaitResult;
begin
  case WaitForSingleObject(FHandle, Timeout) of
    0: Result := wrSignaled;
    $80: Result := wrAbandoned;
    $C0: Result := wrIOCompletion;
    $102: Result := wrTimeout;
  else
    FLastError := Integer(KernelLastError);
    Result := wrError;
  end;
end;

{ TEvent }

constructor TEvent.Create(EventAttributes: Pointer; ManualReset, InitialState: Boolean; const Name: string; UseCOMWait: Boolean);
begin
  inherited Create;
  FHandle := Made(CreateEventW(EventAttributes, ManualReset, InitialState, NameOf(Name)));
end;

constructor TEvent.Create(UseCOMWait: Boolean);
begin
  Create(nil, True, False, '', UseCOMWait);
end;

procedure TEvent.SetEvent;
begin
  WinSetEvent(FHandle);
end;

procedure TEvent.ResetEvent;
begin
  WinResetEvent(FHandle);
end;

{ TMutex }

constructor TMutex.Create(UseCOMWait: Boolean);
begin
  Create(nil, False, '', UseCOMWait);
end;

constructor TMutex.Create(MutexAttributes: Pointer; InitialOwner: Boolean; const Name: string; UseCOMWait: Boolean);
begin
  inherited Create;
  FHandle := Made(CreateMutexW(MutexAttributes, InitialOwner, NameOf(Name)));
end;

procedure TMutex.Acquire;
begin
  if WaitFor(INFINITE) = wrError then
    raise ESyncObjectException.Create(SysErrorMessage(Cardinal(FLastError)));
end;

procedure TMutex.Release;
begin
  if not ReleaseMutex(FHandle) then
    raise ESyncObjectException.Create(SysErrorMessage(KernelLastError));
end;

{ TSemaphore }

constructor TSemaphore.Create(UseCOMWait: Boolean);
begin
  Create(nil, 1, 1, '', UseCOMWait);
end;

constructor TSemaphore.Create(SemaphoreAttributes: Pointer; AInitialCount, AMaximumCount: Integer; const Name: string;
  UseCOMWait: Boolean);
begin
  inherited Create;
  FHandle := Made(CreateSemaphoreW(SemaphoreAttributes, AInitialCount, AMaximumCount, NameOf(Name)));
end;

procedure TSemaphore.Acquire;
begin
  if WaitFor(INFINITE) = wrError then
    raise ESyncObjectException.Create(SysErrorMessage(Cardinal(FLastError)));
end;

procedure TSemaphore.Release;
begin
  if not ReleaseSemaphore(FHandle, 1, nil) then
    raise ESyncObjectException.Create(SysErrorMessage(KernelLastError));
end;

{ TCriticalSection }

constructor TCriticalSection.Create;
begin
  inherited Create;
  InitializeCriticalSection(@FSection);
end;

destructor TCriticalSection.Destroy;
begin
  DeleteCriticalSection(@FSection);
  inherited Destroy;
end;

procedure TCriticalSection.Acquire;
begin
  EnterCriticalSection(@FSection);
end;

procedure TCriticalSection.Release;
begin
  LeaveCriticalSection(@FSection);
end;

function TCriticalSection.TryEnter: Boolean;
begin
  Result := TryEnterCriticalSection(@FSection);
end;

procedure TCriticalSection.Enter;
begin
  EnterCriticalSection(@FSection);
end;

procedure TCriticalSection.Leave;
begin
  LeaveCriticalSection(@FSection);
end;

{ TInterlocked }

class function TInterlocked.Increment(var Target: Integer): Integer;
begin
  Result := AtomicIncrement(Target);
end;

class function TInterlocked.Increment(var Target: Int64): Int64;
begin
  Result := AtomicIncrement(Target);
end;

class function TInterlocked.Decrement(var Target: Integer): Integer;
begin
  Result := AtomicDecrement(Target);
end;

class function TInterlocked.Decrement(var Target: Int64): Int64;
begin
  Result := AtomicDecrement(Target);
end;

class function TInterlocked.Add(var Target: Integer; Increment: Integer): Integer;
begin
  Result := AtomicIncrement(Target, Increment);
end;

class function TInterlocked.Add(var Target: Int64; Increment: Int64): Int64;
begin
  Result := AtomicIncrement(Target, Increment);
end;

class function TInterlocked.Exchange(var Target: Integer; Value: Integer): Integer;
begin
  Result := AtomicExchange(Target, Value);
end;

class function TInterlocked.Exchange(var Target: Int64; Value: Int64): Int64;
begin
  Result := AtomicExchange(Target, Value);
end;

class function TInterlocked.Exchange(var Target: Pointer; Value: Pointer): Pointer;
begin
  Result := AtomicExchange(Target, Value);
end;

{ An object's reference exchanged as a pointer, since the atomic routines take no object (TO-DO-PAS "Native Pascal: E2008
  for AtomicExchange and AtomicCmpExchange of an Object, as dcc64"). }
class function TInterlocked.Exchange(var Target: TObject; Value: TObject): TObject;
begin
  Result := TObject(AtomicExchange(PPointer(@Target)^, Pointer(Value)));
end;

class function TInterlocked.CompareExchange(var Target: Pointer; Value, Comparand: Pointer): Pointer;
begin
  Result := AtomicCmpExchange(Target, Value, Comparand);
end;

class function TInterlocked.CompareExchange(var Target: Pointer; Value, Comparand: Pointer; out Succeeded: Boolean): Pointer;
begin
  Result := AtomicCmpExchange(Target, Value, Comparand, Succeeded);
end;

class function TInterlocked.CompareExchange(var Target: Integer; Value, Comparand: Integer): Integer;
begin
  Result := AtomicCmpExchange(Target, Value, Comparand);
end;

class function TInterlocked.CompareExchange(var Target: Integer; Value, Comparand: Integer; out Succeeded: Boolean): Integer;
begin
  Result := AtomicCmpExchange(Target, Value, Comparand, Succeeded);
end;

class function TInterlocked.CompareExchange(var Target: Cardinal; Value, Comparand: Cardinal): Cardinal;
begin
  Result := AtomicCmpExchange(Target, Value, Comparand);
end;

class function TInterlocked.CompareExchange(var Target: Cardinal; Value, Comparand: Cardinal; out Succeeded: Boolean): Cardinal;
begin
  Result := AtomicCmpExchange(Target, Value, Comparand, Succeeded);
end;

class function TInterlocked.CompareExchange(var Target: Int64; Value, Comparand: Int64): Int64;
begin
  Result := AtomicCmpExchange(Target, Value, Comparand);
end;

class function TInterlocked.CompareExchange(var Target: Int64; Value, Comparand: Int64; out Succeeded: Boolean): Int64;
begin
  Result := AtomicCmpExchange(Target, Value, Comparand, Succeeded);
end;

class function TInterlocked.CompareExchange(var Target: UInt64; Value, Comparand: UInt64): UInt64;
begin
  Result := AtomicCmpExchange(Target, Value, Comparand);
end;

class function TInterlocked.CompareExchange(var Target: UInt64; Value, Comparand: UInt64; out Succeeded: Boolean): UInt64;
begin
  Result := AtomicCmpExchange(Target, Value, Comparand, Succeeded);
end;

{ An object's reference exchanged as a pointer, as Exchange's. }

class function TInterlocked.CompareExchange(var Target: TObject; Value, Comparand: TObject): TObject;
begin
  Result := TObject(AtomicCmpExchange(PPointer(@Target)^, Pointer(Value), Pointer(Comparand)));
end;

class function TInterlocked.CompareExchange(var Target: TObject; Value, Comparand: TObject; out Succeeded: Boolean): TObject;
begin
  Result := TObject(AtomicCmpExchange(PPointer(@Target)^, Pointer(Value), Pointer(Comparand), Succeeded));
end;

{ A real's bits exchanged as an integer of its size, so that it is compared by its bytes (-0.0 is not 0.0). }

class function TInterlocked.CompareExchange(var Target: Double; Value, Comparand: Double): Double;
var
  Old: Int64;
begin
  Old := AtomicCmpExchange(PInt64(@Target)^, PInt64(@Value)^, PInt64(@Comparand)^);
  Result := PDouble(@Old)^;
end;

class function TInterlocked.CompareExchange(var Target: Double; Value, Comparand: Double; out Succeeded: Boolean): Double;
var
  Old: Int64;
begin
  Old := AtomicCmpExchange(PInt64(@Target)^, PInt64(@Value)^, PInt64(@Comparand)^, Succeeded);
  Result := PDouble(@Old)^;
end;

class function TInterlocked.CompareExchange(var Target: Single; Value, Comparand: Single): Single;
var
  Old: Integer;
begin
  Old := AtomicCmpExchange(PInteger(@Target)^, PInteger(@Value)^, PInteger(@Comparand)^);
  Result := PSingle(@Old)^;
end;

class function TInterlocked.CompareExchange(var Target: Single; Value, Comparand: Single; out Succeeded: Boolean): Single;
var
  Old: Integer;
begin
  Old := AtomicCmpExchange(PInteger(@Target)^, PInteger(@Value)^, PInteger(@Comparand)^, Succeeded);
  Result := PSingle(@Old)^;
end;

{ A Boolean's byte exchanged as a Byte, so that it is compared by its byte, since AtomicCmpExchange takes no Boolean. }
class function TInterlocked.CompareExchange(var Target: Boolean; Value, Comparand: Boolean; out Succeeded: Boolean): Boolean;
var
  Old: Byte;
begin
  Old := AtomicCmpExchange(PByte(@Target)^, PByte(@Value)^, PByte(@Comparand)^, Succeeded);
  PByte(@Result)^ := Old;
end;

class function TInterlocked.CompareExchange(var Target: Boolean; Value, Comparand: Boolean): Boolean;
var
  Succeeded: Boolean;
begin
  Result := CompareExchange(Target, Value, Comparand, Succeeded);
end;

{ A class T's reference exchanged as a pointer, since the atomic routines take no value of a type parameter and no object. }

class function TInterlocked.CompareExchange<T>(var Target: T; Value, Comparand: T): T;
begin
  Result := T(AtomicCmpExchange(PPointer(@Target)^, Pointer(Value), Pointer(Comparand)));
end;

class function TInterlocked.CompareExchange<T>(var Target: T; Value, Comparand: T; out Succeeded: Boolean): T;
begin
  Result := T(AtomicCmpExchange(PPointer(@Target)^, Pointer(Value), Pointer(Comparand), Succeeded));
end;

class function TInterlocked.Exchange<T>(var Target: T; Value: T): T;
begin
  Result := T(AtomicExchange(PPointer(@Target)^, Pointer(Value)));
end;

class function TInterlocked.Read(var Target: Int64): Int64;
begin
  Result := AtomicCmpExchange(Target, 0, 0);
end;

{ The lightweight objects (TO-DO-PAS "Native Pascal: System.Threading and the Remaining Synchronization Objects"): each
  keeps its state under a slim reader/writer lock, held exclusively, and waits on a condition variable with it, waking
  every waiter at a change; a wait with a timeout counts down from GetTickCount64, since a waiter may be woken early. }

{$IFDEF POSIX}
procedure InitializeSRWLock(Lock: Pointer);
begin
  PCardinal(Lock)^ := 0;
end;

procedure AcquireSRWLockExclusive(Lock: Pointer);
begin
  PosixUnfairLockLock(PCardinal(Lock));
end;

procedure ReleaseSRWLockExclusive(Lock: Pointer);
begin
  PosixUnfairLockUnlock(PCardinal(Lock));
end;

procedure InitializeConditionVariable(Variable: Pointer);
begin
  PCardinal(Variable)^ := 0;
end;

function SleepConditionVariableSRW(Variable, Lock: Pointer; Milliseconds: Cardinal; Flags: Cardinal): LongBool;
var
  Gen: Cardinal;
  Ts: TPosixTimespec;
begin
  Gen := AtomicCmpExchange(PCardinal(Variable)^, 0, 0);
  PosixUnfairLockUnlock(PCardinal(Lock));
  if Milliseconds > 0 then
  begin
    Ts.Sec := 0;
    Ts.Nsec := 1000000;
    if AtomicCmpExchange(PCardinal(Variable)^, 0, 0) = Gen then
      PosixNanosleep(@Ts, nil);
  end;
  PosixUnfairLockLock(PCardinal(Lock));
  Result := True;
end;

procedure WakeAllConditionVariable(Variable: Pointer);
begin
  AtomicIncrement(PCardinal(Variable)^);
end;

function GetTickCount64: UInt64;
begin
  Result := PosixTickMs;
end;

function GetCurrentThreadId: Cardinal;
begin
  Result := Cardinal(NativeUInt(PosixPthreadSelf) and $FFFFFFFF);
end;

function SwitchToThread: LongBool;
begin
  Result := PosixSchedYield = 0;
end;

procedure WinSleep(Milliseconds: Cardinal);
var
  Ts: TPosixTimespec;
begin
  Ts.Sec := Milliseconds div 1000;
  Ts.Nsec := Int64(Milliseconds mod 1000) * 1000000;
  PosixNanosleep(@Ts, nil);
end;
{$ELSE}
procedure InitializeSRWLock(Lock: Pointer); stdcall; external 'kernel32.dll' name 'InitializeSRWLock';
procedure AcquireSRWLockExclusive(Lock: Pointer); stdcall; external 'kernel32.dll' name 'AcquireSRWLockExclusive';
procedure ReleaseSRWLockExclusive(Lock: Pointer); stdcall; external 'kernel32.dll' name 'ReleaseSRWLockExclusive';
procedure InitializeConditionVariable(Variable: Pointer); stdcall; external 'kernel32.dll' name 'InitializeConditionVariable';
function SleepConditionVariableSRW(Variable, Lock: Pointer; Milliseconds: Cardinal; Flags: Cardinal): LongBool; stdcall;
  external 'kernel32.dll' name 'SleepConditionVariableSRW';
procedure WakeAllConditionVariable(Variable: Pointer); stdcall; external 'kernel32.dll' name 'WakeAllConditionVariable';
function GetTickCount64: UInt64; stdcall; external 'kernel32.dll' name 'GetTickCount64';
function GetCurrentThreadId: Cardinal; stdcall; external 'kernel32.dll' name 'GetCurrentThreadId';
function SwitchToThread: LongBool; stdcall; external 'kernel32.dll' name 'SwitchToThread';
procedure WinSleep(Milliseconds: Cardinal); stdcall; external 'kernel32.dll' name 'Sleep';
{$ENDIF}

procedure SlimInit(var Slim: TSlimLock);
begin
  InitializeSRWLock(@Slim.Lock);
  InitializeConditionVariable(@Slim.Changed);
end;

procedure SlimEnter(var Slim: TSlimLock);
begin
  AcquireSRWLockExclusive(@Slim.Lock);
end;

procedure SlimLeave(var Slim: TSlimLock);
begin
  ReleaseSRWLockExclusive(@Slim.Lock);
end;

{ Every waiter woken, to look at the state again. }
procedure SlimChanged(var Slim: TSlimLock);
begin
  WakeAllConditionVariable(@Slim.Changed);
end;

{ The time left of a wait that started at Start, held: INFINITE for none, 0 once it is over. }
function TimeLeft(Timeout: Cardinal; Start: UInt64): Cardinal;
var
  Spent: UInt64;
begin
  if Timeout = INFINITE then
    Result := INFINITE
  else
  begin
    Spent := GetTickCount64 - Start;
    if Spent >= Timeout then
      Result := 0
    else
      Result := Timeout - Cardinal(Spent);
  end;
end;

{ A wait for a change of the state, the lock held, up to Left milliseconds. }
procedure SlimWait(var Slim: TSlimLock; Left: Cardinal);
begin
  SleepConditionVariableSRW(@Slim.Changed, @Slim.Lock, Left, 0);
end;

{ TSpinLock }

constructor TSpinLock.Create(EnableThreadTracking: Boolean);
begin
  FLock := 0;
  FOwner := 0;
  FTracking := EnableThreadTracking;
end;

function TSpinLock.GetIsLocked: Boolean;
begin
  Result := FLock <> 0;
end;

function TSpinLock.GetIsLockedByCurrentThread: Boolean;
begin
  if not FTracking then
    raise ESyncObjectException.Create('Thread tracking is not enabled');
  Result := (FLock <> 0) and (FOwner = GetCurrentThreadId);
end;

procedure TSpinLock.Enter;
begin
  TryEnter(INFINITE);
end;

function TSpinLock.TryEnter: Boolean;
begin
  Result := TryEnter(0);
end;

function TSpinLock.TryEnter(Timeout: Cardinal): Boolean;
var
  Start: UInt64;
  Spins: Integer;
begin
  if FTracking and (FLock <> 0) and (FOwner = GetCurrentThreadId) then
    raise ELockRecursionException.Create('Lock recursion not allowed');
  Start := GetTickCount64;
  Spins := 0;
  Result := AtomicCmpExchange(FLock, 1, 0) = 0;
  while not Result and (TimeLeft(Timeout, Start) > 0) do
  begin
    Inc(Spins);
    if Spins mod 64 = 0 then
      WinSleep(1)
    else if Spins mod 8 = 0 then
      SwitchToThread;
    Result := AtomicCmpExchange(FLock, 1, 0) = 0;
  end;
  if Result and FTracking then
    FOwner := GetCurrentThreadId;
end;

procedure TSpinLock.Exit(PublishNow: Boolean);
begin
  if FTracking and ((FLock = 0) or (FOwner <> GetCurrentThreadId)) then
    raise ESyncObjectException.Create('Lock not held by the current thread');
  FOwner := 0;
  AtomicExchange(FLock, 0);
end;

{ TLightweightEvent }

constructor TLightweightEvent.Create;
begin
  Create(False, 1);
end;

constructor TLightweightEvent.Create(InitialState: Boolean);
begin
  Create(InitialState, 1);
end;

constructor TLightweightEvent.Create(InitialState: Boolean; SpinCount: Integer);
begin
  inherited Create;
  SlimInit(FSlim);
  FSet := InitialState;
  FSpinCount := SpinCount;
end;

function TLightweightEvent.GetIsSet: Boolean;
begin
  Result := FSet;
end;

procedure TLightweightEvent.SetEvent;
begin
  SlimEnter(FSlim);
  FSet := True;
  SlimChanged(FSlim);
  SlimLeave(FSlim);
end;

procedure TLightweightEvent.ResetEvent;
begin
  SlimEnter(FSlim);
  FSet := False;
  SlimLeave(FSlim);
end;

function TLightweightEvent.WaitFor(Timeout: Cardinal): TWaitResult;
var
  Start: UInt64;
  Left: Cardinal;
begin
  Start := GetTickCount64;
  SlimEnter(FSlim);
  Inc(FBlocked);
  Left := TimeLeft(Timeout, Start);
  while not FSet and (Left > 0) do
  begin
    SlimWait(FSlim, Left);
    Left := TimeLeft(Timeout, Start);
  end;
  Dec(FBlocked);
  if FSet then
    Result := wrSignaled
  else
    Result := wrTimeout;
  SlimLeave(FSlim);
end;

{ TLightweightSemaphore }

constructor TLightweightSemaphore.Create(AInitialCount: Integer; AMaxCount: Integer);
begin
  inherited Create;
  if (AInitialCount < 0) or (AMaxCount < 1) or (AInitialCount > AMaxCount) then
    raise EArgumentOutOfRangeException.Create('Argument out of range');
  SlimInit(FSlim);
  FCount := AInitialCount;
  FMaxCount := AMaxCount;
end;

function TLightweightSemaphore.Release(AReleaseCount: Integer): Integer;
begin
  if AReleaseCount < 1 then
    raise EArgumentOutOfRangeException.Create('Argument out of range');
  SlimEnter(FSlim);
  Result := FCount;
  if AReleaseCount > FMaxCount - FCount then
  begin
    SlimLeave(FSlim);
    raise ESyncObjectException.Create('Semaphore count exceeded its maximum');
  end;
  FCount := FCount + AReleaseCount;
  SlimChanged(FSlim);
  SlimLeave(FSlim);
end;

function TLightweightSemaphore.WaitFor(Timeout: Cardinal): TWaitResult;
var
  Start: UInt64;
  Left: Cardinal;
begin
  Start := GetTickCount64;
  SlimEnter(FSlim);
  Inc(FBlocked);
  Left := TimeLeft(Timeout, Start);
  while (FCount = 0) and (Left > 0) do
  begin
    SlimWait(FSlim, Left);
    Left := TimeLeft(Timeout, Start);
  end;
  Dec(FBlocked);
  if FCount > 0 then
  begin
    Dec(FCount);
    Result := wrSignaled;
  end
  else
    Result := wrTimeout;
  SlimLeave(FSlim);
end;

{ TCountdownEvent }

constructor TCountdownEvent.Create(Count: Integer);
begin
  inherited Create;
  if Count < 0 then
    raise EArgumentOutOfRangeException.Create('Argument out of range');
  SlimInit(FSlim);
  FCount := Count;
  FInitialCount := Count;
end;

function TCountdownEvent.GetIsSet: Boolean;
begin
  Result := FCount = 0;
end;

function TCountdownEvent.Signal(Count: Integer): Boolean;
begin
  if Count < 1 then
    raise EArgumentOutOfRangeException.Create('Argument out of range');
  SlimEnter(FSlim);
  if Count > FCount then
  begin
    SlimLeave(FSlim);
    raise ESyncObjectException.Create('Countdown event signaled below zero');
  end;
  FCount := FCount - Count;
  Result := FCount = 0;
  if Result then
    SlimChanged(FSlim);
  SlimLeave(FSlim);
end;

procedure TCountdownEvent.AddCount(Count: Integer);
begin
  if not TryAddCount(Count) then
    raise ESyncObjectException.Create('Countdown event already set');
end;

function TCountdownEvent.TryAddCount(Count: Integer): Boolean;
begin
  if Count < 1 then
    raise EArgumentOutOfRangeException.Create('Argument out of range');
  SlimEnter(FSlim);
  Result := FCount > 0;
  if Result then
    FCount := FCount + Count;
  SlimLeave(FSlim);
end;

procedure TCountdownEvent.Reset;
begin
  Reset(FInitialCount);
end;

procedure TCountdownEvent.Reset(Count: Integer);
begin
  if Count < 0 then
    raise EArgumentOutOfRangeException.Create('Argument out of range');
  SlimEnter(FSlim);
  FCount := Count;
  FInitialCount := Count;
  if Count = 0 then
    SlimChanged(FSlim);
  SlimLeave(FSlim);
end;

function TCountdownEvent.WaitFor(Timeout: Cardinal): TWaitResult;
var
  Start: UInt64;
  Left: Cardinal;
begin
  Start := GetTickCount64;
  SlimEnter(FSlim);
  Left := TimeLeft(Timeout, Start);
  while (FCount > 0) and (Left > 0) do
  begin
    SlimWait(FSlim, Left);
    Left := TimeLeft(Timeout, Start);
  end;
  if FCount = 0 then
    Result := wrSignaled
  else
    Result := wrTimeout;
  SlimLeave(FSlim);
end;

end.
