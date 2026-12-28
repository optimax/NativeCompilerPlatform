program DirectivesAfterEnd;

{ The conditional directives after a source's final end., read as dcc64 37.0 reads them (TO-DO-PAS "Native Pascal:
  Compiler Directives After the Final end."): a conditional opened before end. ends after it; one there without its IF
  is E1030; an IF is evaluated, in a region left out too; other directives, and those in comments and strings, are not
  read; an IFDEF left open is E2280, the innermost first, the outermost fatal; W1011 after the first directive's errors. }

{$APPTYPE CONSOLE}

uses
  DirectivesAfterEndSpan, DirectivesAfterEndHidden;

begin
  WriteLn(SpanValue, HiddenValue);
end.
{$ENDIF}{$IFDEF NOPE}{$IF 1}{$ENDIF}{$ENDIF}
{$IFDEF X}
  {$IFDEF Y}
