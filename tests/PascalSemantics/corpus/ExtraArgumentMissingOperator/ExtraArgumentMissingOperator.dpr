program ExtraArgumentMissingOperator;

{ A System routine's argument beyond its last, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: Str's E2066 and New's
  or Dispose's Second Argument, as dcc64", its probes): E2029 "')' expected but ',' found" at the comma before it, the
  call's own diagnostics, then E2066 "Missing operator or semicolon" at the argument, which the flood control leaves out
  within 10 columns of the E2029, but after a warning between them (Str's W1057 of a string), in a statement, an
  assignment, a header and another call's arguments alike; the rest of the block skipped. }

{$APPTYPE CONSOLE}

var
  I: Integer; S: string; SS: ShortString; X: Double; LongName: string;

procedure StrString; begin Str(I, S, 1); I := 'a'; end;
procedure StrShort; begin Str(I, SS, 1); I := 'a'; end;
procedure StrShortFar; begin Str(I, SS,          1); I := 'a'; end;
procedure StrStringFar; begin Str(I, S,          1); I := 'a'; end;
procedure StrClose; begin Str(I,S,1); I := 'a'; end;
procedure StrLongName; begin Str(I, LongName, 1); I := 'a'; end;
procedure StrSpaced; begin Str(I, SS, 1) ; I := 'a'; end;
procedure StrNumber; begin Str(I, SS, 12345678); I := 'a'; end;
procedure StrWidth; begin Str(I:3, S, X); I := 'a'; end;
procedure StrVariable; begin Str(I, S, I); I := 'a'; end;
procedure StrText; begin Str(I, S, 'x'); I := 'a'; end;
procedure StrFourth; begin Str(I, S,          1, 2); I := 'a'; end;
procedure StrAssignment; begin Str(I, S,          I := 2); I := 'a'; end;
procedure StrTwo; begin Str(I, S,          1 2); I := 'a'; end;

procedure LengthFar;
begin
  I := Length(S,          1);
  I := 'a';
end;

procedure IncFar;
begin
  Inc(I, 1,          2);
  Inc(I, 1,          'x');
end;

procedure IncExpression; begin Inc(I, 1,          I + 1); I := 'a'; end;
procedure IncReal; begin Inc(I, 1,          X); I := 'a'; end;
procedure Nested; begin WriteLn(Length(S,          1)); I := 'a'; end;
procedure Joined; begin I := Length(S,          1) + 1; I := 'a'; end;
procedure Parenthesized; begin I := (Length(S,          1)); I := 'a'; end;
procedure WhileHeader; begin while Length(S,          1) = 0 do I := 2; I := 'a'; end;
procedure Expression; begin I := Length(S,          I + 1); I := 'a'; end;
procedure JoinedFar; begin I := Length(S,          1) + 1          + 2; I := 'a'; end;

procedure StrFarThen;
begin
  Str(I, S,          1) ; I := 3;
  I := 'a';
end;

begin
  StrString; StrShort; StrShortFar; StrStringFar; StrClose; StrLongName; StrSpaced; StrNumber; StrWidth; StrVariable;
  StrText; StrFourth; StrAssignment; StrTwo; LengthFar; IncFar; IncExpression; IncReal; Nested; Joined; Parenthesized;
  WhileHeader; Expression; JoinedFar; StrFarThen;
  I := 'z';
end.
