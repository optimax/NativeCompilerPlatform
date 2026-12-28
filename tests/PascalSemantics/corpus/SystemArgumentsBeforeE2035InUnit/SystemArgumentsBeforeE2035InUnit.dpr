program SystemArgumentsBeforeE2035InUnit;

{$APPTYPE CONSOLE}

// System routines given too few arguments in a used unit, as dcc64 37.0 checks them there as in a program: the
// arguments given checked before E2035 (Val(1), Insert('a', J), Include(J) of no set and the statements after it
// passed over), a semicolon taken as a comma before a statement that starts with a reserved word; then F2063.

uses
  SystemArgumentsBeforeE2035U;

begin
end.
