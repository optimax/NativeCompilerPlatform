program GotoAfterValue;

{ A goto after an assignment's value, its semicolon missing (I := 1 goto L1;, I := Abs(Length(S, 1 ] goto L1;), read as
  dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: What the Parser Reads On After a Bracket, as dcc64", its probes):
  E2066 at the goto, the statement an operand of the value, its operator missing, a value of no type: E2010 'Integer'
  and 'procedure, untyped pointer or untyped parameter' at the token after its label. Each token of interest on a line
  of its own. Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I, J: Integer; S: string; B: Boolean; C: Char; A: array[0..9] of Integer; D: Double;

procedure OneGoto;
label
  L1;
begin
  I := 1
    goto
    L1
    ;
  J := 'a';
  L1:
end;

procedure BracketGoto;
label
  L1;
begin
  I := Abs(1
    ]
    goto
    L1
    ;
  J := 'a';
  L1:
end;

procedure ExtraArgumentGoto;
label
  L1;
begin
  I := Abs(Length(S, 1
    ]
    goto
    L1
    ;
  J := 'a';
  L1:
end;

procedure ParenthesisGoto;
label
  L1;
begin
  I := Abs(Length(S, 1
    ]
    )
    goto
    L1
    ;
  J := 'a';
  L1:
end;

begin
  OneGoto; BracketGoto; ExtraArgumentGoto; ParenthesisGoto;
  J := 'z';
end.
