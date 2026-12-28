program RecoveryAfterUntil;
{ until, except and finally among a block's statements, as dcc64 37.0's parser reads on after them (TO-DO-PAS "Native
  Pascal: The Parser's Recovery as dcc64's"): "'END' expected", the word and the tokens after it skipped up to the block's
  end, which it takes as its own, Missing2 unread; a repeat's finally "'UNTIL' expected", its condition read after it; a
  try without except or finally E2125. dcc64 binds as it parses: the binding's errors before the first syntax error, and
  those of a routine after the errors that has none, are reported with them. }
{$APPTYPE CONSOLE}

var
  B: Boolean;

procedure Before;
begin
  B := Missing1;
end;

procedure Q1;
begin
  WriteLn(1);
  until;
  WriteLn(2);
end;

procedure Q2;
begin
  WriteLn(1);
  except
  WriteLn(Missing2);
end;

procedure Q3;
begin
  WriteLn(1);
  finally;
  WriteLn(2);
  else WriteLn(3);
end;

procedure Q4;
begin
  repeat
    WriteLn(1);
    finally
    B;
    WriteLn(2);
  until B;
  WriteLn(3);
end;

procedure Q5;
begin
  try
    WriteLn(1);
  end;
end;

procedure After;
begin
  B := Missing3;
end;

begin
  Before;
  until B;
  After;
end.
