program InitializeFinalizeCounts;
{ Initialize and Finalize with a count (TO-DO-PAS "Native Pascal: Initialize and Finalize With a Count, as dcc64"),
  as dcc64 37.0 compiles them: Count values of the first argument's type from its address on, each initialized or
  finalized as that value alone (a record's fields, then its own Initialize; its own Finalize, then its fields from the
  last), from the first; the place taken before the count, which is cut to an Integer's 32 bits; none for a count of 0;
  neither the place nor the count evaluated for a type that needs neither (H2243). Of a static array's elements, across
  a two-dimensional array's rows, a pointer's memory of GetMem, a dynamic array's and an open array parameter's elements;
  strings, interfaces (their objects destroyed in order), variants, records holding them; counts of a variable, a Byte, a
  Word, an Int64, a function's result; Finalize of a whole var open array parameter, each of its elements. Init and Fin
  are TR's operators, with the record's serial number. Written for these checks; dcc64 37.0's output at -O0 and -O2. }
{$APPTYPE CONSOLE}

uses System.Variants;

type
  TR = record
    V: Integer;
    class operator Initialize(out Dest: TR);
    class operator Finalize(var Dest: TR);
  end;

  TS = record
    S: string;
    R: TR;
  end;

  TTwo = record
    A: TR;
    S: string;
    B: TR;
    class operator Initialize(out Dest: TTwo);
    class operator Finalize(var Dest: TTwo);
  end;

  TObj = class(TInterfacedObject, IInterface)
    N: Integer;
    constructor Create(AN: Integer);
    destructor Destroy; override;
  end;

  PR = ^TR;
  PS = ^TS;
  TStrings = array of string;

var
  Serial: Integer;

class operator TR.Initialize(out Dest: TR);
begin
  Inc(Serial);
  Dest.V := Serial;
  Writeln('  Init ', Serial);
end;

class operator TR.Finalize(var Dest: TR);
begin
  Writeln('  Fin ', Dest.V);
end;

class operator TTwo.Initialize(out Dest: TTwo);
begin
  Writeln('  Two Init ', Dest.A.V, ' ', Dest.B.V);
end;

class operator TTwo.Finalize(var Dest: TTwo);
begin
  Writeln('  Two Fin ', Dest.A.V, ' ', Dest.B.V);
end;

constructor TObj.Create(AN: Integer);
begin
  N := AN;
end;

destructor TObj.Destroy;
begin
  Writeln('  Destroy ', N);
  inherited;
end;

function Count(N: Integer): Integer;
begin
  Writeln('  count ', N);
  Result := N;
end;

function Index(N: Integer): Integer;
begin
  Writeln('  index ', N);
  Result := N;
end;

function Make: TStrings;
begin
  Writeln('  make');
  SetLength(Result, 2);
  Result[0] := 'm';
  Result[1] := 'n';
end;

procedure Open(var OA: array of string);
begin
  Finalize(OA[1], 2);
  Writeln(OA[0], '.', OA[1], '.', OA[2], '.', OA[3]);
end;

procedure OpenAll(var OA: array of string);
begin
  Finalize(OA);
  Writeln(OA[0], '.', OA[1], '.', OA[2], '.', OA[3]);
end;

procedure Whole(var OA: array of TR);
begin
  Writeln('whole');
  Finalize(OA[0], Length(OA));
  Writeln('whole init');
  Initialize(OA[0], Length(OA));
end;

var
  A: array[0..4] of TR;
  S: array[0..3] of string;
  I: array[0..3] of IInterface;
  T: array[0..2] of TS;
  W: array[0..1] of TTwo;
  RA: array[0..2] of TR;
  M: array[0..1, 0..1] of string;
  N: array[0..3] of Integer;
  P: PR;
  Q: PS;
  PStr: ^string;
  K, J: Integer;
  B: Byte;
  L: Int64;
  D: TStrings;
  V: array[0..2] of Variant;
  One: string;
begin
  Writeln('Records');
  for K := 0 to 4 do A[K].V := 100 + K;
  Finalize(A[1], 3);
  Writeln('after fin');
  Initialize(A[1], 2);
  for K := 0 to 4 do Write(' ', A[K].V);
  Writeln;
  Writeln('Strings');
  for K := 0 to 3 do S[K] := Chr(Ord('a') + K) + 'x';
  Finalize(S[1], 2);
  for K := 0 to 3 do Write(' [', S[K], ']');
  Writeln;
  Writeln('Interfaces');
  for K := 0 to 3 do I[K] := TObj.Create(K);
  Finalize(I[0], 3);
  Writeln('after');
  for K := 0 to 3 do Write(' ', Assigned(I[K]));
  Writeln;
  Writeln('Holder');
  T[0].S := 'p';
  T[1].S := 'q';
  T[2].S := 'r';
  Finalize(T[0], 3);
  for K := 0 to 2 do Write(' [', T[K].S, ']');
  Writeln;
  Writeln('Two');
  Finalize(W[0], 2);
  Writeln('init');
  Initialize(W[0], 2);
  Writeln('Pointer');
  GetMem(P, 3 * SizeOf(TR));
  Initialize(P^, 3);
  Writeln('mid');
  Finalize(P^, 3);
  FreeMem(P);
  GetMem(Q, 2 * SizeOf(TS));
  FillChar(Q^, 2 * SizeOf(TS), 0);
  Initialize(Q^, 2);
  Q^.S := 'one';
  Finalize(Q^, 2);
  FreeMem(Q);
  S[0] := 'a'; S[1] := 'b'; S[2] := 'c'; S[3] := 'd';
  PStr := @S[1];
  Finalize(PStr^, 2);
  Writeln(S[0], '.', S[1], '.', S[2], '.', S[3]);
  Writeln('Zero');
  for K := 0 to 4 do A[K].V := 200 + K;
  Finalize(A[0], 0);
  Initialize(A[0], 0);
  Writeln('Counts');
  J := 2;
  Finalize(A[0], J);
  B := 1;
  Finalize(A[2], B);
  L := 1;
  Finalize(A[3], L);
  Finalize(A[Index(4)], Count(1));
  S[0] := 'a'; S[1] := 'b'; S[2] := 'c'; S[3] := 'd';
  Finalize(S[0], Word(65538));
  Writeln(S[0], '.', S[1], '.', S[2], '.', S[3]);
  S[0] := 'a';
  L := 4294967297;
  Finalize(S[0], L);
  Writeln(S[0], '.', S[1], '.', S[2], '.', S[3]);
  Writeln('None');
  N[1] := 1;
  Initialize(N[Index(1)], Count(2));
  Finalize(N[Index(2)], Count(1));
  Writeln(N[1]);
  Writeln('Matrix');
  M[0, 0] := 'p'; M[0, 1] := 'q'; M[1, 0] := 'r'; M[1, 1] := 's';
  Finalize(M[0, 1], 2);
  Writeln(M[0, 0], '.', M[0, 1], '.', M[1, 0], '.', M[1, 1]);
  Writeln('Dynamic');
  SetLength(D, 3);
  D[0] := 'x'; D[1] := 'y'; D[2] := 'z';
  Finalize(D[1], Length(D) - 1);
  Writeln(D[0], '.', D[1], '.', D[2], '.', Length(D));
  D := Make;
  Finalize(D[0], 2);
  Writeln(Length(D), '[', D[0], D[1], ']');
  D := nil;
  Writeln('Open');
  S[0] := 'a'; S[1] := 'b'; S[2] := 'c'; S[3] := 'd';
  Open(S);
  S[1] := 'b'; S[2] := 'c';
  OpenAll(S);
  Whole(RA);
  Writeln('Variants');
  V[0] := 1; V[1] := 'two'; V[2] := 3.5;
  Finalize(V[0], 2);
  Writeln(VarIsEmpty(V[0]), VarIsEmpty(V[1]), VarIsEmpty(V[2]));
  Writeln('One');
  One := 'kept';
  Finalize(One, 1);
  Writeln('[', One, ']');
  Writeln('end');
end.
(* Output:
  Init 1
  Init 2
  Init 3
  Init 4
  Init 5
  Init 6
  Init 7
  Init 8
  Init 9
  Init 10
  Two Init 9 10
  Init 11
  Init 12
  Two Init 11 12
  Init 13
  Init 14
  Init 15
Records
  Fin 101
  Fin 102
  Fin 103
after fin
  Init 16
  Init 17
 100 16 17 103 104
Strings
 [ax] [] [] [dx]
Interfaces
  Destroy 0
  Destroy 1
  Destroy 2
after
 FALSE FALSE FALSE TRUE
Holder
  Fin 6
  Fin 7
  Fin 8
 [] [] []
Two
  Two Fin 9 10
  Fin 10
  Fin 9
  Two Fin 11 12
  Fin 12
  Fin 11
init
  Init 18
  Init 19
  Two Init 18 19
  Init 20
  Init 21
  Two Init 20 21
Pointer
  Init 22
  Init 23
  Init 24
mid
  Fin 22
  Fin 23
  Fin 24
  Init 25
  Init 26
  Fin 25
  Fin 26
a...d
Zero
Counts
  Fin 200
  Fin 201
  Fin 202
  Fin 203
  index 4
  count 1
  Fin 204
..c.d
..c.d
None
1
Matrix
p...s
Dynamic
x...3
  make
2[]
Open
a...d
...
whole
  Fin 13
  Fin 14
  Fin 15
whole init
  Init 27
  Init 28
  Init 29
Variants
TRUETRUEFALSE
One
[]
end
  Fin 200
  Fin 201
  Fin 202
  Fin 203
  Fin 204
  Destroy 3
  Fin 6
  Fin 7
  Fin 8
  Two Fin 18 19
  Fin 19
  Fin 18
  Two Fin 20 21
  Fin 21
  Fin 20
  Fin 27
  Fin 28
  Fin 29
*)
