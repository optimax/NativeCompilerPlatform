program AccessViolationWithoutSysUtils;
{ A hardware access violation through a bad typed pointer in a program without System.SysUtils (TO-DO-PAS "Native Pascal:
  EAccessViolation Through a Nil Typed Pointer"; Documents/architecture/access-violation-v1-draft.md, part 2): the finally
  parts around the fault run (both in the faulting routine and in its callers), inner first, and no except handler runs,
  then the process ends with Windows' code for an access violation ($C0000005, -1073741819), as dcc64 37.0's program ends.
  Writes directly to the standard output handle so Output's buffer is not lost on termination. dcc64 37.0's output. }

{$APPTYPE CONSOLE}

function GetStdHandle(Handle: Cardinal): THandle; stdcall; external 'kernel32.dll';
function WriteFile(Handle: THandle; const Buffer; Count: Cardinal; var Written: Cardinal; Overlapped: Pointer): LongBool;
  stdcall; external 'kernel32.dll';

procedure Say(const S: AnsiString);
var
  Line: AnsiString;
  Written: Cardinal;
begin
  Line := S + #13#10;
  WriteFile(GetStdHandle(Cardinal(-11)), PAnsiChar(Line)^, Length(Line), Written, nil);
end;

procedure FaultHigh;
var
  P: PInteger;
  X: Integer;
begin
  P := Pointer($0000123456780000);
  try
    Say('before fault');
    X := P^;
    Say('not reached: read');
    if X = 0 then
      Say('not reached: zero');
  finally
    Say('inner finally');
  end;
end;

begin
  try
    try
      FaultHigh;
    except
      Say('not reached: except');
    end;
  finally
    Say('outer finally');
  end;
  Say('not reached: after');
end.

(* Output:
before fault
inner finally
outer finally
*)
(* ExitCode: -1073741819 *)
