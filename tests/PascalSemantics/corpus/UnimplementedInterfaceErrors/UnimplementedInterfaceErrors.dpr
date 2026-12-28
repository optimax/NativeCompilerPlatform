program UnimplementedInterfaceErrors;

{ A class implements an interface it or an ancestor lists itself, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: E2010
  for a Class Given to an Interface It Lists Only Through a Descendant Interface"): an object of a class that lists only
  ICounted, a descendant of IInterface, given to an IInterface is E2010 naming both, where no error came before it in its
  unit; after one, nothing, assigned, passed or cast, a descendant class's object too, an object of a class that lists only
  a descendant of ICounted given to an ICounted, and a TObject given to a reference to type. Beside them as is E2015 (the
  class lists no IInterface), of overloads of an IInterface and a TObject the TObject's is taken, of overloads of an
  IInterface and a string none (E2250), and a generic type's interface constraint is E2514. A class that lists IInterface
  too, descends from TInterfacedObject or from a class that lists the interface, implements it. }

{$APPTYPE CONSOLE}

uses System.SysUtils;

type
  ICounted = interface
    ['{6A1B2C3D-0001-4000-8000-000000000001}']
    procedure Count;
  end;
  ICounted2 = interface(ICounted)
    ['{6A1B2C3D-0001-4000-8000-000000000002}']
    procedure Count2;
  end;
  TRI = reference to function: Integer;

  TBase = class
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    procedure Count;
    procedure Count2;
  end;
  TPlain = class(TBase, ICounted)
  end;
  TPlainSub = class(TPlain)
  end;
  TOnly2 = class(TBase, ICounted2)
  end;
  TPlain2 = class(TPlain, ICounted2)
  end;
  TBoth = class(TPlain, IInterface)
  end;
  TCounted = class(TInterfacedObject, ICounted)
    procedure Count;
  end;

  TGI<T: IInterface> = class
  end;
  TGC<T: ICounted> = class
  end;

function TBase.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  if GetInterface(IID, Obj) then Result := 0 else Result := E_NOINTERFACE;
end;

function TBase._AddRef: Integer;
begin
  Result := -1;
end;

function TBase._Release: Integer;
begin
  Result := -1;
end;

procedure TBase.Count;
begin
end;

procedure TBase.Count2;
begin
end;

procedure TCounted.Count;
begin
end;

procedure Take(const I: IInterface);
begin
end;

procedure Over(const I: IInterface); overload;
begin
end;

procedure Over(O: TObject); overload;
begin
end;

procedure Over2(const I: IInterface); overload;
begin
end;

procedure Over2(const S: string); overload;
begin
end;

var
  I: IInterface;
  C: ICounted;
  R: TRI;
  O: TPlain;
  O2: TOnly2;
  OT: TObject;
  GI: TGI<TCounted>;
  GC: TGC<TPlain2>;
begin
  O := TPlain.Create;
  O2 := TOnly2.Create;
  OT := TObject.Create;
  I := TCounted.Create;
  I := TBoth.Create;
  C := TCounted.Create;
  C := O;
  C := TPlain2.Create;
  Take(TBoth.Create);
  I := IInterface(TBoth.Create);
  I := TPlain.Create;
  I := O;
  I := TPlainSub.Create;
  C := O2;
  Take(O);
  I := IInterface(O);
  R := OT;
  I := O as IInterface;
  C := O2 as ICounted;
  Over(O);
  Over2(O);
  TGI<TPlain>.Create.Free;
  TGC<TOnly2>.Create.Free;
  GI := TGI<TCounted>.Create;
  GC := TGC<TPlain2>.Create;
end.
