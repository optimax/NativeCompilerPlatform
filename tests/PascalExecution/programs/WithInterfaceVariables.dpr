program WithInterfaceVariables;

{ A with statement over an interface, as dcc64 37.0 holds and reads it (TO-DO-PAS "Native Pascal: A with Statement's
  Interface Variable as dcc64's"): one that a variable holds (a local, a COM one too, a global, a unit-qualified one, a
  class var, Result, a value, const or var parameter, an inline variable, a field of a record or an old-style object held
  so, a static array's element by constant indexes, a typecast or parentheses of one, two objects of one statement) is
  not counted and is read again at each name the statement finds
  in it, so that after the variable is assigned inside the statement the method goes to the new object, and a variable
  that was nil when the statement began is called once assigned; one reached through a pointer (an object's field, Self's
  field, a property that reads one, a dynamic array's element, P^'s field) or by an index computed when the program runs
  is held from the statement to the routine's end, its method going to the old object, as is a call's result; QueryInterface
  called bare in a with over a COM reference asks the object once. Two objects of a class with its own _AddRef and
  _Release, telling them apart by their names and their results. dcc64's output. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  ICom = interface(IUnknown)
    ['{44444444-2222-4333-8444-555555555511}']
    function Com: Integer; stdcall;
  end;

  IPas = interface
    ['{44444444-2222-4333-8444-555555555515}']
    function Pas: Integer;
  end;

  IPas2 = interface(IPas)
    ['{44444444-2222-4333-8444-555555555516}']
    function Pas2: Integer;
  end;

  TLogged = class(TObject, IInterface, ICom, IPas, IPas2)
    Count: Integer;
    Name: string;
    Tag: Integer;
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    function Com: Integer; stdcall;
    function Pas: Integer;
    function Pas2: Integer;
  end;

  THolder = class
    Pas: IPas;
  end;

  TRec = record
    P: IPas;
    N: Integer;
  end;
  PRec = ^TRec;

  TObj = object
    P: IPas;
    N: Integer;
  end;

  TStatic = class
    class var Shared: IPas;
  end;

  TOwner = class
    FPas: IPas;
    function GetPas: IPas;
    property ByField: IPas read FPas write FPas;
    property ByMethod: IPas read GetPas;
    procedure Inside(B: TLogged);
  end;

var
  A, B: TLogged;
  GlobalPas: IPas;
  GlobalCom: ICom;
  GlobalRec: TRec;
  GlobalArr: array[0..1] of IPas;

function TLogged.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  Write('  ', Name, 'query');
  if GetInterface(IID, Obj) then
    Result := 0
  else
    Result := E_NOINTERFACE;
  WriteLn(' ', Result = 0);
end;

function TLogged._AddRef: Integer;
begin
  Inc(Count);
  WriteLn('  ', Name, 'addref ', Count);
  Result := Count;
end;

function TLogged._Release: Integer;
begin
  Dec(Count);
  WriteLn('  ', Name, 'release ', Count);
  Result := Count;
end;

function TLogged.Com: Integer;
begin
  Result := Tag * 10 + 1;
end;

function TLogged.Pas: Integer;
begin
  Result := Tag * 10 + 4;
end;

function TLogged.Pas2: Integer;
begin
  Result := Tag * 10 + 5;
end;

function TOwner.GetPas: IPas;
begin
  Result := FPas;
end;

procedure TOwner.Inside(B: TLogged);
begin
  WriteLn('self field');
  FPas := A;
  with FPas do
  begin
    WriteLn(' ', Pas);
    FPas := B;
    WriteLn(' ', Pas);
  end;
  FPas := nil;
  WriteLn('self field end');
end;

function MakePas(L: TLogged): IPas;
begin
  Result := L;
end;

procedure LocalPas;
var
  P: IPas;
begin
  WriteLn('local pas');
  P := A;
  with P do
  begin
    WriteLn(' ', Pas);
    P := B;
    WriteLn(' ', Pas);
  end;
  WriteLn(' after');
  P := nil;
  WriteLn('local pas end');
end;

procedure LocalCom;
var
  C: ICom;
begin
  WriteLn('local com');
  C := ICom(A);
  with C do
  begin
    WriteLn(' ', Com);
    C := ICom(B);
    WriteLn(' ', Com);
  end;
  WriteLn(' after');
  C := nil;
  WriteLn('local com end');
end;

procedure Globals;
begin
  WriteLn('global');
  GlobalPas := A;
  with GlobalPas do
  begin
    WriteLn(' ', Pas);
    GlobalPas := B;
    WriteLn(' ', Pas);
  end;
  GlobalPas := nil;
  GlobalCom := ICom(A);
  with GlobalCom do
  begin
    WriteLn(' ', Com);
    GlobalCom := ICom(B);
    WriteLn(' ', Com);
  end;
  GlobalCom := nil;
  WriteLn('global end');
end;

procedure ValueParameter(P: IPas);
begin
  WriteLn('value parameter');
  with P do
  begin
    WriteLn(' ', Pas);
    P := B;
    WriteLn(' ', Pas);
  end;
  WriteLn('value parameter end');
end;

procedure ConstParameter(const P: IPas);
begin
  WriteLn('const parameter');
  with P do
    WriteLn(' ', Pas);
  WriteLn('const parameter end');
end;

procedure VarParameter(var P: IPas);
begin
  WriteLn('var parameter');
  with P do
  begin
    WriteLn(' ', Pas);
    P := B;
    WriteLn(' ', Pas);
  end;
  WriteLn('var parameter end');
end;

procedure Elements;
var
  Ps: array[0..1] of IPas;
  D: array of IPas;
  I: Integer;
begin
  WriteLn('element');
  Ps[0] := A;
  with Ps[0] do
  begin
    WriteLn(' ', Pas);
    Ps[0] := B;
    WriteLn(' ', Pas);
  end;
  Ps[0] := nil;
  I := 1;
  Ps[1] := A;
  with Ps[I] do
  begin
    WriteLn(' ', Pas);
    Ps[1] := B;
    WriteLn(' ', Pas);
  end;
  Ps[1] := nil;
  SetLength(D, 1);
  D[0] := A;
  with D[0] do
  begin
    WriteLn(' ', Pas);
    D[0] := B;
    WriteLn(' ', Pas);
  end;
  D := nil;
  WriteLn('element end');
end;

procedure GlobalElements;
var
  I: Integer;
begin
  WriteLn('global element');
  GlobalArr[1] := A;
  with GlobalArr[1] do
  begin
    WriteLn(' ', Pas);
    GlobalArr[1] := B;
    WriteLn(' ', Pas);
  end;
  GlobalArr[1] := nil;
  I := 0;
  GlobalArr[0] := A;
  with GlobalArr[I] do
  begin
    WriteLn(' ', Pas);
    GlobalArr[0] := B;
    WriteLn(' ', Pas);
  end;
  GlobalArr[0] := nil;
  WriteLn('global element end');
end;

procedure Records;
var
  R: TRec;
  Q: PRec;
begin
  WriteLn('local record');
  R.P := A;
  with R.P do
  begin
    WriteLn(' ', Pas);
    R.P := B;
    WriteLn(' ', Pas);
  end;
  R.P := nil;
  WriteLn('global record');
  GlobalRec.P := A;
  with GlobalRec.P do
  begin
    WriteLn(' ', Pas);
    GlobalRec.P := B;
    WriteLn(' ', Pas);
  end;
  GlobalRec.P := nil;
  WriteLn('pointer');
  Q := @R;
  R.P := A;
  with Q^.P do
  begin
    WriteLn(' ', Pas);
    Q^.P := B;
    WriteLn(' ', Pas);
  end;
  R.P := nil;
  WriteLn('records end');
end;

procedure VarRecord(var R: TRec);
begin
  WriteLn('var record');
  R.P := A;
  with R.P do
  begin
    WriteLn(' ', Pas);
    R.P := B;
    WriteLn(' ', Pas);
  end;
  R.P := nil;
  WriteLn('var record end');
end;

procedure Field;
var
  H: THolder;
begin
  WriteLn('field');
  H := THolder.Create;
  H.Pas := A;
  with H.Pas do
  begin
    WriteLn(' ', Pas);
    H.Pas := B;
    WriteLn(' ', Pas);
  end;
  H.Pas := nil;
  WriteLn(' after');
  H.Free;
  WriteLn('field end');
end;

procedure Properties;
var
  O: TOwner;
begin
  WriteLn('properties');
  O := TOwner.Create;
  O.ByField := A;
  with O.ByField do
  begin
    WriteLn(' ', Pas);
    O.ByField := B;
    WriteLn(' ', Pas);
  end;
  O.ByField := A;
  with O.ByMethod do
  begin
    WriteLn(' ', Pas);
    O.ByField := B;
    WriteLn(' ', Pas);
  end;
  O.ByField := nil;
  O.Inside(B);
  O.Free;
  WriteLn('properties end');
end;

procedure Typecasts;
var
  P2: IPas2;
  P: IPas;
begin
  WriteLn('typecast');
  P2 := A;
  with IPas(P2) do
  begin
    WriteLn(' ', Pas);
    P2 := B;
    WriteLn(' ', Pas);
  end;
  P2 := nil;
  P := A;
  with (P) do
  begin
    WriteLn(' ', Pas);
    P := B;
    WriteLn(' ', Pas);
  end;
  P := nil;
  WriteLn('typecast end');
end;

procedure TwoObjects;
var
  P: IPas;
  C: ICom;
begin
  WriteLn('two');
  P := A;
  C := ICom(B);
  with P, C do
  begin
    WriteLn(' ', Pas, ' ', Com);
    P := B;
    C := ICom(A);
    WriteLn(' ', Pas, ' ', Com);
  end;
  P := nil;
  C := nil;
  WriteLn('two end');
end;

procedure InlineVariable;
begin
  WriteLn('inline');
  var P: IPas := A;
  with P do
  begin
    WriteLn(' ', Pas);
    P := B;
    WriteLn(' ', Pas);
  end;
  P := nil;
  WriteLn('inline end');
end;

procedure NilLocal;
var
  P: IPas;
begin
  WriteLn('nil local');
  P := nil;
  with P do
  begin
    P := A;
    WriteLn(' ', Pas);
  end;
  P := nil;
  WriteLn('nil local end');
end;

procedure ObjectField;
var
  O: TObj;
begin
  WriteLn('object field');
  O.P := A;
  with O.P do
  begin
    WriteLn(' ', Pas);
    O.P := B;
    WriteLn(' ', Pas);
  end;
  O.P := nil;
  WriteLn('object field end');
end;

procedure ClassVar;
begin
  WriteLn('class var');
  TStatic.Shared := A;
  with TStatic.Shared do
  begin
    WriteLn(' ', Pas);
    TStatic.Shared := B;
    WriteLn(' ', Pas);
  end;
  TStatic.Shared := nil;
  WriteLn('class var end');
end;

function InResult: IPas;
begin
  WriteLn('result');
  Result := A;
  with Result do
  begin
    WriteLn(' ', Pas);
    Result := B;
    WriteLn(' ', Pas);
  end;
  Result := nil;
  WriteLn('result end');
end;

procedure Qualified;
begin
  WriteLn('qualified');
  WithInterfaceVariables.GlobalPas := A;
  with WithInterfaceVariables.GlobalPas do
  begin
    WriteLn(' ', Pas);
    WithInterfaceVariables.GlobalPas := B;
    WriteLn(' ', Pas);
  end;
  GlobalPas := nil;
  WriteLn('qualified end');
end;

procedure TwoDimensions;
var
  M: array[0..1, 0..1] of IPas;
begin
  WriteLn('two dimensions');
  M[1, 0] := A;
  with M[1, 0] do
  begin
    WriteLn(' ', Pas);
    M[1, 0] := B;
    WriteLn(' ', Pas);
  end;
  M[1, 0] := nil;
  WriteLn('two dimensions end');
end;

procedure CallResult;
begin
  WriteLn('call result');
  with MakePas(A) do
    WriteLn(' ', Pas);
  WriteLn(' after');
  WriteLn('call result end');
end;

procedure ComQuery;
var
  C: ICom;
  P: IPas;
begin
  WriteLn('com query');
  C := ICom(A);
  with C do
    WriteLn(' ', QueryInterface(IPas, P) = S_OK, ' ', P.Pas);
  P := nil;
  C := nil;
  WriteLn('com query end');
end;

var
  P: IPas;
begin
  A := TLogged.Create;
  A.Name := 'A';
  B := TLogged.Create;
  B.Name := 'B';
  B.Tag := 1;
  LocalPas;
  LocalCom;
  Globals;
  ValueParameter(A);
  ConstParameter(A);
  P := A;
  VarParameter(P);
  P := nil;
  Elements;
  GlobalElements;
  Records;
  VarRecord(GlobalRec);
  Field;
  Properties;
  Typecasts;
  TwoObjects;
  InlineVariable;
  NilLocal;
  ObjectField;
  ClassVar;
  InResult;
  Qualified;
  TwoDimensions;
  CallResult;
  ComQuery;
  WriteLn('counts ', A.Count, ' ', B.Count);
  A.Free;
  B.Free;
  WriteLn('end');
end.

(* Output:
local pas
  Aaddref 1
 4
  Baddref 1
  Arelease 0
 14
 after
  Brelease 0
local pas end
local com
  Aaddref 1
 1
  Baddref 1
  Arelease 0
 11
 after
  Brelease 0
local com end
global
  Aaddref 1
 4
  Baddref 1
  Arelease 0
 14
  Brelease 0
  Aaddref 1
 1
  Baddref 1
  Arelease 0
 11
  Brelease 0
global end
  Aaddref 1
value parameter
 4
  Baddref 1
  Arelease 0
 14
value parameter end
  Brelease 0
const parameter
 4
const parameter end
  Aaddref 1
var parameter
 4
  Baddref 1
  Arelease 0
 14
var parameter end
  Brelease 0
element
  Aaddref 1
 4
  Baddref 1
  Arelease 0
 14
  Brelease 0
  Aaddref 1
  Aaddref 2
 4
  Baddref 1
  Arelease 1
 4
  Brelease 0
  Aaddref 2
  Aaddref 3
 4
  Baddref 1
  Arelease 2
 4
  Brelease 0
element end
  Arelease 1
  Arelease 0
global element
  Aaddref 1
 4
  Baddref 1
  Arelease 0
 14
  Brelease 0
  Aaddref 1
  Aaddref 2
 4
  Baddref 1
  Arelease 1
 4
  Brelease 0
global element end
  Arelease 0
local record
  Aaddref 1
 4
  Baddref 1
  Arelease 0
 14
  Brelease 0
global record
  Aaddref 1
 4
  Baddref 1
  Arelease 0
 14
  Brelease 0
pointer
  Aaddref 1
  Aaddref 2
 4
  Baddref 1
  Arelease 1
 4
  Brelease 0
records end
  Arelease 0
var record
  Aaddref 1
 4
  Baddref 1
  Arelease 0
 14
  Brelease 0
var record end
field
  Aaddref 1
  Aaddref 2
 4
  Baddref 1
  Arelease 1
 4
  Brelease 0
 after
field end
  Arelease 0
properties
  Aaddref 1
  Aaddref 2
 4
  Baddref 1
  Arelease 1
 4
  Aaddref 2
  Brelease 0
  Aaddref 3
 4
  Baddref 1
  Arelease 2
 4
  Brelease 0
self field
  Aaddref 3
  Aaddref 4
 4
  Baddref 1
  Arelease 3
 4
  Brelease 0
self field end
  Arelease 2
properties end
  Arelease 1
  Arelease 0
typecast
  Aaddref 1
 4
  Baddref 1
  Arelease 0
 14
  Brelease 0
  Aaddref 1
 4
  Baddref 1
  Arelease 0
 14
  Brelease 0
typecast end
two
  Aaddref 1
  Baddref 1
 4 11
  Baddref 2
  Arelease 0
  Aaddref 1
  Brelease 1
 14 1
  Brelease 0
  Arelease 0
two end
inline
  Aaddref 1
 4
  Baddref 1
  Arelease 0
 14
  Brelease 0
inline end
nil local
  Aaddref 1
 4
  Arelease 0
nil local end
object field
  Aaddref 1
 4
  Baddref 1
  Arelease 0
 14
  Brelease 0
object field end
class var
  Aaddref 1
 4
  Baddref 1
  Arelease 0
 14
  Brelease 0
class var end
result
  Aaddref 1
 4
  Baddref 1
  Arelease 0
 14
  Brelease 0
result end
qualified
  Aaddref 1
 4
  Baddref 1
  Arelease 0
 14
  Brelease 0
qualified end
two dimensions
  Aaddref 1
 4
  Baddref 1
  Arelease 0
 14
  Brelease 0
two dimensions end
call result
  Aaddref 1
 4
 after
call result end
  Arelease 0
com query
  Aaddref 1
   Aquery  Aaddref 2
 TRUE
TRUE 4
  Arelease 1
  Arelease 0
com query end
counts 0 0
end
*)
