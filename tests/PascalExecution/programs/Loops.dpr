program Loops;
{ for loops up and down (one of a Byte that ends at 255), an empty one, while and repeat loops, Break and Continue in each,
  nested loops, loops over an enumeration and characters, and case statements with values, ranges and else. }
type
  TColor = (Red, Green, Blue);
var
  I, J, Sum: Integer;
  B: Byte;
  Color: TColor;
  Ch: Char;
begin
  for I := 1 to 5 do
    Write(I);
  WriteLn;
  for I := 5 downto 1 do
    Write(I);
  WriteLn;
  for I := 3 to 1 do
    Write('never');
  WriteLn('empty');
  Sum := 0;
  for B := 250 to High(Byte) do
    Inc(Sum);
  WriteLn(Sum);
  for I := 1 to 10 do
  begin
    if I mod 2 = 0 then
      Continue;
    if I > 7 then
      Break;
    Write(' ', I);
  end;
  WriteLn;
  I := 0;
  while I < 10 do
  begin
    Inc(I);
    if I = 3 then
      Continue;
    if I = 6 then
      Break;
    Write(I);
  end;
  WriteLn;
  I := 0;
  repeat
    Inc(I);
    if I = 2 then
      Continue;
    Write(I);
  until I >= 4;
  WriteLn;
  for I := 1 to 3 do
    for J := 1 to 3 do
    begin
      if J > I then
        Break;
      Write(' ', I * J);
    end;
  WriteLn;
  for Color := Red to Blue do
    Write(Ord(Color));
  WriteLn;
  for Ch := 'a' to 'e' do
    Write(Ch);
  WriteLn;
  for I := 0 to 12 do
    case I of
      0: Write(' zero');
      1..3: Write(' few');
      4, 6, 8: Write(' even');
      10..11, 12: Write(' big');
    else
      Write(' ', I);
    end;
  WriteLn;
  Color := Green;
  case Color of
    Red: WriteLn('red');
    Green: WriteLn('green');
    Blue: WriteLn('blue');
  end;
  J := 0;
  for I := 1 to 3 do
  begin
    case I of
      2: Continue;
    end;
    Inc(J, I);
  end;
  WriteLn(J);
end.

(* Output:
12345
54321
empty
6
 1 3 5 7
1245
134
 1 2 4 3 6 9
012
abcde
 zero few few few even 5 even 7 even 9 big big big
green
4
*)
