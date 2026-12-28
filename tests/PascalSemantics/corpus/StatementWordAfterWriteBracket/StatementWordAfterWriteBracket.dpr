program StatementWordAfterWriteBracket;

{ A word that starts a statement after a bracket that a System routine's arguments end at, their parenthesis missing,
  where the call is the statement's own procedure or its argument (WriteLn(1 ] if, Inc(I ] while, WriteLn(Length(S,
  1 ] if, Inc(I, Length(S, 1 ] if), read as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: A Statement Word After a
  Bracket and What Else a System Routine's Extra Argument Leaves, as dcc64", its probes): E2066 at the word, if, while
  and begin read as the next statement; inherited "'END' expected" and "';' expected" at it, the program's end read
  there. Each token of interest on a line of its own. Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I, J: Integer; S: string; B: Boolean; C: Char; A: array[0..9] of Integer; D: Double;

procedure WriteWhile;
begin
  WriteLn(1
    ]
    while
    B
    do
    I
    :=
    'd'
    ;
  J := 'a';
end;

procedure IncWhile;
begin
  Inc(I
    ]
    while
    B
    do
    I
    :=
    'd'
    ;
  J := 'a';
end;

procedure WriteLenWhile;
begin
  WriteLn(Length(S, 1
    ]
    while
    B
    do
    I
    :=
    'd'
    ;
  J := 'a';
end;

procedure WriteIf;
begin
  WriteLn(1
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

procedure IncIf;
begin
  Inc(I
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

procedure WriteLenIf;
begin
  WriteLn(Length(S, 1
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

procedure IncLenIf;
begin
  Inc(I, Length(S, 1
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

procedure N7;
begin
  WriteLn(Length(S, 1
    ]
    begin
    I
    :=
    'd'
    ;
    end
    ;
  J := 'a';
end;

procedure AbsLenInherited;
begin
  I := Abs(Length(S, 1
    ]
    inherited
    ;
  J := 'a';
end;

begin
  WriteWhile; IncWhile; WriteLenWhile; WriteIf; IncIf; WriteLenIf; IncLenIf; N7; AbsLenInherited;
  J := 'z';
end.
