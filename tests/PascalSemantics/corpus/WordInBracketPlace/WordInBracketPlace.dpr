program WordInBracketPlace;

{ A word that ends no statement where a System routine's call after its extra argument's value wants its parenthesis,
  or a semicolon after the bracket or the word it took (I := Abs(Length(S, 1 then J := 'd';, I := Abs(Length(S, 1 ];),
  read as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: What the Parser Reads On After a Bracket, as dcc64", its
  probes): "')' expected but 'THEN' found" at the word, as at a bracket, the words after it taken, the statements read
  on after it; at a semicolon the call's arguments ended at the bracket or the word, those of the call around wanting
  their closer there. Each token of interest on a line of its own. Written for these checks; the lines are dcc64
  37.0's. }

{$APPTYPE CONSOLE}

var
  I, J: Integer; S: string; B: Boolean; C: Char; A: array[0..9] of Integer; D: Double;

procedure ThenWhile;
begin
  I := Abs(Length(S, 1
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

procedure ThenName;
begin
  I := Abs(Length(S, 1
    then
    J
    :=
    'd'
    ;
  J := 'a';
end;

procedure ThenElse;
begin
  I := Abs(Length(S, 1
    then
    else
    J
    :=
    'd'
    ;
  J := 'a';
end;

procedure ThenParen;
begin
  I := Abs(Length(S, 1
    then
    )
    ;
  J := 'a';
end;

procedure ThenSemicolon;
begin
  I := Abs(Length(S, 1
    then
    ;
  J := 'a';
end;

procedure IncThen;
begin
  Inc(I, Length(S, 1
    then
    J
    :=
    'd'
    ;
  J := 'a';
end;

procedure WriteThen;
begin
  WriteLn(Length(S, 1
    then
    if
    B
    then
    I
    :=
    'd'
    ;
  J := 'a';
end;

procedure OfIf;
begin
  I := Abs(Length(S, 1
    of
    if
    B
    then
    2
    else
    3
    ;
  J := 'a';
end;

procedure BracketSemicolon;
begin
  I := Abs(Length(S, 1
    ]
    ;
  J := 'a';
end;

procedure WriteAbsBracketSemicolon;
begin
  WriteLn(Abs(Length(S, 1
    ]
    ;
  J := 'a';
end;

procedure WriteAbsThenSemicolon;
begin
  WriteLn(Abs(Length(S, 1
    then
    ;
  J := 'a';
end;

procedure WriteBracketSemicolon;
begin
  WriteLn(Length(S, 1
    ]
    ;
  J := 'a';
end;

procedure IncBracketSemicolon;
begin
  Inc(I, Length(S, 1
    ]
    ;
  J := 'a';
end;

begin
  ThenWhile; ThenName; ThenElse; ThenParen; ThenSemicolon; IncThen; WriteThen; OfIf; BracketSemicolon;
  WriteAbsBracketSemicolon; WriteAbsThenSemicolon; WriteBracketSemicolon; IncBracketSemicolon;
  J := 'z';
end.
