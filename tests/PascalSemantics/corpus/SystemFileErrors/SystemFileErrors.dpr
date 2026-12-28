program SystemFileErrors;

{ System.file, the untyped file type, and a unit's finalization named as a type (TO-DO-PAS "Native Pascal: System.file as
  the Untyped File Type"), on dcc64 37.0's lines: a file assigned is E2015 whatever its type and value, two files compared
  E2008, TypeInfo of one E2134 naming the type as written (the keyword file too), file.Size E2029; System.finalization,
  a unit's finalization (one without a finalization section too) and &finalization are the unit's finalization procedure,
  E2005 'Finalization' where only a type's name stands (a parameter's type, an open array's element, a result, a
  procedural type's parameter, a property, a pointer's target), E2622 as an inline variable's type, else E2007. }

uses SystemFileErrorsUnit;

type
  TF = System.file;
  TPlain = file;
  T1 = System.finalization;
  T2 = SystemFileErrorsUnit.finalization;
  T3 = SystemFileErrors.finalization;
  P1 = ^System.finalization;
  R1 = record
    F: System.finalization;
  end;
  A1 = array of System.finalization;
  S1 = set of System.finalization;
  TC = class
  public
    FX: Integer;
    property P: System.finalization read FX;
  end;
  TP = procedure(X: System.finalization);

const
  C1: System.finalization = 0;

var
  F, G: System.file;
  K: file;
  T: TF;
  L: TPlain;
  Tx: Text;
  V1: System.FINALIZATION;
  V2: TArray<System.finalization>;
  V3: &finalization;
  P: Pointer;
  B: Boolean;

procedure Q1(X: System.finalization);
begin
end;

function Q2: &finalization;
begin
end;

procedure Q3(const X: array of System.finalization);
begin
end;

begin
  F := G;
  F := K;
  T := 5;
  L := Tx;
  B := F = K;
  B := L <> T;
  B := F < Tx;
  P := TypeInfo(TF);
  P := TypeInfo(System.file);
  P := TypeInfo(&file);
  P := TypeInfo(TPlain);
  var I: System.finalization;
  P := TypeInfo(file);
  P := file.Size;
end.
