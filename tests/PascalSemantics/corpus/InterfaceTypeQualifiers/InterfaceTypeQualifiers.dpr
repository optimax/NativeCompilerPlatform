program InterfaceTypeQualifiers;
{ An interface's type before a member's name, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: A Helper's Method's
  Address as a Pointer"): E2671 whatever the member, after @ or Addr, called or read; a method through an interface
  variable after @ is E2036 (MethodAddressErrors). The legal cases beside them: a method resolution clause, the interface
  as a TGUID, its methods through a variable. }

{$APPTYPE CONSOLE}

type
  IFoo = interface
    ['{0B1C2D3E-4F50-4617-8293-A4B5C6D7E8F9}']
    procedure Go;
    function Get: Integer;
    property Value: Integer read Get;
  end;

  TFoo = class(TInterfacedObject, IFoo)
    procedure Go;
    function Get: Integer;
    procedure IFoo.Go = Go;
  end;

procedure TFoo.Go; begin end;
function TFoo.Get: Integer; begin Result := 1; end;

var
  P: Pointer;
  I: IFoo;
  N: Integer;
  G: TGUID;
begin
  P := @IFoo.Go;
  P := Addr(IFoo.Go);
  P := @IFoo.Get;
  IFoo.Go;
  N := IFoo.Get;
  N := IFoo.Value;
  P := @I.Go;
  // Legal.
  I := TFoo.Create;
  I.Go;
  N := I.Get + I.Value;
  G := IFoo;
  WriteLn(N);
end.
