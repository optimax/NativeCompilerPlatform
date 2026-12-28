program FlowAfterError;

{ Hints of the data flow before an error, none after one.
  (TO-DO-PAS "Native Pascal: H2077, H2164 and W1037 for Every Variable, as dcc64", its probes of dcc64 37.0.) }

{$APPTYPE CONSOLE}

procedure Before;
var
  A: Integer;
  B: Integer;
begin
  B := 1;
end;

procedure WithError;
var
  C: Integer;
  D: Integer;
  E: Integer;
begin
  D := 1;
  E := 'x';
end;

procedure After;
var
  F: Integer;
  G: Integer;
  H: Integer;
begin
  G := 1;
  WriteLn(H);
end;

var
  GU: Integer;

begin
  Before; WithError; After;
end.
