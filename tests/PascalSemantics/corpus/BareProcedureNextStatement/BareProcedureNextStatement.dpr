program BareProcedureNextStatement;

{ Initialize and Finalize named without their parentheses, as dcc64 37.0 reads them (TO-DO-PAS "Native Pascal: H2243
  Before the Next Statement's Error, as dcc64", its probes), each on dcc64's line: their H2243 right after their own
  E2029, before the next statement's diagnostics, on lines in a row and on one line; the next statement read as a
  statement (an assignment's E2010, a value's E2008), a syntax error's and Assign's own errors after the hint. In routines
  and the main block. Written for these checks. }

{$APPTYPE CONSOLE}

var
  I: Integer;
  S: string;

procedure TwoInARow;
begin
  Initialize;
  Finalize;
end;

procedure ThreeInARow;
begin
  Finalize;
  Initialize;
  Finalize;
end;

procedure WithOthers;
begin
  Initialize;
  I := 1;
  Finalize;
  WriteLn(I);
end;

procedure SameLine;
begin
  Initialize; Finalize;
end;

procedure ThenError;
begin
  Initialize;
  I := 'a';
end;

procedure ThenSyntaxError;
begin
  Finalize;
  I := ;
end;

procedure ThenAssign;
begin
  Initialize;
  Assign;
end;

procedure FinalizeString;
begin
  Finalize;
  S := 1;
end;

procedure ThenValue;
begin
  Initialize;
  I := I + 'a';
end;

begin
  Initialize;
  I := 'l';
  Finalize; I := 'm';
end.
