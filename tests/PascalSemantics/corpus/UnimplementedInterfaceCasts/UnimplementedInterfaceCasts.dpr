program UnimplementedInterfaceCasts;

{ An object cast to an interface its class does not implement, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: E2010
  for a Class Given to an Interface It Lists Only Through a Descendant Interface"): E2010 naming the interface and the
  class, where no error came before it in its unit, a TObject's too; after one, nothing, a class's that lists only a
  descendant of the interface; as of a cast to a reference to type (the corpus's ReferenceTypecastErrors). A cast to an
  interface the class or an ancestor lists is the interface. }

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

  TCounted = class(TInterfacedObject, ICounted)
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

procedure TCounted.Count;
begin
end;

var
  I: IInterface;
  C: ICounted;
  O: TPlain;
  OC: TCounted;
  OT: TObject;
begin
  O := TPlain.Create;
  OC := TCounted.Create;
  OT := TObject.Create;
  C := ICounted(O);
  I := IInterface(OC);
  C := ICounted(OC);
  if IInterface(OT) = nil then
    WriteLn;
  I := IInterface(O);
  C := ICounted(OT);
end.
