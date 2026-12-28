program UsesIncluded;
{ Built against Included.nlib and IncludedGeneric.nlib, copied alone into a folder without their sources and include
  files, and from their sources (TO-DO-PAS "Native Pascal: Include Files in a Unit's .nlib"). }

uses
  Included, IncludedGeneric;

var
  P: TIncludedPoint;
  Pair: TIncludedPair<string>;
begin
  P.X := 2;
  P.Y := 3;
  WriteLn(Describe(Scaled(P, 10)), ' ', Describe(IncludedOrigin), ' ', IncludedName);
  WriteLn(Shout('loud'));
  Pair.A := 'a';
  Pair.B := 'b';
  WriteLn(Pick<string>(Pair.A, Pair.B, True), ' ', Pick<Integer>(1, 2, False), ' ', Count);
end.
