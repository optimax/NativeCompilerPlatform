program ImplementationsAfterTypeSectionInUnit;

{$APPTYPE CONSOLE}

// A unit's classes' missing implementations of the interfaces they list, as dcc64 37.0 reports them: E2291 at the end of
// each type section, of the interface's and of the implementation's, before the errors of the declarations after it.

uses
  ImplementationsAfterTypeSectionUnit;

begin
end.
