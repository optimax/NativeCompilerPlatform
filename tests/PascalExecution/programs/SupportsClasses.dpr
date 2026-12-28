program SupportsClasses;

{ SysUtils' Supports of a class reference, Supports(AClass, IID), as dcc64 37.0 answers it from the class alone (TO-DO-PAS
  "Native Pascal: Supports of a Class Reference"): True where the class or an ancestor lists the interface, itself or
  by a property of an interface or a class type whatever the property holds; False for an interface only one it lists
  descends from, IInterface where none of its classes lists it, and a class without interfaces; EAccessViolation for a
  nil class. dcc64's output. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  IFoo = interface
    ['{11111111-2222-4333-8444-555555555551}']
    function Foo: Integer;
  end;

  IBar = interface
    ['{11111111-2222-4333-8444-555555555552}']
    function Bar: Integer;
  end;

  IFooChild = interface(IFoo)
    ['{11111111-2222-4333-8444-555555555553}']
    function Child: Integer;
  end;

  TFoo = class(TInterfacedObject, IFoo)
    function Foo: Integer;
  end;

  TFooChild = class(TFoo)
  end;

  TBoth = class(TFoo, IBar)
    function Bar: Integer;
  end;

  TChildOnly = class(TInterfacedObject, IFooChild)
    function Foo: Integer;
    function Child: Integer;
  end;

  { Lists IFoo without IInterface. }
  TPlainFoo = class(TObject, IFoo)
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    function Foo: Integer;
  end;

  TByIntf = class(TInterfacedObject, IFoo)
    FFoo: IFoo;
    property Foo: IFoo read FFoo implements IFoo;
  end;

  TByClass = class(TInterfacedObject, IFoo)
    FFoo: TFoo;
    property Foo: TFoo read FFoo implements IFoo;
  end;

  TByIntfChild = class(TByIntf)
  end;

  TPlain = class
  end;

  TInterfacedClass = class of TInterfacedObject;

function TFoo.Foo: Integer;
begin
  Result := 1;
end;

function TBoth.Bar: Integer;
begin
  Result := 2;
end;

function TChildOnly.Foo: Integer;
begin
  Result := 3;
end;

function TChildOnly.Child: Integer;
begin
  Result := 4;
end;

function TPlainFoo.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  if GetInterface(IID, Obj) then
    Result := 0
  else
    Result := E_NOINTERFACE;
end;

function TPlainFoo._AddRef: Integer;
begin
  Result := -1;
end;

function TPlainFoo._Release: Integer;
begin
  Result := -1;
end;

function TPlainFoo.Foo: Integer;
begin
  Result := 5;
end;

procedure Show(const Name: string; C: TClass);
begin
  WriteLn(Name, ' IFoo ', Supports(C, IFoo), ' IBar ', Supports(C, IBar), ' IFooChild ', Supports(C, IFooChild),
    ' IInterface ', Supports(C, IInterface));
end;

var
  C: TClass;
  K: TInterfacedClass;
begin
  WriteLn('named ', Supports(TFoo, IFoo), ' ', Supports(TFoo, IBar), ' ', Supports(TBoth, IBar));
  Show('TFoo', TFoo);
  Show('TFooChild', TFooChild);
  Show('TBoth', TBoth);
  Show('TChildOnly', TChildOnly);
  Show('TPlainFoo', TPlainFoo);
  Show('TByIntf', TByIntf);
  Show('TByClass', TByClass);
  Show('TByIntfChild', TByIntfChild);
  Show('TPlain', TPlain);
  Show('TObject', TObject);
  Show('TInterfacedObject', TInterfacedObject);
  C := TFooChild;
  WriteLn('variable ', Supports(C, IFoo), ' ', Supports(C, IBar));
  K := TByClass;
  WriteLn('class of ', Supports(K, IFoo), ' ', Supports(K, IFooChild));
  C := nil;
  try
    Write('nil ');
    WriteLn(Supports(C, IFoo));
  except
    on E: Exception do
      WriteLn('raised ', E.ClassName);
  end;
  WriteLn('end');
end.
(* Output:
named TRUE FALSE TRUE
TFoo IFoo TRUE IBar FALSE IFooChild FALSE IInterface TRUE
TFooChild IFoo TRUE IBar FALSE IFooChild FALSE IInterface TRUE
TBoth IFoo TRUE IBar TRUE IFooChild FALSE IInterface TRUE
TChildOnly IFoo FALSE IBar FALSE IFooChild TRUE IInterface TRUE
TPlainFoo IFoo TRUE IBar FALSE IFooChild FALSE IInterface FALSE
TByIntf IFoo TRUE IBar FALSE IFooChild FALSE IInterface TRUE
TByClass IFoo TRUE IBar FALSE IFooChild FALSE IInterface TRUE
TByIntfChild IFoo TRUE IBar FALSE IFooChild FALSE IInterface TRUE
TPlain IFoo FALSE IBar FALSE IFooChild FALSE IInterface FALSE
TObject IFoo FALSE IBar FALSE IFooChild FALSE IInterface FALSE
TInterfacedObject IFoo FALSE IBar FALSE IFooChild FALSE IInterface TRUE
variable TRUE FALSE
class of TRUE FALSE
nil raised EAccessViolation
end
*)
