program SyntaxErrorFloodControl;

{ dcc64 37.0's flood control over its syntax errors and its binding's (TO-DO-PAS "Native Pascal: Binding Errors After a
  Syntax Error in the Same Routine"): an error at most 10 columns after the last error it reported on its line is left
  out, a syntax error or the binding's (M1 11 columns after the syntax error, M2 10), one left out not counting (M5 9
  columns after M4, 16 after the syntax error); a second syntax error at the token of one is not (the corpus's
  FinalizationInRoutine). }

{$APPTYPE CONSOLE}

var
  I: Integer;
begin
  I := (1 + ;     I := M1;
  I := (1 + ;    I := M2;
  I := M3;     I := (1 + ;
  I := (1 + ; I := M4; I := M5;
  I := ; I := ;
  I := ;I:=;
  I := ;           I := ;
  I := M6 +;  I := M7;
end.
