program GuidComparisonErrors;
{ An interface type's name beside an operator, its GUID, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: A TGUID
  Compared With an Interface Type"): E2232 for an interface without a GUID, on either side; E2015 beside an integer,
  nil, an object, an interface, a class's name, for an order and for +, and for an order of two TGUIDs. Written for
  these checks. }

type
  IFoo = interface
    ['{11111111-2222-4333-8444-555555555551}']
  end;

  INoGuid = interface
  end;

  TFoo = class
  end;

var
  G: TGUID;
  F: IFoo;
  O: TObject;
  B: Boolean;
  N: Integer;
begin
  B := INoGuid = G;
  B := G = INoGuid;
  B := INoGuid = IFoo;
  B := IFoo = 5;
  B := IFoo = nil;
  B := IFoo < G;
  B := O = IFoo;
  B := F = IFoo;
  B := IFoo = TFoo;
  B := IFoo + G = G;
  B := G > G;
  N := Ord(IFoo = G);
end.
