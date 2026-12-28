program MemberNamesBeforeClassMethod;

{$APPTYPE CONSOLE}

// A field's name without its colon after a record's method, before a class method, as dcc64 37.0 reads it: E2169
// for the field, the class method a class type of no name (E2058) taking the record's end, the implementations
// after it E2003, E2065 at the end.

type
  TR = record
    procedure A;
    X;
    class procedure C;
    procedure D;
  end;

procedure TR.A; begin end;
class procedure TR.C; begin end;
procedure TR.D; begin end;

var
  Z: Integer;
begin
  Z := Gone;
end.
