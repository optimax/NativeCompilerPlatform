program NewBareTryInRepeat;

{ New named without its parentheses in a repeat's statements, then a statement that starts with try or inherited, as
  dcc64 37.0 reads them (TO-DO-PAS "Native Pascal: A Bare New Before a Statement Starting With a Parenthesis,
  inherited, try or goto, as dcc64", its probes): "Identifier expected" at the word, the repeat ended there, its until
  missing, the try read as its condition, bound as a statement, E2012 at the token after it, and the statements around
  read on from there, "'END' expected" at the until; an inherited read as the condition. Written for these checks; the
  lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

type
  TA = class procedure M; virtual; end;
  TB = class(TA) procedure M; override; end;

var
  I: Integer; P: PInteger;

procedure TA.M; begin end;
procedure TB.M;
begin
  repeat
    New;
    inherited;
    I := 'a';
  until True;
  I := 'b';
end;
procedure InRepeat;
begin
  repeat
    New;
    try
      I := 1;
      I :=         'x';
      Lost := 1;
    finally
    end;
  until True;
end;
procedure Apart;
begin
  repeat
    New;
    try
      I := 1;
    finally
    end   ;
    I := 2;
  until I = 2;
  I := 'y';
end;
procedure UntilAfterEnd;
begin
  repeat
    New;
    try
      I := 1;
    except
    end
  until True;
end;
procedure Next; begin I := 'c'; end;

begin
  I := 'd';
end.
