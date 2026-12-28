program SetConstantForInAfterError;

{ A for-in loop over a set constant that holds no element after its own error, and after an error in its routine, as
  dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: A Set Constant Without a Declared Type, as dcc64", its probes): a list
  whose element is refused ([1.5]) holds none, a join with it holds the other's ([] + [1.5] none, [1] + [1.5] 1), an
  intersection of sets of other element types is computed all the same ([1] * ['a'] none): H2135 at each loop over one
  that holds none, whatever errors came before, and no H2164 after them. Written for these checks; the lines are dcc64
  37.0's. }

{$APPTYPE CONSOLE}

const
  SR = [1.5];
  SA = [] + [1.5];
  SB = [1] * ['a'];
  SC = [1] + [1.5];

procedure P;
var
  I: Integer;
begin
  for I in SR do
    WriteLn(I);
  for I in SA do
    WriteLn(I);
  for I in SB do
    WriteLn(I);
  for I in SC do
    WriteLn(I);
end;

procedure Q;
var
  J, K: Integer;
begin
  J := 'x';
  for J in SR do
    WriteLn(J);
end;

begin
  P;
  Q;
end.
