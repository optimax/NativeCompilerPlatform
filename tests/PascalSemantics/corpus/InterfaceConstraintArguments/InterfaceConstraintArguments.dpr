program InterfaceConstraintArguments;

{ A type argument that is an interface descending from an interface constraint meets it, one level down or several, with a
  GUID or without, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: An Interface Type Argument Descending From an
  Interface Constraint"); an ancestor of the constraint (IInterface), an unrelated interface and one that declares the
  constraint's methods without descending from it are E2514, as is an interface of one chain given to constraints of two;
  beside a class constraint, a constructor constraint or a class type, an interface is E2511, E2513 or E2515 alone, the
  first constraint it does not meet, as dcc64 reports one error for each argument. }

{$APPTYPE CONSOLE}

type
  IBase = interface
    ['{7B2C0001-0000-4000-8000-000000000001}']
    function Name: string;
  end;

  IMid = interface(IBase)
    ['{7B2C0001-0000-4000-8000-000000000002}']
  end;

  ILeaf = interface(IMid)
    ['{7B2C0001-0000-4000-8000-000000000003}']
  end;

  IPlain = interface
    function Plain: Integer;
  end;

  IPlainChild = interface(IPlain)
  end;

  ILike = interface(IMid)
    function Plain: Integer;
  end;

  IOther = interface
    ['{7B2C0001-0000-4000-8000-000000000004}']
  end;

  TBox<T: IBase> = class
  end;

  TClassBox<T: class, IBase> = class
  end;

  TObjBox<T: TInterfacedObject, IBase> = class
  end;

  TCtorBox<T: constructor, IBase> = class
  end;

  TTwo<T: IBase, IPlain> = class
  end;

  TPlainBox<T: IPlain> = class
  end;

var
  A: TBox<IMid>;
  A2: TBox<ILeaf>;
  A3: TBox<IBase>;
  B: TBox<IInterface>;
  C: TBox<IOther>;
  D: TClassBox<IMid>;
  E: TObjBox<IMid>;
  F: TCtorBox<IMid>;
  G: TTwo<IMid>;
  H: TTwo<ILike>;
  I: TPlainBox<IPlainChild>;
  K: TClassBox<IOther>;
  K2: TCtorBox<IOther>;
  K3: TObjBox<IOther>;
  K4: TClassBox<IInterface>;
  K5: TObjBox<IBase>;
begin
end.
