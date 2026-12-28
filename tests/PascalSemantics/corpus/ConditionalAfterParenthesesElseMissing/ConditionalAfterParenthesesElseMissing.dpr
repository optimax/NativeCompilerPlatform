program ConditionalAfterParenthesesElseMissing;

{ An if after a System routine's arguments that ended at a bracket, their parenthesis missing, and after a closing
  parenthesis or two (I := Abs(1 ] ) ) if B then I := 'd';), read as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: A
  Statement Word After a Bracket and What Else a System Routine's Extra Argument Leaves, as dcc64", its probes): the
  parentheses skipped, E2066 at the if, a conditional expression read as the operand after the operator missing,
  "'ELSE' expected" at the :=, the rest of the program read on as dcc64 reads it. Each token of interest on a line of its
  own. Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I, J: Integer; S: string; B: Boolean; C: Char; A: array[0..9] of Integer; D: Double;

procedure C2;
begin
  I := Abs(1
    ]
    if
    B
    then
    2
    else
    3
    )
    ;
    J
    :=
    'z'
    ;
  J := 'a';
end;

procedure AbsParensIf;
begin
  I := Abs(1
    ]
    )
    )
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
  C2; AbsParensIf;
  J := 'z';
end.
