program FlowVarArguments;

{ H2077 with calls: a variable given to a var or an out parameter, or whose address is
  taken, followed no further; a call reads nothing of a routine's locals.
  (TO-DO-PAS "Native Pascal: H2077, H2164 and W1037 for Every Variable, as dcc64", its probes of dcc64 37.0.) }

{$APPTYPE CONSOLE}

uses SysUtils;

type
  TMeth = procedure of object;
  TFoo = class procedure M; end;
  TRec = record F: Integer; end;

procedure TFoo.M; begin end;
procedure ByVar(var X: Integer); begin X := 1; end;
procedure ByConst(const X: Integer); begin end;
procedure Foo; begin end;

procedure A1(X: Integer);
begin
  X := 5;
end;

function A2: Integer;
begin
  Result := 1;
  Result := 2;
end;

procedure A3(C: Boolean);
var X: Integer;
begin
  X := 1;
  if C then X := 2;
  WriteLn(X);
end;

procedure A4;
var X: Integer;
begin
  X := 1;
  X := 2;
  WriteLn(X);
end;

procedure A5;
var X: Integer;
begin
  X := 1;
  try
    X := 2;
    Foo;
  finally
    WriteLn(X);
  end;
end;

procedure A6;
var X: Integer;
begin
  X := 1;
  try
    X := 2;
    Foo;
  except
    WriteLn(X);
  end;
end;

procedure A7;
var X: Integer;
begin
  X := 1;
  ByVar(X);
end;

procedure A8(O: TFoo);
var M: TMeth;
begin
  M := O.M;
end;

procedure A9(C: Boolean);
var X: Integer;
begin
  X := 1;
  if C then Exit;
  X := 2;
  WriteLn(X);
end;

procedure A10;
var X: Integer;
begin
  X := 1;
  raise Exception.Create('x');
end;

procedure A11;
var X: Integer;
begin
  case 1 of
    1: X := 5;
  end;
end;

procedure A12(I: Integer);
var X: Integer;
begin
  case I of
    1: X := 5;
  end;
end;

procedure A13;
var X: Integer; R: TRec;
begin
  with R do X := 1;
  R.F := 2;
end;

procedure A14;
var X: Integer;
  procedure Inner; begin WriteLn(X); end;
begin
  X := 1;
  X := 2;
  Inner;
end;

var G: Integer;

procedure A15;
begin
  G := 5;
end;

procedure A16;
var X: Integer;
begin
  X := 1;
  ByConst(X);
end;

procedure A17(N: Integer);
var X, I: Integer;
begin
  X := 0;
  for I := 1 to N do X := X + I;
  WriteLn(X);
  X := 7;
end;

procedure A18(N: Integer);
var X: Integer;
begin
  X := 0;
  while X < N do X := X + 1;
end;

procedure A19(N: Integer);
var X: Integer;
begin
  X := 0;
  repeat
    X := X + 1;
  until N > 0;
end;

begin
  A15;
end.
