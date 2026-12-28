program PosAfterNoOverload;

{ Pos given arguments that no overload of dcc64 37.0's System takes: E2250, then its arguments checked against the first
  overload, Pos(const SubStr, Str: ShortString; Offset: Integer), where dcc64's reading has got to, at the closing
  parenthesis: a long string's or a Char's W1058 to 'ShortString' (a Variant's naming 'Variant', a WideString's
  'WideString'), E2008 for what no short string takes, E2010 for an Offset no Integer takes, E2035 for Str missing, the
  flood control leaving out the errors before the first warning, each warning after it and each error after an error.
  (TO-DO-PAS "Native Pascal: Pos After E2250 and StringOfChar's E2250", its probes.) }

{$APPTYPE CONSOLE}

var
  I: Integer; S: string; SS: ShortString; WS: WideString; C: Char; AC: AnsiChar; X: Double; P: Pointer; V: Variant;
  CharVariableWithAVeryLongName: Char;
  WideStringVariableWithLongName: WideString;

procedure P1; begin I := Pos(1, S); end;
procedure P2; begin I := Pos(S, 1); end;
procedure P3; begin I := Pos(S, S, 'a'); end;
procedure P4; begin I := Pos(S, S, X); end;
procedure P5; begin I := Pos(1, 2); end;
procedure P6; begin I := Pos(S); end;
procedure P7; begin I := Pos(SS, SS, 'a'); end;
procedure P8; begin I := Pos(V, S, 'a'); end;
procedure P9; begin I := Pos(WS, S, 'a'); end;
procedure P10; begin I := Pos(S, P, 'a'); end;
procedure P11; begin I := Pos(C, 1); end;
procedure P12; begin I := Pos(AC, 1); end;
procedure P13; begin I := Pos(S, 1, CharVariableWithAVeryLongName); end;
procedure P14; begin I := Pos(S, WideStringVariableWithLongName, 'a'); end;
procedure P15; begin I := Pos(S, S, V); end;

begin
  P1;
end.
