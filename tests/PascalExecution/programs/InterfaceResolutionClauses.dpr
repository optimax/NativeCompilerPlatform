program InterfaceResolutionClauses;
{ Classes whose listed interfaces implement an inherited interface method by one method (TO-DO-PAS "Native Pascal: NP0001
  for Listed Interfaces That Resolve an Inherited Method Apart"; those that implement it by different methods are
  ResolutionClausesApart's): an interface and its descendant whose method resolution clauses name one
  method, through three levels; a descendant interface listed alone with a clause; a descendant class listing an
  interface again that overrides the virtual method its ancestor implements the interface by; a class listing an
  interface whose ancestor interface an ancestor class lists, by one virtual method; a class of a class with clauses.
  Each method is called through GetInterface, through an object converted to the interface, and through a descendant
  interface's reference converted to its ancestor. Written for these checks. }

{$APPTYPE CONSOLE}

type
  IFoo = interface
    ['{5B2D7C30-2222-4333-8444-A55566667701}']
    function Foo: Integer;
  end;
  IBaz = interface(IFoo)
    ['{5B2D7C30-2222-4333-8444-A55566667702}']
    function Baz: Integer;
  end;
  IBaz2 = interface(IBaz)
    ['{5B2D7C30-2222-4333-8444-A55566667703}']
    function Baz2: Integer;
  end;

  { Both interfaces' clauses name one method. }
  TAgree = class(TInterfacedObject, IFoo, IBaz)
    function Foo: Integer; function Foo1: Integer; function Baz: Integer;
    function IFoo.Foo = Foo1;
    function IBaz.Foo = Foo1;
  end;
  { Three levels, each level's clauses naming the same methods. }
  TThree = class(TInterfacedObject, IFoo, IBaz, IBaz2)
    function Foo1: Integer; function BazB: Integer; function Baz2: Integer;
    function IFoo.Foo = Foo1;
    function IBaz.Foo = Foo1;
    function IBaz.Baz = BazB;
    function IBaz2.Foo = Foo1;
    function IBaz2.Baz = BazB;
  end;
  { IBaz listed alone, its clause for IFoo's method. }
  TBazAlone = class(TInterfacedObject, IBaz)
    function Foo2: Integer; function Baz: Integer;
    function IBaz.Foo = Foo2;
  end;
  { A descendant listing IBaz again, overriding the virtual method its ancestor implements both by. }
  TVirtualBase = class(TInterfacedObject, IFoo, IBaz)
    function Foo: Integer; virtual; function Baz: Integer;
  end;
  TVirtualDesc = class(TVirtualBase, IBaz)
    function Foo: Integer; override;
  end;
  { An ancestor listing IFoo, a descendant listing IBaz, one virtual method. }
  TFooBase = class(TInterfacedObject, IFoo)
    function Foo: Integer; virtual;
  end;
  TBazDesc = class(TFooBase, IBaz)
    function Foo: Integer; override; function Baz: Integer;
  end;
  { A class of TAgree's that lists nothing. }
  TAgreeChild = class(TAgree)
  end;

function TAgree.Foo: Integer; begin Result := 0; end;
function TAgree.Foo1: Integer; begin Result := 1; end;
function TAgree.Baz: Integer; begin Result := 9; end;
function TThree.Foo1: Integer; begin Result := 11; end;
function TThree.BazB: Integer; begin Result := 19; end;
function TThree.Baz2: Integer; begin Result := 29; end;
function TBazAlone.Foo2: Integer; begin Result := 2; end;
function TBazAlone.Baz: Integer; begin Result := 39; end;
function TVirtualBase.Foo: Integer; begin Result := 40; end;
function TVirtualBase.Baz: Integer; begin Result := 49; end;
function TVirtualDesc.Foo: Integer; begin Result := 41; end;
function TFooBase.Foo: Integer; begin Result := 50; end;
function TBazDesc.Foo: Integer; begin Result := 51; end;
function TBazDesc.Baz: Integer; begin Result := 59; end;

procedure Show(const Name: string; O: TObject);
var
  F: IFoo;
  B: IBaz;
  B2: IBaz2;
  FromB: IFoo;
begin
  Write(Name, ':');
  if O.GetInterface(IFoo, F) then Write(' IFoo.Foo=', F.Foo);
  if O.GetInterface(IBaz, B) then
  begin
    Write(' IBaz.Foo=', B.Foo, ' IBaz.Baz=', B.Baz);
    FromB := B;
    Write(' IFoo(IBaz).Foo=', FromB.Foo);
  end;
  if O.GetInterface(IBaz2, B2) then Write(' IBaz2.Foo=', B2.Foo, ' IBaz2.Baz=', B2.Baz, ' IBaz2.Baz2=', B2.Baz2);
  WriteLn;
end;

var
  F: IFoo;
  B: IBaz;
  B2: IBaz2;
  A: TAgree;
  T: TThree;
  BA: TBazAlone;
  VD: TVirtualDesc;
  BD: TBazDesc;
  AC: TAgreeChild;
begin
  Show('agree', TAgree.Create);
  Show('three', TThree.Create);
  Show('IBaz alone', TBazAlone.Create);
  Show('virtual base', TVirtualBase.Create);
  Show('virtual descendant', TVirtualDesc.Create);
  Show('IFoo base', TFooBase.Create);
  Show('IBaz descendant', TBazDesc.Create);
  Show('agree child', TAgreeChild.Create);
  A := TAgree.Create; F := A; B := A;
  WriteLn('agree converted: ', F.Foo, ' ', B.Foo, ' ', B.Baz);
  T := TThree.Create; F := T; B := T; B2 := T;
  WriteLn('three converted: ', F.Foo, ' ', B.Foo, ' ', B.Baz, ' ', B2.Foo, ' ', B2.Baz, ' ', B2.Baz2);
  BA := TBazAlone.Create; B := BA; F := B;
  WriteLn('IBaz alone converted: ', B.Foo, ' ', F.Foo);
  VD := TVirtualDesc.Create; F := VD; B := VD;
  WriteLn('virtual descendant converted: ', F.Foo, ' ', B.Foo, ' ', B.Baz);
  BD := TBazDesc.Create; F := BD; B := BD;
  WriteLn('IBaz descendant converted: ', F.Foo, ' ', B.Foo, ' ', B.Baz);
  AC := TAgreeChild.Create; F := AC; B := AC;
  WriteLn('agree child converted: ', F.Foo, ' ', B.Foo);
end.

(* Output:
agree: IFoo.Foo=1 IBaz.Foo=1 IBaz.Baz=9 IFoo(IBaz).Foo=1
three: IFoo.Foo=11 IBaz.Foo=11 IBaz.Baz=19 IFoo(IBaz).Foo=11 IBaz2.Foo=11 IBaz2.Baz=19 IBaz2.Baz2=29
IBaz alone: IBaz.Foo=2 IBaz.Baz=39 IFoo(IBaz).Foo=2
virtual base: IFoo.Foo=40 IBaz.Foo=40 IBaz.Baz=49 IFoo(IBaz).Foo=40
virtual descendant: IFoo.Foo=41 IBaz.Foo=41 IBaz.Baz=49 IFoo(IBaz).Foo=41
IFoo base: IFoo.Foo=50
IBaz descendant: IFoo.Foo=51 IBaz.Foo=51 IBaz.Baz=59 IFoo(IBaz).Foo=51
agree child: IFoo.Foo=1 IBaz.Foo=1 IBaz.Baz=9 IFoo(IBaz).Foo=1
agree converted: 1 1 9
three converted: 11 11 19 11 19 29
IBaz alone converted: 2 2
virtual descendant converted: 41 41 49
IBaz descendant converted: 51 51 59
agree child converted: 1 1
*)
