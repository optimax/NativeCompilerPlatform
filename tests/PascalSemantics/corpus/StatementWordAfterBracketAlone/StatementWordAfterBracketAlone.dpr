program StatementWordAfterBracketAlone;

{ A word that starts a statement after a bracket or a word that a System routine's arguments end at, their parenthesis
  missing, in an assignment's value (I := Abs(1 ] while, I := Abs(Abs(1 ] while, I := Abs(1 then while), or after the
  call's closing tokens (I := Abs(Length(S, 1 ] ) begin, I := Abs(Length(S, 1 ) begin), read as dcc64 37.0 reads it
  (TO-DO-PAS "Native Pascal: A Statement Word After a Bracket and What Else a System Routine's Extra Argument Leaves, as
  dcc64", its probes): E2066 at the word, while read as an operand, begin read as a statement, try "'END' expected" and
  "';' expected" at it, the program's end read there. Each token of interest on a line of its own. Written for these
  checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I, J: Integer; S: string; B: Boolean; C: Char; A: array[0..9] of Integer; D: Double;

procedure AbsWhile;
begin
  I := Abs(1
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

procedure AbsBegin;
begin
  I := Abs(1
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

procedure AbsAbsWhile;
begin
  I := Abs(Abs(1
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

procedure AbsThenWhile;
begin
  I := Abs(1
    then
    while
    B
    do
    I
    :=
    'd'
    ;
  J := 'a';
end;

procedure N1;
begin
  I := Abs(Length(S, 1
    ]
    )
    begin
    I
    :=
    'd'
    ;
    end
    ;
  J := 'a';
end;

procedure N4;
begin
  I := Abs(Length(S, 1
    )
    begin
    I
    :=
    'd'
    ;
    end
    ;
  J := 'a';
end;

procedure N5;
begin
  I := Abs(Length(S, 1
    )
    while
    B
    do
    I
    :=
    'd'
    ;
  J := 'a';
end;

procedure AbsTry;
begin
  I := Abs(1
    ]
    try
    I
    :=
    'd'
    ;
    finally
    end
    ;
  J := 'a';
end;

begin
  AbsWhile; AbsBegin; AbsAbsWhile; AbsThenWhile; N1; N4; N5; AbsTry;
  J := 'z';
end.
