program AbsoluteOverFields;

{$APPTYPE CONSOLE}

{ Variables declared absolute over a part of a variable that starts where the variable starts, the storage seen as their
  own types, as dcc64 37.0 overlays them (TO-DO-PAS "Native Pascal: absolute Over a Record Variable's Field, as dcc64"): a
  record's first field, by a Word, an Integer, a Byte and an Int64, a nested record and its first field, a typed constant's,
  a packed record's, a variant part's, an old-style object's, another unit's variable's through its unit's name, in
  parentheses; a property that reads a first field; an array's first element, its first field, of an array from 1, of an
  enumeration's index, of two dimensions written either way, by a constant's index and a constant expression's, a short
  string's length; locals over a value, var, const and out parameter's first field, over Result's, over a record method's
  Self's, over a local's, a nested routine's over its outer routine's, one an anonymous method captures, one over an
  absolute variable's field; writes through either name. The output is dcc64's. }

uses
  System.SysUtils, AbsoluteOverFieldsUnit;

type
  TRec = record A, B: Word; end;
  TOuter = record R: TRec; C: Integer; end;
  TPacked = packed record P: Byte; Q: Word; end;
  TVariant = record
    case Integer of
      0: (I: Integer);
      1: (W: Word; W2: Word);
  end;
  TOldObject = object F: Integer; G: Integer; end;
  TWithMethod = record
    A, B: Word;
    procedure Show;
  end;
  TReadsField = record
    FA: Word;
    FB: Word;
    property A: Word read FA;
  end;
  TColor = (Red, Green);
  TProc = reference to procedure;

const
  CR: TRec = (A: 1; B: 2);
  First = 0;

var
  R: TRec;
  X: Word absolute R.A;
  Y: Integer absolute R.A;
  BB: Byte absolute R.A;
  O: TOuter;
  Z: Integer absolute O.R;
  W: Word absolute O.R.A;
  Z64: Int64 absolute O.R.A;
  CX: Word absolute CR.A;
  PK: TPacked;
  PX: Byte absolute PK.P;
  V: TVariant;
  VW: Word absolute V.W;
  VI: Integer absolute V.I;
  OB: TOldObject;
  OX: Integer absolute OB.F;
  UX: Word absolute AbsoluteOverFieldsUnit.UR.A;
  PR: Word absolute (R.A);
  PO: Word absolute (O.R).A;
  RF: TReadsField;
  RA: Word absolute RF.A;
  RFA: Word absolute RF.FA;
  AR: array[0..1] of TRec;
  A1: array[1..2] of TRec;
  AM: array[0..1, 0..1] of Word;
  AE: array[TColor] of Word;
  SS: ShortString;
  E0: Integer absolute AR[0];
  E0A: Word absolute AR[0].A;
  E1A: Word absolute A1[1].A;
  M00: Word absolute AM[0, 0];
  M00B: Word absolute AM[0][0];
  ER: Word absolute AE[Red];
  EC: Word absolute AR[First].A;
  EX: Word absolute AR[1 - 1].A;
  EP: Word absolute (AR[0]).A;
  SL: Byte absolute SS[0];

procedure TWithMethod.Show;
var
  SX: Word absolute Self.A;
begin
  WriteLn('Self.A ', SX);
  SX := 77;
end;

procedure Params(VP: TRec; var RP: TRec; const CP: TRec; out OP: TRec);
var
  X1: Word absolute VP.A;
  X2: Word absolute RP.A;
  X3: Word absolute CP.A;
  X4: Word absolute OP.A;
begin
  WriteLn('params ', X1, ' ', X2, ' ', X3);
  X1 := 11;
  X2 := 12;
  X4 := 14;
  WriteLn('VP.A ', VP.A, ' RP.A ', RP.A, ' OP.A ', OP.A);
end;

function Res: TRec;
var
  RX: Word absolute Result.A;
begin
  RX := 99;
  Result.B := 98;
end;

procedure Locals;
var
  LR: TRec;
  LX: Word absolute LR.A;
  LO: TOuter;
  LY: Integer absolute LO.R;
  LI: Int64;
  LV: TRec absolute LI;
  LW: Word absolute LV.A;

  procedure Nested;
  var
    NX: Word absolute LR.A;
  begin
    WriteLn('nested ', NX);
    NX := 8;
  end;

var
  Proc: TProc;
begin
  LR.A := 5;
  LR.B := 6;
  WriteLn('LX ', LX);
  LX := 7;
  WriteLn('LR.A ', LR.A);
  LO.R.A := 1;
  LO.R.B := 1;
  WriteLn('LY ', LY);
  Nested;
  WriteLn('LR.A ', LR.A);
  Proc := procedure
    begin
      WriteLn('captured ', LX);
      LX := 9;
    end;
  Proc;
  WriteLn('LR.A ', LR.A);
  LI := $0001000200030004;
  WriteLn('LW ', LW);
  LW := 10;
  WriteLn('LI ', IntToHex(LI, 16));
end;

var
  M: TWithMethod;
  R2, R3, R4: TRec;
begin
  try
    R.A := $1234;
    R.B := $5678;
    WriteLn('X ', IntToHex(X, 4), ' Y ', IntToHex(Y, 8), ' BB ', IntToHex(BB, 2));
    X := $ABCD;
    WriteLn('R.A ', IntToHex(R.A, 4));
    Y := $11223344;
    WriteLn('R.A ', IntToHex(R.A, 4), ' R.B ', IntToHex(R.B, 4));
    O.R.A := 1;
    O.R.B := 2;
    O.C := 3;
    WriteLn('Z ', IntToHex(Z, 8), ' W ', W, ' Z64 ', IntToHex(Z64, 16));
    W := 9;
    WriteLn('O.R.A ', O.R.A);
    WriteLn('CX ', CX);
    PK.P := 3;
    WriteLn('PX ', PX);
    V.I := $00050006;
    WriteLn('VW ', VW, ' VI ', IntToHex(VI, 8));
    OB.F := 42;
    WriteLn('OX ', OX);
    AbsoluteOverFieldsUnit.UR.A := 66;
    WriteLn('UX ', UX);
    WriteLn('PR ', IntToHex(PR, 4), ' PO ', PO);
    RF.FA := 21;
    WriteLn('RA ', RA, ' RFA ', RFA);
    RFA := 22;
    WriteLn('RF.A ', RF.A);
    AR[0].A := 1;
    AR[0].B := 1;
    AR[1].A := 5;
    WriteLn('E0 ', E0, ' E0A ', E0A, ' EC ', EC, ' EX ', EX, ' EP ', EP);
    E0A := 2;
    WriteLn('AR[0].A ', AR[0].A, ' AR[1].A ', AR[1].A);
    A1[1].A := 31;
    A1[2].A := 32;
    WriteLn('E1A ', E1A);
    AM[0, 0] := 40;
    AM[0, 1] := 41;
    WriteLn('M00 ', M00, ' M00B ', M00B);
    M00B := 42;
    WriteLn('AM[0, 0] ', AM[0, 0]);
    AE[Red] := 50;
    AE[Green] := 51;
    WriteLn('ER ', ER);
    SS := 'abc';
    WriteLn('SL ', SL);
    SL := 2;
    WriteLn('SS ', SS);
    M.A := 33;
    M.Show;
    WriteLn('M.A ', M.A);
    R2.A := 1;
    R3.A := 2;
    R4.A := 3;
    Params(R2, R3, R4, R4);
    WriteLn('R2.A ', R2.A, ' R3.A ', R3.A, ' R4.A ', R4.A);
    R2 := Res;
    WriteLn('Res ', R2.A, ' ', R2.B);
    Locals;
  except
    on E: Exception do WriteLn('Exception ', E.Message);
  end;
end.

(* Output:
X 1234 Y 56781234 BB 34
R.A ABCD
R.A 3344 R.B 1122
Z 00020001 W 1 Z64 0000000300020001
O.R.A 9
CX 1
PX 3
VW 6 VI 00050006
OX 42
UX 66
PR 3344 PO 9
RA 21 RFA 21
RF.A 22
E0 65537 E0A 1 EC 1 EX 1 EP 1
AR[0].A 2 AR[1].A 5
E1A 31
M00 40 M00B 40
AM[0, 0] 42
ER 50
SL 3
SS ab
Self.A 33
M.A 77
params 1 2 3
VP.A 11 RP.A 12 OP.A 14
R2.A 1 R3.A 12 R4.A 14
Res 99 98
LX 5
LR.A 7
LY 65537
nested 7
LR.A 8
captured 8
LR.A 9
LW 4
LI 000100020003000A
*)

(* Libraries: AbsoluteOverFieldsUnit *)
