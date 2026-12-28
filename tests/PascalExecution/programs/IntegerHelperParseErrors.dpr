program IntegerHelperParseErrors;
{ The integer helpers' Parse and TryParse (TO-DO-PAS "Native Pascal: Byte.Parse and Integer.Parse Errors as dcc64's"),
  as dcc64 37.0's program runs them: Parse's EConvertError names the type ("'258' is not a valid integer value for Byte
  type", NativeInt's Int64, NativeUInt's UInt64); a Byte, a ShortInt, a SmallInt and a Word are read as an Integer is
  ('$FFFFFFFF' -1), a Cardinal as an Int64 is, each refusing a value beyond its range, TryParse leaving its variable as
  it was; Integer's, Int64's and UInt64's TryParse give Val's value where they fail. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

const
  Texts: array[0..29] of string = ('5', '127', '128', '-128', '-129', '255', '256', '258', '-1', '32767', '32768',
    '-32769', '65536', '2147483648', '-2147483649', '4294967296', '9223372036854775808', '18446744073709551616',
    'abc', '', ' 12', '$FF', '$FFFFFFFF', '$FFFFFFFFFFFFFFFF', '$80000000', '-0', '-$1', '$FFFF', '-$80', '0x10');

var
  I: Integer;
  B: Byte;
  SI: ShortInt;
  SM: SmallInt;
  W: Word;
  C: Cardinal;
  N: Integer;
  L: Int64;
  U: UInt64;
  NI: NativeInt;
  NU: NativeUInt;

procedure Fail(const What: string; E: Exception);
begin
  Write(' ', What, ' ', E.ClassName, ': ', E.Message);
end;

begin
  for I := Low(Texts) to High(Texts) do
  begin
    Write('[', Texts[I], ']');
    try Write(' B ', Byte.Parse(Texts[I])); except on E: Exception do Fail('B', E); end;
    try Write(' SI ', ShortInt.Parse(Texts[I])); except on E: Exception do Fail('SI', E); end;
    try Write(' SM ', SmallInt.Parse(Texts[I])); except on E: Exception do Fail('SM', E); end;
    try Write(' W ', Word.Parse(Texts[I])); except on E: Exception do Fail('W', E); end;
    try Write(' C ', Cardinal.Parse(Texts[I])); except on E: Exception do Fail('C', E); end;
    try Write(' N ', Integer.Parse(Texts[I])); except on E: Exception do Fail('N', E); end;
    try Write(' L ', Int64.Parse(Texts[I])); except on E: Exception do Fail('L', E); end;
    try Write(' U ', UInt64.Parse(Texts[I])); except on E: Exception do Fail('U', E); end;
    try Write(' NI ', NativeInt.Parse(Texts[I])); except on E: Exception do Fail('NI', E); end;
    try Write(' NU ', NativeUInt.Parse(Texts[I])); except on E: Exception do Fail('NU', E); end;
    WriteLn;
    B := 7; SI := 7; SM := 7; W := 7; C := 7; N := 7; L := 7; U := 7; NI := 7; NU := 7;
    Write('  try');
    Write(' B ', Byte.TryParse(Texts[I], B), ' ', B);
    Write(' SI ', ShortInt.TryParse(Texts[I], SI), ' ', SI);
    Write(' SM ', SmallInt.TryParse(Texts[I], SM), ' ', SM);
    Write(' W ', Word.TryParse(Texts[I], W), ' ', W);
    Write(' C ', Cardinal.TryParse(Texts[I], C), ' ', C);
    Write(' N ', Integer.TryParse(Texts[I], N), ' ', N);
    Write(' L ', Int64.TryParse(Texts[I], L), ' ', L);
    Write(' U ', UInt64.TryParse(Texts[I], U), ' ', U);
    Write(' NI ', NativeInt.TryParse(Texts[I], NI), ' ', NI);
    Write(' NU ', NativeUInt.TryParse(Texts[I], NU), ' ', NU);
    WriteLn;
  end;
end.

(* Output:
[5] B 5 SI 5 SM 5 W 5 C 5 N 5 L 5 U 5 NI 5 NU 5
  try B TRUE 5 SI TRUE 5 SM TRUE 5 W TRUE 5 C TRUE 5 N TRUE 5 L TRUE 5 U TRUE 5 NI TRUE 5 NU TRUE 5
[127] B 127 SI 127 SM 127 W 127 C 127 N 127 L 127 U 127 NI 127 NU 127
  try B TRUE 127 SI TRUE 127 SM TRUE 127 W TRUE 127 C TRUE 127 N TRUE 127 L TRUE 127 U TRUE 127 NI TRUE 127 NU TRUE 127
[128] B 128 SI  SI EConvertError: '128' is not a valid integer value for ShortInt type SM 128 W 128 C 128 N 128 L 128 U 128 NI 128 NU 128
  try B TRUE 128 SI FALSE 7 SM TRUE 128 W TRUE 128 C TRUE 128 N TRUE 128 L TRUE 128 U TRUE 128 NI TRUE 128 NU TRUE 128
[-128] B  B EConvertError: '-128' is not a valid integer value for Byte type SI -128 SM -128 W  W EConvertError: '-128' is not a valid integer value for Word type C  C EConvertError: '-128' is not a valid integer value for Cardinal type N -128 L -128 U  U EConvertError: '-128' is not a valid integer value for UInt64 type NI -128 NU  NU EConvertError: '-128' is not a valid integer value for UInt64 type
  try B FALSE 7 SI TRUE -128 SM TRUE -128 W FALSE 7 C FALSE 7 N TRUE -128 L TRUE -128 U FALSE 0 NI TRUE -128 NU FALSE 0
[-129] B  B EConvertError: '-129' is not a valid integer value for Byte type SI  SI EConvertError: '-129' is not a valid integer value for ShortInt type SM -129 W  W EConvertError: '-129' is not a valid integer value for Word type C  C EConvertError: '-129' is not a valid integer value for Cardinal type N -129 L -129 U  U EConvertError: '-129' is not a valid integer value for UInt64 type NI -129 NU  NU EConvertError: '-129' is not a valid integer value for UInt64 type
  try B FALSE 7 SI FALSE 7 SM TRUE -129 W FALSE 7 C FALSE 7 N TRUE -129 L TRUE -129 U FALSE 0 NI TRUE -129 NU FALSE 0
[255] B 255 SI  SI EConvertError: '255' is not a valid integer value for ShortInt type SM 255 W 255 C 255 N 255 L 255 U 255 NI 255 NU 255
  try B TRUE 255 SI FALSE 7 SM TRUE 255 W TRUE 255 C TRUE 255 N TRUE 255 L TRUE 255 U TRUE 255 NI TRUE 255 NU TRUE 255
[256] B  B EConvertError: '256' is not a valid integer value for Byte type SI  SI EConvertError: '256' is not a valid integer value for ShortInt type SM 256 W 256 C 256 N 256 L 256 U 256 NI 256 NU 256
  try B FALSE 7 SI FALSE 7 SM TRUE 256 W TRUE 256 C TRUE 256 N TRUE 256 L TRUE 256 U TRUE 256 NI TRUE 256 NU TRUE 256
[258] B  B EConvertError: '258' is not a valid integer value for Byte type SI  SI EConvertError: '258' is not a valid integer value for ShortInt type SM 258 W 258 C 258 N 258 L 258 U 258 NI 258 NU 258
  try B FALSE 7 SI FALSE 7 SM TRUE 258 W TRUE 258 C TRUE 258 N TRUE 258 L TRUE 258 U TRUE 258 NI TRUE 258 NU TRUE 258
[-1] B  B EConvertError: '-1' is not a valid integer value for Byte type SI -1 SM -1 W  W EConvertError: '-1' is not a valid integer value for Word type C  C EConvertError: '-1' is not a valid integer value for Cardinal type N -1 L -1 U  U EConvertError: '-1' is not a valid integer value for UInt64 type NI -1 NU  NU EConvertError: '-1' is not a valid integer value for UInt64 type
  try B FALSE 7 SI TRUE -1 SM TRUE -1 W FALSE 7 C FALSE 7 N TRUE -1 L TRUE -1 U FALSE 0 NI TRUE -1 NU FALSE 0
[32767] B  B EConvertError: '32767' is not a valid integer value for Byte type SI  SI EConvertError: '32767' is not a valid integer value for ShortInt type SM 32767 W 32767 C 32767 N 32767 L 32767 U 32767 NI 32767 NU 32767
  try B FALSE 7 SI FALSE 7 SM TRUE 32767 W TRUE 32767 C TRUE 32767 N TRUE 32767 L TRUE 32767 U TRUE 32767 NI TRUE 32767 NU TRUE 32767
[32768] B  B EConvertError: '32768' is not a valid integer value for Byte type SI  SI EConvertError: '32768' is not a valid integer value for ShortInt type SM  SM EConvertError: '32768' is not a valid integer value for SmallInt type W 32768 C 32768 N 32768 L 32768 U 32768 NI 32768 NU 32768
  try B FALSE 7 SI FALSE 7 SM FALSE 7 W TRUE 32768 C TRUE 32768 N TRUE 32768 L TRUE 32768 U TRUE 32768 NI TRUE 32768 NU TRUE 32768
[-32769] B  B EConvertError: '-32769' is not a valid integer value for Byte type SI  SI EConvertError: '-32769' is not a valid integer value for ShortInt type SM  SM EConvertError: '-32769' is not a valid integer value for SmallInt type W  W EConvertError: '-32769' is not a valid integer value for Word type C  C EConvertError: '-32769' is not a valid integer value for Cardinal type N -32769 L -32769 U  U EConvertError: '-32769' is not a valid integer value for UInt64 type NI -32769 NU  NU EConvertError: '-32769' is not a valid integer value for UInt64 type
  try B FALSE 7 SI FALSE 7 SM FALSE 7 W FALSE 7 C FALSE 7 N TRUE -32769 L TRUE -32769 U FALSE 0 NI TRUE -32769 NU FALSE 0
[65536] B  B EConvertError: '65536' is not a valid integer value for Byte type SI  SI EConvertError: '65536' is not a valid integer value for ShortInt type SM  SM EConvertError: '65536' is not a valid integer value for SmallInt type W  W EConvertError: '65536' is not a valid integer value for Word type C 65536 N 65536 L 65536 U 65536 NI 65536 NU 65536
  try B FALSE 7 SI FALSE 7 SM FALSE 7 W FALSE 7 C TRUE 65536 N TRUE 65536 L TRUE 65536 U TRUE 65536 NI TRUE 65536 NU TRUE 65536
[2147483648] B  B EConvertError: '2147483648' is not a valid integer value for Byte type SI  SI EConvertError: '2147483648' is not a valid integer value for ShortInt type SM  SM EConvertError: '2147483648' is not a valid integer value for SmallInt type W  W EConvertError: '2147483648' is not a valid integer value for Word type C 2147483648 N  N EConvertError: '2147483648' is not a valid integer value for Integer type L 2147483648 U 2147483648 NI 2147483648 NU 2147483648
  try B FALSE 7 SI FALSE 7 SM FALSE 7 W FALSE 7 C TRUE 2147483648 N FALSE -2147483648 L TRUE 2147483648 U TRUE 2147483648 NI TRUE 2147483648 NU TRUE 2147483648
[-2147483649] B  B EConvertError: '-2147483649' is not a valid integer value for Byte type SI  SI EConvertError: '-2147483649' is not a valid integer value for ShortInt type SM  SM EConvertError: '-2147483649' is not a valid integer value for SmallInt type W  W EConvertError: '-2147483649' is not a valid integer value for Word type C  C EConvertError: '-2147483649' is not a valid integer value for Cardinal type N  N EConvertError: '-2147483649' is not a valid integer value for Integer type L -2147483649 U  U EConvertError: '-2147483649' is not a valid integer value for UInt64 type NI -2147483649 NU  NU EConvertError: '-2147483649' is not a valid integer value for UInt64 type
  try B FALSE 7 SI FALSE 7 SM FALSE 7 W FALSE 7 C FALSE 7 N FALSE 2147483647 L TRUE -2147483649 U FALSE 0 NI TRUE -2147483649 NU FALSE 0
[4294967296] B  B EConvertError: '4294967296' is not a valid integer value for Byte type SI  SI EConvertError: '4294967296' is not a valid integer value for ShortInt type SM  SM EConvertError: '4294967296' is not a valid integer value for SmallInt type W  W EConvertError: '4294967296' is not a valid integer value for Word type C  C EConvertError: '4294967296' is not a valid integer value for Cardinal type N  N EConvertError: '4294967296' is not a valid integer value for Integer type L 4294967296 U 4294967296 NI 4294967296 NU 4294967296
  try B FALSE 7 SI FALSE 7 SM FALSE 7 W FALSE 7 C FALSE 7 N FALSE 429496729 L TRUE 4294967296 U TRUE 4294967296 NI TRUE 4294967296 NU TRUE 4294967296
[9223372036854775808] B  B EConvertError: '9223372036854775808' is not a valid integer value for Byte type SI  SI EConvertError: '9223372036854775808' is not a valid integer value for ShortInt type SM  SM EConvertError: '9223372036854775808' is not a valid integer value for SmallInt type W  W EConvertError: '9223372036854775808' is not a valid integer value for Word type C  C EConvertError: '9223372036854775808' is not a valid integer value for Cardinal type N  N EConvertError: '9223372036854775808' is not a valid integer value for Integer type L  L EConvertError: '9223372036854775808' is not a valid integer value for Int64 type U 9223372036854775808 NI  NI EConvertError: '9223372036854775808' is not a valid integer value for Int64 type NU 9223372036854775808
  try B FALSE 7 SI FALSE 7 SM FALSE 7 W FALSE 7 C FALSE 7 N FALSE 922337203 L FALSE -9223372036854775808 U TRUE 9223372036854775808 NI FALSE -9223372036854775808 NU TRUE 9223372036854775808
[18446744073709551616] B  B EConvertError: '18446744073709551616' is not a valid integer value for Byte type SI  SI EConvertError: '18446744073709551616' is not a valid integer value for ShortInt type SM  SM EConvertError: '18446744073709551616' is not a valid integer value for SmallInt type W  W EConvertError: '18446744073709551616' is not a valid integer value for Word type C  C EConvertError: '18446744073709551616' is not a valid integer value for Cardinal type N  N EConvertError: '18446744073709551616' is not a valid integer value for Integer type L  L EConvertError: '18446744073709551616' is not a valid integer value for Int64 type U  U EConvertError: '18446744073709551616' is not a valid integer value for UInt64 type NI  NI EConvertError: '18446744073709551616' is not a valid integer value for Int64 type NU  NU EConvertError: '18446744073709551616' is not a valid integer value for UInt64 type
  try B FALSE 7 SI FALSE 7 SM FALSE 7 W FALSE 7 C FALSE 7 N FALSE 1844674407 L FALSE 1844674407370955161 U FALSE 1844674407370955161 NI FALSE 1844674407370955161 NU FALSE 1844674407370955161
[abc] B  B EConvertError: 'abc' is not a valid integer value for Byte type SI  SI EConvertError: 'abc' is not a valid integer value for ShortInt type SM  SM EConvertError: 'abc' is not a valid integer value for SmallInt type W  W EConvertError: 'abc' is not a valid integer value for Word type C  C EConvertError: 'abc' is not a valid integer value for Cardinal type N  N EConvertError: 'abc' is not a valid integer value for Integer type L  L EConvertError: 'abc' is not a valid integer value for Int64 type U  U EConvertError: 'abc' is not a valid integer value for UInt64 type NI  NI EConvertError: 'abc' is not a valid integer value for Int64 type NU  NU EConvertError: 'abc' is not a valid integer value for UInt64 type
  try B FALSE 7 SI FALSE 7 SM FALSE 7 W FALSE 7 C FALSE 7 N FALSE 0 L FALSE 0 U FALSE 0 NI FALSE 0 NU FALSE 0
[] B  B EConvertError: '' is not a valid integer value for Byte type SI  SI EConvertError: '' is not a valid integer value for ShortInt type SM  SM EConvertError: '' is not a valid integer value for SmallInt type W  W EConvertError: '' is not a valid integer value for Word type C  C EConvertError: '' is not a valid integer value for Cardinal type N  N EConvertError: '' is not a valid integer value for Integer type L  L EConvertError: '' is not a valid integer value for Int64 type U  U EConvertError: '' is not a valid integer value for UInt64 type NI  NI EConvertError: '' is not a valid integer value for Int64 type NU  NU EConvertError: '' is not a valid integer value for UInt64 type
  try B FALSE 7 SI FALSE 7 SM FALSE 7 W FALSE 7 C FALSE 7 N FALSE 0 L FALSE 0 U FALSE 0 NI FALSE 0 NU FALSE 0
[ 12] B 12 SI 12 SM 12 W 12 C 12 N 12 L 12 U 12 NI 12 NU 12
  try B TRUE 12 SI TRUE 12 SM TRUE 12 W TRUE 12 C TRUE 12 N TRUE 12 L TRUE 12 U TRUE 12 NI TRUE 12 NU TRUE 12
[$FF] B 255 SI  SI EConvertError: '$FF' is not a valid integer value for ShortInt type SM 255 W 255 C 255 N 255 L 255 U 255 NI 255 NU 255
  try B TRUE 255 SI FALSE 7 SM TRUE 255 W TRUE 255 C TRUE 255 N TRUE 255 L TRUE 255 U TRUE 255 NI TRUE 255 NU TRUE 255
[$FFFFFFFF] B  B EConvertError: '$FFFFFFFF' is not a valid integer value for Byte type SI -1 SM -1 W  W EConvertError: '$FFFFFFFF' is not a valid integer value for Word type C 4294967295 N -1 L 4294967295 U 4294967295 NI 4294967295 NU 4294967295
  try B FALSE 7 SI TRUE -1 SM TRUE -1 W FALSE 7 C TRUE 4294967295 N TRUE -1 L TRUE 4294967295 U TRUE 4294967295 NI TRUE 4294967295 NU TRUE 4294967295
[$FFFFFFFFFFFFFFFF] B  B EConvertError: '$FFFFFFFFFFFFFFFF' is not a valid integer value for Byte type SI  SI EConvertError: '$FFFFFFFFFFFFFFFF' is not a valid integer value for ShortInt type SM  SM EConvertError: '$FFFFFFFFFFFFFFFF' is not a valid integer value for SmallInt type W  W EConvertError: '$FFFFFFFFFFFFFFFF' is not a valid integer value for Word type C  C EConvertError: '$FFFFFFFFFFFFFFFF' is not a valid integer value for Cardinal type N  N EConvertError: '$FFFFFFFFFFFFFFFF' is not a valid integer value for Integer type L -1 U 18446744073709551615 NI -1 NU 18446744073709551615
  try B FALSE 7 SI FALSE 7 SM FALSE 7 W FALSE 7 C FALSE 7 N FALSE -1 L TRUE -1 U TRUE 18446744073709551615 NI TRUE -1 NU TRUE 18446744073709551615
[$80000000] B  B EConvertError: '$80000000' is not a valid integer value for Byte type SI  SI EConvertError: '$80000000' is not a valid integer value for ShortInt type SM  SM EConvertError: '$80000000' is not a valid integer value for SmallInt type W  W EConvertError: '$80000000' is not a valid integer value for Word type C 2147483648 N -2147483648 L 2147483648 U 2147483648 NI 2147483648 NU 2147483648
  try B FALSE 7 SI FALSE 7 SM FALSE 7 W FALSE 7 C TRUE 2147483648 N TRUE -2147483648 L TRUE 2147483648 U TRUE 2147483648 NI TRUE 2147483648 NU TRUE 2147483648
[-0] B 0 SI 0 SM 0 W 0 C 0 N 0 L 0 U 0 NI 0 NU 0
  try B TRUE 0 SI TRUE 0 SM TRUE 0 W TRUE 0 C TRUE 0 N TRUE 0 L TRUE 0 U TRUE 0 NI TRUE 0 NU TRUE 0
[-$1] B  B EConvertError: '-$1' is not a valid integer value for Byte type SI -1 SM -1 W  W EConvertError: '-$1' is not a valid integer value for Word type C  C EConvertError: '-$1' is not a valid integer value for Cardinal type N -1 L -1 U  U EConvertError: '-$1' is not a valid integer value for UInt64 type NI -1 NU  NU EConvertError: '-$1' is not a valid integer value for UInt64 type
  try B FALSE 7 SI TRUE -1 SM TRUE -1 W FALSE 7 C FALSE 7 N TRUE -1 L TRUE -1 U FALSE 0 NI TRUE -1 NU FALSE 0
[$FFFF] B  B EConvertError: '$FFFF' is not a valid integer value for Byte type SI  SI EConvertError: '$FFFF' is not a valid integer value for ShortInt type SM  SM EConvertError: '$FFFF' is not a valid integer value for SmallInt type W 65535 C 65535 N 65535 L 65535 U 65535 NI 65535 NU 65535
  try B FALSE 7 SI FALSE 7 SM FALSE 7 W TRUE 65535 C TRUE 65535 N TRUE 65535 L TRUE 65535 U TRUE 65535 NI TRUE 65535 NU TRUE 65535
[-$80] B  B EConvertError: '-$80' is not a valid integer value for Byte type SI -128 SM -128 W  W EConvertError: '-$80' is not a valid integer value for Word type C  C EConvertError: '-$80' is not a valid integer value for Cardinal type N -128 L -128 U  U EConvertError: '-$80' is not a valid integer value for UInt64 type NI -128 NU  NU EConvertError: '-$80' is not a valid integer value for UInt64 type
  try B FALSE 7 SI TRUE -128 SM TRUE -128 W FALSE 7 C FALSE 7 N TRUE -128 L TRUE -128 U FALSE 0 NI TRUE -128 NU FALSE 0
[0x10] B 16 SI 16 SM 16 W 16 C 16 N 16 L 16 U 16 NI 16 NU 16
  try B TRUE 16 SI TRUE 16 SM TRUE 16 W TRUE 16 C TRUE 16 N TRUE 16 L TRUE 16 U TRUE 16 NI TRUE 16 NU TRUE 16
*)
