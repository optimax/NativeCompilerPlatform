program UndeclaredMethodBody;

{$APPTYPE CONSOLE}

// A method's implementation that no member's name declares (E2003 at its name), its body bound as a procedure's of no
// parameters, without Self, Result or the type's members, as dcc64 37.0 binds it (TO-DO-PAS "Native Pascal: W1002 for
// external's index and delayed, H2219 for Private Members, and {$WARN HIDDEN_VIRTUAL} Where dcc64 Takes It"): E2003 for
// Result, a parameter, a field, Self and the method's name, each once, E2025 for Exit's value; a nested function's Result
// its own. One whose declaration differs (E2037) is bound as the declaration's. dcc64's lines. Written for these checks.

type
  TC = class
    FX: Integer;
    procedure P;
    procedure P2;
  end;

  TR = record
  end;

function TC.F: Integer;
begin
  Result := 1;
end;

function TC.G: Integer;
var
  X: Integer;
begin
  X := Result;
  Result := X;
  Exit(3);
end;

function TC.P: Integer;
begin
  Result := 2;
end;

function TR.H(A: Integer): string;
begin
  Result := 'a';
  H := 'b';
end;

class function TC.K: Integer;
begin
  Result := 1;
  Y := 2;
end;

function TC.F2(A: Integer): Integer;
begin
  A := A + 1;
  FX := A;
  Self.FX := 2;
  F2 := 3;
  Exit;
end;

function TC.G2: Integer;
begin
  Result.X := 1;
end;

function TC.G3: string;
begin
  Exit('a');
  Result := 'b';
end;

procedure TC.Q;
begin
  Result := 1;
  Exit(2);
end;

constructor TC.Make;
begin
  Result := nil;
end;

function TC.G4: Integer;

  function Inner: Integer;
  begin
    Result := 1;
  end;

begin
  Inner;
end;

procedure TC.P2;
begin
end;

begin
end.
