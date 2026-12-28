program FlowUninitializedCalls;

{ W1036 beside calls, Inc and Dec, and a variable read by itself (X := X + 1).
  (TO-DO-PAS "Native Pascal: W1036 for a Variable That Might Not Have Been Initialized", its probes of dcc64 37.0.) }

{$APPTYPE CONSOLE}

uses SysUtils;

procedure ByVar(var X: Integer); begin X := 1; end;
procedure ByOut(out X: Integer); begin X := 1; end;
function F: Integer; begin Result := 1; end;

procedure B1;
var X: Integer;
begin
  X := X + 1;
  WriteLn(X);
end;

procedure B2;
var X, Y: Integer;
begin
  Y := X + 1;
  WriteLn(Y);
end;

procedure B3;
var X: Integer;
begin
  X := X * 2;
  WriteLn(X);
end;

procedure B4;
var X: Integer;
begin
  Inc(X);
  WriteLn(X);
end;

procedure B5;
var X: Integer;
begin
  X := Abs(X);
  WriteLn(X);
end;

procedure B6(N: Integer);
var X, I, M: Integer;
begin
  if X > 0 then WriteLn('a');
  for I := 1 to M do WriteLn(I);
end;

procedure B7;
var X: Integer;
  procedure Inner; begin WriteLn(X); end;
begin
  Inner;
end;

procedure B8;
var X: Integer; P: PInteger;
begin
  P := @X;
  WriteLn(X, P^);
end;

procedure B9;
var X: Integer;
begin
  try
    X := F;
  except
    X := 0;
  end;
  WriteLn(X);
end;

procedure B10;
var X: Integer;
begin
  try
    X := F;
  finally
    WriteLn('f');
  end;
  WriteLn(X);
end;

procedure B11(N: Integer);
var X: Integer;
begin
  case N of
    1: X := 1;
  else
    X := 2;
  end;
  WriteLn(X);
end;

procedure B12(N: Integer);
var X: Integer;
begin
  while X < N do X := N;
end;

procedure B13;
var X: Integer;
begin
  repeat
    X := 1;
  until X > 0;
end;

procedure B14(out X: Integer);
begin
  WriteLn(X);
end;

procedure B15(N: Integer);
var A, B: Integer;
begin
  A := N;
  if (A > 0) and (B > 0) then WriteLn('x');
end;

procedure B16;
var X: Integer;
begin
  try
    X := F;
  except
    on E: Exception do WriteLn(X);
  end;
end;

procedure B17(N: Integer);
var X: Integer;
begin
  X := X + N;
  WriteLn(X);
end;

procedure B18;
var X: Integer;
begin
  X := 1 + X;
  WriteLn(X);
end;

procedure B19;
var X: Integer;
begin
  X := X - 1;
  WriteLn(X);
end;

procedure B20;
var X: Integer;
begin
  Dec(X, 2);
  WriteLn(X);
end;

begin
  B1; B2; B3; B4; B5; B6(1); B7; B8; B9; B10; B11(1); B12(1); B13; B15(1); B16; B17(1); B18; B19; B20;
end.
