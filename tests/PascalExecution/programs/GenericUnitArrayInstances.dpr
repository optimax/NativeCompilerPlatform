program GenericUnitArrayInstances;
{ Generic instances of anonymous dynamic arrays and TArray<X> apart in a unit and its program where dcc64 37.0, compiling the
  unit apart, makes them apart, built from the unit's source and against its .nlib alike (TO-DO-PAS "Native Pascal:
  Anonymous Array Instances Apart Between Units in a Build From Sources"): each unit's TJar<TArray<X>> is the instance of an
  anonymous array of X it made or named first, and its own where it has none, never another unit's made so, of its
  interface's TIntJar = TJar<array of Integer> too; a generic routine's instance's body makes its instances where its
  call is, so that TJar<T> of the program's Make(PD) is not the unit's TJar<TArray<Double>>; an instance of TArray<X>
  itself that the unit made (Make<TArray<Word>> and its TJar<TArray<Word>>) is one with the program's, which the
  program's own array of Word then takes, as it takes the instance of its own array of Cardinal for its TArray<Cardinal>.
  Each line: the counts of the unit's or the program's instances. The output is dcc64 37.0's. }

{$APPTYPE CONSOLE}

uses
  GenericUnitArrayInstancesUnit;

var
  PD: array of Double;
  PTW: TArray<Word>;
  PW: array of Word;
  PC: array of Cardinal;
  PTC: TArray<Cardinal>;

procedure ProgramMakes;
begin
  Write('program:');
  Inc(TJar<TArray<Single>>.Count);
  Write(' ', TJar<TArray<Single>>.Count);
  TMaker.Make(PD);
  Inc(TJar<TArray<Byte>>.Count);
  Write(' ', TJar<TArray<Byte>>.Count);
  TMaker.Make(PTW);
  TMaker.Make(PW);
  TMaker.Make(PC);
  TMaker.Make(PTC);
  Inc(TJar<TArray<Integer>>.Count);
  Write(' ', TJar<TArray<Integer>>.Count);
  WriteLn;
end;

begin
  UnitMakes;
  ProgramMakes;
  UnitMakes;
  ProgramMakes;
end.

(* Libraries: GenericUnitArrayInstancesUnit *)
(* Output:
unit: 1 1 2 1 1 1
program: 1 1 1 2 3 1 2 1
unit: 2 2 4 4 2 2
program: 2 2 2 5 6 3 4 2
*)
