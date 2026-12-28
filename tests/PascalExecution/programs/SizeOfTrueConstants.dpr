program SizeOfTrueConstants;

{ A true constant of SizeOf of a type parameter in a generic body, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal:
  SizeOf(T) in a True Constant Inside a Generic Body, as dcc64"): a constant of each instance's own value, of SizeOf(T)
  and of SizeOf of a value of T, and of a constant expression made of them (arithmetic, a comparison, Chr, Ord, Abs, Odd,
  Lo, Hi, Succ, Pred, Round, Trunc, typecasts wrapping as dcc64's, in, a string joined with a character), in a generic
  record's method, in the record's own declaration, named through Self, the type, an instance outside the body
  (TBox<Integer>.RC 40) and another generic's type parameter (TBox<U>.RC), in a generic class's method and in a generic
  method; an Int64, as dcc64 types SizeOf
  where it is no constant of the program (an overload of Int64 taken, a Variant of varInt64, SizeOf of it 8), but where
  it is SizeOf of a type of its own (a constant of 4 for SizeOf(Integer)). Its expected output is dcc64's. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Variants;

type
  TBox<T> = record
    V: T;
    const RC = SizeOf(T) * 10;
    procedure Numbers;
    procedure Others;
    procedure Types;
    procedure Wraps;
    function Parts: string;
  end;

  TObj<T: class> = record
    procedure Run;
  end;

  TCls<T> = class
    function Sized: Integer;
    procedure Others;
  end;

  TUtil = class
    class function Tripled<T>: Integer; static;
    class function Boxed<U>: Integer; static;
  end;

procedure Show(X: Integer); overload;
begin
  WriteLn('  Show(Integer) ', X);
end;

procedure Show(X: Int64); overload;
begin
  WriteLn('  Show(Int64) ', X);
end;

procedure TBox<T>.Numbers;
const
  K = SizeOf(T);
  M = K * 2;
  M1 = M + 1;
  Big = SizeOf(T) > 4;
  Both = SizeOf(T) + SizeOf(Integer);
  Square = SizeOf(T) * SizeOf(T);
  OfValue = SizeOf(V);
  Shifted = 1 shl K;
  Divided = 100 div K;
  Mixed = K * K - K;
  Between = (K > 2) and (K < 10);
  Zero = K - K;
  Safe = 10 div (Zero + 1);
begin
  WriteLn('-- numbers');
  WriteLn(K, ' ', M, ' ', M1, ' ', Big, ' ', Both, ' ', Square, ' ', OfValue);
  WriteLn(Shifted, ' ', Divided, ' ', Mixed, ' ', Between, ' ', Safe, ' ', RC);
  WriteLn(K mod 3, ' ', K xor 1, ' ', Succ(K), ' ', Pred(K));
end;

procedure TBox<T>.Others;
const
  K = SizeOf(T);
  C = Chr(K + 64);
  X = 'x' + Chr(K + 64);
  A = Abs(-K);
  O = Odd(K);
  L = Lo(K + 256);
  H = Hi(K * 256);
  R = Round(K / 3);
  U = Trunc(K * 1.5);
  F = K / 2;
  E = -K;
  B = K in [1, 4];
  P = Pi * K;
  N = Length('abc') + K;
  I = Integer(K > 4);
  W = Word(K);
  I64 = Int64(K) * 1000000000000;
  Sc = Succ(K);
  Pr = Pred(K);
  Hb = High(Byte) - K;
  Od = Ord(K > 1);
  CC = C;
begin
  WriteLn('-- others');
  WriteLn(C, ' ', X, ' ', A, ' ', O, ' ', L, ' ', H, ' ', R, ' ', U, ' ', F:0:1, ' ', E);
  WriteLn(B, ' ', P:0:3, ' ', N, ' ', I, ' ', W, ' ', I64, ' ', Sc, ' ', Pr, ' ', Hb, ' ', Od, ' ', CC);
end;

procedure TBox<T>.Types;
const
  K = SizeOf(T);
  K2 = K * 2;
  KB = Byte(K);
var
  Held: Variant;
begin
  WriteLn('-- types');
  Show(K);
  Show(K2);
  Show(SizeOf(T));
  Show(SizeOf(V));
  Held := K;
  WriteLn(SizeOf(K), ' ', SizeOf(K2), ' ', SizeOf(KB), ' ', SizeOf(SizeOf(T)), ' ', VarTypeAsText(VarType(Held)));
  Held := SizeOf(T);
  WriteLn(VarTypeAsText(VarType(Held)));
end;

procedure TBox<T>.Wraps;
const
  K = SizeOf(T);
  C = Chr(K + 300);
  B = Byte(K * 100);
  S = ShortInt(K * 40);
begin
  WriteLn('-- wraps ', Ord(C), ' ', B, ' ', S, ' ', Self.RC, ' ', TBox<T>.RC);
end;

function TBox<T>.Parts: string;
const
  N = SizeOf(T);
var
  I: Integer;
begin
  Result := '';
  for I := 1 to N do Result := Result + '.';
end;

procedure TObj<T>.Run;
const
  N = SizeOf(T) + 1;
begin
  WriteLn('-- TObj ', N);
end;

function TCls<T>.Sized: Integer;
const
  C = SizeOf(T) + 100;
begin
  Result := C;
end;

procedure TCls<T>.Others;
const
  K = TBox<T>.RC + 1;
begin
  WriteLn('-- TCls ', TBox<T>.RC, ' ', TBox<Integer>.RC, ' ', K);
end;

class function TUtil.Tripled<T>: Integer;
const
  N = SizeOf(T) * 3;
begin
  Result := N;
end;

class function TUtil.Boxed<U>: Integer;
begin
  Result := TBox<U>.RC;
end;

procedure Plain;
const
  K = SizeOf(Integer);
var
  Held: Variant;
begin
  WriteLn('-- plain');
  Show(K);
  Held := K;
  WriteLn(SizeOf(K), ' ', VarTypeAsText(VarType(Held)));
end;

var
  BI: TBox<Integer>;
  BB: TBox<Byte>;
  BS: TBox<string>;
  BX: TBox<Extended>;
  OO: TObj<TObject>;
  CI: TCls<Int64>;
begin
  try
    WriteLn('== TBox<Integer>');
    BI.Numbers;
    BI.Others;
    BI.Types;
    WriteLn('== TBox<Byte>');
    BB.Numbers;
    BB.Others;
    BB.Types;
    WriteLn('== TBox<string>');
    BS.Numbers;
    BS.Others;
    BS.Types;
    WriteLn('== TBox<Extended>');
    BX.Numbers;
    WriteLn('== others');
    BI.Wraps;
    BS.Wraps;
    WriteLn(TBox<Integer>.RC, ' ', TBox<string>.RC, ' ', BI.RC, ' ', BB.RC, ' ', TBox<Word>.RC);
    WriteLn(BI.Parts, ' ', BB.Parts, ' ', BS.Parts);
    OO.Run;
    CI := TCls<Int64>.Create;
    WriteLn(CI.Sized);
    CI.Others;
    CI.Free;
    WriteLn(TUtil.Tripled<Word>, ' ', TUtil.Tripled<Double>, ' ', TUtil.Boxed<Word>, ' ', TUtil.Boxed<string>);
    Plain;
  except
    on X: Exception do WriteLn(X.ClassName, ': ', X.Message);
  end;
end.

(* Output:
== TBox<Integer>
-- numbers
4 8 9 FALSE 8 16 4
16 25 12 TRUE 10 40
1 5 5 3
-- others
D xD 4 FALSE 4 4 1 6 2.0 -4
TRUE 12.566 7 0 4 4000000000000 5 3 251 1 D
-- types
  Show(Int64) 4
  Show(Int64) 8
  Show(Int64) 4
  Show(Int64) 4
8 8 1 8 Int64
Int64
== TBox<Byte>
-- numbers
1 2 3 FALSE 5 1 1
2 100 0 FALSE 10 10
1 0 2 0
-- others
A xA 1 TRUE 1 1 0 1 0.5 -1
TRUE 3.142 4 0 1 1000000000000 2 0 254 0 A
-- types
  Show(Int64) 1
  Show(Int64) 2
  Show(Int64) 1
  Show(Int64) 1
8 8 1 8 Int64
Int64
== TBox<string>
-- numbers
8 16 17 TRUE 12 64 8
256 12 56 TRUE 10 80
2 9 9 7
-- others
H xH 8 FALSE 8 8 3 12 4.0 -8
FALSE 25.133 11 1 8 8000000000000 9 7 247 1 H
-- types
  Show(Int64) 8
  Show(Int64) 16
  Show(Int64) 8
  Show(Int64) 8
8 8 1 8 Int64
Int64
== TBox<Extended>
-- numbers
8 16 17 TRUE 12 64 8
256 12 56 TRUE 10 80
2 9 9 7
== others
-- wraps 304 144 -96 40 40
-- wraps 308 32 64 80 80
40 80 40 10 20
.... . ........
-- TObj 9
108
-- TCls 80 40 81
6 24 20 80
-- plain
  Show(Integer) 4
4 Cardinal
*)
