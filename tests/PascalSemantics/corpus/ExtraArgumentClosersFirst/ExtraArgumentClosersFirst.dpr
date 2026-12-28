program ExtraArgumentClosersFirst;

{ A System routine's call with an argument beyond its last whose closing tokens after the comma close the brackets, the
  parentheses or the arguments around it before the call's own parenthesis comes, read on as dcc64 37.0 reads it (TO-DO-PAS
  "Native Pascal: What Is Left of an Extra Argument in Brackets and a Variant's Field Type, as dcc64", its probes): after
  the "')' expected" at the comma and an operand's E2066, the openers closed, a bracket in a System routine's arguments
  "')' expected" or "',' or ')' expected" and taken, their parenthesis after it theirs; the statement then ends where the
  value does, at a semicolon, end, else or until, at a name its E2066, and the statements after it are read (their E2010),
  an assignment's own check there; in an ordinary routine's arguments the bracket ends the statement, the routine's
  statements after it skipped; a name after the comma what the bracket wants, the statement read from it ending at the
  bracket (E2014). Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I, J: Integer; S: string; A: array[0..9] of Integer; T: set of Byte; B: Boolean;

function F(X: Integer): Integer;
begin
  Result := X;
end;

procedure IndexBracket;
begin
  I := A[Length(S,
    1
    ]
    ;
  I := 'a';
end;

procedure SetBracket;
begin
  T := [Length(S,
    1
    ]
    ;
  I := 'a';
end;

procedure WriteParen;
begin
  WriteLn((Length(S,
    1
    )
    )
    ;
  I := 'a';
end;

procedure AbsBracket;
begin
  I := Abs(Length(S,
    1
    ]
    )
    ;
  I := 'a';
end;

procedure WriteBracket;
begin
  WriteLn(Length(S,
    1
    ]
    )
    ;
  I := 'a';
end;

procedure CallIndexBracket;
begin
  I := F(A[Length(S,
    1
    ]
    )
    ;
  I := 'a';
end;

procedure WriteIndexBracket;
begin
  WriteLn(A[Length(S,
    1
    ]
    )
    ;
  I := 'a';
end;

procedure AbsParen;
begin
  I := Abs(Length(S,
    1
    )
    ;
  I := 'a';
end;

procedure AbsBracketName;
begin
  I := Abs(Length(S,
    1
    ]
    J := 'b';
  I := 'a';
end;

procedure AbsBracketParenName;
begin
  I := Abs(Length(S,
    1
    ]
    )
    J := 'b';
  I := 'a';
end;

procedure WriteBracketParenName;
begin
  WriteLn(Length(S,
    1
    ]
    )
    J := 'b';
  I := 'a';
end;

procedure CallBracket;
begin
  I := F(Length(S,
    1
    ]
    )
    ;
  I := 'a';
end;

procedure IndexBracketName;
begin
  I := A[Length(S,
    I
    ]
    ;
  I := 'a';
end;

procedure StringTarget;
begin
  S := A[Length(S,
    1
    ]
    ;
  I := 'a';
end;

procedure IndexTextBracket;
begin
  I := A[Length(S,
    'x'
    ]
    ;
  I := 'a';
end;

procedure BeforeEnd;
begin
  begin
    I := A[Length(S,
      1
      ]
  end;
  I := 'a';
end;

procedure BeforeElse;
begin
  if B then
    I := A[Length(S,
      1
      ]
  else
    I := 'b';
  I := 'a';
end;

procedure BeforeUntil;
begin
  repeat
    I := A[Length(S,
      1
      ]
  until B;
  I := 'a';
end;

begin
  IndexBracket; SetBracket; WriteParen; AbsBracket; WriteBracket; CallIndexBracket; WriteIndexBracket; AbsParen;
  AbsBracketName; AbsBracketParenName; WriteBracketParenName; CallBracket; IndexBracketName; StringTarget;
  IndexTextBracket; BeforeEnd; BeforeElse; BeforeUntil;
  I := 'z';
end.
