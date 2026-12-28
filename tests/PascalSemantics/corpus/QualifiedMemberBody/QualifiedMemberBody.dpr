program QualifiedMemberBody;

{$APPTYPE CONSOLE}

{ A class's end missing before a method's implementation: its heading a member, E2003 for the class's name before the
  dot, its begin ending the class ("'END' expected but 'BEGIN' found"), its block the program's ("'.' expected"), and the
  method declared before it unsatisfied (E2065), as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: A Qualified Method
  Heading Among a Type's Members, as dcc64", its probes). dcc64's lines. Written for these checks. }

type
  TC = class
    procedure B;
  procedure TC.B;
  begin
    Gone1;
  end;

var
  Z: Integer;
begin
  Z := Gone;
end.
