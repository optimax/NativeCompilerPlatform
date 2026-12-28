program UnitQualifiedImplementationNames;
{ A unit's names of its implementation part named with the unit's name in its own code, as dcc64 37.0 finds them (TO-DO-PAS
  "Compile VCL: The Run-Time Library's Names the VCL Uses That npas's Units Lack", Vcl.Graphics' GetHashCode): a routine
  where a method of the class has the name (TObject's GetHashCode, overridden; bare, the method), a type, a constant, and
  overloads of the interface and the implementation joined. }
{$APPTYPE CONSOLE}

uses
  UnitQualifiedImplementationNamesUnit;

var
  R: TRes;
  B: array[0..3] of Byte;
begin
  B[0] := 1; B[1] := 2; B[2] := 3; B[3] := 4;
  R := TRes.Create;
  WriteLn(R.Hash(B, 4), ' ', R.OwnHash);
  R.Free;
  Run;
end.

(* Output:
31810 7
P int 42
P str a
4
*)
