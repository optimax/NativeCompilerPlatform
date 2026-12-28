program InlineOpenArrays;

{ inline on a routine with an open array parameter, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: E2439 and E2501
  for an Inline Routine With an Open Array Parameter or a Nested Routine's Call"): E2439 Inline function must not have
  open array argument, at a routine's inline, on a method's first line in its class; an array of T, value, const or var,
  and an array of const; a forward declaration's and a heading over several lines; an untyped parameter none, nor a
  routine without inline. The errors after it reported as before. }

type
  TObj = class
    function Sum(const A: array of Integer): Integer; inline;
    procedure Take(A: array of string); inline;
    procedure Spread(
      A: array of Integer;
      B: Integer); inline;
    procedure Plain(const A: array of Integer);
  end;

function Total(const A: array of Integer): Integer; inline;
begin
  Result := Length(A);
end;

function Count(A: array of const): Integer; inline;
begin
  Result := Length(A);
end;

procedure Show(var A: array of Byte); inline;
begin
  A[0] := 1;
end;

function Untyped(const A): Integer; inline;
begin
  Result := 0;
end;

function Across(
  N: Integer;
  const A: array of Integer
  ): Integer;
  inline;
begin
  Result := N + Length(A);
end;

procedure Ahead(A: array of Byte); forward; inline;

procedure Ahead(A: array of Byte);
begin
end;

function NotInline(const A: array of Integer): Integer;
begin
  Result := Length(A) + Missing;
end;

function TObj.Sum(const A: array of Integer): Integer;
begin
  Result := Length(A);
end;

procedure TObj.Take(A: array of string);
begin
end;

procedure TObj.Spread(A: array of Integer; B: Integer);
begin
end;

procedure TObj.Plain(const A: array of Integer);
begin
end;

var
  B: array[0..2] of Byte;
begin
  Writeln(Total([1, 2, 3]), Count([1, 'a']), Untyped(B), Across(1, [2]));
  Show(B);
  Ahead(B);
end.
