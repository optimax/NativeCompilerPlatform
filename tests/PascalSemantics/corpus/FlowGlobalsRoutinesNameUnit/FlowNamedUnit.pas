unit FlowNamedUnit;

interface

implementation

var
  G: ^Integer;
  N: Integer;
  J: Integer;
  H: Integer;

procedure P;
begin
  WriteLn(G^);
end;

initialization
  G := nil;
  G := @N;
  J := 1;
  J := 2;
  H := 1;
  H := 2;
  WriteLn(H);
  P;
finalization
  WriteLn(J);
end.
