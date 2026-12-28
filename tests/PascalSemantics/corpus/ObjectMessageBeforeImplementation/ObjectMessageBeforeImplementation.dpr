program ObjectMessageBeforeImplementation;

{$APPTYPE CONSOLE}

{ An old-style object type's message 5 right before end without its semicolon, which takes that end and its semicolon,
  and the method's implementation after it, read as a member: E2003 for the type's name before the dot, the
  implementation's begin ending the type ("'END' expected but 'BEGIN' found"), its block the program's, as dcc64 37.0
  reads them (TO-DO-PAS "Native Pascal: A Qualified Method Heading Among a Type's Members, as dcc64", its probes). dcc64's
  lines. Written for these checks. }

type
  TO1 = object
    procedure A; message 5
  end;

procedure TO1.A;
begin
  Gone1;
end;

var
  Z: Integer;
begin
  Z := Gone;
end.
