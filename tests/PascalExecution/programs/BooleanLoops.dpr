program BooleanLoops;
{ A for loop over a Boolean (TO-DO-PAS "Native Pascal: The Reference's Smaller Gaps"), as Delphi's: False to True, True
  downto False, a single value, none, a Break, and loops of Booleans nested in a truth table. }
var
  A, B: Boolean;
  Count: Integer;
begin
  for A := False to True do WriteLn('up ', A);
  for A := True downto False do WriteLn('down ', Ord(A));
  for A := True to True do WriteLn('once ', A);
  Count := 0;
  for A := True to False do Inc(Count);
  WriteLn('none ', Count);
  for A := False to True do
  begin
    if A then Break;
    WriteLn('before break ', A);
  end;
  WriteLn('A and B, A or B, A xor B:');
  for A := False to True do
    for B := False to True do
      WriteLn(Ord(A), Ord(B), ' ', Ord(A and B), Ord(A or B), Ord(A xor B));
end.
(* Output:
up FALSE
up TRUE
down 1
down 0
once TRUE
none 0
before break FALSE
A and B, A or B, A xor B:
00 000
01 011
10 011
11 110
*)
