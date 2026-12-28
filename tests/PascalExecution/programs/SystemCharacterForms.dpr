program SystemCharacterForms;
{ System.Character's forms as dcc64 37.0 has them (TO-DO-PAS "Native Pascal: TCharHelper's Class Functions of a String
  and a UCS4Char, and Winapi.ShlObj's DEVICE_SCALE_FACTOR, as Delphi's"): TCharHelper's class functions of a UCS4Char
  (Cardinal itself) and of a string's character by its index from 0, with their EArgumentOutOfRangeException messages
  at an index beyond the string, at a low surrogate and at a high one without a low one after it; ToUpper and ToLower of
  a string and of a UCS4Char; ConvertFromUtf32 and ConvertToUtf32's messages; IsInArray of a string's character, which
  looks at the code unit alone; TCharacter, deprecated, whose string forms take an index from 1, and the routines of
  the helper's names, deprecated, which take it from 1 too. Characters are written as their codes in hexadecimal. }
uses
  SysUtils, TypInfo, Character;

{$WARN SYMBOL_DEPRECATED OFF}

type
  TTest = reference to function: string;

var
  Line: string;

function Codes(const S: string): string;
var
  C: Char;
begin
  Result := '';
  for C in S do
    Result := Result + IntToHex(Ord(C), 4) + '.';
end;

function Flag(B: Boolean): string;
begin
  if B then
    Result := 'T'
  else
    Result := 'f';
end;

{ A result or the exception's class and message, added to the line. }
procedure Add(Test: TTest);
begin
  try
    Line := Line + ' ' + Test();
  except
    on E: Exception do
      Line := Line + ' ' + E.ClassName + '(' + E.Message + ')';
  end;
end;

{ The class functions of a UCS4Char: its classifications as letters, then its numeric value, category and cases. }
procedure Point(U: UCS4Char);
begin
  Line := IntToHex(U, 6) + ':';
  Add(function: string
    begin
      Result := Flag(Char.IsControl(U)) + Flag(Char.IsDefined(U)) + Flag(Char.IsDigit(U)) + Flag(Char.IsHighSurrogate(U))
        + Flag(Char.IsLetter(U)) + Flag(Char.IsLetterOrDigit(U)) + Flag(Char.IsLower(U)) + Flag(Char.IsLowSurrogate(U))
        + Flag(Char.IsNumber(U)) + Flag(Char.IsPunctuation(U)) + Flag(Char.IsSeparator(U)) + Flag(Char.IsSurrogate(U))
        + Flag(Char.IsSymbol(U)) + Flag(Char.IsUpper(U)) + Flag(Char.IsWhiteSpace(U));
    end);
  Add(function: string begin Result := FloatToStr(Char.GetNumericValue(U)) end);
  Add(function: string begin Result := IntToStr(Ord(Char.GetUnicodeCategory(U))) end);
  Add(function: string begin Result := IntToHex(Char.ToUpper(U), 6) end);
  Add(function: string begin Result := IntToHex(Char.ToLower(U), 6) end);
  Add(function: string begin Result := Flag(TCharacter.IsLetter(U)) + Flag(IsLetter(U)) end);
  WriteLn(Line);
end;

{ The class functions of a string's character, by its index from 0, for each index from -1 to one beyond the string. }
procedure Indexes(const Name, S: string);
var
  I: Integer;
begin
  WriteLn(Name, ' ', Codes(S));
  for I := -1 to Length(S) do
  begin
    Line := '  ' + IntToStr(I) + ':';
    Add(function: string begin Result := Flag(Char.IsLetter(S, I)) + Flag(Char.IsUpper(S, I)) + Flag(Char.IsDigit(S, I)) end);
    Add(function: string begin Result := Flag(Char.IsSurrogate(S, I)) + Flag(Char.IsHighSurrogate(S, I)) end);
    Add(function: string begin Result := Flag(Char.IsSurrogatePair(S, I)) end);
    Add(function: string begin Result := IntToStr(Ord(Char.GetUnicodeCategory(S, I))) end);
    Add(function: string begin Result := IntToHex(Char.ConvertToUtf32(S, I), 6) end);
    Add(function: string begin Result := Flag(Char.IsInArray(S, I, ['a', '.', #$D801])) end);
    WriteLn(Line);
  end;
end;

{ TCharacter's forms and the routines of a string's character, by its index from 1. }
procedure FromOne(const S: string);
var
  I: Integer;
begin
  for I := 0 to Length(S) + 1 do
  begin
    Line := '  ' + IntToStr(I) + ':';
    Add(function: string begin Result := Flag(TCharacter.IsLetter(S, I)) + Flag(TCharacter.IsSurrogatePair(S, I)) end);
    Add(function: string begin Result := IntToHex(TCharacter.ConvertToUtf32(S, I), 6) end);
    Add(function: string begin Result := Flag(IsLetter(S, I)) + IntToStr(Ord(GetUnicodeCategory(S, I))) end);
    Add(function: string begin Result := IntToHex(ConvertToUtf32(S, I), 6) end);
    WriteLn(Line);
  end;
end;

var
  S: string;
  C: Char;
  Len: Integer;
begin
  WriteLn('UCS4Char is ', GetTypeName(TypeInfo(UCS4Char)), ', TCharacter''s size ', SizeOf(TCharacter));
  Point($41);
  Point($E9);
  Point($2003);
  Point($3000);
  Point($378);
  Point($D800);
  Point($DC00);
  Point($E000);
  Point($10400);
  Point($10428);
  Point($1D7CE);
  Point($1F600);
  Point($10FFFF);
  Point($110000);

  Indexes('pairs', 'aB1 ' + Char.ConvertFromUtf32($10400) + Char.ConvertFromUtf32($1D7D1) + '.');
  Indexes('a high surrogate alone', #$D801 + 'a');
  Indexes('a low surrogate alone', 'a' + #$DC00);
  Indexes('a high surrogate at the end', 'b' + #$D801);
  Indexes('empty', '');
  WriteLn('from 1');
  FromOne('a' + Char.ConvertFromUtf32($10400) + '.');

  C := 'q';
  S := 'straße ǅ σ ' + Char.ConvertFromUtf32($10428) + ' ' + Char.ConvertFromUtf32($10400);
  WriteLn('Char.ToUpper(S) ', Codes(Char.ToUpper(S)));
  WriteLn('Char.ToLower(S) ', Codes(Char.ToLower(S)));
  WriteLn('Char.ToUpper(''x'') ', Codes(Char.ToUpper('x')), ' C.ToUpper(''xyz'') ', Codes(C.ToUpper('xyz')));
  WriteLn('TCharacter.ToUpper(S) ', Codes(TCharacter.ToUpper(S)), ' ToLower(S) ', Codes(ToLower(S)));
  WriteLn('TCharacter.ToUpper(C) ', IntToHex(Ord(TCharacter.ToUpper(C)), 4), ' ToUpper(C) ', IntToHex(Ord(ToUpper(C)), 4),
    ' ToLower(''Q'') ', IntToHex(Ord(ToLower('Q')), 4), ' TCharacter.ToLower($10400) ', IntToHex(TCharacter.ToLower(UCS4Char($10400)), 6));

  Line := 'ConvertFromUtf32:';
  Add(function: string begin Result := Codes(Char.ConvertFromUtf32($10FFFF)) end);
  Add(function: string begin Result := Codes(Char.ConvertFromUtf32($D800)) end);
  Add(function: string begin Result := Codes(Char.ConvertFromUtf32($DFFF)) end);
  Add(function: string begin Result := Codes(Char.ConvertFromUtf32($110000)) end);
  Add(function: string begin Result := Codes(TCharacter.ConvertFromUtf32($1F600)) + Codes(ConvertFromUtf32($41)) end);
  WriteLn(Line);
  Line := 'ConvertToUtf32:';
  Add(function: string begin Result := IntToHex(Char.ConvertToUtf32(#$D83D, #$DE00), 6) end);
  Add(function: string begin Result := IntToHex(Char.ConvertToUtf32('a', #$DE00), 6) end);
  Add(function: string begin Result := IntToHex(Char.ConvertToUtf32(#$D83D, 'b'), 6) end);
  Add(function: string begin Result := IntToHex(Char.ConvertToUtf32('x' + Char.ConvertFromUtf32($1F600), 1, Len), 6) + ' ' + IntToStr(Len) end);
  Add(function: string begin Result := IntToHex(Char.ConvertToUtf32('xy', 1, Len), 6) + ' ' + IntToStr(Len) end);
  Add(function: string begin Result := IntToHex(TCharacter.ConvertToUtf32(#$D83D, #$DE00), 6) end);
  WriteLn(Line);
  Line := 'IsSurrogatePair:';
  Add(function: string begin Result := Flag(Char.IsSurrogatePair(#$D83D, #$DE00)) + Flag(Char.IsSurrogatePair(#$DE00, #$D83D)) end);
  Add(function: string begin Result := Flag(TCharacter.IsSurrogatePair(#$D83D, #$DE00)) + Flag(IsSurrogatePair(#$D83D, 'a')) end);
  WriteLn(Line);
  Line := 'IsInArray:';
  Add(function: string begin Result := Flag(Char.IsInArray('abc', 1, ['b'])) + Flag(Char.IsInArray('abc', 2, ['b'])) end);
  Add(function: string begin Result := Flag(Char.IsInArray('abc', 3, ['b'])) end);
  Add(function: string begin Result := Flag(C.IsInArray(['p', 'q'])) end);
  WriteLn(Line);
  WriteLn('TCharacter: ', IntToHex(Ord(TCharacter.MinHighSurrogate), 4), ' ', IntToHex(Ord(TCharacter.MaxHighSurrogate), 4), ' ',
    IntToHex(Ord(TCharacter.MinLowSurrogate), 4), ' ', IntToHex(Ord(TCharacter.MaxLowSurrogate), 4), ' ',
    IntToHex(Ord(TCharacter.MinSurrogate), 4), ' ', IntToHex(Ord(TCharacter.MaxSurrogate), 4));
  WriteLn('Char of TCharacter: ', Flag(TCharacter.IsLetter('a')), Flag(TCharacter.IsDigit('7')), FloatToStr(TCharacter.GetNumericValue('7')), ' ',
    Ord(TCharacter.GetUnicodeCategory(' ')), Flag(IsWhiteSpace(#$2003)), Flag(IsUpper('A')), Ord(GetUnicodeCategory('a')));
end.

(* Output:
UCS4Char is Cardinal, TCharacter's size 0
000041: fTffTTfffffffTf -1 9 000041 000061 TT
0000E9: fTffTTTffffffff -1 5 0000C9 0000E9 TT
002003: fTffffffffTfffT -1 29 002003 002003 ff
003000: fTffffffffTfffT -1 29 003000 003000 ff
000378: fffffffffffffff -1 2 000378 000378 ff
00D800: fTfTfffffffTfff -1 4 00D800 00D800 ff
00DC00: fTfffffTfffTfff -1 4 00DC00 00DC00 ff
00E000: fTfffffffffffff -1 3 00E000 00E000 ff
010400: fTffTTfffffffTf -1 9 010400 010428 TT
010428: fTffTTTffffffff -1 5 010400 010428 TT
01D7CE: fTTffTffTffffff 0 13 01D7CE 01D7CE ff
01F600: fTffffffffffTff -1 26 01F600 01F600 ff
10FFFF: fffffffffffffff -1 2 10FFFF 10FFFF ff
110000: fffffffffffffff -1 2 EArgumentOutOfRangeException(Invalid UTF32 character value.  Must be >= 0 and <= $10FFFF, excluding surrogate pair ranges) EArgumentOutOfRangeException(Invalid UTF32 character value.  Must be >= 0 and <= $10FFFF, excluding surrogate pair ranges) ff
pairs 0061.0042.0031.0020.D801.DC00.D835.DFD1.002E.
  -1: EArgumentOutOfRangeException(String index out of range (-1).  Must be >= 0 and <= 8) EArgumentOutOfRangeException(String index out of range (-1).  Must be >= 0 and <= 8) EArgumentOutOfRangeException(String index out of range (-1).  Must be >= 0 and <= 8) EArgumentOutOfRangeException(String index out of range (-1).  Must be >= 0 and <= 8) EArgumentOutOfRangeException(String index out of range (-1).  Must be >= 0 and <= 8) EArgumentOutOfRangeException(String index out of range (-1).  Must be >= 0 and <= 8)
  0: Tff ff f 5 000061 T
  1: TTf ff f 9 000042 f
  2: ffT ff f 13 000031 f
  3: fff ff f 29 000020 f
  4: TTf TT T 9 010400 T
  5: EArgumentOutOfRangeException(Low surrogate char without a preceding high surrogate char at index: 5. Check that the string is encoded properly) Tf f EArgumentOutOfRangeException(Low surrogate char without a preceding high surrogate char at index: 5. Check that the string is encoded properly) EArgumentOutOfRangeException(Low surrogate char without a preceding high surrogate char at index: 5. Check that the string is encoded properly) f
  6: ffT TT T 13 01D7D1 f
  7: EArgumentOutOfRangeException(Low surrogate char without a preceding high surrogate char at index: 7. Check that the string is encoded properly) Tf f EArgumentOutOfRangeException(Low surrogate char without a preceding high surrogate char at index: 7. Check that the string is encoded properly) EArgumentOutOfRangeException(Low surrogate char without a preceding high surrogate char at index: 7. Check that the string is encoded properly) f
  8: fff ff f 21 00002E T
  9: EArgumentOutOfRangeException(String index out of range (9).  Must be >= 0 and <= 8) EArgumentOutOfRangeException(String index out of range (9).  Must be >= 0 and <= 8) EArgumentOutOfRangeException(String index out of range (9).  Must be >= 0 and <= 8) EArgumentOutOfRangeException(String index out of range (9).  Must be >= 0 and <= 8) EArgumentOutOfRangeException(String index out of range (9).  Must be >= 0 and <= 8) EArgumentOutOfRangeException(String index out of range (9).  Must be >= 0 and <= 8)
a high surrogate alone D801.0061.
  -1: EArgumentOutOfRangeException(String index out of range (-1).  Must be >= 0 and <= 1) EArgumentOutOfRangeException(String index out of range (-1).  Must be >= 0 and <= 1) EArgumentOutOfRangeException(String index out of range (-1).  Must be >= 0 and <= 1) EArgumentOutOfRangeException(String index out of range (-1).  Must be >= 0 and <= 1) EArgumentOutOfRangeException(String index out of range (-1).  Must be >= 0 and <= 1) EArgumentOutOfRangeException(String index out of range (-1).  Must be >= 0 and <= 1)
  0: EArgumentOutOfRangeException(High surrogate char without a following low surrogate char at index: 0. Check that the string is encoded properly) TT f EArgumentOutOfRangeException(High surrogate char without a following low surrogate char at index: 0. Check that the string is encoded properly) EArgumentOutOfRangeException(High surrogate char without a following low surrogate char at index: 0. Check that the string is encoded properly) T
  1: Tff ff f 5 000061 T
  2: EArgumentOutOfRangeException(String index out of range (2).  Must be >= 0 and <= 1) EArgumentOutOfRangeException(String index out of range (2).  Must be >= 0 and <= 1) EArgumentOutOfRangeException(String index out of range (2).  Must be >= 0 and <= 1) EArgumentOutOfRangeException(String index out of range (2).  Must be >= 0 and <= 1) EArgumentOutOfRangeException(String index out of range (2).  Must be >= 0 and <= 1) EArgumentOutOfRangeException(String index out of range (2).  Must be >= 0 and <= 1)
a low surrogate alone 0061.DC00.
  -1: EArgumentOutOfRangeException(String index out of range (-1).  Must be >= 0 and <= 1) EArgumentOutOfRangeException(String index out of range (-1).  Must be >= 0 and <= 1) EArgumentOutOfRangeException(String index out of range (-1).  Must be >= 0 and <= 1) EArgumentOutOfRangeException(String index out of range (-1).  Must be >= 0 and <= 1) EArgumentOutOfRangeException(String index out of range (-1).  Must be >= 0 and <= 1) EArgumentOutOfRangeException(String index out of range (-1).  Must be >= 0 and <= 1)
  0: Tff ff f 5 000061 T
  1: EArgumentOutOfRangeException(Low surrogate char without a preceding high surrogate char at index: 1. Check that the string is encoded properly) Tf f EArgumentOutOfRangeException(Low surrogate char without a preceding high surrogate char at index: 1. Check that the string is encoded properly) EArgumentOutOfRangeException(Low surrogate char without a preceding high surrogate char at index: 1. Check that the string is encoded properly) f
  2: EArgumentOutOfRangeException(String index out of range (2).  Must be >= 0 and <= 1) EArgumentOutOfRangeException(String index out of range (2).  Must be >= 0 and <= 1) EArgumentOutOfRangeException(String index out of range (2).  Must be >= 0 and <= 1) EArgumentOutOfRangeException(String index out of range (2).  Must be >= 0 and <= 1) EArgumentOutOfRangeException(String index out of range (2).  Must be >= 0 and <= 1) EArgumentOutOfRangeException(String index out of range (2).  Must be >= 0 and <= 1)
a high surrogate at the end 0062.D801.
  -1: EArgumentOutOfRangeException(String index out of range (-1).  Must be >= 0 and <= 1) EArgumentOutOfRangeException(String index out of range (-1).  Must be >= 0 and <= 1) EArgumentOutOfRangeException(String index out of range (-1).  Must be >= 0 and <= 1) EArgumentOutOfRangeException(String index out of range (-1).  Must be >= 0 and <= 1) EArgumentOutOfRangeException(String index out of range (-1).  Must be >= 0 and <= 1) EArgumentOutOfRangeException(String index out of range (-1).  Must be >= 0 and <= 1)
  0: Tff ff f 5 000062 f
  1: EArgumentOutOfRangeException(High surrogate char without a following low surrogate char at index: 1. Check that the string is encoded properly) TT f EArgumentOutOfRangeException(High surrogate char without a following low surrogate char at index: 1. Check that the string is encoded properly) EArgumentOutOfRangeException(High surrogate char without a following low surrogate char at index: 1. Check that the string is encoded properly) T
  2: EArgumentOutOfRangeException(String index out of range (2).  Must be >= 0 and <= 1) EArgumentOutOfRangeException(String index out of range (2).  Must be >= 0 and <= 1) EArgumentOutOfRangeException(String index out of range (2).  Must be >= 0 and <= 1) EArgumentOutOfRangeException(String index out of range (2).  Must be >= 0 and <= 1) EArgumentOutOfRangeException(String index out of range (2).  Must be >= 0 and <= 1) EArgumentOutOfRangeException(String index out of range (2).  Must be >= 0 and <= 1)
empty 
  -1: EArgumentOutOfRangeException(String index out of range (-1).  Must be >= 0 and <= -1) EArgumentOutOfRangeException(String index out of range (-1).  Must be >= 0 and <= -1) EArgumentOutOfRangeException(String index out of range (-1).  Must be >= 0 and <= -1) EArgumentOutOfRangeException(String index out of range (-1).  Must be >= 0 and <= -1) EArgumentOutOfRangeException(String index out of range (-1).  Must be >= 0 and <= -1) EArgumentOutOfRangeException(String index out of range (-1).  Must be >= 0 and <= -1)
  0: EArgumentOutOfRangeException(String index out of range (0).  Must be >= 0 and <= -1) EArgumentOutOfRangeException(String index out of range (0).  Must be >= 0 and <= -1) EArgumentOutOfRangeException(String index out of range (0).  Must be >= 0 and <= -1) EArgumentOutOfRangeException(String index out of range (0).  Must be >= 0 and <= -1) EArgumentOutOfRangeException(String index out of range (0).  Must be >= 0 and <= -1) EArgumentOutOfRangeException(String index out of range (0).  Must be >= 0 and <= -1)
from 1
  0: EArgumentOutOfRangeException(String index out of range (0).  Must be >= 1 and <= 4) EArgumentOutOfRangeException(String index out of range (-1).  Must be >= 0 and <= 3) EArgumentOutOfRangeException(String index out of range (0).  Must be >= 1 and <= 4) EArgumentOutOfRangeException(String index out of range (0).  Must be >= 1 and <= 4)
  1: Tf 000061 T5 000061
  2: TT 010400 T9 010400
  3: EArgumentOutOfRangeException(Low surrogate char without a preceding high surrogate char at index: 2. Check that the string is encoded properly) EArgumentOutOfRangeException(Low surrogate char without a preceding high surrogate char at index: 2. Check that the string is encoded properly) EArgumentOutOfRangeException(Low surrogate char without a preceding high surrogate char at index: 2. Check that the string is encoded properly) EArgumentOutOfRangeException(Low surrogate char without a preceding high surrogate char at index: 2. Check that the string is encoded properly)
  4: ff 00002E f21 00002E
  5: EArgumentOutOfRangeException(String index out of range (5).  Must be >= 1 and <= 4) EArgumentOutOfRangeException(String index out of range (4).  Must be >= 0 and <= 3) EArgumentOutOfRangeException(String index out of range (5).  Must be >= 1 and <= 4) EArgumentOutOfRangeException(String index out of range (5).  Must be >= 1 and <= 4)
Char.ToUpper(S) 0053.0054.0052.0041.00DF.0045.0020.01C5.0020.03A3.0020.D801.DC00.0020.D801.DC00.
Char.ToLower(S) 0073.0074.0072.0061.00DF.0065.0020.01C5.0020.03C3.0020.D801.DC28.0020.D801.DC28.
Char.ToUpper('x') 0058. C.ToUpper('xyz') 0058.0059.005A.
TCharacter.ToUpper(S) 0053.0054.0052.0041.00DF.0045.0020.01C5.0020.03A3.0020.D801.DC00.0020.D801.DC00. ToLower(S) 0073.0074.0072.0061.00DF.0065.0020.01C5.0020.03C3.0020.D801.DC28.0020.D801.DC28.
TCharacter.ToUpper(C) 0051 ToUpper(C) 0051 ToLower('Q') 0071 TCharacter.ToLower($10400) 010428
ConvertFromUtf32: DBFF.DFFF. EArgumentOutOfRangeException(Invalid UTF32 character value.  Must be >= 0 and <= $10FFFF, excluding surrogate pair ranges) EArgumentOutOfRangeException(Invalid UTF32 character value.  Must be >= 0 and <= $10FFFF, excluding surrogate pair ranges) EArgumentOutOfRangeException(Invalid UTF32 character value.  Must be >= 0 and <= $10FFFF, excluding surrogate pair ranges) D83D.DE00.0041.
ConvertToUtf32: 01F600 EArgumentOutOfRangeException(A valid high surrogate character is >= $D800 and <= $DBFF) EArgumentOutOfRangeException(A valid low surrogate character is >= $DC00 and <= $DFFF) 01F600 2 000079 1 01F600
IsSurrogatePair: Tf Tf
IsInArray: Tf EArgumentOutOfRangeException(String index out of range (3).  Must be >= 0 and <= 2) T
TCharacter: D800 DBFF DC00 DFFF D800 DFFF
Char of TCharacter: TT7 29TT5
*)
