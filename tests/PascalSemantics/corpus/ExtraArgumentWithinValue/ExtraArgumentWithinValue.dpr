program ExtraArgumentWithinValue;

{ A System routine's call with an argument beyond its last within a larger value or condition, read on as dcc64 37.0
  reads it (TO-DO-PAS "Native Pascal: A System Routine's Extra Argument in an Expression, a for Bound or a case
  Selector, as dcc64", its probes): after the "')' expected" at the comma, an operand's E2066, the operand in the call's
  place in the value, its errors where dcc64's reading has got to (E2008, E2015 at the token after the operator's right
  operand), then at the token that ends it the assignment's E2010 or "'END' expected", the condition's "'THEN'" or
  "'DO' expected", a repeat's none; - after the comma the call's value going on; a name after the comma in an
  assignment's value E2066 and E2014, in a statement's call's argument "',' or ')' expected" and E2014, in a condition
  "'THEN' expected" at it. Each by dcc64's rule for errors close together; an if's statements
  skipped up to a word that starts one, the routine after it read in its place. Written for these checks; the lines are
  dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I: Integer; S: string; B: Boolean;

procedure SumText;
begin
  I := 1 + Length(S,
    'x'
    )
    ;
  I := 'a';
end;

procedure SumConstant;
begin
  I := 1 + Length(S,
    1
    )
    ;
  I := 'a';
end;

procedure SumName;
begin
  I := 1 + Length(S,
    I
    )
    ;
  I := 'a';
end;

procedure SumMinus;
begin
  I := 1 + Length(S,
    -1
    )
    ;
  I := 'a';
end;

procedure TextSum;
begin
  S := 'a' + Length(S,
    'x'
    )
    ;
  I := 'a';
end;

procedure ProductOneLine; begin I := 2 * Length(S,          1          ) + 1; I := 'a'; end;
procedure WriteSum; begin WriteLn(1 + Length(S,          'x'          )); I := 'a'; end;
procedure WriteSumName; begin WriteLn(1 + Length(S,          I          )); I := 'a'; end;
procedure RepeatAnd; begin repeat I := 1; until B and Odd(I,          1          ); I := 'a'; end;
procedure WhileAnd; begin while B and Odd(I,          1          ) do I := 'a'; I := 'a'; end;

procedure AndCondition;
begin
  if B and Odd(I,
    1
    )
    then
    I := 'a';
  I := 'a';
end;

procedure NestedCondition;
begin
  if Odd(Length(S,
    1
    ))
    then
    I := 'a';
  I := 'a';
end;

procedure ParenCondition;
begin
  if B and (Length(S,
    1
    ) = 0)
    then
    I := 'a';
  I := 'a';
end;

procedure AndName;
begin
  if B and Odd(I,
    I
    )
    then
    I := 'a';
  I := 'a';
end;

begin
  SumText; SumConstant; SumName; SumMinus; TextSum; ProductOneLine; WriteSum; WriteSumName; RepeatAnd; WhileAnd;
  AndCondition;
  I := 'z';
end.
