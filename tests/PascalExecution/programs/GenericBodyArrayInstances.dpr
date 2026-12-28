program GenericBodyArrayInstances;
{ An instance of an anonymous array of T in a generic body, as dcc64 37.0 makes it (TO-DO-PAS "Native Pascal: An Instance of
  an Anonymous Array of T in a Generic Method's Body as One"): each place's array of T, at each type argument, one type,
  however often its body is run or named (Once<Integer> twice, Value's three uses in one statement each, TGen<T>.Call's
  Once<T>), whose instance is TJar<TArray<X>>'s where the code names one (the program's TJar<TArray<Integer>>, which every
  body's array of Integer and the array of Integer Pass<Integer> gives Make take), and else one of its own, two places in
  one body two (at Word, and in the unit at Byte), apart from the program's anonymous array of Single's too. Generic
  routines and a class of the unit's and a class of the program's, built from the unit's source and against its .nlib
  alike, -O0 and -O2. Each line: each Bump's count. The output is dcc64 37.0's. }

{$APPTYPE CONSOLE}

uses
  GenericBodyArrayInstancesUnit;

type
  TLocal<T> = class
    class procedure Run;
  end;

class procedure TLocal<T>.Run;
begin
  TJar<array of T>.Bump;
end;

var
  SA: array of Single;

begin
  UnitCalls;
  Write('integer:');
  TUtil.Once<Integer>;
  TUtil.Once<Integer>;
  TUtil.Twice<Integer>;
  TUtil.Value<Integer>(1);
  TGen<Integer>.Run;
  TGen<Integer>.Call;
  TLocal<Integer>.Run;
  TUtil.Pass<Integer>;
  TJar<TArray<Integer>>.Bump;
  WriteLn;
  Write('word:');
  TUtil.Once<Word>;
  TUtil.Once<Word>;
  TUtil.Twice<Word>;
  TUtil.Value<Word>(1);
  TGen<Word>.Run;
  TGen<Word>.Call;
  TLocal<Word>.Run;
  TLocal<Word>.Run;
  WriteLn;
  Write('anonymous:');
  TUtil.Make(SA);
  TUtil.Once<Single>;
  TUtil.Make(SA);
  TUtil.Once<Single>;
  WriteLn;
  UnitCalls;
end.

(* Libraries: GenericBodyArrayInstancesUnit *)
(* Output:
unit: 1 2 1 1 1/0 1 3
integer: 1 2 3 4 5/6 7 8 9 10 11
word: 1 2 1 1 1/0 1 3 1 2
anonymous: 1 1 2 2
unit: 4 5 2 2 2/0 2 6
*)
