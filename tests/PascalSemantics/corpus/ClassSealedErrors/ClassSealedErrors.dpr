program ClassSealedErrors;
{ What dcc64 37.0 refuses of a class declared sealed (TO-DO-PAS "Native Pascal: Delphi's sealed Classes as HNIR's Sealed
  Classes"), on its lines and with its codes: a class derived from a sealed class is E2353 at the token after its
  heritage, on the next line where that is, a generic one, one that lists an interface and one without members too, and
  a class derived from it E2353 too, naming its own ancestor; one declared forward and then sealed is sealed; a class
  helper for a sealed class is no descendant. Written for these checks. }

{$APPTYPE CONSOLE}

type
  TBase = class
  end;

  TSealed = class sealed(TBase)
    procedure Hello;
  end;

  TForward = class;

  TDerived = class(TSealed) end;

  TGrand = class(TDerived)
  end;

  TGen<T> = class(TSealed)
  end;

  TLine = class(
    TSealed)
  end;

  TListed = class(TSealed, IInterface)
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
  end;

  TShort = class(TSealed);

  TForward = class sealed
  end;

  TFromForward = class(TForward)
  end;

  TSealedHelper = class helper for TSealed
    procedure Hi;
  end;

procedure TSealed.Hello;
begin
end;

function TListed.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  Result := 0;
end;

function TListed._AddRef: Integer;
begin
  Result := 1;
end;

function TListed._Release: Integer;
begin
  Result := 1;
end;

procedure TSealedHelper.Hi;
begin
end;

begin
  TGrand.Create.Hello;
end.
