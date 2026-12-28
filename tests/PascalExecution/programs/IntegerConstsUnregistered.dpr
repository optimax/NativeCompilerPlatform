program IntegerConstsUnregistered;
{ System.Classes' UnregisterIntegerConsts removes every registration of the type with both functions, as Delphi's
  (TO-DO-PAS "Native Pascal: UnregisterIntegerConsts Removes Every Registration"), a registration of the type with
  other functions or of another type kept; FindIdentToInt and FindIntToIdent give the functions registered last, nil
  where none is. }
uses
  System.SysUtils, System.Classes;

type
  TOne = type Integer;
  TTwo = type Integer;

function I1(const Ident: string; var Int: Integer): Boolean; begin Int := 1; Result := True; end;
function I2(const Ident: string; var Int: Integer): Boolean; begin Int := 2; Result := True; end;
function I3(const Ident: string; var Int: Integer): Boolean; begin Int := 3; Result := True; end;
function N1(Int: Integer; var Ident: string): Boolean; begin Ident := 'n1'; Result := True; end;
function N2(Int: Integer; var Ident: string): Boolean; begin Ident := 'n2'; Result := True; end;
function N3(Int: Integer; var Ident: string): Boolean; begin Ident := 'n3'; Result := True; end;

procedure Show(const What: string; T: Pointer);
var
  F: TIdentToInt;
  G: TIntToIdent;
  V: Integer;
  S: string;
begin
  Write(What, ': ');
  F := FindIdentToInt(T);
  G := FindIntToIdent(T);
  if Assigned(F) then
  begin
    F('x', V);
    Write(V);
  end
  else
    Write('nil');
  Write(' ');
  if Assigned(G) then
  begin
    G(0, S);
    Write(S);
  end
  else
    Write('nil');
  WriteLn;
end;

begin
  Show('none', TypeInfo(TOne));
  RegisterIntegerConsts(TypeInfo(TOne), I1, N1);
  Show('1', TypeInfo(TOne));
  RegisterIntegerConsts(TypeInfo(TOne), I2, N2);
  Show('1 2', TypeInfo(TOne));
  RegisterIntegerConsts(TypeInfo(TOne), I1, N1);
  Show('1 2 1', TypeInfo(TOne));
  RegisterIntegerConsts(TypeInfo(TOne), I1, N3);
  Show('1 2 1 13', TypeInfo(TOne));
  RegisterIntegerConsts(TypeInfo(TOne), I3, N1);
  Show('1 2 1 13 31', TypeInfo(TOne));
  RegisterIntegerConsts(TypeInfo(TTwo), I1, N1);
  Show('two 1', TypeInfo(TTwo));
  UnregisterIntegerConsts(TypeInfo(TOne), I3, N1);
  Show('unregister 31', TypeInfo(TOne));
  UnregisterIntegerConsts(TypeInfo(TOne), I1, N3);
  Show('unregister 13', TypeInfo(TOne));
  UnregisterIntegerConsts(TypeInfo(TOne), I1, N1);
  Show('unregister 1', TypeInfo(TOne));
  Show('two', TypeInfo(TTwo));
  UnregisterIntegerConsts(TypeInfo(TOne), I1, N1);
  Show('unregister 1 again', TypeInfo(TOne));
  UnregisterIntegerConsts(TypeInfo(TOne), I3, N3);
  Show('unregister 33', TypeInfo(TOne));
  RegisterIntegerConsts(TypeInfo(TOne), I1, N1);
  RegisterIntegerConsts(TypeInfo(TOne), I3, N3);
  RegisterIntegerConsts(TypeInfo(TOne), I1, N1);
  Show('2 1 3 1', TypeInfo(TOne));
  UnregisterIntegerConsts(TypeInfo(TOne), I2, N2);
  Show('unregister 2', TypeInfo(TOne));
  UnregisterIntegerConsts(TypeInfo(TOne), I1, N1);
  Show('unregister 1', TypeInfo(TOne));
  UnregisterIntegerConsts(TypeInfo(TOne), I3, N3);
  Show('unregister 3', TypeInfo(TOne));
  UnregisterIntegerConsts(TypeInfo(TTwo), I2, N2);
  Show('two unregister 2', TypeInfo(TTwo));
  UnregisterIntegerConsts(TypeInfo(TTwo), I1, N1);
  Show('two unregister 1', TypeInfo(TTwo));
end.
(* Output:
none: nil nil
1: 1 n1
1 2: 2 n2
1 2 1: 1 n1
1 2 1 13: 1 n3
1 2 1 13 31: 3 n1
two 1: 1 n1
unregister 31: 1 n3
unregister 13: 1 n1
unregister 1: 2 n2
two: 1 n1
unregister 1 again: 2 n2
unregister 33: 2 n2
2 1 3 1: 1 n1
unregister 2: 1 n1
unregister 1: 3 n3
unregister 3: nil nil
two unregister 2: 1 n1
two unregister 1: nil nil
*)
