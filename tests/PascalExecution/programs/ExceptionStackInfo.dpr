program ExceptionStackInfo;

{ Delphi's stack information of an exception (TO-DO-PAS "npas: -g and the Unhandled Exception's Frames"): without a
  provider, StackTrace is empty and StackInfo nil; a program's GetExceptionStackInfoProc is asked at each raise of an
  Exception, a raise statement's, the run-time library's and an operation's failure's, not by raise; in a handler nor for
  another object, and given a raise's TExceptionRecord; what it gave before is given to CleanUpStackInfoProc, and StackInfo
  to it as the exception is destroyed, where it is not nil; StackTrace is GetStackInfoStringProc's text of StackInfo, nil
  too; RaisingException, which asks it, may be overridden. dcc64 37.0's output. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  ECustom = class(Exception)
  protected
    procedure RaisingException(P: PExceptionRecord); override;
  end;

var
  Calls: Integer;
  Detailed: Boolean;

procedure ECustom.RaisingException(P: PExceptionRecord);
begin
  WriteLn('ECustom.RaisingException before inherited, StackInfo nil ', StackInfo = nil);
  inherited;
  WriteLn('ECustom.RaisingException after inherited, StackInfo nil ', StackInfo = nil);
end;

function GetInfo(P: PExceptionRecord): Pointer;
begin
  Inc(Calls);
  Write('GetInfo ', Calls, ' P nil ', P = nil);
  if Detailed and (P <> nil) then
    Write(' code ', IntToHex(P^.ExceptionCode, 8), ' flags ', P^.ExceptionFlags, ' object is the exception ',
      TObject(P^.ExceptObject) is Exception, ' address nil ', P^.ExceptAddr = nil, ' address the exception''s ',
      P^.ExceptAddr = P^.ExceptionAddress, ' record nil ', P^.ExceptionRecord = nil);
  WriteLn;
  Result := Pointer(NativeInt(Calls));
end;

function InfoString(Info: Pointer): string;
begin
  Result := 'info ' + IntToStr(NativeInt(Info));
end;

procedure CleanUp(Info: Pointer);
begin
  WriteLn('CleanUp ', NativeInt(Info));
end;

procedure Show(const Title: string; E: Exception);
begin
  WriteLn(Title, ': [', E.StackTrace, '] StackInfo nil ', E.StackInfo = nil);
end;

procedure Plain;
begin
  try
    raise Exception.Create('a');
  except
    on E: Exception do
      Show('plain', E);
  end;
end;

var
  Kept: Exception;
  Zero: Integer;
begin
  WriteLn('SizeOf(TExceptionRecord) ', SizeOf(TExceptionRecord));
  Plain;
  Detailed := True;
  Exception.GetExceptionStackInfoProc := GetInfo;
  Plain;
  Exception.GetStackInfoStringProc := InfoString;
  Plain;
  Exception.CleanUpStackInfoProc := CleanUp;
  Plain;
  WriteLn('re-raised');
  try
    try
      raise Exception.Create('b');
    except
      raise;
    end;
  except
    on E: Exception do
      Show('re-raised', E);
  end;
  WriteLn('raised again');
  try
    try
      raise Exception.Create('c');
    except
      Kept := Exception(AcquireExceptionObject);
    end;
    Show('acquired', Kept);
    raise Kept;
  except
    on E: Exception do
      Show('raised again', E);
  end;
  WriteLn('never raised');
  Kept := Exception.Create('d');
  Show('never raised', Kept);
  Kept.Free;
  WriteLn('custom');
  try
    raise ECustom.Create('e');
  except
    on E: Exception do
      Show('custom', E);
  end;
  WriteLn('division by zero');
  Detailed := False;
  Zero := 0;
  try
    WriteLn(10 div Zero);
  except
    on E: Exception do
      Show(E.ClassName, E);
  end;
  WriteLn('StrToInt');
  Detailed := True;
  try
    WriteLn(StrToInt('12x'));
  except
    on E: Exception do
      Show(E.ClassName, E);
  end;
  WriteLn('raise of a TObject');
  try
    raise TObject.Create;
  except
    on E: TObject do
      WriteLn('caught ', E.ClassName);
  end;
  Exception.GetExceptionStackInfoProc := nil;
  WriteLn('without GetInfo');
  Plain;
  WriteLn('end');
end.

(* Output:
SizeOf(TExceptionRecord) 152
plain: [] StackInfo nil TRUE
GetInfo 1 P nil FALSE code 0EEDFADE flags 1 object is the exception TRUE address nil FALSE address the exception's TRUE record nil TRUE
plain: [] StackInfo nil FALSE
GetInfo 2 P nil FALSE code 0EEDFADE flags 1 object is the exception TRUE address nil FALSE address the exception's TRUE record nil TRUE
plain: [info 2] StackInfo nil FALSE
GetInfo 3 P nil FALSE code 0EEDFADE flags 1 object is the exception TRUE address nil FALSE address the exception's TRUE record nil TRUE
plain: [info 3] StackInfo nil FALSE
CleanUp 3
re-raised
GetInfo 4 P nil FALSE code 0EEDFADE flags 1 object is the exception TRUE address nil FALSE address the exception's TRUE record nil TRUE
re-raised: [info 4] StackInfo nil FALSE
CleanUp 4
raised again
GetInfo 5 P nil FALSE code 0EEDFADE flags 1 object is the exception TRUE address nil FALSE address the exception's TRUE record nil TRUE
acquired: [info 5] StackInfo nil FALSE
GetInfo 6 P nil FALSE code 0EEDFADE flags 1 object is the exception TRUE address nil FALSE address the exception's TRUE record nil TRUE
CleanUp 5
raised again: [info 6] StackInfo nil FALSE
CleanUp 6
never raised
never raised: [info 0] StackInfo nil TRUE
custom
ECustom.RaisingException before inherited, StackInfo nil TRUE
GetInfo 7 P nil FALSE code 0EEDFADE flags 1 object is the exception TRUE address nil FALSE address the exception's TRUE record nil TRUE
ECustom.RaisingException after inherited, StackInfo nil FALSE
custom: [info 7] StackInfo nil FALSE
CleanUp 7
division by zero
GetInfo 8 P nil FALSE
EDivByZero: [info 8] StackInfo nil FALSE
CleanUp 8
StrToInt
GetInfo 9 P nil FALSE code 0EEDFADE flags 1 object is the exception TRUE address nil FALSE address the exception's TRUE record nil TRUE
EConvertError: [info 9] StackInfo nil FALSE
CleanUp 9
raise of a TObject
caught TObject
without GetInfo
plain: [info 0] StackInfo nil TRUE
end
*)
