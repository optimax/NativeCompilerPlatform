program ValuesOfTypesInError;

{ A value of a type in error (a variable's, a parameter's, a local's, a function's result, of a type reported undeclared
  or refused after E2004) whose member is read: dcc64 37.0 ends the statement at the dot (E2066), or reports the word it
  wants after a statement's header (E2029: for's TO), as after a name no scope declares (TO-DO-PAS "Native Pascal: A
  Redeclaration After E2004, as dcc64"); the value itself assigned, indexed or given is silent. A method
  implemented after its class's name was reported undeclared is bound as a routine outside types: the class's field and
  Self are undeclared there. Written for these checks. }

const
  K1 = LostT;
  K2 = LostC;

type
  LostT = record
    X: Integer;
  end;

  LostC = class
    F: Integer;
    procedure M;
  end;

procedure LostC.M;
var
  L: Integer;
begin
  F := 'a';
  L := 'b';
  Self := nil;
end;

procedure P(A: Gone);
begin
  A.X := 1;
  A := 'c';
end;

function Made: Gone;
begin
  Result.X := 1;
end;

procedure Q;
var
  L: Gone;
  I: Integer;
begin
  L.X := 1;
  I := 'd';
end;

var
  R: Gone;
  RT: LostT;
  I: Integer;

begin
  R := 1;
  R[1] := 2;
  I := R;
  R.X := 1;
  I := R.X + 1;
  R.X;
  RT.X := 1;
  Made.X := 1;
  for I := R.X to 2 do
    I := 'e';
  I := 'f';
end.
