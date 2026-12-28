program NewBareNextStatementWords;

{ New named without its parentheses, then a statement that starts with a word, a literal or nil, as dcc64 37.0 reads
  them (TO-DO-PAS "Native Pascal: E2467 for New Followed by a Non-Pointer Value, as dcc64", its probes): "'(' expected" at the semicolon, then "Identifier expected" at the statement's first token,
  if, while, for, repeat, case, with, raise, a string, a number or nil; the statement then read as one, its errors
  after it reported by the rule for errors close together. Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

type
  TR = record X: Integer; end;
  PR = ^TR;

var
  I: Integer; S: string; P: PInteger; Q: Pointer; R: TR; PP: PR; O: TObject;

procedure OfIf; begin New;
  if I = 1 then I := 2;I:='a'; end;
procedure OfWhile; begin New;
  while I = 1 do I := 2;I:='a'; end;
procedure OfFor; begin New;
  for I := 1 to 2 do ;I:='a'; end;
procedure OfRepeat; begin New;
  repeat until True;I:='a'; end;
procedure OfCase; begin New;
  case I of 1: ; end;I:='a'; end;
procedure OfWith; begin New;
  with S do ;I:='a'; end;
procedure OfRaise; begin New;
  raise nil;I:='a'; end;
procedure OfLiteral; begin New;
  'abc'     ;I:='a'; end;
procedure OfNumber; begin New;
  1       ;I:='a'; end;
procedure OfNil; begin New;
  nil       ;I:='a'; end;

begin
  OfIf; OfWhile; OfFor; OfRepeat; OfCase; OfWith; OfRaise; OfLiteral; OfNumber; OfNil;
end.
