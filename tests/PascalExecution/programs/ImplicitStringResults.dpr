program ImplicitStringResults;

// A record's class operator Implicit or Explicit that gives a string, a WideString, an AnsiString or a UTF8String, its
// result given to a byte string or a short string of each kind (assigned, passed, a function's result) or cast to one,
// and a byte string's result given to UTF-16 text, converted as a value of the operator's result type is, as dcc64 37.0
// converts it (TO-DO-PAS "Native Pascal: A Record's Implicit String Result Given to a Byte String or a Short String
// Lowered", its probes): a string's characters in the byte string's code page ('r' + #$00E9 + #$0418 + 'xyz' 'r', $E9,
// '?' in the ANSI code page, $C8 for #$0418 in 1251), in the ANSI code page in a short string, cut to a string[5]; an
// AnsiString's bytes converted to another code page, copied as they are to a short string, as UTF-16 text to a string;
// W1057 and W1058 where dcc64 warns of them, a typecast's (AnsiString(R)) too.
// dcc64 37.0 prints the same, in a program built with {$O-} and with {$O+}.

{$APPTYPE CONSOLE}

uses System.SysUtils;

type
  TA1251 = type AnsiString(1251);
  TS5 = string[5];
  TR = record
    V: string;
    class operator Implicit(const R: TR): string;
  end;
  TRA = record
    V: AnsiString;
    class operator Implicit(const R: TRA): AnsiString;
  end;
  TRW = record
    class operator Implicit(const R: TRW): WideString;
  end;
  TRE = record
    class operator Explicit(const R: TRE): string;
  end;
  TRU = record
    class operator Implicit(const R: TRU): UTF8String;
  end;

class operator TR.Implicit(const R: TR): string; begin Result := R.V; end;
class operator TRA.Implicit(const R: TRA): AnsiString; begin Result := R.V; end;
class operator TRW.Implicit(const R: TRW): WideString; begin Result := 'w' + #$00E9; end;
class operator TRE.Explicit(const R: TRE): string; begin Result := 'e' + #$00E9 + #$0418; end;
class operator TRU.Implicit(const R: TRU): UTF8String; begin Result := UTF8String('u' + #$00E9 + #$0418); end;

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

procedure ShowU(const Name: string; const X: string);
var
  I: Integer;
  T: string;
begin
  T := '';
  for I := 1 to Length(X) do T := T + ' ' + IntToHex(Ord(X[I]), 4);
  WriteLn(Name, ' len=', Length(X), ':', T);
end;

procedure TakeA(const X: AnsiString); begin Show('TakeA', X); end;
procedure TakeU(X: UTF8String); begin Show('TakeU', X); end;
procedure TakeSS(const X: ShortString); begin ShowS('TakeSS', X); end;
procedure TakeS5(X: TS5); begin ShowS('TakeS5', X); end;
function GetA(const R: TR): AnsiString; begin Result := R; end;
function GetSS(const R: TR): ShortString; begin Result := R; end;

var
  R: TR; RA: TRA; RW: TRW; RE: TRE; RU: TRU;
  A: AnsiString; A51: TA1251; U: UTF8String; RB: RawByteString; SS: ShortString; S5: TS5; S: string; W: WideString;
begin
  R.V := 'r' + #$00E9 + #$0418 + 'xyz';
  RA.V := 'q' + #$00E9;
  A := R; Show('A:=R', A);
  A51 := R; Show('A51:=R', A51);
  U := R; Show('U:=R', U);
  RB := R; Show('RB:=R', RB);
  SS := R; ShowS('SS:=R', SS);
  S5 := R; ShowS('S5:=R', S5);
  TakeA(R);
  TakeU(R);
  TakeSS(R);
  TakeS5(R);
  Show('GetA', GetA(R));
  ShowS('GetSS', GetSS(R));
  A51 := RA; Show('A51:=RA', A51);
  U := RA; Show('U:=RA', U);
  SS := RA; ShowS('SS:=RA', SS);
  S := RA; ShowU('S:=RA', S);
  A := RW; Show('A:=RW', A);
  SS := RW; ShowS('SS:=RW', SS);
  U := RW; Show('U:=RW', U);
  A := TR(R); Show('A:=TR(R)', A);
  A := string(R); Show('A:=string(R)', A);
  A := AnsiString(R); Show('A:=AnsiString(R)', A);
  { Typecasts through the operators. }
  Show('UTF8String(R)', UTF8String(R));
  Show('TA1251(R)', TA1251(R));
  ShowS('ShortString(R)', ShortString(R));
  ShowS('TS5(R)', TS5(R));
  ShowU('string(RA)', string(RA));
  ShowU('WideString(RA)', WideString(RA));
  Show('UTF8String(RA)', UTF8String(RA));
  Show('TA1251(RA)', TA1251(RA));
  ShowS('ShortString(RA)', ShortString(RA));
  Show('AnsiString(RW)', AnsiString(RW));
  Show('AnsiString(RE)', AnsiString(RE));
  ShowS('ShortString(RE)', ShortString(RE));
  Show('AnsiString(RU)', AnsiString(RU));
  ShowU('string(RU)', string(RU));
  ShowS('ShortString(RU)', ShortString(RU));
  A := RU; Show('A:=RU', A);
  SS := RU; ShowS('SS:=RU', SS);
  W := RA; ShowU('W:=RA', W);
  A := UTF8String(R); Show('A:=UTF8String(R)', A);
  S := AnsiString(R); ShowU('S:=AnsiString(R)', S);
end.

(* Output:
A:=R cp=1252 len=6: 72 E9 3F 78 79 7A
A51:=R cp=1251 len=6: 72 65 C8 78 79 7A
U:=R cp=65001 len=8: 72 C3 A9 D0 98 78 79 7A
RB:=R cp=1252 len=6: 72 E9 3F 78 79 7A
SS:=R len=6: 72 E9 3F 78 79 7A
S5:=R len=5: 72 E9 3F 78 79
TakeA cp=1252 len=6: 72 E9 3F 78 79 7A
TakeU cp=65001 len=8: 72 C3 A9 D0 98 78 79 7A
TakeSS len=6: 72 E9 3F 78 79 7A
TakeS5 len=5: 72 E9 3F 78 79
GetA cp=1252 len=6: 72 E9 3F 78 79 7A
GetSS len=6: 72 E9 3F 78 79 7A
A51:=RA cp=1251 len=2: 71 65
U:=RA cp=65001 len=3: 71 C3 A9
SS:=RA len=2: 71 E9
S:=RA len=2: 0071 00E9
A:=RW cp=1252 len=2: 77 E9
SS:=RW len=2: 77 E9
U:=RW cp=65001 len=3: 77 C3 A9
A:=TR(R) cp=1252 len=6: 72 E9 3F 78 79 7A
A:=string(R) cp=1252 len=6: 72 E9 3F 78 79 7A
A:=AnsiString(R) cp=1252 len=6: 72 E9 3F 78 79 7A
UTF8String(R) cp=65001 len=8: 72 C3 A9 D0 98 78 79 7A
TA1251(R) cp=1251 len=6: 72 65 C8 78 79 7A
ShortString(R) len=6: 72 E9 3F 78 79 7A
TS5(R) len=6: 72 E9 3F 78 79 7A
string(RA) len=2: 0071 00E9
WideString(RA) len=2: 0071 00E9
UTF8String(RA) cp=65001 len=3: 71 C3 A9
TA1251(RA) cp=1251 len=2: 71 65
ShortString(RA) len=2: 71 E9
AnsiString(RW) cp=1252 len=2: 77 E9
AnsiString(RE) cp=1252 len=3: 65 E9 3F
ShortString(RE) len=3: 65 E9 3F
AnsiString(RU) cp=1252 len=3: 75 E9 3F
string(RU) len=3: 0075 00E9 0418
ShortString(RU) len=5: 75 C3 A9 D0 98
A:=RU cp=1252 len=3: 75 E9 3F
SS:=RU len=5: 75 C3 A9 D0 98
W:=RA len=2: 0071 00E9
A:=UTF8String(R) cp=1252 len=6: 72 E9 3F 78 79 7A
S:=AnsiString(R) len=6: 0072 00E9 003F 0078 0079 007A
*)
