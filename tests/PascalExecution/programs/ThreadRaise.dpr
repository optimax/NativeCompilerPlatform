program ThreadRaise;
{ An exception that leaves the function of a thread BeginThread started (TO-DO-PAS "Native Pascal: Threads") ends the
  program as one the main block does not handle ends it: SysUtils writes it, and the exit code is 1. }
uses
  System.SysUtils;

function WaitForSingleObject(Handle: THandle; Milliseconds: Cardinal): Cardinal; stdcall; external 'kernel32.dll';

function Fail(Parameter: Pointer): Integer;
begin
  Result := 0;
  raise EInvalidOpException.Create('raised in a thread');
end;

var
  Handle: THandle;
  Id: TThreadID;
begin
  WriteLn('before');
  Handle := BeginThread(nil, 0, Fail, nil, 0, Id);
  WaitForSingleObject(Handle, INFINITE);
  WriteLn('not reached');
end.
(* Output:
before
*)
(* ExitCode: 1 *)
