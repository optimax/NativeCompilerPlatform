program InterfacePointerComparisons;

{ An interface compared for equality with a pointer, either way round, with = and <>, an untyped Pointer, a typed one, an
  anonymous one, a pointer to an interface, a PChar, @X and a typed pointer's constant nil, a COM interface's and an
  IInterface's too, is E2010 naming both, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: E2010 for an Interface
  Compared With a Pointer"); an untyped Pointer's constant nil (Pointer(nil), Pointer(0)) is compared as nil, and so are
  an interface and a pointer beside nil, a pointer cast from an interface and an interface cast from a pointer; an order
  of an interface and a pointer is E2008, as before. }

{$APPTYPE CONSOLE}

type
  IFoo = interface
    ['{7B2C0004-0000-4000-8000-000000000001}']
  end;

  ICom = interface(IUnknown)
    ['{7B2C0004-0000-4000-8000-000000000003}']
    function Com: Integer; stdcall;
  end;

  PFoo = ^IFoo;

var
  I: IFoo;
  U: IInterface;
  C: ICom;
  P: Pointer;
  PI: PInteger;
  Q: ^Integer;
  PF: PFoo;
  PC: PChar;
  X: Integer;
  Ok: Boolean;
begin
  Ok := I = P;
  Ok := P = I;
  Ok := I <> P;
  Ok := P <> I;
  Ok := U = P;
  Ok := C = P;
  Ok := P = C;
  Ok := I = PI;
  Ok := PI = I;
  Ok := I = Q;
  Ok := I = PF;
  Ok := I = PC;
  Ok := I = @X;
  Ok := @X = I;
  Ok := I = Pointer(nil);
  Ok := I = Pointer(0);
  Ok := I = Pointer(1);
  Ok := I = PInteger(nil);
  Ok := PChar(nil) = I;
  Ok := Pointer(nil) <> C;
  if I = P then
    Ok := False;
  Ok := I < P;
  Ok := P > I;
  Ok := I = nil;
  Ok := P = nil;
  Ok := Pointer(I) = P;
  Ok := P = Pointer(I);
  Ok := I = IFoo(P);
  Ok := PF^ = I;
  if Ok then
    WriteLn(Ok);
end.
