program CaseLabelRecovery;
{ A case statement's labels as dcc64 37.0's parser reads on after an error in them (TO-DO-PAS "Native Pascal: The Parser
  Reading On as dcc64 After a Missing begin, in case Labels and After a Routine's Heading"): a statement's word where a
  label should be "Expression expected", the statement read as the item's; another token there "Expression expected", and
  an identifier after a label "',' or ':' expected", skipped with the tokens after them up to the next colon or comma (the
  label 3 and J := 3 to J := 4 unread), or up to end (the second else part unread); E2066 for a number after a label and
  for a statement after an item's without the semicolon between them, that statement the item's. }
{$APPTYPE CONSOLE}

var
  I, J: Integer;

begin
  I := 1;
  J := 0;
  case I of
    1: J := 1;
    begin J := 2; end;
    : J := 3;
    J := 4;
    2 3: J := 5;
    4 J := 6;
    7: J := 7
    J := 8;
    8, : J := 9;
    9 10: J := 10;
  else
    J := 11;
  end;
  case I of
    1: J := 1;
    ) J := 2;
  else
    J := 3 4;
  end;
  WriteLn(J);
end.
