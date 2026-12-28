program ObjectMessageBeforeEndFields;

{$APPTYPE CONSOLE}

// An old-style object type's message method before the type's end without its semicolon (TO-DO-PAS "Native Pascal: A
// dispid's Value Before end and an Object's message Without Its Semicolon, as dcc64", its probes): dcc64 37.0 takes
// that end and its semicolon silently, the program's const and var sections read as the type's, the type ending at
// begin ("'END' expected but 'BEGIN' found"), Z then undeclared in the program's block. dcc64's lines. Written for
// these checks.

type
  TO1 = object
    procedure A(var M); message 5 + 1
  end;

const
  K = 1;
var
  Z: Integer;
begin
  Z := K;
end.
