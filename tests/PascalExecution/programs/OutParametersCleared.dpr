{ TO-DO-PAS "Native Pascal: An out Parameter of a Counted Type Cleared Before the Call": the caller clears what an out
  parameter would hold before the call, as dcc64 37.0's does: a string, a dynamic array, an interface (its object released
  then), a reference to a procedure and a variant, the counted parts of a record or a static array, a managed record
  finalized then initialized; not an integer, an object, a short string, a method pointer or a plain procedural value. An
  untyped out parameter's, a generic one's, a virtual method's, an interface's method's, a procedural value's, a bare
  inherited's and an out parameter given on are cleared so; the clearing is a call in the order of the arguments, before
  what they read. The expected output is dcc64's, at -O0 and -O2. }
program OutParametersCleared;

{$APPTYPE CONSOLE}

type
  TObj = class(TInterfacedObject)
    Name: string;
    constructor Create(const AName: string);
    destructor Destroy; override;
  end;
  TRS = record S: string; N: Integer; end;
  TRI = record I: IInterface; N: Integer; end;
  TStrs = array[0..1] of string;
  TR8 = record A, B: Integer; end;
  TManaged = record
    N: Integer;
    class operator Initialize(out Dest: TManaged);
    class operator Finalize(var Dest: TManaged);
  end;
  THolder = record S: string; M: TManaged; end;
  TProcRef = reference to procedure;
  TEvent = procedure of object;
  TPlain = procedure;
  TMixed = record E: TEvent; S: string; end;
  TInner = record S: string; K: Integer; end;
  TOuter = record N: Integer; Inner: TInner; A: TArray<Integer>; V: Variant; Strs: array[0..1] of string; end;
  IGiver = interface
    procedure Give(out S: string);
  end;
  TBase = class(TInterfacedObject, IGiver)
    procedure Give(out S: string); virtual;
    procedure Take(out S: string); virtual;
    procedure Hello;
  end;
  TDerived = class(TBase)
    procedure Give(out S: string); override;
    procedure Take(out S: string); override;
  end;
  TOutProc = procedure(out S: string);
  TOutMethod = procedure(out S: string) of object;
  TBox<T> = class
    procedure Give(out Value: T);
    class procedure GenericGive<U>(out Value: U);
  end;

var
  GS: string;
  GN: Integer;
  GA: TArray<Integer>;
  GI: IInterface;
  GV: Variant;
  GRS: TRS;
  GRI: TRI;
  GStrs: TStrs;
  GO: TObject;
  GShort: ShortString;
  GR8: TR8;
  GM: TManaged;
  GRef: TProcRef;
  GE: TEvent;
  GP: TPlain;
  GW: WideString;
  GAnsi: AnsiString;
  GMixed: TMixed;
  GOuter: TOuter;
  Arr: array[0..2] of string;

constructor TObj.Create(const AName: string);
begin
  inherited Create;
  Name := AName;
end;

destructor TObj.Destroy;
begin
  WriteLn('  ', Name, ' destroyed');
  if Name = 'sets GN' then GN := 99;
  inherited;
end;

class operator TManaged.Initialize(out Dest: TManaged);
begin
  WriteLn('  Initialize');
  Dest.N := 100;
end;

class operator TManaged.Finalize(var Dest: TManaged);
begin
  WriteLn('  Finalize ', Dest.N);
end;

procedure TBase.Give(out S: string); begin WriteLn('  method reads "', S, '"'); end;
procedure TBase.Take(out S: string); begin WriteLn('  ancestor''s method reads "', S, '"'); end;
procedure TBase.Hello; begin end;

procedure TDerived.Give(out S: string);
begin
  S := 'derived';
  inherited;
end;

procedure TDerived.Take(out S: string);
begin
  S := 'derived';
  inherited Take(S);
end;

procedure TBox<T>.Give(out Value: T);
begin
  WriteLn('  generic class''s out reads empty: ', PPointer(@Value)^ = nil);
end;

class procedure TBox<T>.GenericGive<U>(out Value: U);
begin
  WriteLn('  generic method''s out reads empty: ', PPointer(@Value)^ = nil);
end;

function Arg(const Name: string): Integer;
begin
  WriteLn('  argument ', Name, ' evaluated; GS is "', GS, '"');
  Result := 1;
end;

function Index: Integer;
begin
  WriteLn('  index evaluated; Arr[1] is "', Arr[1], '"');
  Result := 1;
end;

procedure Plain; begin end;

procedure OutStr(out S: string); begin WriteLn('  out string reads "', S, '"'); S := 'set'; end;
procedure OutArr(out A: TArray<Integer>); begin WriteLn('  out dynamic array reads ', Length(A)); end;
procedure OutIntf(out I: IInterface); begin WriteLn('  out interface reads nil: ', I = nil); end;
procedure OutVar(out V: Variant); begin WriteLn('  out variant reads VType ', TVarData(V).VType); end;
procedure OutRS(out R: TRS); begin WriteLn('  out record of a string reads "', R.S, '" ', R.N); end;
procedure OutRI(out R: TRI); begin WriteLn('  out record of an interface reads nil: ', R.I = nil, ' ', R.N); end;
procedure OutStrs(out A: TStrs); begin WriteLn('  out static array of strings reads "', A[0], '" "', A[1], '"'); end;
procedure OutInt(out N: Integer); begin WriteLn('  out Integer reads ', N); end;
procedure OutObj(out O: TObject); begin WriteLn('  out object reads nil: ', O = nil); end;
procedure OutShort(out S: ShortString); begin WriteLn('  out ShortString reads "', S, '"'); end;
procedure OutR8(out R: TR8); begin WriteLn('  out record of 8 bytes reads ', R.A); end;
procedure OutManaged(out R: TManaged); begin WriteLn('  out managed record reads ', R.N); R.N := 7; end;
procedure OutHolder(out R: THolder); begin WriteLn('  out record holding a managed record reads "', R.S, '" ', R.M.N); end;
procedure OutRef(out P: TProcRef); begin WriteLn('  out reference to a procedure reads nil: ', not Assigned(P)); end;
procedure OutEvent(out E: TEvent); begin WriteLn('  out method pointer reads nil: ', not Assigned(E)); end;
procedure OutPlain(out P: TPlain); begin WriteLn('  out procedural value reads nil: ', not Assigned(P)); end;
procedure OutWide(out S: WideString); begin WriteLn('  out WideString reads "', S, '"'); end;
procedure OutAnsi(out S: AnsiString); begin WriteLn('  out AnsiString reads "', S, '"'); end;
procedure OutMixed(out R: TMixed); begin WriteLn('  out record of a method pointer reads ', Assigned(R.E), ' "', R.S, '"'); end;
procedure OutOuter(out R: TOuter);
begin
  WriteLn('  out record reads ', R.N, ' "', R.Inner.S, '" ', R.Inner.K, ' ', Length(R.A), ' ', TVarData(R.V).VType, ' "', R.Strs[0], '"');
end;
procedure OutElement(out S: string); begin WriteLn('  out element reads "', S, '"'); end;
procedure OutTarget(out S: string); begin WriteLn('  routine reads "', S, '"'); end;
procedure PassOn(out S: string);
begin
  S := 'assigned';
  OutTarget(S);
end;
procedure Untyped(out X); begin WriteLn('  untyped out reads nil: ', PPointer(@X)^ = nil); end;
procedure StrThen(out S: string; N: Integer); begin WriteLn('  in the routine'); end;
procedure ThenStr(N: Integer; out S: string); begin WriteLn('  in the routine'); end;
procedure IntfThen(out I: IInterface; N: Integer); begin WriteLn('  in the routine'); end;
procedure Three(out S: string; N, M: Integer); begin WriteLn('  in the routine'); end;
procedure ThreeLast(N, M: Integer; out S: string); begin WriteLn('  in the routine'); end;
procedure ReadThenOut(N: Integer; out I: IInterface); begin WriteLn('  routine given N = ', N); end;
procedure ReadCallOut(N, M: Integer; out I: IInterface); begin WriteLn('  routine given N = ', N); end;

procedure Kinds;
var
  GHolder: THolder;
begin
  GS := 'old';
  WriteLn('string:');
  OutStr(GS);
  WriteLn('  after: ', GS);
  SetLength(GA, 3);
  WriteLn('dynamic array:');
  OutArr(GA);
  WriteLn('  after: ', Length(GA));
  GI := TObj.Create('first');
  WriteLn('interface:');
  OutIntf(GI);
  WriteLn('  after');
  GV := 5;
  WriteLn('variant:');
  OutVar(GV);
  GRS.S := 'old';
  GRS.N := 3;
  WriteLn('record of a string:');
  OutRS(GRS);
  GRI.I := TObj.Create('second');
  GRI.N := 4;
  WriteLn('record of an interface:');
  OutRI(GRI);
  GStrs[0] := 'a';
  GStrs[1] := 'b';
  WriteLn('static array of strings:');
  OutStrs(GStrs);
  GN := 5;
  OutInt(GN);
  GO := TObject.Create;
  OutObj(GO);
  GO.Free;
  GShort := 'short';
  OutShort(GShort);
  GR8.A := 6;
  OutR8(GR8);
  WriteLn('managed record:');
  GM.N := 9;
  OutManaged(GM);
  WriteLn('  after: ', GM.N);
  WriteLn('record holding a managed record:');
  GHolder.S := 'old';
  GHolder.M.N := 9;
  OutHolder(GHolder);
  GHolder.M.N := 8;
  GRef := procedure begin end;
  OutRef(GRef);
  GE := TBase.Create.Hello;
  OutEvent(GE);
  GP := Plain;
  OutPlain(GP);
  GW := 'wide';
  OutWide(GW);
  GAnsi := 'ansi';
  OutAnsi(GAnsi);
  GMixed.E := GE;
  GMixed.S := 'old';
  OutMixed(GMixed);
  GOuter.N := 1;
  GOuter.Inner.S := 'inner';
  GOuter.Inner.K := 2;
  SetLength(GOuter.A, 3);
  GOuter.V := 4;
  GOuter.Strs[0] := 'x';
  OutOuter(GOuter);
  WriteLn('element of a called index:');
  Arr[1] := 'old';
  OutElement(Arr[Index]);
end;

procedure Calls;
var
  D: TBase;
  I: IGiver;
  F: TOutProc;
  M: TOutMethod;
  B: TBox<string>;
begin
  D := TDerived.Create;
  WriteLn('bare inherited:');
  GS := 'old';
  D.Give(GS);
  WriteLn('inherited with arguments:');
  GS := 'old';
  D.Take(GS);
  I := TBase.Create;
  WriteLn('interface''s method:');
  GS := 'old';
  I.Give(GS);
  WriteLn('procedural value:');
  F := OutTarget;
  GS := 'old';
  F(GS);
  WriteLn('method pointer:');
  M := D.Give;
  GS := 'old';
  M(GS);
  WriteLn('given on:');
  PassOn(GS);
  WriteLn('untyped string:');
  GS := 'old';
  Untyped(GS);
  WriteLn('untyped interface:');
  GI := TObj.Create('third');
  Untyped(GI);
  WriteLn('untyped dynamic array:');
  SetLength(GA, 2);
  Untyped(GA);
  B := TBox<string>.Create;
  GS := 'old';
  B.Give(GS);
  GS := 'old';
  TBox<Integer>.GenericGive<string>(GS);
  B.Free;
  D.Free;
end;

procedure Order;
begin
  WriteLn('order, out string first:');
  GS := 'old';
  StrThen(GS, Arg('second'));
  WriteLn('order, out string second:');
  GS := 'old';
  ThenStr(Arg('first'), GS);
  WriteLn('order, out interface first:');
  GI := TObj.Create('fourth');
  IntfThen(GI, Arg('second'));
  WriteLn('order, out string first, a global read after:');
  GS := 'old';
  GN := 5;
  Three(GS, Arg('second'), GN);
  WriteLn('order, out string last, a global read before:');
  GS := 'old';
  ThreeLast(GN, Arg('second'), GS);
  WriteLn('order, a global read before an out interface:');
  GN := 1;
  GI := TObj.Create('sets GN');
  ReadThenOut(GN, GI);
  WriteLn('order, a global read and a call before an out interface:');
  GN := 1;
  GI := TObj.Create('sets GN');
  ReadCallOut(GN, Arg('second'), GI);
end;

begin
  Kinds;
  Calls;
  Order;
  WriteLn('end');
end.

(* Output:
  Initialize
  Initialize
string:
  out string reads ""
  after: set
dynamic array:
  out dynamic array reads 0
  after: 0
interface:
  first destroyed
  out interface reads nil: TRUE
  after
variant:
  out variant reads VType 0
record of a string:
  out record of a string reads "" 3
record of an interface:
  second destroyed
  out record of an interface reads nil: TRUE 4
static array of strings:
  out static array of strings reads "" ""
  out Integer reads 5
  out object reads nil: FALSE
  out ShortString reads "short"
  out record of 8 bytes reads 6
managed record:
  Finalize 9
  Initialize
  out managed record reads 100
  after: 7
record holding a managed record:
  Finalize 9
  Initialize
  out record holding a managed record reads "" 100
  out reference to a procedure reads nil: TRUE
  out method pointer reads nil: FALSE
  out procedural value reads nil: FALSE
  out WideString reads ""
  out AnsiString reads ""
  out record of a method pointer reads TRUE ""
  out record reads 1 "" 2 0 0 ""
element of a called index:
  index evaluated; Arr[1] is "old"
  out element reads ""
  Finalize 8
bare inherited:
  method reads ""
inherited with arguments:
  ancestor's method reads ""
interface's method:
  method reads ""
procedural value:
  routine reads ""
method pointer:
  method reads ""
given on:
  routine reads ""
untyped string:
  untyped out reads nil: TRUE
untyped interface:
  third destroyed
  untyped out reads nil: TRUE
untyped dynamic array:
  untyped out reads nil: TRUE
  generic class's out reads empty: TRUE
  generic method's out reads empty: TRUE
order, out string first:
  argument second evaluated; GS is ""
  in the routine
order, out string second:
  argument first evaluated; GS is "old"
  in the routine
order, out interface first:
  fourth destroyed
  argument second evaluated; GS is ""
  in the routine
order, out string first, a global read after:
  argument second evaluated; GS is ""
  in the routine
order, out string last, a global read before:
  argument second evaluated; GS is "old"
  in the routine
order, a global read before an out interface:
  sets GN destroyed
  routine given N = 99
order, a global read and a call before an out interface:
  argument second evaluated; GS is ""
  sets GN destroyed
  routine given N = 99
end
  Finalize 7
*)
