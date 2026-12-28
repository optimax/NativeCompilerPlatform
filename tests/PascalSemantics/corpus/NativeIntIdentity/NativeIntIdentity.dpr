program NativeIntIdentity;

{$APPTYPE CONSOLE}

{ NativeInt as Int64 and NativeUInt as UInt64 where dcc64 37.0 takes them as one type on Win64 (TO-DO-PAS "Native Pascal:
  NativeInt as Int64 for var Parameters, Arrays and Overloads, as dcc64's", its probes), each error on dcc64's line: two
  overloads of a routine that differ only by an Int64 and a NativeInt (IntPtr) parameter, a UInt64 and a NativeUInt, a var
  one, an open array's or a TArray's element, or a result, E2004 at the second; a type declared type NativeInt, and PInt64 and
  PNativeInt, are types of their own, overloads of them declared. A NativeInt variable given to a var or out parameter of
  Int64 and back, a NativeUInt to one of UInt64, an array of NativeInt and a single NativeInt to an open array of Int64 and
  back, no error; a type NativeInt, an Int64 to a var UInt64, a NativeInt to a var UInt64 and an Integer to a var NativeInt
  E2033. Last, a TArray<NativeInt> or an array of NativeInt assigned to a TArray<Int64> or given to a value parameter of one,
  and the reverse, and a TArray<NativeInt> given to a var parameter of TArray<Int64>, no error, as dcc64 takes them (TO-DO-PAS
  "Native Pascal: TArray<NativeInt> as TArray<Int64>, as dcc64's"). }

type
  TN = type NativeInt;

procedure P1(A: Int64); overload; begin end;
procedure P1(A: NativeInt); overload; begin end;
procedure P2(A: UInt64); overload; begin end;
procedure P2(A: NativeUInt); overload; begin end;
procedure P3(A: Int64); overload; begin end;
procedure P3(A: TN); overload; begin end;
procedure P4(A: NativeInt); overload; begin end;
procedure P4(A: TN); overload; begin end;
procedure P5(var A: Int64); overload; begin end;
procedure P5(var A: NativeInt); overload; begin end;
procedure P6(const A: array of Int64); overload; begin end;
procedure P6(const A: array of NativeInt); overload; begin end;
procedure P7(A: TArray<Int64>); overload; begin end;
procedure P7(A: TArray<NativeInt>); overload; begin end;
procedure P8(A: IntPtr); overload; begin end;
procedure P8(A: Int64); overload; begin end;
function P9(A: Integer): Int64; overload; begin Result := 0 end;
function P9(A: Integer): NativeInt; overload; begin Result := 0 end;
procedure P10(A: PInt64); overload; begin end;
procedure P10(A: PNativeInt); overload; begin end;

procedure Twice(var X: Int64); begin end;
procedure SetOut(out X: Int64); begin end;
procedure TwiceN(var X: NativeInt); begin end;
procedure TwiceT(var X: TN); begin end;
procedure TwiceU(var X: UInt64); begin end;
procedure TwiceNU(var X: NativeUInt); begin end;
function Sum(const A: array of Int64): Int64; begin Result := 0 end;
procedure Bump(var A: array of Int64); begin end;
function SumN(const A: array of NativeInt): NativeInt; begin Result := 0 end;
procedure TakeD(A: TArray<Int64>); begin end;
procedure GrowD(var A: TArray<Int64>); begin end;

var
  N: NativeInt;
  I: Int64;
  T: TN;
  U: UInt64;
  NU: NativeUInt;
  K: Integer;
  DN: TArray<NativeInt>;
  DI: TArray<Int64>;
  AN: array of NativeInt;
  SN: array[0..2] of NativeInt;

begin
  Twice(N);
  SetOut(N);
  TwiceN(I);
  TwiceU(NU);
  TwiceNU(U);
  Twice(T);
  TwiceT(N);
  TwiceT(I);
  TwiceU(I);
  TwiceU(N);
  TwiceN(K);
  Sum(DN);
  Sum(AN);
  Sum(SN);
  Sum([N, N]);
  Sum(N);
  Bump(DN);
  Bump(N);
  SumN(DI);
  SumN(I);
  DI := DN;
  DI := AN;
  DN := DI;
  TakeD(DN);
  GrowD(DN);
end.
