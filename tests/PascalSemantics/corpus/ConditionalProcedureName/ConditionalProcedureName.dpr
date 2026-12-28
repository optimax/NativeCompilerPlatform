program ConditionalProcedureName;

{ A conditional expression one of whose values is a procedure's name alone (I := if B then 1 else P;), read as dcc64
  37.0 reads it (TO-DO-PAS "Native Pascal: A Statement Word After a Bracket and What Else a System Routine's Extra
  Argument Leaves, as dcc64", its probes): E2010 between the other value's type and 'Procedure', in their order, the
  procedure's name named so where its value is a procedure's call too (WriteLn(1)), a string's type and a call's
  argument or an operand of = alike. Each token of interest on a line of its own. Written for these checks; the lines
  are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I, J: Integer; S: string; B: Boolean; C: Char; A: array[0..9] of Integer; D: Double;

procedure D1;
begin
  I := if B then 1 else D1
    ;
    J
    :=
    'z'
    ;
  J := 'a';
end;

procedure D2;
begin
  I := if B then D2 else 1
    ;
    J
    :=
    'z'
    ;
  J := 'a';
end;

procedure D4;
begin
  I := if B then WriteLn(1) else D4
    ;
    J
    :=
    'z'
    ;
  J := 'a';
end;

procedure D5;
begin
  I := if B then D5 else WriteLn(1)
    ;
    J
    :=
    'z'
    ;
  J := 'a';
end;

procedure D6;
begin
  S := if B then 'x' else D6
    ;
    J
    :=
    'z'
    ;
  J := 'a';
end;

procedure D7;
begin
  WriteLn(if B then 1 else D7)
    ;
    J
    :=
    'z'
    ;
  J := 'a';
end;

procedure D8;
begin
  if (if B then D8 else 1) = 1 then
    ;
    J
    :=
    'z'
    ;
  J := 'a';
end;

procedure C1;
begin
  I := if B then 1 else C1
    ;
    J
    :=
    'z'
    ;
  J := 'a';
end;

procedure C5;
begin
  I := Abs(if B then 2 else C5) ;
    J
    :=
    'z'
    ;
  J := 'a';
end;

begin
  D1; D2; D4; D5; D6; D7; D8; C1; C5;
  J := 'z';
end.
