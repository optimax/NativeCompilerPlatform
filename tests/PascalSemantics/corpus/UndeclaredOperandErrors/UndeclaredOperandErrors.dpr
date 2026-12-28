program UndeclaredOperandErrors;

{$APPTYPE CONSOLE}

// A name no scope declares on the left of an operator, as dcc64 37.0 takes it: as an Integer beside the right operand,
// its E2015 reported where an Integer's would be (beside nil, an object, a pointer, a record), its other errors left out,
// nothing for one on the right; not of it alike; and first named with a dot in a call's argument (Self of a class
// constructor too), "'END' expected" at the parenthesis after the name after the dot.

type
  TR = record
    F: Integer;
  end;
  TC = class
    class constructor Create;
  end;

var
  J: Integer;
  B: Boolean;
  O: TC;
  P: Pointer;
  R: TR;
  S: string;

class constructor TC.Create;
begin
  if Self = nil then
    J := 1;
  if Self         = nil then
    J := 2;
  WriteLn(Self.ClassName);
  J := 'a';
end;

procedure Q;
begin
  if Foo1 = nil then
    J := 'b';
  if Foo2         = nil then
    J := 'c';
  J := 'd';
end;

procedure Q2;
begin
  WriteLn(Foo3.ClassName);
  J := 'e';
end;

begin
  B := Foo4           <> O;
  B := Foo5           = P;
  B := Foo6           = R;
  B := Foo7           = S;
  B := nil            = Foo8;
  J := Foo9           - nil;
  B := Foo10          in nil;
  B := Foo11          = 1;
  B := not Foo12      = nil;
  B := not Foo13      ;
  B := (Foo14)        = nil;
  B := Foo15(1)       = nil;
  J := 'z';
end.
