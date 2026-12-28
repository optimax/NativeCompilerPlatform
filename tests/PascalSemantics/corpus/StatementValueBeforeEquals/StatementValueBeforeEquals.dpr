program StatementValueBeforeEquals;

{ A value read as a statement, and a statement whose value an = follows (B = B;, I + 1 = 2;, WriteLn(1) = 2;), read as
  dcc64 37.0 reads them (TO-DO-PAS "Native Pascal: A Statement Word After a Bracket and What Else a System Routine's
  Extra Argument Leaves, as dcc64", its probes): "':=' expected but '=' found" at the =, no E2014 after it; E2014 at
  the token after a value of another operator (B < B;, I in [1];), E2008 or E2015 where the operator does not take its
  operands. Each token of interest on a line of its own. Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I, J: Integer; S: string; B: Boolean; C: Char; A: array[0..9] of Integer; D: Double;

procedure F1;
begin
  B
    =
    B
    ;
  J := 'a';
end;

procedure F2;
begin
  J
    ;
  J := 'a';
end;

procedure F3;
begin
  J
    +
    1
    ;
  J := 'a';
end;

procedure F4;
begin
  J := 1
    ;
    J
    ;
  J := 'a';
end;

procedure F5;
begin
  WriteLn(1)
    J
    ;
  J := 'a';
end;

procedure F6;
begin
  WriteLn(1)
    B
    =
    B
    ;
  J := 'a';
end;

procedure G1;
begin
  B
    <
    B
    ;
  J := 'a';
end;

procedure G2;
begin
  I
    in
    [
    1
    ]
    ;
  J := 'a';
end;

procedure G3;
begin
  B
    =
    B
    J
    :=
    'x'
    ;
  J := 'a';
end;

procedure G5;
begin
  B
    <>
    B
    +
    1
    ;
  J := 'a';
end;

procedure G6;
begin
  I + 1
    =
    2
    ;
  J := 'a';
end;

procedure G7;
begin
  (B)
    =
    B
    ;
  J := 'a';
end;

procedure G8;
begin
  B
    is
    TObject
    ;
  J := 'a';
end;

procedure G9;
begin
  B
    =
    B
    ;
    J
    :=
    'x'
    ;
  J := 'a';
end;

procedure G10;
begin
  S[1]
    =
    'a'
    ;
  J := 'a';
end;

begin
  F1; F2; F3; F4; F5; F6; G1; G2; G3; G5; G6; G7; G8; G9; G10;
  J := 'z';
end.
