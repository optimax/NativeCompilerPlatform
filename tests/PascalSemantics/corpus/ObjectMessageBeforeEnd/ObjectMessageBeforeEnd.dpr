program ObjectMessageBeforeEnd;

{$APPTYPE CONSOLE}

// An old-style object type's message method before the type's end without its semicolon (TO-DO-PAS "Native Pascal: A
// dispid's Value Before end and an Object's message Without Its Semicolon, as dcc64", its probes): dcc64 37.0 takes
// that end and its semicolon silently and reads on in the type's members, the routine after it a method (E2065 'TO1.X'
// at the end), the type ending at begin ("'END' expected but 'BEGIN' found"), which begins the program's block, "'.'
// expected" after its end, the rest read after it. dcc64's lines. Written for these checks.

type
  TO1 = object
    procedure A(var M); message 5
  end;
procedure X;
begin
end;

var
  Z: Integer;
begin
  Z := Gone;
end.
