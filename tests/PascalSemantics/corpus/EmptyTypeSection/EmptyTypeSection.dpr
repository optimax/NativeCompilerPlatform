program EmptyTypeSection;
{ A type section without a declaration, as dcc64 37.0 reports it (TO-DO-PAS
  "Native Pascal: The End of File Read More Than Once and Its Messages"): "Identifier expected" at
  the word after it. }
{$APPTYPE CONSOLE}

type

const
  C = 1;

begin
  WriteLn(C);
end.
