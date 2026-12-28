program ConditionalOfProcedures;

{ Conditional expressions whose values are both a procedure's name or both a procedure's call, and a literal read as a
  statement after an assignment's second :=, as dcc64 37.0 reports them: one procedure named twice E2008 at the false
  value wherever the expression stands, two procedures a pointer (E2010 'Integer' and 'Pointer'), two procedure calls a
  procedure's call (E2010 'Integer' and 'procedure, untyped pointer or untyped parameter'), a procedure beside a value
  E2010 naming 'Procedure'; I := if B then I else J := 2 E2064 at the second :=, then E2014 at the semicolon on the next
  line (TO-DO-PAS "Native Pascal: A Statement Word After a Bracket in Its Last Places, as dcc64"). Written for these
  checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I, J: Integer;
  S: string;
  B: Boolean;

procedure P;
begin
end;

procedure R;
begin
end;

procedure TakeI(X: Integer);
begin
end;

procedure Second;
begin
  I := if B then I else J := 2
  ;
  I := 's1';
end;

begin
  I := if B then P else P;
  I := 'x1';
  S := if B then P else P;
  I := 'x2';
  TakeI(if B then P else P);
  I := 'x3';
  WriteLn(if B then P else P);
  I := 'x4';
  if (if B then P else P) then;
  I := 'x5';
  I := if B then P else P                ;
  I := 'x6';
  I := if B then P else 1;
  I := 'x7';
  I := if B then 1 else P;
  I := 'x8';
  I := if B then P() else P();
  I := 'x9';
  I := if B then P else R;
  I := 'x10';
  I := if B then R else P;
  I := 'x11';
  S := if B then P() else R();
  I := 'x12';
end.
