program ExitResultCounts;
{ A function's result left by Exit(V) or Exit, and a record result of more than 256 bytes, counted as dcc64 37.0 counts
  them, by what Result is given alone (TO-DO-PAS "Native Pascal: A Record Result Over 256 Bytes and a COM Result of
  Exit(V) Counted Once, as dcc64"), where npas counted each once more as the function returned, an _AddRef and a
  _Release: Exit now leaves such a function by its end, whose return the platform hands over as it is, and the platform
  writes a struct of more than 256 bytes at its caller's place without a retain. A COM interface's, an IUnknown's, a
  small record's and a Variant's result by Exit(V) at the start, at the end, after Result was given another value, in a
  loop, in a try with a finally, of a new object, and by Exit alone; a record of more than 256 bytes holding an interface
  first or last, made, passed on, left by Exit and Exit(V) and in a try; a string's by Exit(V). Each _AddRef and _Release
  of the objects is written. Written for these checks. }

{$APPTYPE CONSOLE}

uses
  SysUtils, Variants;

type
  ICom = interface(IUnknown)
    ['{6A1C2E40-8D3B-4F21-9C55-0B7E2A913D12}']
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

  TSmall = record
    N: Integer;
    I: IUnknown;
  end;

  TBig = record
    Pad: array[0..39] of Int64;
    I: IUnknown;
  end;

  TBigFirst = record
    I: IUnknown;
    Pad: array[0..31] of Int64;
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

function ExitCom(const C: ICom; B: Boolean): ICom;
begin
  if B then
    Exit(C);
  Writeln('  not exited');
  Result := nil;
end;

function ExitComEnd(const C: ICom): ICom;
begin
  Exit(C);
end;

function ExitComAfter(const C, D: ICom): ICom;
begin
  Result := D;
  Writeln('  before exit');
  Exit(C);
end;

function ExitComLoop(const C: ICom): ICom;
var
  K: Integer;
begin
  for K := 1 to 3 do
    if K = 2 then
      Exit(C);
  Result := nil;
end;

function ExitComTry(const C: ICom): ICom;
begin
  try
    Exit(C);
  finally
    Writeln('  finally');
  end;
end;

function ExitComNew(B: Boolean): ICom;
begin
  if B then
    Exit(MakeCom('N'));
  Result := nil;
end;

function ExitUnknown(const C: IUnknown; B: Boolean): IUnknown;
begin
  if B then
    Exit(C);
  Result := nil;
end;

function ExitBare(const C: IUnknown; B: Boolean): IUnknown;
begin
  Result := C;
  if B then
    Exit;
  Result := nil;
end;

function ExitSmall(const C: IUnknown; B: Boolean): TSmall;
var
  R: TSmall;
begin
  R.N := 1;
  R.I := C;
  if B then
    Exit(R);
  Result.N := 0;
end;

function ExitVariant(const C: IUnknown; B: Boolean): Variant;
var
  V: Variant;
begin
  V := C;
  if B then
    Exit(V);
  Result := 0;
end;

function ExitVariantNew(B: Boolean): Variant;
begin
  if B then
    Exit(IUnknown(TComObj.Create('V')));
  Result := 0;
end;

function MakeBig(const C: IUnknown): TBig;
begin
  Result.Pad[0] := 1;
  Result.I := C;
end;

function MakeBigFirst(const C: IUnknown): TBigFirst;
begin
  Result.Pad[0] := 1;
  Result.I := C;
end;

function PassBig(const R: TBig): TBig;
begin
  Result := R;
end;

function BigVar(const C: IUnknown): TBig;
var
  R: TBig;
begin
  R.I := C;
  Result := R;
end;

function ExitBig(const C: IUnknown; B: Boolean): TBig;
var
  R: TBig;
begin
  R.I := C;
  if B then
    Exit(R);
  Result.I := nil;
end;

function ExitBigBare(const C: IUnknown; B: Boolean): TBig;
begin
  Result.I := C;
  if B then
    Exit;
  Result.I := nil;
end;

function ExitBigTry(const C: IUnknown): TBig;
begin
  try
    Result.I := C;
    Exit;
  finally
    Writeln('  finally');
  end;
end;

function ExitString(const S: string; B: Boolean): string;
begin
  if B then
    Exit(S + '!');
  Result := S;
end;

procedure Run;
var
  C, D, E: ICom;
  U: IUnknown;
  S: TSmall;
  V: Variant;
  G, H: TBig;
  F: TBigFirst;
begin
  Writeln(' C := MakeCom(A)');
  C := MakeCom('A');
  Writeln(' E := MakeCom(B)');
  E := MakeCom('B');
  Writeln(' D := ExitCom(C, True)');
  D := ExitCom(C, True);
  Writeln(' D := nil');
  D := nil;
  Writeln(' D := ExitCom(C, False)');
  D := ExitCom(C, False);
  Writeln(' D := ExitComEnd(C)');
  D := ExitComEnd(C);
  Writeln(' D := nil');
  D := nil;
  Writeln(' D := ExitComAfter(C, E)');
  D := ExitComAfter(C, E);
  Writeln(' D := nil');
  D := nil;
  Writeln(' D := ExitComLoop(C)');
  D := ExitComLoop(C);
  Writeln(' D := nil');
  D := nil;
  Writeln(' D := ExitComTry(C)');
  D := ExitComTry(C);
  Writeln(' D := nil');
  D := nil;
  Writeln(' D := ExitComNew(True)');
  D := ExitComNew(True);
  Writeln(' D := nil');
  D := nil;
  Writeln(' U := ExitUnknown(C, True)');
  U := ExitUnknown(C, True);
  Writeln(' U := nil');
  U := nil;
  Writeln(' U := ExitBare(C, True)');
  U := ExitBare(C, True);
  Writeln(' U := ExitBare(C, False)');
  U := ExitBare(C, False);
  Writeln(' S := ExitSmall(C, True)');
  S := ExitSmall(C, True);
  Writeln(' S.I := nil');
  S.I := nil;
  Writeln(' V := ExitVariant(C, True)');
  V := ExitVariant(C, True);
  Writeln(' V := 0');
  V := 0;
  Writeln(' V := ExitVariantNew(True)');
  V := ExitVariantNew(True);
  Writeln(' V := 0');
  V := 0;
  Writeln(' G := MakeBig(C)');
  G := MakeBig(C);
  Writeln(' G.I := nil');
  G.I := nil;
  Writeln(' F := MakeBigFirst(C)');
  F := MakeBigFirst(C);
  Writeln(' F.I := nil');
  F.I := nil;
  Writeln(' G := MakeBig(C); H := PassBig(G)');
  G := MakeBig(C);
  H := PassBig(G);
  Writeln(' G.I := nil; H.I := nil');
  G.I := nil;
  H.I := nil;
  Writeln(' G := BigVar(C)');
  G := BigVar(C);
  Writeln(' G.I := nil');
  G.I := nil;
  Writeln(' G := ExitBig(C, True)');
  G := ExitBig(C, True);
  Writeln(' G.I := nil');
  G.I := nil;
  Writeln(' G := ExitBigBare(C, True)');
  G := ExitBigBare(C, True);
  Writeln(' G.I := nil');
  G.I := nil;
  Writeln(' G := ExitBigTry(C)');
  G := ExitBigTry(C);
  Writeln(' G.I := nil');
  G.I := nil;
  Writeln(' ', ExitString('s', True), ExitString('t', False));
  Writeln(' E := nil');
  E := nil;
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
 E := MakeCom(B)
    addref B 1
 D := ExitCom(C, True)
    addref A 2
 D := nil
    release A 1
 D := ExitCom(C, False)
  not exited
 D := ExitComEnd(C)
    addref A 2
 D := nil
    release A 1
 D := ExitComAfter(C, E)
    addref B 2
  before exit
    addref A 2
    release B 1
 D := nil
    release A 1
 D := ExitComLoop(C)
    addref A 2
 D := nil
    release A 1
 D := ExitComTry(C)
    addref A 2
  finally
 D := nil
    release A 1
 D := ExitComNew(True)
    addref N 1
 D := nil
    release N 0
    N freed
 U := ExitUnknown(C, True)
    addref A 2
 U := nil
    release A 1
 U := ExitBare(C, True)
    addref A 2
 U := ExitBare(C, False)
    addref A 3
    release A 2
    release A 1
 S := ExitSmall(C, True)
    addref A 2
    addref A 3
    release A 2
 S.I := nil
    release A 1
 V := ExitVariant(C, True)
    addref A 2
    addref A 3
    release A 2
 V := 0
    release A 1
 V := ExitVariantNew(True)
    addref V 1
 V := 0
    release V 0
    V freed
 G := MakeBig(C)
    addref A 2
 G.I := nil
    release A 1
 F := MakeBigFirst(C)
    addref A 2
 F.I := nil
    release A 1
 G := MakeBig(C); H := PassBig(G)
    addref A 2
    addref A 3
 G.I := nil; H.I := nil
    release A 2
    release A 1
 G := BigVar(C)
    addref A 2
    addref A 3
    release A 2
 G.I := nil
    release A 1
 G := ExitBig(C, True)
    addref A 2
    addref A 3
    release A 2
 G.I := nil
    release A 1
 G := ExitBigBare(C, True)
    addref A 2
 G.I := nil
    release A 1
 G := ExitBigTry(C)
    addref A 2
  finally
 G.I := nil
    release A 1
 s!t
 E := nil
    release B 0
    B freed
 C := nil
    release A 0
    A freed
 end
end
*)
