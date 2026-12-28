program StatementBeforeCallParenthesis;

{ A closing parenthesis on a line of its own after a statement read after a System routine's arguments that ended at a
  bracket, a := or a comma before an argument beyond its last, read as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal:
  Errors Counted Toward the Limit Around a System Routine's Extra Argument, as dcc64", its probes): the statement's
  E2014 or E2010 there, else "'END' expected" there, the routine's statements after it skipped. Each token of interest on
  a line of its own. Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I, J: Integer; S: string; B: Boolean; C: Char; A: array[0..9] of Integer; D: Double;

procedure M1;
begin
  WriteLn(1, J := 'x'
    )
  J := 'a';
end;

procedure M2;
begin
  WriteLn(1 ] J := 'x'
    )
  J := 'a';
end;

procedure M3;
begin
  I := Abs(1 ], J := 'x'
    )
  J := 'a';
end;

procedure M4;
begin
  WriteLn(1 ], J := 'x'
    )
  J := 'a';
end;

procedure M5;
begin
  I := Abs(1 ] J := 'x'
    )
  J := 'a';
end;

procedure M6;
begin
  I := Length(S, I
    )
  J := 'a';
end;

procedure M7;
begin
  S := Copy(Length(S, I), 2
    )
  J := 'a';
end;

procedure M8;
begin
  Delete(S, Length(S, I), 2
    )
  J := 'a';
end;

procedure M9;
begin
  WriteLn(1 ] J := 2
    )
  J := 'a';
end;

procedure M10;
begin
  I := Abs(1 ] J := 2
    )
  J := 'a';
end;

procedure M11;
begin
  WriteLn(1, J := 2
    )
  J := 'a';
end;

procedure M12;
begin
  WriteLn(1 ] J
    )
  J := 'a';
end;

begin
  M1; M2; M3; M4; M5; M6; M7; M8; M9; M10; M11; M12;
  J := 'z';
end.
