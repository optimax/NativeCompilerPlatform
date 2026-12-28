program CopyConditionalAfterBracket;

{ An if after a bracket or a word that Copy's call took after Length's extra argument's value, Copy given fewer
  arguments than it takes (S := Copy(Length(S, 1 ] if B then 2 else 3;), read as dcc64 37.0 reads it (TO-DO-PAS
  "Native Pascal: What the Parser Reads On After a Bracket, as dcc64", its probes): Copy's E2008 at the bracket, the
  conditional expression read as Copy's next argument, its comma missing, "')' expected" after it. Each token of
  interest on a line of its own. Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I, J: Integer; S: string; B: Boolean; C: Char; A: array[0..9] of Integer; D: Double;

procedure BracketIf;
begin
  S := Copy(Length(S, 1
    ]
    if
    B
    then
    2
    else
    3
    ;
  J := 'a';
end;

procedure BracketIfParen;
begin
  S := Copy(Length(S, 1
    ]
    if
    B
    then
    2
    else
    3
    )
    ;
  J := 'a';
end;

procedure ThenIf;
begin
  S := Copy(Length(S, 1
    then
    if
    B
    then
    2
    else
    3
    ;
  J := 'a';
end;

begin
  BracketIf; BracketIfParen; ThenIf;
  J := 'z';
end.
