program ConditionalInWriteArgumentsElseMissing;

{ An if after a bracket that Abs's call took within WriteLn's arguments, its then followed by an assignment
  (WriteLn(Abs(Length(S, 1 ] if B then I := 'd';), read as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: What the
  Parser Reads On After a Bracket, as dcc64", its probes): E2066 at the if, "'ELSE' expected" at the :=, the false
  value the name after the next begin, then WriteLn's "',' or ')' expected" at the := after it. Each token of interest
  on a line of its own. Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I, J: Integer; S: string; B: Boolean; C: Char; A: array[0..9] of Integer; D: Double;

procedure WriteIf;
begin
  WriteLn(Abs(Length(S, 1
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

procedure After;
begin
  J := 'b';
end;

begin
  WriteIf; After;
end.
