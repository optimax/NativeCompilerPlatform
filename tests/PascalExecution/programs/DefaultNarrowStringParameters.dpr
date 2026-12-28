program DefaultNarrowStringParameters;

// A call without the argument of a byte string or a short string parameter that has a default ('x', 'xy', '', #200,
// 'x' + #$0418, a byte string constant, 'a' + 'b'), of an AnsiString, a UTF8String, a RawByteString, an AnsiString(1251),
// a ShortString and a string[5], value and const parameters, a function's and a method's, given the default converted to
// the parameter's type as an argument is, as dcc64 37.0 passes it (TO-DO-PAS "Native Pascal: A Default AnsiString
// Parameter's Constant Lowered", its probes): 'x' + #$0418 'x?' in the ANSI code page, #200 the byte $C8 in any code
// page, 'abcdefg' cut to string[5]'s 'abcde', W1058, W1062 and W1014 where dcc64 warns of them.
// dcc64 37.0 prints the same, in a program built with {$O-} and with {$O+}.

{$APPTYPE CONSOLE}

uses System.SysUtils;
type
  TA1251 = type AnsiString(1251);
  TS5 = string[5];
const
  KA = AnsiString('ka');
  KC = #200;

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

procedure PA1(const S: AnsiString = 'x'); begin Show('PA1', S); end;
procedure PA2(const S: AnsiString = 'xy'); begin Show('PA2', S); end;
procedure PA3(S: AnsiString = ''); begin Show('PA3', S); end;
procedure PA4(const S: AnsiString = #200); begin Show('PA4', S); end;
procedure PA5(const S: AnsiString = 'x' + #$0418); begin Show('PA5', S); end;
procedure PA6(const S: AnsiString = KA); begin Show('PA6', S); end;
procedure PA7(S: AnsiString = 'a' + 'b'); begin S := S + '!'; Show('PA7', S); end;
procedure PU1(const S: UTF8String = 'x'); begin Show('PU1', S); end;
procedure PU2(const S: UTF8String = 'xy' + #$00E9); begin Show('PU2', S); end;
procedure PU3(const S: UTF8String = #200); begin Show('PU3', S); end;
procedure PR1(const S: RawByteString = 'x'); begin Show('PR1', S); end;
procedure PR2(const S: RawByteString = 'xy'); begin Show('PR2', S); end;
procedure PR3(const S: RawByteString = KC); begin Show('PR3', S); end;
procedure P51a(const S: TA1251 = 'x'); begin Show('P51a', S); end;
procedure P51b(const S: TA1251 = 'x' + #$0418); begin Show('P51b', S); end;
procedure P51c(const S: TA1251 = #200); begin Show('P51c', S); end;
procedure PS1(const S: ShortString = 'x'); begin ShowS('PS1', S); end;
procedure PS2(S: ShortString = 'xy'); begin ShowS('PS2', S); end;
procedure PS3(const S: ShortString = #200); begin ShowS('PS3', S); end;
procedure P5a(const S: TS5 = 'x'); begin ShowS('P5a', S); end;
procedure P5b(S: TS5 = 'abcdefg'); begin ShowS('P5b', S); end;
procedure PW(const S: WideString = 'x'); begin WriteLn('PW ', S); end;
function F1(const S: AnsiString = 'xy'): Integer; begin Result := Length(S); end;

type
  TC = class
    procedure M(const S: AnsiString = 'mq'; const U: UTF8String = 'uq');
  end;
procedure TC.M(const S: AnsiString; const U: UTF8String); begin Show('M.S', S); Show('M.U', U); end;

var
  C: TC;
begin
  PA1; PA2; PA3; PA4; PA5; PA6; PA7;
  PU1; PU2; PU3;
  PR1; PR2; PR3;
  P51a; P51b; P51c;
  PS1; PS2; PS3;
  P5a; P5b;
  PW;
  WriteLn('F1 ', F1);
  C := TC.Create;
  C.M;
  C.M('given');
  C.Free;
end.

(* Output:
PA1 cp=1252 len=1: 78
PA2 cp=1252 len=2: 78 79
PA3 cp=1252 len=0:
PA4 cp=1252 len=1: C8
PA5 cp=1252 len=2: 78 3F
PA6 cp=1252 len=2: 6B 61
PA7 cp=1252 len=3: 61 62 21
PU1 cp=65001 len=1: 78
PU2 cp=65001 len=4: 78 79 C3 A9
PU3 cp=65001 len=1: C8
PR1 cp=1252 len=1: 78
PR2 cp=1252 len=2: 78 79
PR3 cp=1252 len=1: C8
P51a cp=1251 len=1: 78
P51b cp=1251 len=2: 78 C8
P51c cp=1251 len=1: C8
PS1 len=1: 78
PS2 len=2: 78 79
PS3 len=1: C8
P5a len=1: 78
P5b len=5: 61 62 63 64 65
PW x
F1 2
M.S cp=1252 len=2: 6D 71
M.U cp=65001 len=2: 75 71
M.S cp=1252 len=5: 67 69 76 65 6E
M.U cp=65001 len=2: 75 71
*)
