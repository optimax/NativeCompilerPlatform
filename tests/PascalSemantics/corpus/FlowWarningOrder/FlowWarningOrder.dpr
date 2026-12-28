program FlowWarningOrder;

{ The order of W1036: the variables most used first (in loops, outside branches),
  then by their declarations; H2077 and W1037 the last first before them.
  (TO-DO-PAS "Native Pascal: W1036 for a Variable That Might Not Have Been Initialized", its probes of dcc64 37.0.) }

{$APPTYPE CONSOLE}

procedure All(X: Integer);
var
  Unused1: Integer;
  Uninit1, Uninit2: Integer;
  Dead1, Dead2: Integer;
  Loop1: Integer;
  Unused2: Integer;
begin
  Dead1 := 1;
  WriteLn(Uninit1);
  for Loop1 := 1 to X do ;
  WriteLn(Loop1);
  Dead2 := 2;
  WriteLn(Uninit2);
end;

procedure Order(X: Integer);
var
  A, B, C, D: Integer;
begin
  WriteLn(D);
  WriteLn(C);
  WriteLn(B);
  WriteLn(A);
end;

procedure Order2(X: Integer);
var
  A, B, C, D: Integer;
begin
  WriteLn(B);
  if X > 0 then WriteLn(A);
  WriteLn(D);
  WriteLn(C);
end;

procedure Order3(X: Integer);
var
  A, B, C, D: Integer;
begin
  WriteLn(A + B + C + D);
end;

procedure Order4(X: Integer);
var
  A, B, C, D: Integer;
begin
  WriteLn(A);
  WriteLn(B);
  WriteLn(C);
  WriteLn(D);
end;

procedure Order5(X: Integer);
var
  A, B: Integer;
begin
  B := X;
  WriteLn(A, B);
end;

procedure Order6(X: Integer);
var
  A, B, C: Integer;
begin
  C := X;
  WriteLn(A, B, C);
end;

begin
  All(1); Order(1); Order2(1); Order3(1); Order4(1); Order5(1); Order6(1);
end.
