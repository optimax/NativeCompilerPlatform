program InstanceMethodsThroughType;

{ An instance method called through its type, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: E2076 for an Instance
  Method Called Through Its Type"): a class's, a record's or a class helper's method that is neither a class method, a
  constructor nor static, called through a class or record type (TFoo.M0;, TFoo.M0(), I := TFoo.F0, TFoo.F1(2),
  TRec.RM;, TFoo.HM;, a virtual method, a destructor, an overload) or through a class reference's value (C.M0, Self.M0
  in a class method), in the type's own methods and its descendants' too, and wherever its call gives a value (an
  assignment, an argument, an operand, a condition, a case's selector, a for loop's bound, Write, in parentheses), is
  E2076, after its arguments' errors (TFoo.M1(), TFoo.F1('a'), TFoo.M1(1, 2)); a class method, a constructor and a
  static method through the type, @TFoo.M0, an object's method and a method pointer given TFoo.M0 (E2010) are as they
  were; a method of parameters named without them is E2035. }

{$APPTYPE CONSOLE}

type
  TMeth0 = procedure of object;

  TFoo = class
    procedure M0;
    procedure M1(X: Integer);
    function F0: Integer;
    function F1(X: Integer): Integer;
    procedure Ov; overload;
    procedure Ov(X: Integer); overload;
    procedure Virt; virtual;
    class procedure CM0;
    class function CF0: Integer;
    class procedure SM0; static;
    constructor Create;
    destructor Destroy; override;
    procedure Test;
    class procedure CTest;
  end;
  TFooClass = class of TFoo;

  TBar = class(TFoo)
    procedure Test2;
  end;

  TFooHelper = class helper for TFoo
    procedure HM;
  end;

  TRec = record
    X: Integer;
    constructor Create(A: Integer);
    procedure RM;
    function RF: Integer;
    class procedure RCM; static;
    procedure RTest;
  end;

procedure TFoo.M0; begin end;
procedure TFoo.M1(X: Integer); begin end;
function TFoo.F0: Integer; begin Result := 0; end;
function TFoo.F1(X: Integer): Integer; begin Result := X; end;
procedure TFoo.Ov; begin end;
procedure TFoo.Ov(X: Integer); begin end;
procedure TFoo.Virt; begin end;
class procedure TFoo.CM0; begin end;
class function TFoo.CF0: Integer; begin Result := 0; end;
class procedure TFoo.SM0; begin end;
constructor TFoo.Create; begin end;
destructor TFoo.Destroy; begin inherited; end;
procedure TFooHelper.HM; begin end;
constructor TRec.Create(A: Integer); begin X := A; end;
procedure TRec.RM; begin end;
function TRec.RF: Integer; begin Result := X; end;
class procedure TRec.RCM; begin end;

procedure TFoo.Test;
var
  I: Integer;
begin
  TFoo.M0;
  I := TFoo.F0;
  TFoo.CM0;
  M0;
  Self.M0;
  WriteLn(I);
end;

class procedure TFoo.CTest;
begin
  Self.M0;
  TFoo.CM0;
end;

procedure TBar.Test2;
begin
  TFoo.M0;
  TBar.M0;
  inherited M0;
end;

procedure TRec.RTest;
begin
  TRec.RM;
  RM;
end;

procedure TakeInt(X: Integer); begin end;

var
  I: Integer;
  O: TFoo;
  C: TFooClass;
  R: TRec;
  M: TMeth0;
  Ptr: Pointer;
  V: Variant;
begin
  TFoo.M0;
  TFoo.M0();
  I := TFoo.F0;
  I := TFoo.F0();
  TFoo.M1(1);
  I := TFoo.F1(2);
  TFoo.Virt;
  TFoo.Destroy;
  TFoo.Ov;
  TFoo.Ov(1);
  TFoo.HM;
  C.M0;
  I := C.F0;
  TFoo.M1();
  I := TFoo.F1('a');
  TFoo.M1(1, 2);
  TRec.RM;
  I := TRec.RF;
  I := TFoo.M0;
  Ptr := TFoo.F0;
  TakeInt(TFoo.F0);
  case TFoo.F0 of
    1: ;
  end;
  for I := TFoo.F0 to 2 do;
  WriteLn(TFoo.F0);
  if TFoo.F0 = 1 then;
  I := TFoo.F0 + 1;
  I := -TFoo.F0;
  V := TFoo.F0;
  (TFoo.M0);
  I := (TFoo.F0);
  TFoo.M1;
  M := TFoo.M0;
  TFoo.CM0;
  I := TFoo.CF0;
  TFoo.SM0;
  O := TFoo.Create;
  R := TRec.Create(1);
  TRec.RCM;
  Ptr := @TFoo.M0;
  TFoo.Create.M0;
  TFoo(O).M0;
  O.M0;
  R.RM;
  C.CM0;
  WriteLn(I, V);
end.
