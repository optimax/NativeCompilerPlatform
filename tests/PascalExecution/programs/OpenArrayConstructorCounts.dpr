program OpenArrayConstructorCounts;
{ Value and const open array constructors of interfaces, COM interfaces, other counted types and custom managed records,
  per the user's approved answer (b) to TO-DO-PAS "Native Pascal: An Object Given as an Interface in an Open Array
  Constructor Counted as dcc64's" (Documents/architecture/uncounted-reference-store-v1-draft.md): value open array
  constructors match dcc64 37.0 (elements stored uncounted into raw storage so a new object's count is 1 and A[0] := nil
  destroys it immediately; call results and variables are count 2; custom managed records pass bits); const open array
  constructors stay counted / finalized by the caller so nothing leaks (count 1 vs dcc64's leaking 0, and
  Initialize/Assign/Finalize for custom managed records). }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  IThing = interface
    ['{11111111-2222-3333-4444-555555555555}']
    function Name: string;
    function Count: Integer;
  end;

  ISubThing = interface(IThing)
    ['{11111111-2222-3333-4444-555555555556}']
    function Tag: Integer;
  end;

  IOtherThing = interface
    ['{11111111-2222-3333-4444-555555555557}']
    function OtherName: string;
    function Count: Integer;
  end;

  TThing = class(TInterfacedObject, IThing, ISubThing, IOtherThing)
    FName: string;
    constructor Create(const AName: string);
    destructor Destroy; override;
    function Name: string;
    function OtherName: string;
    function Tag: Integer;
    function Count: Integer;
  end;

  IComBase = interface(IInterface)
    ['{A1111111-2222-3333-4444-555555555551}']
    function Name: PWideChar; stdcall;
    function Count: Integer; stdcall;
  end;

  IComSub = interface(IComBase)
    ['{A1111111-2222-3333-4444-555555555552}']
    function Extra: Integer; stdcall;
  end;

  IComOther = interface(IInterface)
    ['{A1111111-2222-3333-4444-555555555553}']
    function OtherName: PWideChar; stdcall;
    function Count: Integer; stdcall;
  end;

  TComThing = class(TInterfacedObject, IComBase, IComSub, IComOther)
    FName: string;
    constructor Create(const AName: string);
    destructor Destroy; override;
    function Name: PWideChar; stdcall;
    function OtherName: PWideChar; stdcall;
    function Extra: Integer; stdcall;
    function Count: Integer; stdcall;
  end;

  THolder = record
    F: IThing;
  end;

  TStrRec = record
    S: string;
  end;

  TBox = class
    F: IThing;
  end;

  TManaged = record
    Id: Integer;
    class operator Initialize(out Dest: TManaged);
    class operator Finalize(var Dest: TManaged);
    class operator Assign(var Dest: TManaged; const [ref] Src: TManaged);
  end;

  TIntArr = TArray<Integer>;
  TProc = reference to procedure;

  THelper = class
    class procedure TakeGen<T>(A: array of T);
  end;

var
  GI: IThing;
  MSerial: Integer;
  MLog: string;

procedure MNote(const S: string);
begin
  if MLog <> '' then MLog := MLog + ' ';
  MLog := MLog + S;
end;

procedure MShow(const Title: string);
begin
  WriteLn(Title, ': ', MLog);
  MLog := '';
end;

class operator TManaged.Initialize(out Dest: TManaged);
begin
  Inc(MSerial);
  Dest.Id := MSerial;
  MNote('I' + IntToStr(Dest.Id));
end;

class operator TManaged.Finalize(var Dest: TManaged);
begin
  MNote('F' + IntToStr(Dest.Id));
end;

class operator TManaged.Assign(var Dest: TManaged; const [ref] Src: TManaged);
begin
  MNote('A' + IntToStr(Dest.Id) + '=' + IntToStr(Src.Id));
end;

constructor TThing.Create(const AName: string);
begin
  inherited Create;
  FName := AName;
end;

destructor TThing.Destroy;
begin
  WriteLn('  destroy ', FName);
  inherited;
end;

function TThing.Name: string; begin Result := FName; end;
function TThing.OtherName: string; begin Result := FName; end;
function TThing.Tag: Integer; begin Result := 7; end;
function TThing.Count: Integer; begin Result := RefCount; end;

constructor TComThing.Create(const AName: string);
begin
  inherited Create;
  FName := AName;
end;

destructor TComThing.Destroy;
begin
  WriteLn('  destroy ', FName);
  inherited;
end;

function TComThing.Name: PWideChar; stdcall; begin Result := PWideChar(FName); end;
function TComThing.OtherName: PWideChar; stdcall; begin Result := PWideChar(FName); end;
function TComThing.Extra: Integer; stdcall; begin Result := 42; end;
function TComThing.Count: Integer; stdcall; begin Result := RefCount; end;

function MakeThing(const S: string): IThing;
begin
  Result := TThing.Create(S);
end;

function MakeObj(const S: string): TThing;
begin
  Result := TThing.Create(S);
end;

function MakeCom(const S: string): IComBase;
begin
  Result := TComThing.Create(S);
end;

function MakeHolder(const S: string): THolder;
begin
  Result.F := TThing.Create(S);
end;

function MakeStr(const S: string): string;
begin
  Result := S + '!';
end;

function MakeStrRec(const S: string): TStrRec;
begin
  Result.S := S + '!';
end;

function MakeManaged: TManaged;
begin
  MNote('Make(' + IntToStr(Result.Id) + ')');
end;

function RaisingThing: IThing;
begin
  raise Exception.Create('boom');
end;

class procedure THelper.TakeGen<T>(A: array of T);
begin
  WriteLn('  gen len=', Length(A));
  A[0] := Default(T);
  WriteLn('  gen after clear');
end;

procedure TakeValue(A: array of IThing);
var
  I: Integer;
begin
  for I := 0 to High(A) do
    if A[I] = nil then
      WriteLn('  A[', I, ']=nil')
    else
      WriteLn('  A[', I, ']=', A[I].Name, ' rc=', A[I].Count);
  if Length(A) > 0 then
  begin
    A[0] := nil;
    WriteLn('  after clear A[0]');
  end;
end;

procedure TakeOtherValue(A: array of IOtherThing);
begin
  WriteLn('  O[0]=', A[0].OtherName, ' rc=', A[0].Count);
  A[0] := nil;
  WriteLn('  after clear O[0]');
end;

procedure TakeNested(A: array of IThing);
  procedure Inner;
  begin
    WriteLn('  nested A[0]=', A[0].Name, ' rc=', A[0].Count);
    A[0] := nil;
    WriteLn('  nested after clear');
  end;
begin
  Inner;
end;

procedure TakeConst(const A: array of IThing);
var
  I: Integer;
begin
  for I := 0 to High(A) do
    WriteLn('  C[', I, ']=', A[I].Name, ' rc=', A[I].Count);
end;

procedure TakeComValue(A: array of IComBase);
var
  I: Integer;
begin
  for I := 0 to High(A) do
    if A[I] = nil then
      WriteLn('  A[', I, ']=nil')
    else
      WriteLn('  A[', I, ']=', string(A[I].Name), ' rc=', A[I].Count);
  if Length(A) > 0 then
  begin
    A[0] := nil;
    WriteLn('  after clear A[0]');
  end;
end;

procedure TakeComOtherValue(A: array of IComOther);
begin
  WriteLn('  O[0]=', string(A[0].OtherName), ' rc=', A[0].Count);
  A[0] := nil;
  WriteLn('  after clear O[0]');
end;

procedure TakeComConst(const A: array of IComBase);
begin
  WriteLn('  CC[0]=', string(A[0].Name), ' rc=', A[0].Count);
end;

procedure TakeUnknownValue(A: array of IInterface);
var
  C: IComBase;
begin
  C := A[0] as IComBase;
  WriteLn('  U[0]=', string(C.Name), ' rc=', C.Count);
  C := nil;
  A[0] := nil;
  WriteLn('  after clear U[0]');
end;

procedure TakeRecValue(A: array of THolder);
begin
  WriteLn('  R[0]=', A[0].F.Name, ' rc=', A[0].F.Count);
  A[0].F := nil;
  WriteLn('  after clear R[0]');
end;

procedure TakeStrs(A: array of string);
var
  I: Integer;
begin
  WriteLn('  S[0]=', A[0], ' rc=', StringRefCount(A[0]));
  for I := 1 to High(A) do
    WriteLn('  S[', I, ']=', A[I]);
end;

procedure TakeStrRecs(A: array of TStrRec);
begin
  WriteLn('  SR[0]=', A[0].S, ' rc=', StringRefCount(A[0].S));
end;

procedure TakeIntArrs(A: array of TIntArr);
var
  I: Integer;
begin
  for I := 0 to High(A) do
    WriteLn('  DA[', I, '] len=', Length(A[I]), ' last=', A[I][High(A[I])]);
end;

procedure TakeProcs(A: array of TProc);
var
  I: Integer;
begin
  for I := 0 to High(A) do
    A[I]();
end;

procedure TakeVars(A: array of Variant);
var
  I: IThing;
begin
  I := IUnknown(A[0]) as IThing;
  WriteLn('  V[0]=', I.Name, ' rc=', I.Count);
  I := nil;
  A[0] := 0;
  WriteLn('  after clear V[0]');
end;

procedure TakeManagedValue(A: array of TManaged);
begin
  MNote('InVal(' + IntToStr(A[0].Id) + ',' + IntToStr(A[1].Id) + ')');
end;

procedure TakeManagedConst(const A: array of TManaged);
begin
  MNote('InConst(' + IntToStr(A[0].Id) + ')');
end;

procedure TestInterfaces;
var
  I: IThing;
  Sub: ISubThing;
  Obj: TThing;
  Box: TBox;
  Arr: array[0..0] of IThing;
  [Weak] W: IThing;
  [Unsafe] U: IThing;
  BTrue, BFalse: Boolean;
  procedure LocalTake(A: array of IThing);
  begin
    WriteLn('  local A[0]=', A[0].Name, ' rc=', A[0].Count);
    A[0] := nil;
    WriteLn('  local after clear');
  end;
begin
  BTrue := True;
  BFalse := False;
  WriteLn('-- value native interfaces');
  TakeValue([TThing.Create('a')]);
  TakeValue([MakeThing('e')]);
  TakeValue([MakeObj('mo')]);
  I := TThing.Create('loc');
  TakeValue([I]);
  WriteLn('  after loc rc=', I.Count);
  I := nil;
  GI := TThing.Create('glob');
  TakeValue([GI]);
  WriteLn('  after glob rc=', GI.Count);
  GI := nil;
  Box := TBox.Create;
  Box.F := TThing.Create('fld');
  TakeValue([Box.F]);
  WriteLn('  after fld rc=', Box.F.Count);
  Box.Free;
  Arr[0] := TThing.Create('arr');
  TakeValue([Arr[0]]);
  WriteLn('  after arr rc=', Arr[0].Count);
  Arr[0] := nil;
  Sub := TThing.Create('sub');
  TakeValue([Sub]);
  WriteLn('  after sub rc=', Sub.Count);
  Sub := nil;
  Obj := TThing.Create('obj');
  I := Obj;
  TakeValue([Obj]);
  WriteLn('  after obj rc=', I.Count);
  I := nil;
  I := TThing.Create('as1');
  TakeOtherValue([I as IOtherThing]);
  WriteLn('  after as1 rc=', I.Count);
  I := nil;
  TakeOtherValue([TThing.Create('as2') as IOtherThing]);
  I := TThing.Create('mixI');
  TakeValue([TThing.Create('mixNew'), MakeThing('mixCall'), I, nil]);
  WriteLn('  after mixI rc=', I.Count);
  I := nil;
  WriteLn('-- conditionals');
  TakeValue([if BTrue then TThing.Create('c1') else TThing.Create('c2')]);
  TakeValue([if BTrue then IThing(TThing.Create('c3')) else MakeThing('c4')]);
  TakeValue([if BFalse then IThing(TThing.Create('c5')) else MakeThing('c6')]);
  WriteLn('-- weak and unsafe');
  I := TThing.Create('wu');
  W := I;
  U := I;
  TakeValue([W, U]);
  WriteLn('  after wu rc=', I.Count);
  W := nil;
  U := nil;
  I := nil;
  WriteLn('-- exception in later element');
  try
    TakeValue([MakeThing('excOk'), RaisingThing]);
  except
    on E: Exception do WriteLn('  caught ', E.Message);
  end;
  WriteLn('-- single value');
  TakeValue(MakeThing('single'));
  WriteLn('-- nested and local and generic');
  TakeNested([TThing.Create('nest')]);
  LocalTake([TThing.Create('locProc')]);
  THelper.TakeGen<IThing>([TThing.Create('gen')]);
end;

procedure TestCom;
var
  C: IComBase;
  Sub: IComSub;
begin
  WriteLn('-- value com interfaces');
  TakeComValue([TComThing.Create('ca')]);
  TakeComValue([MakeCom('ce')]);
  C := TComThing.Create('cloc');
  TakeComValue([C]);
  WriteLn('  after cloc rc=', C.Count);
  C := nil;
  Sub := TComThing.Create('csub');
  TakeComValue([Sub]);
  WriteLn('  after csub rc=', Sub.Count);
  Sub := nil;
  C := TComThing.Create('cas1');
  TakeComOtherValue([C as IComOther]);
  WriteLn('  after cas1 rc=', C.Count);
  C := nil;
  TakeComOtherValue([TComThing.Create('cas2') as IComOther]);
  WriteLn('-- com to IInterface');
  TakeUnknownValue([TComThing.Create('u1')]);
  TakeUnknownValue([IComBase(TComThing.Create('u2'))]);
  TakeUnknownValue([MakeCom('u3')]);
  C := TComThing.Create('u4');
  TakeUnknownValue([C]);
  WriteLn('  after u4 rc=', C.Count);
  C := nil;
end;

procedure TestOtherCounted;
var
  H: THolder;
  S: string;
  SR: TStrRec;
  D: TIntArr;
  V: Variant;
  I: IThing;
begin
  WriteLn('-- other counted value open arrays');
  H.F := TThing.Create('recF');
  TakeRecValue([H]);
  WriteLn('  after recF rc=', H.F.Count);
  H.F := nil;
  TakeRecValue([MakeHolder('recCall')]);
  S := 'hi';
  UniqueString(S);
  TakeStrs([S, S + '2', MakeStr('m'), 'lit']);
  WriteLn('  after str rc=', StringRefCount(S));
  SR.S := 'rec';
  UniqueString(SR.S);
  TakeStrRecs([SR]);
  TakeStrRecs([MakeStrRec('mr')]);
  D := [10, 20];
  TakeIntArrs([TIntArr.Create(1, 2), D, D + [30]]);
  TakeProcs([procedure begin WriteLn('  anon1') end, procedure begin WriteLn('  anon2') end]);
  I := TThing.Create('vi');
  V := I;
  TakeVars([V]);
  WriteLn('  after var rc=', I.Count);
  V := 0;
  I := nil;
end;

procedure TestManaged;
var
  R: TManaged;
begin
  MShow('managed local');
  TakeManagedValue([MakeManaged, R]);
  MShow('managed value list');
  TakeManagedConst([R]);
  MShow('managed const list');
end;

procedure TestConstNoLeak;
begin
  WriteLn('-- const open arrays no leak');
  TakeConst([TThing.Create('cb')]);
  WriteLn('  after cb');
  TakeComConst([TComThing.Create('ccb')]);
  WriteLn('  after ccb');
end;

begin
  TestInterfaces;
  WriteLn('-- after TestInterfaces');
  TestCom;
  WriteLn('-- after TestCom');
  TestOtherCounted;
  WriteLn('-- after TestOtherCounted');
  TestManaged;
  MShow('managed end');
  TestConstNoLeak;
  WriteLn('-- done');
end.

(* Output:
-- value native interfaces
  A[0]=a rc=1
  destroy a
  after clear A[0]
  A[0]=e rc=2
  after clear A[0]
  A[0]=mo rc=1
  destroy mo
  after clear A[0]
  A[0]=loc rc=2
  after clear A[0]
  after loc rc=1
  destroy loc
  A[0]=glob rc=2
  after clear A[0]
  after glob rc=1
  destroy glob
  A[0]=fld rc=2
  after clear A[0]
  after fld rc=1
  destroy fld
  A[0]=arr rc=2
  after clear A[0]
  after arr rc=1
  destroy arr
  A[0]=sub rc=2
  after clear A[0]
  after sub rc=1
  destroy sub
  A[0]=obj rc=2
  after clear A[0]
  after obj rc=1
  destroy obj
  O[0]=as1 rc=3
  after clear O[0]
  after as1 rc=2
  O[0]=as2 rc=2
  after clear O[0]
  A[0]=mixNew rc=1
  A[1]=mixCall rc=2
  A[2]=mixI rc=2
  A[3]=nil
  destroy mixNew
  after clear A[0]
  after mixI rc=1
  destroy mixI
-- conditionals
  A[0]=c1 rc=1
  destroy c1
  after clear A[0]
  A[0]=c3 rc=1
  destroy c3
  after clear A[0]
  A[0]=c6 rc=2
  after clear A[0]
-- weak and unsafe
  A[0]=wu rc=3
  A[1]=wu rc=3
  after clear A[0]
  after wu rc=1
  destroy wu
-- exception in later element
  caught boom
-- single value
  A[0]=single rc=2
  after clear A[0]
-- nested and local and generic
  nested A[0]=nest rc=1
  destroy nest
  nested after clear
  local A[0]=locProc rc=1
  destroy locProc
  local after clear
  gen len=1
  destroy gen
  gen after clear
  destroy single
  destroy excOk
  destroy c6
  destroy mixCall
  destroy as2
  destroy as1
  destroy e
-- after TestInterfaces
-- value com interfaces
  A[0]=ca rc=1
  destroy ca
  after clear A[0]
  A[0]=ce rc=2
  after clear A[0]
  A[0]=cloc rc=2
  after clear A[0]
  after cloc rc=1
  destroy cloc
  A[0]=csub rc=2
  after clear A[0]
  after csub rc=1
  destroy csub
  O[0]=cas1 rc=3
  after clear O[0]
  after cas1 rc=2
  O[0]=cas2 rc=2
  after clear O[0]
-- com to IInterface
  U[0]=u1 rc=2
  destroy u1
  after clear U[0]
  U[0]=u2 rc=2
  destroy u2
  after clear U[0]
  U[0]=u3 rc=3
  after clear U[0]
  U[0]=u4 rc=3
  after clear U[0]
  after u4 rc=1
  destroy u4
  destroy u3
  destroy cas2
  destroy cas1
  destroy ce
-- after TestCom
-- other counted value open arrays
  R[0]=recF rc=2
  after clear R[0]
  after recF rc=1
  destroy recF
  R[0]=recCall rc=2
  after clear R[0]
  S[0]=hi rc=2
  S[1]=hi2
  S[2]=m!
  S[3]=lit
  after str rc=1
  SR[0]=rec rc=2
  SR[0]=mr! rc=2
  DA[0] len=2 last=2
  DA[1] len=2 last=20
  DA[2] len=3 last=30
  anon1
  anon2
  V[0]=vi rc=5
  after clear V[0]
  after var rc=2
  destroy vi
  destroy recCall
-- after TestOtherCounted
managed local: I1
managed value list: I2 Make(2) I3 I4 A3=2 A4=1 InVal(3,4) F3 F4 F2
managed const list: I5 A5=1 InConst(5) F5
managed end: F1
-- const open arrays no leak
  C[0]=cb rc=1
  destroy cb
  after cb
  CC[0]=ccb rc=1
  destroy ccb
  after ccb
-- done
*)
