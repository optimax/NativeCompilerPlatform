program BareSystemProcedureArguments;

{ The statement after a System procedure named without its parentheses and a semicolon, read as its arguments as dcc64
  37.0 reads it (TO-DO-PAS "Native Pascal: The Statement After a Bare System Procedure Read as Its Arguments"): an
  expression statement's expression or an assignment's target, its own errors reported, the statement bound no more;
  for a procedure of two arguments or more a value that is no variable E2008 at the token after it, then "')' expected"
  there, through the flood control; a compound statement "Expression expected but 'BEGIN' found", then bound. In
  routines, a method and the main block. Written for these checks. }

{$APPTYPE CONSOLE}

type
  TObj = class
    F: string;
    procedure M;
  end;

var
  S: string;
  I: Integer;

procedure Two(A, Z: Integer);
begin
end;

procedure TObj.M;
begin
  SetLength;
  F := 'a';
  I := 'b';
end;

procedure CallAsArgument;
begin
  SetLength; Writeln(1);
  I := 1;
end;

procedure TargetAsArgument;
begin
  SetLength;
  I := 'a';
  I := 'b';
end;

procedure ConstantAsArgument;
begin
  SetLength;
  'abc';
  I := 'c';
end;

procedure OneArgument;
begin
  Inc;
  I
  := 2;
  I := 'd';
end;

procedure ProcedureAsArgument;
begin
  Inc;
  Two(1, 2);
  I := 'e';
end;

procedure UndeclaredAsArgument;
begin
  Inc;
  Missing := 1;
  I := 'f';
end;

procedure SameLine;
begin
  Inc;
  I := 2;           I := 'g';
end;

procedure BlockAfter;
begin
  SetLength;
  begin
    I := 'h';
  end;
  I := 'i';
end;

procedure SemicolonsOnly;
begin
  Insert; S := 'a';
  Include; I := 2;
  Str; I := 3;
end;

begin
  SetLength; I := 'x';
  I := 'y';
end.
