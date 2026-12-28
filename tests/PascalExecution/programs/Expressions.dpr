program Expressions;
{ Constants, a typed constant, inline variables and a for loop's own variable (Delphi 10.3), Delphi 13's conditional
  expression, a string's characters and length, and a unit-qualified name. }
const
  Limit = 10;
  Greeting = 'hi';
  Ratio: Double = 0.25;
var
  I: Integer;
begin
  var Sum := 0;
  for var K := 1 to Limit do
    Inc(Sum, K);
  WriteLn(Sum);
  var Text: string := Greeting;
  WriteLn(Text, ' ', Length(Text), ' ', Text[2], ' ', High(Text));
  I := 7;
  WriteLn(if I > 5 then 'big' else 'small', ' ', if I > 50 then 1 else 2);
  WriteLn(Ratio * 4:0:1, ' ', System.Length(Greeting));
  WriteLn(I * Limit div 3 + 1, ' ', (I + 3) * (I - 3));
end.

(* Output:
55
hi 2 i 2
big 2
1.0 2
24 40
*)
