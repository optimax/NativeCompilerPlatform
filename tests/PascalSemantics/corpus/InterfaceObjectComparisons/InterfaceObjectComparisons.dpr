program InterfaceObjectComparisons;

{ An interface compared for equality with an object, of a class that implements it or not, either way round, with = and
  <>, a COM interface's too, and a new object, is E2015, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: E2015 for an
  Interface Compared With an Object"); an interface or an object beside nil, two interfaces, and an IInterface beside
  another interface are compared; an interface beside a class reference is E2008, an order of an interface and an object
  E2015, as before. }

{$APPTYPE CONSOLE}

type
  IFoo = interface
    ['{7B2C0003-0000-4000-8000-000000000001}']
  end;

  IBar = interface(IFoo)
    ['{7B2C0003-0000-4000-8000-000000000002}']
  end;

  ICom = interface(IUnknown)
    ['{7B2C0003-0000-4000-8000-000000000003}']
    function Com: Integer; stdcall;
  end;

  TWith = class(TInterfacedObject, IFoo, ICom)
    function Com: Integer; stdcall;
  end;

  TWithout = class(TObject)
  end;

  TClassRef = class of TWith;

function TWith.Com: Integer;
begin
  Result := 1;
end;

var
  I: IFoo;
  B: IBar;
  U: IInterface;
  C: ICom;
  W: TWith;
  O: TWithout;
  R: TClassRef;
  Ok: Boolean;
begin
  Ok := I = W;
  Ok := W = I;
  Ok := I <> W;
  Ok := W <> I;
  Ok := I = O;
  Ok := O = I;
  Ok := I <> O;
  Ok := U = W;
  Ok := W = U;
  Ok := B = W;
  Ok := C = W;
  Ok := W <> C;
  Ok := I = TWith.Create;
  Ok := TWith.Create = I;
  if I = W then
    Ok := False;
  Ok := I = nil;
  Ok := nil = I;
  Ok := W = nil;
  Ok := I = B;
  Ok := U = I;
  Ok := C = nil;
  Ok := I = R;
  Ok := I < W;
  if Ok then
    WriteLn(Ok);
end.
