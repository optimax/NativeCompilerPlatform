program ComReferenceTables;

{ The questions the program asks of a COM reference, asked through the table it points to (TO-DO-PAS "Native Pascal: A COM
  Reference's Own Questions Asked Through Its Table"), as dcc64 37.0 asks them: Supports (with and without its out
  interface), QueryInterface called on it (in a with statement too), as to a COM interface (into a variable and as a
  value), to a Native Pascal interface and to IInterface, and its conversion to IInterface (stored, given to a const and
  to a value parameter), which counts it by the table's _AddRef and _Release, of references of each table of a class
  whose tables take different QueryInterface, _AddRef or _Release methods: method resolution clauses for one COM
  interface beside the class's own (TMine's IBar, and IBarEx, which derives from IBar, held by an IBar too; TCount's IBar
  and IBaz, which take another pair alone), an ancestor's table beside a descendant's own three (TChild's IFoo), a table's
  virtual methods overridden by a descendant (TVirtChild's IBar), a descendant of no interfaces of its own (TCountChild),
  and a descendant that lists a COM interface of its own first, so that its ancestor's first COM interface takes other
  routines than its own (TMineFirst's IFoo and IBaz); COM references compared. The classes of tables in another unit, a
  .nlib too. dcc64's output. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, ComReferenceTablesUnit;

type
  { Its own QueryInterface, which refuses IFoo, _AddRef and _Release for IBar, IBaz and IPas; TBase's IFoo takes
    TInterfacedObject's. }
  TChild = class(TBase, IBar, IBaz, IPas)
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    function Bar: Integer; stdcall;
    function Baz: Integer; stdcall;
    function Pas: Integer;
  end;

  { IBar's table takes the virtual BarQuery, BarAddRef and BarRelease, which TVirtChild overrides. }
  TVirt = class(TInterfacedObject, IFoo, IBar)
    function IBar.QueryInterface = BarQuery;
    function IBar._AddRef = BarAddRef;
    function IBar._Release = BarRelease;
    function BarQuery(const IID: TGUID; out Obj): HResult; virtual; stdcall;
    function BarAddRef: Integer; virtual; stdcall;
    function BarRelease: Integer; virtual; stdcall;
    function Foo: Integer; stdcall;
    function Bar: Integer; stdcall;
    destructor Destroy; override;
  end;

  { Its BarQuery refuses IBaz. }
  TVirtChild = class(TVirt, IBaz, IPas)
    function BarQuery(const IID: TGUID; out Obj): HResult; override; stdcall;
    function BarAddRef: Integer; override; stdcall;
    function BarRelease: Integer; override; stdcall;
    function Baz: Integer; stdcall;
    function Pas: Integer;
  end;

  TCountChild = class(TCount)
  end;

  { IQux, its first COM interface, takes its own QueryInterface, which refuses IBar; TMine's IFoo and IBaz take TMine's. }
  TMineFirst = class(TMine, IQux)
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function Qux: Integer; stdcall;
  end;

function TChild.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  Write(' [child query ', GuidName(IID));
  if IsEqualGUID(IID, IFoo) then
  begin
    Pointer(Obj) := nil;
    Result := E_NOINTERFACE;
  end
  else
    Result := inherited QueryInterface(IID, Obj);
  Write(' ', Result = 0, ']');
end;

function TChild._AddRef: Integer;
begin
  Result := inherited _AddRef;
  Write(' [child addref ', Result, ']');
end;

function TChild._Release: Integer;
begin
  Write(' [child release ', FRefCount - 1, ']');
  Result := inherited _Release;
end;

function TChild.Bar: Integer; begin Result := 2; end;
function TChild.Baz: Integer; begin Result := 3; end;
function TChild.Pas: Integer; begin Result := 4; end;

function TVirt.BarQuery(const IID: TGUID; out Obj): HResult;
begin
  Write(' [virt query ', GuidName(IID));
  Result := inherited QueryInterface(IID, Obj);
  Write(' ', Result = 0, ']');
end;

function TVirt.BarAddRef: Integer;
begin
  Result := inherited _AddRef;
  Write(' [virt addref ', Result, ']');
end;

function TVirt.BarRelease: Integer;
begin
  Write(' [virt release ', FRefCount - 1, ']');
  Result := inherited _Release;
end;

function TVirt.Foo: Integer; begin Result := 1; end;
function TVirt.Bar: Integer; begin Result := 2; end;

destructor TVirt.Destroy;
begin
  Write(' [', ClassName, ' destroyed]');
  inherited;
end;

function TVirtChild.BarQuery(const IID: TGUID; out Obj): HResult;
begin
  Write(' [virt child query ', GuidName(IID));
  if IsEqualGUID(IID, IBaz) then
  begin
    Pointer(Obj) := nil;
    Result := E_NOINTERFACE;
  end
  else
    Result := inherited BarQuery(IID, Obj);
  Write(' ', Result = 0, ']');
end;

function TVirtChild.BarAddRef: Integer;
begin
  Result := inherited BarAddRef;
  Write(' [virt child addref ', Result, ']');
end;

function TVirtChild.BarRelease: Integer;
begin
  Write(' [virt child release ', FRefCount - 1, ']');
  Result := inherited BarRelease;
end;

function TVirtChild.Baz: Integer; begin Result := 3; end;
function TVirtChild.Pas: Integer; begin Result := 4; end;

function TMineFirst.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  Write(' [first query ', GuidName(IID));
  if IsEqualGUID(IID, IBar) then
  begin
    Pointer(Obj) := nil;
    Result := E_NOINTERFACE;
  end
  else
    Result := inherited QueryInterface(IID, Obj);
  Write(' ', Result = 0, ']');
end;

function TMineFirst.Qux: Integer; begin Result := 6; end;

procedure TakeConst(const I: IInterface);
begin
  Write(' take const');
end;

procedure TakeValue(I: IInterface);
begin
  Write(' take value');
end;

{ An as of a COM reference as a value, its temporary released as the routine ends. }
procedure FooOfBar(const B: IBar);
begin
  try
    Write(' ', (B as IFoo).Foo);
  except
    on E: Exception do Write(' raises ', E.ClassName);
  end;
end;

procedure BarOfFoo(const F: IFoo);
begin
  try
    Write(' ', (F as IBar).Bar);
  except
    on E: Exception do Write(' raises ', E.ClassName);
  end;
end;

procedure FooOfBaz(const Z: IBaz);
begin
  try
    Write(' ', (Z as IFoo).Foo);
  except
    on E: Exception do Write(' raises ', E.ClassName);
  end;
end;

procedure AskBar(const B: IBar);
var
  F: IFoo;
  Z: IBaz;
  P: IPas;
  U: IInterface;
begin
  Write('  Supports(B, IBaz)'); Write(' ', Supports(B, IBaz)); Count;
  Write('  Supports(B, IFoo, F)'); Write(' ', Supports(B, IFoo, F)); Count;
  Write('  F := nil'); F := nil; Count;
  Write('  Supports(B, IPas, P)'); Write(' ', Supports(B, IPas, P)); Count;
  Write('  P := nil'); P := nil; Count;
  Write('  B.QueryInterface(IBaz, Z)'); Write(' ', B.QueryInterface(IBaz, Z) = 0); Count;
  Write('  Z := nil'); Z := nil; Count;
  try
    Write('  Z := B as IBaz'); Z := B as IBaz; Count;
  except
    on E: Exception do WriteLn(' raises ', E.ClassName);
  end;
  Write('  Z := nil'); Z := nil; Count;
  try
    Write('  P := B as IPas'); P := B as IPas; Count;
  except
    on E: Exception do WriteLn(' raises ', E.ClassName);
  end;
  Write('  P := nil'); P := nil; Count;
  Write('  U := B as IInterface'); U := B as IInterface; Count;
  Write('  U := nil'); U := nil; Count;
  Write('  U := B'); U := B; Count;
  Write('  Supports(U, IBaz)'); Write(' ', Supports(U, IBaz)); Count;
  Write('  U := nil'); U := nil; Count;
  Write('  TakeConst(B)'); TakeConst(B); Count;
  Write('  TakeValue(B)'); TakeValue(B); Count;
  Write('  with B do QueryInterface(IFoo, F)'); with B do Write(' ', QueryInterface(IFoo, F) = 0); Count;
  Write('  F := nil'); F := nil; Count;
  Write('  (B as IFoo).Foo'); FooOfBar(B); Count;
end;

procedure AskFoo(const F: IFoo);
var
  B: IBar;
  Z: IBaz;
  P: IPas;
  U: IInterface;
begin
  Write('  Supports(F, IBaz)'); Write(' ', Supports(F, IBaz)); Count;
  Write('  Supports(F, IBar, B)'); Write(' ', Supports(F, IBar, B)); Count;
  Write('  B := nil'); B := nil; Count;
  Write('  Supports(F, IPas, P)'); Write(' ', Supports(F, IPas, P)); Count;
  Write('  P := nil'); P := nil; Count;
  Write('  F.QueryInterface(IBaz, Z)'); Write(' ', F.QueryInterface(IBaz, Z) = 0); Count;
  Write('  Z := nil'); Z := nil; Count;
  try
    Write('  Z := F as IBaz'); Z := F as IBaz; Count;
  except
    on E: Exception do WriteLn(' raises ', E.ClassName);
  end;
  Write('  Z := nil'); Z := nil; Count;
  try
    Write('  P := F as IPas'); P := F as IPas; Count;
  except
    on E: Exception do WriteLn(' raises ', E.ClassName);
  end;
  Write('  P := nil'); P := nil; Count;
  Write('  U := F as IInterface'); U := F as IInterface; Count;
  Write('  U := nil'); U := nil; Count;
  Write('  U := F'); U := F; Count;
  Write('  Supports(U, IBaz)'); Write(' ', Supports(U, IBaz)); Count;
  Write('  U := nil'); U := nil; Count;
  Write('  TakeConst(F)'); TakeConst(F); Count;
  Write('  TakeValue(F)'); TakeValue(F); Count;
  Write('  with F do QueryInterface(IBar, B)'); with F do Write(' ', QueryInterface(IBar, B) = 0); Count;
  Write('  B := nil'); B := nil; Count;
  Write('  (F as IBar).Bar'); BarOfFoo(F); Count;
end;

procedure AskBaz(const Z: IBaz);
var
  F: IFoo;
  B: IBar;
  P: IPas;
  U: IInterface;
begin
  Write('  Supports(Z, IFoo)'); Write(' ', Supports(Z, IFoo)); Count;
  Write('  Supports(Z, IBar, B)'); Write(' ', Supports(Z, IBar, B)); Count;
  Write('  B := nil'); B := nil; Count;
  Write('  Supports(Z, IPas, P)'); Write(' ', Supports(Z, IPas, P)); Count;
  Write('  P := nil'); P := nil; Count;
  Write('  Z.QueryInterface(IFoo, F)'); Write(' ', Z.QueryInterface(IFoo, F) = 0); Count;
  Write('  F := nil'); F := nil; Count;
  try
    Write('  F := Z as IFoo'); F := Z as IFoo; Count;
  except
    on E: Exception do WriteLn(' raises ', E.ClassName);
  end;
  Write('  F := nil'); F := nil; Count;
  try
    Write('  P := Z as IPas'); P := Z as IPas; Count;
  except
    on E: Exception do WriteLn(' raises ', E.ClassName);
  end;
  Write('  P := nil'); P := nil; Count;
  Write('  U := Z as IInterface'); U := Z as IInterface; Count;
  Write('  U := nil'); U := nil; Count;
  Write('  U := Z'); U := Z; Count;
  Write('  Supports(U, IFoo)'); Write(' ', Supports(U, IFoo)); Count;
  Write('  U := nil'); U := nil; Count;
  Write('  TakeConst(Z)'); TakeConst(Z); Count;
  Write('  TakeValue(Z)'); TakeValue(Z); Count;
  Write('  with Z do QueryInterface(IBar, B)'); with Z do Write(' ', QueryInterface(IBar, B) = 0); Count;
  Write('  B := nil'); B := nil; Count;
  Write('  (Z as IFoo).Foo'); FooOfBaz(Z); Count;
end;

procedure Mine;
var
  O: TMine;
  F: IFoo;
  B, B2, B3: IBar;
  X: IBarEx;
  Z: IBaz;
  U: IInterface;
begin
  WriteLn('TMine');
  O := TMine.Create;
  Counted := O;
  Write('F := O'); F := O; Count;
  Write('B := O'); B := O; Count;
  Write('X := O'); X := O; Count;
  Write('B2 := X'); B2 := X; Count;
  Write('Z := O'); Z := O; Count;
  WriteLn('B, IBar''s table:');
  AskBar(B);
  WriteLn('B2, IBarEx''s table:');
  AskBar(B2);
  WriteLn('F, IFoo''s table:');
  AskFoo(F);
  WriteLn('Z, IBaz''s table:');
  AskBaz(Z);
  Write('U := B'); U := B; Count;
  Write('Supports(U, IBaz)'); Write(' ', Supports(U, IBaz)); Count;
  Write('U := B2'); U := B2; Count;
  Write('Supports(U, IPas)'); Write(' ', Supports(U, IPas)); Count;
  Write('U := F'); U := F; Count;
  Write('U := nil'); U := nil; Count;
  Write('B3 := B'); B3 := B; Count;
  Write('B = B3'); Write(' ', B = B3); Count;
  Write('B = B2'); Write(' ', B = B2); Count;
  Write('B3 := nil'); B3 := nil; Count;
  Write('Z := nil'); Z := nil; Count;
  Write('F := nil'); F := nil; Count;
  Write('B2 := nil'); B2 := nil; Count;
  Write('X := nil'); X := nil; Count;
  Write('B := nil'); B := nil; WriteLn;
end;

procedure Child;
var
  O: TChild;
  F: IFoo;
  B: IBar;
  Z: IBaz;
  U: IInterface;
begin
  WriteLn('TChild');
  O := TChild.Create;
  Counted := O;
  Write('B := O'); B := O; Count;
  Write('F := O'); F := O; Count;
  Write('Z := O'); Z := O; Count;
  WriteLn('F, TBase''s IFoo table:');
  AskFoo(F);
  WriteLn('B, TChild''s IBar table:');
  AskBar(B);
  Write('U := F'); U := F; Count;
  Write('Supports(U, IFoo)'); Write(' ', Supports(U, IFoo)); Count;
  Write('U := Z'); U := Z; Count;
  Write('Supports(U, IFoo)'); Write(' ', Supports(U, IFoo)); Count;
  Write('U := nil'); U := nil; Count;
  Write('Z := nil'); Z := nil; Count;
  Write('F := nil'); F := nil; Count;
  Write('B := nil'); B := nil; WriteLn;
end;

procedure Virt;
var
  O: TVirtChild;
  F: IFoo;
  B: IBar;
begin
  WriteLn('TVirtChild');
  O := TVirtChild.Create;
  Counted := O;
  Write('F := O'); F := O; Count;
  Write('B := O'); B := O; Count;
  WriteLn('B, TVirt''s IBar table:');
  AskBar(B);
  WriteLn('F, TVirt''s IFoo table:');
  AskFoo(F);
  Write('F := nil'); F := nil; Count;
  Write('B := nil'); B := nil; WriteLn;
end;

procedure Counting(O: TCount);
var
  F: IFoo;
  B: IBar;
  Z: IBaz;
  U: IInterface;
begin
  WriteLn(O.ClassName);
  Counted := O;
  Write('F := O'); F := O; Count;
  Write('B := O'); B := O; Count;
  Write('Z := O'); Z := O; Count;
  WriteLn('B, IBar''s table:');
  AskBar(B);
  WriteLn('Z, IBaz''s table:');
  AskBaz(Z);
  Write('U := B'); U := B; Count;
  Write('U := Z'); U := Z; Count;
  Write('U := F'); U := F; Count;
  Write('U := nil'); U := nil; Count;
  Write('Z := nil'); Z := nil; Count;
  Write('F := nil'); F := nil; Count;
  Write('B := nil'); B := nil; WriteLn;
end;

procedure MineFirst;
var
  O: TMineFirst;
  F: IFoo;
  B: IBar;
  Z: IBaz;
  Q: IQux;
  U: IInterface;
begin
  WriteLn('TMineFirst');
  O := TMineFirst.Create;
  Counted := O;
  Write('Q := O'); Q := O; Count;
  Write('F := O'); F := O; Count;
  Write('B := O'); B := O; Count;
  Write('Z := O'); Z := O; Count;
  WriteLn('F, TMine''s IFoo table:');
  AskFoo(F);
  WriteLn('B, TMine''s IBar table:');
  AskBar(B);
  WriteLn('Z, TMine''s IBaz table:');
  AskBaz(Z);
  Write('Supports(Q, IBar)'); Write(' ', Supports(Q, IBar)); Count;
  Write('U := Q'); U := Q; Count;
  Write('Supports(U, IFoo)'); Write(' ', Supports(U, IFoo)); Count;
  Write('U := nil'); U := nil; Count;
  Write('Z := nil'); Z := nil; Count;
  Write('B := nil'); B := nil; Count;
  Write('F := nil'); F := nil; Count;
  Write('Q := nil'); Q := nil; WriteLn;
end;

begin
  Mine;
  Child;
  Virt;
  Counting(TCount.Create);
  Counting(TCountChild.Create);
  MineFirst;
  WriteLn('done');
end.

(* Output:
TMine
F := O [addref 1] count 1
B := O [bar addref 2] count 2
X := O [addref 3] count 3
B2 := X [addref 4] count 4
Z := O [addref 5] count 5
B, IBar's table:
  Supports(B, IBaz)  [bar query IBaz FALSE]FALSE count 5
  Supports(B, IFoo, F)  [bar query IFoo [addref 6] TRUE]TRUE count 6
  F := nil [release 5] count 5
  Supports(B, IPas, P)  [bar query IPas [addref 6] TRUE]TRUE count 6
  P := nil [release 5] count 5
  B.QueryInterface(IBaz, Z)  [bar query IBaz FALSE]FALSE count 5
  Z := nil count 5
  Z := B as IBaz [bar query IBaz FALSE] raises EIntfCastError
  Z := nil count 5
  P := B as IPas [bar query IPas [addref 6] TRUE] count 6
  P := nil [release 5] count 5
  U := B as IInterface [bar query IInterface TRUE] count 6
  U := nil count 5
  U := B [bar addref 6] count 6
  Supports(U, IBaz)  [bar query IBaz FALSE]FALSE count 6
  U := nil [bar release 5] count 5
  TakeConst(B) take const count 5
  TakeValue(B) take value count 5
  with B do QueryInterface(IFoo, F)  [bar query IFoo [addref 6] TRUE]TRUE count 6
  F := nil [release 5] count 5
  (B as IFoo).Foo  [bar query IFoo [addref 6] TRUE]1 [release 5] count 5
B2, IBarEx's table:
  Supports(B, IBaz)  [ex query IBaz [addref 6] TRUE] [release 5]TRUE count 5
  Supports(B, IFoo, F)  [ex query IFoo [addref 6] TRUE]TRUE count 6
  F := nil [release 5] count 5
  Supports(B, IPas, P)  [ex query IPas FALSE]FALSE count 5
  P := nil count 5
  B.QueryInterface(IBaz, Z)  [ex query IBaz [addref 6] TRUE]TRUE count 6
  Z := nil [release 5] count 5
  Z := B as IBaz [ex query IBaz [addref 6] TRUE] count 6
  Z := nil [release 5] count 5
  P := B as IPas [ex query IPas FALSE] raises EIntfCastError
  P := nil count 5
  U := B as IInterface [ex query IInterface TRUE] count 6
  U := nil count 5
  U := B [addref 6] count 6
  Supports(U, IBaz)  [ex query IBaz [addref 7] TRUE] [release 6]TRUE count 6
  U := nil [release 5] count 5
  TakeConst(B) take const count 5
  TakeValue(B) take value count 5
  with B do QueryInterface(IFoo, F)  [ex query IFoo [addref 6] TRUE]TRUE count 6
  F := nil [release 5] count 5
  (B as IFoo).Foo  [ex query IFoo [addref 6] TRUE]1 [release 5] count 5
F, IFoo's table:
  Supports(F, IBaz)  [query IBaz [addref 6] TRUE] [release 5]TRUE count 5
  Supports(F, IBar, B)  [query IBar [bar addref 6] TRUE]TRUE count 6
  B := nil [bar release 5] count 5
  Supports(F, IPas, P)  [query IPas [addref 6] TRUE]TRUE count 6
  P := nil [release 5] count 5
  F.QueryInterface(IBaz, Z)  [query IBaz [addref 6] TRUE]TRUE count 6
  Z := nil [release 5] count 5
  Z := F as IBaz [query IBaz [addref 6] TRUE] count 6
  Z := nil [release 5] count 5
  P := F as IPas [query IPas [addref 6] TRUE] count 6
  P := nil [release 5] count 5
  U := F as IInterface [query IInterface TRUE] count 6
  U := nil count 5
  U := F [addref 6] count 6
  Supports(U, IBaz)  [query IBaz [addref 7] TRUE] [release 6]TRUE count 6
  U := nil [release 5] count 5
  TakeConst(F) take const count 5
  TakeValue(F) take value count 5
  with F do QueryInterface(IBar, B)  [query IBar [bar addref 6] TRUE]TRUE count 6
  B := nil [bar release 5] count 5
  (F as IBar).Bar  [query IBar [bar addref 6] TRUE]2 [bar release 5] count 5
Z, IBaz's table:
  Supports(Z, IFoo)  [query IFoo [addref 6] TRUE] [release 5]TRUE count 5
  Supports(Z, IBar, B)  [query IBar [bar addref 6] TRUE]TRUE count 6
  B := nil [bar release 5] count 5
  Supports(Z, IPas, P)  [query IPas [addref 6] TRUE]TRUE count 6
  P := nil [release 5] count 5
  Z.QueryInterface(IFoo, F)  [query IFoo [addref 6] TRUE]TRUE count 6
  F := nil [release 5] count 5
  F := Z as IFoo [query IFoo [addref 6] TRUE] count 6
  F := nil [release 5] count 5
  P := Z as IPas [query IPas [addref 6] TRUE] count 6
  P := nil [release 5] count 5
  U := Z as IInterface [query IInterface TRUE] count 6
  U := nil count 5
  U := Z [addref 6] count 6
  Supports(U, IFoo)  [query IFoo [addref 7] TRUE] [release 6]TRUE count 6
  U := nil [release 5] count 5
  TakeConst(Z) take const count 5
  TakeValue(Z) take value count 5
  with Z do QueryInterface(IBar, B)  [query IBar [bar addref 6] TRUE]TRUE count 6
  B := nil [bar release 5] count 5
  (Z as IFoo).Foo  [query IFoo [addref 6] TRUE]1 [release 5] count 5
U := B [bar addref 6] count 6
Supports(U, IBaz)  [bar query IBaz FALSE]FALSE count 6
U := B2 [addref 7] [bar release 6] count 6
Supports(U, IPas)  [ex query IPas FALSE]FALSE count 6
U := F [addref 7] [release 6] count 6
U := nil [release 5] count 5
B3 := B [bar addref 6] count 6
B = B3 TRUE count 6
B = B2 FALSE count 6
B3 := nil [bar release 5] count 5
Z := nil [release 4] count 4
F := nil [release 3] count 3
B2 := nil [release 2] count 2
X := nil [release 1] count 1
B := nil [bar release 0] [TMine destroyed]
TChild
B := O [child addref 1] count 1
F := O count 2
Z := O [child addref 3] count 3
F, TBase's IFoo table:
  Supports(F, IBaz)  [child addref 4] [child release 3]TRUE count 3
  Supports(F, IBar, B)  [child addref 4]TRUE count 4
  B := nil [child release 3] count 3
  Supports(F, IPas, P)  [child addref 4]TRUE count 4
  P := nil [child release 3] count 3
  F.QueryInterface(IBaz, Z)  [child addref 4]TRUE count 4
  Z := nil [child release 3] count 3
  Z := F as IBaz [child addref 4] count 4
  Z := nil [child release 3] count 3
  P := F as IPas [child addref 4] count 4
  P := nil [child release 3] count 3
  U := F as IInterface count 4
  U := nil count 3
  U := F count 4
  Supports(U, IBaz)  [child addref 5] [child release 4]TRUE count 4
  U := nil count 3
  TakeConst(F) take const count 3
  TakeValue(F) take value count 3
  with F do QueryInterface(IBar, B)  [child addref 4]TRUE count 4
  B := nil [child release 3] count 3
  (F as IBar).Bar  [child addref 4]2 [child release 3] count 3
B, TChild's IBar table:
  Supports(B, IBaz)  [child query IBaz [child addref 4] TRUE] [child release 3]TRUE count 3
  Supports(B, IFoo, F)  [child query IFoo FALSE]FALSE count 3
  F := nil count 3
  Supports(B, IPas, P)  [child query IPas [child addref 4] TRUE]TRUE count 4
  P := nil [child release 3] count 3
  B.QueryInterface(IBaz, Z)  [child query IBaz [child addref 4] TRUE]TRUE count 4
  Z := nil [child release 3] count 3
  Z := B as IBaz [child query IBaz [child addref 4] TRUE] count 4
  Z := nil [child release 3] count 3
  P := B as IPas [child query IPas [child addref 4] TRUE] count 4
  P := nil [child release 3] count 3
  U := B as IInterface [child query IInterface TRUE] count 4
  U := nil count 3
  U := B [child addref 4] count 4
  Supports(U, IBaz)  [child query IBaz [child addref 5] TRUE] [child release 4]TRUE count 4
  U := nil [child release 3] count 3
  TakeConst(B) take const count 3
  TakeValue(B) take value count 3
  with B do QueryInterface(IFoo, F)  [child query IFoo FALSE]FALSE count 3
  F := nil count 3
  (B as IFoo).Foo  [child query IFoo FALSE] raises EIntfCastError count 3
U := F count 4
Supports(U, IFoo) TRUE count 4
U := Z [child addref 5] count 4
Supports(U, IFoo)  [child query IFoo FALSE]FALSE count 4
U := nil [child release 3] count 3
Z := nil [child release 2] count 2
F := nil count 1
B := nil [child release 0] [TChild destroyed]
TVirtChild
F := O count 1
B := O [virt addref 2] [virt child addref 2] count 2
B, TVirt's IBar table:
  Supports(B, IBaz)  [virt child query IBaz FALSE]FALSE count 2
  Supports(B, IFoo, F)  [virt child query IFoo [virt query IFoo TRUE] TRUE]TRUE count 3
  F := nil count 2
  Supports(B, IPas, P)  [virt child query IPas [virt query IPas TRUE] TRUE]TRUE count 3
  P := nil count 2
  B.QueryInterface(IBaz, Z)  [virt child query IBaz FALSE]FALSE count 2
  Z := nil count 2
  Z := B as IBaz [virt child query IBaz FALSE] raises EIntfCastError
  Z := nil count 2
  P := B as IPas [virt child query IPas [virt query IPas TRUE] TRUE] count 3
  P := nil count 2
  U := B as IInterface [virt child query IInterface [virt query IInterface TRUE] TRUE] count 3
  U := nil count 2
  U := B [virt addref 3] [virt child addref 3] count 3
  Supports(U, IBaz)  [virt child query IBaz FALSE]FALSE count 3
  U := nil [virt child release 2] [virt release 2] count 2
  TakeConst(B) take const count 2
  TakeValue(B) take value count 2
  with B do QueryInterface(IFoo, F)  [virt child query IFoo [virt query IFoo TRUE] TRUE]TRUE count 3
  F := nil count 2
  (B as IFoo).Foo  [virt child query IFoo [virt query IFoo TRUE] TRUE]1 count 2
F, TVirt's IFoo table:
  Supports(F, IBaz) TRUE count 2
  Supports(F, IBar, B)  [virt addref 3] [virt child addref 3]TRUE count 3
  B := nil [virt child release 2] [virt release 2] count 2
  Supports(F, IPas, P) TRUE count 3
  P := nil count 2
  F.QueryInterface(IBaz, Z) TRUE count 3
  Z := nil count 2
  Z := F as IBaz count 3
  Z := nil count 2
  P := F as IPas count 3
  P := nil count 2
  U := F as IInterface count 3
  U := nil count 2
  U := F count 3
  Supports(U, IBaz) TRUE count 3
  U := nil count 2
  TakeConst(F) take const count 2
  TakeValue(F) take value count 2
  with F do QueryInterface(IBar, B)  [virt addref 3] [virt child addref 3]TRUE count 3
  B := nil [virt child release 2] [virt release 2] count 2
  (F as IBar).Bar  [virt addref 3] [virt child addref 3]2 [virt child release 2] [virt release 2] count 2
F := nil count 1
B := nil [virt child release 0] [virt release 0] [TVirtChild destroyed]
TCount
F := O [addref 1] count 1
B := O [bar addref 2] count 2
Z := O [bar addref 3] count 3
B, IBar's table:
  Supports(B, IBaz)  [query IBaz [bar addref 4] TRUE] [bar release 3]TRUE count 3
  Supports(B, IFoo, F)  [query IFoo [addref 4] TRUE]TRUE count 4
  F := nil [release 3] count 3
  Supports(B, IPas, P)  [query IPas [addref 4] TRUE]TRUE count 4
  P := nil [release 3] count 3
  B.QueryInterface(IBaz, Z)  [query IBaz [bar addref 4] TRUE]TRUE count 4
  Z := nil [bar release 3] count 3
  Z := B as IBaz [query IBaz [bar addref 4] TRUE] count 4
  Z := nil [bar release 3] count 3
  P := B as IPas [query IPas [addref 4] TRUE] count 4
  P := nil [release 3] count 3
  U := B as IInterface [query IInterface TRUE] count 4
  U := nil count 3
  U := B [bar addref 4] count 4
  Supports(U, IBaz)  [query IBaz [bar addref 5] TRUE] [bar release 4]TRUE count 4
  U := nil [bar release 3] count 3
  TakeConst(B) take const count 3
  TakeValue(B) take value count 3
  with B do QueryInterface(IFoo, F)  [query IFoo [addref 4] TRUE]TRUE count 4
  F := nil [release 3] count 3
  (B as IFoo).Foo  [query IFoo [addref 4] TRUE]1 [release 3] count 3
Z, IBaz's table:
  Supports(Z, IFoo)  [query IFoo [addref 4] TRUE] [release 3]TRUE count 3
  Supports(Z, IBar, B)  [query IBar [bar addref 4] TRUE]TRUE count 4
  B := nil [bar release 3] count 3
  Supports(Z, IPas, P)  [query IPas [addref 4] TRUE]TRUE count 4
  P := nil [release 3] count 3
  Z.QueryInterface(IFoo, F)  [query IFoo [addref 4] TRUE]TRUE count 4
  F := nil [release 3] count 3
  F := Z as IFoo [query IFoo [addref 4] TRUE] count 4
  F := nil [release 3] count 3
  P := Z as IPas [query IPas [addref 4] TRUE] count 4
  P := nil [release 3] count 3
  U := Z as IInterface [query IInterface TRUE] count 4
  U := nil count 3
  U := Z [bar addref 4] count 4
  Supports(U, IFoo)  [query IFoo [addref 5] TRUE] [release 4]TRUE count 4
  U := nil [bar release 3] count 3
  TakeConst(Z) take const count 3
  TakeValue(Z) take value count 3
  with Z do QueryInterface(IBar, B)  [query IBar [bar addref 4] TRUE]TRUE count 4
  B := nil [bar release 3] count 3
  (Z as IFoo).Foo  [query IFoo [addref 4] TRUE]1 [release 3] count 3
U := B [bar addref 4] count 4
U := Z [bar addref 5] [bar release 4] count 4
U := F [addref 5] [bar release 4] count 4
U := nil [release 3] count 3
Z := nil [bar release 2] count 2
F := nil [release 1] count 1
B := nil [bar release 0] [TCount destroyed]
TCountChild
F := O [addref 1] count 1
B := O [bar addref 2] count 2
Z := O [bar addref 3] count 3
B, IBar's table:
  Supports(B, IBaz)  [query IBaz [bar addref 4] TRUE] [bar release 3]TRUE count 3
  Supports(B, IFoo, F)  [query IFoo [addref 4] TRUE]TRUE count 4
  F := nil [release 3] count 3
  Supports(B, IPas, P)  [query IPas [addref 4] TRUE]TRUE count 4
  P := nil [release 3] count 3
  B.QueryInterface(IBaz, Z)  [query IBaz [bar addref 4] TRUE]TRUE count 4
  Z := nil [bar release 3] count 3
  Z := B as IBaz [query IBaz [bar addref 4] TRUE] count 4
  Z := nil [bar release 3] count 3
  P := B as IPas [query IPas [addref 4] TRUE] count 4
  P := nil [release 3] count 3
  U := B as IInterface [query IInterface TRUE] count 4
  U := nil count 3
  U := B [bar addref 4] count 4
  Supports(U, IBaz)  [query IBaz [bar addref 5] TRUE] [bar release 4]TRUE count 4
  U := nil [bar release 3] count 3
  TakeConst(B) take const count 3
  TakeValue(B) take value count 3
  with B do QueryInterface(IFoo, F)  [query IFoo [addref 4] TRUE]TRUE count 4
  F := nil [release 3] count 3
  (B as IFoo).Foo  [query IFoo [addref 4] TRUE]1 [release 3] count 3
Z, IBaz's table:
  Supports(Z, IFoo)  [query IFoo [addref 4] TRUE] [release 3]TRUE count 3
  Supports(Z, IBar, B)  [query IBar [bar addref 4] TRUE]TRUE count 4
  B := nil [bar release 3] count 3
  Supports(Z, IPas, P)  [query IPas [addref 4] TRUE]TRUE count 4
  P := nil [release 3] count 3
  Z.QueryInterface(IFoo, F)  [query IFoo [addref 4] TRUE]TRUE count 4
  F := nil [release 3] count 3
  F := Z as IFoo [query IFoo [addref 4] TRUE] count 4
  F := nil [release 3] count 3
  P := Z as IPas [query IPas [addref 4] TRUE] count 4
  P := nil [release 3] count 3
  U := Z as IInterface [query IInterface TRUE] count 4
  U := nil count 3
  U := Z [bar addref 4] count 4
  Supports(U, IFoo)  [query IFoo [addref 5] TRUE] [release 4]TRUE count 4
  U := nil [bar release 3] count 3
  TakeConst(Z) take const count 3
  TakeValue(Z) take value count 3
  with Z do QueryInterface(IBar, B)  [query IBar [bar addref 4] TRUE]TRUE count 4
  B := nil [bar release 3] count 3
  (Z as IFoo).Foo  [query IFoo [addref 4] TRUE]1 [release 3] count 3
U := B [bar addref 4] count 4
U := Z [bar addref 5] [bar release 4] count 4
U := F [addref 5] [bar release 4] count 4
U := nil [release 3] count 3
Z := nil [bar release 2] count 2
F := nil [release 1] count 1
B := nil [bar release 0] [TCountChild destroyed]
TMineFirst
Q := O [addref 1] count 1
F := O [addref 2] count 2
B := O [bar addref 3] count 3
Z := O [addref 4] count 4
F, TMine's IFoo table:
  Supports(F, IBaz)  [query IBaz [addref 5] TRUE] [release 4]TRUE count 4
  Supports(F, IBar, B)  [query IBar [bar addref 5] TRUE]TRUE count 5
  B := nil [bar release 4] count 4
  Supports(F, IPas, P)  [query IPas [addref 5] TRUE]TRUE count 5
  P := nil [release 4] count 4
  F.QueryInterface(IBaz, Z)  [query IBaz [addref 5] TRUE]TRUE count 5
  Z := nil [release 4] count 4
  Z := F as IBaz [query IBaz [addref 5] TRUE] count 5
  Z := nil [release 4] count 4
  P := F as IPas [query IPas [addref 5] TRUE] count 5
  P := nil [release 4] count 4
  U := F as IInterface [query IInterface TRUE] count 5
  U := nil count 4
  U := F [addref 5] count 5
  Supports(U, IBaz)  [query IBaz [addref 6] TRUE] [release 5]TRUE count 5
  U := nil [release 4] count 4
  TakeConst(F) take const count 4
  TakeValue(F) take value count 4
  with F do QueryInterface(IBar, B)  [query IBar [bar addref 5] TRUE]TRUE count 5
  B := nil [bar release 4] count 4
  (F as IBar).Bar  [query IBar [bar addref 5] TRUE]2 [bar release 4] count 4
B, TMine's IBar table:
  Supports(B, IBaz)  [bar query IBaz FALSE]FALSE count 4
  Supports(B, IFoo, F)  [bar query IFoo [addref 5] TRUE]TRUE count 5
  F := nil [release 4] count 4
  Supports(B, IPas, P)  [bar query IPas [addref 5] TRUE]TRUE count 5
  P := nil [release 4] count 4
  B.QueryInterface(IBaz, Z)  [bar query IBaz FALSE]FALSE count 4
  Z := nil count 4
  Z := B as IBaz [bar query IBaz FALSE] raises EIntfCastError
  Z := nil count 4
  P := B as IPas [bar query IPas [addref 5] TRUE] count 5
  P := nil [release 4] count 4
  U := B as IInterface [bar query IInterface TRUE] count 5
  U := nil count 4
  U := B [bar addref 5] count 5
  Supports(U, IBaz)  [bar query IBaz FALSE]FALSE count 5
  U := nil [bar release 4] count 4
  TakeConst(B) take const count 4
  TakeValue(B) take value count 4
  with B do QueryInterface(IFoo, F)  [bar query IFoo [addref 5] TRUE]TRUE count 5
  F := nil [release 4] count 4
  (B as IFoo).Foo  [bar query IFoo [addref 5] TRUE]1 [release 4] count 4
Z, TMine's IBaz table:
  Supports(Z, IFoo)  [query IFoo [addref 5] TRUE] [release 4]TRUE count 4
  Supports(Z, IBar, B)  [query IBar [bar addref 5] TRUE]TRUE count 5
  B := nil [bar release 4] count 4
  Supports(Z, IPas, P)  [query IPas [addref 5] TRUE]TRUE count 5
  P := nil [release 4] count 4
  Z.QueryInterface(IFoo, F)  [query IFoo [addref 5] TRUE]TRUE count 5
  F := nil [release 4] count 4
  F := Z as IFoo [query IFoo [addref 5] TRUE] count 5
  F := nil [release 4] count 4
  P := Z as IPas [query IPas [addref 5] TRUE] count 5
  P := nil [release 4] count 4
  U := Z as IInterface [query IInterface TRUE] count 5
  U := nil count 4
  U := Z [addref 5] count 5
  Supports(U, IFoo)  [query IFoo [addref 6] TRUE] [release 5]TRUE count 5
  U := nil [release 4] count 4
  TakeConst(Z) take const count 4
  TakeValue(Z) take value count 4
  with Z do QueryInterface(IBar, B)  [query IBar [bar addref 5] TRUE]TRUE count 5
  B := nil [bar release 4] count 4
  (Z as IFoo).Foo  [query IFoo [addref 5] TRUE]1 [release 4] count 4
Supports(Q, IBar)  [first query IBar FALSE]FALSE count 4
U := Q [addref 5] count 5
Supports(U, IFoo)  [first query IFoo [query IFoo [addref 6] TRUE] TRUE] [release 5]TRUE count 5
U := nil [release 4] count 4
Z := nil [release 3] count 3
B := nil [bar release 2] count 2
F := nil [release 1] count 1
Q := nil [release 0] [TMineFirst destroyed]
done
*)

(* Libraries: ComReferenceTablesUnit *)
