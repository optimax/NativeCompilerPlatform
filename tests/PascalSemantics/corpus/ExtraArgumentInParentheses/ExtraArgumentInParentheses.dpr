program ExtraArgumentInParentheses;

{ A System routine's call with an argument beyond its last inside parentheses or another call's arguments, read on as
  dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: An Extra Argument in Brackets, a Variant Part's Field Type Before a
  Parenthesis, and E2005 or E2124, as dcc64", its probes): after the "')' expected" at the comma, an operand's E2066, the
  parentheses closed, "'END' expected" at a parenthesis after a statement's call's, a condition's E2012 where its value
  ends, after Abs's own E2008 too (an Integer all the same); a name after the comma what the parentheses or the arguments
  want at it ("')' expected", "',' or ')'" in WriteLn's), then a statement read from it (E2014), in a case's selector
  its first label (E2026), nothing more in a condition or a for loop's bound, the loop read on from its to. A while's
  statements skipped up to its end, an if's up to a word that starts a statement, past the routine's end: the next
  routine's block the if's statement, whose own if's is the program's block (its end. E2671, the end of file's "'END'
  expected" and "';' expected"). Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I: Integer; S: string;

function F(X: Integer): Integer;
begin
  Result := X;
end;

procedure P(X: Integer);
begin
end;

procedure WriteParen;
begin
  WriteLn((Length(S,
    1
    )
    )
    )
    ;
  I := 'a';
end;

procedure WriteParenText;
begin
  WriteLn((Length(S,
    'x'
    )
    )
    )
    ;
  I := 'a';
end;

procedure WriteParenName;
begin
  WriteLn((Length(S,
    I
    )
    )
    )
    ;
  I := 'a';
end;

procedure WriteParenMinus;
begin
  WriteLn((Length(S,
    -1
    )
    )
    )
    ;
  I := 'a';
end;

procedure IncParen;
begin
  Inc(I, (Length(S,
    1
    )
    )
    )
    ;
  I := 'a';
end;

procedure AssignParenName;
begin
  I := (Length(S,
    I
    )
    )
    ;
  I := 'a';
end;

procedure CallName;
begin
  I := F(Length(S,
    I
    )
    )
    ;
  I := 'a';
end;

procedure StatementCallName;
begin
  P(Length(S,
    I
    )
    )
    ;
  I := 'a';
end;

procedure WriteSumName;
begin
  WriteLn(1 + Length(S,
    I
    )
    )
    ;
  I := 'a';
end;

procedure ForParenName;
var
  K: Integer;
begin
  for K := (Length(S,
    I
    )
    )
    to 2 do I := 'q'
    ;
  I := 'a';
end;

procedure CaseParenName;
begin
  case (Length(S,
    I
    )
    )
    of 1: I := 'q'; end
    ;
  I := 'a';
end;

procedure RepeatParenName;
begin
  repeat I := 1; until (Length(S,
    I
    )
    )
    = 0
    ;
  I := 'a';
end;

procedure WhileAbsText;
begin
  while Abs(Length(S,
    'x'
    )
    )
    do I := 'q'
    ;
  I := 'a';
end;

procedure IfAbsText;
begin
  if Abs(Length(S,
    'x'
    )
    )
    then I := 'q'
    ;
  I := 'a';
end;

procedure IfParenName;
begin
  if (Length(S,
    I
    )
    )
    = 0 then I := 'q'
    ;
  I := 'a';
end;

begin
  WriteParen; WriteParenText; WriteParenName; WriteParenMinus; IncParen; AssignParenName; CallName; StatementCallName;
  WriteSumName; ForParenName; CaseParenName; RepeatParenName; WhileAbsText; IfAbsText; IfParenName;
  I := 'z';
end.
