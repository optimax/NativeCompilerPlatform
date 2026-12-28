program ForcedErrorsInUnit;

{$APPTYPE CONSOLE}

// The errors the binder forces for the parser in a used unit, as dcc64 37.0 reads it: a method's implementation of a class
// no scope declares, its body a routine's; a variable's or a field's type named past a first name no scope declares,
// "';' expected but '.' found" at the dot, the name after it the next declaration's, whose names read on: an identifier
// another name, a section's word "Type expected", a range its type.

uses
  ForcedErrorsInUnitU;

begin
  Q;
end.
