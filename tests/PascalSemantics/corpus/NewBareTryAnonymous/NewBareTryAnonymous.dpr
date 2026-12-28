program NewBareTryAnonymous;

{ New named without its parentheses, then try, in an anonymous method, as dcc64 37.0 reads it (TO-DO-PAS "Native
  Pascal: A Bare New Before a Statement Starting With a Parenthesis, inherited, try or goto, as dcc64", its probes):
  "Identifier expected" and "'END' expected" at the word, the routine's semicolon "';' expected" there, the tokens
  skipped up to an end, "'.' expected" after it, W1011 after the next end. Written for these checks; the lines are
  dcc64 37.0's. }

{$APPTYPE CONSOLE}

type
  TProc = reference to procedure;

var
  I: Integer; P: PInteger; Q: TProc;

procedure Outer;
begin
  Q := procedure
    begin
      New;
      try
        I := 1;
      finally
      end;
      I := 'a';
    end;
  I := 'b';
end;
procedure Next; begin I := 'c'; end;

begin
  I := 'd';
end.
