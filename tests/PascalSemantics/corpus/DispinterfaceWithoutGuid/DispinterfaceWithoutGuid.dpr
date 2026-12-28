program DispinterfaceWithoutGuid;

{$APPTYPE CONSOLE}

// Dispinterfaces declared without their GUIDs, as dcc64 37.0 reports them (TO-DO-PAS "Native Pascal: E2229 for a
// Dispinterface Without Its GUID"): E2229 at the token after the dispinterface keyword (a member's, end's), not for a
// forward declaration; a routine's (E2059 at that token) none more, its flood control leaving it out. Each dispinterface,
// with its GUID or without it, is a platform symbol (W1002 where it is named), the second of a declaration's two left out
// after the errors by the flood control. dcc64's lines. Written for these checks.

type
  IDisp = dispinterface
    ['{00000000-0000-0000-C000-000000000046}']
    procedure M; dispid 1;
  end;
  INoGuid = dispinterface
    procedure M; dispid 1;
  end;
  INoGuid2 = dispinterface
    property P: Integer dispid 2;
  end;
  IEmpty = dispinterface
  end;
  IFwd = dispinterface;
  IFwd = dispinterface
    procedure N; dispid 3;
  end;
  IOther = dispinterface
    procedure M; dispid 1;
  end; INext = dispinterface end;

procedure Take(X: INoGuid);
begin
end;

procedure P;
type
  TLocalDisp = dispinterface
  end;
  TLocalDisp2 = dispinterface
    procedure M; dispid 1;
  end;
begin
end;

var
  D: IDisp;
  N: INoGuid;
  E: IEmpty;
  I: Integer;
begin
  N := nil;
  if N <> nil then
    N.M;
  Take(N);
  D := nil;
  E := nil;
  if (D = nil) and (E = nil) then
    I := 1
  else
    I := 2;
  P;
  WriteLn(I);
end.
