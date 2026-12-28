program ClassReferenceTypeQualifiers;

{ A class reference type before a member's name is its class, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: A
  Class-Reference Type Before a Member's Name"): an instance method called through it, bare, with arguments, as a
  value, in parentheses, TObject's Free too, is E2076, after its arguments' errors; a member it has not is E2003; an
  instance method's value given to a method pointer E2010, as through the class; its class methods, static methods,
  constructors, class variables, class properties, constants, TObject's class methods, a class method's value and @ of
  a method are legal, of a descendant's class reference type too. }

{$APPTYPE CONSOLE}

type
  TMeth0 = procedure of object;
  TProc0 = procedure;

  TFoo = class
    class var CV: Integer;
    const K = 5;
    procedure M0;
    procedure M1(A: Integer);
    function F0: Integer;
    class procedure CM0;
    class function CF0: Integer;
    class procedure SM0; static;
    class function GetCP: Integer; static;
    class property CP: Integer read GetCP;
    constructor Create;
    procedure Inst;
  end;

  TBar = class(TFoo)
  end;

  TFooClass = class of TFoo;
  TBarClass = class of TBar;

procedure TFoo.M0; begin end;
procedure TFoo.M1(A: Integer); begin end;
function TFoo.F0: Integer; begin Result := 0; end;
class procedure TFoo.CM0; begin end;
class function TFoo.CF0: Integer; begin Result := 0; end;
class procedure TFoo.SM0; begin end;
class function TFoo.GetCP: Integer; begin Result := 0; end;
constructor TFoo.Create; begin end;

procedure TFoo.Inst;
begin
  TFooClass.M0;
  TBarClass.F0;
  TFooClass.CM0;
end;

var
  I: Integer;
  O: TFoo;
  M: TMeth0;
  PP: TProc0;
  Ptr: Pointer;
begin
  TFooClass.M0;
  TFooClass.M0();
  TFooClass.M1(1);
  I := TFooClass.F0;
  I := TFooClass.F0 + 1;
  (TFooClass.M0);
  WriteLn(TFooClass.F0);
  TBarClass.M0;
  TFooClass.Free;
  TFooClass.M1('a');
  TFooClass.M1;
  M := TFooClass.M0;
  TFooClass.Bogus;
  { The legal ones. }
  TFooClass.CM0;
  I := TFooClass.CF0;
  TFooClass.SM0;
  O := TFooClass.Create;
  O := TBarClass.Create;
  I := TFooClass.CV;
  TFooClass.CV := 3;
  I := TFooClass.CP;
  I := TFooClass.K;
  WriteLn(TFooClass.ClassName);
  M := TFooClass.CM0;
  PP := TFooClass.SM0;
  Ptr := @TFooClass.CM0;
  Ptr := @TFooClass.M0;
  TBarClass.CM0;
  WriteLn(TBarClass.InheritsFrom(TFoo));
end.
