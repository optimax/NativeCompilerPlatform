program InterfaceVariantCounts;
{ An interface made into a variant counted as dcc64 37.0 counts it, which npas did not until TO-DO-PAS "Native Pascal: An
  Interface Made Into a Variant Counted as dcc64": one _AddRef as the variant is built where it lands, where npas copied
  the TVarData its conversion returned into the place, an _AddRef and a _Release more. A variable, a var parameter, an
  OleVariant, a global, an object's field, a record's field, an element, a pointer's target and a property written to its
  field or to a class var are each made empty first, the value they held released before the interface is counted; a Variant argument's
  variant, value or const, is built in the hidden local that keeps it until the routine's end, a loop's next pass releasing
  the previous pass's first; an interface of a derived type, nil, a call's result and a global are counted so too. Each
  _AddRef and _Release of the objects is written. Written for these checks. }

{$APPTYPE CONSOLE}

uses
  SysUtils, Variants;

type
  IFoo = interface
    ['{6A3B1C11-2D44-4E55-8F66-7A8B9CADBEF0}']
    procedure Foo;
  end;

  TCounted = class(TObject, IInterface, IFoo)
    FName: string;
    FCount: Integer;
    constructor Create(const AName: string);
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    procedure Foo;
  end;

  THolder = class
    FV: Variant;
  end;

  TRec = record
    N: Integer;
    V: Variant;
  end;
  PRec = ^TRec;

  TProp = class
    FV: Variant;
    procedure SetV(const Value: Variant);
    property ByField: Variant read FV write FV;
    property ByMethod: Variant read FV write SetV;
    class var FCV: Variant;
    class property ByClassVar: Variant read FCV write FCV;
  end;

var
  GV: Variant;

constructor TCounted.Create(const AName: string);
begin
  FName := AName;
end;

function TCounted.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  if GetInterface(IID, Obj) then Result := 0 else Result := E_NOINTERFACE;
end;

function TCounted._AddRef: Integer;
begin
  Inc(FCount);
  Result := FCount;
  Writeln('    addref ', FName, ' ', FCount);
end;

function TCounted._Release: Integer;
begin
  Dec(FCount);
  Result := FCount;
  Writeln('    release ', FName, ' ', FCount);
  if FCount = 0 then
  begin
    Writeln('    ', FName, ' freed');
    Destroy;
  end;
end;

procedure TCounted.Foo;
begin
end;

procedure TProp.SetV(const Value: Variant);
begin
  Writeln('  SetV ', TVarData(Value).VType);
end;

procedure TakeV(V: Variant);
begin
  Writeln('  in TakeV');
end;

procedure TakeCV(const V: Variant);
begin
  Writeln('  in TakeCV');
end;

procedure SetVar(var V: Variant; const I: IInterface);
begin
  Writeln('  SetVar');
  V := I;
end;

function GetIntf(const Name: string): IInterface;
begin
  Result := TCounted.Create(Name);
end;

procedure Variables;
var
  A, B, N: IInterface;
  F: IFoo;
  V: Variant;
  O: OleVariant;
  K: Integer;
begin
  Writeln('Variables');
  A := TCounted.Create('A');
  B := TCounted.Create('B');
  Writeln(' V := A');
  V := A;
  Writeln(' V := A again');
  V := A;
  Writeln(' V := B');
  V := B;
  Writeln(' V := Variant(A)');
  V := Variant(A);
  Writeln(' O := B');
  O := B;
  Writeln(' SetVar(V, A)');
  SetVar(V, A);
  Writeln(' V := N');
  V := N;
  Writeln('  ', TVarData(V).VType);
  F := TCounted.Create('F');
  Writeln(' V := F');
  V := F;
  Writeln(' TakeV(A)');
  TakeV(A);
  Writeln(' TakeCV(B)');
  TakeCV(B);
  Writeln(' loop TakeCV(A)');
  for K := 1 to 2 do
    TakeCV(A);
  Writeln(' V := GetIntf');
  V := GetIntf('C');
  Writeln(' V := 1, O := 1');
  V := 1;
  O := 1;
  Writeln(' A, B, F := nil');
  A := nil;
  B := nil;
  F := nil;
  Writeln(' end');
end;

procedure Places;
var
  I: IInterface;
  H: THolder;
  R: TRec;
  P: PRec;
  Arr: array of Variant;
  Pr: TProp;
begin
  Writeln('Places');
  I := TCounted.Create('D');
  H := THolder.Create;
  New(P);
  SetLength(Arr, 1);
  Pr := TProp.Create;
  Writeln(' GV := I');
  GV := I;
  Writeln(' H.FV := I');
  H.FV := I;
  Writeln(' R.V := I');
  R.V := I;
  Writeln(' Arr[0] := I');
  Arr[0] := I;
  Writeln(' P^.V := I');
  P^.V := I;
  Writeln(' Pr.ByField := I');
  Pr.ByField := I;
  Writeln(' Pr.ByMethod := I');
  Pr.ByMethod := I;
  Writeln(' TProp.ByClassVar := I');
  TProp.ByClassVar := I;
  Writeln(' clears');
  TProp.FCV := Unassigned;
  GV := Unassigned;
  H.FV := Unassigned;
  R.V := Unassigned;
  Arr[0] := Unassigned;
  P^.V := Unassigned;
  Pr.FV := Unassigned;
  Dispose(P);
  H.Free;
  Pr.Free;
  Writeln(' I := nil');
  I := nil;
  Writeln(' end');
end;

var
  MI: IInterface;
  MV: Variant;
begin
  Variables;
  Places;
  Writeln('Main');
  MI := TCounted.Create('M');
  Writeln(' MV := MI');
  MV := MI;
  Writeln(' TakeV(MI)');
  TakeV(MI);
  Writeln(' TakeCV(MI)');
  TakeCV(MI);
  Writeln(' MV := Unassigned');
  MV := Unassigned;
  Writeln(' MI := nil');
  MI := nil;
  Writeln('end');
end.

(* Output:
Variables
    addref A 1
    addref B 1
 V := A
    addref A 2
 V := A again
    release A 1
    addref A 2
 V := B
    release A 1
    addref B 2
 V := Variant(A)
    release B 1
    addref A 2
 O := B
    addref B 2
 SetVar(V, A)
  SetVar
    release A 1
    addref A 2
 V := N
    release A 1
  13
    addref F 1
 V := F
    addref F 2
 TakeV(A)
    addref A 2
  in TakeV
 TakeCV(B)
    addref B 3
  in TakeCV
 loop TakeCV(A)
    addref A 3
  in TakeCV
    release A 2
    addref A 3
  in TakeCV
 V := GetIntf
    addref C 1
    release F 1
    addref C 2
 V := 1, O := 1
    release C 1
    release B 2
 A, B, F := nil
    release A 2
    release B 1
    release F 0
    F freed
 end
    release C 0
    C freed
    release A 1
    release B 0
    B freed
    release A 0
    A freed
Places
    addref D 1
 GV := I
    addref D 2
 H.FV := I
    addref D 3
 R.V := I
    addref D 4
 Arr[0] := I
    addref D 5
 P^.V := I
    addref D 6
 Pr.ByField := I
    addref D 7
 Pr.ByMethod := I
    addref D 8
  SetV 13
 TProp.ByClassVar := I
    addref D 9
 clears
    release D 8
    release D 7
    release D 6
    release D 5
    release D 4
    release D 3
    release D 2
 I := nil
    release D 1
 end
    release D 0
    D freed
Main
    addref M 1
 MV := MI
    addref M 2
 TakeV(MI)
    addref M 3
  in TakeV
 TakeCV(MI)
    addref M 4
  in TakeCV
 MV := Unassigned
    release M 3
 MI := nil
    release M 2
end
    release M 1
    release M 0
    M freed
*)
