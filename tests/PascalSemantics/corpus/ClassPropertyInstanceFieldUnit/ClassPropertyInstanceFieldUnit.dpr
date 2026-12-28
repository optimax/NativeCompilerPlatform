program ClassPropertyInstanceFieldUnit;

{ A unit's class property whose reader and writer are an instance field (E2355 at its declaration), used where no object
  is, in the unit's class method and through its type in the unit's routine: E2124 naming the field, as in a program
  (TO-DO-PAS "Native Pascal: E2124 for a Class Property Whose Reader Is an Instance Field"; the corpus's
  ClassPropertyInstanceField); then F2063 at the unit's name. dcc64 37.0's lines. Written for these checks. }

{$APPTYPE CONSOLE}

uses
  ClassPropertyInstanceFieldUnitU;

begin
end.
