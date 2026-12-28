program TakenResultCounts;

{ A function's interface result moved out of Result as the function returns it (TO-DO-PAS "Platform: Telling a Native
  Pascal Interface From a COM One in a Template"): a COM interface's and a Native Pascal interface's, each counted once,
  as dcc64 37.0 counts it, where the function leaves by Exit in a loop or in a try with a finally, or gives Result to a
  var parameter; and a generic function's result of its type parameter, at a COM interface, at a Native Pascal interface,
  and at plain types (an Integer, a record, a Double), whose instances the routine's template makes. Each result is
  taken by a local, given as an argument and discarded; a local holding a value is cleared before it takes the result
  of a function that does more after assigning Result (the Language Reference, section 16, item 40). A class with its
  own QueryInterface, _AddRef and _Release shows the calls. Written for these checks; dcc64's output. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  ICom = interface(IUnknown)
    ['{5D2A7E10-3C4B-4F61-9A82-1E0B7C6D4F31}']
    function Name: Integer; stdcall;
  end;

  INat = interface
    ['{7A1C3E52-9B0D-4C27-B816-2F4E5D3A0C92}']
    function Name: Integer;
  end;

  TCounted = class(TObject, IUnknown, ICom, INat)
    FName: string;
    FCount: Integer;
    constructor Create(const AName: string);
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    function Name: Integer; stdcall;
    function NatName: Integer;
    function INat.Name = NatName;
  end;

  TPair = record
    X, Y: Integer;
  end;

  TUtil = class
    class function Pick<T>(const A, B: T; First: Boolean): T; static;
    class function Early<T>(const A, B: T; First: Boolean): T; static;
  end;

constructor TCounted.Create(const AName: string);
begin
  FName := AName;
end;

function TCounted.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  if GetInterface(IID, Obj) then
    Result := 0
  else
    Result := E_NOINTERFACE;
end;

function TCounted._AddRef: Integer;
begin
  Inc(FCount);
  Result := FCount;
  Writeln('    addref ', FName, ' ', FCount);
end;

function TCounted._Release: Integer;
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

function TCounted.Name: Integer;
begin
  Result := Length(FName);
end;

function TCounted.NatName: Integer;
begin
  Result := Length(FName) + 100;
end;

class function TUtil.Pick<T>(const A, B: T; First: Boolean): T;
begin
  if First then
    Result := A
  else
    Result := B;
end;

class function TUtil.Early<T>(const A, B: T; First: Boolean): T;
begin
  if First then
    Exit(A);
  Result := B;
end;

function ComInLoop(const C: ICom; N: Integer): ICom;
var
  I: Integer;
begin
  Result := nil;
  for I := 1 to N do
  begin
    Result := C;
    if I = 2 then
      Exit;
  end;
end;

function NatInLoop(const N: INat; Count: Integer): INat;
var
  I: Integer;
begin
  Result := nil;
  for I := 1 to Count do
  begin
    Result := N;
    if I = 2 then
      Exit;
  end;
end;

function ComInFinally(const C: ICom): ICom;
begin
  try
    Result := C;
    Exit;
  finally
    Writeln('    finally');
  end;
end;

function NatInFinally(const N: INat): INat;
begin
  try
    Result := N;
    Exit;
  finally
    Writeln('    finally');
  end;
end;

procedure SetCom(var R: ICom; const C: ICom);
begin
  R := C;
end;

procedure SetNat(var R: INat; const N: INat);
begin
  R := N;
end;

function ComByVar(const C: ICom): ICom;
begin
  SetCom(Result, C);
end;

function NatByVar(const N: INat): INat;
begin
  SetNat(Result, N);
end;

function UseCom(const C: ICom): Integer;
begin
  if C = nil then
    Result := 0
  else
    Result := C.Name;
end;

function UseNat(const N: INat): Integer;
begin
  if N = nil then
    Result := 0
  else
    Result := N.Name;
end;

procedure Coms;
var
  C, D: ICom;
  I: Integer;
begin
  Writeln('com');
  C := TCounted.Create('A');
  Writeln(' D := ComInLoop(C, 3)');
  D := ComInLoop(C, 3);
  Writeln(' UseCom(ComInLoop(C, 1))');
  I := UseCom(ComInLoop(C, 1));
  Writeln('  ', I);
  Writeln(' ComInLoop(C, 2) discarded');
  ComInLoop(C, 2);
  Writeln(' D := nil, then D := ComInFinally(C)');
  D := nil;
  D := ComInFinally(C);
  Writeln(' UseCom(ComInFinally(C))');
  I := UseCom(ComInFinally(C));
  Writeln('  ', I);
  Writeln(' D := ComByVar(C)');
  D := ComByVar(C);
  Writeln(' UseCom(ComByVar(C))');
  I := UseCom(ComByVar(C));
  Writeln('  ', I);
  Writeln(' ComByVar(C) discarded');
  ComByVar(C);
  Writeln(' D := TUtil.Pick<ICom>(C, nil, True)');
  D := TUtil.Pick<ICom>(C, nil, True);
  Writeln(' UseCom(TUtil.Early<ICom>(C, nil, True))');
  I := UseCom(TUtil.Early<ICom>(C, nil, True));
  Writeln('  ', I);
  Writeln(' TUtil.Early<ICom>(nil, C, False) discarded');
  TUtil.Early<ICom>(nil, C, False);
  Writeln(' D := nil');
  D := nil;
  Writeln(' C := nil');
  C := nil;
  Writeln(' end');
end;

procedure Nats;
var
  N, M: INat;
  I: Integer;
begin
  Writeln('nat');
  N := TCounted.Create('E');
  Writeln(' M := NatInLoop(N, 3)');
  M := NatInLoop(N, 3);
  Writeln(' UseNat(NatInLoop(N, 1))');
  I := UseNat(NatInLoop(N, 1));
  Writeln('  ', I);
  Writeln(' NatInLoop(N, 2) discarded');
  NatInLoop(N, 2);
  Writeln(' M := nil, then M := NatInFinally(N)');
  M := nil;
  M := NatInFinally(N);
  Writeln(' UseNat(NatInFinally(N))');
  I := UseNat(NatInFinally(N));
  Writeln('  ', I);
  Writeln(' M := NatByVar(N)');
  M := NatByVar(N);
  Writeln(' UseNat(NatByVar(N))');
  I := UseNat(NatByVar(N));
  Writeln('  ', I);
  Writeln(' NatByVar(N) discarded');
  NatByVar(N);
  Writeln(' M := TUtil.Pick<INat>(N, nil, True)');
  M := TUtil.Pick<INat>(N, nil, True);
  Writeln(' UseNat(TUtil.Early<INat>(N, nil, True))');
  I := UseNat(TUtil.Early<INat>(N, nil, True));
  Writeln('  ', I);
  Writeln(' TUtil.Early<INat>(nil, N, False) discarded');
  TUtil.Early<INat>(nil, N, False);
  Writeln(' M := nil');
  M := nil;
  Writeln(' N := nil');
  N := nil;
  Writeln(' end');
end;

procedure Plains;
var
  I: Integer;
  P, Q: TPair;
  D: Double;
begin
  Writeln('plain');
  I := TUtil.Pick<Integer>(3, 4, False);
  Writeln(' Pick<Integer> ', I);
  I := TUtil.Early<Integer>(5, 6, True);
  Writeln(' Early<Integer> ', I);
  P.X := 1;
  P.Y := 2;
  Q.X := 3;
  Q.Y := 4;
  P := TUtil.Pick<TPair>(P, Q, False);
  Writeln(' Pick<TPair> ', P.X, ' ', P.Y);
  Q := TUtil.Early<TPair>(Q, P, True);
  Writeln(' Early<TPair> ', Q.X, ' ', Q.Y);
  D := TUtil.Early<Double>(1.5, 2.5, False);
  Writeln(' Early<Double> ', D:0:1);
end;

begin
  Coms;
  Nats;
  Plains;
  Writeln('end');
end.

(* Output:
com
    addref A 1
 D := ComInLoop(C, 3)
    addref A 2
    addref A 3
    release A 2
 UseCom(ComInLoop(C, 1))
    addref A 3
  1
 ComInLoop(C, 2) discarded
    addref A 4
    addref A 5
    release A 4
 D := nil, then D := ComInFinally(C)
    release A 3
    addref A 4
    finally
 UseCom(ComInFinally(C))
    addref A 5
    finally
  1
 D := ComByVar(C)
    addref A 6
    release A 5
 UseCom(ComByVar(C))
    addref A 6
  1
 ComByVar(C) discarded
    addref A 7
 D := TUtil.Pick<ICom>(C, nil, True)
    addref A 8
    release A 7
 UseCom(TUtil.Early<ICom>(C, nil, True))
    addref A 8
  1
 TUtil.Early<ICom>(nil, C, False) discarded
    addref A 9
 D := nil
    release A 8
 C := nil
    release A 7
 end
    release A 6
    release A 5
    release A 4
    release A 3
    release A 2
    release A 1
    release A 0
    A freed
nat
    addref E 1
 M := NatInLoop(N, 3)
    addref E 2
    addref E 3
    release E 2
 UseNat(NatInLoop(N, 1))
    addref E 3
  101
 NatInLoop(N, 2) discarded
    addref E 4
    addref E 5
    release E 4
 M := nil, then M := NatInFinally(N)
    release E 3
    addref E 4
    finally
 UseNat(NatInFinally(N))
    addref E 5
    finally
  101
 M := NatByVar(N)
    addref E 6
    release E 5
 UseNat(NatByVar(N))
    addref E 6
  101
 NatByVar(N) discarded
    addref E 7
 M := TUtil.Pick<INat>(N, nil, True)
    addref E 8
    release E 7
 UseNat(TUtil.Early<INat>(N, nil, True))
    addref E 8
  101
 TUtil.Early<INat>(nil, N, False) discarded
    addref E 9
 M := nil
    release E 8
 N := nil
    release E 7
 end
    release E 6
    release E 5
    release E 4
    release E 3
    release E 2
    release E 1
    release E 0
    E freed
plain
 Pick<Integer> 4
 Early<Integer> 5
 Pick<TPair> 3 4
 Early<TPair> 3 4
 Early<Double> 2.5
end
*)
