program MissingBeginTry;
{ A routine whose begin is missing before a try statement, as dcc64 37.0's parser reads on after it (TO-DO-PAS "Native
  Pascal: The Parser Reading On as dcc64 After a Missing begin, in case Labels and After a Routine's Heading"): "Declaration
  expected", the try statement skipped up to its end, taken as the routine's, the statements after it skipped up to the
  next end, taken as the program's, its dot missing; the rest of the file unread. }
{$APPTYPE CONSOLE}

var
  I: Integer;

procedure TryFirst;
  try
    WriteLn(1);
  finally
    WriteLn(2);
  end;
  WriteLn(3);
end;

begin
  I := 4;
  WriteLn(I);
end.
