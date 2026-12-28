program NameAfterBracketInArguments;

{ A name after a bracket, or after a word that ends no statement, that a System routine's arguments took within another
  call's arguments, parentheses or an index's brackets (WriteLn(Abs(Length(S, 1 ] J := 'd';), read as dcc64 37.0 reads
  it (TO-DO-PAS "Native Pascal: The Parser's Last Forms After a Bracket, as dcc64", its probes): the arguments that took
  it end at the name, what is around them wants its closer there ("',' or ')' expected but identifier 'J' found" in
  Write's, "')'" in another's and in parentheses, "']'" in an index's), the statements read on from the name, its E2066
  left out. Each token of interest on a line of its own. Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I, J: Integer; S: string; B: Boolean; C: Char; A: array[0..9] of Integer; D: Double;

procedure WriteName;
begin
  WriteLn(Abs(Length(S, 1
    ]
    J
    :=
    'd'
    ;
  J := 'a';
end;

procedure WriteCommaName;
begin
  WriteLn(Abs(Length(S, 1
    ]
    ,
    J
    :=
    'd'
    ;
  J := 'a';
end;

procedure WriteThenName;
begin
  WriteLn(Abs(Length(S, 1
    then
    J
    :=
    'd'
    ;
  J := 'a';
end;

procedure IncName;
begin
  Inc(I, Abs(Length(S, 1
    ]
    J
    :=
    'd'
    ;
  J := 'a';
end;

procedure ParenName;
begin
  I := (Abs(Length(S, 1
    ]
    J
    :=
    'd'
    ;
  J := 'a';
end;

procedure IndexName;
begin
  I := A[Abs(Length(S, 1
    ]
    J
    :=
    'd'
    ;
  J := 'a';
end;

procedure RoundName;
begin
  I := Round(Abs(Length(S, 1
    ]
    J
    :=
    'd'
    ;
  J := 'a';
end;

procedure SqrAbsName;
begin
  I := Sqr(Abs(Length(S, 1
    ]
    J
    :=
    'd'
    ;
  J := 'a';
end;

procedure WriteNameParen;
begin
  WriteLn(Abs(Length(S, 1
    ]
    J
    )
    ;
  J := 'a';
end;

begin
  WriteName; WriteCommaName; WriteThenName; IncName; ParenName; IndexName; RoundName; SqrAbsName; WriteNameParen;
  J := 'z';
end.
