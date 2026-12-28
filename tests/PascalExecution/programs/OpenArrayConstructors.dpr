program OpenArrayConstructors;
{ The arrays the lowerer makes of its own, in a program with no dynamic array and no unit of its own (TO-DO-PAS "Native
  Pascal: The Run-Time Library"): [A, B, C] given to an open array parameter and a value open array parameter's copy; the
  module declares the platform's arrays all the same. (An array of const needs no test here: System's TVarRec, with its
  byte string's field, declares them.) }

function Total(const Values: array of Integer): Integer;
var
  I: Integer;
begin
  Result := 0;
  for I := 0 to High(Values) do
    Inc(Result, Values[I]);
end;

function Doubled(Values: array of Integer): Integer;
var
  I: Integer;
begin
  for I := 0 to High(Values) do
    Values[I] := Values[I] * 2;
  Result := Total(Values);
end;

begin
  WriteLn(Total([1, 2, 3]), ' ', Doubled([4, 5]), ' ', Total([]));
end.

(* Output:
6 18 0
*)
