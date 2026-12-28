program TypeNamedAsFieldAfterRecord;

{$APPTYPE CONSOLE}

// A type declared after a record whose end is missing, read as the record's field (TBar = Integer), then named as a
// type in the next record's field, as dcc64 37.0 reports it: E2003 for the name.

type
  TR = record
    J: Integer;
  TBar = Integer;
  TFoo = record
    V: TBar;
  end;

var
  K: Integer;
begin
  K := 'a';
end.
