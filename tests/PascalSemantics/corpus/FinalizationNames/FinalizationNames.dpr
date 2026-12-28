program FinalizationNames;
{ A unit's finalization and initialization procedures named, as dcc64 37.0 reports them (TO-DO-PAS "Native Pascal: A
  Unit's Finalization and Initialization Called as Procedures"): U.U, the unit's initialization procedure where a type
  should be, E2007, E2005 'U' as a parameter's type; a unit's name in an expression, U.U too, where no dot follows it,
  E2029 "'.' expected" at the token after it; a program's finalization and U.initialization E2003; U.finalization as an Integer E2010, given an argument E2034. }

uses FinalizationNamesUnit;

type
  T1 = FinalizationNamesUnit.FinalizationNamesUnit;
  TProc = procedure;

var
  V1: FinalizationNamesUnit.FINALIZATIONNAMESUNIT;
  I: Integer;
  P: Pointer;
  Q: TProc;

procedure Take(X: FinalizationNamesUnit.FinalizationNamesUnit);
begin
end;

procedure Statements;
begin
  FinalizationNamesUnit.FinalizationNamesUnit;
end;

procedure Values;
begin
  I := FinalizationNamesUnit + 1;
end;

procedure Addresses;
begin
  P := @FinalizationNamesUnit.FinalizationNamesUnit;
end;

procedure Arguments;
begin
  WriteLn(FinalizationNamesUnit);
end;

begin
  FinalizationNames.finalization;
  FinalizationNamesUnit.initialization;
  I := FinalizationNamesUnit.finalization;
  FinalizationNamesUnit.finalization(1);
  Q := FinalizationNamesUnit.finalization;
  Q;
end.
