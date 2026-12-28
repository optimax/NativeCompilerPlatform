program GenericModuleInstances;
{ Generic instances made in a unit's code and in its program's, apart where their type arguments are two types and one where
  they are one type, built from the unit's source and against its .nlib alike (TO-DO-PAS "Native Pascal: Generic Instances of
  Like-Named Types Apart Between Modules"): of the unit's and the program's anonymous array of Single, ^Integer and
  array[0..1] of Integer, each a type of its own; of the unit's ^Integer and static array given by each one's call, each call's
  type of its own; of a bracketed list [1, 2] given to T, each call's set; of the unit's and the program's TRec and TLocal,
  named alike; of TBin<T>'s array of T in TBin<TLocal> of each one's TLocal; one instance of the unit's TCount, and one of
  the constant subrange 0..127 of [5]. The output is dcc64 37.0's, which compiles the unit apart. }

{$APPTYPE CONSOLE}

uses
  GenericModuleInstancesUnit;

type
  TRec = record
    A, B: Integer;
  end;
  TLocal = type Integer;

var
  PA: array of Single;
  PQ: ^Integer;
  PS: array[0..1] of Integer;
  PBin: TBin<TLocal>;

procedure ProgramMakes;
begin
  Write('program:');
  TMaker.Make(PA);
  TMaker.Make(PQ);
  TMaker.Make(PS);
  TMaker.Make(IQ);
  TMaker.Make(ISA);
  TMaker.Make([1, 2]);
  TMaker.Elem([5]);
  TMaker.Make(PBin.F);
  Inc(TJar<TCount>.Count);
  Inc(TJar<TRec>.Count);
  Inc(TJar<TLocal>.Count);
  WriteLn(' ', TJar<TCount>.ClassName, '=', TJar<TCount>.Count, ' ', TJar<TRec>.ClassName, '=', TJar<TRec>.Count, ' ',
    TJar<TLocal>.ClassName, '=', TJar<TLocal>.Count);
end;

begin
  UnitMakes;
  ProgramMakes;
  UnitMakes;
  ProgramMakes;
end.

(* Libraries: GenericModuleInstancesUnit *)
(* Output:
unit: 1 1 1 1 1 1 1 1 TJar<GenericModuleInstancesUnit.TCount>=1 TJar<GenericModuleInstancesUnit.TRec>=1 TJar<GenericModuleInstancesUnit.TLocal>=1
program: 1 1 1 1 1 1 2 1 TJar<GenericModuleInstancesUnit.TCount>=2 TJar<GenericModuleInstances.TRec>=1 TJar<GenericModuleInstances.TLocal>=1
unit: 2 2 2 2 2 2 3 2 TJar<GenericModuleInstancesUnit.TCount>=3 TJar<GenericModuleInstancesUnit.TRec>=2 TJar<GenericModuleInstancesUnit.TLocal>=2
program: 2 2 2 2 2 2 4 2 TJar<GenericModuleInstancesUnit.TCount>=4 TJar<GenericModuleInstances.TRec>=2 TJar<GenericModuleInstances.TLocal>=2
*)
