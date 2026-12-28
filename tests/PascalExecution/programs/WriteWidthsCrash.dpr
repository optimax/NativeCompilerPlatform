program WriteWidthsCrash;

{ A Currency written with decimals in a width whose spaces would wrap past Low(Integer) (TO-DO-PAS "Native Pascal: Write
  Widths Near Low(Integer) as dcc64's"; the output and exit code are dcc64 37.0's): the process ends there with Windows'
  code for an access violation, which no handler sees, what the file's buffer and Output's hold not written out, as
  dcc64's program ends; what it writes through the standard output's handle at once stays. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

function GetStdHandle(Handle: Cardinal): THandle; stdcall; external 'kernel32.dll';
function WriteFile(Handle: THandle; const Buffer; Count: Cardinal; var Written: Cardinal; Overlapped: Pointer): LongBool;
  stdcall; external 'kernel32.dll';

procedure Say(const Text: AnsiString);
var
  Written: Cardinal;
begin
  WriteFile(GetStdHandle(Cardinal(-11)), PAnsiChar(Text)^, Length(Text), Written, nil);
end;

var
  F: Text;
  Cu: Currency;
  W: Integer;
begin
  Cu := 12.5;
  W := Low(Integer) + 4;
  AssignFile(F, ChangeFileExt(ParamStr(0), '.crash'));
  Rewrite(F);
  Write(F, 'kept in the buffer');
  Write('kept in Output''s buffer');
  Say('before' + #13#10);
  try
    Write(F, Cu:W:2);
    Say('after' + #13#10);
  except
    Say('handled' + #13#10);
  end;
  Say('not reached' + #13#10);
end.

(* Output:
before
*)
(* ExitCode: -1073741819 *)
