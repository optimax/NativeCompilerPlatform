program StatementOperandAfterBracket;

{ A statement's word after a bracket, or a word that ends no statement, that a System routine's arguments took within
  another call's arguments (WriteLn(Abs(Length(S, 1 ] case I of 1: I := 2; end;), read as dcc64 37.0 reads it (TO-DO-PAS
  "Native Pascal: The Parser's Last Forms After a Bracket, as dcc64", its probes): E2066 at the word, the statement read
  as an operand of no type of the argument the call is in, its operator missing; Write's E2054 at the token after the
  statement, another routine's E2008 there, before the "',' or ')'" or "')' expected" there, which is left out; the
  arguments read on after it. Each token of interest on a line of its own. Written for these checks; the lines are
  dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I, J: Integer; S: string; B: Boolean; C: Char; A: array[0..9] of Integer; D: Double;

procedure WriteCase;
begin
  WriteLn(Abs(Length(S, 1
    ]
    case
    I
    of
    1
    :
    I
    :=
    'd'
    ;
    end
    ;
  J := 'a';
end;

procedure WriteRepeat;
begin
  WriteLn(Abs(Length(S, 1
    ]
    repeat
    I
    :=
    'd'
    ;
    until
    B
    ;
  J := 'a';
end;

procedure WriteGoto;
label
  L1;
begin
  WriteLn(Abs(Length(S, 1
    ]
    goto
    L1
    ;
  J := 'a';
  L1:
end;

procedure WriteWhile;
begin
  WriteLn(Abs(Length(S, 1
    ]
    while
    B
    do
    I
    :=
    2
    ;
  J := 'a';
end;

procedure WriteFor;
var
  K: Integer;
begin
  WriteLn(Abs(Length(S, 1
    ]
    for
    K
    :=
    1
    to
    2
    do
    I
    :=
    2
    ;
  J := 'a';
end;

procedure WriteCaseParen;
begin
  WriteLn(Abs(Length(S, 1
    ]
    case
    I
    of
    1
    :
    I
    :=
    2
    ;
    end
    )
    ;
  J := 'a';
end;

procedure WriteCaseComma;
begin
  WriteLn(Abs(Length(S, 1
    ]
    case
    I
    of
    1
    :
    I
    :=
    2
    ;
    end
    ,
    2
    )
    ;
  J := 'a';
end;

procedure WriteThenCase;
begin
  WriteLn(Abs(Length(S, 1
    then
    case
    I
    of
    1
    :
    I
    :=
    2
    ;
    end
    ;
  J := 'a';
end;

procedure IncCase;
begin
  Inc(I, Abs(Length(S, 1
    ]
    case
    I
    of
    1
    :
    I
    :=
    2
    ;
    end
    ;
  J := 'a';
end;

procedure IncWhile;
begin
  Inc(I, Abs(Length(S, 1
    ]
    while
    B
    do
    I
    :=
    2
    ;
  J := 'a';
end;

procedure RoundCase;
begin
  I := Round(Abs(Length(S, 1
    ]
    case
    I
    of
    1
    :
    I
    :=
    2
    ;
    end
    ;
  J := 'a';
end;

procedure WriteAbsAbsRepeat;
begin
  WriteLn(Abs(Abs(Length(S, 1
    ]
    repeat
    I
    :=
    2
    ;
    until
    B
    ;
  J := 'a';
end;

begin
  WriteCase; WriteRepeat; WriteGoto; WriteWhile; WriteFor; WriteCaseParen; WriteCaseComma; WriteThenCase; IncCase;
  IncWhile; RoundCase; WriteAbsAbsRepeat;
  J := 'z';
end.
