program GuidConstants;
{ TGUID constants from strings (TO-DO-PAS "Native Pascal: GUID Constants from Strings"), as Delphi converts them: typed
  constants of TGUID given a string, a string constant (an untyped one too) given where a TGUID is expected, as an
  argument, in an assignment and as a default parameter, an interface's GUID from an untyped constant, StringToGUID of a
  constant and GUIDToString back, and Winapi.ActiveX's IID_ constants, given to CoCreateInstance. }
uses
  Winapi.Windows, Winapi.ActiveX, System.SysUtils;

const
  SID_Shapes = '{6F1C2A43-8D3B-4E57-9A61-2B7C4D5E6F70}';
  CLSID_ShellLink: TGUID = '{00021401-0000-0000-C000-000000000046}';
  Pair: array[0..1] of TGUID = ('{00000000-0000-0000-C000-000000000046}', '{0000010C-0000-0000-C000-000000000046}');

type
  IShapes = interface
    [SID_Shapes]
    function Count: Integer;
  end;

  TShapes = class(TInterfacedObject, IShapes)
    function Count: Integer;
  end;

  TKeyed = record
    Name: string;
    ID: TGUID;
  end;

const
  Keyed: TKeyed = (Name: 'persist'; ID: '{0000010C-0000-0000-C000-000000000046}');

function TShapes.Count: Integer;
begin
  Result := 3;
end;

function Describe(const ID: TGUID): string;
begin
  Result := GUIDToString(ID);
end;

function IsLink(const ID: TGUID; const Expected: TGUID = '{00021401-0000-0000-C000-000000000046}'): Boolean;
begin
  Result := IsEqualGUID(ID, Expected);
end;

var
  G: TGUID;
  Link: IPersistFile;
  Shapes: IShapes;
begin
  WriteLn('typed: ', GUIDToString(CLSID_ShellLink), ' ', CLSID_ShellLink.D1 = $00021401, ' ', CLSID_ShellLink.D4[0] = $C0);
  WriteLn('array: ', GUIDToString(Pair[1]), ' ', IsEqualGUID(Pair[0], IUnknown));
  WriteLn('record: ', Keyed.Name, ' ', IsEqualGUID(Keyed.ID, IPersist));
  WriteLn('argument: ', Describe('{12345678-9ABC-DEF0-1234-56789ABCDEF0}'));
  G := '{0000010B-0000-0000-C000-000000000046}';
  WriteLn('assigned: ', IsEqualGUID(G, IPersistFile));
  G := SID_Shapes;
  WriteLn('from an untyped constant: ', IsEqualGUID(G, IShapes));
  WriteLn('default: ', IsLink(CLSID_ShellLink), ' ', IsLink(G));
  WriteLn('StringToGUID: ', IsEqualGUID(StringToGUID(SID_Shapes), IShapes));
  Shapes := TShapes.Create;
  WriteLn('interface by its constant: ', Supports(Shapes, SID_Shapes), ' ', (Shapes as IShapes).Count);
  WriteLn('IID_ constants: ', IsEqualGUID(IID_IUnknown, IUnknown), ' ', IsEqualGUID(IID_IStream, IStream), ' ', IsEqualGUID(IID_IPersistFile, IPersistFile));
  CoInitialize(nil);
  WriteLn('created: ', CoCreateInstance(CLSID_ShellLink, nil, CLSCTX_INPROC_SERVER, IID_IPersistFile, Link) = S_OK, ' ', Assigned(Link));
  Link := nil;
  CoUninitialize;
end.

(* Output:
typed: {00021401-0000-0000-C000-000000000046} TRUE TRUE
array: {0000010C-0000-0000-C000-000000000046} TRUE
record: persist TRUE
argument: {12345678-9ABC-DEF0-1234-56789ABCDEF0}
assigned: TRUE
from an untyped constant: TRUE
default: TRUE FALSE
StringToGUID: TRUE
interface by its constant: TRUE 3
IID_ constants: TRUE TRUE TRUE
created: TRUE TRUE
*)
