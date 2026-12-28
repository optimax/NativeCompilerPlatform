program ArrayOfConstStrings;
{ Each string type and character type in an array of const given the VType dcc64 37.0 gives it, which npas did not for a
  WideString until TO-DO-PAS "Native Pascal: A WideString in an array of const as vtWideString": a string 17
  (vtUnicodeString), an AnsiString, a UTF8String and a RawByteString 11, a short string 4, a WideString 15 (vtWideString,
  in VWideString), a typed constant's, a typecast's and Copy's of one too, a Char 9, an AnsiChar 2, a PChar 10, a
  PAnsiChar 6; a string literal 17, a literal of one character 9. Format's %s writes a WideString's text, and SysUtils'
  string.Join gives '(Unknown) : 15' for it, as for the kinds it does not write. Written for these checks. }

{$APPTYPE CONSOLE}

uses
  SysUtils;

procedure Show(const Name: string; const Args: array of const);
var
  I: Integer;
begin
  Write(Name, ':');
  for I := 0 to High(Args) do
    Write(' ', Args[I].VType);
  Writeln;
end;

procedure ShowWide(const Args: array of const);
begin
  if Args[0].VType = vtWideString then
    Writeln('  wide ', WideString(Args[0].VWideString), ' ', Length(WideString(Args[0].VWideString)));
end;

const
  CS = 'const';
  CC = 'c';
  CW: WideString = 'typed wide';
var
  S: string;
  U: UnicodeString;
  A: AnsiString;
  U8: UTF8String;
  R: RawByteString;
  SS: ShortString;
  S10: string[10];
  W: WideString;
  C: Char;
  AC: AnsiChar;
  WC: WideChar;
  P: PChar;
  PA: PAnsiChar;
  PW: PWideChar;
begin
  S := 'str';
  U := 'ustr';
  A := 'astr';
  U8 := 'u8str';
  R := 'raw';
  SS := 'short';
  S10 := 's10';
  W := 'wide';
  C := 'C';
  AC := 'A';
  WC := 'W';
  P := 'pchar';
  PA := 'pansi';
  PW := 'pwide';
  Show('S U A U8 R SS S10 W', [S, U, A, U8, R, SS, S10, W]);
  Show('C AC WC P PA PW', [C, AC, WC, P, PA, PW]);
  Show('literals', ['abc', 'x', #65, #$263A, '', CS, CC, CW]);
  Show('casts', [WideString(S), string(W), AnsiString(W), W + S, Copy(W, 1, 2)]);
  ShowWide([W]);
  ShowWide([CW]);
  ShowWide([Copy(W, 2, 2)]);
  Writeln(Format('%s|%s|%s|%s|%s|%s|%s|%s', [S, U, A, U8, R, SS, S10, W]));
  Writeln(Format('%s|%s|%s|%s|%s|%s', [C, AC, WC, P, PA, PW]));
  Writeln(Format('[%5s] [%-6s] [%.2s]', [W, W, W]));
  Writeln(Format('%s', [WideString('')]) + '.');
  Writeln(string.Join(',', [0, S, U, A, U8, R, SS, S10, W]));
  Writeln(string.Join(',', [C, AC, WC, P, PA, PW]));
  Writeln(string.Join(',', [1, 'abc', 'x', CW]));
  try
    Writeln(Format('%d', [W]));
  except
    on E: Exception do
      Writeln(E.ClassName, ': ', E.Message);
  end;
end.

(* Output:
S U A U8 R SS S10 W: 17 17 11 11 11 4 4 15
C AC WC P PA PW: 9 2 9 10 6 10
literals: 17 9 9 9 17 17 9 15
casts: 15 17 11 17 15
  wide wide 4
  wide typed wide 10
  wide id 2
str|ustr|astr|u8str|raw|short|s10|wide
C|A|W|pchar|pansi|pwide
[ wide] [wide  ] [wi]
.
0,str,ustr,(Unknown) : 11,(Unknown) : 11,(Unknown) : 11,(Unknown) : 4,(Unknown) : 4,(Unknown) : 15
(Unknown) : 9,A,(Unknown) : 9,(Unknown) : 10,pansi,(Unknown) : 10
1,abc,(Unknown) : 9,(Unknown) : 15
EConvertError: Format '%d' invalid or incompatible with argument
*)
