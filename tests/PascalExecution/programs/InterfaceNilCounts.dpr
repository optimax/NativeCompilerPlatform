program InterfaceNilCounts;
{ An interface of a class that counts by its own _AddRef and _Release compared with nil (I <> nil, I = nil, nil <> I,
  nil = I), given to Assigned and compared with another interface (I = J, I <> J), as a condition, a Boolean's value and
  Writeln's argument, held by a global, a class var, a local, a routine's local read by a routine nested in it, an object's
  field and a property that reads it, a global static and dynamic array's elements, a global record's field, a pointer's
  target, a const, a value and a var parameter, or a getter's result; a Native Pascal interface and a COM one: counted as
  dcc64 37.0 counts them, nothing for the comparison, the class's _AddRef and _Release even at the end (TO-DO-PAS "Native
  Pascal: I <> nil of a Global Self-Counting Interface Counted Evenly"). The const parameters are given locals (a global
  given to one: tests\PascalExecution's ConstArgumentsUncounted). Each _AddRef and _Release writes the count it leaves.
  Written for these checks. }

{$APPTYPE CONSOLE}

type
  ICounted = interface
    ['{6B1F2C10-3A4D-4E5F-8A9B-0C1D2E3F4A5B}']
    function Value: Integer;
  end;

  ICom = interface(IUnknown)
    ['{7C2E3D21-4B5E-4F60-9BAC-1D2E3F405B6C}']
    function Number: Integer; stdcall;
  end;

  TCounted = class(TObject, ICounted)
    FCount, FAdds, FReleases: Integer;
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    function Value: Integer;
  end;

  TCom = class(TObject, ICom)
    FCount, FAdds, FReleases: Integer;
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    function Number: Integer; stdcall;
  end;

  THolder = class
  private
    FI: ICounted;
    FC: ICom;
    function GetI: ICounted;
  public
    class var Shared: ICounted;
    property I: ICounted read FI;
    property Got: ICounted read GetI;
  end;

  TRec = record
    I: ICounted;
  end;

var
  C: TCounted;
  G, G2, GN: ICounted;
  GI: IInterface;
  GA: array[0..1] of ICounted;
  GD: array of ICounted;
  GR: TRec;
  P: ^ICounted;
  B: Boolean;
  M: TCom;
  CG, CG2, CGN: ICom;

function TCounted.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  Result := E_NOINTERFACE;
end;

function TCounted._AddRef: Integer;
begin
  Inc(FCount);
  Inc(FAdds);
  Writeln('    +', FCount);
  Result := FCount;
end;

function TCounted._Release: Integer;
begin
  Dec(FCount);
  Inc(FReleases);
  Writeln('    -', FCount);
  Result := FCount;
end;

function TCounted.Value: Integer;
begin
  Result := 7;
end;

function TCom.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  Result := E_NOINTERFACE;
end;

function TCom._AddRef: Integer;
begin
  Inc(FCount);
  Inc(FAdds);
  Writeln('    com +', FCount);
  Result := FCount;
end;

function TCom._Release: Integer;
begin
  Dec(FCount);
  Inc(FReleases);
  Writeln('    com -', FCount);
  Result := FCount;
end;

function TCom.Number: Integer;
begin
  Result := 8;
end;

function THolder.GetI: ICounted;
begin
  Result := FI;
end;

procedure Globals;
begin
  Writeln('  in');
  if G <> nil then Writeln('  ne');
  if G = nil then Writeln('?');
  if Assigned(G) then Writeln('  assigned');
  if nil <> G then Writeln('  nil ne');
  if nil = G then Writeln('?');
  if G = G2 then Writeln('  eq');
  if G <> G2 then Writeln('?');
  if GN = nil then Writeln('  nil eq');
  if not Assigned(GN) then Writeln('  not assigned');
  if G = GN then Writeln('?');
  if GI = G then Writeln('  eq IInterface');
  B := G <> nil;
  Writeln('  ', B, ' ', G = nil, ' ', Assigned(G), ' ', G = G2);
  Writeln('  out');
end;

procedure ClassVar;
begin
  Writeln('  in');
  if THolder.Shared <> nil then Writeln('  ne');
  if Assigned(THolder.Shared) then Writeln('  assigned');
  if nil <> THolder.Shared then Writeln('  nil ne');
  if THolder.Shared = G then Writeln('  eq global');
  Writeln('  out');
end;

procedure Local;
var
  L, L2: ICounted;
begin
  L := G;
  L2 := G2;
  Writeln('  in');
  if L <> nil then Writeln('  ne');
  if L = nil then Writeln('?');
  if Assigned(L) then Writeln('  assigned');
  if nil <> L then Writeln('  nil ne');
  if L = L2 then Writeln('  eq');
  if L = G then Writeln('  eq global');
  Writeln('  out');
end;

procedure Nested;
var
  L: ICounted;

  procedure Inner;
  begin
    if L <> nil then Writeln('  inner ne');
    if Assigned(L) then Writeln('  inner assigned');
    if L = G then Writeln('  inner eq global');
  end;

begin
  L := G;
  Writeln('  in');
  Inner;
  Writeln('  out');
end;

procedure Field(H: THolder);
begin
  Writeln('  in');
  if H.FI <> nil then Writeln('  ne');
  if H.FI = nil then Writeln('?');
  if Assigned(H.FI) then Writeln('  assigned');
  if nil <> H.FI then Writeln('  nil ne');
  if H.FI = G then Writeln('  eq global');
  if H.I <> nil then Writeln('  property ne');
  if Assigned(H.I) then Writeln('  property assigned');
  if H.I = G then Writeln('  property eq global');
  Writeln('  out');
end;

procedure Elements;
begin
  Writeln('  in');
  if GA[0] <> nil then Writeln('  ne');
  if Assigned(GA[1]) then Writeln('  assigned');
  if GA[0] = GA[1] then Writeln('  eq');
  if GD[0] <> nil then Writeln('  dynamic ne');
  if nil <> GD[0] then Writeln('  dynamic nil ne');
  if GR.I <> nil then Writeln('  record ne');
  if P^ <> nil then Writeln('  pointer ne');
  if Assigned(P^) then Writeln('  pointer assigned');
  if P^ = GR.I then Writeln('  pointer eq');
  Writeln('  out');
end;

procedure ConstParameters(const A, A2: ICounted);
begin
  Writeln('  in');
  if A <> nil then Writeln('  ne');
  if A = nil then Writeln('?');
  if Assigned(A) then Writeln('  assigned');
  if nil <> A then Writeln('  nil ne');
  if A = A2 then Writeln('  eq');
  Writeln('  out');
end;

procedure GivenConst;
var
  L, L2: ICounted;
begin
  L := G;
  L2 := G2;
  ConstParameters(L, L2);
end;

procedure ValueParameters(A, A2: ICounted);
begin
  Writeln('  in');
  if A <> nil then Writeln('  ne');
  if Assigned(A) then Writeln('  assigned');
  if nil <> A then Writeln('  nil ne');
  if A = A2 then Writeln('  eq');
  Writeln('  out');
end;

procedure VarParameter(var A: ICounted);
begin
  Writeln('  in');
  if A <> nil then Writeln('  ne');
  if Assigned(A) then Writeln('  assigned');
  if nil <> A then Writeln('  nil ne');
  if A = G then Writeln('  eq global');
  Writeln('  out');
end;

procedure Getter(H: THolder);
begin
  Writeln('  in');
  if H.Got <> nil then Writeln('  ne');
  Writeln('  out');
end;

procedure ComGlobals;
begin
  Writeln('  in');
  if CG <> nil then Writeln('  ne');
  if CG = nil then Writeln('?');
  if Assigned(CG) then Writeln('  assigned');
  if nil <> CG then Writeln('  nil ne');
  if CG = CG2 then Writeln('  eq');
  if CGN = nil then Writeln('  nil eq');
  if not Assigned(CGN) then Writeln('  not assigned');
  Writeln('  ', CG <> nil, ' ', CG = nil, ' ', Assigned(CG), ' ', CG = CG2);
  Writeln('  out');
end;

procedure ComLocal;
var
  L, L2: ICom;
begin
  L := CG;
  L2 := CG2;
  Writeln('  in');
  if L <> nil then Writeln('  ne');
  if Assigned(L) then Writeln('  assigned');
  if nil <> L then Writeln('  nil ne');
  if L = L2 then Writeln('  eq');
  if L = CG then Writeln('  eq global');
  Writeln('  out');
end;

procedure ComField(H: THolder);
begin
  Writeln('  in');
  if H.FC <> nil then Writeln('  ne');
  if Assigned(H.FC) then Writeln('  assigned');
  if nil <> H.FC then Writeln('  nil ne');
  if H.FC = CG then Writeln('  eq global');
  Writeln('  out');
end;

procedure ComConstParameters(const A, A2: ICom);
begin
  Writeln('  in');
  if A <> nil then Writeln('  ne');
  if Assigned(A) then Writeln('  assigned');
  if nil <> A then Writeln('  nil ne');
  if A = A2 then Writeln('  eq');
  Writeln('  out');
end;

procedure ComGivenConst;
var
  L, L2: ICom;
begin
  L := CG;
  L2 := CG2;
  ComConstParameters(L, L2);
end;

var
  H: THolder;

begin
  C := TCounted.Create;
  G := C;
  G2 := C;
  GI := G;
  H := THolder.Create;
  H.FI := C;
  THolder.Shared := C;
  GA[0] := C;
  GA[1] := C;
  SetLength(GD, 1);
  GD[0] := C;
  GR.I := C;
  P := @G;
  M := TCom.Create;
  CG := M;
  CG2 := M;
  H.FC := M;
  Writeln('Globals'); Globals;
  Writeln('ClassVar'); ClassVar;
  Writeln('Local'); Local;
  Writeln('Nested'); Nested;
  Writeln('Field'); Field(H);
  Writeln('Elements'); Elements;
  Writeln('ConstParameters'); GivenConst;
  Writeln('ValueParameters'); ValueParameters(G, G2);
  Writeln('VarParameter'); VarParameter(G);
  Writeln('Getter'); Getter(H);
  Writeln('ComGlobals'); ComGlobals;
  Writeln('ComLocal'); ComLocal;
  Writeln('ComField'); ComField(H);
  Writeln('ComConstParameters'); ComGivenConst;
  Writeln('main');
  if G <> nil then Writeln('  ne');
  if Assigned(H.FI) then Writeln('  assigned');
  if nil <> GI then Writeln('  nil ne');
  if CG <> nil then Writeln('  com ne');
  Writeln('cleared');
  H.FI := nil;
  H.FC := nil;
  H.Free;
  THolder.Shared := nil;
  GA[0] := nil;
  GA[1] := nil;
  GD := nil;
  GR.I := nil;
  G := nil;
  G2 := nil;
  GI := nil;
  CG := nil;
  CG2 := nil;
  Writeln('adds ', C.FAdds, ', releases ', C.FReleases, ', count ', C.FCount);
  Writeln('com adds ', M.FAdds, ', releases ', M.FReleases, ', count ', M.FCount);
end.

(* Output:
    +1
    +2
    +3
    +4
    +5
    +6
    +7
    +8
    +9
    com +1
    com +2
    com +3
Globals
  in
  ne
  assigned
  nil ne
  eq
  nil eq
  not assigned
  eq IInterface
  TRUE FALSE TRUE TRUE
  out
ClassVar
  in
  ne
  assigned
  nil ne
  eq global
  out
Local
    +10
    +11
  in
  ne
  assigned
  nil ne
  eq
  eq global
  out
    -10
    -9
Nested
    +10
  in
  inner ne
  inner assigned
  inner eq global
  out
    -9
Field
  in
  ne
  assigned
  nil ne
  eq global
  property ne
  property assigned
  property eq global
  out
Elements
  in
  ne
  assigned
  eq
  dynamic ne
  dynamic nil ne
  record ne
  pointer ne
  pointer assigned
  pointer eq
  out
ConstParameters
    +10
    +11
  in
  ne
  assigned
  nil ne
  eq
  out
    -10
    -9
ValueParameters
    +10
    +11
  in
  ne
  assigned
  nil ne
  eq
  out
    -10
    -9
VarParameter
  in
  ne
  assigned
  nil ne
  eq global
  out
Getter
  in
    +10
  ne
  out
    -9
ComGlobals
  in
  ne
  assigned
  nil ne
  eq
  nil eq
  not assigned
  TRUE FALSE TRUE TRUE
  out
ComLocal
    com +4
    com +5
  in
  ne
  assigned
  nil ne
  eq
  eq global
  out
    com -4
    com -3
ComField
  in
  ne
  assigned
  nil ne
  eq global
  out
ComConstParameters
    com +4
    com +5
  in
  ne
  assigned
  nil ne
  eq
  out
    com -4
    com -3
main
  ne
  assigned
  nil ne
  com ne
cleared
    -8
    com -2
    -7
    -6
    -5
    -4
    -3
    -2
    -1
    -0
    com -1
    com -0
adds 17, releases 17, count 0
com adds 7, releases 7, count 0
*)
