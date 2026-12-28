program ResolutionClauseErrors;

{ Method resolution clauses that dcc64 37.0 refuses (TO-DO-PAS "Native Pascal: E2003 for a Resolution Clause of an
  Interface the Class Does Not List"): a clause must name an interface the class lists itself, else E2003 names the
  interface at the clause (one only an ancestor class lists, a listed interface's ancestor, one no class lists, an
  undeclared one, a class), and a method of that interface or of its ancestors, else E2003 names the method. Such a
  clause counts for nothing: the interface method it meant is missing (E2291 at the class), reported after the clauses'
  errors, as dcc64 reports it. A listed interface's clause for its ancestor's method is taken. }

{$APPTYPE CONSOLE}

type
  IFoo = interface
    ['{6B1D7E30-1111-4222-8333-944455556661}']
    procedure Foo;
  end;

  IFoo2 = interface(IFoo)
    ['{6B1D7E30-1111-4222-8333-944455556664}']
    procedure Foo2;
  end;

  IBaz = interface
    ['{6B1D7E30-1111-4222-8333-944455556662}']
    procedure Baz;
  end;

  INever = interface
    ['{6B1D7E30-1111-4222-8333-944455556663}']
    procedure Never;
  end;

  TBase = class(TInterfacedObject, IFoo)
    procedure Foo;
  end;

  TAncestorLists = class(TBase, IBaz)
    procedure IFoo.Foo = Other;
    procedure Baz;
    procedure Other;
  end;

  TNoneLists = class(TInterfacedObject, IBaz)
    procedure INever.Never = Other;
    procedure Baz;
    procedure Other;
  end;

  TUndeclared = class(TInterfacedObject, IBaz)
    procedure IMissing.Foo = Other;
    procedure Baz;
    procedure Other;
  end;

  TNoMethod = class(TInterfacedObject, IBaz)
    procedure IBaz.Nope = Other;
    procedure Baz;
    procedure Other;
  end;

  TParentInterface = class(TInterfacedObject, IFoo2)
    procedure IFoo.Foo = Other;
    procedure Foo2;
    procedure Other;
  end;

  TClassNamed = class(TInterfacedObject, IFoo)
    procedure TBase.Foo = Other;
    procedure Foo;
    procedure Other;
  end;

  TListedParentMethod = class(TInterfacedObject, IFoo2)
    procedure IFoo2.Foo = Other;
    procedure Foo2;
    procedure Other;
  end;

procedure TBase.Foo; begin end;
procedure TAncestorLists.Baz; begin end;
procedure TAncestorLists.Other; begin end;
procedure TNoneLists.Baz; begin end;
procedure TNoneLists.Other; begin end;
procedure TUndeclared.Baz; begin end;
procedure TUndeclared.Other; begin end;
procedure TNoMethod.Baz; begin end;
procedure TNoMethod.Other; begin end;
procedure TParentInterface.Foo2; begin end;
procedure TParentInterface.Other; begin end;
procedure TClassNamed.Foo; begin end;
procedure TClassNamed.Other; begin end;
procedure TListedParentMethod.Foo2; begin end;
procedure TListedParentMethod.Other; begin end;

begin
end.
