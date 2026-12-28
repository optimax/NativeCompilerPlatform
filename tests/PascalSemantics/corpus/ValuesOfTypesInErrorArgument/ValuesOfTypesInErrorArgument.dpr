program ValuesOfTypesInErrorArgument;

{ A variable of a type reported undeclared whose member is read in a call's argument: dcc64 37.0's E2029 for what it
  wants after the argument, as after a name no scope declares (TO-DO-PAS "Native Pascal: A Redeclaration After E2004, as
  dcc64"), and the statements it reads on to. Written for these checks. }

var
  R: Gone;
  I: Integer;

begin
  I := 'a';
  WriteLn(R.X);
  I := 'b';
end.
