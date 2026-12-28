program ClassesAsyncResults;

{ Asynchronous results and login credentials (TO-DO-PAS "System.Classes for the VCL: Asynchronous Results and Login
  Credentials"): TComponent.BeginInvoke of procedures and functions, anonymous and methods, with an array of const and
  without, on the main thread (run at once, CompletedSynchronously, an exception raised at once) and from another thread
  (queued for CheckSynchronize, EndInvoke waiting for it, an exception kept and raised by EndInvoke, the parameters copied
  before the caller's frame is gone); EndInvoke and EndFunctionInvoke's results; a TBaseAsyncResult of its own, scheduled
  for later and dispatched by TBaseAsyncResult.Dispatch, cancelled, its wait event; ENoConstructException, a nil
  procedure, BeginInvoke while the component is destroyed; TMultiWaitEvent's waits; TLoginCredentialService's handlers by
  context, the default, a callback of a method or of an anonymous function, unregistered, none. Its output is dcc64's. }

{$APPTYPE CONSOLE}

uses
  Winapi.Windows, System.Types, System.SysUtils, System.Classes;

type
  THandlers = class
  public
    Calls: Integer;
    procedure Proc(const ASyncResult: IAsyncResult);
    procedure Func(const ASyncResult: IAsyncResult; out Result: TObject);
    procedure ProcParams(const ASyncResult: IAsyncResult; const Params: array of const);
    procedure FuncParams(const ASyncResult: IAsyncResult; out Result: TObject; const Params: array of const);
  end;

  { A result of its own: kept by Schedule until Dispatch, cancelled where it says so. }
  TKeptResult = class(TBaseAsyncResult)
  private
    FName: string;
    FCancels: Boolean;
  protected
    procedure AsyncDispatch; override;
    procedure Schedule; override;
    function DoCancel: Boolean; override;
  public
    constructor CreateNamed(const AName: string; AContext: TObject; ACancels: Boolean);
  end;

  TDestroyedComponent = class(TComponent)
  public
    destructor Destroy; override;
  end;

  TLogins = class
    class procedure UserPassword(Sender: TObject; Callback: TLoginCredentialService.TLoginEvent; var Success: Boolean);
    class procedure WithDomain(Sender: TObject; Callback: TLoginCredentialService.TLoginEvent; var Success: Boolean);
    class procedure Refusing(Sender: TObject; Callback: TLoginCredentialService.TLoginEvent; var Success: Boolean);
  end;

  TLoginReceiver = class
    Received: string;
    procedure Receive(Sender: TObject; const Username, Password, Domain: string; var Handled: Boolean);
  end;

var
  Kept: TKeptResult;
  ThreadText: string;
  ThreadReady, ThreadDone: Boolean;

function Describe(const Params: array of const): string;
var
  I: Integer;
begin
  Result := '';
  for I := 0 to High(Params) do
  begin
    if I > 0 then
      Result := Result + ', ';
    case Params[I].VType of
      vtInteger: Result := Result + 'Integer ' + IntToStr(Params[I].VInteger);
      vtBoolean: Result := Result + 'Boolean ' + BoolToStr(Params[I].VBoolean, True);
      vtExtended: Result := Result + 'Extended ' + FloatToStr(Params[I].VExtended^);
      vtInt64: Result := Result + 'Int64 ' + IntToStr(Params[I].VInt64^);
      vtUnicodeString: Result := Result + 'string ' + string(Params[I].VUnicodeString);
      vtWideChar: Result := Result + 'WideChar ' + Params[I].VWideChar;
      vtObject: Result := Result + 'object ' + Params[I].VObject.ClassName;
      vtPWideChar: Result := Result + 'PWideChar ' + string(Params[I].VPWideChar);
    else
      Result := Result + 'kind ' + IntToStr(Params[I].VType);
    end;
  end;
end;

procedure THandlers.Proc(const ASyncResult: IAsyncResult);
begin
  Inc(Calls);
  Writeln('method procedure, completed ', ASyncResult.IsCompleted);
end;

procedure THandlers.Func(const ASyncResult: IAsyncResult; out Result: TObject);
begin
  Inc(Calls);
  Result := Self;
end;

procedure THandlers.ProcParams(const ASyncResult: IAsyncResult; const Params: array of const);
begin
  Inc(Calls);
  Writeln('method procedure of ', Describe(Params));
end;

procedure THandlers.FuncParams(const ASyncResult: IAsyncResult; out Result: TObject; const Params: array of const);
begin
  Inc(Calls);
  Writeln('method function of ', Describe(Params));
  Result := ASyncResult.AsyncContext;
end;

constructor TKeptResult.CreateNamed(const AName: string; AContext: TObject; ACancels: Boolean);
begin
  inherited Create(AContext);
  FName := AName;
  FCancels := ACancels;
end;

procedure TKeptResult.AsyncDispatch;
begin
  Writeln(FName, ' dispatched, cancelled ', IsCancelled);
end;

procedure TKeptResult.Schedule;
begin
  Kept := Self;
end;

function TKeptResult.DoCancel: Boolean;
begin
  Result := FCancels;
end;

destructor TDestroyedComponent.Destroy;
begin
  Destroying;
  try
    BeginInvoke(procedure begin Writeln('not called') end);
  except
    on E: EInvalidOperation do
      Writeln(E.ClassName, ': ', E.Message);
  end;
  inherited;
end;

class procedure TLogins.UserPassword(Sender: TObject; Callback: TLoginCredentialService.TLoginEvent; var Success: Boolean);
begin
  Callback(Sender, 'alice', 'secret', '', Success);
end;

class procedure TLogins.WithDomain(Sender: TObject; Callback: TLoginCredentialService.TLoginEvent; var Success: Boolean);
begin
  Callback(Sender, 'bob', 'hidden', 'CORP', Success);
end;

class procedure TLogins.Refusing(Sender: TObject; Callback: TLoginCredentialService.TLoginEvent; var Success: Boolean);
begin
  Success := False;
end;

procedure TLoginReceiver.Receive(Sender: TObject; const Username, Password, Domain: string; var Handled: Boolean);
begin
  Received := Username + '/' + Password + '/' + Domain + ' from ' + Sender.ClassName;
  Handled := True;
end;

{ Begins a call with this frame's values, then the frame is gone before the call runs. }
function BeginWithLocals(C: TComponent; N: Integer): IAsyncResult;
var
  S: string;
  X: Extended;
  Big: Int64;
  Chars: array[0..7] of WideChar;
begin
  S := 'text' + IntToStr(N);
  X := N / 4;
  Big := Int64(N) * 1000000000;
  StrPCopy(PWideChar(@Chars[0]), 'chars' + IntToStr(N));
  Result := C.BeginInvoke(
    procedure (const Params: array of const)
    begin
      ThreadText := ThreadText + 'queued call of ' + Describe(Params) + ', on the main thread ' + BoolToStr(GetCurrentThreadId = MainThreadID, True) + sLineBreak;
    end, [S, X, Big, PWideChar(@Chars[0]), N]);
end;

function Scribble(Depth: Integer): Integer;
var
  Filler: array[0..63] of Integer;
  I: Integer;
begin
  for I := 0 to High(Filler) do
    Filler[I] := Depth * I;
  if Depth > 0 then
    Result := Scribble(Depth - 1) + Filler[Depth]
  else
    Result := Filler[1];
end;

procedure MainThreadCalls(C: TComponent; H: THandlers);
var
  R: IAsyncResult;
  Context: TObject;
  P: TProc;
begin
  Writeln('-- the main thread');
  R := C.BeginInvoke(procedure begin Writeln('anonymous procedure') end);
  Writeln('completed ', R.IsCompleted, ', synchronously ', R.CompletedSynchronously, ', cancelled ', R.IsCancelled, ', context ', R.AsyncContext = nil);
  C.EndInvoke(R);
  Context := TObject.Create;
  R := C.BeginInvoke(procedure begin Writeln('with a context') end, Context);
  Writeln('context given ', R.AsyncContext = Context);
  R := C.BeginInvoke<Integer>(function: Integer begin Result := 6 * 7 end);
  Writeln('function gives ', C.EndInvoke<Integer>(R));
  R := C.BeginInvoke<string>(function: string begin Result := 'a string' end);
  Writeln('function gives ', C.EndInvoke<string>(R));
  R := C.BeginInvoke(
    procedure (const Params: array of const)
    begin
      Writeln('procedure of ', Describe(Params));
    end, [1, 'two', 3.5, True, Int64(7), H, 'c']);
  C.EndInvoke(R);
  R := C.BeginInvoke<Integer>(
    function (const Params: array of const): Integer
    begin
      Result := Params[0].VInteger + Params[1].VInteger;
    end, [20, 22]);
  Writeln('function of parameters gives ', C.EndInvoke<Integer>(R));
  R := C.BeginInvoke(H.Proc);
  C.EndInvoke(R);
  R := C.BeginInvoke(H.Func);
  Writeln('method function gives ', C.EndFunctionInvoke(R) = H);
  R := C.BeginInvoke(H.ProcParams, ['x', 2]);
  R := C.BeginInvoke(H.FuncParams, [3.25], Context);
  Writeln('method function of parameters gives the context ', C.EndFunctionInvoke(R) = Context);
  Writeln('method calls ', H.Calls);
  try
    C.BeginInvoke(procedure begin raise Exception.Create('raised in the call') end);
  except
    on E: Exception do
      Writeln('raised at once: ', E.ClassName, ': ', E.Message);
  end;
  P := nil;
  try
    C.BeginInvoke(P);
  except
    on E: Exception do
      Writeln(E.ClassName, ': ', E.Message);
  end;
  R := nil;
  Context.Free;
end;

procedure KeptResults;
var
  R: IAsyncResult;
  Context: TObject;
begin
  Writeln('-- results of their own');
  try
    TKeptResult.Create;
  except
    on E: Exception do
      Writeln(E.ClassName, ': ', E.Message);
  end;
  Context := TObject.Create;
  R := TKeptResult.CreateNamed('first', Context, False).Invoke;
  Writeln('kept ', Kept <> nil, ', completed ', R.IsCompleted, ', event ', Ord(R.AsyncWaitEvent.WaitFor(0)));
  Writeln('cancel ', R.Cancel, ', cancelled ', R.IsCancelled);
  TBaseAsyncResult.Dispatch(Kept);
  Writeln('completed ', R.IsCompleted, ', synchronously ', R.CompletedSynchronously);
  R := TKeptResult.CreateNamed('second', nil, True).Invoke;
  Writeln('cancel ', R.Cancel, ', cancelled ', R.IsCancelled, ', again ', R.Cancel);
  TBaseAsyncResult.Dispatch(Kept);
  Writeln('completed ', R.IsCompleted, ', cancel after ', R.Cancel);
  R := nil;
  Kept := nil;
  Context.Free;
end;

{ Delphi's TMultiWaitEvent sees only a SetEvent during a wait, Native Pascal's an event set before it as well, and
  Delphi's raises EAbstractError for an empty array of events, Native Pascal's EArgumentOutOfRangeException: what both do
  is checked, waits that time out and a thread's wait that an event set again and again ends. }
procedure WaitEvents;
var
  E0, E1: TMultiWaitEvent;
  Index: Integer;
  T: TThread;
  Waited: TWaitResult;
  Done: Boolean;
begin
  Writeln('-- wait events');
  E0 := TMultiWaitEvent.Create;
  E1 := TMultiWaitEvent.Create;
  Writeln('none set: ', Ord(E0.WaitFor(0)), ' ', Ord(E1.WaitFor(10)), ' ', Ord(TMultiWaitEvent.WaitForAny([E0, E1], 0)), ' ',
    Ord(TMultiWaitEvent.WaitForAny([E0, E1], Index, 10)), ' ', Index, ' ', Ord(TMultiWaitEvent.WaitForAll([E0, E1], 10)));
  Done := False;
  T := TThread.CreateAnonymousThread(
    procedure
    begin
      Waited := E1.WaitFor(INFINITE);
      Done := True;
    end);
  T.FreeOnTerminate := False;
  T.Start;
  while not Done do
  begin
    E1.SetEvent;
    Sleep(1);
  end;
  T.WaitFor;
  T.Free;
  Writeln('set for a thread ', Ord(Waited));
  E0.Free;
  E1.Free;
end;

procedure ThreadCalls(C: TComponent);
var
  T: TThread;
begin
  Writeln('-- another thread');
  ThreadText := '';
  ThreadReady := False;
  ThreadDone := False;
  T := TThread.CreateAnonymousThread(
    procedure
    var
      R: IAsyncResult;
      Value: Integer;
    begin
      R := BeginWithLocals(C, 9);
      Scribble(20);
      ThreadReady := True;
      C.EndInvoke(R);
      ThreadText := ThreadText + 'ended, synchronously ' + BoolToStr(R.CompletedSynchronously, True) + sLineBreak;
      R := C.BeginInvoke<Integer>(function: Integer begin Result := 100 + Ord(GetCurrentThreadId = MainThreadID) end);
      Value := C.EndInvoke<Integer>(R);
      ThreadText := ThreadText + 'function gives ' + IntToStr(Value) + ', completed ' + BoolToStr(R.IsCompleted, True) + sLineBreak;
      R := C.BeginInvoke(procedure begin raise EConvertError.Create('raised on the main thread') end);
      try
        C.EndInvoke(R);
      except
        on E: Exception do
          ThreadText := ThreadText + 'kept and raised by EndInvoke: ' + E.ClassName + ': ' + E.Message + sLineBreak;
      end;
      try
        C.EndInvoke(R);
        ThreadText := ThreadText + 'raised once' + sLineBreak;
      except
        on E: Exception do
          ThreadText := ThreadText + 'raised again' + sLineBreak;
      end;
      ThreadDone := True;
    end);
  T.FreeOnTerminate := False;
  T.Start;
  while not ThreadReady do
    Sleep(1);
  while not ThreadDone do
    CheckSynchronize(5);
  T.WaitFor;
  T.Free;
  Write(ThreadText);
end;

procedure Logins;
var
  Username, Password, Domain: string;
  Receiver: TLoginReceiver;
  Success: Boolean;
begin
  Writeln('-- login credentials');
  Writeln('none registered ', Assigned(TLoginCredentialService.GetLoginCredentialEvent('')));
  try
    TLoginCredentialService.GetLoginCredentials('', Username, Password);
  except
    on E: Exception do
      Writeln(E.ClassName, ': ', E.Message);
  end;
  TLoginCredentialService.RegisterLoginHandler(TLoginCredentialService.Default, TLogins.UserPassword);
  TLoginCredentialService.RegisterLoginHandler(TLoginCredentialService.DefaultUsrPwDm, TLogins.WithDomain);
  TLoginCredentialService.RegisterLoginHandler(TLoginCredentialService.DefaultUsrPwDm, TLogins.WithDomain);
  TLoginCredentialService.RegisterLoginHandler('Refuse', TLogins.Refusing);
  Success := TLoginCredentialService.GetLoginCredentials('', Username, Password);
  Writeln('default ', Success, ' ', Username, ' ', Password);
  Success := TLoginCredentialService.GetLoginCredentials('defaultusrpwdm', Username, Password, Domain);
  Writeln('by context ', Success, ' ', Username, ' ', Password, ' ', Domain);
  Success := TLoginCredentialService.GetLoginCredentials('Unknown', Username, Password, Domain);
  Writeln('unknown context, the default ', Success, ' ', Username, ' ', Password, ' [', Domain, ']');
  Username := 'kept';
  Success := TLoginCredentialService.GetLoginCredentials('Refuse', Username, Password);
  Writeln('refused ', Success, ' ', Username);
  Receiver := TLoginReceiver.Create;
  Success := TLoginCredentialService.GetLoginCredentials(TLoginCredentialService.DefaultUsrPwDm, Receiver, Receiver.Receive);
  Writeln('callback of a method ', Success, ' ', Receiver.Received);
  Receiver.Free;
  Success := TLoginCredentialService.GetLoginCredentials('',
    function (const AUsername, APassword, ADomain: string): Boolean
    begin
      Writeln('anonymous callback ', AUsername, ' ', APassword);
      Result := False;
    end);
  Writeln('anonymous callback refused ', Success);
  TLoginCredentialService.UnregisterLoginHandler(TLoginCredentialService.DefaultUsrPwDm, TLogins.WithDomain);
  Success := TLoginCredentialService.GetLoginCredentials(TLoginCredentialService.DefaultUsrPwDm, Username, Password, Domain);
  Writeln('unregistered once ', Success, ' ', Username, ' [', Domain, ']');
  TLoginCredentialService.UnregisterLoginHandler(TLoginCredentialService.Default, TLogins.UserPassword);
  TLoginCredentialService.UnregisterLoginHandler('Refuse', TLogins.Refusing);
  Writeln('all unregistered ', Assigned(TLoginCredentialService.GetLoginCredentialEvent('Refuse')));
end;

var
  C: TComponent;
  H: THandlers;
begin
  C := TComponent.Create(nil);
  H := THandlers.Create;
  MainThreadCalls(C, H);
  KeptResults;
  WaitEvents;
  ThreadCalls(C);
  Logins;
  Writeln('-- destroyed');
  TDestroyedComponent.Create(nil).Free;
  H.Free;
  C.Free;
  Writeln('done');
end.

(* Output:
-- the main thread
anonymous procedure
completed TRUE, synchronously TRUE, cancelled FALSE, context TRUE
with a context
context given TRUE
function gives 42
function gives a string
procedure of Integer 1, string two, Extended 3.5, Boolean True, Int64 7, object THandlers, WideChar c
function of parameters gives 42
method procedure, completed FALSE
method function gives TRUE
method procedure of WideChar x, Integer 2
method function of Extended 3.25
method function of parameters gives the context TRUE
method calls 4
raised at once: Exception: raised in the call
EArgumentNilException: Argument must not be nil
-- results of their own
ENoConstructException: Class TKeptResult is not intended to be constructed
kept TRUE, completed FALSE, event 1
cancel FALSE, cancelled FALSE
first dispatched, cancelled FALSE
completed TRUE, synchronously TRUE
cancel TRUE, cancelled TRUE, again FALSE
second dispatched, cancelled TRUE
completed TRUE, cancel after TRUE
-- wait events
none set: 1 1 1 1 -1 1
set for a thread 0
-- another thread
queued call of string text9, Extended 2.25, Int64 9000000000, string chars9, Integer 9, on the main thread True
ended, synchronously False
function gives 101, completed True
kept and raised by EndInvoke: EConvertError: raised on the main thread
raised once
-- login credentials
none registered FALSE
ELoginCredentialError: Specified Login Credential Service not found
default TRUE alice secret
by context TRUE bob hidden CORP
unknown context, the default TRUE alice secret []
refused FALSE kept
callback of a method TRUE bob/hidden/CORP from TLoginReceiver
anonymous callback alice secret
anonymous callback refused FALSE
unregistered once TRUE alice []
all unregistered FALSE
-- destroyed
EInvalidOperation: Cannot call BeginInvoke on a TComponent in the process of destruction
done
*)
