program StringCodePageOfUTF8String;
{ StringCodePage of a byte string constant and of a typecast between byte strings (TO-DO-PAS "Native Pascal:
  StringCodePage of a UTF8String as dcc64's"), as dcc64 37.0's program runs it: a constant cast to a byte string type
  (UTF8String('q'), AnsiString(1251)'s, a true constant of one) is made in its type's code page, also given to a
  RawByteString; a byte string cast to another byte string type (UTF8String(A), AnsiString(U)) is the very string, its
  bytes and its code page kept, given to a parameter or a variable of the type it is cast to, where an assignment
  without a cast converts it; a string or a character cast to one is converted to the type's code page. }

{$APPTYPE CONSOLE}

type
  Cyrillic = type AnsiString(1251);
  Dos = type AnsiString(437);

const
  KU: UTF8String = 'q';
  KUE: UTF8String = '';
  KC: Cyrillic = 'q';
  KA: AnsiString = 'q';
  KR: RawByteString = 'q';
  KT = UTF8String('q');
  KTC = Cyrillic('q');
  KS = 'q';

var
  S: string;
  A, A2: AnsiString;
  U, U2: UTF8String;
  R: RawByteString;
  C: Cyrillic;
  D: Dos;
  W: WideString;
  P: PAnsiChar;
  CH: AnsiChar;
  WC: Char;

function MakeU: UTF8String;
begin
  Result := 'r';
end;

function MakeC: Cyrillic;
begin
  Result := 'r';
end;

procedure Show(const What: string; CodePage: Word);
begin
  if CodePage = DefaultSystemCodePage then
    WriteLn(What, ' the system''s')
  else
    WriteLn(What, ' ', CodePage);
end;

{ A string's code page, the system's named so, its length and its bytes. }
procedure Bytes(const What: string; const X: RawByteString);
var
  I: Integer;
begin
  if StringCodePage(X) = DefaultSystemCodePage then
    Write(What, ' the system''s, ', Length(X), ':')
  else
    Write(What, ' ', StringCodePage(X), ', ', Length(X), ':');
  for I := 1 to Length(X) do
    Write(' ', Ord(X[I]));
  WriteLn;
end;

procedure TakeU(const X: UTF8String);
begin
  Bytes('UTF8String parameter', X);
end;

procedure TakeA(const X: AnsiString);
begin
  Bytes('AnsiString parameter', X);
end;

begin
  S := 's';
  A := 'a';
  U := 'u';
  R := 'r';
  C := 'c';
  D := 'd';
  W := 'w';
  P := 'p';
  CH := 'h';
  WC := 'w';
  Show('UTF8String(''q'')', StringCodePage(UTF8String('q')));
  Show('UTF8String('''')', StringCodePage(UTF8String('')));
  Show('UTF8String(''qq'')', StringCodePage(UTF8String('qq')));
  Show('UTF8String(#$E9)', StringCodePage(UTF8String(#$E9)));
  Show('RawByteString(''q'')', StringCodePage(RawByteString('q')));
  Show('AnsiString(''q'')', StringCodePage(AnsiString('q')));
  Show('Cyrillic(''q'')', StringCodePage(Cyrillic('q')));
  Show('Dos(''qq'')', StringCodePage(Dos('qq')));
  Show('UTF8String(S)', StringCodePage(UTF8String(S)));
  Show('UTF8String(A)', StringCodePage(UTF8String(A)));
  Show('UTF8String(C)', StringCodePage(UTF8String(C)));
  Show('Cyrillic(U)', StringCodePage(Cyrillic(U)));
  Show('Cyrillic(S)', StringCodePage(Cyrillic(S)));
  Show('AnsiString(U)', StringCodePage(AnsiString(U)));
  Show('RawByteString(U)', StringCodePage(RawByteString(U)));
  Show('UTF8String(R)', StringCodePage(UTF8String(R)));
  Show('UTF8String(W)', StringCodePage(UTF8String(W)));
  Show('UTF8String(P)', StringCodePage(UTF8String(P)));
  Show('UTF8String(CH)', StringCodePage(UTF8String(CH)));
  Show('UTF8String(WC)', StringCodePage(UTF8String(WC)));
  Show('KU', StringCodePage(KU));
  Show('KUE', StringCodePage(KUE));
  Show('KC', StringCodePage(KC));
  Show('KA', StringCodePage(KA));
  Show('KR', StringCodePage(KR));
  Show('KT', StringCodePage(KT));
  Show('KTC', StringCodePage(KTC));
  Show('KS', StringCodePage(KS));
  Show('UTF8String(KS)', StringCodePage(UTF8String(KS)));
  Show('MakeU', StringCodePage(MakeU));
  Show('MakeC', StringCodePage(MakeC));
  Show('U', StringCodePage(U));
  Show('C', StringCodePage(C));
  Show('D', StringCodePage(D));
  Show('U + U', StringCodePage(U + U));
  Show('C + C', StringCodePage(C + C));
  Show('U + ''x''', StringCodePage(U + 'x'));
  Show('C + ''x''', StringCodePage(C + 'x'));
  Show('Copy(U)', StringCodePage(Copy(U, 1, 1)));
  Show('Copy(C)', StringCodePage(Copy(C, 1, 1)));
  Show('UTF8Encode', StringCodePage(UTF8Encode('x')));
  Show('PAnsiChar', StringCodePage(P));
  Show('AnsiChar', StringCodePage(CH));
  R := U;
  Show('R := U', StringCodePage(R));
  R := C;
  Show('R := C', StringCodePage(R));
  R := UTF8String('q');
  Show('R := UTF8String(''q'')', StringCodePage(R));
  R := Cyrillic('q');
  Show('R := Cyrillic(''q'')', StringCodePage(R));
  U := 'q';
  Show('U := ''q''', StringCodePage(U));

  S := 'a' + #$E9;
  A := AnsiString(S);
  U := UTF8String(S);
  C := Cyrillic(S);
  Bytes('A', A);
  Bytes('U', U);
  Bytes('C', C);
  U2 := UTF8String(A);
  Bytes('U2 := UTF8String(A)', U2);
  U2 := UTF8String(C);
  Bytes('U2 := UTF8String(C)', U2);
  A2 := AnsiString(U);
  Bytes('A2 := AnsiString(U)', A2);
  Bytes('UTF8String(A)', UTF8String(A));
  Bytes('AnsiString(U)', AnsiString(U));
  Bytes('Cyrillic(U)', Cyrillic(U));
  R := UTF8String(A);
  Bytes('R := UTF8String(A)', R);
  TakeU(UTF8String(A));
  TakeA(AnsiString(U));
  WriteLn(Length(UTF8String(A)), ' ', Length(AnsiString(U)));
  WriteLn(string(UTF8String(A)) = S, ' ', string(AnsiString(U)) = S, ' ', string(Cyrillic(U)) = S);
end.

(* Output:
UTF8String('q') 65001
UTF8String('') the system's
UTF8String('qq') 65001
UTF8String(#$E9) 65001
RawByteString('q') the system's
AnsiString('q') the system's
Cyrillic('q') 1251
Dos('qq') 437
UTF8String(S) 65001
UTF8String(A) the system's
UTF8String(C) 1251
Cyrillic(U) 65001
Cyrillic(S) 1251
AnsiString(U) 65001
RawByteString(U) 65001
UTF8String(R) the system's
UTF8String(W) 65001
UTF8String(P) 65001
UTF8String(CH) 65001
UTF8String(WC) 65001
KU 65001
KUE the system's
KC 1251
KA the system's
KR the system's
KT 65001
KTC 1251
KS 1200
UTF8String(KS) 65001
MakeU 65001
MakeC 1251
U 65001
C 1251
D 437
U + U 65001
C + C 1251
U + 'x' 65001
C + 'x' 1251
Copy(U) 65001
Copy(C) 1251
UTF8Encode 65001
PAnsiChar the system's
AnsiChar the system's
R := U 65001
R := C 1251
R := UTF8String('q') 65001
R := Cyrillic('q') 1251
U := 'q' 65001
A the system's, 2: 97 233
U 65001, 3: 97 195 169
C 1251, 2: 97 101
U2 := UTF8String(A) the system's, 2: 97 233
U2 := UTF8String(C) 1251, 2: 97 101
A2 := AnsiString(U) 65001, 3: 97 195 169
UTF8String(A) the system's, 2: 97 233
AnsiString(U) 65001, 3: 97 195 169
Cyrillic(U) 65001, 3: 97 195 169
R := UTF8String(A) the system's, 2: 97 233
UTF8String parameter the system's, 2: 97 233
AnsiString parameter 65001, 3: 97 195 169
2 3
TRUE TRUE TRUE
*)
