program VariantLifetimes;
{ How long the interfaces made from variants and the variants made from interfaces live, as dcc64 37.0 keeps them, which
  npas did not until TO-DO-PAS "Native Pascal: Variant Lifetimes as dcc64's": a variant's interface that an assignment's
  place takes (a local or inline variable, a global, an object's or a record's field, an element, a var parameter,
  Result, a property written to its field, I := V and I := IInterface(V)) is the place's alone, where npas kept it in a
  hidden local until the routine's end; one a typecast gives in an expression, an argument's, a property writer method's
  is kept so; the variant made from an interface for a Variant parameter, value or const, is kept until the routine's end,
  the last made first, the program's block's until it ends, where npas released a value parameter's after the call, a
  const parameter's the first made first and the program's block's never. Each count is the object's at a point of the
  routine. Written for these checks. }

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
    F: IInterface;
  end;

  TRec = record
    I: IInterface;
  end;

  TProp = class
    FI: IInterface;
    FArr: array[0..1] of IInterface;
    procedure SetI(const Value: IInterface);
    property ByMethod: IInterface read FI write SetI;
    property ByField: IInterface read FI write FI;
  end;

var
  A, B: TCounted;
  G: IInterface;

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
end;

function TCounted._Release: Integer;
begin
  Dec(FCount);
  Result := FCount;
  if FCount = 0 then
  begin
    Writeln('    ', FName, ' freed');
    Destroy;
  end;
end;

procedure TProp.SetI(const Value: IInterface);
begin
  FI := Value;
end;

procedure Show(const Where: string);
begin
  Writeln('  ', Where, ': A ', A.FCount, ', B ', B.FCount);
end;

procedure TakeVariant(V: Variant);
begin
  Show('in TakeVariant');
end;

procedure TakeConstVariant(const V: Variant);
begin
  Show('in TakeConstVariant');
end;

procedure TakeIntf(I: IInterface);
begin
  Show('in TakeIntf');
end;

procedure TakeConstIntf(const I: IInterface);
begin
  Show('in TakeConstIntf');
end;

procedure AssignFromVariant(const V: Variant);
var
  I: IInterface;
begin
  Show('before');
  I := V;
  Show('assigned');
  I := nil;
  Show('nil');
end;

procedure CastFromVariant(const V: Variant);
var
  I: IInterface;
begin
  I := IInterface(V);
  Show('assigned');
  I := nil;
  Show('nil');
end;

procedure InlineFromVariant(const V: Variant);
begin
  var I: IInterface := V;
  Show('assigned');
  I := nil;
  Show('nil');
end;

procedure GlobalFromVariant(const V: Variant);
begin
  G := V;
  Show('assigned');
  G := nil;
  Show('nil');
end;

procedure FieldsFromVariant(const V: Variant);
var
  H: THolder;
  R: TRec;
begin
  H := THolder.Create;
  H.F := V;
  Show('field');
  H.F := nil;
  Show('field nil');
  R.I := V;
  Show('record field');
  R.I := nil;
  Show('record field nil');
  H.Free;
end;

function ResultFromVariant(const V: Variant): IInterface;
begin
  Result := V;
  Show('result');
end;

procedure CallResultFromVariant(const V: Variant);
var
  I: IInterface;
begin
  I := ResultFromVariant(V);
  Show('called');
  I := nil;
  Show('nil');
end;

procedure VarParam(var I: IInterface; const V: Variant);
begin
  I := V;
  Show('var parameter');
  I := nil;
  Show('nil');
end;

procedure CallVarParam(const V: Variant);
var
  I: IInterface;
begin
  VarParam(I, V);
end;

procedure PropertiesFromVariant(const V: Variant);
var
  P: TProp;
begin
  P := TProp.Create;
  P.ByMethod := V;
  Show('by method');
  P.ByMethod := nil;
  Show('method nil');
  P.ByField := V;
  Show('by field');
  P.ByField := nil;
  Show('field nil');
  P.FArr[1] := V;
  Show('element');
  P.FArr[1] := nil;
  Show('element nil');
  P.Free;
end;

procedure CastInExpression(const V: Variant);
begin
  if IInterface(V) <> nil then Show('compared');
  Show('after');
end;

procedure ArgumentsFromVariant(const V: Variant);
begin
  TakeIntf(V);
  Show('after value call');
  TakeConstIntf(V);
  Show('after const call');
end;

procedure ValueVariantOfInterface;
var
  I: IInterface;
begin
  I := A;
  Show('before');
  TakeVariant(I);
  Show('after call');
end;

procedure ConstVariantOfInterface;
var
  I: IInterface;
begin
  I := A;
  Show('before');
  TakeConstVariant(I);
  Show('after call');
end;

procedure TwoValueVariants;
var
  I, J: IInterface;
begin
  I := A;
  J := B;
  Show('before');
  TakeVariant(I);
  TakeVariant(J);
  Show('after calls');
end;

procedure FreshValueVariants;
begin
  TakeVariant(TCounted.Create('X') as IInterface);
  TakeVariant(TCounted.Create('Y') as IInterface);
  Writeln('  after calls');
end;

procedure FreshConstVariants;
begin
  TakeConstVariant(TCounted.Create('X') as IInterface);
  TakeConstVariant(TCounted.Create('Y') as IInterface);
  Writeln('  after calls');
end;

procedure Run(const Name: string; P: TProc);
begin
  Writeln(Name);
  P;
  Show('returned');
end;

var
  IA, IB: IInterface;
  VA: Variant;
begin
  A := TCounted.Create('A');
  B := TCounted.Create('B');
  IA := A;
  IB := B;
  VA := IA;
  Show('start');
  Run('AssignFromVariant', procedure begin AssignFromVariant(VA); end);
  Run('CastFromVariant', procedure begin CastFromVariant(VA); end);
  Run('InlineFromVariant', procedure begin InlineFromVariant(VA); end);
  Run('GlobalFromVariant', procedure begin GlobalFromVariant(VA); end);
  Run('FieldsFromVariant', procedure begin FieldsFromVariant(VA); end);
  Run('CallResultFromVariant', procedure begin CallResultFromVariant(VA); end);
  Run('CallVarParam', procedure begin CallVarParam(VA); end);
  Run('PropertiesFromVariant', procedure begin PropertiesFromVariant(VA); end);
  Run('CastInExpression', procedure begin CastInExpression(VA); end);
  Run('ArgumentsFromVariant', procedure begin ArgumentsFromVariant(VA); end);
  Run('ValueVariantOfInterface', ValueVariantOfInterface);
  Run('ConstVariantOfInterface', ConstVariantOfInterface);
  Run('TwoValueVariants', TwoValueVariants);
  Run('FreshValueVariants', FreshValueVariants);
  Run('FreshConstVariants', FreshConstVariants);
  Writeln('main');
  TakeConstVariant(TCounted.Create('M1') as IInterface);
  Writeln('main after const');
  TakeVariant(TCounted.Create('M2') as IInterface);
  Writeln('main after value');
  VA := Unassigned;
  IA := nil;
  IB := nil;
  Writeln('end');
end.

(* Output:
  start: A 2, B 1
AssignFromVariant
  before: A 2, B 1
  assigned: A 3, B 1
  nil: A 2, B 1
  returned: A 2, B 1
CastFromVariant
  assigned: A 3, B 1
  nil: A 2, B 1
  returned: A 2, B 1
InlineFromVariant
  assigned: A 3, B 1
  nil: A 2, B 1
  returned: A 2, B 1
GlobalFromVariant
  assigned: A 3, B 1
  nil: A 2, B 1
  returned: A 2, B 1
FieldsFromVariant
  field: A 3, B 1
  field nil: A 2, B 1
  record field: A 3, B 1
  record field nil: A 2, B 1
  returned: A 2, B 1
CallResultFromVariant
  result: A 3, B 1
  called: A 3, B 1
  nil: A 2, B 1
  returned: A 2, B 1
CallVarParam
  var parameter: A 3, B 1
  nil: A 2, B 1
  returned: A 2, B 1
PropertiesFromVariant
  by method: A 4, B 1
  method nil: A 3, B 1
  by field: A 4, B 1
  field nil: A 3, B 1
  element: A 4, B 1
  element nil: A 3, B 1
  returned: A 2, B 1
CastInExpression
  compared: A 3, B 1
  after: A 3, B 1
  returned: A 2, B 1
ArgumentsFromVariant
  in TakeIntf: A 3, B 1
  after value call: A 3, B 1
  in TakeConstIntf: A 4, B 1
  after const call: A 4, B 1
  returned: A 2, B 1
ValueVariantOfInterface
  before: A 3, B 1
  in TakeVariant: A 4, B 1
  after call: A 4, B 1
  returned: A 2, B 1
ConstVariantOfInterface
  before: A 3, B 1
  in TakeConstVariant: A 4, B 1
  after call: A 4, B 1
  returned: A 2, B 1
TwoValueVariants
  before: A 3, B 2
  in TakeVariant: A 4, B 2
  in TakeVariant: A 4, B 3
  after calls: A 4, B 3
  returned: A 2, B 1
FreshValueVariants
  in TakeVariant: A 2, B 1
  in TakeVariant: A 2, B 1
  after calls
    Y freed
    X freed
  returned: A 2, B 1
FreshConstVariants
  in TakeConstVariant: A 2, B 1
  in TakeConstVariant: A 2, B 1
  after calls
    Y freed
    X freed
  returned: A 2, B 1
main
  in TakeConstVariant: A 2, B 1
main after const
  in TakeVariant: A 2, B 1
main after value
    A freed
    B freed
end
    M2 freed
    M1 freed
*)
