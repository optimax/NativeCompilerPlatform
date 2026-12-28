program ByteStringConstantsIndexed;

{ A byte string or a short string constant indexed, as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: An Indexed Byte
  String Constant"): its bytes in its code page, a typecast's of an AnsiChar constant the AnsiChar's byte as it is in any
  code page (UTF8String(#233) the one byte $E9, of length 1), a short string's length at 0; by a constant index or a
  variable one, and the constant's length. The source is UTF-8 with a byte-order mark, and the ANSI code page 1252's,
  as the tests' machine has it. dcc64 37.0 prints the same. }

{$APPTYPE CONSOLE}

type
  TA1251 = type AnsiString(1251);
  TS10 = string[10];

const
  KA = AnsiString('xyz');
  KU = UTF8String('pq');
  KE = AnsiString(#233);
  KS: AnsiString = 'typed';

var
  AC: AnsiChar;
  C: Char;
  I: Integer;
  S: string;

begin
  AC := AnsiString(#233)[1]; WriteLn(Ord(AC));
  AC := AnsiString('abc')[2]; WriteLn(Ord(AC));
  AC := AnsiString(#128)[1]; WriteLn(Ord(AC));
  AC := KA[3]; WriteLn(Ord(AC));
  AC := KU[1]; WriteLn(Ord(AC));
  AC := KE[1]; WriteLn(Ord(AC));
  AC := UTF8String(#233)[1]; WriteLn(Ord(AC));
  WriteLn(Length(UTF8String(#233)), ' ', Length(AnsiString(#233)), ' ', Length(KE), ' ', Length(UTF8String('é')), ' ', Length(KA));
  AC := TA1251(#233)[1]; WriteLn(Ord(AC));
  AC := TA1251('й')[1]; WriteLn(Ord(AC));
  AC := RawByteString('rs')[2]; WriteLn(Ord(AC));
  AC := ShortString('short')[2]; WriteLn(Ord(AC));
  AC := ShortString(#128)[1]; WriteLn(Ord(AC));
  AC := TS10('ten')[1]; WriteLn(Ord(AC));
  WriteLn(Ord(TS10('ten')[0]));
  WriteLn(Ord(AnsiString('abc')[1]), ' ', Ord(KA[1]));
  WriteLn(SizeOf(KA[1]), ' ', SizeOf(AnsiString('abc')[1]));
  C := 'abc'[2]; WriteLn(Ord(C));
  I := 2;
  AC := KA[I]; WriteLn(Ord(AC));
  AC := AnsiString('abc')[I]; WriteLn(Ord(AC));
  AC := KS[1]; WriteLn(Ord(AC));
  if AnsiString('abc')[1] = 'a' then WriteLn('equal');
  WriteLn(Ord(UTF8String('é')[1]), ' ', Ord(AnsiString('é')[1]));
  S := UTF8String(#233); WriteLn(Length(S), ' ', Ord(S[1]));
  S := KE; WriteLn(Length(S), ' ', Ord(S[1]));
  S := AnsiString(#128); WriteLn(Length(S), ' ', Ord(S[1]));
  S := TA1251(#233); WriteLn(Length(S), ' ', Ord(S[1]));
end.

(* Output:
233
98
128
122
112
233
233
1 1 1 1 3
233
233
115
104
128
116
3
97 120
1 1
98
121
98
116
equal
233 233
1 65533
1 233
1 8364
1 1081
*)
