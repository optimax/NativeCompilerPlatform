program ObjectLocalsFinalized;
{ The order in which a routine's locals are finalized where some hold an old-style object with a table of virtual
  methods, as dcc64 37.0 finalizes them, which npas did not until TO-DO-PAS "Native Pascal: Object Locals Finalized in
  dcc64's Order": a local that holds one (of an object type with a table, its own or an ancestor's, or a record or a
  static array holding one at any depth) is finalized with the managed records, that group in the reverse of their
  order, before the other locals (records, objects without a table, interfaces, dynamic arrays, a dynamic array of
  objects with a table too, variants, anonymous methods), which follow in the reverse of their order; whether a
  constructor ran on the object does not matter; in a nested routine and when an exception leaves the routine too. Each
  object's and record's fields from the last, a static array's elements from the first. Globals are finalized in their
  order, whatever they hold. Each value is made in a pool and given to its local, the pool cleared before the routine
  ends, so that only the local holds it then. Written for these checks. }

{$APPTYPE CONSOLE}

uses
  SysUtils;

type
  TProc0 = procedure;

  TNoisy = class(TInterfacedObject)
    FName: string;
    constructor Create(const AName: string);
    destructor Destroy; override;
  end;

  TRec = record
    I: IInterface;
  end;

  TPlain = object
    I: IInterface;
  end;

  TVirt = object
    I: IInterface;
    constructor Init;
    procedure V; virtual;
  end;

  TDer = object(TVirt)
    J: IInterface;
  end;

  TLate = object(TPlain)
    procedure V; virtual;
  end;

  TRecOfVirt = record
    O: TVirt;
  end;

  TRecOfPlain = record
    O: TPlain;
  end;

  TDeep = record
    R: record
      X: Integer;
      Inner: TRecOfVirt;
    end;
  end;

  TArrOfVirt = array[0..1] of TVirt;
  TArrOfPlain = array[0..1] of TPlain;
  TArrOfRecOfVirt = array[0..1] of TRecOfVirt;
  TDynOfVirt = array of TVirt;
  TDynArr = array of IInterface;
  TRef = reference to procedure;

  TManaged = record
    Name: string;
    I: IInterface;
    class operator Initialize(out R: TManaged);
    class operator Finalize(var R: TManaged);
  end;

  TVirtManaged = object
    M: TManaged;
    I: IInterface;
    procedure V; virtual;
  end;

  TPlainManaged = object
    M: TManaged;
  end;

var
  Pool: array[0..7] of IInterface;

constructor TNoisy.Create(const AName: string);
begin
  inherited Create;
  FName := AName;
end;

destructor TNoisy.Destroy;
begin
  Writeln('  release ', FName);
  inherited;
end;

constructor TVirt.Init;
begin
end;

procedure TVirt.V;
begin
end;

procedure TLate.V;
begin
end;

class operator TManaged.Initialize(out R: TManaged);
begin
  R.Name := '';
end;

class operator TManaged.Finalize(var R: TManaged);
begin
  if R.Name <> '' then Writeln('  finalize ', R.Name);
end;

procedure TVirtManaged.V;
begin
end;

procedure Make(const Names: array of string);
var
  K: Integer;
begin
  for K := 0 to High(Names) do Pool[K] := TNoisy.Create(Names[K]);
end;

procedure Drop;
var
  K: Integer;
begin
  for K := 0 to High(Pool) do Pool[K] := nil;
end;

function MakeRef(const I: IInterface): TRef;
begin
  Result := procedure begin if I = nil then Writeln('nil') end;
end;

procedure RecRec;
var
  A: TRec;
  B: TRec;
begin
  Make(['A', 'B']);
  A.I := Pool[0]; B.I := Pool[1];
  Drop;
end;

procedure PlainPlain;
var
  A: TPlain;
  B: TPlain;
begin
  Make(['A', 'B']);
  A.I := Pool[0]; B.I := Pool[1];
  Drop;
end;

procedure VirtVirt;
var
  A: TVirt;
  B: TVirt;
begin
  A.Init; B.Init;
  Make(['A', 'B']);
  A.I := Pool[0]; B.I := Pool[1];
  Drop;
end;

procedure DerivedThenPlain;
var
  D: TDer;
  PL: TPlain;
begin
  D.Init;
  Make(['D.I', 'D.J', 'PL']);
  D.I := Pool[0]; D.J := Pool[1]; PL.I := Pool[2];
  Drop;
end;

procedure VirtPlainWithoutConstructor;
var
  A: TVirt;
  B: TPlain;
begin
  Make(['A', 'B']);
  A.I := Pool[0]; B.I := Pool[1];
  Drop;
end;

procedure PlainVirt;
var
  A: TPlain;
  B: TVirt;
begin
  Make(['A', 'B']);
  A.I := Pool[0]; B.I := Pool[1];
  Drop;
end;

procedure VirtRec;
var
  A: TVirt;
  B: TRec;
begin
  Make(['A', 'B']);
  A.I := Pool[0]; B.I := Pool[1];
  Drop;
end;

procedure InterfacesBeside;
var
  A: IInterface;
  B: TVirt;
  C: IInterface;
begin
  Make(['A', 'B', 'C']);
  A := Pool[0]; B.I := Pool[1]; C := Pool[2];
  Drop;
end;

procedure FiveMixed;
var
  A: TRec;
  B: TVirt;
  C: TPlain;
  D: TVirt;
  E: TRec;
begin
  Make(['A', 'B', 'C', 'D', 'E']);
  A.I := Pool[0]; B.I := Pool[1]; C.I := Pool[2]; D.I := Pool[3]; E.I := Pool[4];
  Drop;
end;

procedure TableFromDescendant;
var
  A: TLate;
  B: TPlain;
begin
  Make(['A', 'B']);
  A.I := Pool[0]; B.I := Pool[1];
  Drop;
end;

procedure RecordsHolding;
var
  A: TRecOfVirt;
  B: TPlain;
  C: TRecOfPlain;
  D: TDeep;
  E: TPlain;
begin
  Make(['A', 'B', 'C', 'D', 'E']);
  A.O.I := Pool[0]; B.I := Pool[1]; C.O.I := Pool[2]; D.R.Inner.O.I := Pool[3]; E.I := Pool[4];
  Drop;
end;

procedure ArraysHolding;
var
  A: TArrOfVirt;
  B: TPlain;
  C: TArrOfPlain;
  D: TArrOfRecOfVirt;
  E: TDynOfVirt;
  F: TPlain;
begin
  SetLength(E, 1);
  Make(['A0', 'A1', 'B', 'C0', 'C1', 'D0', 'D1', 'E0']);
  A[0].I := Pool[0]; A[1].I := Pool[1]; B.I := Pool[2]; C[0].I := Pool[3]; C[1].I := Pool[4];
  D[0].O.I := Pool[5]; D[1].O.I := Pool[6]; E[0].I := Pool[7];
  Drop;
  Make(['F']);
  F.I := Pool[0];
  Drop;
end;

procedure OtherKinds;
var
  A: TVirt;
  D: TDynArr;
  V: Variant;
  R: TRef;
  B: TVirt;
  E: IInterface;
  S: string;
begin
  Make(['A', 'D', 'V', 'R', 'B', 'E']);
  A.I := Pool[0]; SetLength(D, 1); D[0] := Pool[1]; V := Pool[2]; R := MakeRef(Pool[3]); B.I := Pool[4]; E := Pool[5];
  S := 'S';
  Drop;
end;

procedure OneDeclaration;
var
  A, B: TVirt;
  C, D: TPlain;
begin
  Make(['A', 'B', 'C', 'D']);
  A.I := Pool[0]; B.I := Pool[1]; C.I := Pool[2]; D.I := Pool[3];
  Drop;
end;

procedure ManagedFirst;
var
  M: TManaged;
  V: TVirt;
  P: TPlain;
begin
  M.Name := 'M';
  Make(['M.I', 'V', 'P']);
  M.I := Pool[0]; V.I := Pool[1]; P.I := Pool[2];
  Drop;
end;

procedure VirtFirst;
var
  V: TVirt;
  M: TManaged;
  P: TPlain;
begin
  M.Name := 'M';
  Make(['V', 'M.I', 'P']);
  V.I := Pool[0]; M.I := Pool[1]; P.I := Pool[2];
  Drop;
end;

procedure ManagedObjects;
var
  A: TPlain;
  VM: TVirtManaged;
  PM: TPlainManaged;
  V: TVirt;
  M: TManaged;
  B: TPlain;
begin
  VM.M.Name := 'VM.M';
  PM.M.Name := 'PM.M';
  M.Name := 'M';
  Make(['A', 'VM.M.I', 'VM.I', 'PM.M.I', 'V', 'M.I', 'B']);
  A.I := Pool[0]; VM.M.I := Pool[1]; VM.I := Pool[2]; PM.M.I := Pool[3]; V.I := Pool[4]; M.I := Pool[5]; B.I := Pool[6];
  Drop;
end;

procedure Nested;
var
  A: TPlain;
  B: TVirt;
  C: TPlain;

  procedure Inner;
  var
    X: TVirt;
    Y: TPlain;
  begin
    Make(['X', 'Y']);
    X.I := Pool[0]; Y.I := Pool[1];
    Drop;
  end;

begin
  Make(['A', 'B', 'C']);
  A.I := Pool[0]; B.I := Pool[1]; C.I := Pool[2];
  Drop;
  Inner;
  Writeln('  after Inner');
end;

procedure RaiseIn;
var
  A: TPlain;
  B: TVirt;
  C: TPlain;
begin
  Make(['A', 'B', 'C']);
  A.I := Pool[0]; B.I := Pool[1]; C.I := Pool[2];
  Drop;
  raise Exception.Create('raised');
end;

procedure Raising;
begin
  try
    RaiseIn;
  except
    on E: Exception do Writeln('  caught ', E.Message);
  end;
end;

procedure Run(const Name: string; P: TProc0);
begin
  Writeln(Name);
  P;
end;

var
  G1: TRec;
  G2: TVirt;
  G3: TPlain;
  G4: TVirt;
  G5: IInterface;

begin
  Run('RecRec', RecRec);
  Run('PlainPlain', PlainPlain);
  Run('VirtVirt', VirtVirt);
  Run('DerivedThenPlain', DerivedThenPlain);
  Run('VirtPlainWithoutConstructor', VirtPlainWithoutConstructor);
  Run('PlainVirt', PlainVirt);
  Run('VirtRec', VirtRec);
  Run('InterfacesBeside', InterfacesBeside);
  Run('FiveMixed', FiveMixed);
  Run('TableFromDescendant', TableFromDescendant);
  Run('RecordsHolding', RecordsHolding);
  Run('ArraysHolding', ArraysHolding);
  Run('OtherKinds', OtherKinds);
  Run('OneDeclaration', OneDeclaration);
  Run('ManagedFirst', ManagedFirst);
  Run('VirtFirst', VirtFirst);
  Run('ManagedObjects', ManagedObjects);
  Run('Nested', Nested);
  Run('Raising', Raising);
  Make(['G1', 'G2', 'G3', 'G4', 'G5']);
  G1.I := Pool[0]; G2.I := Pool[1]; G3.I := Pool[2]; G4.I := Pool[3]; G5 := Pool[4];
  Drop;
  Writeln('globals');
end.

(* Output:
RecRec
  release B
  release A
PlainPlain
  release B
  release A
VirtVirt
  release B
  release A
DerivedThenPlain
  release D.J
  release D.I
  release PL
VirtPlainWithoutConstructor
  release A
  release B
PlainVirt
  release B
  release A
VirtRec
  release A
  release B
InterfacesBeside
  release B
  release C
  release A
FiveMixed
  release D
  release B
  release E
  release C
  release A
TableFromDescendant
  release A
  release B
RecordsHolding
  release D
  release A
  release E
  release C
  release B
ArraysHolding
  release D0
  release D1
  release A0
  release A1
  release F
  release E0
  release C0
  release C1
  release B
OtherKinds
  release B
  release A
  release E
  release R
  release V
  release D
OneDeclaration
  release B
  release A
  release D
  release C
ManagedFirst
  release V
  finalize M
  release M.I
  release P
VirtFirst
  finalize M
  release M.I
  release V
  release P
ManagedObjects
  finalize M
  release M.I
  release V
  finalize PM.M
  release PM.M.I
  release VM.I
  finalize VM.M
  release VM.M.I
  release B
  release A
Nested
  release X
  release Y
  after Inner
  release B
  release C
  release A
Raising
  release B
  release C
  release A
  caught raised
globals
  release G1
  release G2
  release G3
  release G4
  release G5
*)
