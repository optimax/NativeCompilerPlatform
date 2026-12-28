program UsesUnit;
{ A unit's routines and variable, and its initialization section, which runs before the program's main block. }
uses
  Counting;
begin
  WriteLn(Counted);
  Count(5);
  WriteLn(Counted, ' ', Twice(Counted));
end.

(* Libraries: Counting *)
(* Output:
100
105 210
*)
