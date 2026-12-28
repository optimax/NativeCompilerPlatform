program InterfaceGuidArguments;
{ An interface type with a GUID given where a TGUID is taken, as dcc64 37.0 passes its GUID, which npas refused or did not
  lower until TO-DO-PAS "Native Pascal: E2232 for an Interface Without a GUID Given as a TGUID": an element of a bracketed
  list given to an open array of TGUID, to overloads of TGUID and Pointer (TGUID's taken), to an untyped const parameter,
  an element of a dynamic array of TGUID, Supports and an assignment. Written for these checks. }

{$APPTYPE CONSOLE}

uses System.SysUtils;

type
  IWithGuid = interface
    ['{11111111-2222-3333-4444-555555555555}']
    procedure N;
  end;

  TImpl = class(TInterfacedObject, IWithGuid)
    procedure N;
  end;

procedure TImpl.N;
begin
end;

procedure TakeOpen(const A: array of TGUID);
var
  I: Integer;
begin
  for I := 0 to High(A) do WriteLn(I, ' ', GUIDToString(A[I]));
end;

procedure TakeOver(const G: TGUID); overload;
begin
  WriteLn('TGUID ', GUIDToString(G));
end;

procedure TakeOver(P: Pointer); overload;
begin
  WriteLn('Pointer');
end;

procedure TakeUntyped(const X);
begin
  WriteLn('untyped ', GUIDToString(TGUID(X)));
end;

var
  A: array of TGUID;
  G: TGUID;
  O: TImpl;
  Keep: IWithGuid;
begin
  TakeOpen([IWithGuid, IInterface]);
  TakeOver(IWithGuid);
  TakeUntyped(IWithGuid);
  A := [IInterface, IWithGuid];
  WriteLn(Length(A), ' ', GUIDToString(A[1]));
  G := IWithGuid;
  WriteLn(GUIDToString(G));
  O := TImpl.Create;
  Keep := O as IWithGuid;
  WriteLn(Supports(O, IWithGuid), ' ', Supports(O, IInterface));
end.

(* Output:
0 {11111111-2222-3333-4444-555555555555}
1 {00000000-0000-0000-C000-000000000046}
TGUID {11111111-2222-3333-4444-555555555555}
untyped {11111111-2222-3333-4444-555555555555}
2 {11111111-2222-3333-4444-555555555555}
{11111111-2222-3333-4444-555555555555}
TRUE TRUE
*)
