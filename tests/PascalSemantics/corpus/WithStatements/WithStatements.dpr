program WithStatements;
{ with statements (TO-DO-PAS "Native Pascal: Symbols, Scopes and Units"): a record's fields found before the globals, a
  name neither declares (E2003), an object of no record or class type (E2018), and an object the binder cannot bind,
  after which nothing in the statement is reported. Written for these checks. }

type
  TPoint = record
    X, Y: Integer;
  end;

var
  P: TPoint;
  N: Integer;
  X: Integer;

begin
  with P do
  begin
    X := 1;
    Y := 2;
    Z := 3;
  end;
  with N do
    X := 4;
  with Unknown do
    Anything := 5;
end.
