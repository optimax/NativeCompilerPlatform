program DispinterfacePlatform;

{$APPTYPE CONSOLE}

// Dispinterfaces with their GUIDs, each a platform symbol to dcc64 37.0 (TO-DO-PAS "Native Pascal: E2229 for a
// Dispinterface Without Its GUID"): W1002 where one is named, as for a type declared platform (TO-DO-PAS "Native Pascal:
// W1000 for a Deprecated Symbol"): in a declaration twice, named with its unit's name in front once, in the statements once,
// a pointer's target once where it is read and once more at its type section's end; nothing within its own declaration,
// for an alias's uses, nor where {$WARN SYMBOL_PLATFORM OFF} is in force or in a platform routine's body. An interface is
// none. dcc64's lines. Written for these checks.

uses
  DispinterfaceUnit;

type
  IDisp = dispinterface
    ['{00000000-0000-0000-C000-000000000046}']
    procedure M; dispid 1;
    function Me: IDisp; dispid 2;
  end;
  II = interface
    ['{20000000-0000-0000-C000-000000000046}']
    procedure M;
  end;
  TArr = array of IDisp;
  TAlias = IDisp;
  TC = class
    F: IDisp;
    function G: IDisp;
  end;
  TPD = ^IDisp;
  IFwd = dispinterface;
  TUsesFwd = class
    F: IFwd;
  end;
  IFwd = dispinterface
    ['{30000000-0000-0000-C000-000000000046}']
    procedure N; dispid 3;
  end;

function TC.G: IDisp;
begin
  Result := F;
end;

procedure Loc;
var
  L: IDisp;
  Q: DispinterfaceUnit.IUD;
begin
  L := nil;
  Q := nil;
  if (L = nil) and (Q = nil) then
    WriteLn;
end;

procedure Plat; platform;
var
  L: IDisp;
begin
  L := nil;
  if L = nil then
    WriteLn;
end;

var
  D: IDisp;
  A: TAlias;
  U: IUD;
  X: II;
  Ptr: Pointer;
begin
  D := nil;
  A := D;
  U := nil;
  X := nil;
  Ptr := nil;
  D := IDisp(Ptr);
  {$WARN SYMBOL_PLATFORM OFF}
  D := IDisp(Ptr);
  Plat;
  {$WARN SYMBOL_PLATFORM ON}
  if SizeOf(IDisp) = 8 then
    var V: IDisp := nil;
  if (A = nil) and (U = nil) and (X = nil) then
    Loc;
end.
