program NewBareTryMainBlock;

{ New named without its parentheses, then try, in a program's block, as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal:
  A Bare New Before a Statement Starting With a Parenthesis, inherited, try or goto, as dcc64", its probes):
  "Identifier expected" at the word, which ends the block's statements, the tokens skipped up to an end, W1011 after
  it, the text after it ignored. Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I: Integer; P: PInteger;

procedure Next; begin I := 'b'; end;

begin
  I := 'c';
  New;
  try
    I := 1;
  finally
  end;
  I := 'd';
end.
