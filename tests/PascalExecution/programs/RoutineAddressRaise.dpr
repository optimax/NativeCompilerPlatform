program RoutineAddressRaise;
{ An exception that leaves a routine Windows calls back (TO-DO-PAS "Native Pascal: A Routine's Address as a Pointer")
  ends the program as one the main block does not handle ends it: SysUtils writes it, and the exit code is 1. }
uses
  System.SysUtils;

var
  Calls: Integer;

function EnumSystemCodePagesW(Callback: Pointer; Flags: Cardinal): LongBool; stdcall; external 'kernel32.dll';

{ Windows' TRUE, 1, to go on: EnumSystemCodePagesW stops at a LongBool's True, which is -1 (TO-DO-PAS "Native Pascal:
  ByteBool, WordBool and LongBool's True as All Ones"), as with dcc64. }
function CodePage(Text: PWideChar): Integer; stdcall;
begin
  Inc(Calls);
  if Calls = 3 then
    raise EInvalidOpException.Create('the third code page');
  Result := 1;
end;

begin
  WriteLn('before');
  EnumSystemCodePagesW(@CodePage, 1);
  WriteLn('not reached');
end.
(* Output:
before
*)
(* ExitCode: 1 *)
