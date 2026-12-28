program InterfaceImplementationErrors;

{ A class's methods that do not implement an interface it lists (TO-DO-PAS "Native Pascal: E2291 for an Implementation of
  Another Calling Convention"), as dcc64 37.0 reports them at the class: E2291 for each interface method no method of the
  class or an ancestor implements, the listed interface's own methods first and then its parent's, each in its order. A
  method of the name and parameters but of another calling convention does not implement it (stdcall for a method
  declared without one, register or cdecl for a COM interface's stdcall one, an ancestor's), nor does one of other
  parameters or a class method; an explicit register is the default's. A method resolution clause naming a method of
  another convention is E2003 for that method. }

{$APPTYPE CONSOLE}

type
  IBase = interface
    procedure Run;
  end;

  IFoo = interface(IBase)
    function Value: Integer;
    procedure Stop;
  end;

  ICom = interface(IUnknown)
    ['{2B7F1C64-0D3E-4A59-8F21-6C4D9B0E7A35}']
    function Value: Integer; stdcall;
  end;

  TMissingTwo = class(TInterfacedObject, IFoo)
    function Value: Integer;
  end;

  TWrongConvention = class(TInterfacedObject, IFoo)
    procedure Run; stdcall;
    function Value: Integer;
    procedure Stop;
  end;

  TComRegister = class(TInterfacedObject, ICom)
    function Value: Integer;
  end;

  TComCdecl = class(TInterfacedObject, ICom)
    function Value: Integer; cdecl;
  end;

  TResolved = class(TInterfacedObject, IFoo)
    procedure DoRun; stdcall;
    procedure IFoo.Run = DoRun;
    function Value: Integer;
    procedure Stop;
  end;

  TAncestor = class(TInterfacedObject)
    procedure Run; stdcall;
  end;

  TFromAncestor = class(TAncestor, IFoo)
    function Value: Integer;
    procedure Stop;
  end;

  TWrongParams = class(TInterfacedObject, IBase)
    procedure Run(X: Integer);
  end;

  TClassMethod = class(TInterfacedObject, IBase)
    class procedure Run;
  end;

  TResolvedGood = class(TInterfacedObject, IFoo)
    procedure DoRun;
    procedure IFoo.Run = DoRun;
    function Value: Integer;
    procedure Stop;
  end;

  TNone = class(TInterfacedObject, IFoo)
  end;

  TGood = class(TInterfacedObject, IFoo)
    procedure Run; register;
    function Value: Integer;
    procedure Stop;
  end;

  TComGood = class(TInterfacedObject, ICom)
    function Value: Integer; stdcall;
  end;

function TMissingTwo.Value: Integer; begin Result := 0; end;
procedure TWrongConvention.Run; begin end;
function TWrongConvention.Value: Integer; begin Result := 0; end;
procedure TWrongConvention.Stop; begin end;
function TComRegister.Value: Integer; begin Result := 0; end;
function TComCdecl.Value: Integer; begin Result := 0; end;
procedure TResolved.DoRun; begin end;
function TResolved.Value: Integer; begin Result := 0; end;
procedure TResolved.Stop; begin end;
procedure TAncestor.Run; begin end;
function TFromAncestor.Value: Integer; begin Result := 0; end;
procedure TFromAncestor.Stop; begin end;
procedure TWrongParams.Run(X: Integer); begin end;
class procedure TClassMethod.Run; begin end;
procedure TResolvedGood.DoRun; begin end;
function TResolvedGood.Value: Integer; begin Result := 0; end;
procedure TResolvedGood.Stop; begin end;
procedure TGood.Run; begin end;
function TGood.Value: Integer; begin Result := 0; end;
procedure TGood.Stop; begin end;
function TComGood.Value: Integer; begin Result := 0; end;

begin
end.
