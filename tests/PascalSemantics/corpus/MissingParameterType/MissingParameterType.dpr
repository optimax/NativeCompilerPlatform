program MissingParameterType;

{ Value parameters without their type, as dcc64 37.0 reads them (TO-DO-PAS "Native Pascal: E2067 for a Value Parameter
  Without a Type"): E2067 at the token after the names where no colon follows them, each identifier after it another
  name, the other tokens skipped up to a colon, an equals sign, a semicolon or the list's end; one for two on a line up
  to 10 columns apart, as dcc64 leaves the second out; in a routine's, a method's, a procedural type's and a property's
  list. The binding goes on, its errors among them by line: P1(1) is too few for P1's two names. Written for these
  checks. }

{$APPTYPE CONSOLE}

type
  TProc1 = procedure(X Y);

  TFoo = class
    function GetP(I: Integer): Integer;
    procedure M(X Y);
    property P[I]: Integer read GetP;
  end;

procedure P1(X Y);
begin
end;

procedure P2(X, Y Integer);
begin
  Nope1 := 1;
end;

procedure P3(X);
begin
end;

procedure P4(X = 5);
begin
end;

procedure P5(X; Y);
begin
end;

procedure P6(X; Y: Integer; Z);
begin
end;

procedure P7(X Y: Integer; Z: Integer);
begin
end;

function F(X 5): Integer;
begin
  Result := 0;
end;

procedure P8(X
  Y);
begin
end;

function TFoo.GetP(I: Integer): Integer;
begin
  Result := I;
end;

procedure TFoo.M(X Y);
begin
end;

var
  Q: TProc1;

begin
  P1(1);
  Q := nil;
  Nope2 := 2;
end.
