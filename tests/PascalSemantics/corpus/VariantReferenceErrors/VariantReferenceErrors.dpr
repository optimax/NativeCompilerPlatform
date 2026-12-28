program VariantReferenceErrors;

{ A reference to a routine that no name reads given to a variant, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: A
  Variant From a Reference-to Value"): a function's result, a pointer's target, a typecast's, an element, a record's or
  an object's field named through a value, a property's, to a Variant or an OleVariant, assigned or passed. A method
  pointer, a plain procedural value and a routine's address are E2010, and so is a procedure's call (a reference to a
  procedure, a plain procedural value or a method pointer named alone), and a reference from a variant. }

{$APPTYPE CONSOLE}

uses System.SysUtils, System.Variants;

type
  TRI = reference to function: Integer;
  PRI = ^TRI;
  TMP = procedure of object;
  PMP = ^TMP;
  TPP = procedure;
  TRec = record R: TRI; end;
  TObj = class
    FR: TRI;
    procedure M;
    property PR: TRI read FR;
  end;

procedure TObj.M; begin end;

var
  R: TRI; PR: PRI; V: Variant; OV: OleVariant; MP: TMP; PM: PMP; PP: TPP; P: Pointer;
  A: array of TRI; Rec: TRec; O: TObj; VA: array[0..1] of Variant; RP: TProc;

function GetRI: TRI; begin Result := nil; end;
function GetProc: TProc; begin Result := nil; end;
function GetMP: TMP; begin Result := nil; end;
procedure Proc; begin end;
procedure TakeV(const X: Variant); begin end;
procedure TakeOV(X: OleVariant); begin end;

begin
  // Taken.
  V := GetRI;
  V := GetRI();
  V := GetProc;
  V := PR^;
  TakeV(PR^);
  TakeOV(GetRI);
  V := TRI(P);
  VA[0] := PR^;
  V := A[0];
  V := Rec.R;
  V := O.PR;
  V := O.FR;
  OV := PR^;
  // E2010.
  V := PM^;
  V := GetMP;
  V := @Proc;
  R := V;
  V := RP;
  V := PP;
  V := MP;
  TakeV(GetMP);
end.
