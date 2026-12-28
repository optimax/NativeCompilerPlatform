program ConditionalAfterBracket;

{ An if after a bracket that a System routine's arguments take, their parenthesis missing, alone or within another
  call's arguments in an assignment's value (I := Abs(1 ] if B then 2 else 3), read as dcc64 37.0 reads it (TO-DO-PAS
  "Native Pascal: A Statement Word After a Bracket and What Else a System Routine's Extra Argument Leaves, as dcc64",
  its probes): E2066 at the if, a conditional expression read as the operand after the operator missing, the
  assignment's value going on after it ("'END' expected" at a parenthesis after it, E2010 for a value of another type,
  a comma or a bracket after it); a conditional without else, "'ELSE' expected" at the token after its then's value.
  Each token of interest on a line of its own. Written for these checks; the lines are dcc64 37.0's. }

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

procedure C4;
begin
  I := Abs(1
    ]
    if
    B
    then
    2
    else
    C4
    ;
    J
    :=
    'z'
    ;
  J := 'a';
end;

procedure C6;
begin
  I := Abs(Length(S, 1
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

procedure C7;
begin
  I := Abs(Length(S, 1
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

procedure C8;
begin
  I := Abs(Length(S, 1
    ]
    if
    B
    then
    'x'
    else
    3
    ;
    J
    :=
    'z'
    ;
  J := 'a';
end;

procedure C9;
begin
  I := Abs(Length(S, 1
    ]
    if
    B
    then
    2
    else
    3
    +
    4
    ]
    ;
    J
    :=
    'z'
    ;
  J := 'a';
end;

procedure C10;
begin
  I := Abs(Length(S, 1
    ]
    if
    B
    then
    2
    else
    3
    ,
    4
    )
    ;
    J
    :=
    'z'
    ;
  J := 'a';
end;

procedure AbsLenIfElse;
begin
  I := Abs(Length(S, 1
    ]
    if
    B
    then
    I
    else
    2
    ;
  J := 'a';
end;

procedure AbsLenIfSemi;
begin
  I := Abs(Length(S, 1
    ]
    if
    B
    then
    'd'
    ;
    I
    :=
    'e'
    ;
  J := 'a';
end;

procedure AbsIfSemi;
begin
  I := Abs(1
    ]
    if
    B
    then
    'd'
    ;
    I
    :=
    'e'
    ;
  J := 'a';
end;

procedure AbsLenIfThenStmt;
begin
  I := Abs(Length(S, 1
    ]
    if
    B
    then
    begin
    end
    ;
  J := 'a';
end;

procedure C12;
begin
  I := Abs(Length(S, 1
    ]
    if
    B
    then
    2
    ;
    J
    :=
    'z'
    ;
  J := 'a';
end;

begin
  C2; C3; C4; C6; C7; C8; C9; C10; AbsLenIfElse; AbsLenIfSemi; AbsIfSemi; AbsLenIfThenStmt; C12;
  J := 'z';
end.
