program CharsAndBooleans;
{ Characters and Booleans: Ord, Chr, Succ and Pred, comparisons, Write's TRUE and FALSE, and and or evaluated only as far
  as they must be (Delphi's default, $B-). Text is written as UTF-8. }
var
  C: Char;
  A: AnsiChar;
  B, T: Boolean;
  Calls: Integer;

function Touch(Value: Boolean): Boolean;
begin
  Inc(Calls);
  Result := Value;
end;

begin
  C := 'a';
  WriteLn(C, ' ', Ord(C), ' ', Chr(Ord(C) + 1), ' ', Succ(C), ' ', Pred('z'));
  WriteLn(C < 'b', ' ', C = 'a', ' ', C > 'z');
  A := 'Z';
  WriteLn(A, ' ', Ord(A));
  WriteLn(C:3, '|', 'xy':4, '|');
  B := True;
  T := False;
  WriteLn(B and T, ' ', B or T, ' ', B xor T, ' ', not B, ' ', B = T, ' ', T < B);
  Calls := 0;
  if T and Touch(True) then
    WriteLn('wrong');
  if B or Touch(True) then
    WriteLn('short-circuit ', Calls);
  if Touch(B) and Touch(B) then
    WriteLn('both ', Calls);
  WriteLn(Ord(True), ' ', Ord(False), ' ', Succ(False), ' ', Ord(B));
  WriteLn('Ünïcödé € ', Chr($263A));
end.

(* Output:
a 97 b b y
TRUE TRUE FALSE
Z 90
  a|  xy|
FALSE TRUE TRUE FALSE FALSE TRUE
short-circuit 0
both 2
1 0 TRUE 1
Ünïcödé € ☺
*)
