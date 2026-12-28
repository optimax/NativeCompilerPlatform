program GenericTemplateCounted;
{ Generic routines lowered once, as HNIR templates, at type arguments whose values are counted or managed (TO-DO-PAS "Native
  Pascal: Counted and Managed Values of Type Parameters in Generic Routines as Templates"; Documents/architecture/
  generics-v1-draft.md, section 12.11, item 2's part 2): a string, a COM interface and a Native Pascal interface counting
  their references, dynamic arrays of strings and of interfaces, a variant holding an interface, a managed record whose
  Initialize, Finalize and Assign write lines (of 16 bytes, which a const parameter takes as the caller's variable, as
  dcc64 passes it), a record holding a string, a record holding a managed record and a static array of managed records.
  Locals of a type parameter begun and ended among the routine's locals, value parameters copied, held and ended, Results
  returned, out parameters cleared, calls' results kept and discarded, locals ended where the body raises. dcc64 37.0's
  output, at -O0 and -O2. Written for these checks. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Variants;

type
  ICom = interface(IInterface)
    ['{1C2D3E4F-5061-4728-9A3B-4C5D6E7F8091}']
    function Code: Integer; stdcall;
  end;

  TCom = class(TObject, IInterface, ICom)
    FCode: Integer;
    FCount: Integer;
    constructor Create(ACode: Integer);
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    function Code: Integer; stdcall;
  end;

  INamed = interface
    ['{6B1E2C3D-4F50-4A61-8B72-9C0D1E2F3A4B}']
    function Name: string;
  end;

  TNamedObject = class(TObject, IInterface, INamed)
    FName: string;
    FCount: Integer;
    constructor Create(const AName: string);
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    function Name: string;
  end;

  TManaged = record
    N: Integer;
    Spare: array[0..2] of Integer;
    class operator Initialize(out Dest: TManaged);
    class operator Finalize(var Dest: TManaged);
    class operator Assign(var Dest: TManaged; const [Ref] Src: TManaged);
  end;

  TNamed = record
    Name: string;
    N: Integer;
  end;

  TOuter = record
    M: TManaged;
    S: string;
  end;

  TPair = array[0..1] of TManaged;

  TG = class
    class procedure Swap<T>(var A, B: T); static;
    class function Same<T>(const A: T): T; static;
    class function Kept<T>(A: T): T; static;
    class procedure Fetch<T>(const A: T; out B: T); static;
    class function Blank<T>: T; static;
    class function Early<T>(First: Boolean; const A, B: T): T; static;
    class procedure Ignore<T>(A: T); static;
    class procedure Hold<T>(A: T); static;
    class function Twice<T>(const A: T): T; static;
    class procedure Discard<T>(const A: T); static;
    class function Nest<T>(const A: T): T; static;
    class procedure Loop<T>(const A: T; N: Integer); static;
    class procedure Bump<T>(A: T; const B: T; out C: T); static;
    class procedure Raised<T>(const A: T); static;
  end;

constructor TCom.Create(ACode: Integer);
begin
  FCode := ACode;
end;

function TCom.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  if GetInterface(IID, Obj) then Result := 0 else Result := E_NOINTERFACE;
end;

function TCom._AddRef: Integer;
begin
  Inc(FCount);
  Result := FCount;
  WriteLn('    addref ', FCode, ' ', FCount);
end;

function TCom._Release: Integer;
begin
  Dec(FCount);
  Result := FCount;
  WriteLn('    release ', FCode, ' ', FCount);
  if FCount = 0 then
  begin
    WriteLn('    ', FCode, ' freed');
    Destroy;
  end;
end;

function TCom.Code: Integer;
begin
  Result := FCode;
end;

constructor TNamedObject.Create(const AName: string);
begin
  FName := AName;
end;

function TNamedObject.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  if GetInterface(IID, Obj) then Result := 0 else Result := E_NOINTERFACE;
end;

function TNamedObject._AddRef: Integer;
begin
  Inc(FCount);
  Result := FCount;
  WriteLn('    addref ', FName, ' ', FCount);
end;

function TNamedObject._Release: Integer;
begin
  Dec(FCount);
  Result := FCount;
  WriteLn('    release ', FName, ' ', FCount);
  if FCount = 0 then
  begin
    WriteLn('    ', FName, ' freed');
    Destroy;
  end;
end;

function TNamedObject.Name: string;
begin
  Result := FName;
end;

class operator TManaged.Initialize(out Dest: TManaged);
begin
  Dest.N := 0;
  WriteLn('    initialize');
end;

class operator TManaged.Finalize(var Dest: TManaged);
begin
  WriteLn('    finalize ', Dest.N);
end;

class operator TManaged.Assign(var Dest: TManaged; const [Ref] Src: TManaged);
begin
  Dest.N := Src.N + 100;
  WriteLn('    assign ', Src.N);
end;

class procedure TG.Swap<T>(var A, B: T);
var
  Temp: T;
begin
  Temp := A;
  A := B;
  B := Temp;
end;

class function TG.Same<T>(const A: T): T;
var
  Held: T;
begin
  Held := A;
  Result := Held;
end;

class function TG.Kept<T>(A: T): T;
begin
  Result := Same<T>(A);
end;

class procedure TG.Fetch<T>(const A: T; out B: T);
begin
  B := A;
end;

class function TG.Blank<T>: T;
begin
  Result := Default(T);
end;

class function TG.Early<T>(First: Boolean; const A, B: T): T;
begin
  if First then Exit(A);
  Result := B;
end;

class procedure TG.Ignore<T>(A: T);
begin
  WriteLn('    ignored');
end;

class procedure TG.Hold<T>(A: T);
var
  X: T;
begin
  X := A;
  WriteLn('    held');
end;

class function TG.Twice<T>(const A: T): T;
var
  X, Y: T;
begin
  X := A;
  Y := X;
  Result := Y;
end;

class procedure TG.Discard<T>(const A: T);
begin
  Same<T>(A);
  WriteLn('    discarded');
end;

class function TG.Nest<T>(const A: T): T;
begin
  Result := Same<T>(Same<T>(A));
end;

class procedure TG.Loop<T>(const A: T; N: Integer);
var
  I: Integer;
begin
  for I := 1 to N do
  begin
    Same<T>(A);
    WriteLn('    pass ', I);
  end;
end;

class procedure TG.Bump<T>(A: T; const B: T; out C: T);
begin
  A := B;
  C := A;
end;

class procedure TG.Raised<T>(const A: T);
var
  X: T;
begin
  X := A;
  raise Exception.Create('raised');
end;

procedure Strings;
var
  S1, S2, S3: string;
begin
  WriteLn('string');
  S1 := Copy('one', 1, 3);
  S2 := Copy('two', 1, 3);
  TG.Swap<string>(S1, S2);
  WriteLn(S1, ' ', S2, ' ', TG.Same<string>(S1), ' ', TG.Kept<string>(S2), ' ', TG.Blank<string> = '', ' ',
    TG.Early<string>(True, S1, S2), TG.Early<string>(False, S1, S2), ' ', TG.Twice<string>(S1), ' ', TG.Nest<string>(S2));
  TG.Fetch<string>(S1, S3);
  TG.Ignore<string>(S1);
  TG.Hold<string>(S1);
  TG.Discard<string>(S1);
  TG.Loop<string>(S1, 2);
  TG.Bump<string>(S1, S2, S3);
  WriteLn(S1, ' ', S2, ' ', S3, ' ', StringRefCount(S1), ' ', StringRefCount(S2));
  try
    TG.Raised<string>(S1);
  except
    on E: Exception do WriteLn('  ', E.Message, ' ', S1, ' ', StringRefCount(S1));
  end;
end;

procedure Coms;
var
  I1, I2, I3: ICom;
begin
  WriteLn('com');
  I1 := TCom.Create(1);
  I2 := TCom.Create(2);
  WriteLn('  swap');
  TG.Swap<ICom>(I1, I2);
  WriteLn('  same');
  WriteLn('  ', TG.Same<ICom>(I1).Code);
  WriteLn('  kept');
  WriteLn('  ', TG.Kept<ICom>(I2).Code);
  WriteLn('  blank');
  WriteLn('  ', TG.Blank<ICom> = nil);
  WriteLn('  early');
  WriteLn('  ', TG.Early<ICom>(True, I1, I2).Code, TG.Early<ICom>(False, I1, I2).Code);
  WriteLn('  twice');
  WriteLn('  ', TG.Twice<ICom>(I1).Code);
  WriteLn('  nest');
  WriteLn('  ', TG.Nest<ICom>(I2).Code);
  WriteLn('  fetch');
  TG.Fetch<ICom>(I2, I3);
  WriteLn('  ignore');
  TG.Ignore<ICom>(I1);
  WriteLn('  hold');
  TG.Hold<ICom>(I1);
  WriteLn('  bump');
  TG.Bump<ICom>(I1, I2, I3);
  WriteLn('  raised');
  try
    TG.Raised<ICom>(I1);
  except
    on E: Exception do WriteLn('  ', E.Message);
  end;
  WriteLn('  end ', I1.Code, I2.Code, I3.Code);
end;

procedure Nameds;
var
  I1, I2, I3: INamed;
begin
  WriteLn('native interface');
  I1 := TNamedObject.Create('a');
  I2 := TNamedObject.Create('b');
  WriteLn('  swap');
  TG.Swap<INamed>(I1, I2);
  WriteLn('  kept');
  WriteLn('  ', TG.Kept<INamed>(I2).Name);
  WriteLn('  blank');
  WriteLn('  ', TG.Blank<INamed> = nil);
  WriteLn('  ignore');
  TG.Ignore<INamed>(I1);
  WriteLn('  hold');
  TG.Hold<INamed>(I1);
  WriteLn('  end ', I1.Name, I2.Name, I3 = nil);
end;

procedure Arrays;
var
  A1, A2, A3: TArray<string>;
  B1, B2: TArray<ICom>;
begin
  WriteLn('array');
  A1 := [Copy('p', 1, 1), Copy('q', 1, 1)];
  A2 := TG.Twice<TArray<string>>(A1);
  TG.Discard<TArray<string>>(A1);
  TG.Loop<TArray<string>>(A1, 2);
  TG.Bump<TArray<string>>(A2, A1, A3);
  WriteLn('  ', Length(A3), ' ', A3[0], A3[1], ' ', A1 = A2, ' ', A1 = A3, ' ', Length(TG.Blank<TArray<string>>), ' ', StringRefCount(A1[0]));
  B1 := [TCom.Create(3)];
  B2 := [TCom.Create(4), TCom.Create(5)];
  WriteLn('  swap');
  TG.Swap<TArray<ICom>>(B1, B2);
  WriteLn('  kept ', Length(TG.Kept<TArray<ICom>>(B1)));
  WriteLn('  hold');
  TG.Hold<TArray<ICom>>(B2);
  WriteLn('  b1 nil');
  B1 := nil;
  WriteLn('  b2 nil');
  B2 := nil;
  WriteLn('  end');
end;

procedure Variants;
var
  V1, V2, V3: Variant;
begin
  WriteLn('variant');
  V1 := 'first';
  V2 := 42;
  TG.Swap<Variant>(V1, V2);
  WriteLn('  ', V1, ' ', V2, ' ', TG.Same<Variant>(V1), ' ', TG.Twice<Variant>(V2), ' ', TG.Nest<Variant>(V1), ' ',
    VarIsEmpty(TG.Blank<Variant>));
  V1 := ICom(TCom.Create(6));
  WriteLn('  same');
  V2 := TG.Same<Variant>(V1);
  WriteLn('  clear');
  V1 := Unassigned;
  V2 := Unassigned;
  V3 := Unassigned;
  WriteLn('  cleared');
end;

procedure Managed;
var
  M1, M2, M3: TManaged;
begin
  WriteLn('managed');
  M1.N := 1;
  M2.N := 2;
  WriteLn('  swap');
  TG.Swap<TManaged>(M1, M2);
  WriteLn('  fetch');
  TG.Fetch<TManaged>(M2, M3);
  WriteLn('  ignore');
  TG.Ignore<TManaged>(M1);
  WriteLn('  hold');
  TG.Hold<TManaged>(M1);
  WriteLn('  discard');
  TG.Discard<TManaged>(M1);
  WriteLn('  loop');
  TG.Loop<TManaged>(M1, 2);
  WriteLn('  raised');
  try
    TG.Raised<TManaged>(M1);
  except
    on E: Exception do WriteLn('  ', E.Message);
  end;
  WriteLn('  end ', M1.N, ' ', M2.N, ' ', M3.N);
end;

procedure Records;
var
  R1, R2, R3: TNamed;
begin
  WriteLn('record');
  R1.Name := Copy('x', 1, 1); R1.N := 1;
  R2.Name := Copy('y', 1, 1); R2.N := 2;
  TG.Swap<TNamed>(R1, R2);
  R3 := TG.Kept<TNamed>(R1);
  WriteLn('  ', R1.Name, R1.N, ' ', R2.Name, R2.N, ' ', R3.Name, R3.N, ' ', TG.Twice<TNamed>(R2).Name, ' ', TG.Nest<TNamed>(R1).Name, ' ',
    TG.Blank<TNamed>.Name = '', ' ', StringRefCount(R1.Name), ' ', StringRefCount(R2.Name));
  TG.Discard<TNamed>(R1);
  TG.Bump<TNamed>(R1, R2, R3);
  WriteLn('  ', R3.Name, R3.N, ' ', StringRefCount(R2.Name));
end;

procedure Outers;
var
  O1, O2, O3: TOuter;
begin
  WriteLn('outer');
  O1.M.N := 1; O1.S := Copy('s', 1, 1);
  O2.M.N := 2; O2.S := Copy('t', 1, 1);
  WriteLn('  swap');
  TG.Swap<TOuter>(O1, O2);
  WriteLn('  discard');
  TG.Discard<TOuter>(O1);
  WriteLn('  hold');
  TG.Hold<TOuter>(O2);
  WriteLn('  fetch');
  TG.Fetch<TOuter>(O1, O3);
  WriteLn('  raised');
  try
    TG.Raised<TOuter>(O1);
  except
    on E: Exception do WriteLn('  ', E.Message);
  end;
  WriteLn('  end ', O1.M.N, O1.S, ' ', O2.M.N, O2.S, ' ', O3.M.N, O3.S);
end;

procedure Pairs;
var
  P1, P2: TPair;
begin
  WriteLn('pair');
  P1[0].N := 1; P1[1].N := 2;
  P2[0].N := 3; P2[1].N := 4;
  WriteLn('  swap');
  TG.Swap<TPair>(P1, P2);
  WriteLn('  hold');
  TG.Hold<TPair>(P1);
  WriteLn('  end ', P1[0].N, P1[1].N, ' ', P2[0].N, P2[1].N);
end;

begin
  Strings;
  Coms;
  Nameds;
  Arrays;
  Variants;
  Managed;
  Records;
  Outers;
  Pairs;
  WriteLn('done');
end.

(* Output:
string
two one two one TRUE twoone two one
    ignored
    held
    discarded
    pass 1
    pass 2
two one one 4 5
  raised two 4
com
    addref 1 1
    addref 2 1
  swap
    addref 1 2
    addref 2 2
    release 1 1
    addref 1 2
    release 2 1
    release 1 1
  same
      addref 2 2
    addref 2 3
    release 2 2
2
  kept
      addref 1 2
    addref 1 3
    addref 1 4
    release 1 3
    release 1 2
1
  blank
  TRUE
  early
      addref 2 3
2    addref 1 3
1
  twice
      addref 2 4
    addref 2 5
    addref 2 6
    release 2 5
    release 2 4
2
  nest
      addref 1 4
    addref 1 5
    release 1 4
    addref 1 5
    addref 1 6
    release 1 5
    release 1 4
1
  fetch
    addref 1 5
  ignore
    ignored
  hold
    addref 2 5
    addref 2 6
    held
    release 2 5
    release 2 4
  bump
    release 1 4
    addref 2 5
    addref 1 5
    release 2 4
    addref 1 6
    release 1 5
  raised
    addref 2 5
    release 2 4
  raised
  end 211
    release 1 4
    release 2 3
    release 1 3
    release 2 2
    release 1 2
    release 2 1
    release 1 1
    release 1 0
    1 freed
    release 2 0
    2 freed
native interface
    addref a 1
    addref b 1
  swap
    addref a 2
    addref b 2
    release a 1
    addref a 2
    release b 1
    release a 1
  kept
      addref a 2
    addref a 3
    addref a 4
    release a 3
    release a 2
a
  blank
  TRUE
  ignore
    ignored
  hold
    addref b 2
    addref b 3
    held
    release b 2
    release b 1
  end baTRUE
    release a 1
    release a 0
    a freed
    release b 0
    b freed
array
    discarded
    pass 1
    pass 2
  2 pq TRUE TRUE 0 1
    addref 3 1
    addref 4 1
    addref 5 1
  swap
  kept 2
  hold
    held
  b1 nil
  b2 nil
    release 3 0
    3 freed
  end
    release 4 0
    4 freed
    release 5 0
    5 freed
variant
  42 first 42 first 42 TRUE
    addref 6 1
  same
    addref 6 2
    addref 6 3
    release 6 2
  clear
    release 6 1
    release 6 0
    6 freed
  cleared
    initialize
    initialize
    initialize
managed
  swap
    initialize
    assign 1
    assign 2
    assign 101
    finalize 101
  fetch
    finalize 0
    initialize
    assign 201
  ignore
    ignored
  hold
    initialize
    assign 102
    initialize
    assign 202
    held
    finalize 302
    finalize 202
  discard
    initialize
    initialize
    assign 102
    assign 202
    finalize 202
    finalize 302
    discarded
  loop
    initialize
    initialize
    assign 102
    assign 202
    finalize 202
    finalize 302
    pass 1
    initialize
    initialize
    assign 102
    assign 202
    finalize 202
    finalize 302
    pass 2
  raised
    initialize
    assign 102
    finalize 202
  raised
  end 102 201 301
    finalize 301
    finalize 201
    finalize 102
record
  y2 x1 y2 x y TRUE 3 2
    discarded
  x1 3
    initialize
    initialize
    initialize
outer
  swap
    initialize
    assign 1
    assign 2
    assign 101
    finalize 101
  discard
    initialize
    initialize
    assign 102
    assign 202
    finalize 202
    finalize 302
    discarded
  hold
    initialize
    assign 201
    initialize
    assign 301
    held
    finalize 401
    finalize 301
  fetch
    finalize 0
    initialize
    assign 102
  raised
    initialize
    assign 102
    finalize 202
  raised
  end 102t 201s 202t
    finalize 202
    finalize 201
    finalize 102
    initialize
    initialize
    initialize
    initialize
pair
  swap
    initialize
    initialize
    assign 1
    assign 2
    assign 3
    assign 4
    assign 101
    assign 102
    finalize 101
    finalize 102
  hold
    initialize
    initialize
    assign 103
    assign 104
    initialize
    initialize
    assign 203
    assign 204
    held
    finalize 303
    finalize 304
    finalize 203
    finalize 204
  end 103104 201202
    finalize 201
    finalize 202
    finalize 103
    finalize 104
done
*)
