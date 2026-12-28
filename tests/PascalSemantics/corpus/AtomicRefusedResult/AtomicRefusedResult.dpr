program AtomicRefusedResult;
{ What follows an atomic call whose target is refused, as dcc64 37.0 reads it: the call a value it reads as a name no
  scope declares, E2015 beside nil, an object or a pointer on either side, E2008 given to Assigned, E2017
  dereferenced, E2066 at the name after a dot, the statements' part ended there, and E2029 for the then a condition's
  dot leaves out; nothing with a number, a string, an index, not or a minus, nor assigned. An integer target given nil
  or a pointer is E2010 naming the two types. The errors after the call's E2008 stand more than 10 columns after it,
  so that dcc64's flood control leaves none out (TO-DO-PAS "Native Pascal: What dcc64 Reports After a Refused Atomic
  Call on an Object"). Written for these checks; the lines are dcc64 37.0's. }
{$APPTYPE CONSOLE}

var
  O: TObject;
  C: TClass;
  Bo: Boolean;
  B: Boolean;
  I: Integer;
  N: NativeInt;
  S: string;
  P: Pointer;
  PI: PInteger;

begin
  if AtomicExchange(O, nil) =              nil then
    WriteLn(1);
  if AtomicExchange(C, nil) <>              nil then
    WriteLn(2);
  if nil = AtomicExchange(O, nil)              then
    WriteLn(3);
  if AtomicExchange(O, nil) =              O then
    WriteLn(4);
  if AtomicExchange(O, nil) =              P then
    WriteLn(5);
  I := AtomicExchange(O, nil) -              nil;
  if AtomicExchange(O, nil) =              5 then
    WriteLn(6);
  I := AtomicExchange(O, nil) +              1;
  if AtomicExchange(O, nil) =              'a' then
    WriteLn(7);
  S := AtomicExchange(O, nil)              ;
  B := Assigned(AtomicExchange(O, nil)              );
  I := AtomicExchange(O, nil)              ^;
  I := AtomicExchange(O, nil)              [0];
  B := not AtomicExchange(O, nil)              ;
  AtomicExchange(O, nil)              .Free;
  I := AtomicExchange(O, nil)              .Y + 1;
  if AtomicExchange(Bo, True) =              nil then
    WriteLn(8);
  if AtomicIncrement(O) = nil              then
    WriteLn(9);
  S := AtomicCmpExchange(O, nil, nil)              ;
  AtomicExchange(N, nil);
  AtomicExchange(I, P);
  AtomicExchange(N, PI);
  AtomicCmpExchange(N, nil, 0);
  if AtomicExchange(O, nil)              .Y then
    WriteLn(10);
end.
