program ArgumentsAfterString;
{ An argument list after a string that its line ends in, as dcc64 37.0 reports it (TO-DO-PAS
  "Native Pascal: The End of File Read More Than Once and Its Messages"): E2052,
  then "',' or ')' expected" at the identifier on the next line, by its rule for errors close together,
  and no E2066 there. }
{$APPTYPE CONSOLE}

begin
  WriteLn(1);
  WriteLn('abc);
  WriteLn(2);
end.
