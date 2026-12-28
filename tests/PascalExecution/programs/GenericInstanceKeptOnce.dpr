program GenericInstanceKeptOnce;
{ A generic instance that a unit's .nlib and its program both make, but differently, kept once, the program's, as dcc64
  37.0's linker keeps one copy (TO-DO-PAS "Native Pascal: A Generic Instance Both a Unit's .nlib and Its Program Make", the
  user's answer (a)): Once<Integer>, TGen<Integer>.Run and Counted<Integer>, whose bodies name TJar<array of T>, which the
  program's copies take as its TJar<TArray<Integer>> and the unit's as its own, and the Word instances, each module's of its
  own anonymous arrays; the unit's calls run the program's copies, so its counts go on from the program's. Built from the
  unit's source and against its .nlib alike, -O0 and -O2. Each line: each Bump's tag and count, and Counted's result, which
  its second array of T, another type, gives 0. The output is dcc64 37.0's. }

{$APPTYPE CONSOLE}

uses
  GenericInstanceKeptOnceUnit;

begin
  UnitCalls;
  Write('integer:');
  TUtil.Once<Integer>;
  TJar<TArray<Integer>>.Bump('p');
  TUtil.Once<Integer>;
  TGen<Integer>.Run;
  Write(' =', TUtil.Counted(1));
  WriteLn;
  Write('word:');
  TUtil.Once<Word>;
  TGen<Word>.Run;
  Write(' =', TUtil.Counted<Word>(1));
  WriteLn;
  UnitCalls;
end.

(* Libraries: GenericInstanceKeptOnceUnit *)
(* Output:
unit: o1 o2 g3 = c10 o1 g1 = c10
integer: o4 p5 o6 g7 = c20
word: o2 g2 = c20
unit: o8 o9 g10 = c30 o3 g3 = c30
*)
