program RecordVirtualClassOperatorInUnit;

{$APPTYPE CONSOLE}

// A class operator after a record's dynamic method in a used unit, as dcc64 37.0 reads it there as in a
// program: E2379, its words fields' names, the method after it E2070 and E2003; then F2063.

uses
  RecordVirtualClassOperatorU;

begin
end.
