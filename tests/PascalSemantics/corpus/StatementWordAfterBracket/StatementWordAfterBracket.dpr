program StatementWordAfterBracket;

{ A word that starts a statement after a bracket that a System routine's arguments take, their parenthesis missing,
  within another call's arguments in an assignment's value (I := Abs(Length(S, 1 ] while), read as dcc64 37.0 reads it
  (TO-DO-PAS "Native Pascal: A Statement Word After a Bracket and What Else a System Routine's Extra Argument Leaves, as
  dcc64", its probes): the calls closed at the bracket, E2066 at the word, while, for, case, repeat, with and raise read
  as an operand (E2010 at the token after the statement read), begin read as a statement, try "'END' expected" and
  "';' expected" at it, the program's end read there. Each token of interest on a line of its own. Written for these
  checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I, J: Integer; S: string; B: Boolean; C: Char; A: array[0..9] of Integer; D: Double;

procedure AbsLenWhile;
begin
  I := Abs(Length(S, 1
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

procedure AbsLenFor;
begin
  I := Abs(Length(S, 1
    ]
    for
    J
    :=
    1
    to
    2
    do
    I
    :=
    'd'
    ;
  J := 'a';
end;

procedure AbsLenCase;
begin
  I := Abs(Length(S, 1
    ]
    case
    I
    of
    1
    :
    I
    :=
    'd'
    ;
    end
    ;
  J := 'a';
end;

procedure AbsLenRepeat;
begin
  I := Abs(Length(S, 1
    ]
    repeat
    I
    :=
    'd'
    ;
    until
    B
    ;
  J := 'a';
end;

procedure AbsLenBegin;
begin
  I := Abs(Length(S, 1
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

procedure AbsLenWith;
begin
  I := Abs(Length(S, 1
    ]
    with
    S
    do
    I
    :=
    'd'
    ;
  J := 'a';
end;

procedure AbsLenRaise;
begin
  I := Abs(Length(S, 1
    ]
    raise
    nil
    ;
  J := 'a';
end;

procedure AbsLenBeginEnd;
begin
  I := Abs(Length(S, 1
    ]
    begin
    I
    :=
    'd'
    ;
    end
    ;
    I
    :=
    'e'
    ;
  J := 'a';
end;

procedure AbsLenTry;
begin
  I := Abs(Length(S, 1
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
  AbsLenWhile; AbsLenFor; AbsLenCase; AbsLenRepeat; AbsLenBegin; AbsLenWith; AbsLenRaise; AbsLenBeginEnd; AbsLenTry;
  J := 'z';
end.
