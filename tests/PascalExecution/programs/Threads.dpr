program Threads;
{ Threads (TO-DO-PAS "Native Pascal: Threads"), as Delphi's System unit has them: BeginThread starts a thread on a
  function, whose result is the thread's exit code, and EndThread ends one with its own; IsMultiThread is set once a
  thread starts; MainThreadID is the main thread's. What the run-time library keeps of a thread is its own: the
  exception an except block handles (ExceptObject), IOResult and Str's text. AtomicIncrement, AtomicDecrement,
  AtomicExchange and AtomicCmpExchange change a shared variable atomically, and threads share an interface, whose count
  changes atomically. }
uses
  System.SysUtils;

type
  ICounter = interface
    procedure Add;
    function Value: Integer;
  end;

  TCounter = class(TInterfacedObject, ICounter)
  private
    FValue: Integer;
  public
    procedure Add;
    function Value: Integer;
  end;

var
  Total, Down, Flag, Turns: Integer;
  Shared: ICounter;
  Handles: array[0..3] of THandle;
  Ids: array[0..3] of TThreadID;
  Codes: array[0..3] of Cardinal;
  Texts: array[0..3] of string;
  I: Integer;
  Multi: Boolean;

function WaitForSingleObject(Handle: THandle; Milliseconds: Cardinal): Cardinal; stdcall; external 'kernel32.dll';
function GetExitCodeThread(Handle: THandle; Code: PCardinal): LongBool; stdcall; external 'kernel32.dll';
function CloseHandle(Handle: THandle): LongBool; stdcall; external 'kernel32.dll';
function GetCurrentThreadId: Cardinal; stdcall; external 'kernel32.dll';

procedure TCounter.Add;
begin
  AtomicIncrement(FValue);
end;

function TCounter.Value: Integer;
begin
  Result := FValue;
end;

function Work(Parameter: Pointer): Integer;
var
  Index, J: Integer;
  Mine: ICounter;
  F: TextFile;
  S: string;
begin
  Index := NativeInt(Parameter);
  for J := 1 to 50000 do
  begin
    AtomicIncrement(Total);
    AtomicDecrement(Down, 2);
    Mine := Shared;
    Mine.Add;
  end;
  Mine := nil;
  { The exception this thread handles, while the others handle theirs. }
  try
    raise Exception.CreateFmt('thread %d', [Index]);
  except
    on E: Exception do
    begin
      Sleep(5);
      if ExceptObject <> E then
        Exit(-1);
    end;
  end;
  if ExceptObject <> nil then
    Exit(-2);
  { Its own IOResult: a file that is not there. }
  {$I-}
  AssignFile(F, 'no such folder/file' + IntToStr(Index) + '.txt');
  Reset(F);
  {$I+}
  Sleep(5);
  if IOResult = 0 then
    Exit(-3);
  if IOResult <> 0 then
    Exit(-4);
  Str(Index * 111:5, S);
  Texts[Index] := S;
  { One thread sets Flag from 0. }
  if AtomicCmpExchange(Flag, Index + 1, 0) = 0 then
    AtomicIncrement(Turns);
  if Index = 3 then
    EndThread(300 + Index);
  Result := 100 + Index;
end;

begin
  Shared := TCounter.Create;
  WriteLn('main thread: ', MainThreadID = GetCurrentThreadId, ', multithreaded: ', IsMultiThread);
  for I := 0 to High(Handles) do
    Handles[I] := BeginThread(nil, 0, Work, Pointer(I), 0, Ids[I]);
  Multi := IsMultiThread;
  for I := 0 to High(Handles) do
  begin
    WaitForSingleObject(Handles[I], INFINITE);
    GetExitCodeThread(Handles[I], @Codes[I]);
    CloseHandle(Handles[I]);
  end;
  WriteLn('multithreaded: ', Multi, ', ids: ', (Ids[0] <> 0) and (Ids[0] <> Ids[1]));
  WriteLn('exit codes: ', Codes[0], ' ', Codes[1], ' ', Codes[2], ' ', Codes[3]);
  WriteLn('total ', Total, ', down ', Down, ', shared ', Shared.Value, ', turns ', Turns, ', flag set ', Flag > 0);
  WriteLn('str: [', Texts[0], '] [', Texts[1], '] [', Texts[2], '] [', Texts[3], ']');
  WriteLn('the main thread''s exception ', ExceptObject = nil, ', IOResult ', IOResult);
  WriteLn('exchange ', AtomicExchange(Total, 5), ' ', Total);
end.
(* Runs: 8 *)

(* Output:
main thread: TRUE, multithreaded: FALSE
multithreaded: TRUE, ids: TRUE
exit codes: 100 101 102 303
total 200000, down -400000, shared 200000, turns 1, flag set TRUE
str: [    0] [  111] [  222] [  333]
the main thread's exception TRUE, IOResult 0
exchange 200000 5
*)
