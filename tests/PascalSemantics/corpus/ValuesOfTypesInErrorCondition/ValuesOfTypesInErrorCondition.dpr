program ValuesOfTypesInErrorCondition;

{ A variable of a type reported undeclared whose member is read in if's condition: dcc64 37.0's E2029 for the THEN it
  wants after the condition, as after a name no scope declares (TO-DO-PAS "Native Pascal: A Redeclaration After E2004, as
  dcc64"), from which it skips to the end of file. Written for these checks. }

var
  R: Gone;
  I: Integer;

begin
  I := 'a';
  if R.X = 1 then
    I := 'b';
  I := 'c';
end.
