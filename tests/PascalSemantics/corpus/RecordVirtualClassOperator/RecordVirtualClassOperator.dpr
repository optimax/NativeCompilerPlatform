program RecordVirtualClassOperator;

{$APPTYPE CONSOLE}

// A class operator after a record's dynamic method, as dcc64 37.0 reads it after E2379: its words fields' names
// ("',' or ':' expected", "';' expected"), the method after it E2070 and E2003 at its implementation, a later
// type read on ("'..' expected").

type
  TR = record
    procedure A; dynamic;
    class operator Implicit(X: Integer): TR;
    procedure B;
  end;

procedure TR.A; begin end;
procedure TR.B; begin end;

var
  Z: Integer;
begin
  Z := Gone;
end.
