program MaskUtils;
{ System.MaskUtils as Vcl.Mask uses it (TO-DO-PAS "Compile VCL: System.MaskUtils and System.WideStrUtils"): masks of
  dates, times, telephone numbers and codes with their fields (MaskGetFldSeparator, MaskGetMaskSave, MaskGetMaskBlank),
  each character's TMaskCharType and TMaskDirectives, the offsets of the mask and of the text both ways
  (MaskOffsetToOffset, MaskOffsetToWideOffset, OffsetToMaskOffset, IsLiteralChar), a value formatted (MaskDoFormatText,
  PadInputLiterals, FormatMaskText) forwards and reversed, and the mMsk and mDir constants; Delphi's quirks too: the
  fields found among the last four characters only, a separator elsewhere a literal, a character after a separator a
  field's wherever it is among them, \\ an escaped backslash, the case of > and < escaped or not, a space in
  PadInputLiterals' result a blank where IsLiteralChar says no literal is; FormatSettings' separators for : and /, and
  the variables DefaultBlank, MaskFieldSeparator and MaskNoSave changed; then two thousand masks of random characters
  and values, each routine's results hashed. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.MaskUtils;

const
  Masks: array[0..19] of TEditMask = (
    '!\(999\)000-0000;1;_', '!99/99/00;1;_', '!90:00:00>LL;1;_', '00000;1;_', '000\-00\-0000;0;*', '>LL<ll<>aa;0;_',
    '!>L0L 0L0;1; ', 'cccc', 'aa;bb', 'a;aa', 'x;0;_;', '0;0;;', '\\0\;0;1;#', '<\>a\<b', '!A;( :)', 'xl;A x',
    ' 0;AC1 ', '#999;1;#', ';1;_', '');
  Values: array[0..4] of string = ('', '1', '12345678901234', '(12)34-5', 'ab cD');

function TypeLetter(T: TMaskCharType): Char;
const
  Letters: array[TMaskCharType] of Char = ('n', 'l', 'i', 'd', 'm', 'o', 's', 'f');
begin
  Result := Letters[T];
end;

function DirText(D: TMaskDirectives): string;
begin
  Result := '';
  if mdReverseDir in D then Result := Result + 'R';
  if mdUpperCase in D then Result := Result + 'U';
  if mdLowerCase in D then Result := Result + 'L';
  if mdLiteralChar in D then Result := Result + 'X';
  if Result = '' then Result := '-';
end;

procedure ShowMask(const M: TEditMask);
var
  J, MaxChars, V: Integer;
  S: string;
begin
  MaxChars := MaskOffsetToOffset(M, Length(M));
  WriteLn('[', M, '] separator ', MaskGetFldSeparator(M), ', save ', MaskGetMaskSave(M), ', blank ''', MaskGetMaskBlank(M),
    ''', characters ', MaxChars, ', wide ', MaskOffsetToWideOffset(M, Length(M)));
  S := '';
  for J := 1 to Length(M) do
    S := S + ' ' + TypeLetter(MaskGetCharType(M, J)) + DirText(MaskGetCurrentDirectives(M, J)) + IntToStr(MaskOffsetToOffset(M, J));
  WriteLn('  mask:', S);
  S := '';
  for J := 0 to MaxChars + 1 do
  begin
    S := S + ' ' + IntToStr(OffsetToMaskOffset(M, J));
    if (M <> '') and IsLiteralChar(M, J) then
      S := S + '*';
  end;
  WriteLn('  text:', S);
  for V := Low(Values) to High(Values) do
    WriteLn('  ''', Values[V], ''': do [', MaskDoFormatText(M, Values[V], '#'), '] pad [', PadInputLiterals(M, Values[V], '#'),
      '] format [', FormatMaskText(M, Values[V]), ']');
end;

var
  Hash: Cardinal;
  Seed: Int64 = 20261112;

procedure HashText(const S: string);
var
  I: Integer;
begin
  for I := 1 to Length(S) do
    Hash := (Hash xor Ord(S[I])) * 16777619;
  Hash := (Hash xor 124) * 16777619;
end;

procedure HashNumber(N: Integer);
begin
  HashText(IntToStr(N));
end;

function Next(N: Integer): Integer;
begin
  Seed := (Seed * 1103515245 + 12345) and $7FFFFFFF;
  Result := (Seed shr 8) mod N;
end;

function RandomText(const Alphabet: string; MaxLen: Integer): string;
var
  I: Integer;
begin
  SetLength(Result, Next(MaxLen + 1));
  for I := 1 to Length(Result) do
    Result[I] := Alphabet[1 + Next(Length(Alphabet))];
end;

procedure HashRandomMasks;
const
  MaskChars = '099LlAaCc#:/\!<>;-() x_1';
  ValueChars = '0123456789aBz;/:-() x_\';
var
  K, J, V: Integer;
  M, Value: TMaskedText;
begin
  Hash := 2166136261;
  for K := 1 to 2000 do
  begin
    repeat
      M := RandomText(MaskChars, 14);
    until M <> '';
    HashNumber(MaskGetFldSeparator(M));
    HashNumber(Ord(MaskGetMaskSave(M)));
    HashNumber(Ord(MaskGetMaskBlank(M)));
    for J := 1 to Length(M) + 1 do
    begin
      HashNumber(Ord(MaskGetCharType(M, J)));
      HashText(DirText(MaskGetCurrentDirectives(M, J)));
      HashNumber(MaskOffsetToOffset(M, J));
    end;
    for J := 0 to MaskOffsetToOffset(M, Length(M)) + 1 do
    begin
      HashNumber(OffsetToMaskOffset(M, J));
      if M <> '' then
        HashNumber(Ord(IsLiteralChar(M, J)));
    end;
    for V := 1 to 4 do
    begin
      Value := RandomText(ValueChars, 14);
      HashText(MaskDoFormatText(M, Value, '#'));
      HashText(PadInputLiterals(M, Value, '#'));
      HashText(FormatMaskText(M, Value));
    end;
  end;
  WriteLn('random masks: ', IntToHex(Hash, 8));
end;

var
  I: Integer;
begin
  WriteLn('constants: ', mDirReverse, mDirUpperCase, mDirLowerCase, mDirLiteral, ' ', mMskAlpha, mMskAlphaOpt, mMskAlphaNum,
    mMskAlphaNumOpt, mMskAscii, mMskAsciiOpt, mMskNumeric, mMskNumericOpt, mMskNumSymOpt, ' ', mMskTimeSeparator,
    mMskDateSeparator, ' ', DefaultBlank, MaskFieldSeparator, MaskNoSave);
  for I := Low(Masks) to High(Masks) do
    ShowMask(Masks[I]);
  WriteLn('intl: ', MaskIntlLiteralToChar(':'), MaskIntlLiteralToChar('/'), MaskIntlLiteralToChar('-'));
  FormatSettings.DateSeparator := '-';
  FormatSettings.TimeSeparator := '.';
  WriteLn('intl: ', MaskIntlLiteralToChar(':'), MaskIntlLiteralToChar('/'), MaskIntlLiteralToChar('-'));
  ShowMask('!99/99/00;1;_');
  ShowMask('90:00;0;_');
  ShowMask('99\/99;1;_');
  FormatSettings.DateSeparator := '/';
  FormatSettings.TimeSeparator := ':';
  DefaultBlank := '~';
  ShowMask('000;1;');
  MaskNoSave := '1';
  ShowMask('000;1;_');
  MaskNoSave := '0';
  MaskFieldSeparator := '|';
  ShowMask('99|99|0|_');
  ShowMask('99;99;0;_');
  MaskFieldSeparator := ';';
  DefaultBlank := '_';
  HashRandomMasks;
end.

(* Output:
constants: !><\ LlAaCc09# :/ _;0
[!\(999\)000-0000;1;_] separator 17, save TRUE, blank '_', characters 13, wide 13
  mask: dR0 dR0 lRX1 oR2 oR3 oR4 dR4 lRX5 mR6 mR7 mR8 lRX9 mR10 mR11 mR12 mR13 sR13 fR13 sR13 fR13
  text: 3* 4 5 6 8* 9 10 11 12* 13 14 15 16 17 -1
  '': do [(###)###-####] pad [(###)###-####] format [(   )   -    ]
  '1': do [(###)###-###1] pad [(###)###-####] format [(   )   -    ]
  '12345678901234': do [1234(567)890-1234] pad [(###)###-####] format [(   )   -    ]
  '(12)34-5': do [(##()12)-34-5] pad [(#12)#34-###5] format [( 12) 34-   5]
  'ab cD': do [(###)##a-b cD] pad [(###)###-####] format [(   )   -    ]
[!99/99/00;1;_] separator 10, save TRUE, blank '_', characters 8, wide 8
  mask: dR0 oR1 oR2 iR3 oR4 oR5 iR6 mR7 mR8 sR8 fR8 sR8 fR8
  text: 2 3 4* 5 6 7* 8 9 10 -1
  '': do [##/##/##] pad [##/##/##] format [  /  /  ]
  '1': do [##/##/#1] pad [#1/##/##] format [ 1/  /  ]
  '12345678901234': do [1234567890/12/34] pad [34/##/##] format [34/  /  ]
  '(12)34-5': do [(12)/34/-5] pad [-5/##/##] format [-5/  /  ]
  'ab cD': do [#a/b /cD] pad [cD/##/##] format [cD/  /  ]
[!90:00:00>LL;1;_] separator 13, save TRUE, blank '_', characters 10, wide 10
  mask: dR0 oR1 mR2 iR3 mR4 mR5 iR6 mR7 mR8 dR8 mRU9 mRU10 sRU10 fRU10 sRU10 fRU10
  text: 2 3 4* 5 6 7* 8 9 11 12 13 -1
  '': do [##:##:####] pad [##:##:####] format [  :  :    ]
  '1': do [##:##:###1] pad [#1:##:####] format [ 1:  :    ]
  '12345678901234': do [12345678:90:1234] pad [34:##:####] format [34:  :    ]
  '(12)34-5': do [(1:2):34-5] pad [-5:##:####] format [-5:  :    ]
  'ab cD': do [##:#a:b cD] pad [cD:##:####] format [cD:  :    ]
[00000;1;_] separator 6, save TRUE, blank '_', characters 5, wide 5
  mask: m-1 m-2 m-3 m-4 m-5 s-5 f-5 s-5 f-5
  text: 1 2 3 4 5 6 -1
  '': do [#####] pad [#####] format [     ]
  '1': do [1####] pad [1####] format [1    ]
  '12345678901234': do [12345678901234] pad [12345] format [12345]
  '(12)34-5': do [(12)34-5] pad [(12)3] format [(12)3]
  'ab cD': do [ab cD] pad [ab#cD] format [ab cD]
[000\-00\-0000;0;*] separator 14, save FALSE, blank '*', characters 11, wide 11
  mask: m-1 m-2 m-3 d-3 lX4 m-5 m-6 d-6 lX7 m-8 m-9 m-10 m-11 s-11 f-11 s-11 f-11
  text: 1 2 3 5* 6 7 9* 10 11 12 13 14 -1
  '': do [###-##-####] pad [###-##-####] format [   -  -    ]
  '1': do [1##-##-####] pad [1##-##-####] format [1  -  -    ]
  '12345678901234': do [123-45-678901234] pad [123-##-####] format [123-45-678901234]
  '(12)34-5': do [(12-)3-4-5#] pad [(12-5#-####] format [(12-)3-4-5 ]
  'ab cD': do [ab -cD-####] pad [ab#-##-####] format [ab -cD-    ]
[>LL<ll<>aa;0;_] separator 11, save FALSE, blank '_', characters 6, wide 6
  mask: d-0 mU1 mU2 dU2 oL3 oL4 dL4 dL4 o-5 o-6 s-6 f-6 s-6 f-6
  text: 2 3 5 6 9 10 11 -1
  '': do [######] pad [######] format [      ]
  '1': do [1#####] pad [1#####] format [1     ]
  '12345678901234': do [12345678901234] pad [123456] format [12345678901234]
  '(12)34-5': do [(12)34-5] pad [(12)34] format [(12)34-5]
  'ab cD': do [ab cD#] pad [ab#cD#] format [ab cD ]
[!>L0L 0L0;1; ] separator 10, save TRUE, blank ' ', characters 7, wide 7
  mask: dR0 dR0 mRU1 mRU2 mRU3 lRUX4 mRU5 mRU6 mRU7 sRU7 fRU7 sRU7 fRU7
  text: 3 4 5 6* 7 8 9 10 -1
  '': do [### ###] pad [### ###] format [       ]
  '1': do [### ##1] pad [##1 ###] format [  1    ]
  '12345678901234': do [12345678901 234] pad [234 ###] format [234    ]
  '(12)34-5': do [(12)3 4-5] pad [4-5 ###] format [4-5    ]
  'ab cD': do [#ab  cD] pad [#ab #cD] format [ ab  cD]
[cccc] separator -1, save TRUE, blank '_', characters 4, wide 4
  mask: o-1 o-2 o-3 o-4
  text: 1 2 3 4 4 -1
  '': do [####] pad [####] format [    ]
  '1': do [1###] pad [1###] format [1   ]
  '12345678901234': do [12345678901234] pad [1234] format [1234]
  '(12)34-5': do [(12)34-5] pad [(12)] format [(12)]
  'ab cD': do [ab cD] pad [ab#c] format [ab c]
[aa;bb] separator 3, save TRUE, blank '_', characters 3, wide 3
  mask: o-1 o-2 s-2 f-2 lX3
  text: 1 2 3 4 -1
  '': do [##b] pad [##b] format [  b]
  '1': do [1#b] pad [1#b] format [1 b]
  '12345678901234': do [12b345678901234] pad [12b] format [12b]
  '(12)34-5': do [(1b2)34-5] pad [(1b] format [(1b]
  'ab cD': do [abb cD] pad [a#b] format [a b]
[a;aa] separator 2, save TRUE, blank '_', characters 2, wide 2
  mask: o-1 s-1 f-1 o-2
  text: 1 2 3 -1
  '': do [##] pad [##] format [  ]
  '1': do [1#] pad [1#] format [1 ]
  '12345678901234': do [12345678901234] pad [12] format [12]
  '(12)34-5': do [(12)34-5] pad [(1] format [(1]
  'ab cD': do [ab cD] pad [ab] format [ab]
[x;0;_;] separator 4, save TRUE, blank '_', characters 2, wide 2
  mask: lX1 lX2 f-2 s-2 f-2 s-2
  text: 1* 2* 3 -1
  '': do [x;] pad [x;] format [x;]
  '1': do [x;1] pad [x;] format [x;]
  '12345678901234': do [x;12345678901234] pad [x;] format [x;]
  '(12)34-5': do [x;(12)34-5] pad [x;] format [x;]
  'ab cD': do [x;ab cD] pad [x;] format [x;]
[0;0;;] separator 2, save TRUE, blank ';', characters 1, wide 1
  mask: m-1 s-1 f-1 s-1 s-1
  text: 1 2 -1
  '': do [#] pad [#] format [ ]
  '1': do [1] pad [1] format [1]
  '12345678901234': do [12345678901234] pad [1] format [1]
  '(12)34-5': do [(12)34-5] pad [(] format [(]
  'ab cD': do [ab cD] pad [a] format [a]
[\\0\;0;1;#] separator 7, save TRUE, blank '#', characters 4, wide 4
  mask: d-0 lX1 m-2 d-2 lX3 m-4 s-4 f-4 s-4 f-4
  text: 2* 3 5* 6 7 -1
  '': do [\#;#] pad [\#;#] format [\ ; ]
  '1': do [\1;#] pad [\#;#] format [\ ; ]
  '12345678901234': do [\1;2345678901234] pad [\#;#] format [\ ; ]
  '(12)34-5': do [\(;12)34-5] pad [\#;#] format [\ ; ]
  'ab cD': do [\a;b cD] pad [\#;#] format [\ ; ]
[<\>a\<b] separator -1, save TRUE, blank '_', characters 4, wide 4
  mask: d-0 dL0 lLX1 oU2 dU2 lUX3 lLX4
  text: 3* 4 6* 7* 7* -1
  '': do [>#<b] pad [>#<b] format [> <b]
  '1': do [>1<b] pad [>#<b] format [> <b]
  '12345678901234': do [>1<b2345678901234] pad [>#<b] format [> <b]
  '(12)34-5': do [>(<b12)34-5] pad [>#<b] format [> <b]
  'ab cD': do [>a<bb cD] pad [>#<b] format [> <b]
[!A;( :)] separator -1, save TRUE, blank '_', characters 5, wide 5
  mask: dR0 mR1 lRX2 fR2 lRX3 iR4 lRX5
  text: 2 3* 4 5* 6* 7* -1
  '': do [#; :)] pad [#;#:)] format [ ; :)]
  '1': do [1; :)] pad [1;#:)] format [1; :)]
  '12345678901234': do [12345678901234; :)] pad [4;#:)] format [4; :)]
  '(12)34-5': do [(12)34-5; :)] pad [5;#:)] format [5; :)]
  'ab cD': do [ab cD; :)] pad [D;#:)] format [D; :)]
[xl;A x] separator 3, save TRUE, blank '_', characters 4, wide 4
  mask: lX1 o-2 s-2 f-2 lX3 lX4
  text: 1* 2 3 4 5* -1
  '': do [x# x] pad [x##x] format [x  x]
  '1': do [x1 x] pad [x##x] format [x  x]
  '12345678901234': do [x1 x2345678901234] pad [x##x] format [x  x]
  '(12)34-5': do [x( x12)34-5] pad [x##x] format [x  x]
  'ab cD': do [xa xb cD] pad [x##x] format [x  x]
[ 0;AC1 ] separator -1, save TRUE, blank '_', characters 6, wide 6
  mask: lX1 m-2 lX3 f-3 m-4 lX5 lX6
  text: 1* 2 3* 4 5 6* 7* -1
  '': do [ #;#1 ] pad [ #;#1 ] format [  ; 1 ]
  '1': do [ 1;#1 ] pad [ #;#1 ] format [  ; 1 ]
  '12345678901234': do [ 1;21 345678901234] pad [ #;#1 ] format [  ; 1 ]
  '(12)34-5': do [ (;11 2)34-5] pad [ #;#1 ] format [  ; 1 ]
  'ab cD': do [ a;b1  cD] pad [ c;#1 ] format [ c; 1 ]
[#999;1;#] separator 5, save TRUE, blank '#', characters 4, wide 4
  mask: o-1 o-2 o-3 o-4 s-4 f-4 s-4 f-4
  text: 1 2 3 4 5 -1
  '': do [####] pad [####] format [    ]
  '1': do [1###] pad [1###] format [1   ]
  '12345678901234': do [12345678901234] pad [1234] format [1234]
  '(12)34-5': do [(12)34-5] pad [(12)] format [(12)]
  'ab cD': do [ab cD] pad [ab#c] format [ab c]
[;1;_] separator 1, save TRUE, blank '_', characters 0, wide 0
  mask: s-0 f-0 s-0 f-0
  text: 1 -1
  '': do [] pad [] format []
  '1': do [1] pad [] format []
  '12345678901234': do [12345678901234] pad [] format []
  '(12)34-5': do [(12)34-5] pad [] format []
  'ab cD': do [ab cD] pad [] format []
[] separator -1, save TRUE, blank '_', characters 0, wide 0
  mask:
  text: 0 -1
  '': do [] pad [] format []
  '1': do [1] pad [] format []
  '12345678901234': do [12345678901234] pad [] format []
  '(12)34-5': do [(12)34-5] pad [] format []
  'ab cD': do [ab cD] pad [] format []
intl: :/-
intl: .--
[!99/99/00;1;_] separator 10, save TRUE, blank '_', characters 8, wide 8
  mask: dR0 oR1 oR2 iR3 oR4 oR5 iR6 mR7 mR8 sR8 fR8 sR8 fR8
  text: 2 3 4* 5 6 7* 8 9 10 -1
  '': do [##-##-##] pad [##-##-##] format [  -  -  ]
  '1': do [##-##-#1] pad [#1-##-##] format [ 1-  -  ]
  '12345678901234': do [1234567890-12-34] pad [34-##-##] format [34-  -  ]
  '(12)34-5': do [(12)-34--5] pad [34-#5-##] format [34- 5-  ]
  'ab cD': do [#a-b -cD] pad [cD-##-##] format [cD-  -  ]
[90:00;0;_] separator 6, save FALSE, blank '_', characters 5, wide 5
  mask: o-1 m-2 i-3 m-4 m-5 s-5 f-5 s-5 f-5
  text: 1 2 3* 4 5 6 -1
  '': do [##.##] pad [##.##] format [  .  ]
  '1': do [1#.##] pad [1#.##] format [1 .  ]
  '12345678901234': do [12.345678901234] pad [12.##] format [12.345678901234]
  '(12)34-5': do [(1.2)34-5] pad [(1.##] format [(1.2)34-5]
  'ab cD': do [ab. cD] pad [ab.##] format [ab. cD]
[99\/99;1;_] separator 7, save TRUE, blank '_', characters 5, wide 5
  mask: o-1 o-2 d-2 lX3 o-4 o-5 s-5 f-5 s-5 f-5
  text: 1 2 4* 5 6 7 -1
  '': do [##-##] pad [##-##] format [  -  ]
  '1': do [1#-##] pad [1#-##] format [1 -  ]
  '12345678901234': do [12-345678901234] pad [12-##] format [12-  ]
  '(12)34-5': do [(1-2)34-5] pad [(1-5#] format [(1-5 ]
  'ab cD': do [ab- cD] pad [ab-##] format [ab-  ]
[000;1;] separator 4, save TRUE, blank '~', characters 3, wide 3
  mask: m-1 m-2 m-3 s-3 f-3 s-3
  text: 1 2 3 4 -1
  '': do [###] pad [###] format [   ]
  '1': do [1##] pad [1##] format [1  ]
  '12345678901234': do [12345678901234] pad [123] format [123]
  '(12)34-5': do [(12)34-5] pad [(12] format [(12]
  'ab cD': do [ab cD] pad [ab#] format [ab ]
[000;1;_] separator 4, save FALSE, blank '_', characters 3, wide 3
  mask: m-1 m-2 m-3 s-3 f-3 s-3 f-3
  text: 1 2 3 4 -1
  '': do [###] pad [###] format [   ]
  '1': do [1##] pad [1##] format [1  ]
  '12345678901234': do [12345678901234] pad [123] format [12345678901234]
  '(12)34-5': do [(12)34-5] pad [(12] format [(12)34-5]
  'ab cD': do [ab cD] pad [ab#] format [ab cD]
[99|99|0|_] separator 6, save FALSE, blank '_', characters 5, wide 5
  mask: o-1 o-2 lX3 o-4 o-5 s-5 f-5 s-5 f-5
  text: 1 2 3* 4 5 6 -1
  '': do [##|##] pad [##|##] format [  |  ]
  '1': do [1#|##] pad [1#|##] format [1 |  ]
  '12345678901234': do [12|345678901234] pad [12|##] format [12|345678901234]
  '(12)34-5': do [(1|2)34-5] pad [(1|##] format [(1|2)34-5]
  'ab cD': do [ab| cD] pad [ab|##] format [ab| cD]
[99;99;0;_] separator -1, save TRUE, blank '~', characters 9, wide 9
  mask: o-1 o-2 lX3 o-4 o-5 lX6 m-7 lX8 lX9
  text: 1 2 3* 4 5 6* 7 8* 9* 9* -1
  '': do [##;##;#;_] pad [##;##;#;_] format [  ;  ; ;_]
  '1': do [1#;##;#;_] pad [1#;##;#;_] format [1 ;  ; ;_]
  '12345678901234': do [12;34;5;_678901234] pad [12;##;#;_] format [12;  ; ;_]
  '(12)34-5': do [(1;2);3;_4-5] pad [(1;##;#;_] format [(1;  ; ;_]
  'ab cD': do [ab; c;D;_] pad [ab;##;#;_] format [ab;  ; ;_]
random masks: 8764FCC6
*)
