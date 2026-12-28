program FinalDotMissing;

{$APPTYPE CONSOLE}

// E2065 where the program's final dot is missing and the parser skips what follows, as dcc64 37.0 reports it: for a
// forward routine nothing implements, none for one implemented after the main block's end.

procedure Fwd; forward;
procedure Later; forward;
function Twice(X: Integer): Integer; forward;

var
  R: Integer;

begin
  R := 'a';
  WriteLn(Twice(R));
end

procedure Later;
begin
end;

function Twice(X: Integer): Integer;
begin
  Result := X * 2;
end;

begin
  Later;
end.
