program ArrayElementFieldsReleased;
{ The order in which a dynamic array's elements are released, as dcc64 37.0 releases them, which npas did not until
  TO-DO-PAS "Native Pascal: A Dynamic Array's Record Elements' Fields Released From the Last": the elements from the
  first, each element as a whole, a record's fields from the last (a nested record's too), a static array's elements
  from the first, when the array's last reference goes (nil assigned, a copy's last holder, the routine's end, an
  object's or a class's field freed) and for the elements SetLength drops; old-style objects, managed records and an open
  array's list of records too. Each value is made in a pool and given to its element, the pool cleared before the array
  goes, so that only the array holds it then. Written for these checks. }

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

  TRec2 = record
    I1, I2: IInterface;
  end;

  TOuter = record
    A: IInterface;
    R: TRec2;
    B: IInterface;
  end;

  TArr2 = array[0..1] of IInterface;

  TWithArr = record
    A: IInterface;
    S: TArr2;
    B: IInterface;
  end;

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

  TWithStr = record
    S: string;
    I1: IInterface;
    T: string;
    I2: IInterface;
  end;

  TRecs = array of TRec2;
  TOuters = array of TOuter;
  TWithArrs = array of TWithArr;
  TPlains = array of TPlain;
  TVirts = array of TVirt;
  TMans = array of TMan;
  TGrid = array of array[0..1] of TRec2;
  TNested = array of TRecs;
  TWithStrs = array of TWithStr;

  THolder = class
    E: TRecs;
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

procedure Records;
var
  D: TRecs;
begin
  SetLength(D, 2);
  Make(['0.1', '0.2', '1.1', '1.2']);
  D[0].I1 := Pool[0]; D[0].I2 := Pool[1]; D[1].I1 := Pool[2]; D[1].I2 := Pool[3];
  Drop;
  D := nil;
  Writeln('  nil');
end;

procedure Outers;
var
  D: TOuters;
begin
  SetLength(D, 2);
  Make(['0A', '0R1', '0R2', '0B', '1A', '1R1', '1R2', '1B']);
  D[0].A := Pool[0]; D[0].R.I1 := Pool[1]; D[0].R.I2 := Pool[2]; D[0].B := Pool[3];
  D[1].A := Pool[4]; D[1].R.I1 := Pool[5]; D[1].R.I2 := Pool[6]; D[1].B := Pool[7];
  Drop;
  D := nil;
  Writeln('  nil');
end;

procedure WithArrays;
var
  D: TWithArrs;
begin
  SetLength(D, 1);
  Make(['A', 'S0', 'S1', 'B']);
  D[0].A := Pool[0]; D[0].S[0] := Pool[1]; D[0].S[1] := Pool[2]; D[0].B := Pool[3];
  Drop;
  D := nil;
  Writeln('  nil');
end;

procedure WithStrings;
var
  D: TWithStrs;
begin
  SetLength(D, 1);
  Make(['I1', 'I2']);
  D[0].S := 'x'; D[0].I1 := Pool[0]; D[0].T := 'y'; D[0].I2 := Pool[1];
  Drop;
  D := nil;
  Writeln('  nil');
end;

procedure Objects;
var
  P: TPlains;
  V: TVirts;
begin
  SetLength(P, 2);
  SetLength(V, 1);
  Make(['P0.I', 'P0.J', 'P1.I', 'P1.J', 'V0.I', 'V0.J']);
  P[0].I := Pool[0]; P[0].J := Pool[1]; P[1].I := Pool[2]; P[1].J := Pool[3]; V[0].I := Pool[4]; V[0].J := Pool[5];
  Drop;
  P := nil;
  Writeln('  P nil');
  V := nil;
  Writeln('  V nil');
end;

procedure Managed;
var
  D: TMans;
begin
  SetLength(D, 2);
  Make(['0.I', '1.I']);
  D[0].N := 'M0'; D[0].I := Pool[0]; D[1].N := 'M1'; D[1].I := Pool[1];
  Drop;
  D := nil;
  Writeln('  nil');
end;

procedure Grid;
var
  D: TGrid;
begin
  SetLength(D, 1);
  Make(['0.1', '0.2', '1.1', '1.2']);
  D[0][0].I1 := Pool[0]; D[0][0].I2 := Pool[1]; D[0][1].I1 := Pool[2]; D[0][1].I2 := Pool[3];
  Drop;
  D := nil;
  Writeln('  nil');
end;

procedure NestedArrays;
var
  D: TNested;
begin
  SetLength(D, 2);
  SetLength(D[0], 1);
  SetLength(D[1], 1);
  Make(['0.1', '0.2', '1.1', '1.2']);
  D[0][0].I1 := Pool[0]; D[0][0].I2 := Pool[1]; D[1][0].I1 := Pool[2]; D[1][0].I2 := Pool[3];
  Drop;
  D := nil;
  Writeln('  nil');
end;

procedure Shrink;
var
  D: TRecs;
begin
  SetLength(D, 3);
  Make(['0.1', '0.2', '1.1', '1.2', '2.1', '2.2']);
  D[0].I1 := Pool[0]; D[0].I2 := Pool[1]; D[1].I1 := Pool[2]; D[1].I2 := Pool[3]; D[2].I1 := Pool[4]; D[2].I2 := Pool[5];
  Drop;
  SetLength(D, 1);
  Writeln('  shrunk');
end;

procedure Shared;
var
  D, E: TRecs;
begin
  SetLength(D, 2);
  Make(['0.1', '0.2', '1.1', '1.2']);
  D[0].I1 := Pool[0]; D[0].I2 := Pool[1]; D[1].I1 := Pool[2]; D[1].I2 := Pool[3];
  Drop;
  E := Copy(D);
  D := nil;
  Writeln('  D nil');
  E := nil;
  Writeln('  E nil');
end;

procedure InClass;
var
  O: THolder;
begin
  O := THolder.Create;
  SetLength(O.E, 2);
  Make(['0.1', '0.2', '1.1', '1.2']);
  O.E[0].I1 := Pool[0]; O.E[0].I2 := Pool[1]; O.E[1].I1 := Pool[2]; O.E[1].I2 := Pool[3];
  Drop;
  O.Free;
  Writeln('  freed');
end;

procedure Show(const A: array of TRec2);
begin
  Writeln('  ', Length(A), ' given');
end;

procedure OpenList;
var
  R, S: TRec2;
begin
  Make(['R1', 'R2', 'S1', 'S2']);
  R.I1 := Pool[0]; R.I2 := Pool[1]; S.I1 := Pool[2]; S.I2 := Pool[3];
  Drop;
  Show([R, S]);
  R := Default(TRec2);
  S := Default(TRec2);
  Writeln('  cleared');
end;

procedure AtTheEnd;
var
  D: TRecs;
begin
  SetLength(D, 2);
  Make(['0.1', '0.2', '1.1', '1.2']);
  D[0].I1 := Pool[0]; D[0].I2 := Pool[1]; D[1].I1 := Pool[2]; D[1].I2 := Pool[3];
  Drop;
end;

begin
  Run('Records', Records);
  Run('Outers', Outers);
  Run('WithArrays', WithArrays);
  Run('WithStrings', WithStrings);
  Run('Objects', Objects);
  Run('Managed', Managed);
  Run('Grid', Grid);
  Run('NestedArrays', NestedArrays);
  Run('Shrink', Shrink);
  Run('Shared', Shared);
  Run('InClass', InClass);
  Run('OpenList', OpenList);
  Run('AtTheEnd', AtTheEnd);
end.

(* Output:
Records
  release 0.2
  release 0.1
  release 1.2
  release 1.1
  nil
Outers
  release 0B
  release 0R2
  release 0R1
  release 0A
  release 1B
  release 1R2
  release 1R1
  release 1A
  nil
WithArrays
  release B
  release S0
  release S1
  release A
  nil
WithStrings
  release I2
  release I1
  nil
Objects
  release P0.J
  release P0.I
  release P1.J
  release P1.I
  P nil
  release V0.J
  release V0.I
  V nil
Managed
  finalize M0
  release 0.I
  finalize M1
  release 1.I
  nil
Grid
  release 0.2
  release 0.1
  release 1.2
  release 1.1
  nil
NestedArrays
  release 0.2
  release 0.1
  release 1.2
  release 1.1
  nil
Shrink
  release 1.2
  release 1.1
  release 2.2
  release 2.1
  shrunk
  release 0.2
  release 0.1
Shared
  D nil
  release 0.2
  release 0.1
  release 1.2
  release 1.1
  E nil
InClass
  release 0.2
  release 0.1
  release 1.2
  release 1.1
  freed
OpenList
  2 given
  release R2
  release R1
  release S2
  release S1
  cleared
AtTheEnd
  release 0.2
  release 0.1
  release 1.2
  release 1.1
*)
