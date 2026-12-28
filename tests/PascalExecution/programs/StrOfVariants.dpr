program StrOfVariants;

// Str of a Variant and an OleVariant, with a width and decimals and without, into a string of each kind, as dcc64 37.0
// converts it (TO-DO-PAS "Native Pascal: Str of a Variant Lowered", its probes): the variant's value as a Double, written
// as a real is, 23 characters wide without a width (42 ' 4.20000000000000E+0001', True -1, a date its number, Unassigned
// 0), cut to a string[5]; EVariantTypeCastError for a text that is no number and for Null, after which Write writes to
// the console again; W1057 and W1058 where dcc64 warns of them.
// dcc64 37.0 prints the same, in a program built with {$O-} and with {$O+}.

{$APPTYPE CONSOLE}

uses System.SysUtils, System.Variants;
type
  TA1251 = type AnsiString(1251);
  TS5 = string[5];
var
  V: Variant; O: OleVariant;
  S: string; A: AnsiString; A51: TA1251; U: UTF8String; R: RawByteString; SS: ShortString; S5: TS5; W: WideString;

procedure Try1(const Name: string; const X: Variant);
var
  T: string;
begin
  try
    Str(X, T);
    WriteLn(Name, '=', T, '|');
  except
    on E: Exception do WriteLn(Name, ' ', E.ClassName, ': ', E.Message);
  end;
end;

procedure Try2(const Name: string; const X: Variant);
var
  T: string;
begin
  try
    Str(X:10:3, T);
    WriteLn(Name, '=', T, '|');
  except
    on E: Exception do WriteLn(Name, ' ', E.ClassName, ': ', E.Message);
  end;
end;

begin
  V := 42;
  Str(V, S); WriteLn('S=', S, '|');
  Str(V, A); WriteLn('A=', A, '|');
  Str(V, SS); WriteLn('SS=', SS, '|');
  Str(V:6, S); WriteLn('S:6=', S, '|');
  Str(V:0, S); WriteLn('S:0=', S, '|');
  Str(V:-3, S); WriteLn('S:-3=', S, '|');
  Str(V:3:0, S); WriteLn('S:3:0=', S, '|');
  Str(V, A51); WriteLn('A51=', A51, '|');
  Str(V, U); WriteLn('U=', U, '|');
  Str(V, R); WriteLn('R=', R, '|');
  Str(V, S5); WriteLn('S5=', S5, '|');
  Str(V, W); WriteLn('W=', W, '|');
  V := 3.5;
  Str(V, S); WriteLn('real S=', S, '|');
  Str(V:8:2, S); WriteLn('real S:8:2=', S, '|');
  O := 7;
  Str(O, S); WriteLn('ole S=', S, '|');
  Try1('text', 'text');
  Try1('num text', '12.5');
  Try1('bool', True);
  Try1('null', Null);
  Try1('unassigned', Unassigned);
  Try1('int64', Int64(1) shl 40);
  Try1('currency', Currency(1.25));
  Try1('date', EncodeDate(2000, 1, 2));
  Try1('byte', Byte(200));
  Try2('int', 5);
  Try2('neg', -2.25);
end.

(* Output:
S= 4.20000000000000E+0001|
A= 4.20000000000000E+0001|
SS= 4.20000000000000E+0001|
S:6= 4.2E+0001|
S:0= 4.2E+0001|
S:-3= 4.2E+0001|
S:3:0= 42|
A51= 4.20000000000000E+0001|
U= 4.20000000000000E+0001|
R= 4.20000000000000E+0001|
S5= 4.20|
W= 4.20000000000000E+0001|
real S= 3.50000000000000E+0000|
real S:8:2=    3.50|
ole S= 7.00000000000000E+0000|
text EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Double)
num text= 1.25000000000000E+0001|
bool=-1.00000000000000E+0000|
null EVariantTypeCastError: Could not convert variant of type (Null) into type (Double)
unassigned= 0.00000000000000E+0000|
int64= 1.09951162777600E+0012|
currency= 1.25000000000000E+0000|
date= 3.65270000000000E+0004|
byte= 2.00000000000000E+0002|
int=     5.000|
neg=    -2.250|
*)
