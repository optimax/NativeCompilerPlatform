program StringOfCharOverloads;

{ StringOfChar of a Char a string, of an AnsiChar an AnsiString, overloads as dcc64 37.0's System declares them: other
  arguments E2250 alone, a third E2034; the call no overload takes of the first one's type, string (E2010 'Integer' and
  'string' where far enough from it; nothing beside +). (TO-DO-PAS "Native Pascal: Pos After E2250 and StringOfChar's
  E2250", its probes.) }

{$APPTYPE CONSOLE}

var
  I: Integer; S: string; AStr: AnsiString; C: Char; AC: AnsiChar; V: Variant;

procedure S1; begin S := StringOfChar(1, 2); end;
procedure S2; begin S := StringOfChar('a', 'b'); end;
procedure S3; begin S := StringOfChar(C); end;
procedure S4; begin S := StringOfChar(C, I, I); end;
procedure S5; begin S := StringOfChar(AC, I); end;
procedure S6; begin I := StringOfChar(AC, 2); end;
procedure S7; begin AStr := StringOfChar(C, 2); end;
procedure S8; begin S := StringOfChar(V, 2); end;
procedure S9; begin S := StringOfChar(C, V); end;
procedure S10; begin I := StringOfChar(1, 2)               ; end;
procedure S11; begin S := StringOfChar('a', 2) + StringOfChar(1, 2); end;
procedure S12; begin S := StringOfChar(); end;
procedure S13; begin S := StringOfChar('ab', 2); end;
procedure S14; begin S := S + StringOfChar(1.5, 2); end;
procedure S15; begin S := StringOfChar(AnsiChar(65), 2); end;

begin
  S1;
end.
