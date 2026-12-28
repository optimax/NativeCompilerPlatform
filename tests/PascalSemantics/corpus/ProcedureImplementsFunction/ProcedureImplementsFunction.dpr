program ProcedureImplementsFunction;

{$APPTYPE CONSOLE}

// A method or a forward routine declared a function and implemented as a procedure, or the other way round, as dcc64
// 37.0 reports it (TO-DO-PAS "Native Pascal: What Section 16, Items 38 and 50 Still List After an Error, as dcc64", its
// probes): E2037 at the implementation, a class's, a record's, a helper's and a class method's alike, and E2065 for the
// declaration left unimplemented; a forward routine implemented by the other kind after an overload of it E2267 and
// E2037, by the other kind with other parameters E2267 alone. dcc64's lines. Written for these checks.

type
  TC = class
    function B: Integer;
    procedure C;
    function D(X: Integer): Integer;
    function E: Integer;
    procedure G(X: Integer);
    class function H: Integer;
    function K: Integer; virtual; abstract;
  end;
  TR = record
    function B: Integer;
  end;
  TH = class helper for TObject
    function B: Integer;
  end;

function TC.B: Integer;
begin
  Result := 1;
end;

function TC.C: Integer;
begin
end;

procedure TC.D(X: Integer);
begin
end;

procedure TC.E;
begin
end;

function TC.G(X: Integer): Integer;
begin
end;

class procedure TC.H;
begin
end;

procedure TR.B;
begin
end;

procedure TH.B;
begin
end;

function F: Integer; forward;
procedure F(X: Integer); forward;
procedure F;
begin
end;

procedure P(X: Integer); forward;
function P: Integer;
begin
end;

function F3: Integer; forward;
procedure F3;
begin
  WriteLn(1);
end;

var
  J: Integer;

begin
  J := F3;
end.
