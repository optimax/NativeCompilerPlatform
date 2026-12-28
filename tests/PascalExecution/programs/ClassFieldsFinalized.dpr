program ClassFieldsFinalized;
{ The order in which a class instance's fields are finalized when it is freed, as dcc64 37.0 finalizes them, which npas
  did not until TO-DO-PAS "Native Pascal: A Class Instance's Fields Finalized From the Last": after its destructors, its
  fields from the last, its own before its ancestors', each as a whole: a record's fields from the last (a nested
  record's too), a static array's elements from the first, a managed record's Finalize first, an old-style object's
  fields from the last; by Free, Destroy, FreeAndNil and by an interface's last reference. A frame that keeps an
  anonymous method's captured variables releases them in their order still. Each value is made in a pool and given to
  its field, the pool cleared before the object is freed, so that only the object holds it then. Written for these
  checks. }

{$APPTYPE CONSOLE}

uses
  SysUtils, Variants;

type
  TProc0 = procedure;
  TRef = reference to procedure;

  TNoisy = class(TInterfacedObject)
    FName: string;
    constructor Create(const AName: string);
    destructor Destroy; override;
  end;

  TRec2 = record
    I1, I2: IInterface;
  end;

  TOuter = record
    A: IInterface;
    R: TRec2;
    B: IInterface;
  end;

  TArr2 = array[0..1] of IInterface;

  TPlain = object
    I: IInterface;
    J: IInterface;
  end;

  TVirt = object
    I: IInterface;
    J: IInterface;
    procedure V; virtual;
  end;

  TMan = record
    N: string;
    I: IInterface;
    class operator Initialize(out R: TMan);
    class operator Finalize(var R: TMan);
  end;

  TThree = class
    I1, I2, I3: IInterface;
  end;

  TBase = class
    B1, B2: IInterface;
    destructor Destroy; override;
  end;

  TDer = class(TBase)
    D1, D2: IInterface;
    destructor Destroy; override;
  end;

  TKinds = class
    I: IInterface;
    R: TRec2;
    S: TArr2;
    V: Variant;
    D: array of IInterface;
    E: array of TRec2;
    T: string;
    O: TOuter;
    J: IInterface;
  end;

  TWithMan = class
    I1: IInterface;
    M: TMan;
    I2: IInterface;
  end;

  TWithObjects = class
    I1: IInterface;
    O: TVirt;
    P: TPlain;
    I2: IInterface;
  end;

  TCounted = class(TInterfacedObject)
    I1, I2: IInterface;
    destructor Destroy; override;
  end;

var
  Pool: array[0..15] of IInterface;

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

procedure TVirt.V;
begin
end;

class operator TMan.Initialize(out R: TMan);
begin
  R.N := '';
end;

class operator TMan.Finalize(var R: TMan);
begin
  if R.N <> '' then Writeln('  finalize ', R.N);
end;

destructor TBase.Destroy;
begin
  Writeln('  TBase.Destroy');
  inherited;
end;

destructor TDer.Destroy;
begin
  Writeln('  TDer.Destroy');
  inherited;
end;

destructor TCounted.Destroy;
begin
  Writeln('  TCounted.Destroy');
  inherited;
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

procedure Run(const Name: string; P: TProc0);
begin
  Writeln(Name);
  P;
end;

procedure Three;
var
  O: TThree;
begin
  O := TThree.Create;
  Make(['I1', 'I2', 'I3']);
  O.I1 := Pool[0]; O.I2 := Pool[1]; O.I3 := Pool[2];
  Drop;
  O.Free;
  Writeln('  freed');
end;

procedure Hierarchy;
var
  O: TDer;
begin
  O := TDer.Create;
  Make(['B1', 'B2', 'D1', 'D2']);
  O.B1 := Pool[0]; O.B2 := Pool[1]; O.D1 := Pool[2]; O.D2 := Pool[3];
  Drop;
  O.Free;
  Writeln('  freed');
end;

procedure Kinds;
var
  O: TKinds;
begin
  O := TKinds.Create;
  Make(['I', 'R1', 'R2', 'S0', 'S1', 'V', 'D0', 'E0', 'OA', 'OR1', 'OR2', 'OB', 'J']);
  O.I := Pool[0]; O.R.I1 := Pool[1]; O.R.I2 := Pool[2]; O.S[0] := Pool[3]; O.S[1] := Pool[4]; O.V := Pool[5];
  SetLength(O.D, 1); O.D[0] := Pool[6]; SetLength(O.E, 1); O.E[0].I1 := Pool[7];
  O.T := 'x';
  O.O.A := Pool[8]; O.O.R.I1 := Pool[9]; O.O.R.I2 := Pool[10]; O.O.B := Pool[11];
  O.J := Pool[12];
  Drop;
  O.Free;
  Writeln('  freed');
end;

procedure WithManaged;
var
  O: TWithMan;
begin
  O := TWithMan.Create;
  Make(['I1', 'M.I', 'I2']);
  O.I1 := Pool[0]; O.M.N := 'M'; O.M.I := Pool[1]; O.I2 := Pool[2];
  Drop;
  O.Free;
  Writeln('  freed');
end;

procedure WithObjects;
var
  O: TWithObjects;
begin
  O := TWithObjects.Create;
  Make(['I1', 'O.I', 'O.J', 'P.I', 'P.J', 'I2']);
  O.I1 := Pool[0]; O.O.I := Pool[1]; O.O.J := Pool[2]; O.P.I := Pool[3]; O.P.J := Pool[4]; O.I2 := Pool[5];
  Drop;
  O.Free;
  Writeln('  freed');
end;

procedure Counted;
var
  I: IInterface;
  O: TCounted;
begin
  O := TCounted.Create;
  I := O;
  Make(['I1', 'I2']);
  O.I1 := Pool[0]; O.I2 := Pool[1];
  Drop;
  I := nil;
  Writeln('  released');
end;

procedure FreedAndNil;
var
  O: TThree;
begin
  O := TThree.Create;
  Make(['I1', 'I2', 'I3']);
  O.I1 := Pool[0]; O.I2 := Pool[1]; O.I3 := Pool[2];
  Drop;
  FreeAndNil(O);
  Writeln('  freed');
end;

procedure Destroyed;
var
  O: TDer;
begin
  O := TDer.Create;
  Make(['B1', 'B2', 'D1', 'D2']);
  O.B1 := Pool[0]; O.B2 := Pool[1]; O.D1 := Pool[2]; O.D2 := Pool[3];
  Drop;
  O.Destroy;
  Writeln('  destroyed');
end;

procedure Frame;
var
  L1, L2, L3: IInterface;
  P: TRef;
begin
  Make(['L1', 'L2', 'L3']);
  L1 := Pool[0]; L2 := Pool[1]; L3 := Pool[2];
  Drop;
  P := procedure begin if (L1 = nil) or (L2 = nil) or (L3 = nil) then Writeln('nil'); end;
  P;
end;

begin
  Run('Three', Three);
  Run('Hierarchy', Hierarchy);
  Run('Kinds', Kinds);
  Run('WithManaged', WithManaged);
  Run('WithObjects', WithObjects);
  Run('Counted', Counted);
  Run('FreedAndNil', FreedAndNil);
  Run('Destroyed', Destroyed);
  Run('Frame', Frame);
end.

(* Output:
Three
  release I3
  release I2
  release I1
  freed
Hierarchy
  TDer.Destroy
  TBase.Destroy
  release D2
  release D1
  release B2
  release B1
  freed
Kinds
  release J
  release OB
  release OR2
  release OR1
  release OA
  release E0
  release D0
  release V
  release S0
  release S1
  release R2
  release R1
  release I
  freed
WithManaged
  release I2
  finalize M
  release M.I
  release I1
  freed
WithObjects
  release I2
  release P.J
  release P.I
  release O.J
  release O.I
  release I1
  freed
Counted
  TCounted.Destroy
  release I2
  release I1
  released
FreedAndNil
  release I3
  release I2
  release I1
  freed
Destroyed
  TDer.Destroy
  TBase.Destroy
  release D2
  release D1
  release B2
  release B1
  destroyed
Frame
  release L1
  release L2
  release L3
*)
