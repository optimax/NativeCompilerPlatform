program ForInVariantLists;

{ for-in over a bracketed list holding a Variant, an array of Variants in the list's order, as dcc64 37.0 goes over it
  (TO-DO-PAS "Native Pascal: for-in Over a Bracketed List Holding a Variant", its probes): each element converted to the
  loop's variable as a Variant converts to its type, an Integer, a Byte, a Word, an Int64, a Double, a Boolean, an
  enumeration, a string and a Variant; the list's order and its duplicates kept, a value no set holds too. Written for
  these checks. }

{$APPTYPE CONSOLE}

uses System.Variants;

type
  TColor = (cRed, cGreen, cBlue);

var
  V, V2, VX: Variant;
  X: Integer;
  B: Byte;
  W: Word;
  L: Int64;
  D: Double;
  F: Boolean;
  E: TColor;
  S: string;

begin
  V := 5;
  for X in [V] do Write(' ', X);
  Writeln;
  for X in [1, V] do Write(' ', X);
  Writeln;
  for X in [V, 1] do Write(' ', X);
  Writeln;
  V2 := 3;
  for X in [V, V2, V] do Write(' ', X);
  Writeln;
  for B in [V] do Write(' ', B);
  Writeln;
  for X in [V, 7, 2] do Write(' ', X);
  Writeln;
  V := 300;
  for X in [V] do Write(' ', X);
  Writeln;
  for W in [V, 1] do Write(' ', W);
  Writeln;
  for L in [V] do Write(' ', L);
  Writeln;
  V := 2;
  for D in [V] do Write(' ', D:0:1);
  Writeln;
  for F in [V] do Write(' ', F);
  Writeln;
  for E in [V] do Write(' ', Ord(E));
  Writeln;
  for S in [V] do Write(' ', S);
  Writeln;
  for VX in [V, 'x'] do Write(' ', VX);
  Writeln;
end.

(* Output:
 5
 1 5
 5 1
 5 3 5
 5
 5 7 2
 300
 300 1
 300
 2.0
 TRUE
 2
 2
 2 x
*)
