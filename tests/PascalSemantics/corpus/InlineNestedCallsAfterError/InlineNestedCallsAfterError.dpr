program InlineNestedCallsAfterError;

{ An inline routine's call of a routine nested in it after an error, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal:
  E2439 and E2501 for an Inline Routine With an Open Array Parameter or a Nested Routine's Call"): none, since dcc64
  compiles no routine's code after its first error, an error in the routine's own statements or E2439 before it; the
  other errors as before. A method's call too. }

type
  TObj = class
    function Twice(N: Integer): Integer; inline;
  end;

function Total(const A: array of Integer): Integer; inline;
begin
  Result := Length(A);
end;

function Outer(N: Integer): Integer; inline;
  function Inner(K: Integer): Integer;
  begin
    Result := K * 2;
  end;
begin
  Result := Inner(N) + Inner(N);
  Undeclared1 := 5;
end;

function TObj.Twice(N: Integer): Integer;
  function Inner(K: Integer): Integer;
  begin
    Result := K * 2;
  end;
begin
  Result := Inner(N);
end;

begin
  Undeclared2 := 1;
  Writeln(Total([1]), Outer(2));
end.
