program AnsiCharLiterals;

{ Character literals of #128 to #255 as AnsiChar values, as dcc64 37.0 takes them (TO-DO-PAS "Native Pascal: Character
  Literals #128 to #255 as AnsiChar Values"): with HIGHCHARUNICODE off, Delphi's default, a control string of #128 to
  #255 in decimal or in one or two hexadecimal digits, and a quoted character the ANSI code page holds as a byte of #128
  or above ('é', '€'), written alone, is the AnsiChar of that byte (SizeOf 1); among other characters, the character the
  code page makes of it. An AnsiChar is that character given to a string, a constant given to a Char too but a constant's
  name, which is its byte's code; its byte as it is given to a byte string of any code page. The source is UTF-8 with a
  byte-order mark, and the ANSI code page 1252's, as the tests' machine has it. dcc64 37.0 prints the same. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Variants;

type
  TA1251 = type AnsiString(1251);

const
  K = #128;
  KK = K;
  KH = #$C8;
  KH4 = #$00C8;
  KS = 'a'#233'b';
  KA = AnsiChar(128);
  KT: Char = #128;
  KTK: Char = K;
  KTArr: array[0..1] of Char = (#128, #129);
  KP = #128 + 'a';
  KR = #128 + #129;
  KE = '€';

var
  S: string;
  W: WideString;
  A: AnsiString;
  U: UTF8String;
  R: RawByteString;
  A1: TA1251;
  SS: ShortString;
  C: Char;
  AC: AnsiChar;
  V: Variant;

procedure Show(const Name, S: string);
var
  I: Integer;
begin
  Write(Name, ' ', Length(S), ':');
  for I := 1 to Length(S) do Write(' ', Ord(S[I]));
  WriteLn;
end;

procedure ShowA(const Name: string; const S: RawByteString);
var
  I: Integer;
begin
  Write(Name, ' ', StringCodePage(S), ' ', Length(S), ':');
  for I := 1 to Length(S) do Write(' ', Ord(S[I]));
  WriteLn;
end;

procedure TakeChar(X: Char);
begin
  WriteLn('TakeChar ', Ord(X));
end;

procedure TakeString(const X: string);
begin
  Show('TakeString', X);
end;

begin
  S := #128; Show('#128', S);
  S := #$80; Show('#$80', S);
  S := #$080; Show('#$080', S);
  S := #0128; Show('#0128', S);
  S := #233; Show('#233', S);
  S := 'a'#128'b'; Show('a#128b', S);
  S := #128#129; Show('#128#129', S);
  S := #128#$0129; Show('#128#$0129', S);
  S := K; Show('K', S);
  S := KA; Show('KA', S);
  S := KS; Show('KS', S);
  S := KH4; Show('KH4', S);
  Show('KP', KP); Show('KR', KR);
  W := 'x'#128; Show('WideString', W);
  C := #128; WriteLn('C #128 ', Ord(C));
  C := #$0080; WriteLn('C #$0080 ', Ord(C));
  C := K; WriteLn('C K ', Ord(C));
  C := KK; WriteLn('C KK ', Ord(C));
  C := (#128); WriteLn('C (#128) ', Ord(C));
  C := AnsiChar(128); WriteLn('C AnsiChar(128) ', Ord(C));
  C := AnsiChar(K); WriteLn('C AnsiChar(K) ', Ord(C));
  C := AnsiChar(KA); WriteLn('C AnsiChar(KA) ', Ord(C));
  C := Pred(#129); WriteLn('C Pred(#129) ', Ord(C));
  WriteLn('typed ', Ord(KT), ' ', Ord(KTK), ' ', Ord(KTArr[0]), ' ', Ord(KTArr[1]));
  TakeChar(#128); TakeChar(K);
  TakeString(#128); TakeString(KA);
  WriteLn('casts ', Ord(Char(#128)), ' ', Ord(Char(K)), ' ', Ord(WideChar(#$80)), ' ', Ord(AnsiChar(#128)));
  WriteLn('SizeOf ', SizeOf(#128), ' ', SizeOf(#127), ' ', SizeOf(#$80), ' ', SizeOf(#$0080), ' ', SizeOf(K), ' ', SizeOf(KH), ' ',
    SizeOf(KH4), ' ', SizeOf(KR));
  WriteLn('Ord ', Ord(#128), ' ', Ord(#233), ' ', Ord(K), ' ', Ord(KH), ' ', Ord(KH4));
  WriteLn('Succ ', Ord(Succ(#128)), ' ', SizeOf(Succ(#128)), ' ', Ord(High(#128)), ' ', Ord(Low(#128)));
  AC := #128; WriteLn('AnsiChar ', Ord(AC));
  A := #128; ShowA('AnsiString', A);
  A := 'a'#128; ShowA('AnsiString a#128', A);
  A := 'b'; A := A + #128; ShowA('AnsiString +', A);
  U := #233; ShowA('UTF8String', U);
  U := K; ShowA('UTF8String K', U);
  U := 'a'#233; ShowA('UTF8String a#233', U);
  U := 'b'; U := U + #233; ShowA('UTF8String +', U);
  A1 := #233; ShowA('AnsiString(1251)', A1);
  R := #233; ShowA('RawByteString', R);
  SS := #233; WriteLn('ShortString ', Length(SS), ' ', Ord(SS[1]));
  S := 'b'; S := S + #128; Show('string +', S);
  S := 'b'; S := #128 + S; Show('+ string', S);
  C := Chr(8364);
  WriteLn('compare ', C = #128, ' ', C = K, ' ', C = AnsiChar(128), ' ', #128 = C);
  S := Chr(8364);
  WriteLn('string compare ', S = #128, ' ', S[1] = #128, ' ', Pos(#128, S), ' ', S = K);
  A := #128;
  WriteLn('AnsiString compare ', A = #128, ' ', A[1] = #128, ' ', Pos(#128, A));
  case C of
    #128: WriteLn('case #128');
  else
    WriteLn('case else');
  end;
  case C of
    K: WriteLn('case K');
  else
    WriteLn('case else');
  end;
  AC := #128;
  WriteLn('set ', AC in [#128], ' ', AC in [#127..#255], ' ', AnsiChar(#129) in [#128]);
  V := #128; WriteLn('Variant ', VarType(V), ' ', Ord(string(V)[1]));
  S := StringOfChar(#128, 2); Show('StringOfChar', S);
  S := Format('%s', [#128]); Show('Format #128', S);
  S := Format('%s', [KA]); Show('Format KA', S);
  AC := AnsiChar(128);
  S := AC; Show('variable', S);
  S := 'x' + AC; Show('x + variable', S);
  S := AC + 'x'; Show('variable + x', S);
  W := AC; Show('variable WideString', W);
  TakeString(AC);
  V := AC; WriteLn('variable Variant ', VarType(V), ' ', Ord(string(V)[1]));
  AC := AnsiChar(200);
  U := AC; ShowA('variable UTF8String', U);
  A1 := AC; ShowA('variable AnsiString(1251)', A1);
  WriteLn('quoted ', SizeOf('é'), ' ', SizeOf('€'), ' ', SizeOf('Œ'), ' ', SizeOf('Ā'), ' ', SizeOf('й'), ' ', Ord('é'), ' ', Ord('€'),
    ' ', Ord(KE), ' ', Ord('Œ'));
  S := 'é'; Show('e acute', S);
  S := '€'; Show('euro', S);
  U := '€'; ShowA('UTF8String euro', U);
  A1 := 'é'; ShowA('AnsiString(1251) e acute', A1);
{$HIGHCHARUNICODE ON}
  WriteLn('HIGHCHARUNICODE ON ', SizeOf(#128), ' ', Ord(#128), ' ', SizeOf('é'), ' ', SizeOf('€'));
  S := #128; Show('ON #128', S);
  U := #233; ShowA('ON UTF8String', U);
{$HIGHCHARUNICODE OFF}
  WriteLn('HIGHCHARUNICODE OFF ', SizeOf(#128), ' ', Ord(#128));
end.

(* Output:
#128 1: 8364
#$80 1: 8364
#$080 1: 128
#0128 1: 8364
#233 1: 233
a#128b 3: 97 8364 98
#128#129 2: 8364 129
#128#$0129 2: 8364 297
K 1: 8364
KA 1: 8364
KS 3: 97 233 98
KH4 1: 200
KP 2: 8364 97
KR 2: 8364 129
WideString 2: 120 8364
C #128 8364
C #$0080 128
C K 128
C KK 128
C (#128) 8364
C AnsiChar(128) 8364
C AnsiChar(K) 8364
C AnsiChar(KA) 128
C Pred(#129) 8364
typed 8364 128 8364 129
TakeChar 8364
TakeChar 128
TakeString 1: 8364
TakeString 1: 8364
casts 8364 128 8364 128
SizeOf 1 2 1 2 1 1 2 8
Ord 128 233 128 200 200
Succ 129 1 255 0
AnsiChar 128
AnsiString 1252 1: 128
AnsiString a#128 1252 2: 97 128
AnsiString + 1252 2: 98 128
UTF8String 65001 1: 233
UTF8String K 65001 1: 128
UTF8String a#233 65001 3: 97 195 169
UTF8String + 65001 2: 98 233
AnsiString(1251) 1251 1: 233
RawByteString 1252 1: 233
ShortString 1 233
string + 2: 98 8364
+ string 2: 8364 98
compare TRUE FALSE TRUE TRUE
string compare TRUE TRUE 1 TRUE
AnsiString compare TRUE TRUE 1
case #128
case else
set TRUE TRUE FALSE
Variant 256 8364
StringOfChar 2: 8364 8364
Format #128 1: 128
Format KA 1: 128
variable 1: 8364
x + variable 2: 120 8364
variable + x 2: 8364 120
variable WideString 1: 8364
TakeString 1: 8364
variable Variant 256 8364
variable UTF8String 65001 1: 200
variable AnsiString(1251) 1251 1: 200
quoted 1 1 1 2 2 233 128 128 140
e acute 1: 233
euro 1: 8364
UTF8String euro 65001 1: 128
AnsiString(1251) e acute 1251 1: 233
HIGHCHARUNICODE ON 2 128 1 1
ON #128 1: 128
ON UTF8String 65001 2: 195 169
HIGHCHARUNICODE OFF 1 128
*)
