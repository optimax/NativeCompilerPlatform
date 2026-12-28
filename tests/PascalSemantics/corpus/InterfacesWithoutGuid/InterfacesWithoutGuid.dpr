program InterfacesWithoutGuid;
{ An interface type without a GUID given where a TGUID is taken, which dcc64 37.0 refuses with E2232 (TO-DO-PAS "Native
  Pascal: E2232 for an Interface Without a GUID Given as a TGUID"): to Supports, GetInterface and QueryInterface, to a
  TGUID parameter by value, const or var (E2232, not the var's E2197), to an untyped one, to overloads of TGUID and
  Pointer, as an element of an open or a dynamic array of TGUID, assigned to a TGUID, to a record's field and Result, as
  a constant's value, typed or not, and an initialized variable's; a descendant of an interface with a GUID that gives
  none, a generic interface's instance, and an alias, named as its interface. An interface with a GUID as a typed
  constant's value or an element of an array constant is E2010 naming 'AnsiString'; given to a var TGUID parameter
  E2197. Written for these checks. }

{$APPTYPE CONSOLE}

uses System.SysUtils;

type
  INoGuid = interface
    procedure M;
  end;

  IWithGuid = interface
    ['{11111111-2222-3333-4444-555555555555}']
    procedure N;
  end;

  IChild = interface(IWithGuid)
    procedure P;
  end;

  IGen<T> = interface
    procedure Q;
  end;

  IAlias = INoGuid;

  TImpl = class(TInterfacedObject, INoGuid, IWithGuid)
    procedure M;
    procedure N;
  end;

  TRec = record
    G: TGUID;
  end;

const
  C1 = INoGuid;
  C2: TGUID = INoGuid;
  C3: array[0..1] of TGUID = (IWithGuid, INoGuid);
  C4: TGUID = IWithGuid;

var
  G3: TGUID = INoGuid;

procedure TImpl.M; begin end;
procedure TImpl.N; begin end;

procedure TakeGuid(const G: TGUID);
begin
end;

procedure TakeGuidValue(G: TGUID);
begin
end;

procedure TakeGuidVar(var G: TGUID);
begin
end;

procedure TakeUntyped(const X);
begin
end;

procedure TakeOver(const G: TGUID); overload;
begin
end;

procedure TakeOver(P: Pointer); overload;
begin
end;

procedure TakeOpen(const A: array of TGUID);
begin
end;

function F: TGUID;
begin
  Result := INoGuid;
end;

var
  O: TObject;
  I: IInterface;
  X: INoGuid;
  G: TGUID;
  R: TRec;
  A: array of TGUID;
  B: Boolean;
begin
  O := TImpl.Create;
  I := TImpl.Create;
  B := Supports(O, INoGuid);
  B := Supports(O, INoGuid, X);
  B := Supports(I, INoGuid);
  B := Supports(I, INoGuid, X);
  B := Supports(TImpl, INoGuid);
  B := O.GetInterface(INoGuid, X);
  I.QueryInterface(INoGuid, X);
  TakeGuid(INoGuid);
  TakeGuidValue(INoGuid);
  TakeGuidVar(INoGuid);
  TakeGuidVar(IWithGuid);
  TakeUntyped(INoGuid);
  TakeOver(INoGuid);
  TakeOpen([IWithGuid, INoGuid]);
  A := [INoGuid];
  G := INoGuid;
  R.G := INoGuid;
  B := IsEqualGUID(INoGuid, IWithGuid);
  B := Supports(O, IChild);
  B := Supports(O, IGen<Integer>);
  B := Supports(O, IAlias);
  B := Supports(O, INoGuid) and Supports(O, INoGuid);
  B := Supports(O, IWithGuid);
  TakeGuid(IWithGuid);
  G := IWithGuid;
  WriteLn(B);
end.
