program CallEndedAtBracketComma;

{ A System routine's arguments ended at a bracket or at a word that ends no statement, their parenthesis missing, with a
  comma or a second closing token after them, read as dcc64 37.0 reads them (TO-DO-PAS "Native Pascal: A System
  Routine's Extra Argument Inside Another's and a Call Ended at a Bracket, as dcc64", its probes): after Write's, a
  closing token after the call's parenthesis "'END' expected" there, the routine's statements after it unread; after
  another System routine's, each such token skipped, E2066 at a name after them and the statement read from there; a
  comma after the words Write's next argument, the arguments read on (an assignment there "',' or ')' expected" at its
  :=, its value read as the next statement); a comma after the words another System routine's, as many as it takes,
  skipped with them, E2066 at the token after it and the statement read from there. Written for these checks; the
  lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I, J: Integer;

procedure TwoParens;
begin
  WriteLn(1
    ]
    )
    )
    ;
  J := 'a';
end;

procedure ParenBracket;
begin
  WriteLn(1
    ]
    )
    ]
    ;
  J := 'a';
end;

procedure AbsTwoParens;
begin
  I := Abs(1
    ]
    )
    )
    ;
  J := 'a';
end;

procedure AbsClosersName;
begin
  I := Abs(1
    ]
    )
    )
    ]
    then
    J
    :=
    'x'
    ;
  J := 'a';
end;

procedure WriteComma;
begin
  WriteLn(1
    ]
    ,
    J
    :=
    'x'
    ;
  J := 'b';
end;

procedure WriteThenComma;
begin
  WriteLn(1
    then
    ,
    J
    :=
    'x'
    ;
  J := 'b';
end;

procedure WriteCommaTwo;
begin
  WriteLn(1
    ]
    ,
    2
    )
    ;
  J := 'c';
end;

procedure WriteCommaBrackets;
begin
  WriteLn(1
    ]
    ,
    2
    ]
    ]
    ,
    3
    )
    ;
  J := 'd';
end;

procedure WriteCommaNoParen;
begin
  WriteLn(1
    ]
    ,
    2
    ;
  J := 'e';
end;

procedure AbsComma;
begin
  I := Abs(1
    ]
    ,
    J
    :=
    'x'
    ;
  J := 'f';
end;

procedure AbsThenComma;
begin
  I := Abs(1
    then
    ]
    ,
    J
    :=
    'x'
    ;
  J := 'g';
end;

procedure OneLine;
begin
  WriteLn(1 ] ) );
  J := 'a';
end;

procedure OneLineComma;
begin
  WriteLn(1 ], 2);
  J := 'h';
end;

begin
  TwoParens; ParenBracket; AbsTwoParens; AbsClosersName; WriteComma; WriteThenComma; WriteCommaTwo; WriteCommaBrackets;
  WriteCommaNoParen; AbsComma; AbsThenComma; OneLine; OneLineComma;
  J := 'z';
end.
