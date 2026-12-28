program SysUtilsHelpers;
{ SysUtils' helpers of the built-in types (TO-DO-PAS "Native Pascal: The Run-Time Library", its fourth part): string's
  IndexOf and LastIndexOf with their starts and counts, IndexOfAny and LastIndexOfAny, CountChar, LastDelimiter and
  IsDelimiter; StartsWith and EndsWith with and without case; Substring, Insert, Remove and Replace of characters and
  strings with their flags; PadLeft, PadRight and the trims of characters; QuotedString and DeQuotedString; ToUpper and
  ToLower of every letter and the class functions' ASCII ones; Split by characters and by strings, with a count and
  the options (TStringSplitOptions, a scoped enumeration); Join, Create, IsNullOrEmpty, IsNullOrWhiteSpace and Empty;
  Compare, CompareOrdinal, CompareTo and CompareText; ToCharArray, CopyTo and GetHashCode; the conversions both ways;
  the integer types' helpers (their bounds, sizes, hexadecimal, Parse and TryParse, StrToUInt and StrToUInt64), the
  real types' (their constants, NaN and the infinities, ToString in a format, Parse and TryParse), Boolean's
  (ToString with TUseBoolStrs, whose True and False leave Boolean's alone), ByteBool's, WordBool's and LongBool's; GUIDs'
  text both ways (EConvertError for a bad digit), IsEqualGUID, and TGUIDHelper's Create of a text, of 16 bytes and of
  the parts, Empty, ToByteArray (D1, D2 and D3 from their low bytes) and ToString. }
uses
  SysUtils;

var
  S: string;
  Chars: TArray<Char>;
  Buffer: array[0..5] of Char;
  B: Byte;
  I: Integer;
  N: NativeInt;
  U64: UInt64;
  C: Cardinal;
  D: Double;
  Sg: Single;
  E: Extended;
  Bool: Boolean;
  G, H: TGUID;
  GuidBytes: TBytes;
  LB: LongBool;
  WB: WordBool;
  NoStrings: TArray<string>;

procedure Show(const A: TArray<string>);
var
  Part: string;
begin
  Write(Length(A));
  for Part in A do
    Write(' [', Part, ']');
  WriteLn;
end;

begin
  S := 'Hello, World';
  WriteLn(S.IndexOf('o'), ' ', S.IndexOf('o', 5), ' ', S.IndexOf('o', 5, 3), ' ', S.IndexOf('World'), ' ', S.IndexOf('xyz'), ' ', S.IndexOf(''), ' ', S.LastIndexOf('o'), ' ', S.LastIndexOf('o', 7), ' ', S.LastIndexOf('l', 11, 2), ' ', S.LastIndexOf('Hello'), ' ', S.LastIndexOf('o, W', 6), ' ', S.LastIndexOf('o, W', 7));
  WriteLn(S.IndexOfAny([',', ' ']), ' ', S.IndexOfAny(['o', 'r'], 5), ' ', S.LastIndexOfAny(['l', 'H']), ' ', S.LastIndexOfAny(['l', 'H'], 9), ' ', S.LastIndexOfAny(['e'], 9, 3), ' ', S.CountChar('l'), ' ', S.Contains('lo, W'), ' ', S.LastDelimiter(', '), ' ', S.IsDelimiter(',', 5), ' ', S.IsDelimiter(',', 12));
  WriteLn(S.StartsWith('hello'), ' ', S.StartsWith('hello', True), ' ', S.EndsWith('WORLD', True), ' ', S.EndsWith('World'), ' ', string.StartsText('HE', S), ' ', string.EndsText('xWorld', S), ' ', S.Equals('Hello, World'), ' ', string.Equals('a', 'A'));
  WriteLn(S.Substring(7), '|', S.Substring(0, 5), '|', S.Insert(5, '!!'), '|', S.Remove(5), '|', S.Remove(5, 2), '|', S.Replace('l', 'L'), '|', S.Replace('o', '0', []), '|', S.Replace('WORLD', 'There', [rfIgnoreCase]), '|', S.Replace(', ', '-'));
  WriteLn('[', 'ab'.PadLeft(5), '][', 'ab'.PadRight(5, '*'), '][', 'abcdef'.PadLeft(3), '][', '  ab  '.Trim, '][', '  ab  '.TrimLeft, '][', '  ab  '.TrimRight, '][', 'xxabyx'.Trim(['x', 'y']), '][', 'xxabyx'.TrimLeft(['x']), '][', 'xxabyx'.TrimRight(['x', 'y']), ']');
  WriteLn('it''s'.QuotedString, ' ', 'a"b'.QuotedString('"'), ' ', '''it''''s'''.DeQuotedString, ' ', '"a""b"'.DeQuotedString('"'), ' ', 'plain'.DeQuotedString, ' ', 'ÄbC'.ToUpper, ' ', 'ÄbC'.ToLower, ' ', 'ÄbC'.ToUpperInvariant, ' ', string.UpperCase('äb'), ' ', string.LowerCase('ÄB'));
  Show('a,b,,c,'.Split([',']));
  Show('a,b,,c,'.Split([','], TStringSplitOptions.ExcludeEmpty));
  Show('a,b,,c,'.Split([','], TStringSplitOptions.ExcludeLastEmpty));
  Show('a,b,,c,'.Split([','], 2));
  Show('a; b;c'.Split(['; ', ';']));
  Show('one--two-three'.Split(['--', '-'], 5, TStringSplitOptions.None));
  Show(''.Split([',']));
  WriteLn(string.Join(', ', TArray<string>.Create('a', 'b', 'c')), '|', string.Join('-', ['a', 'b', 'c', 'd'], 1, 2), '|', string.Join(',', NoStrings), '|', string.Create('*', 3), '|', string.Create(['x', 'y', 'z']), '|', string.Create(['x', 'y', 'z'], 1, 2), '|', string.IsNullOrEmpty(''), ' ', string.IsNullOrWhiteSpace(' '#9), ' ', string.IsNullOrWhiteSpace(' a'), '|', string.Empty.IsEmpty);
  WriteLn(string.Compare('a', 'B'), ' ', string.Compare('a', 'A', True), ' ', string.CompareOrdinal('a', 'B') > 0, ' ', 'abc'.CompareTo('abd'), ' ', string.CompareText('ABC', 'abd'), ' ', string.Compare('xabc', 1, 'abd', 0, 2));
  Chars := 'abc'.ToCharArray;
  Write(Length(Chars), Chars[0], Chars[2], ' ', Length('abcdef'.ToCharArray(2, 3)), ' ');
  for I := 0 to 5 do
    Buffer[I] := '.';
  'World'.CopyTo(1, Buffer, 2, 3);
  for I := 0 to 5 do
    Write(Buffer[I]);
  WriteLn(' ', 'abc'.GetHashCode = 'abc'.GetHashCode, ' ', 'abc'.GetHashCode <> 'abd'.GetHashCode, ' ', 'abc'.Chars[1], ' ', 'abc'.Length);
  WriteLn('42'.ToInteger + 1, ' ', '-9000000000'.ToInt64, ' ', '2.5'.ToDouble:0:2, ' ', 'true'.ToBoolean, ' ', string.ToInteger('$FF'), ' ', string.Parse(7), string.Parse(True), string.Parse(Int64(-3)), ' ', string.Parse(1.5));

  B := 200;
  I := -2;
  WriteLn(B.ToString, ' ', B.ToHexString, ' ', B.ToHexString(4), ' ', I.ToHexString, ' ', ShortInt(-1).ToHexString, ' ', Int64(-1).ToHexString, ' ', Word(4660).ToHexString, ' ', I.ToBoolean, ' ', Integer(0).ToBoolean, ' ', I.ToDouble:0:1);
  WriteLn(Integer.MaxValue, ' ', Integer.MinValue, ' ', Byte.MaxValue, ' ', ShortInt.MinValue, ' ', Int64.MaxValue, ' ', UInt64.MaxValue, ' ', Cardinal.MaxValue, ' ', Word.Size, ' ', Int64.Size, ' ', NativeInt.Size, ' ', Integer.ToString(-5), ' ', Cardinal.ToString(4000000000), ' ', UInt64.ToString(18446744073709551615));
  WriteLn(Integer.Parse('123'), ' ', Integer.TryParse('12x', I), ' ', Integer.TryParse(' 77 ', I), I, ' ', Byte.Parse('255'), ' ', Cardinal.Parse('4294967295'), ' ', Cardinal.TryParse('4294967296', C), ' ', Cardinal.TryParse('-1', C), ' ', UInt64.Parse('18446744073709551615'), ' ', UInt64.TryParse('18446744073709551616', U64), ' ', Int64.Parse('$7FFFFFFFFFFFFFFF'), ' ', NativeInt.TryParse('-5', N), N);
  WriteLn(StrToUInt64Def('x', 9), ' ', StrToUIntDef('70000', 1), ' ', StrToUInt('0x10'), ' ', TryStrToUInt64('+12', U64), U64);
  try
    Cardinal.Parse('-1');
  except
    on Ex: EConvertError do
      WriteLn(Ex.Message);
  end;

  D := 1.5;
  Sg := 0.25;
  E := -2.5;
  WriteLn(D.ToString, ' ', Sg.ToString, ' ', E.ToString, ' ', D.ToString(ffFixed, 15, 3), ' ', Double.NaN.IsNan, ' ', D.IsNan, ' ', Double.PositiveInfinity.IsInfinity, ' ', Double.IsNegativeInfinity(Double.NegativeInfinity), ' ', Single.IsPositiveInfinity(Single.MaxValue), ' ', Double.Size, ' ', Single.Size, ' ', Extended.Size);
  WriteLn(Double.Parse('1E3'):0:0, ' ', Double.TryParse('x', D), ' ', Single.TryParse('0.5', Sg), Sg:0:2, ' ', Extended.TryParse('-0.125', E), E:0:3, ' ', Double.ToString(0.1), ' ', Double.MaxValue > 1E308, ' ', Double.Epsilon > 0, ' ', Double.Epsilon / 2 = 0, ' ', Single.MinValue < -3E38);

  Bool := True;
  WriteLn(Bool.ToString, ' ', Bool.ToString(TUseBoolStrs.True), ' ', False.ToString(TUseBoolStrs.True), ' ', Boolean.ToString(False), ' ', Bool.ToInteger, ' ', Boolean.Size, ' ', Boolean.Parse('-1'), ' ', Boolean.TryToParse('maybe', Bool), ' ', Boolean.TryToParse('false', Bool), Bool);
  LB := True;
  WB := False;
  WriteLn(LB.ToString, ' ', LB.ToInteger, ' ', WB.ToString(TUseBoolStrs.True), ' ', WB.ToInteger, ' ', LongBool.Size, ' ', WordBool.Size, ' ', ByteBool.Size, ' ', ByteBool.Parse('true'), ' ', LongBool.ToString(True, TUseBoolStrs.True));

  G := StringToGUID('{00112233-4455-6677-8899-aabbccddeeff}');
  GuidBytes := G.ToByteArray;
  H := TGUID.Create(GuidBytes);
  WriteLn(GUIDToString(G), ' ', IsEqualGUID(G, H), ' ', Length(GuidBytes), ' ', GuidBytes[0], ' ', GuidBytes[3], ' ', GuidBytes[4], ' ', GuidBytes[7], ' ', GuidBytes[15], ' ', IsEqualGUID(G, TGUID.Empty));
  WriteLn(TGUID.Create($12345678, $9ABC, $DEF0, 1, 2, 3, 4, 5, 6, 7, 8).ToString, ' ', TGUID.Empty.ToString, ' ', TGUID.Create('{12345678-9ABC-DEF0-0102-030405060708}').D4[7]);
  try
    StringToGUID('{00112233-4455-6677-8899-AABBCCDDEEFG}');
  except
    on Ex: EConvertError do
      WriteLn(Ex.Message);
  end;
end.

(* Output:
4 8 -1 7 -1 -1 8 4 10 0 -1 4
5 8 10 3 -1 3 TRUE 6 TRUE FALSE
FALSE TRUE TRUE TRUE TRUE FALSE TRUE FALSE
World|Hello|Hello!!, World|Hello|HelloWorld|HeLLo, WorLd|Hell0, World|Hello, There|Hello-World
[   ab][ab***][abcdef][ab][ab  ][  ab][ab][abyx][xxab]
'it''s' "a""b" it's a"b plain ÄBC äbc ÄBC äB Äb
5 [a] [b] [] [c] []
3 [a] [b] [c]
4 [a] [b] [] [c]
2 [a] [b]
3 [a] [b] [c]
3 [one] [two] [three]
0
a, b, c|b-c||***|xyz|yz|TRUE TRUE FALSE|TRUE
-1 0 TRUE -1 -1 0
3ac 3 ..orl. TRUE TRUE b 3
43 -9000000000 2.50 TRUE 255 7-1-3 1.5
200 C8 00C8 FFFFFFFE FF FFFFFFFFFFFFFFFF 1234 TRUE FALSE -2.0
2147483647 -2147483648 255 -128 9223372036854775807 18446744073709551615 4294967295 2 8 8 -5 4000000000 18446744073709551615
123 FALSE FALSE77 255 4294967295 FALSE FALSE 18446744073709551615 FALSE 9223372036854775807 TRUE-5
9 70000 16 TRUE12
'-1' is not a valid integer value for Cardinal type
1.5 0.25 -2.5 1.500 TRUE FALSE TRUE TRUE FALSE 8 4 8
1000 FALSE TRUE0.50 TRUE-0.125 0.1 TRUE TRUE TRUE TRUE
-1 True False 0 1 1 TRUE FALSE TRUEFALSE
-1 1 False 0 4 2 1 TRUE True
{00112233-4455-6677-8899-AABBCCDDEEFF} TRUE 16 51 0 85 102 255 FALSE
{12345678-9ABC-DEF0-0102-030405060708} {00000000-0000-0000-0000-000000000000} 8
'{00112233-4455-6677-8899-AABBCCDDEEFG}' is not a valid GUID value
*)
