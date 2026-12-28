{ TO-DO-PAS "Native Pascal: Interface Parameters Counted as dcc64 Counts Them": inside a routine, the object behind a const
  interface parameter has the caller's count; behind a value one, the caller's and one more where the routine names the
  parameter (calls it, assigns it, keeps it in a field, a nested routine reads it, an anonymous method captures it, it is
  passed on by inherited), the caller's where it never does. A COM interface's are counted as a Native Pascal one's, and a
  virtual method's, an anonymous method's and a nested routine's parameter as a plain routine's. Given a global, an object's
  field, an element, a var parameter or an interface of a derived type, a value parameter is not counted by the caller for
  the call. The expected output is dcc64's, at -O0 and -O2. }
program InterfaceParameterCounts;

{$APPTYPE CONSOLE}

type
  IPas = interface
    procedure Hello;
  end;
  IMore = interface(IPas)
    procedure More;
  end;
  ICom = interface(IUnknown)
    ['{8E2B5D41-6C3A-4F7E-9B12-3D4C5A6E7F80}']
    procedure Hello; stdcall;
  end;
  TPas = class(TInterfacedObject, IPas, IMore)
    Name: string;
    constructor Create(const AName: string);
    destructor Destroy; override;
    procedure Hello;
    procedure More;
  end;
  TCom = class(TInterfacedObject, ICom)
    destructor Destroy; override;
    procedure Hello; stdcall;
  end;
  THolder = class
    Pas: IPas;
    Com: ICom;
  end;
  TBase = class
    procedure Take(I: IPas); virtual;
  end;
  TDerived = class(TBase)
    procedure Take(I: IPas); override;
  end;
  TTake = reference to procedure(I: IPas);
  TAction = reference to procedure;

var
  P: TPas;
  C: TCom;
  H, Other: THolder;
  GP: IPas;
  GC: ICom;
  GM: IMore;
  A: array of IPas;

constructor TPas.Create(const AName: string);
begin
  inherited Create;
  Name := AName;
end;

destructor TPas.Destroy;
begin
  WriteLn('  ', Name, ' destroyed');
  inherited;
end;

procedure TPas.Hello;
begin
end;

procedure TPas.More;
begin
end;

destructor TCom.Destroy;
begin
  WriteLn('  COM object destroyed');
  inherited;
end;

procedure TCom.Hello;
begin
end;

procedure ConstPas(const I: IPas);
begin
  WriteLn('  const: ', P.RefCount);
end;

procedure ValueUnused(I: IPas);
begin
  WriteLn('  value, unused: ', P.RefCount);
end;

procedure ValueCalled(I: IPas);
begin
  I.Hello;
  WriteLn('  value, called: ', P.RefCount);
end;

procedure ValueAssigned(I: IPas);
begin
  WriteLn('  value, assigned later: ', P.RefCount);
  I := TPas.Create('another');
  WriteLn('  after its assignment: ', P.RefCount);
end;

procedure ValueKept(I: IPas);
begin
  H.Pas := I;
  WriteLn('  value, kept in a field: ', P.RefCount);
end;

procedure ConstCom(const I: ICom);
begin
  WriteLn('  COM const: ', C.RefCount);
end;

procedure ValueComUnused(I: ICom);
begin
  WriteLn('  COM value, unused: ', C.RefCount);
end;

procedure ValueComCalled(I: ICom);
begin
  I.Hello;
  WriteLn('  COM value, called: ', C.RefCount);
end;

procedure ValueComAssigned(I: ICom);
begin
  WriteLn('  COM value, assigned later: ', C.RefCount);
  I := nil;
  WriteLn('  after nil: ', C.RefCount);
end;

procedure ValueComKept(I: ICom);
begin
  H.Com := I;
  WriteLn('  COM value, kept in a field: ', C.RefCount);
end;

procedure ValueNested(I: IPas);

  procedure Inner;
  begin
    I.Hello;
    WriteLn('  value, read by a nested routine: ', P.RefCount);
  end;

begin
  Inner;
end;

procedure ValueCaptured(I: IPas);
var
  F: TAction;
begin
  F := procedure begin I.Hello; end;
  WriteLn('  value, captured: ', P.RefCount);
end;

procedure PassedOn(I: IPas);
begin
  WriteLn('  value, passed on: ', P.RefCount);
  ConstPas(I);
  ValueUnused(I);
  ValueCalled(I);
end;

procedure ConstPassedOn(const I: IPas);
begin
  WriteLn('  const, passed on: ', P.RefCount);
  ConstPas(I);
  ValueUnused(I);
  ValueCalled(I);
end;

procedure FromVar(var I: IPas);
begin
  WriteLn('  var: ', P.RefCount);
  ValueUnused(I);
  ValueCalled(I);
end;

procedure TBase.Take(I: IPas);
begin
  WriteLn('  inherited, unused: ', P.RefCount);
end;

procedure TDerived.Take(I: IPas);
begin
  WriteLn('  override, calling inherited: ', P.RefCount);
  inherited;
end;

procedure Locals;
var
  L: IPas;
  K: ICom;
begin
  L := P;
  K := C;
  WriteLn('locals: ', P.RefCount, ' ', C.RefCount);
  ConstPas(L);
  ValueUnused(L);
  ValueCalled(L);
  ValueAssigned(L);
  ValueKept(L);
  H.Pas := nil;
  ConstCom(K);
  ValueComUnused(K);
  ValueComCalled(K);
  ValueComAssigned(K);
  ValueComKept(K);
  H.Com := nil;
  PassedOn(L);
  ConstPassedOn(L);
  WriteLn('after the locals: ', P.RefCount, ' ', C.RefCount);
end;

var
  B: TBase;
  T: TTake;
begin
  H := THolder.Create;
  Other := THolder.Create;
  P := TPas.Create('Pascal object');
  C := TCom.Create;
  GP := P;
  GC := C;
  Locals;
  WriteLn('globals: ', P.RefCount, ' ', C.RefCount);
  ValueUnused(GP);
  ValueCalled(GP);
  ValueAssigned(GP);
  ValueKept(GP);
  H.Pas := nil;
  ValueComUnused(GC);
  ValueComCalled(GC);
  ValueComAssigned(GC);
  ValueComKept(GC);
  H.Com := nil;
  ValueNested(GP);
  ValueCaptured(GP);
  PassedOn(GP);
  B := TDerived.Create;
  B.Take(GP);
  B.Free;
  T := procedure(I: IPas) begin WriteLn('  anonymous, unused: ', P.RefCount); end;
  T(GP);
  T := procedure(I: IPas) begin I.Hello; WriteLn('  anonymous, called: ', P.RefCount); end;
  T(GP);
  T := nil;
  FromVar(GP);
  Other.Pas := GP;
  WriteLn('an object''s field: ', P.RefCount);
  ValueUnused(Other.Pas);
  ValueCalled(Other.Pas);
  Other.Pas := nil;
  SetLength(A, 1);
  A[0] := GP;
  WriteLn('an element: ', P.RefCount);
  ValueUnused(A[0]);
  ValueCalled(A[0]);
  A := nil;
  GM := P;
  WriteLn('a derived interface: ', P.RefCount);
  ValueUnused(GM);
  ValueCalled(GM);
  GM := nil;
  WriteLn('end: ', P.RefCount, ' ', C.RefCount);
  GP := nil;
  GC := nil;
  H.Free;
  Other.Free;
end.

(* Output:
locals: 2 2
  const: 2
  value, unused: 2
  value, called: 3
  value, assigned later: 3
  after its assignment: 2
  another destroyed
  value, kept in a field: 4
  COM const: 2
  COM value, unused: 2
  COM value, called: 3
  COM value, assigned later: 3
  after nil: 2
  COM value, kept in a field: 4
  value, passed on: 3
  const: 3
  value, unused: 3
  value, called: 4
  const, passed on: 2
  const: 2
  value, unused: 2
  value, called: 3
after the locals: 2 2
globals: 1 1
  value, unused: 1
  value, called: 2
  value, assigned later: 2
  after its assignment: 1
  another destroyed
  value, kept in a field: 3
  COM value, unused: 1
  COM value, called: 2
  COM value, assigned later: 2
  after nil: 1
  COM value, kept in a field: 3
  value, read by a nested routine: 2
  value, captured: 3
  value, passed on: 2
  const: 2
  value, unused: 2
  value, called: 3
  override, calling inherited: 2
  inherited, unused: 2
  anonymous, unused: 1
  anonymous, called: 2
  var: 1
  value, unused: 1
  value, called: 2
an object's field: 2
  value, unused: 2
  value, called: 3
an element: 2
  value, unused: 2
  value, called: 3
a derived interface: 2
  value, unused: 2
  value, called: 3
end: 1 1
  Pascal object destroyed
  COM object destroyed
*)
