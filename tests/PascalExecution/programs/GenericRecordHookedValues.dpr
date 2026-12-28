program GenericRecordHookedValues;
{ Values of a generic record's own type in its methods where they run code of their own, as templates (TO-DO-PAS "Native
  Pascal: Generic Records' Last Forms After the Given Results"; the generics draft, Documents/architecture/generics-v1-draft.md,
  section 12.11, item 2's part 3): TCounted<T> with Initialize, Finalize, Assign and Add operators, its locals, value, const and
  out parameters, results, Exit(Self), Self := Other and an operator's result, at an Integer, a string and a managed record;
  TDuo<T> of no operator at a managed record and an interface; TWith<T> of a closed field holding a managed record; and
  SizeOf(Inner) of THold<T>'s field of TBox<T>. Each line logs the operators' calls in dcc64 37.0's order. The output is dcc64
  37.0's. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

var
  NextId: Integer;

type
  TTracked = record
    Id, N: Integer;
    class operator Initialize(out Dest: TTracked);
    class operator Finalize(var Dest: TTracked);
    class operator Assign(var Dest: TTracked; const [ref] Src: TTracked);
  end;

  TNoisy = class(TInterfacedObject)
    Name: string;
    constructor Create(const AName: string);
    destructor Destroy; override;
  end;

  TCounted<T> = record
    Id: Integer;
    A, B: T;
    class operator Initialize(out Dest: TCounted<T>);
    class operator Finalize(var Dest: TCounted<T>);
    class operator Assign(var Dest: TCounted<T>; const [ref] Src: TCounted<T>);
    class operator Add(const L, R: TCounted<T>): TCounted<T>;
    function Swapped: TCounted<T>;
    procedure Take(Other: TCounted<T>);
    function Same(const Other: TCounted<T>): Boolean;
    function Copied: TCounted<T>;
    function Exited(Early: Boolean): TCounted<T>;
    procedure CopyTo(out D: TCounted<T>);
    procedure Become(const Other: TCounted<T>);
    function Summed: TCounted<T>;
    class function Make(const X, Y: T): TCounted<T>; static;
  end;

  TDuo<T> = record
    A, B: T;
    function Swapped: TDuo<T>;
    procedure Take(Other: TDuo<T>);
    function Copied: TDuo<T>;
    procedure CopyTo(out D: TDuo<T>);
  end;

  TPart = record
    Tag: string;
    Inner: TTracked;
  end;

  TWith<T> = record
    Part: TPart;
    V: T;
    function Twin: TWith<T>;
  end;

  TBox<T> = record
    V: T;
  end;

  THold<T> = record
    Inner: TBox<T>;
    Tag: Integer;
    function InnerSize: Integer;
  end;

class operator TTracked.Initialize(out Dest: TTracked);
begin
  Inc(NextId);
  Dest.Id := NextId * 10;
  Dest.N := 0;
  Write('i', Dest.Id, ' ');
end;

class operator TTracked.Finalize(var Dest: TTracked);
begin
  Write('f', Dest.Id, ' ');
end;

class operator TTracked.Assign(var Dest: TTracked; const [ref] Src: TTracked);
begin
  Write('a', Dest.Id, '<', Src.Id, ' ');
  Dest.N := Src.N;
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
  Inc(NextId);
  Dest.Id := NextId;
  Write('I', Dest.Id, ' ');
end;

class operator TCounted<T>.Finalize(var Dest: TCounted<T>);
begin
  Write('F', Dest.Id, ' ');
end;

class operator TCounted<T>.Assign(var Dest: TCounted<T>; const [ref] Src: TCounted<T>);
begin
  Write('A', Dest.Id, '<', Src.Id, ' ');
  Dest.A := Src.A;
  Dest.B := Src.B;
end;

class operator TCounted<T>.Add(const L, R: TCounted<T>): TCounted<T>;
begin
  Write('Add', L.Id, '+', R.Id, ':', Result.Id, ' ');
  Result.A := L.A;
  Result.B := R.B;
end;

function TCounted<T>.Swapped: TCounted<T>;
begin
  Write('Swapped', Id, ':', Result.Id, ' ');
  Result.A := B;
  Result.B := A;
end;

procedure TCounted<T>.Take(Other: TCounted<T>);
begin
  Write('Take', Other.Id, ' ');
  A := Other.B;
end;

function TCounted<T>.Same(const Other: TCounted<T>): Boolean;
begin
  Result := Pointer(@Other) = Pointer(@Self);
end;

function TCounted<T>.Copied: TCounted<T>;
var
  L: TCounted<T>;
begin
  L := Self;
  Write('Copied', L.Id, ' ');
  Result := L;
end;

function TCounted<T>.Exited(Early: Boolean): TCounted<T>;
begin
  Write('Exited', Result.Id, ' ');
  if Early then Exit(Self);
  Result := Swapped;
end;

procedure TCounted<T>.CopyTo(out D: TCounted<T>);
begin
  Write('CopyTo', D.Id, ' ');
  D := Self;
end;

procedure TCounted<T>.Become(const Other: TCounted<T>);
begin
  Self := Other;
end;

function TCounted<T>.Summed: TCounted<T>;
begin
  Result := Self + Swapped;
end;

class function TCounted<T>.Make(const X, Y: T): TCounted<T>;
begin
  Write('Make', Result.Id, ' ');
  Result.A := X;
  Result.B := Y;
end;

function TDuo<T>.Swapped: TDuo<T>;
begin
  Result.A := B;
  Result.B := A;
end;

procedure TDuo<T>.Take(Other: TDuo<T>);
begin
  A := Other.B;
end;

function TDuo<T>.Copied: TDuo<T>;
var
  L: TDuo<T>;
begin
  L := Self;
  Result := L;
end;

procedure TDuo<T>.CopyTo(out D: TDuo<T>);
begin
  D := Self;
end;

function TWith<T>.Twin: TWith<T>;
var
  L: TWith<T>;
begin
  L := Self;
  L.Part.Tag := L.Part.Tag + '2';
  Result := L;
end;

function THold<T>.InnerSize: Integer;
begin
  Result := SizeOf(Inner) * 100 + SizeOf(Tag);
end;

procedure RunHold;
var
  H1: THold<Byte>;
  H8: THold<Int64>;
  HS: THold<string>;
  HE: THold<Word>;
begin
  WriteLn('Hold ', H1.InnerSize, ' ', H8.InnerSize, ' ', HS.InnerSize, ' ', HE.InnerSize);
end;

procedure RunCounted;
var
  C, D: TCounted<Integer>;
  S: TCounted<string>;
begin
  C := TCounted<Integer>.Make(1, 2);
  WriteLn('| make ', C.A, C.B);
  D := C.Swapped;
  WriteLn('| swapped ', D.A, D.B);
  C.Take(D);
  WriteLn('| take ', C.A);
  WriteLn('| same ', C.Same(C), ' ', C.Same(D));
  D := C.Copied;
  WriteLn('| copied ', D.A, D.B);
  D := C.Exited(True);
  WriteLn('| exited early ', D.A, D.B);
  D := C.Exited(False);
  WriteLn('| exited ', D.A, D.B);
  C.CopyTo(D);
  WriteLn('| copy to ', D.A, D.B);
  D.Become(C);
  WriteLn('| become ', D.A, D.B);
  D := C.Summed;
  WriteLn('| summed ', D.A, D.B);
  S := TCounted<string>.Make('x', 'y');
  S := S.Swapped;
  WriteLn('| string ', S.A, S.B);
end;

procedure RunTracked;
var
  C, D: TCounted<TTracked>;
begin
  C.A.N := 3;
  C.B.N := 4;
  D := C.Swapped;
  WriteLn('| tracked swapped ', D.A.N, D.B.N);
  C.Take(D);
  WriteLn('| tracked take ', C.A.N);
end;

procedure RunDuo;
var
  D, E: TDuo<TTracked>;
  I, J: TDuo<IInterface>;
  W, X: TWith<Integer>;
begin
  D.A.N := 1; D.B.N := 2;
  E := D.Swapped;
  WriteLn('| duo swapped ', E.A.N, E.B.N);
  D.Take(E);
  WriteLn('| duo take ', D.A.N);
  E := D.Copied;
  WriteLn('| duo copied ', E.A.N, E.B.N);
  D.CopyTo(E);
  WriteLn('| duo copy to ', E.A.N, E.B.N);
  I.A := TNoisy.Create('a');
  I.B := TNoisy.Create('b');
  J := I.Swapped;
  WriteLn('| intf swapped ', (J.A as TNoisy).Name, (J.B as TNoisy).Name);
  I := J.Copied;
  J.Take(I);
  WriteLn('| intf take ', (J.A as TNoisy).Name);
  W.Part.Tag := 'w';
  W.V := 5;
  X := W.Twin;
  WriteLn('| with ', X.Part.Tag, ' ', X.V, ' ', X.Part.Inner.N);
end;

begin
  try
    RunHold;
    RunCounted;
    WriteLn('-');
    RunTracked;
    WriteLn('-');
    RunDuo;
    WriteLn('-');
    WriteLn('end');
  except
    on E: Exception do WriteLn(E.ClassName, ': ', E.Message);
  end;
end.

(* Output:
Hold 104 804 804 204
I1 I2 I3 Make1 | make 12
Swapped1:2 | swapped 21
I4 A4<2 Take4 F4 | take 1
| same TRUE FALSE
I5 A5<1 Copied5 A2<5 F5 | copied 12
Exited2 A2<1 | exited early 12
Exited2 Swapped1:2 | exited 21
F2 I6 CopyTo6 A6<1 | copy to 12
A6<1 | become 12
I7 Swapped1:7 Add1+7:6 F7 | summed 11
Make3 I8 Swapped3:8 A3<8 F8 | string yx
F3 F6 F1 -
i90 i100 I11 i120 i130 I14 Swapped11:14 a120<100 a130<90 | tracked swapped 43
i150 i160 I17 A17<14 a150<120 a160<130 Take17 a90<160 F17 f160 f150 | tracked take 3
F14 f130 f120 F11 f100 f90 -
i180 i190 i200 i210 i220 i230 a200<190 a210<180 | duo swapped 21
i240 i250 a240<200 a250<210 a180<250 f250 f240 | duo take 1
i260 i270 a260<180 a270<190 a200<260 a210<270 f270 f260 | duo copied 12
f210 f200 i280 i290 a280<180 a290<190 | duo copy to 12
| intf swapped ba
| intf take a
i300 a300<220 a230<300 f300 | with w2 5 0
f230 f220 f290 f280 f190 f180 ~a ~b -
end
*)
