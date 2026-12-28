program DispinterfaceTypes;

{$APPTYPE CONSOLE}

// A dispinterface's methods' and properties' types, as dcc64 37.0 refuses them (TO-DO-PAS "Native Pascal: An Interface's inline, a Dispinterface's Untyped Parameter and Two Ancestors, as
// dcc64", its probes): those an automated
// section does not take E2176 at the token after them, an untyped parameter's after its names; and a dispinterface of
// two ancestors or more, E2228, after which dcc64 reads no GUID, E2229 at the token after it. dcc64's lines. Written for
// these checks.

type
  IA = interface end;
  IB = interface end;
  D1 = dispinterface
    ['{11111111-1111-1111-1111-111111111111}']
    procedure A(var X); dispid 1;
    procedure B(const Y); dispid 2;
    procedure C(X: Integer; out Z); dispid 3;
    function F(var X): Integer; dispid 4;
    procedure G(X: TObject); dispid 5;
    procedure H(X: Boolean); dispid 6;
    function K: Pointer; dispid 7;
    property P: TObject dispid 8;
    procedure L(X: WideString; Y: OleVariant; Z: IDispatch); dispid 9;
    property Q: Integer dispid 10;
  end;
  D2 = dispinterface(IA, IB)
    ['{22222222-2222-2222-2222-222222222222}']
    procedure A; dispid 1;
  end;
  D3 = dispinterface(IA, IB)
    procedure A; dispid 1;
  end;
  D4 = dispinterface(IA)
    ['{44444444-4444-4444-4444-444444444444}']
    procedure A; dispid 1;
  end;

begin
end.
