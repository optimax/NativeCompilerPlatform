program InterfaceBaseNotListed;

{ A class that lists an interface and not its bases, asked for a base, as dcc64 37.0 answers (TO-DO-PAS "Native Pascal: C#
  Using Pascal's Classes, the Pascal Part"; the across draft's section 7.11): the object's GetInterface, Supports of the
  object or of an interface, QueryInterface and an as cast find IDerived and neither IBase nor IInterface, which the class
  does not list, while an assignment of the IDerived to an IBase takes the reference as it is; a TInterfacedObject, which
  lists IInterface, is found as one. dcc64's output. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  IBase = interface
    ['{55555555-2222-4333-8444-555555555561}']
    function Base: Integer;
  end;

  IDerived = interface(IBase)
    ['{55555555-2222-4333-8444-555555555562}']
    function Derived: Integer;
  end;

  TOnlyDerived = class(TObject, IDerived)
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    function Base: Integer;
    function Derived: Integer;
  end;

  TCountedDerived = class(TInterfacedObject, IDerived)
    function Base: Integer;
    function Derived: Integer;
  end;

function TOnlyDerived.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  if GetInterface(IID, Obj) then
    Result := 0
  else
    Result := E_NOINTERFACE;
end;

function TOnlyDerived._AddRef: Integer;
begin
  Result := -1;
end;

function TOnlyDerived._Release: Integer;
begin
  Result := -1;
end;

function TOnlyDerived.Base: Integer;
begin
  Result := 1;
end;

function TOnlyDerived.Derived: Integer;
begin
  Result := 2;
end;

function TCountedDerived.Base: Integer;
begin
  Result := 3;
end;

function TCountedDerived.Derived: Integer;
begin
  Result := 4;
end;

var
  O: TOnlyDerived;
  C: TCountedDerived;
  D: IDerived;
  B: IBase;
  U: IInterface;
begin
  O := TOnlyDerived.Create;
  WriteLn('GetInterface IDerived ', O.GetInterface(IDerived, D), ' ', D <> nil);
  WriteLn('GetInterface IBase ', O.GetInterface(IBase, B), ' ', B <> nil);
  WriteLn('GetInterface IInterface ', O.GetInterface(IInterface, U), ' ', U <> nil);
  WriteLn('Supports object IDerived ', Supports(O, IDerived));
  WriteLn('Supports object IBase ', Supports(O, IBase));
  WriteLn('Supports object IInterface ', Supports(O, IInterface));
  WriteLn('Supports interface IBase ', Supports(D, IBase, B), ' ', B <> nil);
  WriteLn('Supports interface IInterface ', Supports(D, IInterface, U), ' ', U <> nil);
  WriteLn('QueryInterface IBase ', D.QueryInterface(IBase, B) = 0, ' ', B <> nil);
  B := D;
  WriteLn('assigned ', B.Base, ' ', D.Derived);
  B := nil;
  try
    B := D as IBase;
    WriteLn('as IBase ', B.Base);
  except
    on E: Exception do WriteLn('as IBase: ', E.ClassName, ': ', E.Message);
  end;
  D := nil;
  O.Free;
  C := TCountedDerived.Create;
  D := C;
  WriteLn('counted Supports IBase ', Supports(D, IBase), ' IInterface ', Supports(D, IInterface), ' IDerived ', Supports(D, IDerived));
  WriteLn('counted GetInterface IBase ', C.GetInterface(IBase, B), ' ', B <> nil);
  D := nil;
end.
(* Output:
GetInterface IDerived TRUE TRUE
GetInterface IBase FALSE FALSE
GetInterface IInterface FALSE FALSE
Supports object IDerived TRUE
Supports object IBase FALSE
Supports object IInterface FALSE
Supports interface IBase FALSE FALSE
Supports interface IInterface FALSE FALSE
QueryInterface IBase FALSE FALSE
assigned 1 2
as IBase: EIntfCastError: Interface not supported
counted Supports IBase FALSE IInterface TRUE IDerived TRUE
counted GetInterface IBase FALSE FALSE
*)
