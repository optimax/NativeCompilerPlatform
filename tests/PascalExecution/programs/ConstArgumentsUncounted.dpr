program ConstArgumentsUncounted;
{ An interface, a string or a dynamic array given to a const parameter from a global, an object's field, a global record's
  field, an element of a dynamic or a static array, a pointer's target, a record's field in an object or through a pointer,
  or a var parameter: passed as it is, uncounted by the caller, as dcc64 37.0 passes it (TO-DO-PAS "Native Pascal: A Global
  Given to a Const Parameter Without the Caller's Retain"), also where the routine replaces what holds it, which frees an
  object or an array only it held while the routine runs, as Delphi's does. A plain routine's, a virtual method's and its
  inherited call's, a property's writer's, an interface's method's, a method pointer's, a reference to a procedure's and a
  procedure variable's const parameter alike, a COM interface's, and a derived interface given to its base's. Each _AddRef
  and _Release writes the count it leaves. Written for these checks. }

{$APPTYPE CONSOLE}

uses
  SysUtils;

type
  IFoo = interface
    ['{2F2E3D4C-5B6A-4978-8695-A4B3C2D1E0F2}']
    function Value: Integer;
  end;

  IMore = interface(IFoo)
    ['{4F2E3D4C-5B6A-4978-8695-A4B3C2D1E0F4}']
    procedure More;
  end;

  ICom = interface(IUnknown)
    ['{5F2E3D4C-5B6A-4978-8695-A4B3C2D1E0F5}']
    function Number: Integer; stdcall;
  end;

  ITaker = interface
    ['{6F2E3D4C-5B6A-4978-8695-A4B3C2D1E0F6}']
    procedure Take(const I: IFoo);
  end;

  TLog = class(TInterfacedObject, IFoo, IMore, ICom)
    Name: string;
    constructor Create(const AName: string);
    destructor Destroy; override;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    function Value: Integer;
    procedure More;
    function Number: Integer; stdcall;
  end;

  TBase = class(TInterfacedObject, ITaker)
    procedure Take(const I: IFoo); virtual;
    procedure SetP(const I: IFoo);
    property P: IFoo write SetP;
  end;

  TDerived = class(TBase)
    procedure Take(const I: IFoo); override;
  end;

  TMethod1 = procedure(const I: IFoo) of object;
  TRef1 = reference to procedure(const I: IFoo);
  TPlain1 = procedure(const I: IFoo);

  TIntfs = array of IFoo;
  TInts = array of Integer;

  TRec = record
    F: IFoo;
    N: Integer;
  end;
  PRec = ^TRec;

  THolder = class
    F: IFoo;
    S: string;
    A: TIntfs;
    R: TRec;
  end;

var
  G, Keep: IFoo;
  GM: IMore;
  GC: ICom;
  GS, KeepS: string;
  GA: TIntfs;
  GI: TInts;
  H: THolder;
  GR: TRec;
  GE: array of IFoo;
  GSt: array[0..1] of IFoo;
  P: ^IFoo;
  PR: PRec;
  Shared: TLog;

constructor TLog.Create(const AName: string);
begin
  inherited Create;
  Name := AName;
end;

destructor TLog.Destroy;
begin
  Writeln('    ', Name, ' destroyed');
  inherited;
end;

function TLog._AddRef: Integer;
begin
  Result := inherited _AddRef;
  Writeln('    ', Name, ' +', Result);
end;

function TLog._Release: Integer;
begin
  Writeln('    ', Name, ' -', RefCount - 1);
  Result := inherited _Release;
end;

function TLog.Value: Integer;
begin
  Result := RefCount;
end;

procedure TLog.More;
begin
end;

function TLog.Number: Integer;
begin
  Result := RefCount;
end;

procedure TBase.Take(const I: IFoo);
begin
  Writeln('   base take ', Shared.RefCount);
end;

procedure TBase.SetP(const I: IFoo);
begin
  Writeln('   setter ', Shared.RefCount);
end;

procedure TDerived.Take(const I: IFoo);
begin
  Writeln('   derived take ', Shared.RefCount);
  inherited;
  inherited Take(I);
end;

procedure Plain(const I: IFoo);
begin
  Writeln('   plain ', Shared.RefCount);
  G := G;
end;

procedure TakeCom(const C: ICom);
begin
  Writeln('   com ', Shared.RefCount);
  GC := GC;
end;

procedure TakeMore(const M: IMore);
begin
  Writeln('   more ', Shared.RefCount);
end;

procedure ReadsOnly(const I: IFoo);
begin
  Writeln('   reads only ', I.Value);
end;

procedure Untouched(const I: IFoo);
begin
  Writeln('   untouched');
end;

procedure ClearsGlobal(const I: IFoo);
begin
  Writeln('   clears global, count ', I.Value);
  G := nil;
  Writeln('   cleared');
end;

procedure ClearsField(const I: IFoo);
begin
  Writeln('   clears field, count ', I.Value);
  H.F := nil;
  Writeln('   cleared');
end;

procedure ClearsRecord(const I: IFoo);
begin
  Writeln('   clears record field, count ', I.Value);
  GR.F := nil;
  Writeln('   cleared');
end;

procedure ClearsElement(const I: IFoo);
begin
  Writeln('   clears element, count ', I.Value);
  GE[0] := nil;
  Writeln('   cleared');
end;

procedure ClearsStatic(const I: IFoo);
begin
  Writeln('   clears static element, count ', I.Value);
  GSt[1] := nil;
  Writeln('   cleared');
end;

procedure ClearsTarget(const I: IFoo);
begin
  Writeln('   clears pointer target, count ', I.Value);
  P^ := nil;
  Writeln('   cleared');
end;

procedure ViaVar(var V: IFoo);
begin
  Writeln('   var parameter ', V.Value);
  ClearsGlobal(V);
end;

procedure TakeS(const S: string);
begin
  Writeln('   string ', StringRefCount(S));
  GS := 'other';
  Writeln('   string replaced');
end;

procedure TakeSReads(const S: string);
begin
  Writeln('   string reads only ', StringRefCount(S), ' ', S);
end;

procedure TakeA(const A: TIntfs);
begin
  Writeln('   array length ', Length(A));
  GA := nil;
  Writeln('   array cleared');
end;

procedure TakeAReads(const A: TIntfs);
begin
  Writeln('   array reads only ', Length(A), ' ', A[0].Value);
end;

procedure TakeI(const A: TInts);
begin
  Writeln('   integer array ', Length(A), ' ', A[0]);
  GI := nil;
  Writeln('   integer array cleared');
end;

procedure TakeFieldS(const S: string);
begin
  Writeln('   field string ', StringRefCount(S));
  H.S := 'other';
  Writeln('   field string replaced');
end;

procedure TakeFieldA(const A: TIntfs);
begin
  Writeln('   field array ', Length(A));
  H.A := nil;
  Writeln('   field array cleared');
end;

procedure Places;
begin
  Writeln('global, kept elsewhere');
  G := TLog.Create('g1');
  Keep := G;
  ReadsOnly(G);
  Untouched(G);
  ClearsGlobal(G);
  Writeln('  after ', Keep.Value);
  Keep := nil;
  Writeln('global, only holder');
  G := TLog.Create('g2');
  ClearsGlobal(G);
  Writeln('  after');
  Writeln('field');
  H.F := TLog.Create('f');
  ReadsOnly(H.F);
  ClearsField(H.F);
  Writeln('  after');
  Writeln('record field');
  GR.F := TLog.Create('r');
  ReadsOnly(GR.F);
  ClearsRecord(GR.F);
  Writeln('  after');
  Writeln('element');
  SetLength(GE, 1);
  GE[0] := TLog.Create('e');
  ReadsOnly(GE[0]);
  ClearsElement(GE[0]);
  Writeln('  after');
  Writeln('static element');
  GSt[1] := TLog.Create('s');
  ReadsOnly(GSt[1]);
  ClearsStatic(GSt[1]);
  Writeln('  after');
  Writeln('pointer target');
  New(P);
  P^ := TLog.Create('p');
  ReadsOnly(P^);
  ClearsTarget(P^);
  Writeln('  after');
  Dispose(P);
  Writeln('var parameter');
  G := TLog.Create('v');
  ViaVar(G);
  Writeln('  after');
  Writeln('string');
  GS := 'str' + IntToStr(Length(GE));
  KeepS := GS;
  TakeSReads(GS);
  TakeS(GS);
  Writeln('  after ', StringRefCount(KeepS));
  Writeln('array');
  SetLength(GA, 1);
  GA[0] := TLog.Create('a0');
  TakeAReads(GA);
  TakeA(GA);
  Writeln('  after');
  Writeln('integer array');
  GI := TInts.Create(5, 6);
  TakeI(GI);
  Writeln('  after');
  Writeln('field string');
  H.S := 'fs' + IntToStr(Length(GE));
  KeepS := H.S;
  TakeFieldS(H.S);
  Writeln('  after ', StringRefCount(KeepS));
  Writeln('field array');
  SetLength(H.A, 1);
  H.A[0] := TLog.Create('fa0');
  TakeFieldA(H.A);
  Writeln('  after');
end;

procedure Calls;
var
  B: TBase;
  T: ITaker;
  M: TMethod1;
  R: TRef1;
  PP: TPlain1;
begin
  Shared := TLog.Create('shared');
  G := Shared;
  Keep := G;
  GM := Shared;
  GC := Shared;
  H.R.F := Shared;
  New(PR);
  PR^.F := Shared;
  Writeln('start ', Shared.RefCount);
  B := TDerived.Create;
  Writeln('virtual');
  B.Take(G);
  Writeln('setter');
  B.P := G;
  T := B;
  Writeln('interface method');
  T.Take(G);
  Writeln('method pointer');
  M := B.Take;
  M(G);
  Writeln('reference');
  R := procedure(const I: IFoo) begin Writeln('   anonymous ', Shared.RefCount); G := G; end;
  R(G);
  Writeln('procedure variable');
  PP := Plain;
  PP(G);
  Writeln('COM interface');
  TakeCom(GC);
  Writeln('derived to base');
  Plain(GM);
  Writeln('derived');
  TakeMore(GM);
  Writeln('record field in an object');
  Plain(H.R.F);
  Writeln('record field through a pointer');
  Plain(PR^.F);
  Writeln('end ', Shared.RefCount);
  T := nil;
  R := nil;
  M := nil;
  H.R.F := nil;
  PR^.F := nil;
  Dispose(PR);
  GM := nil;
  GC := nil;
  Keep := nil;
  Writeln('cleared ', Shared.RefCount);
  G := nil;
end;

begin
  H := THolder.Create;
  Places;
  Calls;
  H.Free;
  Writeln('end');
end.

(* Output:
global, kept elsewhere
    g1 +1
    g1 +2
   reads only 2
   untouched
   clears global, count 2
    g1 -1
   cleared
  after 1
    g1 -0
    g1 destroyed
global, only holder
    g2 +1
   clears global, count 1
    g2 -0
    g2 destroyed
   cleared
  after
field
    f +1
   reads only 1
   clears field, count 1
    f -0
    f destroyed
   cleared
  after
record field
    r +1
   reads only 1
   clears record field, count 1
    r -0
    r destroyed
   cleared
  after
element
    e +1
   reads only 1
   clears element, count 1
    e -0
    e destroyed
   cleared
  after
static element
    s +1
   reads only 1
   clears static element, count 1
    s -0
    s destroyed
   cleared
  after
pointer target
    p +1
   reads only 1
   clears pointer target, count 1
    p -0
    p destroyed
   cleared
  after
var parameter
    v +1
   var parameter 1
   clears global, count 1
    v -0
    v destroyed
   cleared
  after
string
   string reads only 2 str1
   string 2
   string replaced
  after 1
array
    a0 +1
   array reads only 1 1
   array length 1
    a0 -0
    a0 destroyed
   array cleared
  after
integer array
   integer array 2 5
   integer array cleared
  after
field string
   field string 2
   field string replaced
  after 1
field array
    fa0 +1
   field array 1
    fa0 -0
    fa0 destroyed
   field array cleared
  after
    shared +1
    shared +2
    shared +3
    shared +4
    shared +5
    shared +6
start 6
virtual
   derived take 6
   base take 6
   base take 6
setter
   setter 6
interface method
   derived take 6
   base take 6
   base take 6
method pointer
   derived take 6
   base take 6
   base take 6
reference
   anonymous 6
    shared +7
    shared -6
procedure variable
   plain 6
    shared +7
    shared -6
COM interface
   com 6
    shared +7
    shared -6
derived to base
   plain 6
    shared +7
    shared -6
derived
   more 6
record field in an object
   plain 6
    shared +7
    shared -6
record field through a pointer
   plain 6
    shared +7
    shared -6
end 6
    shared -5
    shared -4
    shared -3
    shared -2
    shared -1
cleared 1
    shared -0
    shared destroyed
end
*)
