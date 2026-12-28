program ConditionalAfterBracketElseMissing;

{ An if after a bracket that a System routine's arguments take, their parenthesis missing, alone or within another
  call's arguments in an assignment's value, read as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: A Statement Word
  After a Bracket and What Else a System Routine's Extra Argument Leaves, as dcc64", its probes): E2066 at the if, a
  conditional expression read as the operand after the operator missing; where its then is followed by an assignment
  (I := Abs(Length(S, 1 ] if B then I := 'd';), "'ELSE' expected" at the :=, the rest of the program read on as dcc64
  reads it. Each token of interest on a line of its own. Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I, J: Integer; S: string; B: Boolean; C: Char; A: array[0..9] of Integer; D: Double;

procedure C3;
begin
  I := Abs(1
    ]
    if
    B
    then
    2
    else
    3
    ;
    J
    :=
    'z'
    ;
  J := 'a';
end;

procedure AbsLenIf;
begin
  I := Abs(Length(S, 1
    ]
    if
    B
    then
    I
    :=
    'd'
    ;
  J := 'a';
end;

begin
  C3; AbsLenIf;
  J := 'z';
end.
