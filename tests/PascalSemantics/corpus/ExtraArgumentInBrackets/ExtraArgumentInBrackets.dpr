program ExtraArgumentInBrackets;

{ A System routine's call with an argument beyond its last inside an index's or a set's brackets, read on as dcc64 37.0
  reads it (TO-DO-PAS "Native Pascal: An Extra Argument in Brackets, a Variant Part's Field Type Before a Parenthesis,
  and E2005 or E2124, as dcc64", its probes): after the "')' expected" at the comma, an operand's E2066, the operand in
  the call's place in the index, then at the call's parenthesis "']' expected", the brackets closed before it, or the
  index's own E2010 or E2016 there; the parenthesis then the next opener's or where the value ends, an assignment's
  check there left out, a statement's call's "'END' expected" at the bracket after it; a name after the comma "']'
  expected" at it, then a statement read from it (E2014), or in a case's selector its first label (E2026). A for loop's
  first bound and a case's selector read on from their to and of; a while's statements skipped up to its end, an if's
  up to a word that starts a statement, past the routine's end, the program's block the if's statement (its end. E2671,
  the end of file's "'END' expected" and "';' expected"). Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I, J: Integer; S: string; A: array[0..9] of Integer; M: array[0..9, 0..9] of Integer; T: set of Byte;

function F(X: Integer): Integer;
begin
  Result := X;
end;

procedure IndexConstant;
begin
  I := A[Length(S,
    1
    )
    ]
    ;
  I := 'a';
end;

procedure IndexText;
begin
  I := A[Length(S,
    'x'
    )
    ]
    ;
  I := 'a';
end;

procedure IndexName;
begin
  I := A[Length(S,
    I
    )
    ]
    ;
  I := 'a';
end;

procedure IndexMinus;
begin
  I := A[Length(S,
    -1
    )
    ]
    ;
  I := 'a';
end;

procedure IndexSecond;
begin
  I := A[1, Length(S,
    1
    )
    ]
    ;
  I := 'a';
end;

procedure RowIndex;
begin
  I := M[Length(S,
    1
    )
    ]
    ;
  I := 'a';
end;

procedure SetElement;
begin
  T := [Length(S,
    1
    )
    ]
    ;
  I := 'a';
end;

procedure WriteIndex;
begin
  WriteLn(A[Length(S,
    1
    )
    ]
    )
    ;
  I := 'a';
end;

procedure WriteParenIndex;
begin
  WriteLn((A[Length(S,
    1
    )
    ]
    )
    )
    ;
  I := 'a';
end;

procedure CallIndex;
begin
  I := F(A[Length(S,
    1
    )
    ]
    )
    ;
  I := 'a';
end;

procedure ForIndex;
var
  K: Integer;
begin
  for K := A[Length(S,
    1
    )
    ]
    to 2 do I := 'q'
    ;
  I := 'a';
end;

procedure CaseIndex;
begin
  case A[Length(S,
    1
    )
    ]
    of 1: I := 'q'; end
    ;
  I := 'a';
end;

procedure CaseIndexName;
begin
  case A[Length(S,
    I
    )
    ]
    of 1: I := 'q'; end
    ;
  I := 'a';
end;

procedure WhileIndex;
begin
  while A[Length(S,
    1
    )
    ]
    = 0 do I := 'q'
    ;
  I := 'a';
end;

procedure IfIndex;
begin
  if A[Length(S,
    1
    )
    ]
    = 0 then I := 'q'
    ;
  I := 'a';
end;

begin
  IndexConstant; IndexText; IndexName; IndexMinus; IndexSecond; RowIndex; SetElement; WriteIndex; WriteParenIndex;
  CallIndex; ForIndex; CaseIndex; CaseIndexName; WhileIndex; IfIndex;
  I := 'z';
end.
