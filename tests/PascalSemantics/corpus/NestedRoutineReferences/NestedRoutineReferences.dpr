program NestedRoutineReferences;

{ A nested routine given to a reference to type, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: E2555 for a Nested
  Routine Given to a reference to Type"): E2555 naming it at the end of the outermost routine around it, whether or not it
  uses what is around it, given in a routine nested in that one too, as an element of an open array's list, an argument
  or assigned; the first so, once, where no error has been reported then: a later one reports nothing. A global routine,
  a nested routine's address cast to the type and an anonymous method are the type's. }

{$APPTYPE CONSOLE}

type
  TR = reference to function: Integer;

procedure TakeR(const R: TR);
begin
end;

procedure TakeRs(const A: array of TR);
begin
end;

function G: Integer;
begin
  Result := 1;
end;

procedure Accepted;

  function L: Integer;
  begin
    Result := 1;
  end;

var
  R: TR;
begin
  R := G;
  TakeR(G);
  TakeR(TR(@L));
  TakeR(function: Integer begin Result := 2; end);
end;

procedure Outer;
var
  X: Integer;

  function L: Integer;

    function L4: Integer;
    begin
      Result := 4;
    end;

  begin
    TakeRs([L4]);
    Result := 0;
  end;

  function L5: Integer;
  begin
    Result := X;
  end;

begin
  X := 5;
  TakeR(L5);
  WriteLn(X);
end;

procedure Later;

  function L6: Integer;
  begin
    Result := 6;
  end;

var
  R: TR;
begin
  R := L6;
end;

begin
  Accepted;
  Outer;
  Later;
end.
