program NestedForwards;

{$APPTYPE CONSOLE}

// Nested routines declared forward and never implemented, as dcc64 37.0 reports them (TO-DO-PAS "Native Pascal: E2065 for
// a Nested forward Routine Where dcc64 Reports It"): E2065 at the end of the routine that declares them, after its body's
// diagnostics and before those of the declarations after it, in a routine, a nested one, a method's implementation and
// beside a local class's method, on the line of the forward directive; one implemented later in its routine none. The
// program's own forward routine at its end. dcc64's lines. Written for these checks.

type
  TC = class
    procedure M;
  end;

procedure Outer;
  procedure Inner(X: Integer); forward;
  procedure Inner2;
    forward;
  procedure Done; forward;
  procedure Done; begin end;
var
  I: Integer;
begin
  I := 'a';
  Done;
end;

procedure Never; forward;

procedure Outer2;
  procedure Deeper;
    procedure Deepest; forward;
  begin
  end;
  procedure Lost(X: Integer); forward;
  procedure Lost(X: string); overload; begin end;
begin
  Lost('a');
end;

procedure TC.M;
  procedure InMethod; forward;
var
  J: Integer;
begin
  J := 'b';
end;

procedure WithLocalClass;
type
  TLocal = class
    procedure Local;
  end;
  procedure Nested; forward;
begin
end;

function Later: Integer;
var
  K: Integer;
begin
  K := 'c';
  Result := K;
end;

begin
end.
