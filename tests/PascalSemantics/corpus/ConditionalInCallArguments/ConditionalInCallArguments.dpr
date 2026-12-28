program ConditionalInCallArguments;

{ An if after a bracket that a System routine's call took, its arguments ending there after its extra argument's
  value, where the call is an argument of another call (WriteLn(Abs(Length(S, 1 ] if B then 2 else 3;), read as
  dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: What the Parser Reads On After a Bracket, as dcc64", its probes):
  E2066 at the if, the conditional expression an operand of the argument around, its operator missing, the arguments
  around read on after it: "',' or ')' expected" there for WriteLn's, "')' expected" for Inc's and Abs's. Each token
  of interest on a line of its own. Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I, J: Integer; S: string; B: Boolean; C: Char; A: array[0..9] of Integer; D: Double;

procedure WriteParen;
begin
  WriteLn(Abs(Length(S, 1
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

procedure WriteSemicolon;
begin
  WriteLn(Abs(Length(S, 1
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

procedure WriteSecond;
begin
  WriteLn(1, Abs(Length(S, 1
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

procedure IncSemicolon;
begin
  Inc(I, Abs(Length(S, 1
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

procedure AbsAbs;
begin
  I := Abs(Abs(Length(S, 1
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

begin
  WriteParen; WriteSemicolon; WriteSecond; IncSemicolon; AbsAbs;
  J := 'z';
end.
