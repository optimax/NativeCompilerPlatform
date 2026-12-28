program ConditionalInIncArgumentsElseMissing;

{ An if after a bracket that Abs's call took within Inc's arguments, its then followed by an assignment (Inc(I,
  Abs(Length(S, 1 ] if B then I := 'd';), read as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: What the Parser
  Reads On After a Bracket, as dcc64", its probes): E2066 at the if, "'ELSE' expected" at the :=, the false value the
  name after the next begin, then Inc's "')' expected" at the := after it. Each token of interest on a line of its
  own. Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I, J: Integer; S: string; B: Boolean; C: Char; A: array[0..9] of Integer; D: Double;

procedure IncIf;
begin
  Inc(I, Abs(Length(S, 1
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
  IncIf; After;
end.
