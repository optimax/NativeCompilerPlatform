program NewBareTryInUnit;

{ New named without its parentheses, then inherited or try, in a unit's routines, as dcc64 37.0 reads them (TO-DO-PAS
  "Native Pascal: A Bare New Before a Statement Starting With a Parenthesis, inherited, try or goto, as dcc64", its
  probes): the unit's implementation ends at the word, the tokens skipped up to an end, the unit's, "'.' expected"
  after it, the rest read once more, W1011 after the end a second skips to. Written for these checks; the lines are
  dcc64 37.0's. }

{$APPTYPE CONSOLE}

uses NewBareTryUnit;

begin
  A;
end.
