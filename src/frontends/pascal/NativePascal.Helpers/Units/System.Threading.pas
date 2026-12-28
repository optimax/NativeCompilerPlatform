unit System.Threading;

{ Delphi's System.Threading, as far as Native Pascal has it (TO-DO-PAS "Native Pascal: System.Threading and the Remaining
  Synchronization Objects"): tasks (ITask, TTask), futures (IFuture<T>, TTask.Future<T>), parallel loops (TParallel.For)
  and the pool of threads they run on (TThreadPool), the exceptions of tasks gathered in an EAggregateException.

  A pool runs what is queued to it on its worker threads, TThreads of its own, one item at a time each, in the order
  queued. It starts a worker where an item waits and no worker is idle, as long as fewer workers than its least count run
  (the processors', by default), blocked waits aside, up to its greatest count; so a task that waits for others, which
  would otherwise hold a worker, lets the pool start another. A task queued and not started yet runs in the thread that
  waits for it (Wait, WaitForAll, a future's Value), so that a wait in a worker does not wait on itself.

  A task's exception is kept until a wait gives it in an EAggregateException, which then owns it; a later wait gives a
  copy of its class and message. A wait for a task canceled before it ran, or that called CheckCanceled after Cancel,
  raises EOperationCancelled. TParallel.For runs the iterations in blocks, one task each, on the pool and in the calling
  thread, and raises the exceptions of the iterations in an EAggregateException; its result's LowestBreakIteration is a
  Variant, as Delphi's: the lowest iteration that called Break, Null where none did.

  Written for Native Pascal: nothing in it is copied from Delphi's or Free Pascal's run-time libraries. }

{$SCOPEDENUMS ON}

interface

uses
  System.SysUtils, System.Variants, System.Classes, System.SyncObjs;

type
  TTaskStatus = (Created, WaitingToRun, Running, Completed, WaitingForChildren, Canceled, Exception);

  { The exceptions of tasks, gathered: it owns them, and frees them with itself. }
  EAggregateException = class(Exception)
  private
    FInnerExceptions: TArray<Exception>;
    function GetCount: Integer;
    function GetInnerException(Index: Integer): Exception;
  public
    constructor Create(const AExceptionArray: array of Exception); overload;
    constructor Create(const AMessage: string; const AExceptionArray: array of Exception); overload;
    destructor Destroy; override;
    procedure Add(AException: Exception);
    property Count: Integer read GetCount;
    property InnerExceptions[Index: Integer]: Exception read GetInnerException; default;
  end;

  { A pool of worker threads that run what is queued to it, Default the program's. }
  TThreadPool = class
  private
    FLock: TCriticalSection;
    FWork: TSemaphore;
    FQueue: TList;
    FWorkers: TList;
    FIdle: Integer;
    FBlocked: Integer;
    FMinWorkers: Integer;
    FMaxWorkers: Integer;
    FClosing: Boolean;
    procedure StartWorkerIfNeeded;
    function Take: TObject;
    procedure Idle;
    procedure BeginBlocking;
    procedure EndBlocking;
    class function GetDefault: TThreadPool; static;
    class function GetCurrent: TThreadPool; static;
  public
    constructor Create;
    destructor Destroy; override;
    procedure QueueWorkItem(const WorkerEvent: TProc); overload;
    procedure QueueWorkItem(Sender: TObject; WorkerEvent: TNotifyEvent); overload;
    function SetMaxWorkerThreads(Value: Integer): Boolean;
    function SetMinWorkerThreads(Value: Integer): Boolean;
    property MaxWorkerThreads: Integer read FMaxWorkers;
    property MinWorkerThreads: Integer read FMinWorkers;
    class property Default: TThreadPool read GetDefault;
    class property Current: TThreadPool read GetCurrent;
  end;

  ITask = interface
    ['{5B1C9F0E-3A64-4F2B-9C1D-7E8A2B4C6D10}']
    function GetId: Integer;
    function GetStatus: TTaskStatus;
    function Start: ITask;
    function Wait(Timeout: Cardinal = INFINITE): Boolean;
    procedure Cancel;
    procedure CheckCanceled;
    property Id: Integer read GetId;
    property Status: TTaskStatus read GetStatus;
  end;

  IFuture<T> = interface(ITask)
    function StartFuture: IFuture<T>;
    function GetValue: T;
    property Value: T read GetValue;
  end;

  { A task: a procedure run once on a pool, which waits can wait for. }
  TTask = class(TInterfacedObject, ITask)
  private
    FId: Integer;
    FStatus: Integer;
    FProc: TProc;
    FPool: TThreadPool;
    FDone: TEvent;
    FException: TObject;
    FCopy: Exception;
    FCancelRequested: Boolean;
    function Claim: Boolean;
    procedure Execute;
    procedure Finish(Status: TTaskStatus);
    procedure Failed;
    function TakeException: Exception;
    procedure WaitDone(Timeout: Cardinal; var Done: Boolean);
  protected
    procedure Perform; virtual;
    constructor CreateTask(const AProc: TProc; APool: TThreadPool);
  public
    destructor Destroy; override;
    function GetId: Integer;
    function GetStatus: TTaskStatus;
    function Start: ITask;
    function Wait(Timeout: Cardinal = INFINITE): Boolean;
    procedure Cancel;
    procedure CheckCanceled;
    class function Create(const Proc: TProc; APool: TThreadPool = nil): ITask; overload; static;
    class function Create(Sender: TObject; Event: TNotifyEvent; APool: TThreadPool = nil): ITask; overload; static;
    class function Run(const Proc: TProc; APool: TThreadPool = nil): ITask; overload; static;
    class function Future<T>(const Func: TFunc<T>; APool: TThreadPool = nil): IFuture<T>; static;
    class function WaitForAll(const Tasks: array of ITask; Timeout: Cardinal = INFINITE): Boolean; static;
    class function WaitForAny(const Tasks: array of ITask; Timeout: Cardinal = INFINITE): Integer; static;
    { The task the calling thread runs; nil outside one. }
    class function CurrentTask: ITask; static;
  end;

  { A future: a function run once on a pool, whose Value waits for it. }
  TFuture<T> = class(TTask, IFuture<T>)
  private
    FFunc: TFunc<T>;
    FResult: T;
  protected
    procedure Perform; override;
  public
    constructor CreateFuture(const AFunc: TFunc<T>; APool: TThreadPool);
    function StartFuture: IFuture<T>;
    function GetValue: T;
  end;

  TParallel = class sealed
  public type
    { What the iterations of a loop share: Break ends the iterations after the one that calls it, Stop all of them;
      ShouldExit tells an iteration that it need not go on. }
    TLoopState = class
    private
      FLock: TCriticalSection;
      FStopped: Boolean;
      FFaulted: Boolean;
      FBroken: Boolean;
      FLowestBreak: Int64;
    public
      constructor Create;
      destructor Destroy; override;
      procedure Break;
      procedure Stop;
      function ShouldExit: Boolean;
      property Faulted: Boolean read FFaulted;
      property Stopped: Boolean read FStopped;
      property LowestBreakIteration: Int64 read FLowestBreak;
    end;

    TLoopResult = record
    private
      FCompleted: Boolean;
      FLowestBreakIteration: Variant;
    public
      property Completed: Boolean read FCompleted;
      property LowestBreakIteration: Variant read FLowestBreakIteration;
    end;
  public
    class function &For(ALowInclusive, AHighInclusive: Integer; const AIteratorEvent: TProc<Integer>): TLoopResult; overload; static;
    class function &For(ALowInclusive, AHighInclusive: Integer; const AIteratorEvent: TProc<Integer>; APool: TThreadPool): TLoopResult; overload; static;
    class function &For(ALowInclusive, AHighInclusive: Integer; const AIteratorEvent: TProc<Integer, TLoopState>): TLoopResult; overload; static;
    class function &For(AStride, ALowInclusive, AHighInclusive: Integer; const AIteratorEvent: TProc<Integer>): TLoopResult; overload; static;
    class function &For(ALowInclusive, AHighInclusive: Int64; const AIteratorEvent: TProc<Int64>): TLoopResult; overload; static;
    class function &For(ALowInclusive, AHighInclusive: Int64; const AIteratorEvent: TProc<Int64, TLoopState>): TLoopResult; overload; static;
  end;

implementation

uses
  System.SysConst;

const
  SAggregateException = 'One or more errors occurred';

{$IFDEF POSIX}
type
  _TThrTimeSpec = record Sec, NSec: Int64; end;
function _thr_clock_gettime(ClockId: Integer; Ts: Pointer): Integer; cdecl; external 'libSystem' name 'clock_gettime';
function _thr_nanosleep(Req, Rem: Pointer): Integer; cdecl; external 'libSystem' name 'nanosleep';

function GetTickCount64: UInt64;
var
  Ts: _TThrTimeSpec;
begin
  Ts.Sec := 0; Ts.NSec := 0;
  _thr_clock_gettime({$IFDEF LINUX}1{$ELSE}6{$ENDIF}, @Ts);
  Result := UInt64(Ts.Sec) * 1000 + UInt64(Ts.NSec div 1000000);
end;

function WaitForMultipleObjects(Count: Cardinal; Handles: Pointer; WaitAll: LongBool; Milliseconds: Cardinal): Cardinal;
var
  Start: UInt64;
  I: Cardinal;
  H: THandle;
  AllDone: Boolean;
  Req: _TThrTimeSpec;
begin
  if Count = 0 then Exit(0);
  Start := GetTickCount64;
  Req.Sec := 0; Req.NSec := 1000000;
  while True do
  begin
    AllDone := True;
    for I := 0 to Count - 1 do
    begin
      H := PNativeUInt(NativeUInt(Handles) + NativeUInt(I) * SizeOf(NativeUInt))^;
      if (H <> 0) and (PInteger(H)^ <> 0) then
      begin
        if not WaitAll then Exit(I);
      end
      else
        AllDone := False;
    end;
    if WaitAll and AllDone then Exit(0);
    if (Milliseconds <> Cardinal(-1)) and (GetTickCount64 - Start >= Milliseconds) then
      Exit(258);
    _thr_nanosleep(@Req, nil);
  end;
end;
{$ELSE}
function WaitForMultipleObjects(Count: Cardinal; Handles: Pointer; WaitAll: LongBool; Milliseconds: Cardinal): Cardinal; stdcall;
  external 'kernel32.dll' name 'WaitForMultipleObjects';
function GetTickCount64: UInt64; stdcall; external 'kernel32.dll' name 'GetTickCount64';
{$ENDIF}

{ EAggregateException }

constructor EAggregateException.Create(const AExceptionArray: array of Exception);
begin
  Create(SAggregateException, AExceptionArray);
end;

constructor EAggregateException.Create(const AMessage: string; const AExceptionArray: array of Exception);
var
  I: Integer;
begin
  inherited Create(AMessage);
  SetLength(FInnerExceptions, Length(AExceptionArray));
  for I := 0 to High(AExceptionArray) do
    FInnerExceptions[I] := AExceptionArray[I];
end;

destructor EAggregateException.Destroy;
var
  I: Integer;
begin
  { Each is what a catch-all acquired, a C# exception among them, which TObject's Free cannot free (System's _FreeObject). }
  for I := 0 to High(FInnerExceptions) do
    _FreeObject(FInnerExceptions[I]);
  inherited Destroy;
end;

procedure EAggregateException.Add(AException: Exception);
begin
  SetLength(FInnerExceptions, Length(FInnerExceptions) + 1);
  FInnerExceptions[High(FInnerExceptions)] := AException;
end;

function EAggregateException.GetCount: Integer;
begin
  Result := Length(FInnerExceptions);
end;

function EAggregateException.GetInnerException(Index: Integer): Exception;
begin
  Result := FInnerExceptions[Index];
end;

{ A copy of an exception that a wait gave before: its class and message. }
function CopyOf(E: TObject): Exception;
begin
  if E is Exception then
    Result := ExceptClass(E.ClassType).Create(Exception(E).Message)
  else
    Result := Exception.Create(E.ClassName);
end;

{ The exception being handled, acquired, as an Exception: itself where it is one, else an Exception of its class's name,
  the object freed, since what is not an Exception (a C# exception among them, which TObject's Free cannot free) has no
  Message to read (TO-DO-PAS "Native Pascal: A C# Exception in Pascal's Handlers"). }
function AcquiredException: Exception;
var
  Raised: TObject;
begin
  Raised := AcquireExceptionObject;
  if Raised is Exception then
    Result := Exception(Raised)
  else
  begin
    Result := CopyOf(Raised);
    _FreeObject(Raised);
  end;
end;

{ The pool's workers. }

type
  TWorkItem = class
    Proc: TProc;
  end;

  TPoolWorker = class(TThread)
  private
    FPool: TThreadPool;
  protected
    procedure Execute; override;
  end;

threadvar
  CurrentPool: TThreadPool;

var
  { The default pool, made when first asked for: a TObject, which an atomic exchange takes as a var. }
  DefaultPool: TObject;
  NextTaskId: Integer;

procedure TPoolWorker.Execute;
var
  Item: TObject;
begin
  CurrentPool := FPool;
  repeat
    Item := FPool.Take;
    if Item <> nil then
    begin
      try
        TWorkItem(Item).Proc();
      except
        { A work item's exception ends the item, not the worker; a task keeps its own (TTask.Execute). }
      end;
      Item.Free;
      FPool.Idle;
    end;
  until Item = nil;
end;

{ TThreadPool }

constructor TThreadPool.Create;
begin
  inherited Create;
  FLock := TCriticalSection.Create;
  FWork := TSemaphore.Create(nil, 0, MaxInt, '');
  FQueue := TList.Create;
  FWorkers := TList.Create;
  FMinWorkers := TThread.ProcessorCount;
  if FMinWorkers < 1 then
    FMinWorkers := 1;
  FMaxWorkers := FMinWorkers * 25;
end;

destructor TThreadPool.Destroy;
var
  I: Integer;
  Worker: TPoolWorker;
begin
  FLock.Enter;
  FClosing := True;
  FLock.Leave;
  for I := 0 to FWorkers.Count - 1 do
    FWork.Release;
  for I := 0 to FWorkers.Count - 1 do
  begin
    Worker := TPoolWorker(FWorkers[I]);
    Worker.WaitFor;
    Worker.Free;
  end;
  for I := 0 to FQueue.Count - 1 do
    TObject(FQueue[I]).Free;
  FWorkers.Free;
  FQueue.Free;
  FWork.Free;
  FLock.Free;
  inherited Destroy;
end;

{ A worker started where an item waits that no idle worker will take, within the counts; the lock held. }
procedure TThreadPool.StartWorkerIfNeeded;
var
  Worker: TPoolWorker;
begin
  if FClosing or (FQueue.Count <= FIdle) or (FWorkers.Count >= FMaxWorkers) or (FWorkers.Count - FBlocked >= FMinWorkers) then
    Exit;
  Worker := TPoolWorker.Create(True);
  Worker.FPool := Self;
  FWorkers.Add(Worker);
  Inc(FIdle);
  Worker.Start;
end;

{ The next item, waiting for one; nil once the pool closes. }
function TThreadPool.Take: TObject;
begin
  Result := nil;
  FWork.Acquire;
  FLock.Enter;
  try
    if not FClosing and (FQueue.Count > 0) then
    begin
      Result := TObject(FQueue[0]);
      FQueue.Delete(0);
      Dec(FIdle);
    end;
  finally
    FLock.Leave;
  end;
end;

{ A worker done with its item, idle again. }
procedure TThreadPool.Idle;
begin
  FLock.Enter;
  Inc(FIdle);
  FLock.Leave;
end;

procedure TThreadPool.QueueWorkItem(const WorkerEvent: TProc);
var
  Item: TWorkItem;
begin
  Item := TWorkItem.Create;
  Item.Proc := WorkerEvent;
  FLock.Enter;
  try
    FQueue.Add(Item);
    StartWorkerIfNeeded;
  finally
    FLock.Leave;
  end;
  FWork.Release;
end;

procedure TThreadPool.QueueWorkItem(Sender: TObject; WorkerEvent: TNotifyEvent);
begin
  QueueWorkItem(procedure
    begin
      WorkerEvent(Sender);
    end);
end;

function TThreadPool.SetMaxWorkerThreads(Value: Integer): Boolean;
begin
  FLock.Enter;
  Result := Value >= FMinWorkers;
  if Result then
    FMaxWorkers := Value;
  FLock.Leave;
end;

function TThreadPool.SetMinWorkerThreads(Value: Integer): Boolean;
begin
  FLock.Enter;
  Result := (Value >= 1) and (Value <= FMaxWorkers);
  if Result then
    FMinWorkers := Value;
  FLock.Leave;
end;

{ A worker of this pool about to wait, which lets the pool start another. }
procedure TThreadPool.BeginBlocking;
begin
  FLock.Enter;
  Inc(FBlocked);
  StartWorkerIfNeeded;
  FLock.Leave;
end;

procedure TThreadPool.EndBlocking;
begin
  FLock.Enter;
  Dec(FBlocked);
  FLock.Leave;
end;

class function TThreadPool.GetDefault: TThreadPool;
var
  Made: TThreadPool;
begin
  if DefaultPool = nil then
  begin
    Made := TThreadPool.Create;
    if TInterlocked.CompareExchange<TObject>(DefaultPool, Made, nil) <> nil then
      Made.Free;
  end;
  Result := TThreadPool(DefaultPool);
end;

class function TThreadPool.GetCurrent: TThreadPool;
begin
  Result := CurrentPool;
  if Result = nil then
    Result := GetDefault;
end;

{ A wait in a worker of a pool, which lets the pool start another while it waits. }
procedure BeginWait;
begin
  if CurrentPool <> nil then
    CurrentPool.BeginBlocking;
end;

procedure EndWait;
begin
  if CurrentPool <> nil then
    CurrentPool.EndBlocking;
end;

{ TTask }

constructor TTask.CreateTask(const AProc: TProc; APool: TThreadPool);
begin
  inherited Create;
  FProc := AProc;
  FPool := APool;
  FId := AtomicIncrement(NextTaskId);
  FStatus := Ord(TTaskStatus.Created);
  FDone := TEvent.Create(nil, True, False, '');
end;

destructor TTask.Destroy;
begin
  { What the task's catch-all acquired, a C# exception among them, which TObject's Free cannot free (System's _FreeObject). }
  _FreeObject(FException);
  FCopy.Free;
  FDone.Free;
  inherited Destroy;
end;

class function TTask.Create(const Proc: TProc; APool: TThreadPool): ITask;
begin
  Result := TTask.CreateTask(Proc, APool);
end;

class function TTask.Create(Sender: TObject; Event: TNotifyEvent; APool: TThreadPool): ITask;
begin
  Result := TTask.CreateTask(procedure
    begin
      Event(Sender);
    end, APool);
end;

class function TTask.Run(const Proc: TProc; APool: TThreadPool): ITask;
begin
  Result := TTask.CreateTask(Proc, APool);
  Result.Start;
end;

class function TTask.Future<T>(const Func: TFunc<T>; APool: TThreadPool): IFuture<T>;
begin
  Result := TFuture<T>.CreateFuture(Func, APool);
  Result.StartFuture;
end;

function TTask.GetId: Integer;
begin
  Result := FId;
end;

function TTask.GetStatus: TTaskStatus;
begin
  Result := TTaskStatus(FStatus);
end;

procedure TTask.Perform;
begin
  FProc();
end;

{ The task taken to run, where it waits to: by the pool's worker or by a thread that waits for it, whichever is first. }
function TTask.Claim: Boolean;
begin
  Result := AtomicCmpExchange(FStatus, Ord(TTaskStatus.Running), Ord(TTaskStatus.WaitingToRun)) = Ord(TTaskStatus.WaitingToRun);
end;

threadvar
  CurrentTaskObject: TTask;

procedure TTask.Execute;
var
  Outer: TTask;
begin
  Outer := CurrentTaskObject;
  CurrentTaskObject := Self;
  try
    Perform;
    Finish(TTaskStatus.Completed);
  except
    on E: EOperationCancelled do
      if FCancelRequested then
        Finish(TTaskStatus.Canceled)
      else
        Failed;
    else
      Failed;
  end;
  CurrentTaskObject := Outer;
end;

{ The task failed with the exception being handled: kept, with a copy of its class and message for the waits after the
  first, which gives the exception itself. }
procedure TTask.Failed;
begin
  FException := AcquireExceptionObject;
  FCopy := CopyOf(FException);
  Finish(TTaskStatus.Exception);
end;

class function TTask.CurrentTask: ITask;
begin
  Result := CurrentTaskObject;
end;

procedure TTask.Finish(Status: TTaskStatus);
begin
  AtomicExchange(FStatus, Ord(Status));
  FDone.SetEvent;
end;

function TTask.Start: ITask;
var
  Pool: TThreadPool;
  Me: TTask;
  Held: ITask;
begin
  if AtomicCmpExchange(FStatus, Ord(TTaskStatus.WaitingToRun), Ord(TTaskStatus.Created)) <> Ord(TTaskStatus.Created) then
    raise EInvalidOperation.Create('Task already started');
  Result := Self;
  Pool := FPool;
  if Pool = nil then
    Pool := TThreadPool.Default;
  { The queued item holds the task until it runs. }
  Me := Self;
  Held := Self;
  Pool.QueueWorkItem(procedure
    begin
      if Me.Claim then
        Me.Execute;
      Held := nil;
    end);
end;

{ Whether the task is done within Timeout milliseconds: run here where it waits to run. }
procedure TTask.WaitDone(Timeout: Cardinal; var Done: Boolean);
begin
  if Claim then
    Execute;
  Done := FDone.WaitFor(0) = wrSignaled;
  if not Done and (Timeout > 0) then
  begin
    BeginWait;
    try
      Done := FDone.WaitFor(Timeout) = wrSignaled;
    finally
      EndWait;
    end;
  end;
end;

{ The task's exception for a wait to raise: its own the first time, a copy later. }
function TTask.TakeException: Exception;
begin
  if TTaskStatus(FStatus) = TTaskStatus.Canceled then
    Result := EOperationCancelled.Create(SOperationCancelled)
  else if FException is Exception then
  begin
    Result := Exception(FException);
    FException := nil;
  end
  else
    Result := CopyOf(FCopy);
end;

function TTask.Wait(Timeout: Cardinal): Boolean;
begin
  WaitDone(Timeout, Result);
  if Result then
    case TTaskStatus(FStatus) of
      TTaskStatus.Exception:
        raise EAggregateException.Create([TakeException]);
      TTaskStatus.Canceled:
        raise EOperationCancelled.Create(SOperationCancelled);
    end;
end;

procedure TTask.Cancel;
begin
  FCancelRequested := True;
  if (AtomicCmpExchange(FStatus, Ord(TTaskStatus.Canceled), Ord(TTaskStatus.WaitingToRun)) = Ord(TTaskStatus.WaitingToRun))
    or (AtomicCmpExchange(FStatus, Ord(TTaskStatus.Canceled), Ord(TTaskStatus.Created)) = Ord(TTaskStatus.Created)) then
    FDone.SetEvent;
end;

procedure TTask.CheckCanceled;
begin
  if FCancelRequested then
    raise EOperationCancelled.Create(SOperationCancelled);
end;

class function TTask.WaitForAll(const Tasks: array of ITask; Timeout: Cardinal): Boolean;
var
  Start: UInt64;
  Spent: UInt64;
  Left: Cardinal;
  I: Integer;
  Done: Boolean;
  Gathered: EAggregateException;
begin
  Start := GetTickCount64;
  Result := True;
  for I := 0 to High(Tasks) do
  begin
    Left := Timeout;
    if Timeout <> INFINITE then
    begin
      Spent := GetTickCount64 - Start;
      if Spent >= Timeout then
        Left := 0
      else
        Left := Timeout - Cardinal(Spent);
    end;
    (Tasks[I] as TTask).WaitDone(Left, Done);
    if not Done then
      Result := False;
  end;
  if not Result then
    Exit;
  Gathered := nil;
  for I := 0 to High(Tasks) do
    if TTaskStatus((Tasks[I] as TTask).FStatus) in [TTaskStatus.Exception, TTaskStatus.Canceled] then
    begin
      if Gathered = nil then
        Gathered := EAggregateException.Create([]);
      Gathered.Add((Tasks[I] as TTask).TakeException);
    end;
  if Gathered <> nil then
    raise Gathered;
end;

class function TTask.WaitForAny(const Tasks: array of ITask; Timeout: Cardinal): Integer;
var
  Handles: array[0..63] of THandle;
  Count, I: Integer;
  Signaled: Cardinal;
begin
  Result := -1;
  for I := 0 to High(Tasks) do
    if (Tasks[I] as TTask).FDone.WaitFor(0) = wrSignaled then
      Exit(I);
  Count := Length(Tasks);
  if Count = 0 then
    Exit;
  if Count > 64 then
    raise EArgumentOutOfRangeException.Create('WaitForAny waits for at most 64 tasks');
  for I := 0 to Count - 1 do
    Handles[I] := (Tasks[I] as TTask).FDone.Handle;
  BeginWait;
  try
    Signaled := WaitForMultipleObjects(Count, @Handles[0], False, Timeout);
  finally
    EndWait;
  end;
  if Signaled < Cardinal(Count) then
    Result := Signaled;
end;

{ TFuture<T> }

constructor TFuture<T>.CreateFuture(const AFunc: TFunc<T>; APool: TThreadPool);
begin
  inherited CreateTask(nil, APool);
  FFunc := AFunc;
end;

procedure TFuture<T>.Perform;
begin
  FResult := FFunc();
end;

function TFuture<T>.StartFuture: IFuture<T>;
begin
  Start;
  Result := Self;
end;

function TFuture<T>.GetValue: T;
begin
  Wait;
  Result := FResult;
end;

{ TParallel.TLoopState: one for the loop, the iteration that calls Break or ShouldExit its thread's (LoopIteration). }

threadvar
  LoopIteration: Int64;

constructor TParallel.TLoopState.Create;
begin
  inherited Create;
  FLock := TCriticalSection.Create;
end;

destructor TParallel.TLoopState.Destroy;
begin
  FLock.Free;
  inherited Destroy;
end;

procedure TParallel.TLoopState.Break;
begin
  FLock.Enter;
  if not FBroken or (LoopIteration < FLowestBreak) then
    FLowestBreak := LoopIteration;
  FBroken := True;
  FLock.Leave;
end;

procedure TParallel.TLoopState.Stop;
begin
  FStopped := True;
end;

function TParallel.TLoopState.ShouldExit: Boolean;
begin
  Result := FStopped or FFaulted or FBroken and (LoopIteration > FLowestBreak);
end;

{ The loop: its iterations in blocks, a task each, the first block's run here; each iteration's index its thread's
  LoopIteration while it runs, the one before kept for a loop around it. }

type
  TLoopBody = reference to procedure(Index: Int64; State: TParallel.TLoopState);

function RunLoop(LowBound, HighBound, Stride: Int64; const Body: TLoopBody; APool: TThreadPool): TParallel.TLoopResult;
var
  Count, Blocks, PerBlock, Last: Int64;
  Tasks: TArray<ITask>;
  State: TParallel.TLoopState;
  Errors: EAggregateException;
  B: Integer;
  Work: TProc;

  function Block(First, Final: Int64): TProc;
  begin
    Result := procedure
      var
        K, Index, Outer: Int64;
      begin
        Outer := LoopIteration;
        K := First;
        while (K <= Final) and not State.FStopped and not State.FFaulted do
        begin
          Index := LowBound + K * Stride;
          if State.FBroken and (Index > State.FLowestBreak) then
            Break;
          LoopIteration := Index;
          try
            Body(Index, State);
          except
            State.FLock.Enter;
            Errors.Add(AcquiredException);
            State.FFaulted := True;
            State.FLock.Leave;
          end;
          Inc(K);
        end;
        LoopIteration := Outer;
      end;
  end;

begin
  Result.FCompleted := True;
  Result.FLowestBreakIteration := Null;
  if (Stride <= 0) or (HighBound < LowBound) then
    Exit;
  Count := (HighBound - LowBound) div Stride + 1;
  Blocks := TThread.ProcessorCount * 2;
  if Blocks < 1 then
    Blocks := 1;
  if Blocks > Count then
    Blocks := Count;
  PerBlock := (Count + Blocks - 1) div Blocks;
  State := TParallel.TLoopState.Create;
  Errors := EAggregateException.Create([]);
  try
    B := 1;
    while B * PerBlock < Count do
    begin
      Last := B * PerBlock + PerBlock - 1;
      if Last > Count - 1 then
        Last := Count - 1;
      SetLength(Tasks, Length(Tasks) + 1);
      Work := Block(B * PerBlock, Last);
      Tasks[High(Tasks)] := TTask.Run(Work, APool);
      Inc(B);
    end;
    Work := Block(0, PerBlock - 1);
    Work();
    TTask.WaitForAll(Tasks);
    Result.FCompleted := not State.FStopped and not State.FBroken and not State.FFaulted;
    if State.FBroken then
      Result.FLowestBreakIteration := State.FLowestBreak;
  finally
    State.Free;
  end;
  if Errors.Count > 0 then
    raise Errors;
  Errors.Free;
end;

class function TParallel.&For(ALowInclusive, AHighInclusive: Integer; const AIteratorEvent: TProc<Integer>): TLoopResult;
begin
  Result := &For(ALowInclusive, AHighInclusive, AIteratorEvent, nil);
end;

class function TParallel.&For(ALowInclusive, AHighInclusive: Integer; const AIteratorEvent: TProc<Integer>; APool: TThreadPool): TLoopResult;
begin
  Result := RunLoop(ALowInclusive, AHighInclusive, 1,
    procedure(Index: Int64; State: TLoopState)
    begin
      AIteratorEvent(Integer(Index));
    end, APool);
end;

class function TParallel.&For(ALowInclusive, AHighInclusive: Integer; const AIteratorEvent: TProc<Integer, TLoopState>): TLoopResult;
begin
  Result := RunLoop(ALowInclusive, AHighInclusive, 1,
    procedure(Index: Int64; State: TLoopState)
    begin
      AIteratorEvent(Integer(Index), State);
    end, nil);
end;

class function TParallel.&For(AStride, ALowInclusive, AHighInclusive: Integer; const AIteratorEvent: TProc<Integer>): TLoopResult;
begin
  if AStride < 1 then
    raise EArgumentOutOfRangeException.Create('Argument out of range');
  Result := RunLoop(ALowInclusive, AHighInclusive, AStride,
    procedure(Index: Int64; State: TLoopState)
    begin
      AIteratorEvent(Integer(Index));
    end, nil);
end;

class function TParallel.&For(ALowInclusive, AHighInclusive: Int64; const AIteratorEvent: TProc<Int64>): TLoopResult;
begin
  Result := RunLoop(ALowInclusive, AHighInclusive, 1,
    procedure(Index: Int64; State: TLoopState)
    begin
      AIteratorEvent(Index);
    end, nil);
end;

class function TParallel.&For(ALowInclusive, AHighInclusive: Int64; const AIteratorEvent: TProc<Int64, TLoopState>): TLoopResult;
begin
  Result := RunLoop(ALowInclusive, AHighInclusive, 1,
    procedure(Index: Int64; State: TLoopState)
    begin
      AIteratorEvent(Index, State);
    end, nil);
end;

initialization

finalization
  DefaultPool.Free;
end.
