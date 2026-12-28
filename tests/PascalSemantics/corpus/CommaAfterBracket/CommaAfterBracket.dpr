program CommaAfterBracket;

{ A comma after a bracket that Abs's call took after Length's extra argument's value, Abs's arguments as many as it
  takes (I := Abs(Length(S, 1 ] , while B do I := 'd';), read as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: What
  the Parser Reads On After a Bracket, as dcc64", its probes): the comma taken with the bracket, E2066 at the token
  after it, the statements read on from it. Each token of interest on a line of its own. Written for these checks;
  the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I, J: Integer; S: string; B: Boolean; C: Char; A: array[0..9] of Integer; D: Double;

procedure CommaWhile;
begin
  I := Abs(Length(S, 1
    ]
    ,
    while
    B
    do
    I
    :=
    'd'
    ;
  J := 'a';
end;

procedure CommaName;
begin
  I := Abs(Length(S, 1
    ]
    ,
    J
    ;
  J := 'a';
end;

begin
  CommaWhile; CommaName;
  J := 'z';
end.
