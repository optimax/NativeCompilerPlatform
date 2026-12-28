program NewBeforeStatementErrorCount;

{ The errors after New's one argument before a semicolon and Write's last that it does not write, as dcc64 37.0 counts
  them toward its limit (TO-DO-PAS "Native Pascal: New(P; and WriteLn(X; Read as dcc64 Reads Them", its probes): E2035
  two, E2008 three, E2467 and "Identifier expected" three, E2601 four, New's second argument's "Identifier expected" at
  begin three, E2054 with the parser's error it leaves out two. 27 counted before Tail, E2226 at its 74th line. Written
  for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

type
  PInt = ^Integer;
  TRec = record X: Integer; end;
  PRec = ^TRec;

var
  I: Integer; P: PInt; Q: PRec;

procedure NewPointer;
begin
  New(P;
  I := 1;
end;

procedure NewInteger;
begin
  New(I;
  I := 1;
end;

procedure NewRecord;
begin
  New(Q;
  I := 1;
end;

procedure NewBegin;
begin
  New(P;
  begin end;
end;

procedure NewComma;
begin
  New(P, begin end;
end;

procedure WritePointer;
begin
  WriteLn(P;
  I := 1;
end;

procedure Tail;
begin
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
end;

begin
end.
