program DeprecatedTypeNames;

{$APPTYPE CONSOLE}

// Types' names warning of their types' hints, as dcc64 37.0 warns of them (TO-DO-PAS "Native Pascal: W1000 for a
// Deprecated Symbol"): in a declaration twice (a variable's, a field's, a parameter's, a result's, a typed constant's, an
// alias's, an array's element's, an ancestor's, a procedural type's parameter's, a local variable's, a method
// implementation's heading's), a generic type's (named TG`1) and one named with its unit's name in front once; a pointer's
// target and a class reference's class in a type section once where it is read and once more at the section's end, one
// named with its unit's name in front once; in the statements once (a typecast, SizeOf, is, Create, an inline variable's
// and constant's type), one named with its unit's name in front never; an exception handler's class twice. None within
// the type's own declaration, nor in its methods' bodies; none for an alias's uses (its own hints are its uses'), nor for
// a type declared in a type. dcc64's lines. Written for these checks.

uses
  DeprecatedTypeUnit;

type
  TOld = Integer deprecated;
  TOldC = class
    FSelf: TOldC;
    F: TOld;
    procedure M(X: TOld);
    class function Make: TOldC;
  end deprecated;
  TAlias = TOld;
  TArr = array of TOld;
  TPtr = ^TOld;
  TCR = class of TOldC;
  TDesc = class(TOldC)
  end;
  TRecT = record
    F: TOld;
  end;
  TP = procedure(X: TOld);
  T2 = TOld deprecated;
  TQuiet = TOldC;
  TG<T> = class
  end deprecated;
  TG2<T> = class
  end;
  TQ = DeprecatedTypeUnit.TOldU;
  TQP = ^DeprecatedTypeUnit.TOldU;
  TOuter = class
  public
    type TInner = class
    end deprecated;
    procedure Run;
  end;

var
  A: TOld;
  B, C: TOld;
  A1: array[0..1] of TOld;
  P1: ^TOld;
  R1: record F: TOld; end;
  Q: TQuiet;
  GI: TG<Integer>;
  GL: TG2<TOld>;
  U: DeprecatedTypeUnit.TOldU;
  UC: DeprecatedTypeUnit.TOldUC;
  N: TOuter.TInner;
  V2: TOld deprecated;
  V3: TOld platform;

procedure TOldC.M(X: TOld);
var
  L: TOldC;
begin
  L := Self;
  FSelf := L;
end;

class function TOldC.Make: TOldC;
begin
  Result := nil;
end;

procedure TOuter.Run;
var
  L: TInner;
begin
  L := nil;
  if L = nil then
    WriteLn;
end;

procedure Q1(X: TOld);
begin
end;

function Q2: TOld;
begin
  Result := 0;
end;

const
  KT: TOld = 1;

var
  O: TObject;
  I: Integer;
begin
  A := 1;
  B := 2;
  C := 3;
  I := TOld(5);
  I := I + SizeOf(TOld) + SizeOf(DeprecatedTypeUnit.TOldU);
  O := TOldC.Create;
  if O is TOldC then
    I := 1;
  if O is DeprecatedTypeUnit.TOldUC then
    I := 2;
  var L: TOld := 2;
  const LK: TOld = 3;
  I := L + LK + A + B + C + I;
  Q1(1);
  I := I + Q2;
  try
    I := DeprecatedTypeUnit.TOldU(I);
  except
    on TOldC do
      I := 0;
    on E: TOldC do
      I := 1;
  end;
  WriteLn(I);
end.
