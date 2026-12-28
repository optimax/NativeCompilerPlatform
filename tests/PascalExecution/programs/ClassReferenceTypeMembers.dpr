program ClassReferenceTypeMembers;

{ A class reference type before a member's name is its class, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: A
  Class-Reference Type Before a Member's Name"): its class methods called on the class (Self the class, ClassName its
  name), a virtual one the class's own, its static methods, its constructors making objects of the class, its class
  variables read and written, its class properties, its constants, TObject's class methods, a class method's value as a
  method pointer and a static one's as a procedural value, @ of a class method; in a routine, an instance method and a
  class method alike, and of a descendant's class reference type, its class. }

{$APPTYPE CONSOLE}

type
  TFoo = class
    class var CV: Integer;
    const K = 5;
    class procedure CM0;
    class function CF0: Integer;
    class function CF1(A: Integer): Integer;
    class function VCF: string; virtual;
    class procedure SM0; static;
    class function GetCP: Integer; static;
    class property CP: Integer read GetCP;
    constructor Create;
    procedure Inst;
    class procedure Cls;
  end;

  TBar = class(TFoo)
    class function VCF: string; override;
  end;

  TFooClass = class of TFoo;
  TBarClass = class of TBar;
  TMeth0 = procedure of object;
  TProc0 = procedure;

class procedure TFoo.CM0;
begin
  WriteLn('CM0 of ', ClassName);
end;

class function TFoo.CF0: Integer;
begin
  Result := 42;
end;

class function TFoo.CF1(A: Integer): Integer;
begin
  Result := A * 10;
end;

class function TFoo.VCF: string;
begin
  Result := 'TFoo.VCF of ' + ClassName;
end;

class procedure TFoo.SM0;
begin
  WriteLn('SM0');
end;

class function TFoo.GetCP: Integer;
begin
  Result := CV * 2;
end;

constructor TFoo.Create;
begin
  WriteLn('Create of ', ClassName);
end;

procedure TFoo.Inst;
begin
  TFooClass.CM0;
  WriteLn(TBarClass.VCF);
end;

class procedure TFoo.Cls;
begin
  TBarClass.CM0;
  WriteLn(TFooClass.CF1(4));
end;

class function TBar.VCF: string;
begin
  Result := 'TBar.VCF of ' + ClassName;
end;

procedure Test;
var
  O: TFoo;
  M: TMeth0;
  P: TProc0;
begin
  TFooClass.CM0;
  WriteLn(TFooClass.CF0);
  WriteLn(TFooClass.CF1(3) + TFooClass.CF0);
  WriteLn(TFooClass.VCF);
  TFooClass.SM0;
  O := TFooClass.Create;
  WriteLn(O.ClassName);
  O.Inst;
  O.Free;
  TFooClass.CV := 3;
  WriteLn(TFooClass.CV, ' ', TFoo.CV);
  WriteLn(TFooClass.CP);
  WriteLn(TFooClass.K);
  WriteLn(TFooClass.ClassName);
  WriteLn(TFooClass.ClassParent.ClassName);
  M := TFooClass.CM0;
  M;
  P := TFooClass.SM0;
  P;
  WriteLn(@TFooClass.CM0 <> nil);
  TBarClass.CM0;
  WriteLn(TBarClass.VCF);
  O := TBarClass.Create;
  WriteLn(O.ClassName);
  O.Free;
  WriteLn(TBarClass.CF0 + 1);
  WriteLn(TClass.ClassName);
  WriteLn(TBarClass.InheritsFrom(TFoo));
  TFoo.Cls;
end;

begin
  Test;
end.

(* Output:
CM0 of TFoo
42
72
TFoo.VCF of TFoo
SM0
Create of TFoo
TFoo
CM0 of TFoo
TBar.VCF of TBar
3 3
6
5
TFoo
TObject
CM0 of TFoo
SM0
TRUE
CM0 of TBar
TBar.VCF of TBar
Create of TBar
TBar
43
TObject
TRUE
CM0 of TBar
40
*)
