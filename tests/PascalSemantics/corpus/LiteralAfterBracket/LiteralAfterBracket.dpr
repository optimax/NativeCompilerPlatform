program LiteralAfterBracket;

{ A literal, nil or a parenthesis after a bracket, or after a word that ends no statement, that a System routine's
  arguments took (I := Abs(Length(S, 1 ] 1;, I := Abs(Length(S, 1 ] , 2);), read as dcc64 37.0 reads it (TO-DO-PAS
  "Native Pascal: The Parser's Last Forms After a Bracket, as dcc64", its probes): E2066 at it, the arguments' call
  replaced by it, the value going on; an assignment's value given to its target at the token that ends it, "'END'
  expected" at a parenthesis; a statement's E2014; in Write's arguments "',' or ')' expected" at a semicolon after it;
  the statements read on after a name after it. Each token of interest on a line of its own. Written for these checks;
  the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I, J: Integer; S: string; B: Boolean; C: Char; A: array[0..9] of Integer; D: Double;

procedure Number;
begin
  I := Abs(Length(S, 1
    ]
    1
    ;
  J := 'a';
end;

procedure CommaNumber;
begin
  I := Abs(Length(S, 1
    ]
    ,
    2
    )
    ;
  J := 'a';
end;

procedure Character;
begin
  I := Abs(Length(S, 1
    ]
    'x'
    ;
  J := 'a';
end;

procedure ThenNumber;
begin
  I := Abs(Length(S, 1
    then
    1
    ;
  J := 'a';
end;

procedure NumberPlus;
begin
  I := Abs(Length(S, 1
    ]
    1
    +
    'x'
    ;
  J := 'a';
end;

procedure NumberParen;
begin
  I := Abs(Length(S, 1
    ]
    1
    )
    ;
  J := 'a';
end;

procedure NumberName;
begin
  I := Abs(Length(S, 1
    ]
    1
    J
    :=
    'd'
    ;
  J := 'a';
end;

procedure Parenthesis;
begin
  I := Abs(Length(S, 1
    ]
    (
    2
    )
    ;
  J := 'a';
end;

procedure RealNumber;
begin
  I := Abs(Length(S, 1
    ]
    1.5
    ;
  J := 'a';
end;

procedure NilValue;
begin
  I := Abs(Length(S, 1
    ]
    nil
    ;
  J := 'a';
end;

procedure Statement;
begin
  Abs(Length(S, 1
    ]
    1
    ;
  J := 'a';
end;

procedure WriteNumber;
begin
  WriteLn(Abs(Length(S, 1
    ]
    1
    )
    ;
  J := 'a';
end;

procedure WriteNumberSemicolon;
begin
  WriteLn(Abs(Length(S, 1
    ]
    1
    ;
  J := 'a';
end;

procedure IncNumber;
begin
  Inc(I, Abs(Length(S, 1
    ]
    1
    )
    ;
  J := 'a';
end;

begin
  Number; CommaNumber; Character; ThenNumber; NumberPlus; NumberParen; NumberName; Parenthesis; RealNumber; NilValue;
  Statement; WriteNumber; WriteNumberSemicolon; IncNumber;
  J := 'z';
end.
