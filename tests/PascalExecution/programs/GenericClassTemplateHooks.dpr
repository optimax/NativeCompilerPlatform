program GenericClassTemplateHooks;
{ Generic classes lowered once as HNIR templates, step 5: fields of values needing hooks (custom managed records,
  static arrays of managed records, COM and Native Pascal interfaces, Variants, records holding managed records,
  interfaces or Variants), closed fields of those kinds beside T, [Weak] and [Unsafe] fields (including derived
  generic classes and property accessors), constructor exceptions mid-initialization (both a field's Initialize
  raising and a constructor body raising after setting fields and [Weak] references), and template methods'
  value/const/var/out parameters, locals and Result at those kinds, plus System.Generics.Collections instantiated
  with managed records, interfaces and Variants (TO-DO-PAS "Native Pascal: Generic Classes as Templates, Step 5:
  Values Needing Hooks"). Written for these checks; dcc64 37.0's output at -O0 and -O2. }
{$APPTYPE CONSOLE}
uses
  System.SysUtils, System.Variants, System.Generics.Collections;

type
  ICom = interface(IUnknown)
    ['{7B4A21E0-8A12-4F50-9C1B-1E2F3A4B5C61}']
    function Tag: Integer; stdcall;
  end;

  INamed = interface
    ['{7B4A21E0-8A12-4F50-9C1B-1E2F3A4B5C62}']
    function Name: string;
  end;

  TComObj = class(TInterfacedObject, ICom)
  private
    FTag: Integer;
  public
    constructor Create(ATag: Integer);
    destructor Destroy; override;
    function Tag: Integer; stdcall;
  end;

  TNamedObj = class(TInterfacedObject, INamed)
  private
    FName: string;
  public
    constructor Create(const AName: string);
    destructor Destroy; override;
    function Name: string;
  end;

  TManaged = record
    Id: Integer;
    class operator Initialize(out Dest: TManaged);
    class operator Finalize(var Dest: TManaged);
    class operator Assign(var Dest: TManaged; const [Ref] Src: TManaged);
  end;

  TManagedNoAssign = record
    Id: Integer;
    class operator Initialize(out Dest: TManagedNoAssign);
    class operator Finalize(var Dest: TManagedNoAssign);
  end;

  TColItem = record
    Value: Integer;
    class operator Initialize(out Dest: TColItem);
    class operator Finalize(var Dest: TColItem);
    class operator Assign(var Dest: TColItem; const [Ref] Src: TColItem);
  end;

  TFailManaged = record
    Id: Integer;
    class operator Initialize(out Dest: TFailManaged);
    class operator Finalize(var Dest: TFailManaged);
  end;

  TManagedArr = array[0..1] of TManaged;

  TRecManagedIntf = record
    M: TManaged;
    Ref: INamed;
  end;

  TRecOneIntf = record
    Tag: Integer;
    Ref: INamed;
  end;

  TRecTwoIntf = record
    First: INamed;
    Second: INamed;
  end;

  TRecVar = record
    Tag: Integer;
    V: Variant;
  end;

  { Generic class with field F: T and methods taking value, var, out, local and Result of T (no const T on ctor/virtuals,
    so Native Pascal interfaces also go through the template). }
  THolder<T> = class
  private
    FItem: T;
  public
    constructor Create;
    destructor Destroy; override;
    function GetItem: T; virtual;
    procedure SetItem(AItem: T); virtual;
    procedure SwapWith(var Other: T);
    procedure FetchOut(out Dest: T);
    function RoundTrip(AItem: T): T;
    procedure ClearItem;
    property Item: T read FItem write FItem;
  end;

  { Generic class with const T parameter on constructor and virtual method (COM interface, managed record, Variant,
    static array of managed records, single-interface record go through template; Native Pascal interface falls back). }
  TConstHolder<T> = class
  private
    FVal: T;
  public
    constructor Create(const AVal: T);
    function ReadVal: T; virtual;
    procedure WriteVal(const AVal: T); virtual;
    function EchoConst(const AVal: T): T;
  end;

  { Generic class holding only F: T with parameterless Create, so TRecTwoIntf (ReleasedInOtherOrder) is also a template class. }
  TShell<T> = class
  public
    Data: T;
    constructor Create;
    destructor Destroy; override;
  end;

  { Generic class with closed hooked fields alongside T, plus a derived generic class. }
  TMixedBase<T> = class
  public
    FM1: TManaged;
    FVal: T;
    FRef: INamed;
    FVar: Variant;
    FArr: TManagedArr;
    FTwo: TRecTwoIntf;
    constructor Create;
    destructor Destroy; override;
  end;

  TMixedSub<T> = class(TMixedBase<T>)
  public
    FSubM: TManaged;
    FSubVal: T;
    constructor Create(DoRaise: Boolean);
    destructor Destroy; override;
  end;

  { Generic class whose second managed field raises during allocation's field initialization. }
  TInitFail<T> = class
  public
    First: T;
    Boom: TFailManaged;
    constructor Create;
    destructor Destroy; override;
  end;

  { Generic class with [Weak] and [Unsafe] fields, property backed by [Weak], and derived generic class with its own [Weak]. }
  TWeakBase<T> = class
  private
    [Weak] FWeak: INamed;
    [Unsafe] FUnsafe: INamed;
    FVal: T;
  public
    constructor Create(const ATarget: INamed; const AVal: T; DoRaise: Boolean);
    destructor Destroy; override;
    function WeakName: string;
    function UnsafeName: string;
    procedure ClearWeak;
    property WeakRef: INamed read FWeak write FWeak;
    property Val: T read FVal write FVal;
  end;

  TWeakSub<T> = class(TWeakBase<T>)
  private
    [Weak] FExtra: INamed;
  public
    constructor Create(const AFirst, ASecond: INamed; const AVal: T; DoRaise: Boolean);
    destructor Destroy; override;
    function ExtraName: string;
  end;

  { [Weak] on a type parameter T: IInterface (falls back cleanly to frontend specialization). }
  TWeakParam<T: IInterface> = class
  public
    [Weak] F: T;
  end;

var
  NextId: Integer;
  ColLive: Integer;
  FailOnCount: Integer;
  FailSeen: Integer;

constructor TComObj.Create(ATag: Integer);
begin
  inherited Create;
  FTag := ATag;
  WriteLn('com+ ', FTag);
end;

destructor TComObj.Destroy;
begin
  WriteLn('com- ', FTag);
  inherited;
end;

function TComObj.Tag: Integer; stdcall;
begin
  Result := FTag;
end;

constructor TNamedObj.Create(const AName: string);
begin
  inherited Create;
  FName := AName;
  WriteLn('obj+ ', FName);
end;

destructor TNamedObj.Destroy;
begin
  WriteLn('obj- ', FName);
  inherited;
end;

function TNamedObj.Name: string;
begin
  Result := FName;
end;

class operator TManaged.Initialize(out Dest: TManaged);
begin
  Inc(NextId);
  Dest.Id := NextId;
  WriteLn('m.init ', Dest.Id);
end;

class operator TManaged.Finalize(var Dest: TManaged);
begin
  WriteLn('m.fin ', Dest.Id);
end;

class operator TManaged.Assign(var Dest: TManaged; const [Ref] Src: TManaged);
begin
  WriteLn('m.assign ', Dest.Id, '<-', Src.Id);
  Dest.Id := Src.Id * 10 + (Dest.Id mod 10);
end;

class operator TManagedNoAssign.Initialize(out Dest: TManagedNoAssign);
begin
  Inc(NextId);
  Dest.Id := NextId;
  WriteLn('na.init ', Dest.Id);
end;

class operator TManagedNoAssign.Finalize(var Dest: TManagedNoAssign);
begin
  WriteLn('na.fin ', Dest.Id);
end;

class operator TColItem.Initialize(out Dest: TColItem);
begin
  Inc(ColLive);
  Dest.Value := 0;
end;

class operator TColItem.Finalize(var Dest: TColItem);
begin
  Dec(ColLive);
end;

class operator TColItem.Assign(var Dest: TColItem; const [Ref] Src: TColItem);
begin
  Dest.Value := Src.Value + 100;
end;

class operator TFailManaged.Initialize(out Dest: TFailManaged);
begin
  Inc(FailSeen);
  Dest.Id := FailSeen;
  WriteLn('fail.init ', Dest.Id);
  if FailSeen = FailOnCount then
    raise Exception.Create('field-init-fail');
end;

class operator TFailManaged.Finalize(var Dest: TFailManaged);
begin
  WriteLn('fail.fin ', Dest.Id);
end;

constructor THolder<T>.Create;
begin
  inherited Create;
end;

destructor THolder<T>.Destroy;
begin
  WriteLn('holder.destroy ', ClassName);
  inherited;
end;

function THolder<T>.GetItem: T;
begin
  Result := FItem;
end;

procedure THolder<T>.SetItem(AItem: T);
begin
  FItem := AItem;
end;

procedure THolder<T>.SwapWith(var Other: T);
var
  Tmp: T;
begin
  Tmp := FItem;
  FItem := Other;
  Other := Tmp;
end;

procedure THolder<T>.FetchOut(out Dest: T);
begin
  Dest := FItem;
end;

function THolder<T>.RoundTrip(AItem: T): T;
var
  Local: T;
begin
  Local := AItem;
  Result := Local;
end;

procedure THolder<T>.ClearItem;
begin
  FItem := Default(T);
end;

constructor TConstHolder<T>.Create(const AVal: T);
begin
  inherited Create;
  FVal := AVal;
end;

function TConstHolder<T>.ReadVal: T;
begin
  Result := FVal;
end;

procedure TConstHolder<T>.WriteVal(const AVal: T);
begin
  FVal := AVal;
end;

function TConstHolder<T>.EchoConst(const AVal: T): T;
begin
  Result := AVal;
end;

constructor TShell<T>.Create;
begin
  inherited Create;
end;

destructor TShell<T>.Destroy;
begin
  WriteLn('shell.destroy ', ClassName);
  inherited;
end;

constructor TMixedBase<T>.Create;
begin
  inherited Create;
  WriteLn('mixed.base.create ', FM1.Id);
end;

destructor TMixedBase<T>.Destroy;
begin
  WriteLn('mixed.base.destroy ', FM1.Id);
  inherited;
end;

constructor TMixedSub<T>.Create(DoRaise: Boolean);
begin
  inherited Create;
  WriteLn('mixed.sub.create ', FSubM.Id);
  if DoRaise then
    raise Exception.Create('sub-ctor-fail');
end;

destructor TMixedSub<T>.Destroy;
begin
  WriteLn('mixed.sub.destroy ', FSubM.Id);
  inherited;
end;

constructor TInitFail<T>.Create;
begin
  inherited Create;
  WriteLn('initfail.create');
end;

destructor TInitFail<T>.Destroy;
begin
  WriteLn('initfail.destroy');
  inherited;
end;

constructor TWeakBase<T>.Create(const ATarget: INamed; const AVal: T; DoRaise: Boolean);
begin
  inherited Create;
  FWeak := ATarget;
  FUnsafe := ATarget;
  FVal := AVal;
  if DoRaise then
    raise Exception.Create('weak-ctor-fail');
end;

destructor TWeakBase<T>.Destroy;
begin
  WriteLn('weakbase.destroy nil=', FWeak = nil);
  inherited;
end;

function TWeakBase<T>.WeakName: string;
begin
  if FWeak = nil then Result := '<nil>'
  else Result := FWeak.Name;
end;

function TWeakBase<T>.UnsafeName: string;
begin
  if FUnsafe = nil then Result := '<nil>'
  else Result := FUnsafe.Name;
end;

procedure TWeakBase<T>.ClearWeak;
begin
  FWeak := nil;
end;

constructor TWeakSub<T>.Create(const AFirst, ASecond: INamed; const AVal: T; DoRaise: Boolean);
begin
  inherited Create(AFirst, AVal, False);
  FExtra := ASecond;
  if DoRaise then
    raise Exception.Create('weaksub-ctor-fail');
end;

destructor TWeakSub<T>.Destroy;
begin
  WriteLn('weaksub.destroy extra-nil=', FExtra = nil);
  inherited;
end;

function TWeakSub<T>.ExtraName: string;
begin
  if FExtra = nil then Result := '<nil>'
  else Result := FExtra.Name;
end;

procedure TestManagedHolder;
var
  H: THolder<TManaged>;
  HNA: THolder<TManagedNoAssign>;
  C: TConstHolder<TManaged>;
  M, OutM, RT: TManaged;
begin
  WriteLn('-- managed --');
  NextId := 0;
  H := THolder<TManaged>.Create;
  H.SetItem(M);
  H.SwapWith(M);
  H.FetchOut(OutM);
  RT := H.RoundTrip(OutM);
  WriteLn('ids ', H.Item.Id, ' ', M.Id, ' ', OutM.Id, ' ', RT.Id);
  H.Item := M;
  H.Free;

  HNA := THolder<TManagedNoAssign>.Create;
  WriteLn('na ', HNA.Item.Id);
  HNA.Free;

  C := TConstHolder<TManaged>.Create(M);
  OutM := C.EchoConst(M);
  C.WriteVal(OutM);
  WriteLn('const ', C.ReadVal.Id);
  C.Free;
end;

procedure TestInterfaces;
var
  HC: THolder<ICom>;
  CC: TConstHolder<ICom>;
  HN: THolder<INamed>;
  CN: TConstHolder<INamed>;
  C1, C2, CO: ICom;
  N1, N2, NO: INamed;
begin
  WriteLn('-- interfaces --');
  C1 := TComObj.Create(1);
  C2 := TComObj.Create(2);
  HC := THolder<ICom>.Create;
  HC.SetItem(C1);
  HC.SwapWith(C2);
  WriteLn('com ', HC.GetItem.Tag, ' ', C2.Tag);
  HC.FetchOut(CO);
  WriteLn('com.out ', CO.Tag);
  CO := nil;
  CC := TConstHolder<ICom>.Create(C1);
  WriteLn('com.const ', CC.ReadVal.Tag, ' ', CC.EchoConst(C2).Tag);
  C1 := nil;
  C2 := nil;
  CC.Free;
  HC.ClearItem;
  HC.Free;

  N1 := TNamedObj.Create('n1');
  N2 := TNamedObj.Create('n2');
  HN := THolder<INamed>.Create;
  HN.SetItem(N1);
  HN.SwapWith(N2);
  WriteLn('named ', HN.GetItem.Name, ' ', N2.Name);
  HN.FetchOut(NO);
  WriteLn('named.out ', NO.Name);
  NO := nil;
  CN := TConstHolder<INamed>.Create(N1);
  WriteLn('named.const ', CN.ReadVal.Name);
  N1 := nil;
  N2 := nil;
  CN.Free;
  HN.ClearItem;
  HN.Free;
end;

procedure TestVariants;
var
  H1, H2: THolder<Variant>;
  CV: TConstHolder<Variant>;
  V1, V2, VO: Variant;
begin
  WriteLn('-- variants --');
  V1 := INamed(TNamedObj.Create('v1'));
  V2 := INamed(TNamedObj.Create('v2'));
  H1 := THolder<Variant>.Create;
  H1.SetItem(V1);
  H2 := THolder<Variant>.Create;
  H2.SetItem(V2);
  H1.Item := H1.Item;
  H1.SwapWith(V2);
  H1.FetchOut(VO);
  H2.SetItem(H1.RoundTrip(VO));
  VO := Unassigned;
  V1 := Unassigned;
  V2 := Unassigned;
  CV := TConstHolder<Variant>.Create('hello');
  WriteLn('var.str ', string(CV.ReadVal), ' ', string(CV.EchoConst(99)));
  CV.Free;
  H1.ClearItem;
  H1.Free;
  H2.Free;
end;

procedure TestCompoundRecordsAndArrays;
var
  HA: THolder<TManagedArr>;
  HM: THolder<TRecManagedIntf>;
  HO: THolder<TRecOneIntf>;
  HV: THolder<TRecVar>;
  S2: TShell<TRecTwoIntf>;
  Arr: TManagedArr;
  RM, RM2: TRecManagedIntf;
  RO, RO2: TRecOneIntf;
  RV: TRecVar;
begin
  WriteLn('-- compound --');
  NextId := 100;
  HA := THolder<TManagedArr>.Create;
  HA.SetItem(Arr);
  WriteLn('arr ', HA.GetItem[0].Id, ' ', HA.GetItem[1].Id);
  HA.Free;

  RM.Ref := TNamedObj.Create('rm1');
  HM := THolder<TRecManagedIntf>.Create;
  HM.SetItem(RM);
  RM.Ref := nil;
  RM2 := HM.GetItem;
  WriteLn('rm ', RM2.Ref.Name);
  RM2.Ref := nil;
  HM.Free;

  RO.Tag := 7;
  RO.Ref := TNamedObj.Create('ro1');
  HO := THolder<TRecOneIntf>.Create;
  HO.SetItem(RO);
  RO.Ref := nil;
  HO.FetchOut(RO2);
  WriteLn('ro ', RO2.Tag, ' ', RO2.Ref.Name);
  RO2.Ref := nil;
  HO.ClearItem;
  HO.Free;

  RV.Tag := 8;
  RV.V := INamed(TNamedObj.Create('rv1'));
  HV := THolder<TRecVar>.Create;
  HV.SetItem(RV);
  RV.V := Unassigned;
  WriteLn('rv ', HV.GetItem.Tag);
  HV.Free;

  S2 := TShell<TRecTwoIntf>.Create;
  S2.Data.First := TNamedObj.Create('two-first');
  S2.Data.Second := TNamedObj.Create('two-second');
  S2.Free;
end;

procedure TestMixedAndExceptions;
var
  Sub: TMixedSub<TManaged>;
  Fail: TInitFail<TManaged>;
begin
  WriteLn('-- mixed --');
  NextId := 200;
  Sub := TMixedSub<TManaged>.Create(False);
  Sub.FRef := TNamedObj.Create('mix-ref');
  Sub.FVar := INamed(TNamedObj.Create('mix-var'));
  Sub.FTwo.First := TNamedObj.Create('mix-two-1');
  Sub.FTwo.Second := TNamedObj.Create('mix-two-2');
  Sub.Free;

  WriteLn('-- ctor-raise --');
  NextId := 300;
  try
    Sub := TMixedSub<TManaged>.Create(True);
    Sub.Free;
  except
    on E: Exception do WriteLn('caught ', E.Message);
  end;

  WriteLn('-- field-init-raise --');
  NextId := 400;
  FailSeen := 0;
  FailOnCount := 1;
  try
    Fail := TInitFail<TManaged>.Create;
    Fail.Free;
  except
    on E: Exception do WriteLn('caught ', E.Message);
  end;
end;

procedure TestWeakFields;
var
  T1, T2, T3: INamed;
  W: TWeakBase<TManaged>;
  WS: TWeakSub<Integer>;
  WP: TWeakParam<INamed>;
  M: TManaged;
begin
  WriteLn('-- weak --');
  NextId := 500;
  T1 := TNamedObj.Create('w1');
  T2 := TNamedObj.Create('w2');
  W := TWeakBase<TManaged>.Create(T1, M, False);
  WriteLn('weak1 ', W.WeakName, ' ', W.UnsafeName, ' ', W.WeakRef.Name);
  W.WeakRef := T2;
  WriteLn('weak2 ', W.WeakName);
  T2 := nil;
  WriteLn('after t2 nil ', W.WeakName);
  W.WeakRef := T1;
  W.ClearWeak;
  WriteLn('after clear ', W.WeakName);
  W.WeakRef := T1;
  W.Free;
  T1 := nil;

  T1 := TNamedObj.Create('ws1');
  T2 := TNamedObj.Create('ws2');
  WS := TWeakSub<Integer>.Create(T1, T2, 5, False);
  WriteLn('sub ', WS.WeakName, ' ', WS.ExtraName, ' ', WS.Val);
  T2 := nil;
  WriteLn('sub after t2 ', WS.WeakName, ' ', WS.ExtraName);
  WS.Free;
  T1 := nil;

  T1 := TNamedObj.Create('wr1');
  T2 := TNamedObj.Create('wr2');
  try
    WS := TWeakSub<Integer>.Create(T1, T2, 6, True);
    WS.Free;
  except
    on E: Exception do WriteLn('caught ', E.Message);
  end;
  T1 := nil;
  T2 := nil;

  T3 := TNamedObj.Create('wp1');
  WP := TWeakParam<INamed>.Create;
  WP.F := T3;
  WriteLn('wp ', WP.F.Name);
  T3 := nil;
  WriteLn('wp nil=', WP.F = nil);
  WP.Free;
end;

procedure RunCollections;
var
  LM: TList<TColItem>;
  LN: TList<INamed>;
  LV: TList<Variant>;
  DM: TDictionary<string, TColItem>;
  Item, Got: TColItem;
  N: INamed;
  V: Variant;
begin
  Item.Value := 7;
  LM := TList<TColItem>.Create;
  LM.Add(Item);
  Got := LM[0];
  WriteLn('lm ', LM.Count, ' ', Got.Value > 100);
  LM.Free;

  N := TNamedObj.Create('col-n1');
  LN := TList<INamed>.Create;
  LN.Add(N);
  N := nil;
  N := LN[0];
  WriteLn('ln ', LN.Count, ' ', N.Name);
  N := nil;
  LN.Free;

  V := INamed(TNamedObj.Create('col-v1'));
  LV := TList<Variant>.Create;
  LV.Add(V);
  V := Unassigned;
  WriteLn('lv ', LV.Count);
  LV.Free;

  DM := TDictionary<string, TColItem>.Create;
  DM.Add('k', Item);
  Got := DM['k'];
  WriteLn('dm ', DM.Count, ' ', Got.Value > 100);
  DM.Free;
end;

procedure TestCollections;
begin
  WriteLn('-- collections --');
  ColLive := 0;
  RunCollections;
  WriteLn('col.live ', ColLive);
end;

begin
  try
    TestManagedHolder;
    TestInterfaces;
    TestVariants;
    TestCompoundRecordsAndArrays;
    TestMixedAndExceptions;
    TestWeakFields;
    TestCollections;
  except
    on E: Exception do WriteLn('UNHANDLED ', E.ClassName, ': ', E.Message);
  end;
end.

(* Output:
m.init 1
m.init 2
m.init 3
-- managed --
m.init 1
m.init 2
m.assign 2<-1
m.assign 1<-12
m.fin 12
m.init 3
m.assign 3<-121
m.assign 121<-1
m.assign 1<-1213
m.fin 1213
m.fin 2
m.init 4
m.assign 4<-11
m.init 5
m.assign 5<-114
m.init 6
m.assign 6<-1145
m.assign 3<-11456
m.fin 11456
m.fin 1145
ids 11 12131 114 114563
m.assign 11<-12131
holder.destroy THolder<GenericClassTemplateHooks.TManaged>
m.fin 121311
na.init 7
na 7
holder.destroy THolder<GenericClassTemplateHooks.TManagedNoAssign>
na.fin 7
m.init 8
m.assign 8<-12131
m.assign 114<-12131
m.assign 121318<-121314
m.init 9
const m.assign 9<-1213148
12131489
m.fin 12131489
m.fin 1213148
m.fin 114563
m.fin 121314
m.fin 12131
-- interfaces --
com+ 1
com+ 2
com 2 1
com.out 2
com.const 1 1
holder.destroy THolder<GenericClassTemplateHooks.ICom>
obj+ n1
obj+ n2
named n2 n1
named.out n2
named.const n1
holder.destroy THolder<GenericClassTemplateHooks.INamed>
obj- n1
obj- n2
com- 1
com- 2
-- variants --
obj+ v1
obj+ v2
obj- v1
var.str hello 99
holder.destroy THolder<System.Variant>
holder.destroy THolder<System.Variant>
obj- v2
m.init 10
m.init 11
m.init 12
m.init 13
-- compound --
m.init 101
m.init 102
m.init 103
m.init 104
m.assign 103<-10
m.assign 104<-11
m.assign 101<-103
m.assign 102<-114
m.fin 103
m.fin 114
m.init 105
m.init 106
m.init 107
m.init 108
arr m.assign 105<-1031
m.assign 106<-1142
10315 m.assign 107<-1031
m.assign 108<-1142
11428
m.fin 10317
m.fin 11428
m.fin 10315
m.fin 11426
holder.destroy THolder<GenericClassTemplateHooks.TManagedArr>
m.fin 1031
m.fin 1142
obj+ rm1
m.init 109
m.init 110
m.assign 110<-12
m.assign 109<-120
m.fin 120
m.assign 13<-1209
rm rm1
holder.destroy THolder<GenericClassTemplateHooks.TRecManagedIntf>
obj- rm1
m.fin 1209
obj+ ro1
ro 7 ro1
obj- ro1
holder.destroy THolder<GenericClassTemplateHooks.TRecOneIntf>
obj+ rv1
rv 8
holder.destroy THolder<GenericClassTemplateHooks.TRecVar>
obj+ two-first
obj+ two-second
shell.destroy TShell<GenericClassTemplateHooks.TRecTwoIntf>
obj- two-second
obj- two-first
m.fin 12093
m.fin 12
m.fin 10
m.fin 11
obj- rv1
-- mixed --
m.init 201
m.init 202
m.init 203
m.init 204
m.init 205
m.init 206
mixed.base.create 201
mixed.sub.create 205
obj+ mix-ref
obj+ mix-var
obj+ mix-two-1
obj+ mix-two-2
mixed.sub.destroy 205
mixed.base.destroy 201
m.fin 206
m.fin 205
obj- mix-two-2
obj- mix-two-1
m.fin 203
m.fin 204
obj- mix-var
obj- mix-ref
m.fin 202
m.fin 201
-- ctor-raise --
m.init 301
m.init 302
m.init 303
m.init 304
m.init 305
m.init 306
mixed.base.create 301
mixed.sub.create 305
mixed.sub.destroy 305
mixed.base.destroy 301
m.fin 306
m.fin 305
m.fin 303
m.fin 304
m.fin 302
m.fin 301
caught sub-ctor-fail
-- field-init-raise --
m.init 401
fail.init 1
m.fin 401
caught field-init-fail
m.init 402
-- weak --
obj+ w1
obj+ w2
m.init 501
m.assign 501<-402
weak1 w1 w1 w1
weak2 w2
obj- w2
after t2 nil <nil>
after clear <nil>
weakbase.destroy nil=FALSE
m.fin 4021
obj- w1
obj+ ws1
obj+ ws2
sub ws1 ws2 5
obj- ws2
sub after t2 ws1 <nil>
weaksub.destroy extra-nil=TRUE
weakbase.destroy nil=FALSE
obj- ws1
obj+ wr1
obj+ wr2
weaksub.destroy extra-nil=FALSE
weakbase.destroy nil=FALSE
caught weaksub-ctor-fail
obj- wr1
obj- wr2
obj+ wp1
wp wp1
obj- wp1
wp nil=TRUE
m.fin 402
-- collections --
lm 1 TRUE
obj+ col-n1
ln 1 col-n1
obj- col-n1
obj+ col-v1
lv 1
obj- col-v1
dm 1 TRUE
col.live 0
*)
