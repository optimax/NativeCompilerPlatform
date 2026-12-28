program VariantCopyCounts;
{ A variant assigned from another variant counted as dcc64 37.0 counts it, which npas did not until TO-DO-PAS "Native
  Pascal: A Variant Field Assigned, the Old Value Released First": the place's old value released first, then the new
  one counted, where npas counted the new before it released the old; nothing done where both are one place (V := V,
  H.FV := H.FV, a var parameter given its own argument). Locals, an object's field, a field a property's writer method
  assigns from its const and its value parameter, a record's field, a pointer's target, dynamic and static arrays'
  elements, a global, a var and an out parameter; a variant of a string and a variant array copied so, the array's
  elements apart. Each _AddRef and _Release of the objects is written. Written for these checks. }

{$APPTYPE CONSOLE}

uses
  SysUtils, Variants;

type
  TCounted = class(TObject, IInterface)
    FName: string;
    FCount: Integer;
    constructor Create(const AName: string);
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
  end;

  THolder = class
    FV: Variant;
    procedure SetV(const Value: Variant);
    procedure SetVV(Value: Variant);
    property V: Variant read FV write SetV;
    property VV: Variant read FV write SetVV;
  end;

  TRec = record
    N: Integer;
    V: Variant;
  end;
  PRec = ^TRec;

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

procedure THolder.SetV(const Value: Variant);
begin
  Writeln('  SetV');
  FV := Value;
end;

procedure THolder.SetVV(Value: Variant);
begin
  Writeln('  SetVV');
  FV := Value;
end;

procedure Assign(var D: Variant; const S: Variant);
begin
  D := S;
end;

procedure AssignOut(out D: Variant; const S: Variant);
begin
  D := S;
end;

function MakeIntf(const Name: string): Variant;
begin
  Result := IInterface(TCounted.Create(Name));
end;

procedure Locals;
var
  V1, V2: Variant;
begin
  Writeln('Locals');
  V1 := MakeIntf('A');
  V2 := MakeIntf('B');
  Writeln(' V2 := V1');
  V2 := V1;
  Writeln(' V2 := V1 again');
  V2 := V1;
  Writeln(' V1 := V1');
  V1 := V1;
  Writeln(' V2 := Unassigned');
  V2 := Unassigned;
  Writeln(' V1 := V1 alone');
  V1 := V1;
  Writeln(' Assign(V1, V1)');
  Assign(V1, V1);
  Writeln(' V2 := V1, V1 := 5');
  V2 := V1;
  V1 := 5;
  Writeln(' V1 := V2, V2 := ''s''');
  V1 := V2;
  V2 := 's';
  Writeln(' V2 := V1 over a string');
  V2 := V1;
  Writeln(' end');
end;

procedure ValueSetter;
var
  H: THolder;
  V1, V2: Variant;
begin
  Writeln('ValueSetter');
  V1 := MakeIntf('E');
  V2 := MakeIntf('F');
  H := THolder.Create;
  H.FV := V2;
  Writeln(' H.VV := V1');
  H.VV := V1;
  Writeln(' H.VV := V2');
  H.VV := V2;
  H.Free;
  Writeln(' end');
end;

procedure Fields;
var
  H: THolder;
  R: TRec;
  P: PRec;
  Arr: array of Variant;
  SA: array[0..1] of Variant;
  V1, V2: Variant;
begin
  Writeln('Fields');
  V1 := MakeIntf('C');
  V2 := MakeIntf('D');
  H := THolder.Create;
  New(P);
  SetLength(Arr, 2);
  Writeln(' H.FV := V1');
  H.FV := V1;
  Writeln(' H.FV := V2');
  H.FV := V2;
  Writeln(' H.V := V1');
  H.V := V1;
  Writeln(' H.V := V2');
  H.V := V2;
  Writeln(' H.FV := H.FV');
  H.FV := H.FV;
  Writeln(' R.V := V1');
  R.V := V1;
  Writeln(' R.V := V2');
  R.V := V2;
  Writeln(' P^.V := V1');
  P^.V := V1;
  Writeln(' P^.V := V2');
  P^.V := V2;
  Writeln(' Arr[0] := V1');
  Arr[0] := V1;
  Writeln(' Arr[0] := V2');
  Arr[0] := V2;
  Writeln(' Arr[1] := Arr[0]');
  Arr[1] := Arr[0];
  Writeln(' SA[0] := V1');
  SA[0] := V1;
  Writeln(' SA[0] := V2');
  SA[0] := V2;
  Writeln(' GV := V1');
  GV := V1;
  Writeln(' GV := V2');
  GV := V2;
  Writeln(' Assign(GV, V1)');
  Assign(GV, V1);
  Writeln(' AssignOut(GV, V2)');
  AssignOut(GV, V2);
  Writeln(' Assign(H.FV, V2)');
  Assign(H.FV, V2);
  Writeln(' clears');
  H.FV := Unassigned;
  R.V := Unassigned;
  P^.V := Unassigned;
  Arr := nil;
  SA[0] := Unassigned;
  GV := Unassigned;
  Dispose(P);
  H.Free;
  Writeln(' end');
end;

procedure Others;
var
  V1, V2, V3: Variant;
  H: THolder;
begin
  Writeln('Others');
  H := THolder.Create;
  V1 := 'abc';
  V1 := V1 + 'def';
  V2 := V1;
  H.FV := V1;
  H.FV := H.FV;
  V2 := V2;
  Writeln(' ', V1, ' ', V2, ' ', H.FV);
  V1 := VarArrayOf([1, 2, 3]);
  V2 := V1;
  V2[0] := 10;
  H.FV := V1;
  H.FV := H.FV;
  V3 := H.FV;
  V3[1] := 20;
  Writeln(' ', V1[0], ' ', V2[0], ' ', H.FV[0], ' ', V1[1], ' ', V3[1], ' ', H.FV[1]);
  V1 := V1;
  Writeln(' ', V1[0], V1[1], V1[2]);
  H.Free;
end;

begin
  Locals;
  ValueSetter;
  Fields;
  Others;
  Writeln('end');
end.

(* Output:
Locals
    addref A 1
    addref B 1
 V2 := V1
    release B 0
    B freed
    addref A 2
 V2 := V1 again
    release A 1
    addref A 2
 V1 := V1
 V2 := Unassigned
    release A 1
 V1 := V1 alone
 Assign(V1, V1)
 V2 := V1, V1 := 5
    addref A 2
    release A 1
 V1 := V2, V2 := 's'
    addref A 2
    release A 1
 V2 := V1 over a string
    addref A 2
 end
    release A 1
    release A 0
    A freed
ValueSetter
    addref E 1
    addref F 1
    addref F 2
 H.VV := V1
    addref E 2
  SetVV
    release F 1
    addref E 3
    release E 2
 H.VV := V2
    addref F 2
  SetVV
    release E 1
    addref F 3
    release F 2
    release F 1
 end
    release F 0
    F freed
    release E 0
    E freed
Fields
    addref C 1
    addref D 1
 H.FV := V1
    addref C 2
 H.FV := V2
    release C 1
    addref D 2
 H.V := V1
  SetV
    release D 1
    addref C 2
 H.V := V2
  SetV
    release C 1
    addref D 2
 H.FV := H.FV
 R.V := V1
    addref C 2
 R.V := V2
    release C 1
    addref D 3
 P^.V := V1
    addref C 2
 P^.V := V2
    release C 1
    addref D 4
 Arr[0] := V1
    addref C 2
 Arr[0] := V2
    release C 1
    addref D 5
 Arr[1] := Arr[0]
    addref D 6
 SA[0] := V1
    addref C 2
 SA[0] := V2
    release C 1
    addref D 7
 GV := V1
    addref C 2
 GV := V2
    release C 1
    addref D 8
 Assign(GV, V1)
    release D 7
    addref C 2
 AssignOut(GV, V2)
    release C 1
    addref D 8
 Assign(H.FV, V2)
    release D 7
    addref D 8
 clears
    release D 7
    release D 6
    release D 5
    release D 4
    release D 3
    release D 2
    release D 1
 end
    release D 0
    D freed
    release C 0
    C freed
Others
 abcdef abcdef abcdef
 1 10 1 2 20 2
 123
end
*)
