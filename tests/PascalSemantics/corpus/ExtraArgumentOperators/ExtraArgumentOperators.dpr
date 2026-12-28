program ExtraArgumentOperators;

{ A System routine's argument beyond its last that starts with an operator, read on as dcc64 37.0 reads it (TO-DO-PAS
  "Native Pascal: A System Routine's Extra Argument in an Expression, a for Bound or a case Selector, as dcc64", its
  probes): after the "')' expected" at the comma, a - or a + is the call's value going on with it, no E2066 ("'END'
  expected" at the parenthesis, E2010 where the target does not take the value, E2015 after a procedure's call or beside
  a Boolean); not wants in ("'IN' expected" at the token after it) and is read as in (E2015, E2010 'Integer' and
  'Boolean'); a bracket is the call's index (E2016 at its closing bracket); an @ before a name is read as if it were not
  there (E2066 at the name, E2014 naming its type; "',' or ')' expected" in another call's arguments). Each by dcc64's
  rule for errors close together, a warning between them leaving none out (Str's W1057). Written for these checks; the
  lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I: Integer; S: string; B: Boolean; C: Char;

procedure Minus; begin I := Length(S,          -1          ); I := 'a'; end;
procedure Plus; begin I := Length(S,          +1          ); I := 'a'; end;
procedure MinusName; begin I := Length(S,          -I          ); I := 'a'; end;
procedure MinusNear; begin I := Length(S, -1          ); I := 'a'; end;
procedure MinusOfCopy; begin S := Copy(S, 1, 2,          -1          ); I := 'a'; end;
procedure PlusText; begin I := Length(S,          +'x'          ); I := 'a'; end;
procedure MinusOfOrd; begin I := Ord(C,          -1          ); I := 'a'; end;
procedure NotName; begin I := Length(S,          not B          ); I := 'a'; end;
procedure NotNear; begin I := Length(S, not B          ); I := 'a'; end;
procedure NotSet; begin I := Length(S,          not [1]); I := 'a'; end;
procedure Bracket; begin I := Length(S,          [1]          ); I := 'a'; end;
procedure BracketNear; begin I := Length(S, [1]); I := 'a'; end;
procedure BracketOfCopy; begin S := Copy(S, 1, 2,          [1]          ); I := 'a'; end;
procedure BracketToBoolean; begin B := Odd(I,          [1]          ); I := 'a'; end;
procedure AtName; begin I := Length(S,          @I          ); I := 'a'; end;
procedure AtNear; begin I := Length(S, @I); I := 'a'; end;
procedure StrMinus; begin Str(I, S,          -1          ); I := 'a'; end;
procedure StrMinusNear; begin Str(I, S, -1); I := 'a'; end;
procedure WriteMinus; begin WriteLn(Length(S,          -1          )); I := 'a'; end;

procedure NotOnLines;
begin
  I := Length(S,
    not
    B
    )
    ;
  I := 'a';
end;

procedure BracketOnLines;
begin
  I := Length(S,
    [
    1
    ]
    )
    ;
  I := 'a';
end;

procedure AtOnLines;
begin
  I := Length(S,
    @
    I
    )
    ;
  I := 'a';
end;

procedure WriteAt;
begin
  WriteLn(Length(S,
    @
    I
    )
    )
    ;
  I := 'a';
end;

procedure RepeatMinus; begin repeat I := 1; until Odd(I,          -1          ); I := 'a'; end;
procedure WhileMinus; begin while Odd(I,          -1          ) do I := 'a'; I := 'a'; end;

procedure IfNot;
begin
  if Odd(I,          not B          ) then I := 'a';
  I := 'b';
end;

begin
  Minus; Plus; MinusName; MinusNear; MinusOfCopy; PlusText; MinusOfOrd; NotName; NotNear; NotSet; Bracket; BracketNear;
  BracketOfCopy; BracketToBoolean; AtName; AtNear; StrMinus; StrMinusNear; WriteMinus; NotOnLines; BracketOnLines; AtOnLines;
  WriteAt; RepeatMinus; WhileMinus;
  I := 'z';
end.
