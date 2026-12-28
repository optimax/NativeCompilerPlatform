program PosOverloadConversions;

{ Pos of arguments one of its System's overloads takes, converted as dcc64 37.0 converts them to the one it chooses
  (UnicodeString, WideString, RawByteString, ShortString) and warned of as given to its strings: a byte string, an
  AnsiChar or a PAnsiChar beside UTF-16 text W1057 to 'string', beside a WideString to 'WideString'; a Variant beside a
  byte string W1058 to 'RawByteString', beside a short string or an AnsiChar to 'ShortString'; a UTF-16 string, a
  constant's too, beside a WideString E2251. (TO-DO-PAS "Native Pascal: Pos After E2250 and StringOfChar's E2250", its
  probes of each pair of text types.) }

{$APPTYPE CONSOLE}

var
  I: Integer; S: string; AStr: AnsiString; SS: ShortString; WS: WideString; AC: AnsiChar; PC: PChar; PAC: PAnsiChar;
  V: Variant; U8: UTF8String;

procedure Q1; begin I := Pos(S, AStr); end;
procedure Q2; begin I := Pos(AC, S); end;
procedure Q3; begin I := Pos(AStr, WS); end;
procedure Q4; begin I := Pos(AStr, V); end;
procedure Q5; begin I := Pos(SS, V); end;
procedure Q6; begin I := Pos(AC, V); end;
procedure Q7; begin I := Pos(AStr, AStr); end;
procedure Q8; begin I := Pos(S, WS); end;
procedure Q9; begin I := Pos('ab', WS); end;
procedure Q10; begin I := Pos('a', WS); end;
procedure Q11; begin I := Pos('a', AStr); end;
procedure Q12; begin I := Pos(PAC, PC); end;
procedure Q13; begin I := Pos(V, V); end;
procedure Q14; begin I := Pos(U8, WS); end;
procedure Q15; begin I := Pos(SS, S); end;

begin
  Q1;
end.
