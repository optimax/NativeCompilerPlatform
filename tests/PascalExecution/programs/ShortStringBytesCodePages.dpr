program ShortStringBytesCodePages;

// A short string's bytes and a byte string's given to each other, assigned, passed, as a result, cast, inserted and
// searched, as dcc64 37.0 copies them (TO-DO-PAS "Native Pascal: ShortString Bytes Into Another Code Page", its probes):
// as they are, unconverted, whatever the byte string's code page (U := SS keeps the bytes $C8 $C9 in a UTF8String, SS :=
// U the UTF-8 bytes), a byte string constant its type's bytes (SS := TA1251(#$0418) $C8); joins of them, and their
// comparisons, through UTF-16 text as before (U := SS + 'y'). dcc64 37.0 prints the same, built with {$O-} and {$O+}.

{$APPTYPE CONSOLE}

uses System.SysUtils;
type
  TA1250 = type AnsiString(1250);
  TA1251 = type AnsiString(1251);
  TA1252 = type AnsiString(1252);
  TS5 = string[5];
  TAA = array[0..2] of AnsiChar;
const
  KSS: ShortString = #200#201'x';
var
  A: AnsiString; A50: TA1250; A51: TA1251; A52: TA1252; U: UTF8String; R: RawByteString;
  SS, SS2: ShortString; S5: TS5; S: string; W: WideString; AC: AnsiChar; AA: TAA; I: Integer;

procedure Show(const Name: string; const X: RawByteString);
var
  I: Integer;
  T: string;
begin
  T := '';
  for I := 1 to Length(X) do T := T + ' ' + IntToHex(Ord(X[I]), 2);
  WriteLn(Name, ' cp=', StringCodePage(X), ' len=', Length(X), ':', T);
end;

procedure ShowS(const Name: string; const X: ShortString);
var
  I: Integer;
  T: string;
begin
  T := '';
  for I := 1 to Length(X) do T := T + ' ' + IntToHex(Ord(X[I]), 2);
  WriteLn(Name, ' len=', Length(X), ':', T);
end;

procedure ShowW(const Name: string; const X: string);
var
  I: Integer;
  T: string;
begin
  T := '';
  for I := 1 to Length(X) do T := T + ' ' + IntToHex(Ord(X[I]), 4);
  WriteLn(Name, ' len=', Length(X), ':', T);
end;

procedure TakeU(const X: UTF8String); begin Show('TakeU', X); end;
procedure TakeA51(const X: TA1251); begin Show('TakeA51', X); end;
procedure TakeA50(X: TA1250); begin Show('TakeA50', X); end;
procedure TakeR(const X: RawByteString); begin Show('TakeR', X); end;
procedure TakeA(const X: AnsiString); begin Show('TakeA', X); end;
procedure TakeSS(const X: ShortString); begin ShowS('TakeSS', X); end;
function GetS5: TS5; begin Result := #200#201; end;
function GetU: UTF8String; begin Result := S5; end;
function GetA51: TA1251; begin Result := SS; end;
function GetSSOfU: ShortString; begin Result := U; end;

begin
  SS := #200#201'x';
  S5 := #200#201;
  A := SS; Show('A:=SS', A);
  A50 := SS; Show('A50:=SS', A50);
  A51 := SS; Show('A51:=SS', A51);
  A52 := SS; Show('A52:=SS', A52);
  U := SS; Show('U:=SS', U);
  R := SS; Show('R:=SS', R);
  A51 := S5; Show('A51:=S5', A51);
  U := S5; Show('U:=S5', U);
  U := KSS; Show('U:=KSS', U);
  A51 := KSS; Show('A51:=KSS', A51);
  U := GetS5; Show('U:=GetS5', U);
  A51 := GetS5; Show('A51:=GetS5', A51);
  Show('GetU', GetU);
  Show('GetA51', GetA51);
  TakeU(SS);
  TakeA51(SS);
  TakeA50(S5);
  TakeR(SS);
  TakeA(SS);
  U := UTF8String(SS); Show('U:=UTF8String(SS)', U);
  A51 := TA1251(SS); Show('A51:=TA1251(SS)', A51);
  S := SS; ShowW('S:=SS', S);
  W := SS; ShowW('W:=SS', W);
  U := SS + 'y'; Show('U:=SS+y', U);
  A51 := SS + 'y'; Show('A51:=SS+y', A51);
  U := Concat(SS, SS); Show('U:=Concat(SS,SS)', U);
  U := Copy(SS, 1, 2); Show('U:=Copy(SS,1,2)', U);
  { The other way: byte strings of each code page into a short string. }
  U := UTF8String(#$00E9#$0418);
  SS := U; ShowS('SS:=U', SS);
  A51 := TA1251(#$0418#$0419);
  SS := A51; ShowS('SS:=A51', SS);
  A50 := TA1250(#$0141);
  SS := A50; ShowS('SS:=A50', SS);
  R := U;
  SS := R; ShowS('SS:=R(U)', SS);
  S5 := A51; ShowS('S5:=A51', S5);
  S5 := U; ShowS('S5:=U', S5);
  TakeSS(U);
  TakeSS(A51);
  ShowS('GetSSOfU', GetSSOfU);
  SS := ShortString(U); ShowS('SS:=ShortString(U)', SS);
  SS2 := 'x'; SS := SS2 + U; ShowS('SS:=SS2+U', SS);
  if SS = U then WriteLn('SS=U') else WriteLn('SS<>U');
  SS := U;
  if SS = U then WriteLn('SS=U after') else WriteLn('SS<>U after');
  SS := #200;
  A51 := #$0418;
  if SS = A51 then WriteLn('SS=A51') else WriteLn('SS<>A51');
  if A51 = SS then WriteLn('A51=SS') else WriteLn('A51<>SS');
  { Joins, constants, Insert and Pos (the probe t4). }
  S5 := #200#201;
  AC := #200;
  AA := #200#201#0;
  U := S5 + S5; Show('U:=S5+S5', U);
  A51 := S5 + S5; Show('A51:=S5+S5', A51);
  U := AC + AC; Show('U:=AC+AC', U);
  A51 := AC + AC; Show('A51:=AC+AC', A51);
  U := Concat(S5, S5); Show('U:=Concat(S5,S5)', U);
  U := S5 + 'x'; Show('U:=S5+x', U);
  U := AA + 'x'; Show('U:=AA+x', U);
  U := AA; Show('U:=AA', U);
  U := ShortString(#200'x'); Show('U:=ShortString(#200x)', U);
  A51 := ShortString(#200'x'); Show('A51:=ShortString(#200x)', A51);
  SS := TA1251(#$0418); ShowS('SS:=TA1251(#$0418)', SS);
  SS := UTF8String('x' + #$0418); ShowS('SS:=UTF8String(x+#$0418)', SS);
  SS := AnsiString(#$0418); ShowS('SS:=AnsiString(#$0418)', SS);
  S5 := TA1251(#$0418#$0419); ShowS('S5:=TA1251(..)', S5);
  A51 := TA1251(#$0418#$0419);
  U := UTF8String(#$00E9);
  SS := #200;
  Insert(SS, A51, 2); Show('Insert(SS,A51,2)', A51);
  Insert(SS, U, 2); Show('Insert(SS,U,2)', U);
  SS := 'ab';
  Insert(A51, SS, 2); ShowS('Insert(A51,SS,2)', SS);
  SS := 'ab';
  Insert(U, SS, 2); ShowS('Insert(U,SS,2)', SS);
  A51 := TA1251(#$0418#$0419);
  SS := #200;
  I := Pos(SS, A51); WriteLn('Pos(SS,A51)=', I);
  SS := #$C3;
  I := Pos(SS, U); WriteLn('Pos(SS,U)=', I);
  SS := #200#201;
  I := Pos(A51, SS); WriteLn('Pos(A51,SS)=', I);
  SS := 'q';
  SS := SS + A51; ShowS('SS:=SS+A51', SS);
  S5 := 'q';
  S5 := S5 + U; ShowS('S5:=S5+U', S5);
end.

(* Output:
A:=SS cp=1252 len=3: C8 C9 78
A50:=SS cp=1250 len=3: C8 C9 78
A51:=SS cp=1251 len=3: C8 C9 78
A52:=SS cp=1252 len=3: C8 C9 78
U:=SS cp=65001 len=3: C8 C9 78
R:=SS cp=1252 len=3: C8 C9 78
A51:=S5 cp=1251 len=2: C8 C9
U:=S5 cp=65001 len=2: C8 C9
U:=KSS cp=65001 len=3: C8 C9 78
A51:=KSS cp=1251 len=3: C8 C9 78
U:=GetS5 cp=65001 len=2: C8 C9
A51:=GetS5 cp=1251 len=2: C8 C9
GetU cp=65001 len=2: C8 C9
GetA51 cp=1251 len=3: C8 C9 78
TakeU cp=65001 len=3: C8 C9 78
TakeA51 cp=1251 len=3: C8 C9 78
TakeA50 cp=1250 len=2: C8 C9
TakeR cp=1252 len=3: C8 C9 78
TakeA cp=1252 len=3: C8 C9 78
U:=UTF8String(SS) cp=65001 len=3: C8 C9 78
A51:=TA1251(SS) cp=1251 len=3: C8 C9 78
S:=SS len=3: 00C8 00C9 0078
W:=SS len=3: 00C8 00C9 0078
U:=SS+y cp=65001 len=6: C3 88 C3 89 78 79
A51:=SS+y cp=1251 len=4: 45 45 78 79
U:=Concat(SS,SS) cp=65001 len=10: C3 88 C3 89 78 C3 88 C3 89 78
U:=Copy(SS,1,2) cp=65001 len=2: C8 C9
SS:=U len=4: C3 A9 D0 98
SS:=A51 len=2: C8 C9
SS:=A50 len=1: A3
SS:=R(U) len=4: C3 A9 D0 98
S5:=A51 len=2: C8 C9
S5:=U len=4: C3 A9 D0 98
TakeSS len=4: C3 A9 D0 98
TakeSS len=2: C8 C9
GetSSOfU len=4: C3 A9 D0 98
SS:=ShortString(U) len=4: C3 A9 D0 98
SS:=SS2+U len=3: 78 E9 3F
SS<>U
SS<>U after
SS<>A51
A51<>SS
U:=S5+S5 cp=65001 len=4: C8 C9 C8 C9
A51:=S5+S5 cp=1251 len=4: C8 C9 C8 C9
U:=AC+AC cp=65001 len=2: C8 C8
A51:=AC+AC cp=1251 len=2: C8 C8
U:=Concat(S5,S5) cp=65001 len=4: C8 C9 C8 C9
U:=S5+x cp=65001 len=3: C8 C9 78
U:=AA+x cp=65001 len=3: C8 C9 78
U:=AA cp=65001 len=2: C8 C9
U:=ShortString(#200x) cp=65001 len=2: C8 78
A51:=ShortString(#200x) cp=1251 len=2: C8 78
SS:=TA1251(#$0418) len=1: C8
SS:=UTF8String(x+#$0418) len=3: 78 D0 98
SS:=AnsiString(#$0418) len=1: 3F
S5:=TA1251(..) len=2: C8 C9
Insert(SS,A51,2) cp=1251 len=3: C8 C8 C9
Insert(SS,U,2) cp=65001 len=3: C3 C8 A9
Insert(A51,SS,2) len=5: 61 C8 C8 C9 62
Insert(U,SS,2) len=5: 61 C3 C8 A9 62
Pos(SS,A51)=1
Pos(SS,U)=1
Pos(A51,SS)=1
SS:=SS+A51 len=3: 71 3F 3F
S5:=S5+U len=3: 71 3F 3F
*)
