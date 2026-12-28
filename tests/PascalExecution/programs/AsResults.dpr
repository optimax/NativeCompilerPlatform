program AsResults;

{ An as cast's interface and a variant converted to an interface, as dcc64 37.0 keeps them (TO-DO-PAS "Native Pascal: An
  as Cast's Interface Kept Until the Routine's End"): the interface an as cast gives (of an interface, of an object, of a
  variant's interface), used in an expression (a method called on it, a const argument), is kept in a hidden local until
  the routine ends, as a call's result is, and one assigned to a local variable is the variable's alone; a variant
  converted to an interface (a typecast, an argument; one an assignment gives a place is the place's alone, TO-DO-PAS
  "Native Pascal: Variant Lifetimes as dcc64's") is kept so as well, and so
  is a call's or an as cast's interface converted to a variant, a local variable's too, where an interface given to its
  ancestor's local and a variant to a variant are the variable's alone. Supports keeps nothing. An as cast's interface
  assigned to a global, an object's field, a record's field, an element, a var parameter or a property written to its
  field is the place's alone too, and one given to a property's writer method is kept (TO-DO-PAS "Native Pascal:
  Supports of an Object Whose Count Is 0 Frees It"). }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Variants;

type
  INum = interface
    ['{5A1D7E30-1111-4222-8333-944455556666}']
    function N: Integer;
  end;

  IOther = interface
    ['{5A1D7E30-1111-4222-8333-944455557777}']
    function M: Integer;
  end;

  TNum = class(TInterfacedObject, INum, IOther)
    FN: Integer;
    constructor Create(AN: Integer);
    destructor Destroy; override;
    function N: Integer;
    function M: Integer;
  end;

  THolder = class
  private
    FNum: INum;
    procedure SetNum(const Value: INum);
  public
    Field: INum;
    property ByField: INum read FNum write FNum;
    property BySetter: INum read FNum write SetNum;
  end;

  TNumRecord = record
    Num: INum;
  end;

constructor TNum.Create(AN: Integer);
begin
  inherited Create;
  FN := AN;
  WriteLn('create ', AN);
end;

destructor TNum.Destroy;
begin
  WriteLn('destroy ', FN);
  inherited;
end;

function TNum.N: Integer;
begin
  Result := FN;
end;

function TNum.M: Integer;
begin
  Result := FN * 10;
end;

procedure Use(const I: INum);
begin
  WriteLn('use ', I.N);
end;

procedure UseUnknown(const I: IInterface);
begin
  WriteLn('use unknown ', I <> nil);
end;

procedure AsCases;
var
  U: IInterface;
  I: INum;
  O: TNum;
  V: Variant;
begin
  U := TNum.Create(1);
  WriteLn('as ', (U as INum).N);
  U := nil;
  WriteLn('1 cleared');
  O := TNum.Create(2);
  WriteLn('object as ', (O as INum).N);
  WriteLn('2 used');
  I := TNum.Create(4);
  WriteLn('as other ', (I as IOther).M);
  I := nil;
  WriteLn('4 cleared');
  U := TNum.Create(5);
  Use(U as INum);
  U := nil;
  WriteLn('5 cleared');
  U := TNum.Create(6);
  V := U;
  U := nil;
  WriteLn('variant ', (IInterface(V) as INum).N);
  V := Unassigned;
  WriteLn('6 cleared');
  U := TNum.Create(7);
  if Supports(U, INum) then WriteLn('supports 7');
  U := nil;
  WriteLn('7 cleared');
  U := TNum.Create(8);
  I := U as INum;
  U := nil;
  I := nil;
  WriteLn('8 cleared');
  WriteLn('end of as cases');
end;

procedure VarCases;
var
  V: Variant;
  I: IInterface;
begin
  V := TNum.Create(11) as IInterface;
  WriteLn('cast ', IInterface(V) <> nil);
  V := Unassigned;
  WriteLn('11 cleared');
  V := TNum.Create(12) as IInterface;
  UseUnknown(V);
  V := Unassigned;
  WriteLn('12 cleared');
  V := TNum.Create(13) as IInterface;
  I := V;
  V := Unassigned;
  I := nil;
  WriteLn('13 cleared');
  WriteLn('end of variant cases');
end;

function MakeUnknown(AN: Integer): IInterface;
begin
  Result := TNum.Create(AN);
end;

function MakeNum(AN: Integer): INum;
begin
  Result := TNum.Create(AN);
end;

function MakeVariant(AN: Integer): Variant;
begin
  Result := MakeUnknown(AN);
end;

procedure ConvertedCases;
var
  V: Variant;
  U: IInterface;
  I: INum;
begin
  V := TNum.Create(21) as IInterface;
  V := Unassigned;
  WriteLn('21 cleared');
  V := MakeUnknown(22);
  V := Unassigned;
  WriteLn('22 cleared');
  U := MakeNum(23);
  U := nil;
  WriteLn('23 cleared');
  U := MakeVariant(24);
  U := nil;
  WriteLn('24 cleared');
  I := TNum.Create(25);
  U := I as IInterface;
  U := nil;
  I := nil;
  WriteLn('25 cleared');
  V := MakeVariant(26);
  V := Unassigned;
  WriteLn('26 cleared');
  WriteLn('end of converted cases');
end;

procedure THolder.SetNum(const Value: INum);
begin
  FNum := Value;
end;

var
  Global: INum;

procedure Placed(var Num: INum; O: TNum);
begin
  Num := O as INum;
  WriteLn('var parameter ', O.RefCount);
  Num := nil;
end;

procedure PlacedCases;
var
  O: TNum;
  H: THolder;
  R: TNumRecord;
  A: array of INum;
  I: INum;
begin
  O := TNum.Create(31);
  Global := O as INum;
  WriteLn('global ', O.RefCount);
  Global := nil;
  WriteLn('31 cleared');
  H := THolder.Create;
  O := TNum.Create(32);
  H.Field := O as INum;
  WriteLn('field ', O.RefCount);
  H.Field := nil;
  WriteLn('32 cleared');
  O := TNum.Create(33);
  H.ByField := O as INum;
  WriteLn('property field ', O.RefCount);
  H.ByField := nil;
  WriteLn('33 cleared');
  O := TNum.Create(34);
  H.BySetter := O as INum;
  WriteLn('property setter ', O.RefCount);
  H.BySetter := nil;
  WriteLn('34 cleared');
  H.Free;
  O := TNum.Create(35);
  R.Num := O as INum;
  WriteLn('record field ', O.RefCount);
  R.Num := nil;
  WriteLn('35 cleared');
  SetLength(A, 1);
  O := TNum.Create(36);
  A[0] := O as INum;
  WriteLn('element ', O.RefCount);
  A[0] := nil;
  WriteLn('36 cleared');
  Placed(I, TNum.Create(37));
  WriteLn('37 cleared');
  I := TNum.Create(38);
  Global := I as INum;
  I := nil;
  Global := nil;
  WriteLn('38 cleared');
  WriteLn('end of placed cases');
end;

begin
  AsCases;
  WriteLn('after as cases');
  VarCases;
  WriteLn('after variant cases');
  ConvertedCases;
  WriteLn('after converted cases');
  PlacedCases;
  WriteLn('after placed cases');
end.

(* Output:
create 1
as 1
1 cleared
create 2
object as 2
2 used
create 4
as other 40
4 cleared
create 5
use 5
5 cleared
create 6
variant 6
6 cleared
create 7
supports 7
destroy 7
7 cleared
create 8
destroy 8
8 cleared
end of as cases
destroy 6
destroy 5
destroy 4
destroy 2
destroy 1
after as cases
create 11
cast TRUE
11 cleared
create 12
use unknown TRUE
12 cleared
create 13
13 cleared
end of variant cases
destroy 13
destroy 12
destroy 11
after variant cases
create 21
21 cleared
create 22
22 cleared
create 23
destroy 23
23 cleared
create 24
24 cleared
create 25
destroy 25
25 cleared
create 26
destroy 26
26 cleared
end of converted cases
destroy 24
destroy 22
destroy 21
after converted cases
create 31
global 1
destroy 31
31 cleared
create 32
field 1
destroy 32
32 cleared
create 33
property field 1
destroy 33
33 cleared
create 34
property setter 2
34 cleared
create 35
record field 1
destroy 35
35 cleared
create 36
element 1
destroy 36
36 cleared
create 37
var parameter 1
destroy 37
37 cleared
create 38
destroy 38
38 cleared
end of placed cases
destroy 34
after placed cases
*)
