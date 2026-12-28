program AnonymousRecordMethods;

{$APPTYPE CONSOLE}

// Methods in a variable's record type of no name, as dcc64 37.0 reports them: E2433 for each, E2169 for a field
// after them, a qualified one's E2003 for its type, E2065 at the end.

var
  V: record
    procedure A;
    procedure B;
    X: Integer;
    procedure C;
    procedure TR.D;
  end;
  W: record
    procedure A;
    procedure TR.D;
  end;
  Z: Integer;
begin
  Z := 'z';
end.
