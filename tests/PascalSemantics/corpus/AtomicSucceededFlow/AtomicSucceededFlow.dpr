program AtomicSucceededFlow;
{ AtomicCmpExchange's fourth argument followed no further by the data flow, as dcc64 37.0 follows it (TO-DO-PAS "Native
  Pascal: AtomicCmpExchange of a Type Parameter and of 8- and 16-bit Integers"): a value given before it not hinted of
  (H2077), a variable it is given and that is read after it, in the call's statement too, or never read, not warned of
  (W1036). }

{$APPTYPE CONSOLE}

procedure GivenBefore;
var
  I: Integer;
  Ok: Boolean;
begin
  I := 5;
  Ok := True;
  AtomicCmpExchange(I, 9, 6, Ok);
  WriteLn(I, Ok);
end;

procedure NeverRead;
var
  I: Integer;
  Ok: Boolean;
begin
  I := 5;
  AtomicCmpExchange(I, 9, 6, Ok);
  WriteLn(I);
end;

procedure ReadAfter;
var
  I: Integer;
  Ok: Boolean;
begin
  I := 5;
  if AtomicCmpExchange(I, 9, 6, Ok) = 5 then
    WriteLn(Ok);
end;

procedure ReadInStatement;
var
  I: Integer;
  Ok: Boolean;
begin
  I := 5;
  WriteLn(AtomicCmpExchange(I, 9, 6, Ok), Ok);
end;

begin
  GivenBefore;
  NeverRead;
  ReadAfter;
  ReadInStatement;
end.
