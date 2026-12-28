program ComResultCounts;
{ A function's COM interface result counted as dcc64 37.0 counts it, by what Result is given alone, which npas did not
  until TO-DO-PAS "Native Pascal: A Variant or Record Result Holding an Interface Written Into the Caller's Variable":
  the platform moves the local that a function's last statement returns, where it retained it and released it after, an
  _AddRef and a _Release more than dcc64's. Result given at the end, in a branch and in a try with a finally; Exit(V)
  is ExitResultCounts'. Each _AddRef and _Release of the object is written. Written for these checks. }

{$APPTYPE CONSOLE}

uses
  SysUtils;

type
  ICom = interface(IUnknown)
    ['{6A1C2E40-8D3B-4F21-9C55-0B7E2A913D11}']
    function Name: Integer; stdcall;
  end;

  TComObj = class(TObject, IUnknown, ICom)
    FName: string;
    FCount: Integer;
    constructor Create(const AName: string);
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    function Name: Integer; stdcall;
  end;

constructor TComObj.Create(const AName: string);
begin
  FName := AName;
end;

function TComObj.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  if GetInterface(IID, Obj) then Result := 0 else Result := E_NOINTERFACE;
end;

function TComObj._AddRef: Integer;
begin
  Inc(FCount);
  Result := FCount;
  Writeln('    addref ', FName, ' ', FCount);
end;

function TComObj._Release: Integer;
begin
  Dec(FCount);
  Result := FCount;
  Writeln('    release ', FName, ' ', FCount);
  if FCount = 0 then
  begin
    Writeln('    ', FName, ' freed');
    Destroy;
  end;
end;

function TComObj.Name: Integer;
begin
  Result := Length(FName);
end;

function MakeCom(const Name: string): ICom;
begin
  Result := TComObj.Create(Name);
end;

function PassCom(const C: ICom): ICom;
begin
  Result := C;
end;

function NotExited(const C: ICom; B: Boolean): ICom;
begin
  if B then
    Exit(nil);
  Result := C;
  Writeln('  not exited');
end;

function BranchCom(const C: ICom; B: Boolean): ICom;
begin
  if B then
    Result := C
  else
    Result := nil;
end;

function TryCom(const C: ICom): ICom;
begin
  try
    Result := C;
  finally
    Writeln('  finally');
  end;
end;

procedure Run;
var
  C, D: ICom;
begin
  Writeln(' C := MakeCom(A)');
  C := MakeCom('A');
  Writeln(' D := PassCom(C)');
  D := PassCom(C);
  Writeln(' D := nil');
  D := nil;
  Writeln(' D := NotExited(C, False)');
  D := NotExited(C, False);
  Writeln(' D := nil');
  D := nil;
  Writeln(' D := BranchCom(C, True)');
  D := BranchCom(C, True);
  Writeln(' D := BranchCom(C, False)');
  D := BranchCom(C, False);
  Writeln(' D := TryCom(C)');
  D := TryCom(C);
  Writeln(' D := nil');
  D := nil;
  Writeln(' C := nil');
  C := nil;
  Writeln(' end');
end;

begin
  Run;
  Writeln('end');
end.

(* Output:
 C := MakeCom(A)
    addref A 1
 D := PassCom(C)
    addref A 2
 D := nil
    release A 1
 D := NotExited(C, False)
    addref A 2
  not exited
 D := nil
    release A 1
 D := BranchCom(C, True)
    addref A 2
 D := BranchCom(C, False)
    release A 1
 D := TryCom(C)
    addref A 2
  finally
 D := nil
    release A 1
 C := nil
    release A 0
    A freed
 end
end
*)
