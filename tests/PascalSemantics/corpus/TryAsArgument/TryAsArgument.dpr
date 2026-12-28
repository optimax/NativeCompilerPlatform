program TryAsArgument;

{ A try statement where an argument or a parenthesized value is wanted, which dcc64 37.0 reads as a value of no type, as
  a procedure's call: E2010 'procedure, untyped pointer or untyped parameter' for an Integer parameter or an assignment,
  E2008 for Abs, its statements bound (TO-DO-PAS "Native Pascal: A try Where a Statement or an Argument Is Wanted, and
  Lists in a Constant's Call, as dcc64", its probes). Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I: Integer;

procedure F(A: Integer);
begin
end;

procedure P1;
begin
  F(
  try
    I := 'a';
  finally
  end
  )
  ;
  I := 'b';
end;

procedure P2;
begin
  I := Abs(
  try
    I := 2;
  finally
    I := 'c';
  end
  )
  ;
  I := 'd';
end;

procedure P3;
begin
  I := (
  try
    I := 2;
  except
  end
  )
  ;
  I := 'e';
end;

procedure P4;
begin
  F(try I := 2; finally end);
  I := 'f';
end;

procedure P5;
begin
  WriteLn(1, try I := 2; finally end, 2);
  I := 'g';
end;

begin
end.
