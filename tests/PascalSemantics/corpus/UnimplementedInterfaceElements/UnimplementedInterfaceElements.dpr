program UnimplementedInterfaceElements;

{ An object given to an interface its class does not implement as an element of a bracketed list, as dcc64 37.0 reports
  it (TO-DO-PAS "Native Pascal: E2010 for a Class Given to an Interface It Lists Only Through a Descendant Interface"): to
  an open array of IInterface, E2010 naming the element type and the class, where no error came before it in its unit;
  after one, nothing, to an open or a dynamic array or as an argument, but other errors (E2250). }

{$APPTYPE CONSOLE}

uses System.SysUtils;

type
  ICounted = interface
    ['{6A1B2C3D-0001-4000-8000-000000000001}']
    procedure Count;
  end;

  TPlain = class(TObject, ICounted)
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    procedure Count;
  end;

function TPlain.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  if GetInterface(IID, Obj) then Result := 0 else Result := E_NOINTERFACE;
end;

function TPlain._AddRef: Integer;
begin
  Result := -1;
end;

function TPlain._Release: Integer;
begin
  Result := -1;
end;

procedure TPlain.Count;
begin
end;

procedure Take(const I: IInterface);
begin
end;

procedure TakeAll(const A: array of IInterface);
begin
end;

procedure Over2(const I: IInterface); overload;
begin
end;

procedure Over2(const S: string); overload;
begin
end;

var
  O: TPlain;
  OC: TInterfacedObject;
  DA: TArray<IInterface>;
begin
  O := TPlain.Create;
  OC := TInterfacedObject.Create;
  TakeAll([OC]);
  DA := [OC];
  TakeAll([OC, O]);
  TakeAll([O]);
  DA := [O];
  DA := [OC, O];
  Take(O);
  Over2(O);
end.
