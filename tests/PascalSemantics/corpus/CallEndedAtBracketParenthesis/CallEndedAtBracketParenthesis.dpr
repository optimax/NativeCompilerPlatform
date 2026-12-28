program CallEndedAtBracketParenthesis;

{ A call's arguments ended at a bracket or at a word that ends no statement, their parenthesis missing, and a closing
  parenthesis after it, read as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: What Is Left of an Extra Argument in
  Brackets and a Variant's Field Type, as dcc64", its probes): the bracket or the word skipped, the parenthesis after
  them taken as the call's, the statement then read on as after the call, E2066 at a name after it and the statement
  from there read, a semicolon after it the statement's. Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I, J: Integer;

procedure WriteBracketParen;
begin
  WriteLn(1
    ]
    )
    J := 'x';
  I := 'a';
end;

procedure WriteThenParen;
begin
  WriteLn(1
    then
    )
    J := 'x';
  I := 'a';
end;

procedure AbsBracketParen;
begin
  I := Abs(1
    ]
    )
    ;
  I := 'a';
end;

procedure WriteBracketParenSemicolon;
begin
  WriteLn(1
    ]
    )
    ;
  I := 'a';
end;

begin
  WriteBracketParen; WriteThenParen; AbsBracketParen; WriteBracketParenSemicolon;
  I := 'z';
end.
