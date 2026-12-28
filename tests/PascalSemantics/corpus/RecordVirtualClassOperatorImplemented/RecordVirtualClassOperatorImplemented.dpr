program RecordVirtualClassOperatorImplemented;

{$APPTYPE CONSOLE}

// A class operator implemented after E2379 turned its declaration into fields' names (procedure A; virtual; then
// class operator Add), as dcc64 37.0 reports it: the record's name E2004 at the method's implementation, E2037 at the
// operator's.

type
  TR = record
    procedure A; virtual;
    class operator Add(X, Y: TR): TR;
  end;

procedure TR.A; begin end;
class operator TR.Add(X, Y: TR): TR; begin end;

var
  J: Integer;
begin
  J := 'a';
end.
