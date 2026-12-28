program ClassSpecialSelf;

{$APPTYPE CONSOLE}

{ Self in a class constructor's or a class destructor's body, a class's or a record's: a name no scope declares, as dcc64
  37.0 takes it (TO-DO-PAS "Native Pascal: Self in a Class Constructor or Destructor, E2003 as dcc64", its probes): E2003
  'Self' where it is first named in the body, the dot after it then ending the statement (E2066, and E2029 in a call's
  arguments); the class's members named bare, a class method called, as before; Self in a class method declared. dcc64's
  lines. Written for these checks. }

type
  TC = class
    class var V: Integer;
    class constructor Create;
    class destructor Destroy;
    class procedure M;
  end;
  TD = class
    class var W: Integer;
    class constructor Create;
  end;
  TR = record
    class var X: Integer;
    class constructor Create;
    class destructor Destroy;
  end;

class constructor TC.Create;
begin
  Self.V := 1;
  V := Self.V;
  WriteLn(Self.ClassName);
  WriteLn(ClassName);
  M;
end;

class destructor TC.Destroy;
var
  C: TClass;
begin
  C := Self;
  WriteLn(V, C <> nil);
end;

class procedure TC.M;
begin
  WriteLn(Self.ClassName, Self.V);
end;

class constructor TD.Create;
var
  I: Integer;
begin
  I := Self.W + 1;
  W := I;
end;

class constructor TR.Create;
begin
  Self.X := 1;
  X := 2;
end;

class destructor TR.Destroy;
begin
  X := Self.X;
end;

begin
  TC.M;
end.
