program NewBeforeStatement;

{ New's one argument before a semicolon, its parenthesis missing, which dcc64 37.0 takes for the comma before the
  constructor's name (TO-DO-PAS "Native Pascal: New(P; and WriteLn(X; Read as dcc64 Reads Them", its probes): E2035 at
  the semicolon after a pointer, E2008 after a value that is no pointer or of no type, nothing more after an argument in
  error; then E2467 at the next statement's name (E2601 where the pointer points to a record type that has no member of
  that name), "Identifier expected" at a word there; the statement then read as one, its errors within 10 columns of
  that error left out. A member's name there is read as New's second argument (E2079 for no constructor), "')'
  expected" where it ends. New's second argument at begin, if or end is "Identifier expected", the statements read on
  from it. Dispose(P; is "')' expected" alone. Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

type
  PInt = ^Integer;
  TRec = record X: Integer; constructor Create(A: Integer); end;
  PRec = ^TRec;

constructor TRec.Create(A: Integer);
begin
end;

var
  I: Integer; P: PInt; Q: PRec; PP: Pointer;

procedure NewPointer;
begin
  New(P;
  I := 'a';
  I := 'b';
end;

procedure NewPointerFar;
begin
  New(P              ;
  I              := 'a';
  I := 'b';
end;

procedure NewInteger;
begin
  New(I              ;
  J := 'a';
  I := 'b';
end;

procedure NewRecordPointer;
begin
  New(Q;
  I              := 'a';
  I := 'b';
end;

procedure NewTry;
begin
  New(
  try I := 2; finally end;
  I := 'b';
end;

procedure NewUndeclared;
begin
  New(Gone;
  I := 'a';
  I := 'b';
end;

procedure NewBeforeEnd;
begin
  I := 'a';
  New(P;
end;

procedure NewBeforeBegin;
begin
  New(P;
  begin I              := 'a'; end;
  I := 'b';
end;

procedure NewBeforeIf;
begin
  New(P;
  if I = 0 then I              := 'a';
  I := 'b';
end;

procedure NewField;
begin
  New(Q;
  X              := 'a';
  I := 'b';
end;

procedure NewConstructor;
begin
  New(Q;
  Create(1);
  I := 'b';
end;

procedure NewUntyped;
begin
  New(PP;
  WriteLn              ('a' + 1);
  I := 'b';
end;

procedure DisposePointer;
begin
  Dispose(P;
  I              := 'a';
  I := 'b';
end;

procedure NewSecondBegin;
begin
  New(P, begin
  I := 'a';
  end;
  I := 'b';
end;

procedure NewSecondIf;
begin
  New(Q, if I = 0 then I              := 'a';
  I := 'b';
end;

procedure NewSecondEnd;
begin
  New(P,
end;

begin
  I := 'z';
end.
