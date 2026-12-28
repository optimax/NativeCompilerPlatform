program AccessViolation;
{ Hardware access violations as EAccessViolation with System.SysUtils (TO-DO-PAS "Native Pascal: EAccessViolation Through a
  Nil Typed Pointer"; Documents/architecture/access-violation-v1-draft.md, part 2): reads, writes and calls through nil and
  bad addresses, Move from nil (memcpy at -O2), WStrLen(nil) and StrLen(Pointer(8)) (wcslen at -O2), each caught in the same
  routine by on E: EAccessViolation, on E: EExternal, on E: Exception and bare except; E.ClassType and ClassParent chain;
  ExceptAddr equal to the message's code address; GetExceptionStackInfoProc receiving $C0000005 with access and data address;
  a fault in a routine with a finally and a string local caught by its caller, the finally running first; a local changed
  before the fault read in except and in finally. Addresses and offsets masked; dcc64 37.0's output. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.WideStrUtils;

type
  TPlainProc = procedure;

function IsHex(const S: string): Boolean;
var
  I: Integer;
begin
  Result := Length(S) > 0;
  for I := 1 to Length(S) do
    if not (((S[I] >= '0') and (S[I] <= '9')) or ((S[I] >= 'A') and (S[I] <= 'F'))) then
      Exit(False);
end;

{ Checks Delphi's exact message shape and masks the code address, module and offset where they vary by load base, keeping
  zero/bad execution addresses and the data address literal; also checks that the code address matches ExceptAddr. }
function Masked(const Msg: string; Addr: Pointer; KeepCode: Boolean; AllowSystemMod: Boolean): string;
const
  Prefix = 'Access violation at address ';
  InMod = ' in module ''';
  OffPrefix = ''' (offset ';
  OffEnd = '). ';
var
  CodeStr, ModName, OffStr, Tail, ExeName: string;
  PMod, POff, PEnd: Integer;
  Ok: Boolean;
begin
  Ok := Copy(Msg, 1, Length(Prefix)) = Prefix;
  CodeStr := Copy(Msg, Length(Prefix) + 1, 16);
  Ok := Ok and (Length(CodeStr) = 16) and IsHex(CodeStr)
    and (CodeStr = IntToHex(UInt64(NativeUInt(Addr)), 16));
  PMod := Pos(InMod, Msg);
  POff := Pos(OffPrefix, Msg);
  PEnd := Pos(OffEnd, Msg);
  Ok := Ok and (PMod = Length(Prefix) + 17) and (POff > PMod) and (PEnd > POff);
  if not Ok then
    Exit('BAD:' + Msg);
  ModName := Copy(Msg, PMod + Length(InMod), POff - PMod - Length(InMod));
  OffStr := Copy(Msg, POff + Length(OffPrefix), PEnd - POff - Length(OffPrefix));
  Tail := Copy(Msg, PEnd + Length(OffEnd), Length(Msg));
  ExeName := ExtractFileName(ParamStr(0));
  Ok := IsHex(OffStr) and (SameText(ModName, ExeName)
    or (AllowSystemMod and (SameText(ModName, 'ntdll.dll') or SameText(ModName, 'msvcrt.dll'))));
  if not Ok then
    Exit('BAD:' + Msg);
  if KeepCode then
    Result := Prefix + CodeStr + InMod + '<exe>' + OffPrefix + OffStr + OffEnd + Tail
  else
    Result := Prefix + '<addr>' + InMod + '<mod>' + OffPrefix + '<off>' + OffEnd + Tail;
end;

procedure ShowParents(C: TClass);
var
  S: string;
begin
  S := '';
  while C <> nil do
  begin
    if S <> '' then
      S := S + ' -> ';
    S := S + C.ClassName;
    C := C.ClassParent;
  end;
  WriteLn('chain: ', S);
end;

procedure FaultWithFinally(const Tag: string);
var
  S: string;
  P: PInteger;
  N: Integer;
begin
  S := 'kept:' + Tag;
  N := 1;
  P := nil;
  try
    N := 2;
    P^ := N;
    N := 3;
  finally
    WriteLn('finally: ', S, ' N=', N);
  end;
end;

procedure SameRoutineLocal;
var
  P: PInteger;
  V: Integer;
begin
  V := 10;
  P := nil;
  try
    V := 20;
    V := V + P^;
    V := 30;
  except
    on E: EAccessViolation do
      WriteLn('same-routine local in except: ', V);
  end;
  WriteLn('same-routine local after: ', V);
end;

function GetInfo(P: PExceptionRecord): Pointer;
begin
  WriteLn('stackinfo: code=', IntToHex(P^.ExceptionCode, 8),
    ' flags=', P^.ExceptionFlags,
    ' nparams=', P^.NumberParameters,
    ' p0=', P^.ExceptionInformation[0],
    ' p1=', IntToHex(P^.ExceptionInformation[1], 16));
  Result := nil;
end;

var
  P: PInteger;
  PB: PByte;
  PC: PChar;
  PW: PWideChar;
  F: TPlainProc;
  Buf: array[0..63] of Byte;
  X: Integer;
  Manual: EAccessViolation;
begin
  { 1. Read through nil, caught in the same routine by on E: EAccessViolation. }
  P := nil;
  try
    X := P^;
    WriteLn(X);
  except
    on E: EAccessViolation do
    begin
      WriteLn('read-nil: ', Masked(E.Message, ExceptAddr, False, False));
      ShowParents(E.ClassType);
    end;
  end;

  { 2. Write at 8, caught in the same routine by on E: EExternal. }
  P := Pointer(8);
  try
    P^ := 42;
  except
    on E: EExternal do
      WriteLn('write-8: ', E.ClassName, ' ', Masked(E.Message, ExceptAddr, False, False));
  end;

  { 3. Read at $0000123456780000, caught in the same routine by on E: Exception. }
  P := Pointer($0000123456780000);
  try
    X := P^;
    WriteLn(X);
  except
    on E: Exception do
      WriteLn('read-bad: ', E.ClassName, ' ', Masked(E.Message, ExceptAddr, False, False));
  end;

  { 4. Call through a nil procedural variable, caught by on E: EAccessViolation (dcc64 faults Execution at 0; npas's
    delegate null check raises Read of address 0000000000000000 at the call site). }
  F := nil;
  try
    F;
  except
    on E: EAccessViolation do
    begin
      if (Masked(E.Message, ExceptAddr, True, False) = 'Access violation at address 0000000000000000 in module ''<exe>'' (offset 0). Execution of address 0000000000000000')
        or (Masked(E.Message, ExceptAddr, False, False) = 'Access violation at address <addr> in module ''<mod>'' (offset <off>). Read of address 0000000000000000') then
        WriteLn('call-nil: EAccessViolation 0000000000000000')
      else
        WriteLn('call-nil: BAD:', E.Message);
    end;
  end;

  { 5. Call through a bad procedural variable, caught by bare except. }
  F := TPlainProc(Pointer($0000001234560000));
  try
    F;
  except
    WriteLn('call-bad: ', ExceptObject.ClassName, ' ',
      Masked(Exception(ExceptObject).Message, ExceptAddr, True, False));
  end;

  { 6. Move from nil: 1 byte (address 0) and 64 bytes (memcpy/memmove at -O2; backward copy faults in 0..63). }
  PB := nil;
  try
    Move(PB^, Buf[0], 1);
    WriteLn(Buf[0]);
  except
    on E: EAccessViolation do
      WriteLn('move-nil-1: ', Masked(E.Message, ExceptAddr, False, True));
  end;
  try
    Move(PB^, Buf[0], SizeOf(Buf));
    WriteLn(Buf[0]);
  except
    on E: EAccessViolation do
    begin
      if (Copy(Masked(E.Message, ExceptAddr, False, True), 1, 79) = 'Access violation at address <addr> in module ''<mod>'' (offset <off>). Read of ad')
        and (StrToUInt64('$' + Copy(E.Message, Length(E.Message) - 15, 16)) < SizeOf(Buf)) then
        WriteLn('move-nil-64: Access violation at address <addr> in module ''<mod>'' (offset <off>). Read of address <0..63>')
      else
        WriteLn('move-nil-64: BAD:', E.Message);
    end;
  end;

  { 7. WStrLen(nil) and StrLen(Pointer(8)) (wcslen at -O2). }
  PW := nil;
  try
    WriteLn(WStrLen(PW));
  except
    on E: EAccessViolation do
      WriteLn('wstrlen-nil: ', Masked(E.Message, ExceptAddr, False, True));
  end;

  PC := Pointer(8);
  try
    WriteLn(StrLen(PC));
  except
    on E: EAccessViolation do
      WriteLn('strlen-8: ', Masked(E.Message, ExceptAddr, False, True));
  end;

  { 8. Fault in a routine with a finally and a string local, caught by its caller. }
  try
    FaultWithFinally('alpha');
  except
    on E: EAccessViolation do
      WriteLn('caller-caught: ', Masked(E.Message, ExceptAddr, False, False));
  end;

  { 9. Local modified before the fault in the same routine. }
  SameRoutineLocal;

  { 10. RaisingException / GetExceptionStackInfoProc receives $C0000005 record. }
  Exception.GetExceptionStackInfoProc := GetInfo;
  P := Pointer(8);
  try
    P^ := 7;
  except
    on E: EAccessViolation do
      WriteLn('hook-caught: ', Masked(E.Message, ExceptAddr, False, False));
  end;
  Exception.GetExceptionStackInfoProc := nil;

  { 11. Manually constructed EAccessViolation has nil ExceptionRecord. }
  Manual := EAccessViolation.Create('manual');
  WriteLn('manual-rec-nil: ', Manual.ExceptionRecord = nil);
  Manual.Free;
end.

(* Output:
read-nil: Access violation at address <addr> in module '<mod>' (offset <off>). Read of address 0000000000000000
chain: EAccessViolation -> EExternal -> Exception -> TObject
write-8: EAccessViolation Access violation at address <addr> in module '<mod>' (offset <off>). Write of address 0000000000000008
read-bad: EAccessViolation Access violation at address <addr> in module '<mod>' (offset <off>). Read of address 0000123456780000
call-nil: EAccessViolation 0000000000000000
call-bad: EAccessViolation Access violation at address 0000001234560000 in module '<exe>' (offset 1234560000). Execution of address 0000001234560000
move-nil-1: Access violation at address <addr> in module '<mod>' (offset <off>). Read of address 0000000000000000
move-nil-64: Access violation at address <addr> in module '<mod>' (offset <off>). Read of address <0..63>
wstrlen-nil: Access violation at address <addr> in module '<mod>' (offset <off>). Read of address 0000000000000000
strlen-8: Access violation at address <addr> in module '<mod>' (offset <off>). Read of address 0000000000000008
finally: kept:alpha N=2
caller-caught: Access violation at address <addr> in module '<mod>' (offset <off>). Write of address 0000000000000000
same-routine local in except: 20
same-routine local after: 20
stackinfo: code=C0000005 flags=0 nparams=2 p0=1 p1=0000000000000008
hook-caught: Access violation at address <addr> in module '<mod>' (offset <off>). Write of address 0000000000000008
manual-rec-nil: TRUE
*)
