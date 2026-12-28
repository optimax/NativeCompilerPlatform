program GenericArrayNames;
{ A generic instance of an anonymous dynamic array written in code (TJar<array of Single> in a statement), named after the
  program or unit whose code it is in (TO-DO-PAS "Native Pascal: An Anonymous Array's Generic Instance Named in Its Own
  Unit"), not System: the program's main block's, a routine's of the program, the unit's own code's, of the generic class the
  unit declares, and a with statement's in the main block. The names are npas's, as the Language Reference's section 16,
  item 29 lists: dcc64 37.0 numbers its anonymous types, a routine's after its path (TJar<GenericArrayNames.:3>,
  TJar<GenericArrayNames.Local.:3>, TJar<GenericArrayNamesUnit.UnitJarName.:3>, TJar<GenericArrayNames.:6>). The unit's
  array of Single is a type of its own beside the program's, its instance apart in HNIR built against the unit's .nlib too
  (TO-DO-PAS "Native Pascal: Generic Instances of Like-Named Types Apart Between Modules"). }

{$APPTYPE CONSOLE}

uses
  GenericArrayNamesUnit;

type
  TRec = record
    N: Integer;
  end;

procedure Local;
begin
  WriteLn(TJar<array of Double>.ClassName);
end;

var
  R: TRec;

begin
  WriteLn(TJar<array of Single>.ClassName);
  Local;
  WriteLn(UnitJarName);
  with R do WriteLn(TJar<array of Byte>.ClassName, ' ', N);
end.

(* Libraries: GenericArrayNamesUnit *)
(* Output:
TJar<GenericArrayNames.array of Single>
TJar<GenericArrayNames.array of Double>
TJar<GenericArrayNamesUnit.array of Single>
TJar<GenericArrayNames.array of Byte> 0
*)
