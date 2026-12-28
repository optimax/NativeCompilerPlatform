program ThreadVariables;
{ Thread variables (TO-DO-PAS "Native Pascal: The Reference's Smaller Gaps"), as Delphi's threadvar: globals each thread
  has its own of, at first the type's zero (tests\PascalExecution's harness checks that they are thread-local): an
  Integer, a string, a static array and a record, assigned, read, passed by var, through their address, beside an
  ordinary global; the main thread's, then those of threads BeginThread starts, each its own while the others set
  theirs, the main thread's as it set them (TO-DO-PAS "Native Pascal: Threads"). }
uses
  System.SysUtils;

type
  TPoint = record
    X, Y: Integer;
  end;

threadvar
  Counter: Integer;
  Name: string;
  Totals: array[1..3] of Int64;
  Where: TPoint;

var
  Shared: Integer;
  P: PInteger;
  I: Integer;
  Handles: array[0..3] of THandle;
  Ids: array[0..3] of TThreadID;
  Codes: array[0..3] of Cardinal;

function WaitForSingleObject(Handle: THandle; Milliseconds: Cardinal): Cardinal; stdcall; external 'kernel32.dll';
function GetExitCodeThread(Handle: THandle; Code: PCardinal): LongBool; stdcall; external 'kernel32.dll';
function CloseHandle(Handle: THandle): LongBool; stdcall; external 'kernel32.dll';

procedure Bump(var Value: Integer; By: Integer);
begin
  Inc(Value, By);
end;

function Describe: string;
begin
  Result := Name + ' at ' + IntToStr(Where.X) + ',' + IntToStr(Where.Y);
end;

{ A thread's: its own begin at zero, whatever the main thread set; it sets them, lets the others set theirs, and
  finds its own. }
function InThread(Parameter: Pointer): Integer;
var
  Index: Integer;
begin
  Index := NativeInt(Parameter);
  if (Counter <> 0) or (Name <> '') or (Totals[1] <> 0) or (Where.X <> 0) then
    Exit(-1);
  Counter := Index;
  Bump(Counter, 10);
  Name := 'thread ' + IntToStr(Index);
  Where.X := Index;
  Where.Y := Index * 2;
  Totals[3] := Index;
  Sleep(10);
  if Describe <> 'thread ' + IntToStr(Index) + ' at ' + IntToStr(Index) + ',' + IntToStr(Index * 2) then
    Exit(-2);
  Result := Counter * 100 + Totals[3];
end;

begin
  WriteLn('at first: ', Counter, ' [', Name, '] ', Totals[2], ' ', Where.X);
  Counter := 40;
  Bump(Counter, 2);
  Shared := Counter;
  P := @Counter;
  P^ := P^ + 1;
  WriteLn('counter ', Counter, ', shared ', Shared);
  Name := 'main';
  Name := Name + ' thread';
  Where.X := 3;
  Where.Y := 4;
  WriteLn(Describe);
  for I := Low(Totals) to High(Totals) do
    Totals[I] := I * 1000000000000;
  WriteLn(Totals[1] + Totals[2] + Totals[3]);
  for I := 0 to High(Handles) do
    Handles[I] := BeginThread(nil, 0, InThread, Pointer(I), 0, Ids[I]);
  for I := 0 to High(Handles) do
  begin
    WaitForSingleObject(Handles[I], INFINITE);
    GetExitCodeThread(Handles[I], @Codes[I]);
    CloseHandle(Handles[I]);
  end;
  WriteLn('threads: ', Codes[0], ' ', Codes[1], ' ', Codes[2], ' ', Codes[3]);
  WriteLn('main: ', Counter, ' ', Describe, ' ', Totals[3]);
end.
(* Runs: 8 *)

(* Output:
at first: 0 [] 0 0
counter 43, shared 42
main thread at 3,4
6000000000000
threads: 1000 1101 1202 1303
main: 43 main thread at 3,4 3000000000000
*)
