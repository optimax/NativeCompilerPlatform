program SyntaxErrorAfterFatal;

{ A fatal error ends the compilation, as in dcc64 37.0 (TO-DO-PAS "Native Pascal: Binding Errors After a Syntax Error in
  the Same Routine"): the syntax errors after it, and the binding's errors, are not reported. }

{$APPTYPE CONSOLE}

uses
  NotThereAtAll;

var
  I: Integer;
begin
  I := (1 + ;
  I := Missing;
end.
