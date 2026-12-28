program ConstantTables;
{ Typed constants and initialized variables of static arrays of numbers, Booleans and characters (TO-DO-PAS "Native
  Pascal: Transcendental Functions"), which $init copies at once from their bytes: each integer type at its limits, Single
  and Double (-0, a subnormal, the greatest), Char (#0, a lone surrogate) and AnsiChar, Boolean, an enumeration and a
  subrange, an odd count of bytes, two dimensions, rows of characters given as strings, a local typed constant, an
  initialized variable written and read again, a record's array; and arrays of strings, of Currency and of records, set
  element by element as before. }
uses
  SysUtils;

type
  TColor = (Red, Green, Blue);
  TDigit = 0..9;
  TPair = record
    Tag: Integer;
    Values: array[0..2] of SmallInt;
  end;

const
  Bytes: array[0..4] of Byte = (0, 1, 127, 128, 255);
  ShortInts: array[0..2] of ShortInt = (-128, -1, 127);
  SmallInts: array[0..2] of SmallInt = (-32768, -1, 32767);
  Words: array[0..2] of Word = (0, $D800, 65535);
  Integers: array[0..2] of Integer = (Low(Integer), -1, High(Integer));
  Cardinals: array[0..1] of Cardinal = (0, High(Cardinal));
  Int64s: array[0..1] of Int64 = (Low(Int64), High(Int64));
  UInt64s: array[0..1] of UInt64 = (0, High(UInt64));
  Singles: array[0..2] of Single = (1.5, -0.0, 1e-45);
  Doubles: array[0..3] of Double = (0.1, -0.0, 5e-324, 1.7976931348623157e308);
  Chars: array[0..3] of Char = ('A', #0, #$D800, #$FFFF);
  AnsiChars: array[0..2] of AnsiChar = ('x', #0, #255);
  Flags: array[0..2] of Boolean = (True, False, True);
  Colors: array[0..2] of TColor = (Blue, Red, Green);
  Digits: array[1..3] of TDigit = (9, 0, 5);
  Grid: array[0..1, 0..2] of Integer = ((1, 2, 3), (4, 5, 6));
  Rows: array[0..1, 0..2] of Char = ('abc', 'xyz');
  Pair: TPair = (Tag: 7; Values: (-1, 0, 1));
  Names: array[0..1] of string = ('one', 'two');
  Prices: array[0..1] of Currency = (1.25, -0.5);
  Pairs: array[0..1] of TPair = ((Tag: 1; Values: (1, 2, 3)), (Tag: 2; Values: (4, 5, 6)));

var
  Counts: array[0..2] of Integer = (10, 20, 30);

function Seeded: Integer;
const
  Seeds: array[0..2] of Integer = (3, 5, 7);
begin
  Result := Seeds[0] * Seeds[1] * Seeds[2];
end;

function Bits64(const D: Double): string;
var
  P: ^UInt64;
begin
  P := @D;
  Result := IntToHex(P^, 16);
end;

function Bits32(const S: Single): string;
var
  P: ^Cardinal;
begin
  P := @S;
  Result := IntToHex(P^, 8);
end;

var
  I, J: Integer;
begin
  for I := Low(Bytes) to High(Bytes) do Write(Bytes[I], ' ');
  WriteLn('| ', ShortInts[0], ' ', ShortInts[1], ' ', ShortInts[2], ' | ', SmallInts[0], ' ', SmallInts[1], ' ', SmallInts[2]);
  WriteLn(Words[0], ' ', Words[1], ' ', Words[2], ' | ', Integers[0], ' ', Integers[1], ' ', Integers[2], ' | ', Cardinals[0], ' ', Cardinals[1]);
  WriteLn(Int64s[0], ' ', Int64s[1], ' | ', UInt64s[0], ' ', UInt64s[1]);
  WriteLn(Bits32(Singles[0]), ' ', Bits32(Singles[1]), ' ', Bits32(Singles[2]));
  WriteLn(Bits64(Doubles[0]), ' ', Bits64(Doubles[1]), ' ', Bits64(Doubles[2]), ' ', Bits64(Doubles[3]));
  WriteLn(Ord(Chars[0]), ' ', Ord(Chars[1]), ' ', Ord(Chars[2]), ' ', Ord(Chars[3]), ' | ', Ord(AnsiChars[0]), ' ', Ord(AnsiChars[1]), ' ', Ord(AnsiChars[2]));
  WriteLn(Flags[0], ' ', Flags[1], ' ', Flags[2], ' | ', Ord(Colors[0]), ' ', Ord(Colors[1]), ' ', Ord(Colors[2]), ' | ', Digits[1], ' ', Digits[2], ' ', Digits[3]);
  for I := 0 to 1 do
    for J := 0 to 2 do
      Write(Grid[I, J], Rows[I, J], ' ');
  WriteLn;
  WriteLn(Pair.Tag, ' ', Pair.Values[0], ' ', Pair.Values[1], ' ', Pair.Values[2], ' | ', Seeded, ' ', Seeded);
  Inc(Counts[1], 5);
  WriteLn(Counts[0], ' ', Counts[1], ' ', Counts[2], ' | ', Names[0], ' ', Names[1], ' | ', CurrToStr(Prices[0]), ' ', CurrToStr(Prices[1]),
    ' | ', Pairs[1].Tag, ' ', Pairs[1].Values[2]);
end.

(* Output:
0 1 127 128 255 | -128 -1 127 | -32768 -1 32767
0 55296 65535 | -2147483648 -1 2147483647 | 0 4294967295
-9223372036854775808 9223372036854775807 | 0 18446744073709551615
3FC00000 80000000 00000001
3FB999999999999A 8000000000000000 0000000000000001 7FEFFFFFFFFFFFFF
65 0 55296 65535 | 120 0 255
TRUE FALSE TRUE | 2 0 1 | 9 0 5
1a 2b 3c 4x 5y 6z 
7 -1 0 1 | 105 105
10 25 30 | one two | 1.25 -0.5 | 2 6
*)
