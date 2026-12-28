program UndeclaredRightOperand;
{ A name no scope declares on the right of an operator, as dcc64 37.0 reads it: taken as an Integer there, E2015 where
  an Integer's would be (beside nil, an object, a pointer; in), and given to Assigned E2008; its E2003 once. The
  errors stand more than 10 columns after the name, so that dcc64's flood control leaves none out (TO-DO-PAS "Native
  Pascal: What dcc64 Reports After a Refused Atomic Call on an Object"). Written for these checks; the lines are dcc64
  37.0's. }
{$APPTYPE CONSOLE}

var
  O: TObject;
  B: Boolean;
  P: Pointer;
  I: Integer;

begin
  if nil = Foo              then
    WriteLn(1);
  B := Assigned(Foo              );
  if O = Foo              then
    WriteLn(2);
  if P <> Foo              then
    WriteLn(3);
  if 1 in Foo              then
    WriteLn(4);
  if I = Foo              then
    WriteLn(5);
end.
