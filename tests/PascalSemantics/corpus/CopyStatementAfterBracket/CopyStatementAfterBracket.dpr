program CopyStatementAfterBracket;

{ A statement's word or a comma after a bracket that the arguments of a System routine that wants more took (S :=
  Copy(Length(S, 1 ] while B do I := 'd';, S := Copy(Length(S, 1 ] , 2, 3);), read as dcc64 37.0 reads it (TO-DO-PAS
  "Native Pascal: The Parser's Last Forms After a Bracket, as dcc64", its probes): E2008 at the bracket for the argument
  before it alone; the statement read as their next argument, its comma missing, without E2066, "')' expected" after it
  where no error of the statement's is there; the comma their next argument's. Each token of interest on a line of its
  own. Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I, J: Integer; S: string; B: Boolean; C: Char; A: array[0..9] of Integer; D: Double;

procedure CopyWhile;
begin
  S := Copy(Length(S, 1
    ]
    while
    B
    do
    I
    :=
    'd'
    ;
  J := 'a';
end;

procedure CopyCase;
begin
  S := Copy(Length(S, 1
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

procedure CopyComma;
begin
  S := Copy(Length(S, 1
    ]
    ,
    2
    ,
    3
    )
    ;
  J := 'a';
end;

procedure ThenComma;
begin
  S := Copy(Length(S, 1
    then
    ,
    2
    ,
    3
    )
    ;
  J := 'a';
end;

begin
  CopyWhile; CopyCase; CopyComma; ThenComma;
  J := 'z';
end.
