program StatementWordAfterStatement;

{ A try or an inherited right after a statement whose semicolon is missing, as dcc64 37.0 reads it (TO-DO-PAS "Native
  Pascal: Statement Words After a Statement Missing Its Semicolon, as dcc64", its probes): "'END' expected" at the word,
  in a compound statement within the routine's block too, which ends the routine's statements there; the routine's
  semicolon "';' expected" there, the tokens from the word skipped up to an end, which ends the program's block, "'.'
  expected" after it, and the program's rest read once more: its routines and block bound, W1011 after the end a second
  such word skips to, the text after it ignored. Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

type
  TBase = class
    procedure M; virtual;
  end;
  TDerived = class(TBase)
    procedure M; override;
  end;

var
  I: Integer;

procedure TBase.M;
begin
end;

procedure TDerived.M;
begin
  I := 1
  inherited M;
  I := 'b';
end;

procedure Later;
begin
  I := 'c';
end;

procedure TryInCompound;
begin
  begin
    I := 1
    try I := 2; finally end;
    I := 'd';
  end;
  I := 'e';
end;

procedure Last;
begin
  I := 'f';
end;

begin
  I := 'g';
end.
