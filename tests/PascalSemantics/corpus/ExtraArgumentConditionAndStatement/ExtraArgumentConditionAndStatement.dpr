program ExtraArgumentConditionAndStatement;

{ What dcc64 37.0 reads after a System routine's argument beyond its last, and after a System routine's arguments ended
  at a bracket or a word that ends no statement, their parenthesis missing (TO-DO-PAS "Native Pascal: A Statement Word
  After a Bracket and What Else a System Routine's Extra Argument Leaves, as dcc64", its probes): a name read for the
  routine around in an if's or a while's condition, "'THEN' expected" or "'DO' expected" at the comma after that
  routine's parenthesis; a second name after the name read as the routine's next argument, "')' expected" at it and
  E2014 at the token after it; an operator after the call's parenthesis read as the value's; Inc's comma after the
  bracket, E2014 at the parenthesis after the value; a value read as a statement after the words skipped after a call's
  arguments, E2014 at the token after it, counted where left out. Each token of interest on a line of its own. Written
  for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I, J: Integer; S: string; B: Boolean; C: Char; A: array[0..9] of Integer; D: Double;

procedure IfCopy;
begin
  if Copy(Length(S
    ,
    I
    )
    ,
    2
    )
    =
    ''
    then
    I
    :=
    'd'
    ;
  J := 'a';
end;

procedure WhileCopy;
begin
  while Copy(Length(S
    ,
    I
    )
    ,
    2
    )
    =
    ''
    do
    I
    :=
    'd'
    ;
  J := 'a';
end;

procedure CopyTwoNames;
begin
  S := Copy(Length(S
    ,
    I
    J
    )
    ,
    2
    )
    ;
  J := 'a';
end;

procedure AbsParenPlus;
begin
  I := Abs(1
    ]
    )
    +
    2
    ;
  J := 'a';
end;

procedure IncComma;
begin
  Inc(I
    ]
    ,
    2
    )
    ;
  J := 'a';
end;

procedure WriteThenName;
begin
  WriteLn(1
    then
    J
    ;
  J := 'a';
end;

procedure WriteThenNameParen;
begin
  WriteLn(1
    then
    J
    )
    ;
  J := 'a';
end;

procedure E1;
begin
  WriteLn(1
    then
    B
    =
    B
    ;
  J := 'a';
end;

procedure E4;
begin
  WriteLn(1
    ]
    J
    ;
  J := 'a';
end;

procedure E5;
begin
  I := Abs(1
    ]
    J
    ;
  J := 'a';
end;

procedure E6;
begin
  Inc(I
    ]
    J
    ;
  J := 'a';
end;

procedure E7;
begin
  WriteLn(1
    then
    J
    +
    1
    ;
  J := 'a';
end;

procedure E8;
begin
  WriteLn(1
    then
    'x'
    ;
  J := 'a';
end;

procedure E9;
begin
  I := Abs(1
    then
    J
    ;
  J := 'a';
end;

procedure E10;
begin
  WriteLn(1
    ]
    )
    J
    ;
  J := 'a';
end;

procedure E2;
begin
  WriteLn(1 then B = B;
  J := 'a';
end;

procedure E3;
begin
  WriteLn(1 then J;
  J := 'a';
end;

begin
  IfCopy; WhileCopy; CopyTwoNames; AbsParenPlus; IncComma; WriteThenName; WriteThenNameParen; E1; E4; E5; E6; E7; E8; E9; E10; E2; E3;
  J := 'z';
end.
