program ExternalCallbacks;
{ A routine of a unit's interface bound to its library in the unit's implementation, with a parameter of a procedural type
  (BoundCallbacks.pas' qsort; TO-DO-PAS "Native Pascal: Routines of a Unit's Interface Bound to a Library in Its
  Implementation"), given a routine of the program. }
uses
  BoundCallbacks;

function Descending(A, B: PInteger): Integer; cdecl;
begin
  Result := B^ - A^;
end;

var
  Numbers: array[0..4] of Integer;
  I: Integer;

begin
  Numbers[0] := 3;
  Numbers[1] := 1;
  Numbers[2] := 4;
  Numbers[3] := 1;
  Numbers[4] := 5;
  qsort(@Numbers[0], Length(Numbers), SizeOf(Integer), Descending);
  for I := 0 to High(Numbers) do Write(Numbers[I], Copy(' ', 1, Ord(I < High(Numbers))));
  WriteLn;
end.

(* Output:
5 4 3 1 1
*)
