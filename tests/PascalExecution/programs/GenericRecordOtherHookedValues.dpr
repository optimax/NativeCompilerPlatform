program GenericRecordOtherHookedValues;
{ Another instance of a generic record in its methods where the record's values run code of their own, which npas lowers once as
  templates (TO-DO-PAS "Native Pascal: Generic Records' Remaining Forms as Templates"; Documents/architecture/generics-v1-draft.md,
  section 12.11, item 2's part 3): TCounted<T>, of Initialize, Finalize and Assign operators, and TDuo<T>, of none, at a managed
  record, an interface, a string, a Byte and an Integer; generic methods giving another instance (Paired<U>, Copied<U>, Exit of
  a local in Early<U>), taking one by value and const (Took<U>, TookConst<U>, Joined<U>, the const parameter's address against
  the caller's variable), holding a local of one (Held<U>), and a method called on a call's result (Rotated.Rotated in Twice).
  Each line logs the managed records' operators and the interfaces' destruction in dcc64 37.0's order. The output is dcc64
  37.0's, at -O0 and -O2 alike. Left out: a method of TDuo<string> giving TDuo<Integer>, which dcc64 37.0 ends with an access
  violation at run time. Written for these checks. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

var
  Counter: Integer;
  Seen: Pointer;

type
  TTracked = record
    N: Integer;
    class operator Initialize(out Dest: TTracked);
    class operator Finalize(var Dest: TTracked);
    class operator Assign(var Dest: TTracked; const [Ref] Src: TTracked);
  end;

  TNoisy = class(TInterfacedObject, IInterface)
    Name: string;
    constructor Create(const AName: string);
    destructor Destroy; override;
  end;

  TCounted<T> = record
    Id: Integer;
    A: T;
    class operator Initialize(out Dest: TCounted<T>);
    class operator Finalize(var Dest: TCounted<T>);
    class operator Assign(var Dest: TCounted<T>; const [Ref] Src: TCounted<T>);
    function Paired<U>(const X: U): TCounted<U>;
    function Joined<U>(const D: TCounted<U>): Integer;
    function Held<U>(const X: U): Integer;
    function Took<U>(D: TCounted<U>): Integer;
    function TookConst<U>(const D: TCounted<U>): Boolean;
    function Copied<U>(const X: U): TCounted<U>;
    function Early<U>(const X: U; Stop: Boolean): TCounted<U>;
    function Rotated: TCounted<T>;
    function Twice: Integer;
  end;

  TDuo<T> = record
    A, B: T;
    function Paired<U>(const X: U): TDuo<U>;
    function Joined<U>(const D: TDuo<U>): Integer;
    function Took<U>(D: TDuo<U>): Integer;
    function TookConst<U>(const D: TDuo<U>): Boolean;
    function Copied<U>(const X: U): TDuo<U>;
    function Rotated: TDuo<T>;
    function Twice: TDuo<T>;
  end;

class operator TTracked.Initialize(out Dest: TTracked);
begin
  Inc(Counter);
  Dest.N := Counter;
  Write('i', Dest.N, ' ');
end;

class operator TTracked.Finalize(var Dest: TTracked);
begin
  Write('f', Dest.N, ' ');
end;

class operator TTracked.Assign(var Dest: TTracked; const [Ref] Src: TTracked);
begin
  Write('a', Dest.N, '<', Src.N, ' ');
end;

constructor TNoisy.Create(const AName: string);
begin
  inherited Create;
  Name := AName;
end;

destructor TNoisy.Destroy;
begin
  Write('~', Name, ' ');
  inherited;
end;

class operator TCounted<T>.Initialize(out Dest: TCounted<T>);
begin
  Inc(Counter);
  Dest.Id := Counter;
  Write('I', Dest.Id, ' ');
end;

class operator TCounted<T>.Finalize(var Dest: TCounted<T>);
begin
  Write('F', Dest.Id, ' ');
end;

class operator TCounted<T>.Assign(var Dest: TCounted<T>; const [Ref] Src: TCounted<T>);
begin
  Write('A', Dest.Id, '<', Src.Id, ' ');
  Dest.A := Src.A;
end;

function TCounted<T>.Paired<U>(const X: U): TCounted<U>;
begin
  Result.A := X;
end;

function TCounted<T>.Joined<U>(const D: TCounted<U>): Integer;
begin
  Result := D.Id * 100 + Id;
end;

function TCounted<T>.Held<U>(const X: U): Integer;
var
  L: TCounted<U>;
begin
  L.A := X;
  Result := L.Id;
end;

function TCounted<T>.Took<U>(D: TCounted<U>): Integer;
begin
  Result := D.Id;
end;

function TCounted<T>.TookConst<U>(const D: TCounted<U>): Boolean;
begin
  Result := Pointer(@D) = Seen;
end;

function TCounted<T>.Copied<U>(const X: U): TCounted<U>;
var
  L: TCounted<U>;
begin
  L.A := X;
  Result := L;
end;

function TCounted<T>.Early<U>(const X: U; Stop: Boolean): TCounted<U>;
var
  L: TCounted<U>;
begin
  L.A := X;
  if Stop then
    Exit(L);
  Result.A := X;
end;

function TCounted<T>.Rotated: TCounted<T>;
begin
  Result.A := A;
end;

function TCounted<T>.Twice: Integer;
begin
  Result := Rotated.Rotated.Id;
end;

function TDuo<T>.Paired<U>(const X: U): TDuo<U>;
begin
  Result.A := X;
  Result.B := X;
end;

function TDuo<T>.Joined<U>(const D: TDuo<U>): Integer;
begin
  Result := SizeOf(D.A) * 10 + SizeOf(A);
end;

function TDuo<T>.Took<U>(D: TDuo<U>): Integer;
begin
  Result := SizeOf(D);
end;

function TDuo<T>.TookConst<U>(const D: TDuo<U>): Boolean;
begin
  Result := Pointer(@D) = Seen;
end;

function TDuo<T>.Copied<U>(const X: U): TDuo<U>;
var
  L: TDuo<U>;
begin
  L.A := X;
  L.B := X;
  Result := L;
end;

function TDuo<T>.Rotated: TDuo<T>;
begin
  Result.A := B;
  Result.B := A;
end;

function TDuo<T>.Twice: TDuo<T>;
begin
  Result := Rotated.Rotated;
end;

procedure RunPaired;
var
  C: TCounted<Integer>;
  CS: TCounted<string>;
  CI: TCounted<Integer>;
  D: TDuo<Integer>;
  DT: TDuo<TTracked>;
  DS: TDuo<string>;
begin
  WriteLn('c1');
  CS := C.Paired<string>('x');
  WriteLn(CS.A);
  WriteLn('c2 ', C.Joined<string>(CS));
  WriteLn('c3 ', C.Held<string>('y'));
  CI := C.Paired<Integer>(5);
  WriteLn('c4 ', CI.A, ' ', C.Twice);
  WriteLn('d1');
  DT := D.Paired<TTracked>(DT.A);
  WriteLn;
  WriteLn('d2 ', D.Joined<TTracked>(DT));
  WriteLn('d3 ', DT.Joined<Integer>(D));
  DT := DT.Twice;
  WriteLn;
  DS := DS.Paired<string>('z');
  DS := DS.Twice;
  WriteLn('d4 ', DS.A);
end;

procedure RunTaken;
var
  C: TCounted<Integer>;
  CB: TCounted<Byte>;
  CS: TCounted<string>;
  CT: TCounted<TTracked>;
  CI: TCounted<IInterface>;
  D: TDuo<Integer>;
  DB: TDuo<Byte>;
  DT: TDuo<TTracked>;
  DI: TDuo<IInterface>;
  DS: TDuo<string>;
begin
  WriteLn('e1 ', C.Took<Byte>(CB), ' ', C.Took<string>(CS), ' ', C.Took<TTracked>(CT));
  Seen := @CB;
  Write('e2 ', C.TookConst<Byte>(CB));
  Seen := @CS;
  Write(' ', C.TookConst<string>(CS));
  Seen := @CT;
  Write(' ', C.TookConst<TTracked>(CT));
  Seen := @CI;
  WriteLn(' ', C.TookConst<IInterface>(CI));
  CS := C.Copied<string>('s');
  WriteLn('e3 ', CS.A);
  CT := C.Copied<TTracked>(CT.A);
  WriteLn;
  CI := C.Copied<IInterface>(TNoisy.Create('one'));
  WriteLn('e4');
  CI := C.Early<IInterface>(TNoisy.Create('two'), True);
  WriteLn('e5');
  CI := C.Early<IInterface>(TNoisy.Create('three'), False);
  WriteLn('e6');
  CB := C.Early<Byte>(7, True);
  WriteLn('e7 ', CB.A);
  WriteLn('f1 ', D.Took<Byte>(DB), ' ', D.Took<TTracked>(DT), ' ', D.Took<string>(DS));
  Seen := @DB;
  Write('f2 ', D.TookConst<Byte>(DB));
  Seen := @DT;
  Write(' ', D.TookConst<TTracked>(DT));
  Seen := @DI;
  Write(' ', D.TookConst<IInterface>(DI));
  Seen := @DS;
  WriteLn(' ', D.TookConst<string>(DS));
  DI := D.Copied<IInterface>(TNoisy.Create('four'));
  WriteLn('f3');
  DT := D.Copied<TTracked>(DT.A);
  WriteLn('f4');
  DI := D.Copied<IInterface>(nil);
  WriteLn('f5');
end;

begin
  try
    RunPaired;
    WriteLn;
    RunTaken;
    WriteLn;
    WriteLn('end');
  except
    on E: Exception do
      WriteLn(E.ClassName, ': ', E.Message);
  end;
end.

(* Output:
I1 I2 I3 i4 i5 c1
x
c2 201
c3 I6 F6 6
c4 5 I7 I8 F8 F7 8
d1
i9 i10 a9<4 a10<4 a4<9 a5<10 f10 f9 
d2 44
d3 44
i11 i12 i13 i14 a13<5 a14<4 a11<14 a12<13 f14 f13 a4<11 a5<12 f12 f11 
d4 z
f5 f4 F3 F2 F1 
I15 I16 I17 i18 I19 I20 i21 i22 e1 I23 A23<16 F23 23 I24 A24<17 F24 24 i25 I26 A26<19 a25<18 F26 f25 26
e2 TRUE TRUE TRUE TRUE
I27 A17<27 F27 e3 s
i28 I29 i30 I31 a30<18 A29<31 a28<30 F31 f30 A19<29 a18<28 F29 f28 
I32 A20<32 F32 e4
I33 A20<33 ~one F33 e5
I34 ~two F34 e6
I35 A16<35 F35 e7 7
f1 2 8 16
f2 FALSE TRUE TRUE TRUE
f3
i36 i37 i38 i39 a38<21 a39<21 a36<38 a37<39 f39 f38 a21<36 a22<37 f37 f36 f4
~four f5
f22 f21 F20 ~three F19 f18 F17 F16 F15 
end
*)
