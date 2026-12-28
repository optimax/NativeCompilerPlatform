program NewBareTryInherited;

{ New named without its parentheses, then a statement that starts with inherited or try, as dcc64 37.0 reads them
  (TO-DO-PAS "Native Pascal: A Bare New Before a Statement Starting With a Parenthesis, inherited, try or goto, as
  dcc64", its probes): "'(' expected" at the semicolon, "Identifier expected" at the word, which ends the statements
  around as asm does: the routine's semicolon "';' expected" there, the tokens from the word skipped up to an end, which
  ends the program's block, "'.' expected" after it, and the program's rest read once more: its routines and block
  bound, a second such statement there W1011 after the end it skips to, the text after it ignored. Written for these
  checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

type
  TA = class procedure M; virtual; procedure N(X: Integer); virtual; end;
  TB = class(TA) procedure M; override; procedure N(X: Integer); override; end;

var
  I: Integer; P: PInteger;

procedure TA.M; begin end;
procedure TA.N(X: Integer); begin end;
procedure TB.M;
begin
  begin
    New;
    inherited;            I:='a';
    I := 'b';
    Lost := 1;
  end;
  I := 'c';
end;
procedure Next; begin I := 'd'; end;
procedure TB.N(X: Integer);
begin
  New;
  try
    I := 1;
  finally
  end;
  I := 'e';
end;
procedure Last; begin I := 'f'; end;

begin
  I := 'g';
end.
