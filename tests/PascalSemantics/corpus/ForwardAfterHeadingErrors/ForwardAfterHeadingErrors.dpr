program ForwardAfterHeadingErrors;

// E2023, E2067, E2070 and E2065 after a routine heading's syntax errors, its forward refused, as dcc64 37.0 reports
// them; each body bound as its routine's.

procedure P(X: Integer;) forward;
var
  I: Integer;
begin
  I := 'a';
end;

procedure Q(: Integer) forward;
var
  J: Integer;
begin
  J := 'b';
end;

function F(X: Integer) forward;
begin
  Result := 'c';
end;

procedure R(X Integer; Y) forward;
procedure S; forward;
begin
  S;
end;

begin
end.
