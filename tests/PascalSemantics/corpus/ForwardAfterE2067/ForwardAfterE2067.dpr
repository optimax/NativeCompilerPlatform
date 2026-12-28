program ForwardAfterE2067;
{ A forward routine whose parameter has no type and whose heading's semicolon is left out before forward, as dcc64 37.0
  reads it (TO-DO-PAS "Native Pascal: A forward Routine's E2067 and the Declarations dcc64 Reads as Its Body"): E2067,
  and forward's E2070 left out by dcc64's rule for errors close together; forward is not applied, so that the
  declarations after it are the routine's body, the program's block among them, its dot then "';' expected" and the end
  of file "Declaration expected". With the semicolon, procedure P(X); forward; is declared forward, as before. }
{$APPTYPE CONSOLE}

procedure Declared(X); forward;

procedure Declared(X);
begin
end;

procedure P(X) forward;

var
  I: Integer;

begin
  I := 1;
  WriteLn(I);
end.
