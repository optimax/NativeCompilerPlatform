program VariantFromReference;

// A reference to a routine that no name reads (a pointer's target, a function's result, an element, a field named
// through a value or a record) in a variant, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: A Variant From a
// Reference-to Value"): a varUnknown, an OleVariant's too, whose interface keeps the reference alive until the variant
// lets go of it, a copy sharing it; a nil reference's a clear varUnknown; an interface out of it, nil for nil, and no
// number or text. A function's result is held until the routine ends, as Delphi holds it.

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Variants;

type
  TRI = reference to function: Integer;
  PRI = ^TRI;
  TRec = record R: TRI; end;
  TBox = class
    FR: TRI;
  end;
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

function GetRI(const Name: string): TRI;
var
  N: IInterface;
begin
  N := TNote.Create(Name);
  Result := function: Integer begin if N <> nil then Result := 42 else Result := 0; end;
end;

function GetNil: TRI;
begin
  Result := nil;
end;

function GetProc: TProc;
begin
  Result := procedure begin WriteLn('not called'); end;
end;

function AsVariant(P: PRI): Variant;
begin
  Result := P^;
end;

procedure TakeV(const X: Variant);
begin
  WriteLn('TakeV ', VarType(X));
end;

procedure TakeOle(const X: OleVariant);
begin
  WriteLn('TakeOle ', VarType(X));
end;

procedure Kept;
var
  R: TRI;
  PR: PRI;
  V, V2: Variant;
begin
  R := GetRI('kept');
  PR := @R;
  V := PR^;
  WriteLn(VarType(V), ' ', VarTypeAsText(VarType(V)), ' ', VarIsEmpty(V), ' ', VarIsNull(V), ' ', VarIsClear(V));
  R := nil;
  WriteLn('R cleared');
  V2 := V;
  V := Unassigned;
  WriteLn('V cleared');
  V2 := Null;
  WriteLn('V2 null');
end;

procedure Interfaces;
var
  R: TRI;
  PR: PRI;
  V: Variant;
  I: IInterface;
begin
  R := GetRI('interface');
  PR := @R;
  V := PR^;
  R := nil;
  I := V;
  WriteLn(I <> nil);
end;

procedure Results;
var
  V: Variant;
begin
  V := GetRI('result');
  WriteLn(VarType(V));
  V := Unassigned;
  WriteLn('V cleared');
end;

procedure Places;
var
  A: array of TRI;
  Rec: TRec;
  Box: TBox;
  R: TRI;
  V: Variant;
  OV: OleVariant;
  VA: array[0..1] of Variant;
begin
  SetLength(A, 1);
  A[0] := GetRI('element');
  V := A[0];
  WriteLn(VarType(V));
  A := nil;
  WriteLn('A cleared');
  V := Unassigned;
  WriteLn('V cleared');
  Rec.R := GetRI('record');
  OV := Rec.R;
  WriteLn(VarType(OV));
  Rec.R := nil;
  WriteLn('Rec cleared');
  OV := 1;
  WriteLn('OV reassigned');
  Box := TBox.Create;
  Box.FR := GetRI('box');
  VA[1] := Box.FR;
  WriteLn(VarType(VA[0]), ' ', VarType(VA[1]));
  Box.Free;
  WriteLn('box freed');
  VA[1] := Unassigned;
  WriteLn('VA cleared');
  R := GetRI('function');
  V := AsVariant(@R);
  WriteLn(VarType(V));
  R := nil;
  WriteLn('R cleared');
  V := Unassigned;
  WriteLn('V cleared');
end;

procedure Arguments;
var
  R: TRI;
  PR: PRI;
begin
  R := GetRI('argument');
  PR := @R;
  TakeV(PR^);
  TakeOle(PR^);
  R := nil;
  WriteLn('R cleared');
end;

procedure Nils;
var
  R: TRI;
  PR: PRI;
  V: Variant;
  I: IInterface;
  P: Pointer;
begin
  R := nil;
  PR := @R;
  V := PR^;
  WriteLn(VarType(V), ' ', VarIsEmpty(V), ' ', VarIsClear(V));
  I := V;
  WriteLn(I = nil);
  V := GetNil;
  WriteLn(VarType(V), ' ', VarIsClear(V));
  P := nil;
  V := TRI(P);
  WriteLn(VarType(V), ' ', VarIsClear(V));
  V := GetProc;
  WriteLn(VarType(V), ' ', VarIsClear(V));
end;

procedure Conversions;
var
  R: TRI;
  PR: PRI;
  V: Variant;
  X: Integer;
  S: string;
  D: Double;
begin
  R := GetRI('conversions');
  PR := @R;
  V := PR^;
  try
    X := V;
    WriteLn(X);
  except
    on E: Exception do WriteLn(E.ClassName, ': ', E.Message);
  end;
  try
    S := V;
    WriteLn(S);
  except
    on E: Exception do WriteLn(E.ClassName, ': ', E.Message);
  end;
  try
    D := V;
    WriteLn(D);
  except
    on E: Exception do WriteLn(E.ClassName, ': ', E.Message);
  end;
  try
    WriteLn(V);
  except
    on E: Exception do WriteLn(E.ClassName, ': ', E.Message);
  end;
end;

begin
  Kept;
  WriteLn('Kept done');
  Interfaces;
  WriteLn('Interfaces done');
  Results;
  WriteLn('Results done');
  Places;
  WriteLn('Places done');
  Arguments;
  WriteLn('Arguments done');
  Nils;
  WriteLn('Nils done');
  Conversions;
  WriteLn('Conversions done');
end.

(* Output:
13 Unknown FALSE FALSE FALSE
R cleared
V cleared
kept freed
V2 null
Kept done
TRUE
interface freed
Interfaces done
13
V cleared
result freed
Results done
13
A cleared
V cleared
13
Rec cleared
OV reassigned
0 13
box freed
VA cleared
13
R cleared
function freed
V cleared
box freed
record freed
element freed
Places done
TakeV 13
TakeOle 13
R cleared
argument freed
Arguments done
13 FALSE TRUE
TRUE
13 TRUE
13 TRUE
13 FALSE
Nils done
EVariantTypeCastError: Could not convert variant of type (Unknown) into type (Integer)
EVariantTypeCastError: Could not convert variant of type (Unknown) into type (OleStr)
EVariantTypeCastError: Could not convert variant of type (Unknown) into type (Double)
EVariantTypeCastError: Could not convert variant of type (Unknown) into type (OleStr)
conversions freed
Conversions done
*)
