program BareProcedureNextStatementRead;

{ The statement after a System procedure named without its parentheses, as dcc64 37.0 reads it (TO-DO-PAS "Native
  Pascal: H2243 Before the Next Statement's Error, as dcc64", its probes), each on dcc64's line: after a procedure that
  wants nothing at an end (Dispose, Include, Exclude, FreeMem, Initialize, Finalize) read as a statement, an assignment's
  E2010 and E2064, an undeclared target's E2003, a value's E2014, a block and an if statement bound with no error at
  their start; after New a block "Identifier expected but 'BEGIN' found". In routines and the main block. Written for
  these checks. }

{$APPTYPE CONSOLE}

var
  I: Integer;
  S: string;

procedure DisposeThen;
begin
  Dispose;
  I := 'b';
end;

procedure IncludeThen;
begin
  Include;
  I := 'c';
end;

procedure ExcludeThen;
begin
  Exclude;
  I := 'd';
end;

procedure FreeMemThen;
begin
  FreeMem;
  I := 'e';
end;

procedure FunctionAssigned;
begin
  Initialize;
  Random := 3;
end;

procedure ConstantAssigned;
begin
  Finalize;
  MaxInt := 4;
end;

procedure UndeclaredAssigned;
begin
  Initialize;
  Missing := 'f';
end;

procedure ValueStatement;
begin
  Initialize;
  I;
end;

procedure IncludeValueStatement;
begin
  Include;
  I;
end;

procedure BlockAfter;
begin
  Initialize;
  begin
    I := 'g';
  end;
end;

procedure IncludeBlockAfter;
begin
  Include;
  begin
    I := 'h';
  end;
end;

procedure IfAfter;
begin
  Initialize;
  if I = 'i' then
    I := 'j';
end;

procedure NewBlockAfter;
begin
  New;
  begin
    I := 'k';
  end;
end;

begin
  Include;
  I := 'n';
  FreeMem; I := 'o';
end.
