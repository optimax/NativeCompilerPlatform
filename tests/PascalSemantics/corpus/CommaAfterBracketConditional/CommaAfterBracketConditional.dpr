program CommaAfterBracketConditional;

{ A comma after a bracket that Abs's call took after Length's extra argument's value, an if after it (I :=
  Abs(Length(S, 1 ] , if B then I := 'd';), read as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: What the Parser
  Reads On After a Bracket, as dcc64", its probes): "')' expected" at the bracket, the comma taken with it, E2066 at
  the if, the conditional expression the operand after the operator missing, "'ELSE' expected" at the :=, the rest of
  the program read on as dcc64 reads it. Each token of interest on a line of its own. Written for these checks; the
  lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I, J: Integer; S: string; B: Boolean; C: Char; A: array[0..9] of Integer; D: Double;

procedure CommaIf;
begin
  I := Abs(Length(S, 1
    ]
    ,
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
  CommaIf; After;
end.
