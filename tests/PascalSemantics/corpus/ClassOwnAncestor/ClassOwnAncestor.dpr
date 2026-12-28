program ClassOwnAncestor;
{ A class or an interface that names itself as its ancestor, or a class or interface declared forward and named as an
  ancestor before its declaration completes it (TO-DO-PAS "Native Pascal: A Class or Interface Its Own Ancestor"), on
  dcc64 37.0's lines and with its codes: E2086 at the name, naming that type, in a packed, a sealed and an abstract class,
  a short class declaration and a generic one too (a generic class named with its type parameters, a generic interface
  without them), and a forward interface named among a class's interfaces. The type is bound without it, a class under
  TObject, an interface under IInterface, and is used as any other (no error after these): TC.Create, a descendant's
  override of TC's virtual method, a class implementing IFoo, TA declared after TB = class(TA) descending from TB, three
  forward classes each named as the next one's ancestor. A class after the first type of a heritage is dcc64's E2205,
  which npas does not give, and is left out here. Written for these checks. }

{$APPTYPE CONSOLE}

type
  TC = class(TC)
    X: Integer;
    procedure M; virtual;
  end;

  TD = class(TC)
    procedure M; override;
  end;

  IFoo = interface(IFoo)
    procedure Run;
  end;

  TImpl = class(TInterfacedObject, IFoo)
    procedure Run;
  end;

  TA = class;
  TB = class(TA)
    Y: Integer;
  end;
  TA = class(TB)
    Z: Integer;
  end;

  IA = interface;
  IB = interface(IA)
    procedure N;
  end;
  TUsesA = class(TInterfacedObject,
    IA)
    procedure N;
  end;
  IA = interface
    procedure N;
  end;

  T1 = class;
  T2 = class;
  T3 = class(T2)
  end;
  T2 = class(T1)
  end;
  T1 = class(T3)
  end;

  TPacked = packed class(TPacked)
  end;
  TSealed = class sealed(TSealed)
  end;
  TAbstract = class abstract(
    TAbstract)
  end;
  TShort = class(TShort);

  TG<T> = class(TG<T>)
    Item: T;
  end;
  TH<T> = class;
  TH<T> = class(TH<Integer>)
  end;
  IG<T> = interface(IG<T>)
  end;

procedure TC.M; begin WriteLn('TC.M'); end;
procedure TD.M; begin WriteLn('TD.M'); end;
procedure TImpl.Run; begin WriteLn('Run'); end;
procedure TUsesA.N; begin end;

var
  C: TC;
  I: IFoo;
  A: TA;
  G: TG<Integer>;
begin
  C := TD.Create;
  C.M;
  WriteLn(C.X, ' ', C.ClassParent.ClassName, ' ', TC.ClassParent.ClassName);
  C.Free;
  I := TImpl.Create;
  I.Run;
  A := TA.Create;
  WriteLn(A.Y, A.Z, ' ', TA.ClassParent.ClassName, ' ', TB.ClassParent.ClassName, ' ', T1.ClassParent.ClassName);
  A.Free;
  G := TG<Integer>.Create;
  WriteLn(G.Item);
  G.Free;
end.
