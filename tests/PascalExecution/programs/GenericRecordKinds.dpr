program GenericRecordKinds;
{ Generic records of the other kinds, which npas lowers once as templates (TO-DO-PAS "Native Pascal: Generic Records' Other Kinds
  and Their Last Methods as Templates"; Documents/architecture/generics-v1-draft.md, section 12.11, item 2's part 3): packed
  records, records under the switches $A2 and $A4 and declared end align 16, at arguments whose instances the struct's natural layout puts
  where Delphi does and at others, their sizes and their fields' offsets, held in a record and in a static array; generic records
  nested in a class and in a record; one with a nested type and a constant, a method using the type; fields of TArray<T>, array of
  T and ^T; class constructors and destructors; class variables of a closed type, of the type parameter, of a string and of a
  managed record, read and written by the record's methods, through a class property and from outside, each instance's its own;
  and generic records with a variant part, which npas still specializes, their sizes and their fields' offsets as dcc64 lays out
  a generic record's, otherwise than a record's that is not generic. dcc64 37.0's output. Written for these checks. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  TThree = record
    X, Y, Z: Byte;
  end;

  TManaged = record
    N: Integer;
    class operator Initialize(out Dest: TManaged);
    class operator Finalize(var Dest: TManaged);
  end;

  TPk<T> = packed record
    A: Byte;
    B: T;
    C: Word;
    procedure Fill(const X: T);
    function Second: T;
  end;

{$A2}
  TA2<T> = record
    A: Byte;
    B: T;
    C: Integer;
    procedure Swap(var X: T);
  end;
{$A4}
  TA4<T> = record
    A: Byte;
    B: T;
    C: Int64;
    function Get: T;
  end;
{$A8}
  TAl<T> = record
    A: T;
    B: Byte;
    function Get: T;
  end align 16;

  TOuter = class
  type
    TInner<T> = record
      X: T;
      function Get: T;
      procedure Put(const V: T);
    end;
  end;

  TRec = record
  type
    TCell<T> = record
      V: T;
      N: Integer;
      function Twice: Integer;
    end;
  end;

  TNested<T> = record
  type
    TKind = (kOne, kTwo);
  const
    Limit = 3;
  var
    Item: T;
    function Kind: TKind;
    function Item2: T;
  end;

  TLinked<T> = record
    Items: TArray<T>;
    Count: Integer;
    P: ^T;
    procedure Add(const X: T);
    function Last: T;
    procedure Point(I: Integer);
    function Pointed: T;
  end;

  TDynOf<T> = record
    List: array of T;
    function Len: Integer;
  end;

  TCtor<T> = record
    A: T;
    class constructor Create;
    class destructor Destroy;
    function Get: T;
  end;

  THolder = record
    C: Byte;
    P: TPk<Byte>;
    D: Byte;
  end;

  TCounter<T> = record
    Item: T;
    class var Count: Integer;
    class var Last: T;
    class var Name: string;
    class var Held: TManaged;
    class constructor Create;
    class destructor Destroy;
    procedure Keep(const X: T);
    class function Total: Integer; static;
    class procedure Reset; static;
    function Remembered: T;
    class property Counted: Integer read Count write Count;
  end;

  TPlain<T> = record
    A: T;
    class var Made: Integer;
    constructor Create(const X: T);
    function Doubled: Integer;
  end;

  TShape<T> = record
    Tag: T;
    case Kind: Byte of
      0: (Radius: Double);
      1: (Width, Height: Integer);
      2: (Letter: AnsiChar; Code: Word);
  end;

  TVal<T> = record
    Name: T;
    case Integer of
      0: (I: Int64);
      1: (C: AnsiChar);
      2: (Bytes: array[0..3] of Byte);
    end;

  TBox<T> = record
    A: T;
    case Integer of
      0: (B: Byte;
          case Integer of
            0: (J: Int64; K: Byte));
      1: (W: Word);
  end;

class operator TManaged.Initialize(out Dest: TManaged);
begin
  Dest.N := 0;
  WriteLn('Initialize TManaged');
end;

class operator TManaged.Finalize(var Dest: TManaged);
begin
  WriteLn('Finalize TManaged ', Dest.N);
end;

procedure TPk<T>.Fill(const X: T);
begin
  A := 7;
  B := X;
  C := 9;
end;

function TPk<T>.Second: T;
begin
  Result := B;
end;

procedure TA2<T>.Swap(var X: T);
var
  K: T;
begin
  K := B;
  B := X;
  X := K;
end;

function TA4<T>.Get: T;
begin
  Result := B;
end;

function TAl<T>.Get: T;
begin
  Result := A;
end;

function TOuter.TInner<T>.Get: T;
begin
  Result := X;
end;

procedure TOuter.TInner<T>.Put(const V: T);
begin
  X := V;
end;

function TRec.TCell<T>.Twice: Integer;
begin
  Result := N * 2;
end;

function TNested<T>.Kind: TKind;
begin
  Result := kTwo;
end;

function TNested<T>.Item2: T;
begin
  Result := Item;
end;

procedure TLinked<T>.Add(const X: T);
begin
  SetLength(Items, Count + 1);
  Items[Count] := X;
  Inc(Count);
end;

function TLinked<T>.Last: T;
begin
  Result := Items[Count - 1];
end;

procedure TLinked<T>.Point(I: Integer);
begin
  P := @Items[I];
end;

function TLinked<T>.Pointed: T;
begin
  Result := P^;
end;

function TDynOf<T>.Len: Integer;
begin
  Result := Length(List);
end;

class constructor TCtor<T>.Create;
begin
  WriteLn('class constructor of ', SizeOf(T));
end;

class destructor TCtor<T>.Destroy;
begin
  WriteLn('class destructor of ', SizeOf(T));
end;

function TCtor<T>.Get: T;
begin
  Result := A;
end;

class constructor TCounter<T>.Create;
begin
  Count := 100;
  Name := 'counter of ' + IntToStr(SizeOf(T));
  Held.N := SizeOf(T);
  WriteLn('class constructor ', Name);
end;

class destructor TCounter<T>.Destroy;
begin
  WriteLn('class destructor ', Name, ' ', Count);
end;

procedure TCounter<T>.Keep(const X: T);
begin
  Item := X;
  Last := X;
  Inc(Count);
end;

class function TCounter<T>.Total: Integer;
begin
  Result := Count;
end;

class procedure TCounter<T>.Reset;
begin
  Count := 0;
end;

function TCounter<T>.Remembered: T;
begin
  Result := Last;
end;

constructor TPlain<T>.Create(const X: T);
begin
  A := X;
  Inc(Made);
end;

function TPlain<T>.Doubled: Integer;
begin
  Result := Made * 2;
end;

function Off(Base, Field: Pointer): Integer;
begin
  Result := NativeInt(Field) - NativeInt(Base);
end;

procedure RunKinds;
var
  P1: TPk<Byte>; P3: TPk<TThree>; P4: TPk<Integer>; PS: TPk<string>; PB: TPk<Boolean>;
  T3: TThree;
  A2: TA2<Word>; A2b: TA2<Byte>; A4: TA4<Integer>; A4b: TA4<Byte>;
  L1: TAl<Int64>; L2: TAl<Integer>;
  I1: TOuter.TInner<Integer>; I2: TOuter.TInner<string>;
  C1: TRec.TCell<Double>;
  N1: TNested<Integer>;
  K1: TLinked<Integer>; K2: TLinked<string>; K3: TLinked<TThree>;
  D1: TDynOf<Byte>;
  R1: TCtor<Integer>;
  H: THolder;
  W: Word; B: Byte;
  Arr: array[0..2] of TPk<Byte>;
begin
  P1.Fill(5);
  WriteLn('Pk<Byte> ', SizeOf(P1), ' ', P1.A, ' ', P1.Second, ' ', P1.C, ' ', Off(@P1, @P1.B), ' ', Off(@P1, @P1.C));
  T3.X := 1; T3.Y := 2; T3.Z := 3;
  P3.Fill(T3);
  WriteLn('Pk<TThree> ', SizeOf(P3), ' ', P3.Second.Z, ' ', P3.C, ' ', Off(@P3, @P3.C));
  P4.Fill(-4);
  WriteLn('Pk<Integer> ', SizeOf(P4), ' ', P4.Second, ' ', P4.C, ' ', Off(@P4, @P4.C));
  PS.Fill('packed');
  WriteLn('Pk<string> ', PS.Second, ' ', PS.C);
  PB.Fill(True);
  WriteLn('Pk<Boolean> ', SizeOf(PB), ' ', PB.Second, ' ', Off(@PB, @PB.C));
  A2.A := 1; A2.B := 300; A2.C := 5; W := 400;
  A2.Swap(W);
  WriteLn('A2<Word> ', SizeOf(A2), ' ', A2.B, ' ', W, ' ', Off(@A2, @A2.C));
  A2b.B := 3; B := 4;
  A2b.Swap(B);
  WriteLn('A2<Byte> ', SizeOf(A2b), ' ', A2b.B, ' ', B, ' ', Off(@A2b, @A2b.C));
  A4.B := 44; A4.C := 1;
  WriteLn('A4<Integer> ', SizeOf(A4), ' ', A4.Get, ' ', Off(@A4, @A4.C));
  A4b.B := 45;
  WriteLn('A4<Byte> ', SizeOf(A4b), ' ', A4b.Get, ' ', Off(@A4b, @A4b.C));
  L1.A := 1234567890123; L1.B := 1;
  WriteLn('Al<Int64> ', SizeOf(L1), ' ', L1.Get, ' ', Off(@L1, @L1.B));
  L2.A := 77;
  WriteLn('Al<Integer> ', SizeOf(L2), ' ', L2.Get, ' ', Off(@L2, @L2.B));
  I1.Put(11); I2.Put('inner');
  WriteLn('Inner ', I1.Get, ' ', I2.Get, ' ', SizeOf(I2));
  C1.V := 1.5; C1.N := 21;
  WriteLn('Cell ', C1.Twice, ' ', C1.V:0:1);
  N1.Item := 5;
  WriteLn('Nested ', Ord(N1.Kind), ' ', N1.Item2, ' ', TNested<Integer>.Limit);
  K1.Count := 0; K2.Count := 0; K3.Count := 0;
  K1.Add(1); K1.Add(2); K1.Add(3);
  K1.Point(1);
  WriteLn('Linked<Integer> ', K1.Count, ' ', K1.Last, ' ', K1.Pointed, ' ', Length(K1.Items));
  K2.Add('a'); K2.Add('b');
  K2.Point(0);
  WriteLn('Linked<string> ', K2.Count, ' ', K2.Last, ' ', K2.Pointed);
  K3.Add(T3);
  K3.Point(0);
  WriteLn('Linked<TThree> ', K3.Last.Y, ' ', K3.Pointed.Z);
  SetLength(D1.List, 4);
  WriteLn('DynOf ', D1.Len);
  R1.A := 3;
  WriteLn('Ctor ', R1.Get);
  H.C := 1; H.P.Fill(2); H.D := 3;
  WriteLn('Holder ', SizeOf(H), ' ', Off(@H, @H.P), ' ', Off(@H, @H.D), ' ', H.P.Second, ' ', H.D);
  Arr[1].Fill(6);
  WriteLn('Array ', SizeOf(Arr), ' ', Arr[1].Second, ' ', Off(@Arr[0], @Arr[1]));
end;

procedure RunClassVars;
var
  A, B: TCounter<Integer>;
  S: TCounter<string>;
  P, Q: TPlain<Byte>;
  R: TPlain<Double>;
begin
  A.Keep(1);
  B.Keep(2);
  WriteLn('Integer ', TCounter<Integer>.Total, ' ', A.Remembered, ' ', TCounter<Integer>.Count, ' ', TCounter<Integer>.Last);
  S.Keep('one');
  S.Keep('two');
  WriteLn('string ', TCounter<string>.Total, ' ', S.Remembered, ' ', TCounter<string>.Name, ' ', TCounter<string>.Held.N);
  TCounter<Integer>.Reset;
  WriteLn('reset ', TCounter<Integer>.Total, ' ', TCounter<string>.Total);
  TCounter<Integer>.Counted := 7;
  WriteLn('property ', TCounter<Integer>.Counted, ' ', A.Total);
  TCounter<string>.Last := 'set outside';
  WriteLn('outside ', S.Remembered);
  P := TPlain<Byte>.Create(1);
  Q := TPlain<Byte>.Create(2);
  R := TPlain<Double>.Create(1.5);
  WriteLn('plain ', TPlain<Byte>.Made, ' ', P.Doubled, ' ', R.Doubled, ' ', Q.A, ' ', R.A:0:1);
end;

procedure RunVariants;
var
  S1: TShape<Byte>; S2: TShape<string>; S4: TShape<Integer>;
  V1: TVal<Byte>; V8: TVal<Int64>;
  B1: TBox<Byte>; B8: TBox<Int64>;
begin
  S1.Tag := 1; S1.Kind := 1; S1.Width := 3; S1.Height := 4;
  WriteLn('Shape<Byte> ', SizeOf(S1), ' ', Off(@S1, @S1.Kind), ' ', Off(@S1, @S1.Radius), ' ', Off(@S1, @S1.Width), ' ', Off(@S1, @S1.Height), ' ',
    Off(@S1, @S1.Letter), ' ', Off(@S1, @S1.Code), ' ', S1.Width * S1.Height);
  S2.Tag := 'circle'; S2.Kind := 0; S2.Radius := 2.5;
  WriteLn('Shape<string> ', SizeOf(S2), ' ', Off(@S2, @S2.Kind), ' ', Off(@S2, @S2.Radius), ' ', Off(@S2, @S2.Letter), ' ', Off(@S2, @S2.Code), ' ',
    S2.Tag, ' ', S2.Radius:0:1);
  S4.Tag := 4; S4.Kind := 2; S4.Letter := 'x'; S4.Code := 513;
  WriteLn('Shape<Integer> ', SizeOf(S4), ' ', Off(@S4, @S4.Kind), ' ', Off(@S4, @S4.Radius), ' ', Off(@S4, @S4.Letter), ' ', Off(@S4, @S4.Code), ' ',
    S4.Letter, ' ', S4.Code);
  FillChar(V1, SizeOf(V1), 0);
  FillChar(V8, SizeOf(V8), 0);
  V1.Name := 7; V1.I := $0102030405060708;
  WriteLn('Val<Byte> ', SizeOf(V1), ' ', Off(@V1, @V1.I), ' ', Off(@V1, @V1.C), ' ', Off(@V1, @V1.Bytes), ' ', V1.Bytes[0], ' ', Ord(V1.C));
  V8.Name := 8; V8.I := 258;
  WriteLn('Val<Int64> ', SizeOf(V8), ' ', Off(@V8, @V8.I), ' ', Off(@V8, @V8.C), ' ', Off(@V8, @V8.Bytes), ' ', V8.Bytes[1]);
  B1.A := 1; B1.B := 2; B1.J := 3; B1.K := 4;
  WriteLn('Box<Byte> ', SizeOf(B1), ' ', Off(@B1, @B1.B), ' ', Off(@B1, @B1.J), ' ', Off(@B1, @B1.K), ' ', Off(@B1, @B1.W), ' ', B1.J + B1.K);
  B8.A := 1; B8.W := 600;
  WriteLn('Box<Int64> ', SizeOf(B8), ' ', Off(@B8, @B8.B), ' ', Off(@B8, @B8.J), ' ', Off(@B8, @B8.K), ' ', Off(@B8, @B8.W), ' ', B8.W);
end;

begin
  try
    WriteLn('start');
    RunKinds;
    RunClassVars;
    RunVariants;
    WriteLn('end');
  except
    on E: Exception do WriteLn(E.ClassName, ': ', E.Message);
  end;
end.

(* Output:
class constructor of 4
Initialize TManaged
class constructor counter of 4
Initialize TManaged
class constructor counter of 8
start
Pk<Byte> 4 7 5 9 1 2
Pk<TThree> 6 3 9 4
Pk<Integer> 7 -4 9 5
Pk<string> packed 9
Pk<Boolean> 4 TRUE 2
A2<Word> 8 400 300 4
A2<Byte> 6 4 3 2
A4<Integer> 16 44 8
A4<Byte> 12 45 4
Al<Int64> 16 1234567890123 8
Al<Integer> 16 77 4
Inner 11 inner 8
Cell 42 1.5
Nested 1 5 3
Linked<Integer> 3 3 2 3
Linked<string> 2 b a
Linked<TThree> 2 3
DynOf 4
Ctor 3
Holder 6 1 5 2 3
Array 12 6 4
Integer 102 2 102 2
string 102 two counter of 8 8
reset 0 102
property 7 7
outside set outside
plain 2 4 2 2 1.5
Shape<Byte> 16 4 8 8 12 5 6 12
Shape<string> 24 8 16 9 10 circle 2.5
Shape<Integer> 16 4 8 5 6 x 513
Val<Byte> 16 8 4 4 0 0
Val<Int64> 16 8 8 8 1
Box<Byte> 24 4 8 16 4 7
Box<Int64> 32 8 16 24 8 600
end
class destructor counter of 8 102
Finalize TManaged 8
class destructor counter of 4 7
Finalize TManaged 4
class destructor of 4
*)
