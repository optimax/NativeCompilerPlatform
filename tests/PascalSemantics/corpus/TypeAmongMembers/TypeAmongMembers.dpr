program TypeAmongMembers;

{$APPTYPE CONSOLE}

// An object's, a record's and a class's end missing before the next type, as dcc64 37.0 reads it: the type's name
// a field's, "',' or ':' expected but '=' found", the type after it the field's, the declarations after it
// members.

type
  TO1 = object
    I: Integer;
  TS = record
    J: Integer;
  end;
  TR = record
    I: Integer;
  TT = class
    J: Integer;
  end;

var
  Z: Integer;
begin
  Z := Gone;
end.
