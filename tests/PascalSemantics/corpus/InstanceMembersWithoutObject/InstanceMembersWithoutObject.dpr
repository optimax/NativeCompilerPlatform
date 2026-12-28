program InstanceMembersWithoutObject;
{$APPTYPE CONSOLE}
// dcc64 37.0's E2124, E2233 and E2096 for a class's instance fields, properties and method values named where no
// object is: in a class method, a static one, a class constructor and a routine nested in one, through Self there,
// in a nested type's methods, and through the class or its class reference type (TO-DO-PAS "Native Pascal: E2124 and E2233 for Instance Members Where No Object Is",
// TO-DO-PAS "Native Pascal: E2096 and E2233 for Instance Fields and Properties Named Through Their Class").
type
  TMeth = procedure of object;
  TFoo = class
    X: Integer;
    FP: Integer;
    procedure M0;
    function F0: Integer;
    property P: Integer read FP write FP;
    class var CX: Integer;
    class procedure CM;
    class procedure CM2; static;
    class constructor Create;
    class function CP: Integer;
    class function CP2: Integer; static;
  type
    TInner = class
      procedure IM;
      class procedure ICM;
    end;
  end;
  TFooClass = class of TFoo;

procedure TakeMeth(M: TMeth); begin end;
procedure TakeInt(I: Integer); begin end;
procedure TakeVar(var I: Integer); begin end;

procedure TFoo.M0; begin end;
function TFoo.F0: Integer; begin Result := 0; end;
class function TFoo.CP: Integer; begin Result := 0; end;
class function TFoo.CP2: Integer; begin Result := 0; end;

class procedure TFoo.CM;
var
  I: Integer; M: TMeth; Pt: Pointer;
  procedure Nested;
  begin
    X := 2;
  end;
begin
  X := 1;
  I := X;
  Pt := @X;
  M := M0;
  TakeMeth(M0);
  Pt := @M0;
  if Assigned(@M0) then Writeln;
  I := P;
  P := 1;
  TakeInt(X);
  TakeInt(P);
  TakeVar(X);
  I := X + 1;
  Inc(X);
  I := FP;
  CX := 1;
  I := CP2;
  I := Self.X;
  I := Self.P;
  M := Self.M0;
  with TFoo.Create do X := 3;
end;

class procedure TFoo.CM2;
var I: Integer;
begin
  X := 1;
  I := P;
end;

class constructor TFoo.Create;
begin
  X := 1;
end;

procedure TFoo.TInner.IM;
var M: TMeth; I: Integer;
begin
  M0;
  M := M0;
  X := 1;
  I := P;
end;

class procedure TFoo.TInner.ICM;
begin
  X := 1;
end;

var
  I: Integer; Pt: Pointer;
begin
  I := TFoo.X;
  I := TFooClass.X;
  TFoo.X := 1;
  I := TFoo.P;
  I := TFooClass.P;
  TFoo.P := 1;
  Pt := @TFoo.X;
  I := TFoo.FP + 1;
  TakeInt(TFoo.X);
  TakeInt(TFoo.P);
  I := TFoo.CX;
  I := TFoo.CP2;
  Writeln(I);
end.
