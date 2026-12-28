program AtomicNarrowIntegers;
{ AtomicIncrement, AtomicDecrement, AtomicExchange and AtomicCmpExchange of 8- and 16-bit integers, as dcc64 37.0's (TO-DO-PAS
  "Native Pascal: AtomicCmpExchange of a Type Parameter and of 8- and 16-bit Integers"): the new value of an increment and a
  decrement, wrapped in its type (a Byte's 250 + 10 is 4, a ShortInt's 120 + 10 is -126), the old value of an exchange,
  AtomicCmpExchange's store only where the target held the comparand and its fourth argument whether it stored; an array's
  element and a record's field beside others, which keep their values; System.SyncObjs' TInterlocked.CompareExchange of a
  Boolean beside other Booleans. In the main block and in a routine. The output is dcc64 37.0's. }

{$APPTYPE CONSOLE}

uses
  System.SyncObjs;

type
  TBytes4 = record
    A, B, C, D: Byte;
  end;

  TFlags = record
    F1, F2, F3: Boolean;
  end;

var
  B: Byte;
  SI: ShortInt;
  W: Word;
  SM: SmallInt;
  Ok: Boolean;

procedure Run;
var
  R: TBytes4;
  A: array[0..2] of Word;
  I: Integer;
  F: TFlags;
  Done: Boolean;
begin
  R.A := 1;
  R.B := 2;
  R.C := 255;
  R.D := 4;
  WriteLn('field inc ', AtomicIncrement(R.C), ' ', R.A, R.B, R.C, R.D);
  WriteLn('field dec ', AtomicDecrement(R.B, 3), ' ', R.A, ' ', R.B, ' ', R.C, R.D);
  WriteLn('field cmp ', AtomicCmpExchange(R.D, 9, 4), ' ', R.A, R.B, R.C, R.D);
  for I := 0 to 2 do
    A[I] := I * 1000;
  I := 1;
  WriteLn('element inc ', AtomicIncrement(A[I], 65000), ' ', A[0], ' ', A[1], ' ', A[2]);
  WriteLn('element xchg ', AtomicExchange(A[I + 1], 7), ' ', A[0], ' ', A[1], ' ', A[2]);
  F.F1 := False;
  F.F2 := True;
  F.F3 := False;
  WriteLn('flag cmp ', TInterlocked.CompareExchange(F.F2, False, True, Done), ' ', Done, ' ', F.F1, F.F2, F.F3);
  WriteLn('flag cmp ', TInterlocked.CompareExchange(F.F3, True, True, Done), ' ', Done, ' ', F.F1, F.F2, F.F3);
  WriteLn('flag cmp ', TInterlocked.CompareExchange(F.F3, True, False), ' ', F.F1, F.F2, F.F3);
end;

begin
  B := 250;
  WriteLn('B inc ', AtomicIncrement(B, 10), ' ', B);
  B := 5;
  WriteLn('B dec ', AtomicDecrement(B, 10), ' ', B);
  B := 5;
  WriteLn('B xchg ', AtomicExchange(B, 7), ' ', B);
  B := 5;
  WriteLn('B cmp ', AtomicCmpExchange(B, 9, 5), ' ', B);
  B := 5;
  WriteLn('B cmp4 ', AtomicCmpExchange(B, 9, 6, Ok), ' ', B, ' ', Ok);
  WriteLn('B cmp4 ', AtomicCmpExchange(B, 9, 5, Ok), ' ', B, ' ', Ok);
  SI := 120;
  WriteLn('SI inc ', AtomicIncrement(SI, 10), ' ', SI);
  SI := -5;
  WriteLn('SI dec ', AtomicDecrement(SI), ' ', SI);
  SI := -5;
  WriteLn('SI cmp ', AtomicCmpExchange(SI, -100, -5), ' ', SI);
  W := 65530;
  WriteLn('W inc ', AtomicIncrement(W, 10), ' ', W);
  W := 5;
  WriteLn('W xchg ', AtomicExchange(W, 70), ' ', W);
  W := 5;
  WriteLn('W cmp ', AtomicCmpExchange(W, 9, 5), ' ', W);
  SM := 32767;
  WriteLn('SM inc ', AtomicIncrement(SM), ' ', SM);
  SM := -32768;
  WriteLn('SM dec ', AtomicDecrement(SM, 2), ' ', SM);
  SM := 5;
  WriteLn('SM cmp ', AtomicCmpExchange(SM, -9, 5), ' ', SM);
  Run;
end.

(* Output:
B inc 4 4
B dec 251 251
B xchg 5 7
B cmp 5 9
B cmp4 5 5 FALSE
B cmp4 5 9 TRUE
SI inc -126 -126
SI dec -6 -6
SI cmp -5 -100
W inc 4 4
W xchg 5 70
W cmp 5 9
SM inc -32768 -32768
SM dec 32766 32766
SM cmp 5 -9
field inc 0 1204
field dec 255 1 255 04
field cmp 4 125509
element inc 464 0 464 2000
element xchg 2000 0 464 7
flag cmp TRUE TRUE FALSEFALSEFALSE
flag cmp FALSE FALSE FALSEFALSEFALSE
flag cmp FALSE FALSEFALSETRUE
*)
