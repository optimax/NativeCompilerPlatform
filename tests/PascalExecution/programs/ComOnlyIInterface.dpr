program ComOnlyIInterface;

{ A class whose objects are COM objects and that lists no Native Pascal interface (TO-DO-PAS "Native Pascal: The Object
  Models Unified, the Pascal Part"; Documents/architecture/object-model-v1-draft.md, section 6, item 8): GetInterface and
  Supports, which read its class's descriptor, find no IInterface it does not list, from the object and from the class, as
  Delphi's interface table has none, though a COM reference to it converts to IInterface as the object's; they find the COM
  interface it lists, and a descendant that lists a Native Pascal interface is asked by its own table first. dcc64's output. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  ICom = interface(IUnknown)
    ['{88888888-2222-4333-8444-555555555541}']
    function Com: Integer; stdcall;
  end;

  IPas = interface
    ['{88888888-2222-4333-8444-555555555545}']
    function Pas: Integer;
  end;

  TComOnly = class(TObject, ICom)
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    function Com: Integer; stdcall;
  end;

  TComAndPas = class(TComOnly, IPas)
    function Pas: Integer;
  end;

function TComOnly.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  if GetInterface(IID, Obj) then Result := 0 else Result := E_NOINTERFACE;
end;

function TComOnly._AddRef: Integer;
begin
  Result := -1;
end;

function TComOnly._Release: Integer;
begin
  Result := -1;
end;

function TComOnly.Com: Integer;
begin
  Result := 7;
end;

function TComAndPas.Pas: Integer;
begin
  Result := 8;
end;

var
  O: TComOnly;
  B: TComAndPas;
  U: IInterface;
  C: ICom;
  P: IPas;
begin
  O := TComOnly.Create;
  WriteLn(O.GetInterface(IInterface, U), ' ', U = nil);
  WriteLn(Supports(O, IInterface), ' ', Supports(TComOnly, IInterface), ' ', Supports(O, IUnknown));
  WriteLn(O.GetInterface(ICom, C), ' ', C.Com, ' ', Supports(TComOnly, ICom));
  C := O;
  U := C;
  WriteLn(U <> nil, ' ', U._AddRef);
  U := nil;
  C := nil;
  B := TComAndPas.Create;
  WriteLn(B.GetInterface(IInterface, U), ' ', Supports(TComAndPas, IInterface));
  WriteLn(B.GetInterface(IPas, P), ' ', P.Pas, ' ', Supports(B, ICom));
  P := nil;
  B.Free;
  O.Free;
end.

(* Output:
FALSE TRUE
FALSE FALSE FALSE
TRUE 7 TRUE
TRUE -1
FALSE FALSE
TRUE 8 TRUE
*)
