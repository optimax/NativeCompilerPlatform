program VariantReferenceOperators;

// A variant beside a reference to a routine that no name reads (a pointer's target, a function's result, a typecast's,
// a field, a reference to a procedure or to a function of parameters), as dcc64 37.0 compiles it (TO-DO-PAS "Native
// Pascal: A Variant Compared With a Reference-to Value"): the reference as a variant, a varUnknown, whose comparisons and
// operations raise EVariantInvalidOpError whatever the other variant holds, Empty and Null too; two variants of
// interfaces compared raise it too, VarSameValue and VarCompareValue but beside Null or Empty. An IInterface beside such
// a reference compares the reference's own interface.

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Variants;

type
  TRI = reference to function: Integer;
  PRI = ^TRI;
  TRP = reference to procedure;
  PRP = ^TRP;
  TRS = reference to function(X: Integer): string;
  PRS = ^TRS;
  TRec = record R: TRI; end;
  TNote = class(TInterfacedObject)
    FName: string;
    constructor Create(const AName: string);
    destructor Destroy; override;
  end;

constructor TNote.Create(const AName: string);
begin
  inherited Create;
  FName := AName;
end;

destructor TNote.Destroy;
begin
  WriteLn(FName, ' freed');
  inherited;
end;

function GetRI: TRI;
begin
  Result := function: Integer begin Result := 7; end;
end;

function Noted(const Name: string): TRI;
var
  Note: IInterface;
begin
  Note := TNote.Create(Name);
  Result := function: Integer begin if Note <> nil then Result := 1 else Result := 0; end;
end;

procedure Show(const Name: string; B: Boolean);
begin
  WriteLn(Name, ': ', B);
end;

procedure Failed(const Name: string; E: Exception);
begin
  WriteLn(Name, ': ', E.ClassName, ': ', E.Message);
end;

procedure Operators(const Kind: string; const V: Variant);
var
  R: TRI;
  PR: PRI;
  RP: TRP;
  PP: PRP;
  RS: TRS;
  PS: PRS;
  Rec: TRec;
  P: Pointer;
  O: OleVariant;
  W: Variant;
  B: Boolean;
begin
  WriteLn('-- ', Kind);
  R := GetRI();
  PR := @R;
  RP := procedure begin end;
  PP := @RP;
  RS := function(X: Integer): string begin Result := ''; end;
  PS := @RS;
  Rec.R := R;
  P := nil;
  O := V;
  try B := V = PR^; Show('V = PR^', B); except on E: Exception do Failed('V = PR^', E); end;
  try B := PR^ = V; Show('PR^ = V', B); except on E: Exception do Failed('PR^ = V', E); end;
  try B := V <> PR^; Show('V <> PR^', B); except on E: Exception do Failed('V <> PR^', E); end;
  try B := V < PR^; Show('V < PR^', B); except on E: Exception do Failed('V < PR^', E); end;
  try B := V >= GetRI(); Show('V >= GetRI()', B); except on E: Exception do Failed('V >= GetRI()', E); end;
  try B := V = GetRI; Show('V = GetRI', B); except on E: Exception do Failed('V = GetRI', E); end;
  try B := O = PR^; Show('O = PR^', B); except on E: Exception do Failed('O = PR^', E); end;
  try B := V = Rec.R; Show('V = Rec.R', B); except on E: Exception do Failed('V = Rec.R', E); end;
  try B := V = TRI(P); Show('V = TRI(P)', B); except on E: Exception do Failed('V = TRI(P)', E); end;
  try B := V = PP^; Show('V = PP^', B); except on E: Exception do Failed('V = PP^', E); end;
  try B := V = PS^; Show('V = PS^', B); except on E: Exception do Failed('V = PS^', E); end;
  try W := V + PR^; WriteLn('V + PR^: ', VarTypeAsText(VarType(W))); except on E: Exception do Failed('V + PR^', E); end;
  try W := PR^ * V; WriteLn('PR^ * V: ', VarTypeAsText(VarType(W))); except on E: Exception do Failed('PR^ * V', E); end;
  try W := V and PR^; WriteLn('V and PR^: ', VarTypeAsText(VarType(W))); except on E: Exception do Failed('V and PR^', E); end;
  try W := V div PR^; WriteLn('V div PR^: ', VarTypeAsText(VarType(W))); except on E: Exception do Failed('V div PR^', E); end;
  try W := V + GetRI; WriteLn('V + GetRI: ', VarTypeAsText(VarType(W))); except on E: Exception do Failed('V + GetRI', E); end;
end;

procedure Values(const Name: string; const A, B: Variant);
var
  Same: Boolean;
  Compared: TVariantRelationship;
begin
  try Same := A = B; Show(Name + ' =', Same); except on E: Exception do Failed(Name + ' =', E); end;
  try Same := VarSameValue(A, B); Show(Name + ' VarSameValue', Same); except on E: Exception do Failed(Name + ' VarSameValue', E); end;
  try Compared := VarCompareValue(A, B); WriteLn(Name, ' VarCompareValue: ', Ord(Compared)); except on E: Exception do Failed(Name + ' VarCompareValue', E); end;
end;

procedure Interfaces;
var
  R, R2: TRI;
  PR, PR2: PRI;
  I, Other: IInterface;
  U: IUnknown;
begin
  R := GetRI();
  PR := @R;
  R2 := GetRI();
  PR2 := @R2;
  I := PR^;
  U := PR^;
  Other := TInterfacedObject.Create;
  Show('I = PR^', I = PR^);
  Show('PR^ = I', PR^ = I);
  Show('I <> PR^', I <> PR^);
  Show('I = PR2^', I = PR2^);
  Show('U = PR^', U = PR^);
  Show('Other = PR^', Other = PR^);
  Show('I = GetRI()', I = GetRI());
  Show('GetRI() <> I', GetRI() <> I);
  R := nil;
  Show('I = a nil reference', I = PR^);
  I := nil;
  Show('nil = a nil reference', I = PR^);
end;

procedure Lifetimes;
var
  V: Variant;
  B: Boolean;
begin
  V := 1;
  try B := V = Noted('x'); Show('V = Noted', B); except on E: Exception do Failed('V = Noted', E); end;
  WriteLn('end of Lifetimes');
end;

procedure Held;
var
  V: Variant;
  B: Boolean;
  R: TRI;
  PR: PRI;
  I: IInterface;
begin
  V := 1;
  R := Noted('y');
  PR := @R;
  Show('nil = PR^', I = PR^);
  try B := V = PR^; Show('V = PR^', B); except on E: Exception do Failed('V = PR^', E); end;
  R := nil;
  WriteLn('R cleared');
  WriteLn('end of Held');
end;

var
  R: TRI;
  PR: PRI;
  V, W, X, NilU: Variant;
  I: IInterface;
begin
  Operators('Empty', Unassigned);
  Operators('Null', Null);
  Operators('Integer', 5);
  Operators('string', 'a');
  R := GetRI();
  PR := @R;
  V := PR^;
  Operators('the reference', V);
  W := V;
  I := TInterfacedObject.Create;
  X := I;
  I := nil;
  NilU := I;
  Values('same', V, W);
  Values('other', V, X);
  Values('nil nil', NilU, NilU);
  Values('unknown empty', V, Unassigned);
  Values('empty unknown', Unassigned, V);
  Values('unknown null', V, Null);
  Values('null unknown', Null, V);
  Values('unknown int', V, 1);
  Values('nil empty', NilU, Unassigned);
  Values('empty empty', Unassigned, Unassigned);
  Values('null null', Null, Null);
  Values('null empty', Null, Unassigned);
  Interfaces;
  Lifetimes;
  Held;
  WriteLn('end');
end.

(* Output:
-- Empty
V = PR^: EVariantInvalidOpError: Invalid variant operation
PR^ = V: EVariantInvalidOpError: Invalid variant operation
V <> PR^: EVariantInvalidOpError: Invalid variant operation
V < PR^: EVariantInvalidOpError: Invalid variant operation
V >= GetRI(): EVariantInvalidOpError: Invalid variant operation
V = GetRI: EVariantInvalidOpError: Invalid variant operation
O = PR^: EVariantInvalidOpError: Invalid variant operation
V = Rec.R: EVariantInvalidOpError: Invalid variant operation
V = TRI(P): EVariantInvalidOpError: Invalid variant operation
V = PP^: EVariantInvalidOpError: Invalid variant operation
V = PS^: EVariantInvalidOpError: Invalid variant operation
V + PR^: EVariantInvalidOpError: Invalid variant operation
PR^ * V: EVariantInvalidOpError: Invalid variant operation
V and PR^: EVariantInvalidOpError: Invalid variant operation
V div PR^: EVariantInvalidOpError: Invalid variant operation
V + GetRI: EVariantInvalidOpError: Invalid variant operation
-- Null
V = PR^: EVariantInvalidOpError: Invalid variant operation
PR^ = V: EVariantInvalidOpError: Invalid variant operation
V <> PR^: EVariantInvalidOpError: Invalid variant operation
V < PR^: EVariantInvalidOpError: Invalid variant operation
V >= GetRI(): EVariantInvalidOpError: Invalid variant operation
V = GetRI: EVariantInvalidOpError: Invalid variant operation
O = PR^: EVariantInvalidOpError: Invalid variant operation
V = Rec.R: EVariantInvalidOpError: Invalid variant operation
V = TRI(P): EVariantInvalidOpError: Invalid variant operation
V = PP^: EVariantInvalidOpError: Invalid variant operation
V = PS^: EVariantInvalidOpError: Invalid variant operation
V + PR^: EVariantInvalidOpError: Invalid variant operation
PR^ * V: EVariantInvalidOpError: Invalid variant operation
V and PR^: EVariantInvalidOpError: Invalid variant operation
V div PR^: EVariantInvalidOpError: Invalid variant operation
V + GetRI: EVariantInvalidOpError: Invalid variant operation
-- Integer
V = PR^: EVariantInvalidOpError: Invalid variant operation
PR^ = V: EVariantInvalidOpError: Invalid variant operation
V <> PR^: EVariantInvalidOpError: Invalid variant operation
V < PR^: EVariantInvalidOpError: Invalid variant operation
V >= GetRI(): EVariantInvalidOpError: Invalid variant operation
V = GetRI: EVariantInvalidOpError: Invalid variant operation
O = PR^: EVariantInvalidOpError: Invalid variant operation
V = Rec.R: EVariantInvalidOpError: Invalid variant operation
V = TRI(P): EVariantInvalidOpError: Invalid variant operation
V = PP^: EVariantInvalidOpError: Invalid variant operation
V = PS^: EVariantInvalidOpError: Invalid variant operation
V + PR^: EVariantInvalidOpError: Invalid variant operation
PR^ * V: EVariantInvalidOpError: Invalid variant operation
V and PR^: EVariantInvalidOpError: Invalid variant operation
V div PR^: EVariantInvalidOpError: Invalid variant operation
V + GetRI: EVariantInvalidOpError: Invalid variant operation
-- string
V = PR^: EVariantInvalidOpError: Invalid variant operation
PR^ = V: EVariantInvalidOpError: Invalid variant operation
V <> PR^: EVariantInvalidOpError: Invalid variant operation
V < PR^: EVariantInvalidOpError: Invalid variant operation
V >= GetRI(): EVariantInvalidOpError: Invalid variant operation
V = GetRI: EVariantInvalidOpError: Invalid variant operation
O = PR^: EVariantInvalidOpError: Invalid variant operation
V = Rec.R: EVariantInvalidOpError: Invalid variant operation
V = TRI(P): EVariantInvalidOpError: Invalid variant operation
V = PP^: EVariantInvalidOpError: Invalid variant operation
V = PS^: EVariantInvalidOpError: Invalid variant operation
V + PR^: EVariantInvalidOpError: Invalid variant operation
PR^ * V: EVariantInvalidOpError: Invalid variant operation
V and PR^: EVariantInvalidOpError: Invalid variant operation
V div PR^: EVariantInvalidOpError: Invalid variant operation
V + GetRI: EVariantInvalidOpError: Invalid variant operation
-- the reference
V = PR^: EVariantInvalidOpError: Invalid variant operation
PR^ = V: EVariantInvalidOpError: Invalid variant operation
V <> PR^: EVariantInvalidOpError: Invalid variant operation
V < PR^: EVariantInvalidOpError: Invalid variant operation
V >= GetRI(): EVariantInvalidOpError: Invalid variant operation
V = GetRI: EVariantInvalidOpError: Invalid variant operation
O = PR^: EVariantInvalidOpError: Invalid variant operation
V = Rec.R: EVariantInvalidOpError: Invalid variant operation
V = TRI(P): EVariantInvalidOpError: Invalid variant operation
V = PP^: EVariantInvalidOpError: Invalid variant operation
V = PS^: EVariantInvalidOpError: Invalid variant operation
V + PR^: EVariantInvalidOpError: Invalid variant operation
PR^ * V: EVariantInvalidOpError: Invalid variant operation
V and PR^: EVariantInvalidOpError: Invalid variant operation
V div PR^: EVariantInvalidOpError: Invalid variant operation
V + GetRI: EVariantInvalidOpError: Invalid variant operation
same =: EVariantInvalidOpError: Invalid variant operation
same VarSameValue: EVariantInvalidOpError: Invalid variant operation
same VarCompareValue: EVariantInvalidOpError: Invalid variant operation
other =: EVariantInvalidOpError: Invalid variant operation
other VarSameValue: EVariantInvalidOpError: Invalid variant operation
other VarCompareValue: EVariantInvalidOpError: Invalid variant operation
nil nil =: EVariantInvalidOpError: Invalid variant operation
nil nil VarSameValue: EVariantInvalidOpError: Invalid variant operation
nil nil VarCompareValue: EVariantInvalidOpError: Invalid variant operation
unknown empty =: EVariantInvalidOpError: Invalid variant operation
unknown empty VarSameValue: FALSE
unknown empty VarCompareValue: 3
empty unknown =: EVariantInvalidOpError: Invalid variant operation
empty unknown VarSameValue: FALSE
empty unknown VarCompareValue: 3
unknown null =: EVariantInvalidOpError: Invalid variant operation
unknown null VarSameValue: FALSE
unknown null VarCompareValue: 3
null unknown =: EVariantInvalidOpError: Invalid variant operation
null unknown VarSameValue: FALSE
null unknown VarCompareValue: 3
unknown int =: EVariantInvalidOpError: Invalid variant operation
unknown int VarSameValue: EVariantInvalidOpError: Invalid variant operation
unknown int VarCompareValue: EVariantInvalidOpError: Invalid variant operation
nil empty =: EVariantInvalidOpError: Invalid variant operation
nil empty VarSameValue: FALSE
nil empty VarCompareValue: 3
empty empty =: TRUE
empty empty VarSameValue: TRUE
empty empty VarCompareValue: 0
null null =: TRUE
null null VarSameValue: TRUE
null null VarCompareValue: 0
null empty =: FALSE
null empty VarSameValue: FALSE
null empty VarCompareValue: 3
I = PR^: TRUE
PR^ = I: TRUE
I <> PR^: FALSE
I = PR2^: FALSE
U = PR^: TRUE
Other = PR^: FALSE
I = GetRI(): FALSE
GetRI() <> I: TRUE
I = a nil reference: FALSE
nil = a nil reference: TRUE
V = Noted: EVariantInvalidOpError: Invalid variant operation
end of Lifetimes
x freed
nil = PR^: FALSE
V = PR^: EVariantInvalidOpError: Invalid variant operation
R cleared
end of Held
y freed
end
*)
