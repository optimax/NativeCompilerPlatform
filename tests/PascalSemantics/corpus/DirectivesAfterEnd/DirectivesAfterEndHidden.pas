unit DirectivesAfterEndHidden;

{ Directives after the final end. that are not read: those in comments and strings, and those that are no conditional
  directive; W1011 at the first word. }

interface

const
  HiddenValue = 2;

implementation

end.
// {$IFDEF A}
'{$IFDEF B}' { {$IFDEF C} } (* {$IFDEF D} *)
{$I DirectivesAfterEndMissing.inc}{$MESSAGE ERROR 'not read'}{$R Missing.res}
