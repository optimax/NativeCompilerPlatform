program StrAndVal;
{ Str and Val (TO-DO-PAS "Native Pascal: The Reference's Smaller Gaps"), as Delphi's: Str puts in a string, a byte
  string or a short string (truncated) what Write would write of an integer or a real, with a width and decimals; Val
  reads an integer (decimal or hexadecimal, after leading spaces, in its type's range) or a real, Code 0, or the value
  read before the error and Code the position of the first character that is not part of the number, as dcc64 37.0's
  (TO-DO-PAS "Native Pascal: Val's Value After an Error"). }
var
  S: string;
  A: AnsiString;
  T: string[5];
  I, Code: Integer;
  L: Int64;
  U: UInt64;
  R: Double;
  B: Byte;

procedure ShowInteger(const Text: string);
begin
  Val(Text, I, Code);
  WriteLn('Val(''', Text, ''') = ', I, ', Code ', Code);
end;

procedure ShowReal(const Text: string);
begin
  Val(Text, R, Code);
  WriteLn('Val(''', Text, ''') = ', R:0:4, ', Code ', Code);
end;

begin
  Str(42, S);
  WriteLn('[', S, ']');
  Str(-7:5, S);
  WriteLn('[', S, ']');
  Str(3.25:8:2, A);
  WriteLn('[', A, ']');
  Str(1234567, T);
  WriteLn('[', T, ']');
  Str(1.5, S);
  WriteLn('[', S, ']');
  L := -9223372036854775807 - 1;
  Str(L, S);
  WriteLn('[', S, ']');
  ShowInteger('123');
  ShowInteger('  -45');
  ShowInteger('+7');
  ShowInteger('12a');
  ShowInteger('12 ');
  ShowInteger('');
  ShowInteger('-');
  ShowInteger('$FF');
  ShowInteger('0x1F');
  ShowInteger('-$10');
  ShowInteger('$FFFFFFFF');
  ShowInteger('2147483647');
  ShowInteger('2147483648');
  ShowInteger('-2147483648');
  Val('9223372036854775807', L, Code);
  WriteLn('Int64: ', L, ', Code ', Code);
  Val('9223372036854775808', L, Code);
  WriteLn('Int64 too great: ', L, ', Code ', Code);
  Val('18446744073709551615', U, Code);
  WriteLn('UInt64: ', U, ', Code ', Code);
  Val('300', B, Code);
  WriteLn('Byte, truncated: ', B, ', Code ', Code);
  ShowReal('3.5e2');
  ShowReal(' .5');
  ShowReal('-1.5e-3');
  ShowReal('1e');
  ShowReal('abc');
  ShowReal('2.5x');
end.

(* Output:
[42]
[   -7]
[    3.25]
[12345]
[ 1.50000000000000E+0000]
[-9223372036854775808]
Val('123') = 123, Code 0
Val('  -45') = -45, Code 0
Val('+7') = 7, Code 0
Val('12a') = 12, Code 3
Val('12 ') = 12, Code 3
Val('') = 0, Code 1
Val('-') = 0, Code 2
Val('$FF') = 255, Code 0
Val('0x1F') = 31, Code 0
Val('-$10') = -16, Code 0
Val('$FFFFFFFF') = -1, Code 0
Val('2147483647') = 2147483647, Code 0
Val('2147483648') = -2147483648, Code 10
Val('-2147483648') = -2147483648, Code 0
Int64: 9223372036854775807, Code 0
Int64 too great: -9223372036854775808, Code 19
UInt64: 18446744073709551615, Code 0
Byte, truncated: 44, Code 0
Val('3.5e2') = 350.0000, Code 0
Val(' .5') = 0.5000, Code 0
Val('-1.5e-3') = -0.0015, Code 0
Val('1e') = 1.0000, Code 3
Val('abc') = 0.0000, Code 1
Val('2.5x') = 2.5000, Code 4
*)
