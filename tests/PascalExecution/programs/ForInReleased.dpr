program ForInReleased;
{ When a for-in loop releases the copy of the dynamic array it goes over and its inline variable, as dcc64 37.0 releases
  them, which npas did not until TO-DO-PAS "Native Pascal: A For-In Loop's Variable and Its Array Released as dcc64": the
  loop's end releases the array's copy, then the variable, Break too, where npas kept both until the routine's end; an
  enumerator's finally releases the variable after it frees the enumerator; Exit, raise and goto leave them to the
  routine's end, which releases them after its kept results and before its locals, the last made first. A variable the
  routine declares is its own local. Over a local's, a global's, a field's and a call's dynamic array, a static array,
  records, class, record and interface enumerators, in nested loops, a block, a case statement, while and repeat loops,
  beside managed records, discarded and kept results, and in the program's block. Each value is made in a pool and given
  to its variable, the pool cleared before the loop, so that only the variable holds it then. Written for these checks. }

{$APPTYPE CONSOLE}

uses
  SysUtils;

type
  TProc0 = procedure;

  TNoisy = class(TInterfacedObject)
    FName: string;
    constructor Create(const AName: string);
    destructor Destroy; override;
  end;

  TIntfs = array of IInterface;
  TArr2 = array[0..1] of IInterface;

  TPair = record
    I1, I2: IInterface;
  end;
  TPairs = array of TPair;

  TMan = record
    N: string;
    class operator Initialize(out R: TMan);
    class operator Finalize(var R: TMan);
  end;

  THolder = class
    FArr: TIntfs;
  end;

  TEnum = class
    FIndex: Integer;
    constructor Create;
    destructor Destroy; override;
    function MoveNext: Boolean;
    function GetCurrent: IInterface;
    property Current: IInterface read GetCurrent;
  end;

  TBag = class
    function GetEnumerator: TEnum;
  end;

  TRecEnum = record
    FIndex: Integer;
    function MoveNext: Boolean;
    function GetCurrent: IInterface;
    property Current: IInterface read GetCurrent;
  end;

  TRecBag = record
    function GetEnumerator: TRecEnum;
  end;

  IEnum = interface
    function MoveNext: Boolean;
    function GetCurrent: IInterface;
    property Current: IInterface read GetCurrent;
  end;

  TIEnum = class(TInterfacedObject, IEnum)
    FIndex: Integer;
    constructor Create;
    destructor Destroy; override;
    function MoveNext: Boolean;
    function GetCurrent: IInterface;
  end;

  TIBag = class
    function GetEnumerator: IEnum;
  end;

var
  Pool: array[0..3] of IInterface;
  GArr: TIntfs;

constructor TNoisy.Create(const AName: string);
begin
  inherited Create;
  FName := AName;
end;

destructor TNoisy.Destroy;
begin
  Writeln('  release ', FName);
  inherited;
end;

class operator TMan.Initialize(out R: TMan);
begin
  R.N := '';
end;

class operator TMan.Finalize(var R: TMan);
begin
  if R.N <> '' then Writeln('  finalize ', R.N);
end;

procedure Make(const Names: array of string);
var
  K: Integer;
begin
  for K := 0 to High(Names) do Pool[K] := TNoisy.Create(Names[K]);
end;

procedure Drop;
var
  K: Integer;
begin
  for K := 0 to High(Pool) do Pool[K] := nil;
end;

procedure Run(const Name: string; P: TProc0);
begin
  Writeln(Name);
  P;
end;

function Get(const Name: string): IInterface;
begin
  Result := TNoisy.Create(Name);
end;

function MakeArr(const A, B: string): TIntfs;
begin
  SetLength(Result, 2);
  Result[0] := Get(A); Result[1] := Get(B);
end;

function MakeStatic(const A, B: string): TArr2;
begin
  Result[0] := Get(A); Result[1] := Get(B);
end;

function MakePairs(const A, B, C, D: string): TPairs;
begin
  SetLength(Result, 2);
  Result[0].I1 := Get(A); Result[0].I2 := Get(B);
  Result[1].I1 := Get(C); Result[1].I2 := Get(D);
end;

constructor TEnum.Create;
begin
  FIndex := -1;
end;

destructor TEnum.Destroy;
begin
  Writeln('  enumerator freed');
  inherited;
end;

function TEnum.MoveNext: Boolean;
begin
  Inc(FIndex);
  Result := FIndex < 2;
end;

function TEnum.GetCurrent: IInterface;
begin
  Result := Get('N' + IntToStr(FIndex));
end;

function TBag.GetEnumerator: TEnum;
begin
  Result := TEnum.Create;
end;

function TRecEnum.MoveNext: Boolean;
begin
  Inc(FIndex);
  Result := FIndex < 2;
end;

function TRecEnum.GetCurrent: IInterface;
begin
  Result := Get('R' + IntToStr(FIndex));
end;

function TRecBag.GetEnumerator: TRecEnum;
begin
  Result.FIndex := -1;
end;

constructor TIEnum.Create;
begin
  inherited Create;
  FIndex := -1;
end;

destructor TIEnum.Destroy;
begin
  Writeln('  enumerator released');
  inherited;
end;

function TIEnum.MoveNext: Boolean;
begin
  Inc(FIndex);
  Result := FIndex < 2;
end;

function TIEnum.GetCurrent: IInterface;
begin
  Result := Get('I' + IntToStr(FIndex));
end;

function TIBag.GetEnumerator: IEnum;
begin
  Result := TIEnum.Create;
end;

procedure LocalArray;
var
  Arr: TIntfs;
begin
  Make(['E0', 'E1']);
  SetLength(Arr, 2); Arr[0] := Pool[0]; Arr[1] := Pool[1];
  Drop;
  for var E in Arr do Writeln('  each');
  Writeln('  after for');
  Arr := nil;
  Writeln('  nil');
end;

procedure DeclaredVariable;
var
  Arr: TIntfs;
  E: IInterface;
begin
  Make(['E0', 'E1']);
  SetLength(Arr, 2); Arr[0] := Pool[0]; Arr[1] := Pool[1];
  Drop;
  for E in Arr do Writeln('  each');
  Writeln('  after for');
  Arr := nil;
  Writeln('  nil');
end;

procedure LocalArrayBreak;
var
  Arr: TIntfs;
begin
  Make(['E0', 'E1']);
  SetLength(Arr, 2); Arr[0] := Pool[0]; Arr[1] := Pool[1];
  Drop;
  for var E in Arr do
  begin
    Writeln('  first');
    Break;
  end;
  Writeln('  after for');
  Arr := nil;
  Writeln('  nil');
end;

procedure ArrayReplaced;
var
  Arr: TIntfs;
begin
  Make(['E0', 'E1', 'N0']);
  SetLength(Arr, 2); Arr[0] := Pool[0]; Arr[1] := Pool[1];
  for var E in Arr do Writeln('  each');
  Writeln('  after for');
  SetLength(Arr, 1); Arr[0] := Pool[2];
  Drop;
  Writeln('  replaced');
  Arr := nil;
  Writeln('  nil');
end;

procedure ArrayClearedInLoop;
var
  Arr: TIntfs;
begin
  Arr := MakeArr('E0', 'E1');
  for var E in Arr do
  begin
    Writeln('  each ', E <> nil);
    Arr := nil;
    Writeln('  cleared');
  end;
  Writeln('  after for');
end;

procedure StaticArray;
var
  Arr: TArr2;
begin
  Make(['E0', 'E1']);
  Arr[0] := Pool[0]; Arr[1] := Pool[1];
  Drop;
  for var E in Arr do Writeln('  each');
  Writeln('  after for');
  Arr[0] := nil; Arr[1] := nil;
  Writeln('  nil');
end;

procedure StaticCall;
begin
  for var E in MakeStatic('S0', 'S1') do Writeln('  each');
  Writeln('  after for');
end;

procedure CallArray;
begin
  for var E in MakeArr('M0', 'M1') do Writeln('  each');
  Writeln('  after for');
end;

procedure CallArrayBreak;
begin
  for var E in MakeArr('M0', 'M1') do
  begin
    Writeln('  first');
    Break;
  end;
  Writeln('  after for');
end;

procedure CallArrayDeclaredBreak;
var
  E: IInterface;
begin
  for E in MakeArr('M0', 'M1') do
  begin
    Writeln('  first');
    Break;
  end;
  Writeln('  after for');
end;

procedure GlobalArray;
begin
  Make(['G0', 'G1']);
  SetLength(GArr, 2); GArr[0] := Pool[0]; GArr[1] := Pool[1];
  Drop;
  for var E in GArr do Writeln('  each');
  Writeln('  after for');
  GArr := nil;
  Writeln('  nil');
end;

procedure FieldArray;
var
  H: THolder;
begin
  H := THolder.Create;
  H.FArr := MakeArr('F0', 'F1');
  for var E in H.FArr do Writeln('  each');
  Writeln('  after for');
  H.FArr := nil;
  Writeln('  nil');
  H.Free;
end;

procedure Pairs;
var
  Recs: TPairs;
begin
  Recs := MakePairs('A1', 'A2', 'B1', 'B2');
  for var R in Recs do Writeln('  each');
  Writeln('  after for');
  Recs := nil;
  Writeln('  nil');
end;

procedure PairsBreak;
begin
  for var R in MakePairs('A1', 'A2', 'B1', 'B2') do
  begin
    Writeln('  first');
    Break;
  end;
  Writeln('  after for');
end;

procedure EmptyArray;
var
  Arr: TIntfs;
begin
  for var E in Arr do Writeln('?');
  Writeln('  after for');
end;

procedure NestedLoops;
begin
  for var E in MakeArr('A0', 'A1') do
  begin
    for var F in MakeArr('B0', 'B1') do Writeln('  inner');
    Writeln('  after inner');
  end;
  Writeln('  after outer');
end;

procedure LoopInBlock;
var
  M: TMan;
begin
  M.N := 'M';
  begin
    var L: IInterface := Get('L');
    for var E in MakeArr('X0', 'X1') do Writeln('  each');
    Writeln('  after for');
    var K: IInterface := Get('K');
  end;
  Writeln('  after block');
end;

procedure InCase(K: Integer);
begin
  case K of
    1: for var E in MakeArr('C0', 'C1') do Writeln('  each');
  else
    Writeln('?');
  end;
  Writeln('  after case');
end;

procedure InWhile;
var
  K: Integer;
begin
  K := 0;
  while K < 2 do
  begin
    Inc(K);
    for var E in MakeArr('X' + IntToStr(K), 'Y' + IntToStr(K)) do Writeln('  each');
    Writeln('  after for');
  end;
  Writeln('  after while');
end;

procedure InRepeat;
var
  K: Integer;
begin
  K := 0;
  repeat
    Inc(K);
    for var E in MakeArr('X' + IntToStr(K), 'Y' + IntToStr(K)) do
      if K = 1 then Continue else Break;
    Writeln('  after for');
  until K = 2;
  Writeln('  after repeat');
end;

procedure ClassEnum;
var
  B: TBag;
begin
  B := TBag.Create;
  for var X in B do Writeln('  each');
  Writeln('  after for');
  B.Free;
end;

procedure ClassEnumDeclared;
var
  B: TBag;
  X: IInterface;
begin
  B := TBag.Create;
  for X in B do Writeln('  each');
  Writeln('  after for');
  B.Free;
end;

procedure ClassEnumBreak;
var
  B: TBag;
begin
  B := TBag.Create;
  for var X in B do
  begin
    Writeln('  first');
    Break;
  end;
  Writeln('  after for');
  B.Free;
end;

procedure ClassEnumRaise;
var
  B: TBag;
begin
  B := TBag.Create;
  try
    for var X in B do
    begin
      Writeln('  first');
      raise Exception.Create('e');
    end;
  except
    Writeln('  caught');
  end;
  Writeln('  after try');
  B.Free;
end;

procedure ClassEnumExit;
var
  B: TBag;
begin
  B := TBag.Create;
  try
    for var X in B do
    begin
      Writeln('  first');
      Exit;
    end;
  finally
    Writeln('  finally');
    B.Free;
  end;
end;

procedure RecordEnum;
var
  B: TRecBag;
begin
  for var X in B do Writeln('  each');
  Writeln('  after for');
end;

procedure RecordEnumExit;
var
  B: TRecBag;
  L: IInterface;
begin
  L := Get('L');
  for var X in B do
  begin
    Writeln('  first');
    Exit;
  end;
end;

procedure InterfaceEnum;
var
  B: TIBag;
begin
  B := TIBag.Create;
  for var X in B do Writeln('  each');
  Writeln('  after for');
  B.Free;
end;

procedure InterfaceEnumExit;
var
  B: TIBag;
  L: IInterface;
begin
  L := Get('L');
  B := TIBag.Create;
  try
    for var X in B do
    begin
      Writeln('  first');
      Exit;
    end;
  finally
    Writeln('  finally');
    B.Free;
  end;
end;

procedure ExitLocal(Stop: Boolean);
var
  L: IInterface;
begin
  L := Get('L');
  for var E in MakeArr('X0', 'X1') do
  begin
    Writeln('  first');
    if Stop then Exit;
  end;
  Writeln('?');
end;

procedure RaiseLocal;
var
  L: IInterface;
begin
  L := Get('L');
  for var E in MakeArr('X0', 'X1') do
  begin
    Writeln('  first');
    raise Exception.Create('e');
  end;
end;

procedure RaiseInTry;
begin
  try
    for var E in MakeArr('X0', 'X1') do
    begin
      Writeln('  first');
      raise Exception.Create('e');
    end;
  except
    Writeln('  caught');
  end;
  Writeln('  after try');
end;

procedure ExitInline(Stop: Boolean);
begin
  var L := Get('L');
  for var E in MakeArr('X0', 'X1') do
  begin
    Writeln('  first');
    if Stop then Exit;
  end;
  Writeln('?');
end;

procedure ExitNested;
begin
  for var A in MakeArr('A0', 'A1') do
    for var B in MakeArr('B0', 'B1') do
    begin
      Writeln('  inner');
      Exit;
    end;
end;

procedure ExitDeclared(Stop: Boolean);
var
  L: IInterface;
  E: IInterface;
  K: IInterface;
begin
  L := Get('L');
  K := Get('K');
  for E in MakeArr('X0', 'X1') do
  begin
    Writeln('  first');
    if Stop then Exit;
  end;
end;

procedure ExitStatic;
var
  Arr: TArr2;
begin
  Make(['S0', 'S1']);
  Arr[0] := Pool[0]; Arr[1] := Pool[1];
  Drop;
  for var E in Arr do
  begin
    Writeln('  first');
    Arr[0] := nil;
    Writeln('  cleared');
    Exit;
  end;
end;

procedure ExitManaged;
var
  M: TMan;
  L: IInterface;
begin
  L := Get('L');
  M.N := 'M';
  for var E in MakeArr('X0', 'X1') do
  begin
    Writeln('  first');
    Exit;
  end;
end;

procedure ExitDiscarded;
var
  L: IInterface;
begin
  L := Get('L');
  Get('D');
  for var E in MakeArr('X0', 'X1') do
  begin
    Writeln('  first');
    Exit;
  end;
end;

procedure ExitKeptResult;
var
  L: IInterface;
begin
  L := Get('L');
  if Get('K') <> nil then Writeln('  k');
  for var E in MakeArr('X0', 'X1') do
  begin
    Writeln('  first');
    if Get('J') <> nil then Exit;
  end;
end;

procedure ExitInBlock;
begin
  begin
    var A := Get('A');
    for var E in MakeArr('X0', 'X1') do
    begin
      var B := Get('B');
      Writeln('  first');
      Exit;
    end;
  end;
end;

procedure CallInCase; begin InCase(1); end;
procedure CallClassEnumExit; begin ClassEnumExit; Writeln('  after'); end;
procedure CallRecordEnumExit; begin RecordEnumExit; Writeln('  after'); end;
procedure CallInterfaceEnumExit; begin InterfaceEnumExit; Writeln('  after'); end;
procedure CallExitLocal; begin ExitLocal(True); Writeln('  after'); end;
procedure CallExitInline; begin ExitInline(True); Writeln('  after'); end;
procedure CallExitNested; begin ExitNested; Writeln('  after'); end;
procedure CallExitDeclared; begin ExitDeclared(True); Writeln('  after'); end;
procedure CallExitStatic; begin ExitStatic; Writeln('  after'); end;
procedure CallExitManaged; begin ExitManaged; Writeln('  after'); end;
procedure CallExitDiscarded; begin ExitDiscarded; Writeln('  after'); end;
procedure CallExitKeptResult; begin ExitKeptResult; Writeln('  after'); end;
procedure CallExitInBlock; begin ExitInBlock; Writeln('  after'); end;

procedure CallRaiseLocal;
begin
  try
    RaiseLocal;
  except
    Writeln('  caught');
  end;
end;

begin
  Run('LocalArray', LocalArray);
  Run('DeclaredVariable', DeclaredVariable);
  Run('LocalArrayBreak', LocalArrayBreak);
  Run('ArrayReplaced', ArrayReplaced);
  Run('ArrayClearedInLoop', ArrayClearedInLoop);
  Run('StaticArray', StaticArray);
  Run('StaticCall', StaticCall);
  Run('CallArray', CallArray);
  Run('CallArrayBreak', CallArrayBreak);
  Run('CallArrayDeclaredBreak', CallArrayDeclaredBreak);
  Run('GlobalArray', GlobalArray);
  Run('FieldArray', FieldArray);
  Run('Pairs', Pairs);
  Run('PairsBreak', PairsBreak);
  Run('EmptyArray', EmptyArray);
  Run('NestedLoops', NestedLoops);
  Run('LoopInBlock', LoopInBlock);
  Run('InCase', CallInCase);
  Run('InWhile', InWhile);
  Run('InRepeat', InRepeat);
  Run('ClassEnum', ClassEnum);
  Run('ClassEnumDeclared', ClassEnumDeclared);
  Run('ClassEnumBreak', ClassEnumBreak);
  Run('ClassEnumRaise', ClassEnumRaise);
  Run('ClassEnumExit', CallClassEnumExit);
  Run('RecordEnum', RecordEnum);
  Run('RecordEnumExit', CallRecordEnumExit);
  Run('InterfaceEnum', InterfaceEnum);
  Run('InterfaceEnumExit', CallInterfaceEnumExit);
  Run('ExitLocal', CallExitLocal);
  Run('RaiseLocal', CallRaiseLocal);
  Run('RaiseInTry', RaiseInTry);
  Run('ExitInline', CallExitInline);
  Run('ExitNested', CallExitNested);
  Run('ExitDeclared', CallExitDeclared);
  Run('ExitStatic', CallExitStatic);
  Run('ExitManaged', CallExitManaged);
  Run('ExitDiscarded', CallExitDiscarded);
  Run('ExitKeptResult', CallExitKeptResult);
  Run('ExitInBlock', CallExitInBlock);
  Writeln('main');
  for var E in MakeArr('P0', 'P1') do Writeln('  each');
  Writeln('main after for');
end.

(* Output:
LocalArray
  each
  each
  after for
  release E0
  release E1
  nil
DeclaredVariable
  each
  each
  after for
  release E0
  nil
  release E1
LocalArrayBreak
  first
  after for
  release E0
  release E1
  nil
ArrayReplaced
  each
  each
  after for
  release E0
  release E1
  replaced
  release N0
  nil
ArrayClearedInLoop
  each TRUE
  cleared
  each TRUE
  cleared
  release E0
  release E1
  after for
StaticArray
  each
  each
  after for
  release E0
  release E1
  nil
StaticCall
  each
  each
  after for
  release S0
  release S1
CallArray
  each
  each
  release M0
  release M1
  after for
CallArrayBreak
  first
  release M1
  release M0
  after for
CallArrayDeclaredBreak
  first
  release M1
  after for
  release M0
GlobalArray
  each
  each
  after for
  release G0
  release G1
  nil
FieldArray
  each
  each
  after for
  nil
  release F0
  release F1
Pairs
  each
  each
  after for
  release A2
  release A1
  release B2
  release B1
  nil
PairsBreak
  first
  release B2
  release B1
  release A2
  release A1
  after for
EmptyArray
  after for
NestedLoops
  inner
  inner
  release B0
  release B1
  after inner
  inner
  inner
  release B0
  release B1
  after inner
  release A0
  release A1
  after outer
LoopInBlock
  each
  each
  release X0
  release X1
  after for
  release K
  release L
  after block
  finalize M
InCase
  each
  each
  release C0
  release C1
  after case
InWhile
  each
  each
  release X1
  release Y1
  after for
  each
  each
  release X2
  release Y2
  after for
  after while
InRepeat
  release X1
  release Y1
  after for
  release Y2
  release X2
  after for
  after repeat
ClassEnum
  each
  release N0
  each
  enumerator freed
  release N1
  after for
ClassEnumDeclared
  each
  release N0
  each
  enumerator freed
  after for
  release N1
ClassEnumBreak
  first
  enumerator freed
  release N0
  after for
ClassEnumRaise
  first
  enumerator freed
  release N0
  caught
  after try
ClassEnumExit
  first
  enumerator freed
  release N0
  finally
  after
RecordEnum
  each
  release R0
  each
  release R1
  after for
RecordEnumExit
  first
  release R0
  release L
  after
InterfaceEnum
  each
  release I0
  each
  enumerator released
  release I1
  after for
InterfaceEnumExit
  first
  enumerator released
  release I0
  finally
  release L
  after
ExitLocal
  first
  release X0
  release X1
  release L
  after
RaiseLocal
  first
  release X0
  release X1
  release L
  caught
RaiseInTry
  first
  caught
  after try
  release X0
  release X1
ExitInline
  first
  release L
  release X0
  release X1
  after
ExitNested
  inner
  release B0
  release B1
  release A0
  release A1
  after
ExitDeclared
  first
  release X1
  release K
  release X0
  release L
  after
ExitStatic
  first
  cleared
  release S0
  release S1
  after
ExitManaged
  first
  finalize M
  release X0
  release X1
  release L
  after
ExitDiscarded
  first
  release D
  release X0
  release X1
  release L
  after
ExitKeptResult
  k
  first
  release J
  release K
  release X0
  release X1
  release L
  after
ExitInBlock
  first
  release B
  release A
  release X0
  release X1
  after
main
  each
  each
  release P0
  release P1
main after for
*)
