program NativeIntConcat;
{ Concat of a TArray<NativeInt> and a TArray<Int64>, one array to dcc64 37.0 on Win64 (TO-DO-PAS "Native Pascal: Concat of a
  TArray<NativeInt> and a TArray<Int64>"), as + joins them: the arguments in either order, three of them, an anonymous array of
  NativeInt and a generic dynamic array type's TMy<NativeInt> beside a TArray<Int64>, bracketed lists among them; an empty one
  beside the other gives the other itself, Concat of one the array itself; a chain of Concat and +; TArray<UInt64> and
  TArray<NativeUInt>; TArray<TArray<NativeInt>> and TArray<TArray<Int64>>. The output is dcc64's. }

{$APPTYPE CONSOLE}

type
  TMy<T> = array of T;

procedure Show(const Title: string; const A: TArray<Int64>);
var
  I: Integer;
begin
  Write(Title, ' ', Length(A), ':');
  for I := 0 to High(A) do Write(' ', A[I]);
  WriteLn;
end;

procedure ShowN(const Title: string; const A: TArray<NativeInt>);
var
  I: Integer;
begin
  Write(Title, ' ', Length(A), ':');
  for I := 0 to High(A) do Write(' ', A[I]);
  WriteLn;
end;

var
  DN, EN: TArray<NativeInt>;
  DI, EI: TArray<Int64>;
  AN: array of NativeInt;
  MN: TMy<NativeInt>;
  DU: TArray<UInt64>;
  DNU: TArray<NativeUInt>;
  TN: TArray<TArray<NativeInt>>;
  TI: TArray<TArray<Int64>>;
  X: TArray<Int64>;
  Y: TArray<NativeInt>;
begin
  DN := [1, 2];
  DI := [3, 4];
  AN := [5];
  MN := [6, 7];
  X := Concat(DN, DI);
  Show('NI', X);
  Y := Concat(DI, DN);
  ShowN('IN', Y);
  Show('NIN', Concat(DN, DI, DN));
  Show('IA', Concat(DI, AN));
  Show('AI', Concat(AN, DI));
  Show('IM', Concat(DI, MN));
  ShowN('NL', Concat(DN, [8], DI));
  ShowN('LI', Concat([9], DI, DN));
  X := Concat(DN, EI);
  WriteLn(Pointer(X) = Pointer(DN));
  Y := Concat(EN, DI);
  WriteLn(Pointer(Y) = Pointer(DI));
  X := Concat(DN);
  WriteLn(Pointer(X) = Pointer(DN));
  X := Concat(DN, DI) + DN;
  Show('chain', X);
  X := DI + Concat(DN, EI);
  Show('plus', X);
  DU := [10];
  DNU := [11];
  WriteLn(Length(Concat(DU, DNU)), ' ', Concat(DNU, DU)[1]);
  TN := [DN];
  TI := [DI];
  WriteLn(Length(Concat(TN, TI)), ' ', Concat(TI, TN)[1][0]);
end.

(* Output:
NI 4: 1 2 3 4
IN 4: 3 4 1 2
NIN 6: 1 2 3 4 1 2
IA 3: 3 4 5
AI 3: 5 3 4
IM 4: 3 4 6 7
NL 5: 1 2 8 3 4
LI 5: 9 3 4 1 2
TRUE
TRUE
TRUE
chain 6: 1 2 3 4 1 2
plus 4: 3 4 1 2
2 10
2 1
*)
