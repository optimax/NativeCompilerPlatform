program StaticClassMethodCalls;
{ Bare calls to non-static and virtual class methods, and method pointers to them, from static class methods, class
  constructors, and nested routines and anonymous methods inside static class methods: Self is the declaring class. }
uses
  System.SysUtils;

type
  TProcObj = procedure of object;

  TBase = class
  public
    class var Log: string;
    class constructor Create;
    class procedure NonStatic;
    class procedure VirtMethod; virtual;
    class function StaticNonStatic: string; static;
    class function StaticVirt: string; static;
    class function StaticNested: string; static;
    class function StaticAnon: string; static;
    class function StaticMethodPtr: string; static;
  end;

  TDerived = class(TBase)
  public
    class procedure VirtMethod; override;
    class function DerivedStatic: string; static;
  end;

class constructor TBase.Create;
begin
  NonStatic;
  VirtMethod;
end;

class procedure TBase.NonStatic;
begin
  Log := Log + 'NonStatic(' + ClassName + ');';
end;

class procedure TBase.VirtMethod;
begin
  Log := Log + 'Base.Virt(' + ClassName + ');';
end;

class function TBase.StaticNonStatic: string;
begin
  Log := '';
  NonStatic;
  Result := Log;
end;

class function TBase.StaticVirt: string;
begin
  Log := '';
  VirtMethod;
  Result := Log;
end;

class function TBase.StaticNested: string;
  procedure Inner;
  begin
    NonStatic;
    VirtMethod;
  end;
begin
  Log := '';
  Inner;
  Result := Log;
end;

class function TBase.StaticAnon: string;
var
  P: TProc;
begin
  Log := '';
  P := procedure
  begin
    NonStatic;
    VirtMethod;
  end;
  P();
  Result := Log;
end;

class function TBase.StaticMethodPtr: string;
var
  M: TProcObj;
begin
  Log := '';
  M := VirtMethod;
  M();
  Result := Log;
end;

class procedure TDerived.VirtMethod;
begin
  Log := Log + 'Derived.Virt(' + ClassName + ');';
end;

class function TDerived.DerivedStatic: string;
begin
  Log := '';
  NonStatic;
  VirtMethod;
  Result := Log;
end;

begin
  WriteLn('cctor: ', TBase.Log);
  WriteLn('Base.StaticNonStatic: ', TBase.StaticNonStatic);
  WriteLn('Derived.StaticNonStatic: ', TDerived.StaticNonStatic);
  WriteLn('Base.StaticVirt: ', TBase.StaticVirt);
  WriteLn('Derived.StaticVirt: ', TDerived.StaticVirt);
  WriteLn('Derived.StaticNested: ', TDerived.StaticNested);
  WriteLn('Derived.StaticAnon: ', TDerived.StaticAnon);
  WriteLn('Derived.StaticMethodPtr: ', TDerived.StaticMethodPtr);
  WriteLn('Derived.DerivedStatic: ', TDerived.DerivedStatic);
end.

(* Output:
cctor: NonStatic(TBase);Base.Virt(TBase);
Base.StaticNonStatic: NonStatic(TBase);
Derived.StaticNonStatic: NonStatic(TBase);
Base.StaticVirt: Base.Virt(TBase);
Derived.StaticVirt: Base.Virt(TBase);
Derived.StaticNested: NonStatic(TBase);Base.Virt(TBase);
Derived.StaticAnon: NonStatic(TBase);Base.Virt(TBase);
Derived.StaticMethodPtr: Base.Virt(TBase);
Derived.DerivedStatic: NonStatic(TDerived);Derived.Virt(TDerived);
*)
