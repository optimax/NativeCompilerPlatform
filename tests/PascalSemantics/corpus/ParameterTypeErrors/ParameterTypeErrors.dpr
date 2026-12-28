program ParameterTypeErrors;

{$APPTYPE CONSOLE}

// A parameter's or a function's type that is no type name, as dcc64 37.0 reads on after it: "Identifier expected"
// at the token, "'OF' expected" at a bounded array's bracket, the rest of the parameter skipped to its ';' or ')', the
// parameters after it and the body bound.

procedure P1(const X: set of Byte);
begin
end;

function F1(X: Integer): ;
begin
end;

procedure P2(X: -1..2;
  Y: Integer);
begin
  Y := 'q';
end;

procedure P3(X: packed array of Byte);
begin
end;

procedure P4(X: procedure);
begin
end;

procedure P5(X: 5);
begin
end;

procedure P6(X: ; Y: Integer);
begin
  Y := 'q';
end;

procedure P7(X: 'a'..'z';
  Y: Integer);
begin
  Y := 'q';
end;

procedure P8(X: array[0..1] of Byte);
begin
end;

function F2: set of Byte;
begin
end;

procedure P9(X: string[5]);
begin
end;

function F3: 1..2;
begin
  Result := 'q';
end;

procedure P10(X: (A, B));
begin
end;

procedure P11(X: 1..2);
begin
end;

var
  I: Integer;

begin
  I := 'a';
end.
