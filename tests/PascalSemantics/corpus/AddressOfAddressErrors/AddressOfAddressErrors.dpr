program AddressOfAddressErrors;
{ @@ as dcc64 37.0 refuses it (TO-DO-PAS "Native Pascal: @@ of a Routine's Name, as dcc64"): of a routine's name (in a
  statement, in SizeOf, in a constant's value, as an argument), of a variable of no procedural type and of a method
  reference's variable E2036 "Variable required", each where dcc64 reads it, two on a line too. Written for these
  checks; dcc64 37.0's lines. }
{$APPTYPE CONSOLE}

type
  TR = reference to procedure;

function F0: Integer;
begin
  Result := 1;
end;

procedure P0;
begin
end;

const
  CSize = SizeOf(@@F0);

var
  P: Pointer;
  I: Integer;
  RP: TR;
  N: Integer;
begin
  I := 1;
  RP := nil;
  P := @@F0;
  P := @@P0;
  N := SizeOf(@@F0);
  P := @@I;
  P := @@RP;
  P := @@F0;          P := @@P0;
  if @@F0 <> nil then WriteLn(N);
  WriteLn(P = nil, Assigned(@@F0), CSize);
end.
