program ShortImplementationTwice;

{$APPTYPE CONSOLE}

// A method declared a function implemented by a procedure's short heading more than once, and one declared a procedure
// implemented by a function's, as dcc64 37.0 reports them (TO-DO-PAS "Native Pascal: What Section 16, Items 38 and 50 List
// After an Error, Further, as dcc64", its probes): each E2037, implementing nothing, the declaration E2065; each body after
// the first bound in the first's scope, a function's Result E2004 at the token after its heading, a local of a name an
// earlier body declared E2004 at its name; a forward routine's second body E2004 for its name. dcc64's lines. Written for
// these checks.

type
  TC = class
    function B: Integer;
    procedure D;
    function E: Integer;
  end;

var
  J: Integer;

procedure TC.B;
begin
  J := 1;
end;

procedure TC.B;
begin
  J := 2;
end;

procedure TC.B;
begin
  J := 3;
end;

function TC.D: Integer;
begin
  Result := 1;
end;

function TC.D: Integer;
begin
  Result := 2;
end;

procedure TC.E;
var
  K: Integer;
begin
  J := 1;
end;

procedure TC.E;
var
  K: Integer;
begin
  Result := 5;
end;

function F: Integer; forward;

procedure F;
begin
end;

procedure F;
begin
end;

procedure Q102; begin
  J := 'b';
end;

begin
end.
