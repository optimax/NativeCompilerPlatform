program UnhandledAccessViolation;
{ An unhandled hardware access violation with System.SysUtils (TO-DO-PAS "Native Pascal: EAccessViolation Through a Nil
  Typed Pointer"; Documents/architecture/access-violation-v1-draft.md, part 2): with no argument, writes through nil after
  a try..finally so the finally runs, then ends with exit code 1 and dcc64's two lines on standard error followed by the
  stack trace starting at Fault (line 23). With 'details', exercises Native Pascal's persistent EExternal.ExceptionRecord,
  StrLen(nil) (wcslen at -O2) and the nil-object EAccessViolation message format. Keep Fault's line 23 where it is. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  TBox = class
    A, B: Integer;
  end;

procedure Fault;
var
  P: PInteger;
begin
  P := nil;
  P^ := 1;
end;

procedure Caller;
begin
  Fault;
end;

procedure CheckDetails;
var
  P: PInteger;
  PC: PChar;
  B: TBox;
  Rec: PExceptionRecord;
begin
  P := Pointer(8);
  try
    P^ := 1;
  except
    on E: EAccessViolation do
    begin
      Rec := E.ExceptionRecord;
      WriteLn('rec:', Rec <> nil, ' code=', IntToHex(Rec^.ExceptionCode, 8),
        ' addr=', Rec^.ExceptionAddress = ExceptAddr,
        ' n=', Rec^.NumberParameters, ' p0=', Rec^.ExceptionInformation[0],
        ' p1=', IntToHex(Rec^.ExceptionInformation[1], 16));
    end;
  end;
  PC := nil;
  try
    WriteLn(StrLen(PC));
  except
    on E: EAccessViolation do
      WriteLn('strlen-nil:', Copy(E.Message, Pos('). ', E.Message) + 3, 64));
  end;
  B := nil;
  try
    B.B := 1;
  except
    on E: EAccessViolation do
    begin
      Rec := E.ExceptionRecord;
      WriteLn('nil-obj:', Copy(E.Message, Pos('). ', E.Message) + 3, 64),
        ' rec:', Rec <> nil, ' code=', IntToHex(Rec^.ExceptionCode, 8),
        ' addr=', Rec^.ExceptionAddress = ExceptAddr,
        ' p0=', Rec^.ExceptionInformation[0], ' p1=', Rec^.ExceptionInformation[1]);
    end;
  end;
end;

begin
  if ParamStr(1) = 'details' then
  begin
    CheckDetails;
    Exit;
  end;
  WriteLn('start');
  try
    Caller;
  finally
    WriteLn('finally ran');
  end;
  WriteLn('after');
end.
