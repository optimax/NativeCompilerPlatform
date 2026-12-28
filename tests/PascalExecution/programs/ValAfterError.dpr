program ValAfterError;
{ Val's value after an error (TO-DO-PAS "Native Pascal: Val's Value After an Error"), as dcc64 37.0's program runs it:
  into each integer type, the value read before a bad character, a digit that makes the number too great or a space,
  Code that character's position; an Integer's, a Byte's, a ShortInt's, a Word's and a Smallint's in 32 bits, an
  Int64's, a NativeInt's and a Cardinal's in 64, a UInt64's and a NativeUInt's unsigned; a #0 ending the text; TryStrToInt
  and its kin giving Val's value with False, StrToIntDef and its kin their default, StrToInt and its kin EConvertError;
  a real's and a Currency's value read before the error. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

const
  Ints: array[0..63] of string = ('12a', 'a12', '', ' ', ' 12', '12 ', '1 2', '+12', '-12', '+', '-', '$', '$1F',
    '$1g', '0x1F', 'x1F', '$100000000', '$FFFFFFFF', '$80000000', '2147483647', '2147483648', '-2147483648',
    '-2147483649', '4294967295', '4294967296', '9223372036854775807', '9223372036854775808', '-9223372036854775808',
    '-9223372036854775809', '18446744073709551615', '18446744073709551616', '99999999999999999999', '$FFFFFFFFFFFFFFFF',
    '$10000000000000000', '12'#0'3', '1.5', '0012', '21474836480', '2147483648a', '-21474836480', '-$1', '-$FFFFFFFF',
    '$-1', ' -12', '- 12', '--1', '0x', 'X10', '0x1g', '0x0', #0, ' '#0, '-'#0, '92233720368547758080',
    '-92233720368547758080', '18446744073709551619', '-0', '12'#9, #9'12', '-012', '-00a', '-0x01', '-0'#0'1',
    '18446744073709551615a');
  Reals: array[0..36] of string = ('1.5a', 'a', '', ' ', ' 1.5', '1.5 ', '1 .5', '+1.5', '-1.5', '.5', '5.', '.', '-',
    '1e', '1e+', '1e5x', '1.5e3', '12'#0'3', '$10', 'INF', '1,5', '1.2.3', '-.5e-1', '1.5e', '-1.5x', '-.', '.e5',
    'e5', '1.5e+5x', '1e400x', '..', '.5.', '1e2.5', ' -', '- 1', '1e-5x', '0.1e1a');
  Currencies: array[0..12] of string = ('0.00005', '0.00015', '0.000051', '922337203685477.5807', '-922337203685477.5808',
    '1e15', '123456789012.34565', '1.5x', '1e15x', '0.00025', '-0.00005', '1E400', '99999999999999999999');

var
  I, Code: Integer;
  N: Integer;
  B: Byte;
  SI: ShortInt;
  W: Word;
  SM: SmallInt;
  C: Cardinal;
  L: Int64;
  U: UInt64;
  NI: NativeInt;
  NU: NativeUInt;
  D: Double;
  S: Single;
  Cur: Currency;
  T: string;

function Shown(const Text: string): string;
var
  K: Integer;
begin
  Result := '';
  for K := 1 to Length(Text) do
    if Text[K] < ' ' then
      Result := Result + '#' + IntToStr(Ord(Text[K]))
    else
      Result := Result + Text[K];
end;

procedure Fails(const What: string; E: Exception);
begin
  Write(' ', What, ' ', E.ClassName, ': ', Shown(E.Message));
end;

begin
  for I := Low(Ints) to High(Ints) do
  begin
    T := Ints[I];
    Write('[', Shown(T), ']');
    N := -7; Val(T, N, Code); Write(' Integer ', N, '/', Code);
    B := 7; Val(T, B, Code); Write(' Byte ', B, '/', Code);
    SI := -7; Val(T, SI, Code); Write(' ShortInt ', SI, '/', Code);
    W := 7; Val(T, W, Code); Write(' Word ', W, '/', Code);
    SM := -7; Val(T, SM, Code); Write(' SmallInt ', SM, '/', Code);
    C := 7; Val(T, C, Code); Write(' Cardinal ', C, '/', Code);
    L := -7; Val(T, L, Code); Write(' Int64 ', L, '/', Code);
    U := 7; Val(T, U, Code); Write(' UInt64 ', U, '/', Code);
    NI := -7; Val(T, NI, Code); Write(' NativeInt ', NI, '/', Code);
    NU := 7; Val(T, NU, Code); Write(' NativeUInt ', NU, '/', Code);
    WriteLn;
    Write('   ');
    N := -7; Write(' TryStrToInt ', TryStrToInt(T, N), ' ', N);
    L := -7; Write(' TryStrToInt64 ', TryStrToInt64(T, L), ' ', L);
    U := 7; Write(' TryStrToUInt64 ', TryStrToUInt64(T, U), ' ', U);
    C := 7; Write(' TryStrToUInt ', TryStrToUInt(T, C), ' ', C);
    WriteLn;
    Write('   ');
    Write(' StrToIntDef ', StrToIntDef(T, -1), ' StrToInt64Def ', StrToInt64Def(T, -1));
    Write(' StrToUIntDef ', StrToUIntDef(T, 7), ' StrToUInt64Def ', StrToUInt64Def(T, 9));
    WriteLn;
    Write('   ');
    try Write(' StrToInt ', StrToInt(T)); except on E: Exception do Fails('StrToInt', E); end;
    try Write(' StrToInt64 ', StrToInt64(T)); except on E: Exception do Fails('StrToInt64', E); end;
    try Write(' StrToUInt ', StrToUInt(T)); except on E: Exception do Fails('StrToUInt', E); end;
    try Write(' StrToUInt64 ', StrToUInt64(T)); except on E: Exception do Fails('StrToUInt64', E); end;
    WriteLn;
  end;
  for I := Low(Reals) to High(Reals) do
  begin
    T := Reals[I];
    Write('[', Shown(T), ']');
    D := -7; Val(T, D, Code); Write(' Double ', D, '/', Code);
    S := -7; Val(T, S, Code); Write(' Single ', S, '/', Code);
    Cur := -7; Val(T, Cur, Code); Write(' Currency ', CurrToStr(Cur), '/', Code);
    WriteLn;
  end;
  for I := Low(Currencies) to High(Currencies) do
  begin
    T := Currencies[I];
    Cur := -7; Val(T, Cur, Code);
    WriteLn('[', T, '] Currency ', CurrToStr(Cur), '/', Code);
  end;
end.

(* Output:
[12a] Integer 12/3 Byte 12/3 ShortInt 12/3 Word 12/3 SmallInt 12/3 Cardinal 12/3 Int64 12/3 UInt64 12/3 NativeInt 12/3 NativeUInt 12/3
    TryStrToInt FALSE 12 TryStrToInt64 FALSE 12 TryStrToUInt64 FALSE 12 TryStrToUInt FALSE 12
    StrToIntDef -1 StrToInt64Def -1 StrToUIntDef 7 StrToUInt64Def 9
    StrToInt  StrToInt EConvertError: '12a' is not a valid integer value StrToInt64  StrToInt64 EConvertError: '12a' is not a valid integer value StrToUInt  StrToUInt EConvertError: '12a' is not a valid integer value StrToUInt64  StrToUInt64 EConvertError: '12a' is not a valid integer value
[a12] Integer 0/1 Byte 0/1 ShortInt 0/1 Word 0/1 SmallInt 0/1 Cardinal 0/1 Int64 0/1 UInt64 0/1 NativeInt 0/1 NativeUInt 0/1
    TryStrToInt FALSE 0 TryStrToInt64 FALSE 0 TryStrToUInt64 FALSE 0 TryStrToUInt FALSE 0
    StrToIntDef -1 StrToInt64Def -1 StrToUIntDef 7 StrToUInt64Def 9
    StrToInt  StrToInt EConvertError: 'a12' is not a valid integer value StrToInt64  StrToInt64 EConvertError: 'a12' is not a valid integer value StrToUInt  StrToUInt EConvertError: 'a12' is not a valid integer value StrToUInt64  StrToUInt64 EConvertError: 'a12' is not a valid integer value
[] Integer 0/1 Byte 0/1 ShortInt 0/1 Word 0/1 SmallInt 0/1 Cardinal 0/1 Int64 0/1 UInt64 0/1 NativeInt 0/1 NativeUInt 0/1
    TryStrToInt FALSE 0 TryStrToInt64 FALSE 0 TryStrToUInt64 FALSE 0 TryStrToUInt FALSE 0
    StrToIntDef -1 StrToInt64Def -1 StrToUIntDef 7 StrToUInt64Def 9
    StrToInt  StrToInt EConvertError: '' is not a valid integer value StrToInt64  StrToInt64 EConvertError: '' is not a valid integer value StrToUInt  StrToUInt EConvertError: '' is not a valid integer value StrToUInt64  StrToUInt64 EConvertError: '' is not a valid integer value
[ ] Integer 0/2 Byte 0/2 ShortInt 0/2 Word 0/2 SmallInt 0/2 Cardinal 0/2 Int64 0/2 UInt64 0/2 NativeInt 0/2 NativeUInt 0/2
    TryStrToInt FALSE 0 TryStrToInt64 FALSE 0 TryStrToUInt64 FALSE 0 TryStrToUInt FALSE 0
    StrToIntDef -1 StrToInt64Def -1 StrToUIntDef 7 StrToUInt64Def 9
    StrToInt  StrToInt EConvertError: ' ' is not a valid integer value StrToInt64  StrToInt64 EConvertError: ' ' is not a valid integer value StrToUInt  StrToUInt EConvertError: ' ' is not a valid integer value StrToUInt64  StrToUInt64 EConvertError: ' ' is not a valid integer value
[ 12] Integer 12/0 Byte 12/0 ShortInt 12/0 Word 12/0 SmallInt 12/0 Cardinal 12/0 Int64 12/0 UInt64 12/0 NativeInt 12/0 NativeUInt 12/0
    TryStrToInt TRUE 12 TryStrToInt64 TRUE 12 TryStrToUInt64 TRUE 12 TryStrToUInt TRUE 12
    StrToIntDef 12 StrToInt64Def 12 StrToUIntDef 12 StrToUInt64Def 12
    StrToInt 12 StrToInt64 12 StrToUInt 12 StrToUInt64 12
[12 ] Integer 12/3 Byte 12/3 ShortInt 12/3 Word 12/3 SmallInt 12/3 Cardinal 12/3 Int64 12/3 UInt64 12/3 NativeInt 12/3 NativeUInt 12/3
    TryStrToInt FALSE 12 TryStrToInt64 FALSE 12 TryStrToUInt64 FALSE 12 TryStrToUInt FALSE 12
    StrToIntDef -1 StrToInt64Def -1 StrToUIntDef 7 StrToUInt64Def 9
    StrToInt  StrToInt EConvertError: '12 ' is not a valid integer value StrToInt64  StrToInt64 EConvertError: '12 ' is not a valid integer value StrToUInt  StrToUInt EConvertError: '12 ' is not a valid integer value StrToUInt64  StrToUInt64 EConvertError: '12 ' is not a valid integer value
[1 2] Integer 1/2 Byte 1/2 ShortInt 1/2 Word 1/2 SmallInt 1/2 Cardinal 1/2 Int64 1/2 UInt64 1/2 NativeInt 1/2 NativeUInt 1/2
    TryStrToInt FALSE 1 TryStrToInt64 FALSE 1 TryStrToUInt64 FALSE 1 TryStrToUInt FALSE 1
    StrToIntDef -1 StrToInt64Def -1 StrToUIntDef 7 StrToUInt64Def 9
    StrToInt  StrToInt EConvertError: '1 2' is not a valid integer value StrToInt64  StrToInt64 EConvertError: '1 2' is not a valid integer value StrToUInt  StrToUInt EConvertError: '1 2' is not a valid integer value StrToUInt64  StrToUInt64 EConvertError: '1 2' is not a valid integer value
[+12] Integer 12/0 Byte 12/0 ShortInt 12/0 Word 12/0 SmallInt 12/0 Cardinal 12/0 Int64 12/0 UInt64 12/0 NativeInt 12/0 NativeUInt 12/0
    TryStrToInt TRUE 12 TryStrToInt64 TRUE 12 TryStrToUInt64 TRUE 12 TryStrToUInt TRUE 12
    StrToIntDef 12 StrToInt64Def 12 StrToUIntDef 12 StrToUInt64Def 12
    StrToInt 12 StrToInt64 12 StrToUInt 12 StrToUInt64 12
[-12] Integer -12/0 Byte 244/0 ShortInt -12/0 Word 65524/0 SmallInt -12/0 Cardinal 4294967284/0 Int64 -12/0 UInt64 0/2 NativeInt -12/0 NativeUInt 0/2
    TryStrToInt TRUE -12 TryStrToInt64 TRUE -12 TryStrToUInt64 FALSE 0 TryStrToUInt FALSE 4294967284
    StrToIntDef -12 StrToInt64Def -12 StrToUIntDef 7 StrToUInt64Def 9
    StrToInt -12 StrToInt64 -12 StrToUInt  StrToUInt EConvertError: '-12' is not a valid integer value StrToUInt64  StrToUInt64 EConvertError: '-12' is not a valid integer value
[+] Integer 0/2 Byte 0/2 ShortInt 0/2 Word 0/2 SmallInt 0/2 Cardinal 0/2 Int64 0/2 UInt64 0/2 NativeInt 0/2 NativeUInt 0/2
    TryStrToInt FALSE 0 TryStrToInt64 FALSE 0 TryStrToUInt64 FALSE 0 TryStrToUInt FALSE 0
    StrToIntDef -1 StrToInt64Def -1 StrToUIntDef 7 StrToUInt64Def 9
    StrToInt  StrToInt EConvertError: '+' is not a valid integer value StrToInt64  StrToInt64 EConvertError: '+' is not a valid integer value StrToUInt  StrToUInt EConvertError: '+' is not a valid integer value StrToUInt64  StrToUInt64 EConvertError: '+' is not a valid integer value
[-] Integer 0/2 Byte 0/2 ShortInt 0/2 Word 0/2 SmallInt 0/2 Cardinal 0/2 Int64 0/2 UInt64 0/2 NativeInt 0/2 NativeUInt 0/2
    TryStrToInt FALSE 0 TryStrToInt64 FALSE 0 TryStrToUInt64 FALSE 0 TryStrToUInt FALSE 0
    StrToIntDef -1 StrToInt64Def -1 StrToUIntDef 7 StrToUInt64Def 9
    StrToInt  StrToInt EConvertError: '-' is not a valid integer value StrToInt64  StrToInt64 EConvertError: '-' is not a valid integer value StrToUInt  StrToUInt EConvertError: '-' is not a valid integer value StrToUInt64  StrToUInt64 EConvertError: '-' is not a valid integer value
[$] Integer 0/2 Byte 0/2 ShortInt 0/2 Word 0/2 SmallInt 0/2 Cardinal 0/2 Int64 0/2 UInt64 0/2 NativeInt 0/2 NativeUInt 0/2
    TryStrToInt FALSE 0 TryStrToInt64 FALSE 0 TryStrToUInt64 FALSE 0 TryStrToUInt FALSE 0
    StrToIntDef -1 StrToInt64Def -1 StrToUIntDef 7 StrToUInt64Def 9
    StrToInt  StrToInt EConvertError: '$' is not a valid integer value StrToInt64  StrToInt64 EConvertError: '$' is not a valid integer value StrToUInt  StrToUInt EConvertError: '$' is not a valid integer value StrToUInt64  StrToUInt64 EConvertError: '$' is not a valid integer value
[$1F] Integer 31/0 Byte 31/0 ShortInt 31/0 Word 31/0 SmallInt 31/0 Cardinal 31/0 Int64 31/0 UInt64 31/0 NativeInt 31/0 NativeUInt 31/0
    TryStrToInt TRUE 31 TryStrToInt64 TRUE 31 TryStrToUInt64 TRUE 31 TryStrToUInt TRUE 31
    StrToIntDef 31 StrToInt64Def 31 StrToUIntDef 31 StrToUInt64Def 31
    StrToInt 31 StrToInt64 31 StrToUInt 31 StrToUInt64 31
[$1g] Integer 1/3 Byte 1/3 ShortInt 1/3 Word 1/3 SmallInt 1/3 Cardinal 1/3 Int64 1/3 UInt64 1/3 NativeInt 1/3 NativeUInt 1/3
    TryStrToInt FALSE 1 TryStrToInt64 FALSE 1 TryStrToUInt64 FALSE 1 TryStrToUInt FALSE 1
    StrToIntDef -1 StrToInt64Def -1 StrToUIntDef 7 StrToUInt64Def 9
    StrToInt  StrToInt EConvertError: '$1g' is not a valid integer value StrToInt64  StrToInt64 EConvertError: '$1g' is not a valid integer value StrToUInt  StrToUInt EConvertError: '$1g' is not a valid integer value StrToUInt64  StrToUInt64 EConvertError: '$1g' is not a valid integer value
[0x1F] Integer 31/0 Byte 31/0 ShortInt 31/0 Word 31/0 SmallInt 31/0 Cardinal 31/0 Int64 31/0 UInt64 31/0 NativeInt 31/0 NativeUInt 31/0
    TryStrToInt TRUE 31 TryStrToInt64 TRUE 31 TryStrToUInt64 TRUE 31 TryStrToUInt TRUE 31
    StrToIntDef 31 StrToInt64Def 31 StrToUIntDef 31 StrToUInt64Def 31
    StrToInt 31 StrToInt64 31 StrToUInt 31 StrToUInt64 31
[x1F] Integer 31/0 Byte 31/0 ShortInt 31/0 Word 31/0 SmallInt 31/0 Cardinal 31/0 Int64 31/0 UInt64 31/0 NativeInt 31/0 NativeUInt 31/0
    TryStrToInt TRUE 31 TryStrToInt64 TRUE 31 TryStrToUInt64 TRUE 31 TryStrToUInt TRUE 31
    StrToIntDef 31 StrToInt64Def 31 StrToUIntDef 31 StrToUInt64Def 31
    StrToInt 31 StrToInt64 31 StrToUInt 31 StrToUInt64 31
[$100000000] Integer 268435456/10 Byte 0/10 ShortInt 0/10 Word 0/10 SmallInt 0/10 Cardinal 0/0 Int64 4294967296/0 UInt64 4294967296/0 NativeInt 4294967296/0 NativeUInt 4294967296/0
    TryStrToInt FALSE 268435456 TryStrToInt64 TRUE 4294967296 TryStrToUInt64 TRUE 4294967296 TryStrToUInt FALSE 0
    StrToIntDef -1 StrToInt64Def 4294967296 StrToUIntDef 7 StrToUInt64Def 4294967296
    StrToInt  StrToInt EConvertError: '$100000000' is not a valid integer value StrToInt64 4294967296 StrToUInt  StrToUInt EConvertError: '$100000000' is not a valid integer value StrToUInt64 4294967296
[$FFFFFFFF] Integer -1/0 Byte 255/0 ShortInt -1/0 Word 65535/0 SmallInt -1/0 Cardinal 4294967295/0 Int64 4294967295/0 UInt64 4294967295/0 NativeInt 4294967295/0 NativeUInt 4294967295/0
    TryStrToInt TRUE -1 TryStrToInt64 TRUE 4294967295 TryStrToUInt64 TRUE 4294967295 TryStrToUInt TRUE 4294967295
    StrToIntDef -1 StrToInt64Def 4294967295 StrToUIntDef 4294967295 StrToUInt64Def 4294967295
    StrToInt -1 StrToInt64 4294967295 StrToUInt 4294967295 StrToUInt64 4294967295
[$80000000] Integer -2147483648/0 Byte 0/0 ShortInt 0/0 Word 0/0 SmallInt 0/0 Cardinal 2147483648/0 Int64 2147483648/0 UInt64 2147483648/0 NativeInt 2147483648/0 NativeUInt 2147483648/0
    TryStrToInt TRUE -2147483648 TryStrToInt64 TRUE 2147483648 TryStrToUInt64 TRUE 2147483648 TryStrToUInt TRUE 2147483648
    StrToIntDef -2147483648 StrToInt64Def 2147483648 StrToUIntDef 2147483648 StrToUInt64Def 2147483648
    StrToInt -2147483648 StrToInt64 2147483648 StrToUInt 2147483648 StrToUInt64 2147483648
[2147483647] Integer 2147483647/0 Byte 255/0 ShortInt -1/0 Word 65535/0 SmallInt -1/0 Cardinal 2147483647/0 Int64 2147483647/0 UInt64 2147483647/0 NativeInt 2147483647/0 NativeUInt 2147483647/0
    TryStrToInt TRUE 2147483647 TryStrToInt64 TRUE 2147483647 TryStrToUInt64 TRUE 2147483647 TryStrToUInt TRUE 2147483647
    StrToIntDef 2147483647 StrToInt64Def 2147483647 StrToUIntDef 2147483647 StrToUInt64Def 2147483647
    StrToInt 2147483647 StrToInt64 2147483647 StrToUInt 2147483647 StrToUInt64 2147483647
[2147483648] Integer -2147483648/10 Byte 0/10 ShortInt 0/10 Word 0/10 SmallInt 0/10 Cardinal 2147483648/0 Int64 2147483648/0 UInt64 2147483648/0 NativeInt 2147483648/0 NativeUInt 2147483648/0
    TryStrToInt FALSE -2147483648 TryStrToInt64 TRUE 2147483648 TryStrToUInt64 TRUE 2147483648 TryStrToUInt TRUE 2147483648
    StrToIntDef -1 StrToInt64Def 2147483648 StrToUIntDef 2147483648 StrToUInt64Def 2147483648
    StrToInt  StrToInt EConvertError: '2147483648' is not a valid integer value StrToInt64 2147483648 StrToUInt 2147483648 StrToUInt64 2147483648
[-2147483648] Integer -2147483648/0 Byte 0/0 ShortInt 0/0 Word 0/0 SmallInt 0/0 Cardinal 2147483648/0 Int64 -2147483648/0 UInt64 0/2 NativeInt -2147483648/0 NativeUInt 0/2
    TryStrToInt TRUE -2147483648 TryStrToInt64 TRUE -2147483648 TryStrToUInt64 FALSE 0 TryStrToUInt FALSE 2147483648
    StrToIntDef -2147483648 StrToInt64Def -2147483648 StrToUIntDef 7 StrToUInt64Def 9
    StrToInt -2147483648 StrToInt64 -2147483648 StrToUInt  StrToUInt EConvertError: '-2147483648' is not a valid integer value StrToUInt64  StrToUInt64 EConvertError: '-2147483648' is not a valid integer value
[-2147483649] Integer 2147483647/11 Byte 255/11 ShortInt -1/11 Word 65535/11 SmallInt -1/11 Cardinal 2147483647/0 Int64 -2147483649/0 UInt64 0/2 NativeInt -2147483649/0 NativeUInt 0/2
    TryStrToInt FALSE 2147483647 TryStrToInt64 TRUE -2147483649 TryStrToUInt64 FALSE 0 TryStrToUInt FALSE 2147483647
    StrToIntDef -1 StrToInt64Def -2147483649 StrToUIntDef 7 StrToUInt64Def 9
    StrToInt  StrToInt EConvertError: '-2147483649' is not a valid integer value StrToInt64 -2147483649 StrToUInt  StrToUInt EConvertError: '-2147483649' is not a valid integer value StrToUInt64  StrToUInt64 EConvertError: '-2147483649' is not a valid integer value
[4294967295] Integer 429496729/10 Byte 153/10 ShortInt -103/10 Word 39321/10 SmallInt -26215/10 Cardinal 4294967295/0 Int64 4294967295/0 UInt64 4294967295/0 NativeInt 4294967295/0 NativeUInt 4294967295/0
    TryStrToInt FALSE 429496729 TryStrToInt64 TRUE 4294967295 TryStrToUInt64 TRUE 4294967295 TryStrToUInt TRUE 4294967295
    StrToIntDef -1 StrToInt64Def 4294967295 StrToUIntDef 4294967295 StrToUInt64Def 4294967295
    StrToInt  StrToInt EConvertError: '4294967295' is not a valid integer value StrToInt64 4294967295 StrToUInt 4294967295 StrToUInt64 4294967295
[4294967296] Integer 429496729/10 Byte 153/10 ShortInt -103/10 Word 39321/10 SmallInt -26215/10 Cardinal 0/0 Int64 4294967296/0 UInt64 4294967296/0 NativeInt 4294967296/0 NativeUInt 4294967296/0
    TryStrToInt FALSE 429496729 TryStrToInt64 TRUE 4294967296 TryStrToUInt64 TRUE 4294967296 TryStrToUInt FALSE 0
    StrToIntDef -1 StrToInt64Def 4294967296 StrToUIntDef 7 StrToUInt64Def 4294967296
    StrToInt  StrToInt EConvertError: '4294967296' is not a valid integer value StrToInt64 4294967296 StrToUInt  StrToUInt EConvertError: '4294967296' is not a valid integer value StrToUInt64 4294967296
[9223372036854775807] Integer 922337203/10 Byte 179/10 ShortInt -77/10 Word 49075/10 SmallInt -16461/10 Cardinal 4294967295/0 Int64 9223372036854775807/0 UInt64 9223372036854775807/0 NativeInt 9223372036854775807/0 NativeUInt 9223372036854775807/0
    TryStrToInt FALSE 922337203 TryStrToInt64 TRUE 9223372036854775807 TryStrToUInt64 TRUE 9223372036854775807 TryStrToUInt FALSE 4294967295
    StrToIntDef -1 StrToInt64Def 9223372036854775807 StrToUIntDef 7 StrToUInt64Def 9223372036854775807
    StrToInt  StrToInt EConvertError: '9223372036854775807' is not a valid integer value StrToInt64 9223372036854775807 StrToUInt  StrToUInt EConvertError: '9223372036854775807' is not a valid integer value StrToUInt64 9223372036854775807
[9223372036854775808] Integer 922337203/10 Byte 179/10 ShortInt -77/10 Word 49075/10 SmallInt -16461/10 Cardinal 0/19 Int64 -9223372036854775808/19 UInt64 9223372036854775808/0 NativeInt -9223372036854775808/19 NativeUInt 9223372036854775808/0
    TryStrToInt FALSE 922337203 TryStrToInt64 FALSE -9223372036854775808 TryStrToUInt64 TRUE 9223372036854775808 TryStrToUInt FALSE 0
    StrToIntDef -1 StrToInt64Def -1 StrToUIntDef 7 StrToUInt64Def 9223372036854775808
    StrToInt  StrToInt EConvertError: '9223372036854775808' is not a valid integer value StrToInt64  StrToInt64 EConvertError: '9223372036854775808' is not a valid integer value StrToUInt  StrToUInt EConvertError: '9223372036854775808' is not a valid integer value StrToUInt64 9223372036854775808
[-9223372036854775808] Integer -922337203/11 Byte 77/11 ShortInt 77/11 Word 16461/11 SmallInt 16461/11 Cardinal 0/0 Int64 -9223372036854775808/0 UInt64 0/2 NativeInt -9223372036854775808/0 NativeUInt 0/2
    TryStrToInt FALSE -922337203 TryStrToInt64 TRUE -9223372036854775808 TryStrToUInt64 FALSE 0 TryStrToUInt FALSE 0
    StrToIntDef -1 StrToInt64Def -9223372036854775808 StrToUIntDef 7 StrToUInt64Def 9
    StrToInt  StrToInt EConvertError: '-9223372036854775808' is not a valid integer value StrToInt64 -9223372036854775808 StrToUInt  StrToUInt EConvertError: '-9223372036854775808' is not a valid integer value StrToUInt64  StrToUInt64 EConvertError: '-9223372036854775808' is not a valid integer value
[-9223372036854775809] Integer -922337203/11 Byte 77/11 ShortInt 77/11 Word 16461/11 SmallInt 16461/11 Cardinal 4294967295/20 Int64 9223372036854775807/20 UInt64 0/2 NativeInt 9223372036854775807/20 NativeUInt 0/2
    TryStrToInt FALSE -922337203 TryStrToInt64 FALSE 9223372036854775807 TryStrToUInt64 FALSE 0 TryStrToUInt FALSE 4294967295
    StrToIntDef -1 StrToInt64Def -1 StrToUIntDef 7 StrToUInt64Def 9
    StrToInt  StrToInt EConvertError: '-9223372036854775809' is not a valid integer value StrToInt64  StrToInt64 EConvertError: '-9223372036854775809' is not a valid integer value StrToUInt  StrToUInt EConvertError: '-9223372036854775809' is not a valid integer value StrToUInt64  StrToUInt64 EConvertError: '-9223372036854775809' is not a valid integer value
[18446744073709551615] Integer 1844674407/11 Byte 103/11 ShortInt 103/11 Word 32615/11 SmallInt 32615/11 Cardinal 2576980377/20 Int64 1844674407370955161/20 UInt64 18446744073709551615/0 NativeInt 1844674407370955161/20 NativeUInt 18446744073709551615/0
    TryStrToInt FALSE 1844674407 TryStrToInt64 FALSE 1844674407370955161 TryStrToUInt64 TRUE 18446744073709551615 TryStrToUInt FALSE 2576980377
    StrToIntDef -1 StrToInt64Def -1 StrToUIntDef 7 StrToUInt64Def 18446744073709551615
    StrToInt  StrToInt EConvertError: '18446744073709551615' is not a valid integer value StrToInt64  StrToInt64 EConvertError: '18446744073709551615' is not a valid integer value StrToUInt  StrToUInt EConvertError: '18446744073709551615' is not a valid integer value StrToUInt64 18446744073709551615
[18446744073709551616] Integer 1844674407/11 Byte 103/11 ShortInt 103/11 Word 32615/11 SmallInt 32615/11 Cardinal 2576980377/20 Int64 1844674407370955161/20 UInt64 1844674407370955161/20 NativeInt 1844674407370955161/20 NativeUInt 1844674407370955161/20
    TryStrToInt FALSE 1844674407 TryStrToInt64 FALSE 1844674407370955161 TryStrToUInt64 FALSE 1844674407370955161 TryStrToUInt FALSE 2576980377
    StrToIntDef -1 StrToInt64Def -1 StrToUIntDef 7 StrToUInt64Def 9
    StrToInt  StrToInt EConvertError: '18446744073709551616' is not a valid integer value StrToInt64  StrToInt64 EConvertError: '18446744073709551616' is not a valid integer value StrToUInt  StrToUInt EConvertError: '18446744073709551616' is not a valid integer value StrToUInt64  StrToUInt64 EConvertError: '18446744073709551616' is not a valid integer value
[99999999999999999999] Integer 999999999/10 Byte 255/10 ShortInt -1/10 Word 51711/10 SmallInt -13825/10 Cardinal 2808348671/19 Int64 999999999999999999/19 UInt64 9999999999999999999/20 NativeInt 999999999999999999/19 NativeUInt 9999999999999999999/20
    TryStrToInt FALSE 999999999 TryStrToInt64 FALSE 999999999999999999 TryStrToUInt64 FALSE 9999999999999999999 TryStrToUInt FALSE 2808348671
    StrToIntDef -1 StrToInt64Def -1 StrToUIntDef 7 StrToUInt64Def 9
    StrToInt  StrToInt EConvertError: '99999999999999999999' is not a valid integer value StrToInt64  StrToInt64 EConvertError: '99999999999999999999' is not a valid integer value StrToUInt  StrToUInt EConvertError: '99999999999999999999' is not a valid integer value StrToUInt64  StrToUInt64 EConvertError: '99999999999999999999' is not a valid integer value
[$FFFFFFFFFFFFFFFF] Integer -1/10 Byte 255/10 ShortInt -1/10 Word 65535/10 SmallInt -1/10 Cardinal 4294967295/0 Int64 -1/0 UInt64 18446744073709551615/0 NativeInt -1/0 NativeUInt 18446744073709551615/0
    TryStrToInt FALSE -1 TryStrToInt64 TRUE -1 TryStrToUInt64 TRUE 18446744073709551615 TryStrToUInt FALSE 4294967295
    StrToIntDef -1 StrToInt64Def -1 StrToUIntDef 7 StrToUInt64Def 18446744073709551615
    StrToInt  StrToInt EConvertError: '$FFFFFFFFFFFFFFFF' is not a valid integer value StrToInt64 -1 StrToUInt  StrToUInt EConvertError: '$FFFFFFFFFFFFFFFF' is not a valid integer value StrToUInt64 18446744073709551615
[$10000000000000000] Integer 268435456/10 Byte 0/10 ShortInt 0/10 Word 0/10 SmallInt 0/10 Cardinal 0/18 Int64 1152921504606846976/18 UInt64 1152921504606846976/18 NativeInt 1152921504606846976/18 NativeUInt 1152921504606846976/18
    TryStrToInt FALSE 268435456 TryStrToInt64 FALSE 1152921504606846976 TryStrToUInt64 FALSE 1152921504606846976 TryStrToUInt FALSE 0
    StrToIntDef -1 StrToInt64Def -1 StrToUIntDef 7 StrToUInt64Def 9
    StrToInt  StrToInt EConvertError: '$10000000000000000' is not a valid integer value StrToInt64  StrToInt64 EConvertError: '$10000000000000000' is not a valid integer value StrToUInt  StrToUInt EConvertError: '$10000000000000000' is not a valid integer value StrToUInt64  StrToUInt64 EConvertError: '$10000000000000000' is not a valid integer value
[12#03] Integer 12/0 Byte 12/0 ShortInt 12/0 Word 12/0 SmallInt 12/0 Cardinal 12/0 Int64 12/0 UInt64 12/0 NativeInt 12/0 NativeUInt 12/0
    TryStrToInt TRUE 12 TryStrToInt64 TRUE 12 TryStrToUInt64 TRUE 12 TryStrToUInt TRUE 12
    StrToIntDef 12 StrToInt64Def 12 StrToUIntDef 12 StrToUInt64Def 12
    StrToInt 12 StrToInt64 12 StrToUInt 12 StrToUInt64 12
[1.5] Integer 1/2 Byte 1/2 ShortInt 1/2 Word 1/2 SmallInt 1/2 Cardinal 1/2 Int64 1/2 UInt64 1/2 NativeInt 1/2 NativeUInt 1/2
    TryStrToInt FALSE 1 TryStrToInt64 FALSE 1 TryStrToUInt64 FALSE 1 TryStrToUInt FALSE 1
    StrToIntDef -1 StrToInt64Def -1 StrToUIntDef 7 StrToUInt64Def 9
    StrToInt  StrToInt EConvertError: '1.5' is not a valid integer value StrToInt64  StrToInt64 EConvertError: '1.5' is not a valid integer value StrToUInt  StrToUInt EConvertError: '1.5' is not a valid integer value StrToUInt64  StrToUInt64 EConvertError: '1.5' is not a valid integer value
[0012] Integer 12/0 Byte 12/0 ShortInt 12/0 Word 12/0 SmallInt 12/0 Cardinal 12/0 Int64 12/0 UInt64 12/0 NativeInt 12/0 NativeUInt 12/0
    TryStrToInt TRUE 12 TryStrToInt64 TRUE 12 TryStrToUInt64 TRUE 12 TryStrToUInt TRUE 12
    StrToIntDef 12 StrToInt64Def 12 StrToUIntDef 12 StrToUInt64Def 12
    StrToInt 12 StrToInt64 12 StrToUInt 12 StrToUInt64 12
[21474836480] Integer -2147483648/10 Byte 0/10 ShortInt 0/10 Word 0/10 SmallInt 0/10 Cardinal 0/0 Int64 21474836480/0 UInt64 21474836480/0 NativeInt 21474836480/0 NativeUInt 21474836480/0
    TryStrToInt FALSE -2147483648 TryStrToInt64 TRUE 21474836480 TryStrToUInt64 TRUE 21474836480 TryStrToUInt FALSE 0
    StrToIntDef -1 StrToInt64Def 21474836480 StrToUIntDef 7 StrToUInt64Def 21474836480
    StrToInt  StrToInt EConvertError: '21474836480' is not a valid integer value StrToInt64 21474836480 StrToUInt  StrToUInt EConvertError: '21474836480' is not a valid integer value StrToUInt64 21474836480
[2147483648a] Integer -2147483648/10 Byte 0/10 ShortInt 0/10 Word 0/10 SmallInt 0/10 Cardinal 2147483648/11 Int64 2147483648/11 UInt64 2147483648/11 NativeInt 2147483648/11 NativeUInt 2147483648/11
    TryStrToInt FALSE -2147483648 TryStrToInt64 FALSE 2147483648 TryStrToUInt64 FALSE 2147483648 TryStrToUInt FALSE 2147483648
    StrToIntDef -1 StrToInt64Def -1 StrToUIntDef 7 StrToUInt64Def 9
    StrToInt  StrToInt EConvertError: '2147483648a' is not a valid integer value StrToInt64  StrToInt64 EConvertError: '2147483648a' is not a valid integer value StrToUInt  StrToUInt EConvertError: '2147483648a' is not a valid integer value StrToUInt64  StrToUInt64 EConvertError: '2147483648a' is not a valid integer value
[-21474836480] Integer -2147483648/12 Byte 0/12 ShortInt 0/12 Word 0/12 SmallInt 0/12 Cardinal 0/0 Int64 -21474836480/0 UInt64 0/2 NativeInt -21474836480/0 NativeUInt 0/2
    TryStrToInt FALSE -2147483648 TryStrToInt64 TRUE -21474836480 TryStrToUInt64 FALSE 0 TryStrToUInt FALSE 0
    StrToIntDef -1 StrToInt64Def -21474836480 StrToUIntDef 7 StrToUInt64Def 9
    StrToInt  StrToInt EConvertError: '-21474836480' is not a valid integer value StrToInt64 -21474836480 StrToUInt  StrToUInt EConvertError: '-21474836480' is not a valid integer value StrToUInt64  StrToUInt64 EConvertError: '-21474836480' is not a valid integer value
[-$1] Integer -1/0 Byte 255/0 ShortInt -1/0 Word 65535/0 SmallInt -1/0 Cardinal 4294967295/0 Int64 -1/0 UInt64 0/3 NativeInt -1/0 NativeUInt 0/3
    TryStrToInt TRUE -1 TryStrToInt64 TRUE -1 TryStrToUInt64 FALSE 0 TryStrToUInt FALSE 4294967295
    StrToIntDef -1 StrToInt64Def -1 StrToUIntDef 7 StrToUInt64Def 9
    StrToInt -1 StrToInt64 -1 StrToUInt  StrToUInt EConvertError: '-$1' is not a valid integer value StrToUInt64  StrToUInt64 EConvertError: '-$1' is not a valid integer value
[-$FFFFFFFF] Integer 1/0 Byte 1/0 ShortInt 1/0 Word 1/0 SmallInt 1/0 Cardinal 1/0 Int64 -4294967295/0 UInt64 0/3 NativeInt -4294967295/0 NativeUInt 0/3
    TryStrToInt TRUE 1 TryStrToInt64 TRUE -4294967295 TryStrToUInt64 FALSE 0 TryStrToUInt FALSE 1
    StrToIntDef 1 StrToInt64Def -4294967295 StrToUIntDef 7 StrToUInt64Def 9
    StrToInt 1 StrToInt64 -4294967295 StrToUInt  StrToUInt EConvertError: '-$FFFFFFFF' is not a valid integer value StrToUInt64  StrToUInt64 EConvertError: '-$FFFFFFFF' is not a valid integer value
[$-1] Integer 0/2 Byte 0/2 ShortInt 0/2 Word 0/2 SmallInt 0/2 Cardinal 0/2 Int64 0/2 UInt64 0/2 NativeInt 0/2 NativeUInt 0/2
    TryStrToInt FALSE 0 TryStrToInt64 FALSE 0 TryStrToUInt64 FALSE 0 TryStrToUInt FALSE 0
    StrToIntDef -1 StrToInt64Def -1 StrToUIntDef 7 StrToUInt64Def 9
    StrToInt  StrToInt EConvertError: '$-1' is not a valid integer value StrToInt64  StrToInt64 EConvertError: '$-1' is not a valid integer value StrToUInt  StrToUInt EConvertError: '$-1' is not a valid integer value StrToUInt64  StrToUInt64 EConvertError: '$-1' is not a valid integer value
[ -12] Integer -12/0 Byte 244/0 ShortInt -12/0 Word 65524/0 SmallInt -12/0 Cardinal 4294967284/0 Int64 -12/0 UInt64 0/3 NativeInt -12/0 NativeUInt 0/3
    TryStrToInt TRUE -12 TryStrToInt64 TRUE -12 TryStrToUInt64 FALSE 0 TryStrToUInt FALSE 4294967284
    StrToIntDef -12 StrToInt64Def -12 StrToUIntDef 7 StrToUInt64Def 9
    StrToInt -12 StrToInt64 -12 StrToUInt  StrToUInt EConvertError: ' -12' is not a valid integer value StrToUInt64  StrToUInt64 EConvertError: ' -12' is not a valid integer value
[- 12] Integer 0/2 Byte 0/2 ShortInt 0/2 Word 0/2 SmallInt 0/2 Cardinal 0/2 Int64 0/2 UInt64 0/2 NativeInt 0/2 NativeUInt 0/2
    TryStrToInt FALSE 0 TryStrToInt64 FALSE 0 TryStrToUInt64 FALSE 0 TryStrToUInt FALSE 0
    StrToIntDef -1 StrToInt64Def -1 StrToUIntDef 7 StrToUInt64Def 9
    StrToInt  StrToInt EConvertError: '- 12' is not a valid integer value StrToInt64  StrToInt64 EConvertError: '- 12' is not a valid integer value StrToUInt  StrToUInt EConvertError: '- 12' is not a valid integer value StrToUInt64  StrToUInt64 EConvertError: '- 12' is not a valid integer value
[--1] Integer 0/2 Byte 0/2 ShortInt 0/2 Word 0/2 SmallInt 0/2 Cardinal 0/2 Int64 0/2 UInt64 0/2 NativeInt 0/2 NativeUInt 0/2
    TryStrToInt FALSE 0 TryStrToInt64 FALSE 0 TryStrToUInt64 FALSE 0 TryStrToUInt FALSE 0
    StrToIntDef -1 StrToInt64Def -1 StrToUIntDef 7 StrToUInt64Def 9
    StrToInt  StrToInt EConvertError: '--1' is not a valid integer value StrToInt64  StrToInt64 EConvertError: '--1' is not a valid integer value StrToUInt  StrToUInt EConvertError: '--1' is not a valid integer value StrToUInt64  StrToUInt64 EConvertError: '--1' is not a valid integer value
[0x] Integer 0/3 Byte 0/3 ShortInt 0/3 Word 0/3 SmallInt 0/3 Cardinal 0/3 Int64 0/3 UInt64 0/3 NativeInt 0/3 NativeUInt 0/3
    TryStrToInt FALSE 0 TryStrToInt64 FALSE 0 TryStrToUInt64 FALSE 0 TryStrToUInt FALSE 0
    StrToIntDef -1 StrToInt64Def -1 StrToUIntDef 7 StrToUInt64Def 9
    StrToInt  StrToInt EConvertError: '0x' is not a valid integer value StrToInt64  StrToInt64 EConvertError: '0x' is not a valid integer value StrToUInt  StrToUInt EConvertError: '0x' is not a valid integer value StrToUInt64  StrToUInt64 EConvertError: '0x' is not a valid integer value
[X10] Integer 16/0 Byte 16/0 ShortInt 16/0 Word 16/0 SmallInt 16/0 Cardinal 16/0 Int64 16/0 UInt64 16/0 NativeInt 16/0 NativeUInt 16/0
    TryStrToInt TRUE 16 TryStrToInt64 TRUE 16 TryStrToUInt64 TRUE 16 TryStrToUInt TRUE 16
    StrToIntDef 16 StrToInt64Def 16 StrToUIntDef 16 StrToUInt64Def 16
    StrToInt 16 StrToInt64 16 StrToUInt 16 StrToUInt64 16
[0x1g] Integer 1/4 Byte 1/4 ShortInt 1/4 Word 1/4 SmallInt 1/4 Cardinal 1/4 Int64 1/4 UInt64 1/4 NativeInt 1/4 NativeUInt 1/4
    TryStrToInt FALSE 1 TryStrToInt64 FALSE 1 TryStrToUInt64 FALSE 1 TryStrToUInt FALSE 1
    StrToIntDef -1 StrToInt64Def -1 StrToUIntDef 7 StrToUInt64Def 9
    StrToInt  StrToInt EConvertError: '0x1g' is not a valid integer value StrToInt64  StrToInt64 EConvertError: '0x1g' is not a valid integer value StrToUInt  StrToUInt EConvertError: '0x1g' is not a valid integer value StrToUInt64  StrToUInt64 EConvertError: '0x1g' is not a valid integer value
[0x0] Integer 0/0 Byte 0/0 ShortInt 0/0 Word 0/0 SmallInt 0/0 Cardinal 0/0 Int64 0/0 UInt64 0/0 NativeInt 0/0 NativeUInt 0/0
    TryStrToInt TRUE 0 TryStrToInt64 TRUE 0 TryStrToUInt64 TRUE 0 TryStrToUInt TRUE 0
    StrToIntDef 0 StrToInt64Def 0 StrToUIntDef 0 StrToUInt64Def 0
    StrToInt 0 StrToInt64 0 StrToUInt 0 StrToUInt64 0
[#0] Integer 0/1 Byte 0/1 ShortInt 0/1 Word 0/1 SmallInt 0/1 Cardinal 0/1 Int64 0/1 UInt64 0/1 NativeInt 0/1 NativeUInt 0/1
    TryStrToInt FALSE 0 TryStrToInt64 FALSE 0 TryStrToUInt64 FALSE 0 TryStrToUInt FALSE 0
    StrToIntDef -1 StrToInt64Def -1 StrToUIntDef 7 StrToUInt64Def 9
    StrToInt  StrToInt EConvertError: '#0' is not a valid integer value StrToInt64  StrToInt64 EConvertError: '#0' is not a valid integer value StrToUInt  StrToUInt EConvertError: '#0' is not a valid integer value StrToUInt64  StrToUInt64 EConvertError: '#0' is not a valid integer value
[ #0] Integer 0/2 Byte 0/2 ShortInt 0/2 Word 0/2 SmallInt 0/2 Cardinal 0/2 Int64 0/2 UInt64 0/2 NativeInt 0/2 NativeUInt 0/2
    TryStrToInt FALSE 0 TryStrToInt64 FALSE 0 TryStrToUInt64 FALSE 0 TryStrToUInt FALSE 0
    StrToIntDef -1 StrToInt64Def -1 StrToUIntDef 7 StrToUInt64Def 9
    StrToInt  StrToInt EConvertError: ' #0' is not a valid integer value StrToInt64  StrToInt64 EConvertError: ' #0' is not a valid integer value StrToUInt  StrToUInt EConvertError: ' #0' is not a valid integer value StrToUInt64  StrToUInt64 EConvertError: ' #0' is not a valid integer value
[-#0] Integer 0/2 Byte 0/2 ShortInt 0/2 Word 0/2 SmallInt 0/2 Cardinal 0/2 Int64 0/2 UInt64 0/2 NativeInt 0/2 NativeUInt 0/2
    TryStrToInt FALSE 0 TryStrToInt64 FALSE 0 TryStrToUInt64 FALSE 0 TryStrToUInt FALSE 0
    StrToIntDef -1 StrToInt64Def -1 StrToUIntDef 7 StrToUInt64Def 9
    StrToInt  StrToInt EConvertError: '-#0' is not a valid integer value StrToInt64  StrToInt64 EConvertError: '-#0' is not a valid integer value StrToUInt  StrToUInt EConvertError: '-#0' is not a valid integer value StrToUInt64  StrToUInt64 EConvertError: '-#0' is not a valid integer value
[92233720368547758080] Integer 922337203/10 Byte 179/10 ShortInt -77/10 Word 49075/10 SmallInt -16461/10 Cardinal 0/19 Int64 -9223372036854775808/19 UInt64 9223372036854775808/20 NativeInt -9223372036854775808/19 NativeUInt 9223372036854775808/20
    TryStrToInt FALSE 922337203 TryStrToInt64 FALSE -9223372036854775808 TryStrToUInt64 FALSE 9223372036854775808 TryStrToUInt FALSE 0
    StrToIntDef -1 StrToInt64Def -1 StrToUIntDef 7 StrToUInt64Def 9
    StrToInt  StrToInt EConvertError: '92233720368547758080' is not a valid integer value StrToInt64  StrToInt64 EConvertError: '92233720368547758080' is not a valid integer value StrToUInt  StrToUInt EConvertError: '92233720368547758080' is not a valid integer value StrToUInt64  StrToUInt64 EConvertError: '92233720368547758080' is not a valid integer value
[-92233720368547758080] Integer -922337203/11 Byte 77/11 ShortInt 77/11 Word 16461/11 SmallInt 16461/11 Cardinal 0/21 Int64 -9223372036854775808/21 UInt64 0/2 NativeInt -9223372036854775808/21 NativeUInt 0/2
    TryStrToInt FALSE -922337203 TryStrToInt64 FALSE -9223372036854775808 TryStrToUInt64 FALSE 0 TryStrToUInt FALSE 0
    StrToIntDef -1 StrToInt64Def -1 StrToUIntDef 7 StrToUInt64Def 9
    StrToInt  StrToInt EConvertError: '-92233720368547758080' is not a valid integer value StrToInt64  StrToInt64 EConvertError: '-92233720368547758080' is not a valid integer value StrToUInt  StrToUInt EConvertError: '-92233720368547758080' is not a valid integer value StrToUInt64  StrToUInt64 EConvertError: '-92233720368547758080' is not a valid integer value
[18446744073709551619] Integer 1844674407/11 Byte 103/11 ShortInt 103/11 Word 32615/11 SmallInt 32615/11 Cardinal 2576980377/20 Int64 1844674407370955161/20 UInt64 1844674407370955161/20 NativeInt 1844674407370955161/20 NativeUInt 1844674407370955161/20
    TryStrToInt FALSE 1844674407 TryStrToInt64 FALSE 1844674407370955161 TryStrToUInt64 FALSE 1844674407370955161 TryStrToUInt FALSE 2576980377
    StrToIntDef -1 StrToInt64Def -1 StrToUIntDef 7 StrToUInt64Def 9
    StrToInt  StrToInt EConvertError: '18446744073709551619' is not a valid integer value StrToInt64  StrToInt64 EConvertError: '18446744073709551619' is not a valid integer value StrToUInt  StrToUInt EConvertError: '18446744073709551619' is not a valid integer value StrToUInt64  StrToUInt64 EConvertError: '18446744073709551619' is not a valid integer value
[-0] Integer 0/0 Byte 0/0 ShortInt 0/0 Word 0/0 SmallInt 0/0 Cardinal 0/0 Int64 0/0 UInt64 0/0 NativeInt 0/0 NativeUInt 0/0
    TryStrToInt TRUE 0 TryStrToInt64 TRUE 0 TryStrToUInt64 TRUE 0 TryStrToUInt TRUE 0
    StrToIntDef 0 StrToInt64Def 0 StrToUIntDef 0 StrToUInt64Def 0
    StrToInt 0 StrToInt64 0 StrToUInt 0 StrToUInt64 0
[12#9] Integer 12/3 Byte 12/3 ShortInt 12/3 Word 12/3 SmallInt 12/3 Cardinal 12/3 Int64 12/3 UInt64 12/3 NativeInt 12/3 NativeUInt 12/3
    TryStrToInt FALSE 12 TryStrToInt64 FALSE 12 TryStrToUInt64 FALSE 12 TryStrToUInt FALSE 12
    StrToIntDef -1 StrToInt64Def -1 StrToUIntDef 7 StrToUInt64Def 9
    StrToInt  StrToInt EConvertError: '12#9' is not a valid integer value StrToInt64  StrToInt64 EConvertError: '12#9' is not a valid integer value StrToUInt  StrToUInt EConvertError: '12#9' is not a valid integer value StrToUInt64  StrToUInt64 EConvertError: '12#9' is not a valid integer value
[#912] Integer 0/1 Byte 0/1 ShortInt 0/1 Word 0/1 SmallInt 0/1 Cardinal 0/1 Int64 0/1 UInt64 0/1 NativeInt 0/1 NativeUInt 0/1
    TryStrToInt FALSE 0 TryStrToInt64 FALSE 0 TryStrToUInt64 FALSE 0 TryStrToUInt FALSE 0
    StrToIntDef -1 StrToInt64Def -1 StrToUIntDef 7 StrToUInt64Def 9
    StrToInt  StrToInt EConvertError: '#912' is not a valid integer value StrToInt64  StrToInt64 EConvertError: '#912' is not a valid integer value StrToUInt  StrToUInt EConvertError: '#912' is not a valid integer value StrToUInt64  StrToUInt64 EConvertError: '#912' is not a valid integer value
[-012] Integer -12/0 Byte 244/0 ShortInt -12/0 Word 65524/0 SmallInt -12/0 Cardinal 4294967284/0 Int64 -12/0 UInt64 0/3 NativeInt -12/0 NativeUInt 0/3
    TryStrToInt TRUE -12 TryStrToInt64 TRUE -12 TryStrToUInt64 FALSE 0 TryStrToUInt FALSE 4294967284
    StrToIntDef -12 StrToInt64Def -12 StrToUIntDef 7 StrToUInt64Def 9
    StrToInt -12 StrToInt64 -12 StrToUInt  StrToUInt EConvertError: '-012' is not a valid integer value StrToUInt64  StrToUInt64 EConvertError: '-012' is not a valid integer value
[-00a] Integer 0/4 Byte 0/4 ShortInt 0/4 Word 0/4 SmallInt 0/4 Cardinal 0/4 Int64 0/4 UInt64 0/4 NativeInt 0/4 NativeUInt 0/4
    TryStrToInt FALSE 0 TryStrToInt64 FALSE 0 TryStrToUInt64 FALSE 0 TryStrToUInt FALSE 0
    StrToIntDef -1 StrToInt64Def -1 StrToUIntDef 7 StrToUInt64Def 9
    StrToInt  StrToInt EConvertError: '-00a' is not a valid integer value StrToInt64  StrToInt64 EConvertError: '-00a' is not a valid integer value StrToUInt  StrToUInt EConvertError: '-00a' is not a valid integer value StrToUInt64  StrToUInt64 EConvertError: '-00a' is not a valid integer value
[-0x01] Integer -1/0 Byte 255/0 ShortInt -1/0 Word 65535/0 SmallInt -1/0 Cardinal 4294967295/0 Int64 -1/0 UInt64 0/5 NativeInt -1/0 NativeUInt 0/5
    TryStrToInt TRUE -1 TryStrToInt64 TRUE -1 TryStrToUInt64 FALSE 0 TryStrToUInt FALSE 4294967295
    StrToIntDef -1 StrToInt64Def -1 StrToUIntDef 7 StrToUInt64Def 9
    StrToInt -1 StrToInt64 -1 StrToUInt  StrToUInt EConvertError: '-0x01' is not a valid integer value StrToUInt64  StrToUInt64 EConvertError: '-0x01' is not a valid integer value
[-0#01] Integer 0/0 Byte 0/0 ShortInt 0/0 Word 0/0 SmallInt 0/0 Cardinal 0/0 Int64 0/0 UInt64 0/0 NativeInt 0/0 NativeUInt 0/0
    TryStrToInt TRUE 0 TryStrToInt64 TRUE 0 TryStrToUInt64 TRUE 0 TryStrToUInt TRUE 0
    StrToIntDef 0 StrToInt64Def 0 StrToUIntDef 0 StrToUInt64Def 0
    StrToInt 0 StrToInt64 0 StrToUInt 0 StrToUInt64 0
[18446744073709551615a] Integer 1844674407/11 Byte 103/11 ShortInt 103/11 Word 32615/11 SmallInt 32615/11 Cardinal 2576980377/20 Int64 1844674407370955161/20 UInt64 18446744073709551615/21 NativeInt 1844674407370955161/20 NativeUInt 18446744073709551615/21
    TryStrToInt FALSE 1844674407 TryStrToInt64 FALSE 1844674407370955161 TryStrToUInt64 FALSE 18446744073709551615 TryStrToUInt FALSE 2576980377
    StrToIntDef -1 StrToInt64Def -1 StrToUIntDef 7 StrToUInt64Def 9
    StrToInt  StrToInt EConvertError: '18446744073709551615a' is not a valid integer value StrToInt64  StrToInt64 EConvertError: '18446744073709551615a' is not a valid integer value StrToUInt  StrToUInt EConvertError: '18446744073709551615a' is not a valid integer value StrToUInt64  StrToUInt64 EConvertError: '18446744073709551615a' is not a valid integer value
[1.5a] Double  1.50000000000000E+0000/4 Single  1.50000000000000E+0000/4 Currency 1.5/4
[a] Double  0.00000000000000E+0000/1 Single  0.00000000000000E+0000/1 Currency 0/1
[] Double  0.00000000000000E+0000/1 Single  0.00000000000000E+0000/1 Currency 0/1
[ ] Double  0.00000000000000E+0000/2 Single  0.00000000000000E+0000/2 Currency 0/2
[ 1.5] Double  1.50000000000000E+0000/0 Single  1.50000000000000E+0000/0 Currency 1.5/0
[1.5 ] Double  1.50000000000000E+0000/4 Single  1.50000000000000E+0000/4 Currency 1.5/4
[1 .5] Double  1.00000000000000E+0000/2 Single  1.00000000000000E+0000/2 Currency 1/2
[+1.5] Double  1.50000000000000E+0000/0 Single  1.50000000000000E+0000/0 Currency 1.5/0
[-1.5] Double -1.50000000000000E+0000/0 Single -1.50000000000000E+0000/0 Currency -1.5/0
[.5] Double  5.00000000000000E-0001/0 Single  5.00000000000000E-0001/0 Currency 0.5/0
[5.] Double  5.00000000000000E+0000/0 Single  5.00000000000000E+0000/0 Currency 5/0
[.] Double  0.00000000000000E+0000/0 Single  0.00000000000000E+0000/0 Currency 0/0
[-] Double  0.00000000000000E+0000/2 Single  0.00000000000000E+0000/2 Currency 0/2
[1e] Double  1.00000000000000E+0000/3 Single  1.00000000000000E+0000/3 Currency 1/3
[1e+] Double  1.00000000000000E+0000/4 Single  1.00000000000000E+0000/4 Currency 1/4
[1e5x] Double  1.00000000000000E+0005/4 Single  1.00000000000000E+0005/4 Currency 100000/4
[1.5e3] Double  1.50000000000000E+0003/0 Single  1.50000000000000E+0003/0 Currency 1500/0
[12#03] Double  1.20000000000000E+0001/0 Single  1.20000000000000E+0001/0 Currency 12/0
[$10] Double  0.00000000000000E+0000/1 Single  0.00000000000000E+0000/1 Currency 0/1
[INF] Double  0.00000000000000E+0000/1 Single  0.00000000000000E+0000/1 Currency 0/1
[1,5] Double  1.00000000000000E+0000/2 Single  1.00000000000000E+0000/2 Currency 1/2
[1.2.3] Double  1.20000000000000E+0000/4 Single  1.20000004768372E+0000/4 Currency 1.2/4
[-.5e-1] Double -5.00000000000000E-0002/0 Single -5.00000007450581E-0002/0 Currency -0.05/0
[1.5e] Double  1.50000000000000E+0000/5 Single  1.50000000000000E+0000/5 Currency 1.5/5
[-1.5x] Double -1.50000000000000E+0000/5 Single -1.50000000000000E+0000/5 Currency -1.5/5
[-.] Double  0.00000000000000E+0000/0 Single  0.00000000000000E+0000/0 Currency 0/0
[.e5] Double  0.00000000000000E+0000/0 Single  0.00000000000000E+0000/0 Currency 0/0
[e5] Double  0.00000000000000E+0000/0 Single  0.00000000000000E+0000/0 Currency 0/0
[1.5e+5x] Double  1.50000000000000E+0005/7 Single  1.50000000000000E+0005/7 Currency 150000/7
[1e400x] Double                    +Inf/6 Single                    +Inf/6 Currency -922337203685477.5808/6
[..] Double  0.00000000000000E+0000/2 Single  0.00000000000000E+0000/2 Currency 0/2
[.5.] Double  5.00000000000000E-0001/3 Single  5.00000000000000E-0001/3 Currency 0.5/3
[1e2.5] Double  1.00000000000000E+0002/4 Single  1.00000000000000E+0002/4 Currency 100/4
[ -] Double  0.00000000000000E+0000/3 Single  0.00000000000000E+0000/3 Currency 0/3
[- 1] Double  0.00000000000000E+0000/2 Single  0.00000000000000E+0000/2 Currency 0/2
[1e-5x] Double  1.00000000000000E-0005/5 Single  9.99999974737875E-0006/5 Currency 0/5
[0.1e1a] Double  1.00000000000000E+0000/6 Single  1.00000000000000E+0000/6 Currency 1/6
[0.00005] Currency 0/0
[0.00015] Currency 0.0001/0
[0.000051] Currency 0.0001/0
[922337203685477.5807] Currency -922337203685477.5808/0
[-922337203685477.5808] Currency -922337203685477.5808/0
[1e15] Currency -922337203685477.5808/0
[123456789012.34565] Currency 123456789012.3456/0
[1.5x] Currency 1.5/4
[1e15x] Currency -922337203685477.5808/5
[0.00025] Currency 0.0002/0
[-0.00005] Currency 0/0
[1E400] Currency -922337203685477.5808/0
[99999999999999999999] Currency -922337203685477.5808/0
*)
