program NativeIntValues;
{ NativeInt and NativeUInt as HNIR's native integers, nint and nuint, wherever they stand (the user's answer (b) to TO-DO-PAS
  "Native Pascal: C#'s int* and nint as One Type With Pascal's PInteger and NativeInt in Generics"), their values computed as
  dcc64 37.0 computes them as Int64 and UInt64: arithmetic beside an Int64 and a Cardinal, the Int64 overload taken, parameters,
  results, a var parameter, typed constants, a distinct type of NativeInt, a record's fields, a dynamic array's elements and a
  for loop's counter, pointers cast to and from them, variants of them (varInt64, varUInt64), IntToStr, Val and Format, a case
  selector, AtomicIncrement and AtomicExchange, High and Low; with overflow checks on, an overflow of +, of a sign, of Inc and
  of Dec, and with range checks on, a NativeInt beyond an Integer assigned to one. The output is dcc64's but for two lines, as the Language
  Reference's section 16 lists: TypeInfo(NativeInt)'s and TypeInfo(NativeUInt)'s names (dcc64: Int64 UInt64), and TBox<NativeInt>
  and TBox<NativeUInt> generic instances of their own, apart from TBox<Int64> and TBox<UInt64>, each with its class variable
  and named by its own type (dcc64: generic 1 2 TBox<System.Int64> TBox<System.UInt64> 1 TBox<NativeIntValues.TNat>), as C#'s
  Box<nint> is apart from its Box<long>. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.TypInfo, System.Variants;

type
  TBox<T> = class
    class var Count: Integer;
  end;
  TNat = type NativeInt;
  TRec = record
    N: NativeInt;
    U: NativeUInt;
  end;

const
  CN: NativeInt = -5;
  CU: NativeUInt = 18446744073709551615;
  Table: array[0..2] of NativeInt = (1, -2, 3);

function Twice(X: NativeInt): NativeInt;
begin
  Result := X * 2;
end;

function Half(X: NativeUInt): NativeUInt;
begin
  Result := X div 2;
end;

procedure Bump(var X: NativeInt);
begin
  Inc(X);
end;

procedure Over(X: Int64); overload;
begin
  WriteLn('Int64 ', X);
end;

procedure Over(X: Integer); overload;
begin
  WriteLn('Integer ', X);
end;

var
  N, M: NativeInt;
  U: NativeUInt;
  I: Int64;
  C: Cardinal;
  K: Integer;
  T: TNat;
  R: TRec;
  A: TArray<NativeInt>;
  P: Pointer;
  PN: PNativeInt;
  V: Variant;
  S: string;
  Code: Integer;
  Count: Integer;
begin
  N := 5;
  I := N;
  N := I + N;
  Over(N);
  WriteLn('twice ', Twice(N), ' ', Twice(I), ' ', Half(CU));
  Bump(N);
  WriteLn('bump ', N);
  N := -7;
  WriteLn('div ', N div 2, ' ', N mod 3, ' ', N shr 60, ' ', N shl 2, ' ', Abs(N), ' ', -N, ' ', Sqr(N), ' ', not N);
  WriteLn('succ ', Succ(N), ' ', Pred(N), ' ', Odd(N));
  U := High(NativeUInt);
  WriteLn('unsigned ', U, ' ', U shr 1, ' ', U div 3, ' ', U mod 7, ' ', U > 0);
  C := 4000000000;
  N := C;
  WriteLn('card ', N, ' ', N + C);
  T := 9;
  N := T;
  WriteLn('distinct ', T, ' ', N, ' ', CN, ' ', CU, ' ', Table[1]);
  Inc(N, 3); Dec(U, 5);
  WriteLn('incdec ', N, ' ', U);
  R.N := -1; R.U := 2;
  WriteLn('record ', R.N, ' ', R.U, ' ', SizeOf(R), ' ', SizeOf(NativeInt), ' ', SizeOf(NativeUInt));
  SetLength(A, 3);
  for N := 0 to High(A) do A[N] := N * 10;
  M := 0;
  for N := High(A) downto Low(A) do M := M + A[N];
  WriteLn('array ', M, ' ', Length(A));
  P := @M;
  PN := P;
  N := NativeInt(P);
  WriteLn('pointer ', PN^, ' ', NativeInt(PN) = N, ' ', PNativeInt(N)^);
  V := N;
  WriteLn('variant ', VarType(V), ' ', V = N);
  V := U;
  WriteLn('variant ', VarType(V), ' ', V);
  N := 123;
  S := IntToStr(N);
  Val('-456', M, Code);
  WriteLn('text ', S, ' ', M, ' ', Code, ' ', Format('%d', [N]));
  case N of
    123: WriteLn('case 123');
  else
    WriteLn('case else');
  end;
  N := 1;
  AtomicIncrement(N, 4);
  WriteLn('atomic ', N, ' ', AtomicExchange(N, 9), ' ', N);
  WriteLn('bounds ', High(NativeInt), ' ', Low(NativeInt), ' ', High(NativeUInt), ' ', Low(NativeUInt));
  WriteLn('names ', PTypeInfo(TypeInfo(NativeInt))^.Name, ' ', PTypeInfo(TypeInfo(NativeUInt))^.Name, ' ',
    Ord(PTypeInfo(TypeInfo(NativeInt))^.Kind), ' ', GetTypeName(TypeInfo(TNat)));
  {$Q+}
  N := High(NativeInt);
  try
    N := N + 1;
    WriteLn('no overflow ', N);
  except
    on E: EIntOverflow do WriteLn('overflow ', E.Message);
  end;
  N := Low(NativeInt);
  try
    N := -N;
    WriteLn('no overflow ', N);
  except
    on E: EIntOverflow do WriteLn('overflow negated');
  end;
  U := 0;
  try
    Dec(U);
    WriteLn('no overflow ', U);
  except
    on E: EIntOverflow do WriteLn('overflow Dec');
  end;
  N := High(NativeInt);
  try
    Inc(N);
    WriteLn('no overflow ', N);
  except
    on E: EIntOverflow do WriteLn('overflow Inc');
  end;
  {$Q-}
  {$R+}
  N := 5000000000;
  try
    K := N;
    WriteLn('no range ', K);
  except
    on E: ERangeError do WriteLn('range ', E.Message);
  end;
  N := 7;
  K := N;
  WriteLn('in range ', K);
  {$R-}
  Inc(TBox<NativeInt>.Count);
  Inc(TBox<NativeUInt>.Count, 2);
  Count := TBox<Int64>.Count;
  WriteLn('generic ', Count, ' ', TBox<UInt64>.Count, ' ', TBox<NativeInt>.ClassName, ' ', TBox<NativeUInt>.ClassName, ' ',
    TBox<IntPtr>.Count, ' ', TBox<TNat>.ClassName);
end.

(* Output:
Int64 10
twice 20 10 9223372036854775807
bump 11
div -3 -1 15 -28 7 7 49 6
succ -6 -8 TRUE
unsigned 18446744073709551615 9223372036854775807 6148914691236517205 1 TRUE
card 4000000000 8000000000
distinct 9 9 -5 18446744073709551615 -2
incdec 12 18446744073709551610
record -1 2 16 8 8
array 30 3
pointer 30 TRUE 30
variant 20 TRUE
variant 21 18446744073709551610
text 123 -456 0 123
case 123
atomic 5 5 9
bounds 9223372036854775807 -9223372036854775808 18446744073709551615 0
names NativeInt NativeUInt 16 TNat
overflow Integer overflow
overflow negated
overflow Dec
overflow Inc
range Range check error
in range 7
generic 0 0 TBox<System.NativeInt> TBox<System.NativeUInt> 1 TBox<NativeIntValues.TNat>
*)
