program RecordVirtualOtherDirective;

{$APPTYPE CONSOLE}

// A record's virtual or dynamic method with another directive after it, as dcc64 37.0 reads it after E2379: the
// directive's semicolon "',' or ':' expected", the class var or class property after it a class type of no name
// (E2058), the methods after it fields' names, their implementations E2003 and E2065.

type
  TR = record
    procedure A; virtual; stdcall;
    class var V: Integer;
    procedure D;
  end;
  TU = record
    procedure A; dynamic; cdecl;
    class property P: Integer read V;
  end;
  TW = record
    procedure A; dynamic; cdecl;
    class constructor Create;
  end;
  TX = record
    procedure A; dynamic; cdecl;
    class operator Add(A, B: TX): TX;
  end;

var
  Z: Integer;
begin
  Z := Gone;
end.
