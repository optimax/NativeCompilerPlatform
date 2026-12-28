program GuidComparisons;

{ TGUIDs compared, as dcc64 37.0 compares them (TO-DO-PAS "Native Pascal: A TGUID Compared With an Interface Type"): =
  and <> of two TGUIDs, and of a TGUID and an interface type's name, which is its GUID, on either side, an alias's, a
  typed constant's and an interface type's constant's too, and of two interface types' names; IInterface and IUnknown
  one GUID. dcc64's output. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  IFoo = interface
    ['{11111111-2222-4333-8444-555555555551}']
  end;

  IBar = interface
    ['{11111111-2222-4333-8444-555555555552}']
  end;

  IFooAlias = IFoo;

const
  FooID: TGUID = '{11111111-2222-4333-8444-555555555551}';
  BarIntf = IBar;

function Check(const IID: TGUID): string;
begin
  if IID = IFoo then
    Result := 'IFoo'
  else if IID = IBar then
    Result := 'IBar'
  else if IInterface = IID then
    Result := 'IInterface'
  else
    Result := 'other';
end;

var
  G, H: TGUID;
  P: PGUID;
begin
  G := IFoo;
  H := IBar;
  WriteLn('G = H ', G = H, ' G <> H ', G <> H, ' G = G ', G = G);
  WriteLn('G = IFoo ', G = IFoo, ' IFoo = G ', IFoo = G, ' G <> IFoo ', G <> IFoo, ' IFoo <> G ', IFoo <> G);
  WriteLn('G = IBar ', G = IBar, ' G <> IBar ', G <> IBar);
  WriteLn('alias ', G = IFooAlias, ' constant ', FooID = IFoo, ' interface constant ', G = BarIntf, ' ', H = BarIntf);
  WriteLn(Check(IFoo), ' ', Check(IBar), ' ', Check(IInterface), ' ', Check(IUnknown), ' ',
    Check(StringToGUID('{11111111-2222-4333-8444-555555555559}')));
  P := @G;
  WriteLn('pointer ', P^ = IFoo);
  WriteLn('both types ', IFoo = IBar, ' ', IFoo = IFoo, ' ', IFoo <> IBar, ' ', IUnknown = IInterface);
  G.D4[7] := G.D4[7] xor 1;
  WriteLn('last byte ', G = IFoo, ' ', G <> IFoo);
  G := IFoo;
  G.D1 := 0;
  WriteLn('first part ', G = IFoo, ' ', Ord(G = IFoo));
end.
(* Output:
G = H FALSE G <> H TRUE G = G TRUE
G = IFoo TRUE IFoo = G TRUE G <> IFoo FALSE IFoo <> G FALSE
G = IBar FALSE G <> IBar TRUE
alias TRUE constant TRUE interface constant FALSE TRUE
IFoo IBar IInterface IInterface other
pointer TRUE
both types FALSE TRUE TRUE TRUE
last byte FALSE TRUE
first part FALSE 0
*)
