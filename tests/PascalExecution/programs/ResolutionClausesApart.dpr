program ResolutionClausesApart;

{ Listed interfaces that implement an inherited method by different methods, as dcc64 37.0 implements them (TO-DO-PAS
  "Native Pascal: Method Resolution Clauses of an Interface and Its Descendant"): each listed interface's table takes its
  methods, its ancestors' included, by its own resolution clauses or by name, whatever the order of the clauses or of the
  interfaces; a reference to a derived interface converted to its ancestor keeps the derived interface's routines, and a
  query for the ancestor gets the ancestor's own. An interface delegated to a property of a class type takes the
  delegate's method where the class has none of its own. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  IFoo = interface
    ['{5B0C2D10-7A11-4E22-9B33-0C4455667701}']
    function Foo: Integer;
  end;

  IBaz = interface(IFoo)
    ['{5B0C2D10-7A11-4E22-9B33-0C4455667702}']
    function Baz: Integer;
  end;

  IBaz2 = interface(IBaz)
    ['{5B0C2D10-7A11-4E22-9B33-0C4455667703}']
    function Baz2: Integer;
  end;

  { Clauses for both interfaces. }
  TBoth = class(TInterfacedObject, IFoo, IBaz)
    function Foo1: Integer;
    function Foo2: Integer;
    function Baz: Integer;
    function IFoo.Foo = Foo1;
    function IBaz.Foo = Foo2;
  end;

  { The same clauses the other way round, the interfaces too. }
  TBothReversed = class(TInterfacedObject, IBaz, IFoo)
    function Foo1: Integer;
    function Foo2: Integer;
    function Baz: Integer;
    function IBaz.Foo = Foo2;
    function IFoo.Foo = Foo1;
  end;

  { A clause for IFoo only: IBaz takes Foo by name. }
  TFooClause = class(TInterfacedObject, IFoo, IBaz)
    function Foo: Integer;
    function Foo1: Integer;
    function Baz: Integer;
    function IFoo.Foo = Foo1;
  end;

  { A clause for IBaz only, IBaz listed first: IFoo takes Foo by name. }
  TBazClause = class(TInterfacedObject, IBaz, IFoo)
    function Foo: Integer;
    function Foo2: Integer;
    function Baz: Integer;
    function IBaz.Foo = Foo2;
  end;

  { Three levels: IBaz2's clause for IBaz's method, which IBaz takes by name. }
  TThird = class(TInterfacedObject, IFoo, IBaz, IBaz2)
    function Foo: Integer;
    function Baz: Integer;
    function BazB: Integer;
    function Baz2: Integer;
    function IBaz2.Baz = BazB;
  end;

  { A descendant class relisting IBaz with a clause for its inherited method. }
  TBase = class(TInterfacedObject, IFoo, IBaz)
    function Foo: Integer;
    function Baz: Integer;
  end;

  TDerivedClause = class(TBase, IBaz)
    function Foo2: Integer;
    function IBaz.Foo = Foo2;
  end;

  { A descendant class relisting IBaz with a method of the inherited method's name. }
  TDerivedName = class(TBase, IBaz)
    function Foo: Integer;
  end;

  { A descendant of TDerivedClause that lists nothing itself. }
  TFurther = class(TDerivedClause)
  end;

  IBase = interface
    ['{5B0C2D10-7A11-4E22-9B33-0C4455667711}']
    procedure Run;
  end;

  IA = interface(IBase)
    ['{5B0C2D10-7A11-4E22-9B33-0C4455667712}']
    procedure A;
  end;

  IB = interface(IBase)
    ['{5B0C2D10-7A11-4E22-9B33-0C4455667713}']
    procedure B;
  end;

  IC = interface(IBase)
    ['{5B0C2D10-7A11-4E22-9B33-0C4455667714}']
    procedure C;
  end;

  TBImpl = class(TAggregatedObject, IB)
    procedure Run;
    procedure B;
  end;

  TCImpl = class(TAggregatedObject, IC)
    procedure Run;
    procedure C;
  end;

  { IA by a clause of the class, IB delegated: IB's Run is the delegate's. }
  TClauseAndDelegate = class(TInterfacedObject, IA, IB)
  private
    FB: TBImpl;
  public
    constructor Create;
    destructor Destroy; override;
    procedure IA.Run = RunA;
    procedure RunA;
    procedure A;
    property BImpl: TBImpl read FB implements IB;
  end;

  { IB and IC delegated to two properties: each Run its own delegate's. }
  TTwoDelegates = class(TInterfacedObject, IB, IC)
  private
    FB: TBImpl;
    FC: TCImpl;
  public
    constructor Create;
    destructor Destroy; override;
    property BImpl: TBImpl read FB implements IB;
    property CImpl: TCImpl read FC implements IC;
  end;

function TBoth.Foo1: Integer; begin Result := 1; end;
function TBoth.Foo2: Integer; begin Result := 2; end;
function TBoth.Baz: Integer; begin Result := 9; end;

function TBothReversed.Foo1: Integer; begin Result := 11; end;
function TBothReversed.Foo2: Integer; begin Result := 12; end;
function TBothReversed.Baz: Integer; begin Result := 19; end;

function TFooClause.Foo: Integer; begin Result := 20; end;
function TFooClause.Foo1: Integer; begin Result := 21; end;
function TFooClause.Baz: Integer; begin Result := 29; end;

function TBazClause.Foo: Integer; begin Result := 30; end;
function TBazClause.Foo2: Integer; begin Result := 32; end;
function TBazClause.Baz: Integer; begin Result := 39; end;

function TThird.Foo: Integer; begin Result := 40; end;
function TThird.Baz: Integer; begin Result := 49; end;
function TThird.BazB: Integer; begin Result := 48; end;
function TThird.Baz2: Integer; begin Result := 47; end;

function TBase.Foo: Integer; begin Result := 50; end;
function TBase.Baz: Integer; begin Result := 59; end;
function TDerivedClause.Foo2: Integer; begin Result := 52; end;
function TDerivedName.Foo: Integer; begin Result := 55; end;

procedure TBImpl.Run; begin WriteLn('TBImpl.Run'); end;
procedure TBImpl.B; begin WriteLn('TBImpl.B'); end;
procedure TCImpl.Run; begin WriteLn('TCImpl.Run'); end;
procedure TCImpl.C; begin WriteLn('TCImpl.C'); end;

constructor TClauseAndDelegate.Create; begin inherited Create; FB := TBImpl.Create(Self); end;
destructor TClauseAndDelegate.Destroy; begin FB.Free; inherited; end;
procedure TClauseAndDelegate.RunA; begin WriteLn('TClauseAndDelegate.RunA'); end;
procedure TClauseAndDelegate.A; begin WriteLn('TClauseAndDelegate.A'); end;

constructor TTwoDelegates.Create; begin inherited Create; FB := TBImpl.Create(Self); FC := TCImpl.Create(Self); end;
destructor TTwoDelegates.Destroy; begin FB.Free; FC.Free; inherited; end;

{ Foo through the object's IFoo, its IBaz, its IBaz converted to IFoo, and IFoo queried from the IBaz. }
procedure Show(const Name: string; const O: IInterface);
var
  F, Up: IFoo;
  B: IBaz;
begin
  F := O as IFoo;
  B := O as IBaz;
  Up := B;
  WriteLn(Name, ': IFoo ', F.Foo, ', IBaz ', B.Foo, ', IBaz as IFoo ', Up.Foo, ', IFoo(IBaz) ', IFoo(B).Foo,
    ', queried ', (B as IFoo).Foo, ', Baz ', B.Baz);
end;

procedure ShowThird;
var
  O: IInterface;
  B: IBaz;
  B2: IBaz2;
  Up: IBaz;
  F: IFoo;
begin
  O := TThird.Create;
  B := O as IBaz;
  B2 := O as IBaz2;
  Up := B2;
  F := B2;
  WriteLn('TThird: IBaz ', B.Baz, ', IBaz2 ', B2.Baz, ', IBaz2 as IBaz ', Up.Baz, ', IBaz2 as IFoo ', F.Foo, ', Baz2 ', B2.Baz2);
end;

procedure ShowDelegates;
var
  A: IA;
  B: IB;
  C: IC;
  R: IBase;
  O: IInterface;
begin
  O := TClauseAndDelegate.Create;
  A := O as IA;
  B := O as IB;
  A.Run;
  A.A;
  B.Run;
  B.B;
  R := A;
  R.Run;
  R := B;
  R.Run;
  O := TTwoDelegates.Create;
  B := O as IB;
  C := O as IC;
  B.Run;
  C.Run;
  R := B;
  R.Run;
  R := C;
  R.Run;
  C.C;
end;

begin
  Show('TBoth', TBoth.Create);
  Show('TBothReversed', TBothReversed.Create);
  Show('TFooClause', TFooClause.Create);
  Show('TBazClause', TBazClause.Create);
  ShowThird;
  Show('TBase', TBase.Create);
  Show('TDerivedClause', TDerivedClause.Create);
  Show('TDerivedName', TDerivedName.Create);
  Show('TFurther', TFurther.Create);
  ShowDelegates;
end.
(* Output:
TBoth: IFoo 1, IBaz 2, IBaz as IFoo 2, IFoo(IBaz) 2, queried 1, Baz 9
TBothReversed: IFoo 11, IBaz 12, IBaz as IFoo 12, IFoo(IBaz) 12, queried 11, Baz 19
TFooClause: IFoo 21, IBaz 20, IBaz as IFoo 20, IFoo(IBaz) 20, queried 21, Baz 29
TBazClause: IFoo 30, IBaz 32, IBaz as IFoo 32, IFoo(IBaz) 32, queried 30, Baz 39
TThird: IBaz 49, IBaz2 48, IBaz2 as IBaz 48, IBaz2 as IFoo 40, Baz2 47
TBase: IFoo 50, IBaz 50, IBaz as IFoo 50, IFoo(IBaz) 50, queried 50, Baz 59
TDerivedClause: IFoo 50, IBaz 52, IBaz as IFoo 52, IFoo(IBaz) 52, queried 50, Baz 59
TDerivedName: IFoo 50, IBaz 55, IBaz as IFoo 55, IFoo(IBaz) 55, queried 50, Baz 59
TFurther: IFoo 50, IBaz 52, IBaz as IFoo 52, IFoo(IBaz) 52, queried 50, Baz 59
TClauseAndDelegate.RunA
TClauseAndDelegate.A
TBImpl.Run
TBImpl.B
TClauseAndDelegate.RunA
TBImpl.Run
TBImpl.Run
TCImpl.Run
TBImpl.Run
TCImpl.Run
TCImpl.C
*)
