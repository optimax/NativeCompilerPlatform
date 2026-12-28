program InstanceMethodsInClassMethods;

{ An instance method named bare in a class method, where Self is the class and no object, as dcc64 37.0 reports it
  (TO-DO-PAS "Native Pascal: E2076 for an Instance Method Named Bare in a Class Method"): a method of the class, or of
  an ancestor, that is neither a class method, a constructor nor static, called bare (M0;, M0(), M1(1), I := F0, a
  virtual method, an overload, in parentheses, as an argument, an operand or a condition) or after inherited, in a
  class method, a static one, a class constructor, a class operator, a routine or an anonymous method nested in one, of
  a class, a descendant, a record, a generic class or a class helper (its own instance methods and its class's), is
  E2076; class
  methods, static ones, constructors, a class overload, a with statement's object's methods, Self's class methods and
  the instance methods' bare calls in instance methods are as they were. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  TFoo = class
    procedure M0;
    procedure M1(A: Integer);
    function F0: Integer;
    function F1(A: Integer): Integer;
    procedure Virt; virtual;
    procedure Ov; overload;
    procedure Ov(A: Integer); overload;
    procedure Ov2; overload;
    class procedure Ov2(A: Integer); overload;
    class procedure CM0;
    class function CF0: Integer;
    class procedure SM0; static;
    class procedure Test;
    class procedure Test2; static;
    class constructor CCreate;
    constructor Create;
    procedure Inst;
  end;

  TBar = class(TFoo)
    class procedure Test3;
  end;

  TRec = record
    X: Integer;
    procedure RM;
    function RF: Integer;
    class procedure RTest; static;
    class operator Add(A, B: TRec): TRec;
  end;

  TFooHelper = class helper for TFoo
    procedure HM;
    class procedure HCM;
  end;

  TGen<T> = class
    procedure GM;
    class procedure GCM;
  end;

procedure TFoo.M0; begin end;
procedure TFoo.M1(A: Integer); begin end;
function TFoo.F0: Integer; begin Result := 0; end;
function TFoo.F1(A: Integer): Integer; begin Result := A; end;
procedure TFoo.Virt; begin end;
procedure TFoo.Ov; begin end;
procedure TFoo.Ov(A: Integer); begin end;
procedure TFoo.Ov2; begin end;
class procedure TFoo.Ov2(A: Integer); begin end;
class procedure TFoo.CM0; begin end;
class function TFoo.CF0: Integer; begin Result := 0; end;
class procedure TFoo.SM0; begin end;
constructor TFoo.Create; begin end;

procedure TFoo.Inst;
  procedure Nested;
  begin
    M0;
  end;
begin
  M0;
  F1(F0);
  CM0;
  Nested;
end;

class procedure TFoo.Test;
var
  I: Integer;
  O: TFoo;
  P: TProc;
  procedure Inner;
  begin
    M0;
  end;
begin
  M0;
  M0();
  M1(1);
  I := F0;
  I := F0();
  I := F1(2);
  Virt;
  Ov;
  Ov(1);
  Ov2;
  (M0);
  I := (F0);
  WriteLn(F0);
  if F0 = 1 then;
  I := F0 + 1;
  I := F1(F0);
  P := procedure begin M0; end;
  Ov2(1);
  CM0;
  I := CF0;
  SM0;
  Create;
  O := Create;
  with O do M0;
  with O do I := F0;
  Self.CM0;
  Inner;
end;

class procedure TFoo.Test2;
begin
  M0;
  CM0;
end;

class constructor TFoo.CCreate;
begin
  M0;
end;

class procedure TBar.Test3;
var
  I: Integer;
begin
  M0;
  inherited M0;
  I := inherited F0;
  inherited M1(1);
  inherited CM0;
end;

procedure TRec.RM; begin end;
function TRec.RF: Integer; begin Result := X; end;

class procedure TRec.RTest;
begin
  RM;
end;

class operator TRec.Add(A, B: TRec): TRec;
begin
  RM;
  Result.X := A.X + B.RF;
end;

procedure TFooHelper.HM;
begin
  M0;
end;

class procedure TFooHelper.HCM;
begin
  M0;
  HM;
  CM0;
end;

procedure TGen<T>.GM; begin end;

class procedure TGen<T>.GCM;
begin
  GM;
end;

begin
end.
