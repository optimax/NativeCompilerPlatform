program UnsignedOperationNames;

{ An operation's value of a Cardinal, a UInt64 or a NativeUInt named in E2010 and E2014 as dcc64 37.0 names it (TO-DO-PAS
  "Native Pascal: NativeInt and NativeUInt Typed as dcc64 Types Them"): + - * div mod and or xor shl shr's, Succ's and
  Pred's by the signed type of its size, 'Integer' or 'Int64', assigned, passed or as a statement, though its type is
  unsigned (tests\PascalExecution' WideCaseSelectors); a variable's, a typecast's, not's, a sign's, Sqr's and Swap's
  by their types, Abs's of a NativeUInt 'Int64'. Written for these checks. }

{$APPTYPE CONSOLE}

type
  TRec = record X: Integer; end;
  TBigC = 0..4000000000;

var
  N: NativeInt;
  NU: NativeUInt;
  U64: UInt64;
  I64: Int64;
  I: Integer;
  C: Cardinal;
  LW: LongWord;
  UP: UIntPtr;
  SC: TBigC;
  B: Byte;
  R: TRec;

function GetC: Cardinal;
begin
  Result := 1;
end;

procedure Take(X: TRec);
begin
end;

procedure TakeSecond(X: Integer; Y: TRec);
begin
end;

begin
  R := NU div 2;
  R := N div 2;
  R := NU + 1;
  R := NU * 2;
  R := NU mod 2;
  R := NU shr 1;
  R := NU and 1;
  R := U64 div 2;
  R := C div 2;
  R := NU div NU;
  R := NU div U64;
  R := -NU;
  R := not NU;
  R := NU - 1;
  R := UP div 2;
  R := NU div 2 + 1;
  R := NU div C;
  R := C div NU;
  R := NU mod NU;
  R := NU shl 2;
  R := B + B;
  R := C + C;
  R := C - 1;
  R := C and 1;
  R := LW div 2;
  R := SC + 0;
  R := -C;
  R := not C;
  R := C shl 1;
  R := Succ(NU);
  R := Abs(NU);
  R := Sqr(NU);
  R := Sqr(C);
  R := Succ(C);
  R := NU xor 1;
  R := NU or NU;
  R := C or C;
  R := Pred(U64);
  R := NU + C;
  R := GetC + 0;
  R := GetC;
  R := Pred(C);
  R := Pred(NU);
  R := C mod 3;
  R := Pred(SC);
  R := SC * 2;
  R := Cardinal(I);
  R := NativeUInt(I);
  R := Cardinal(I) + 1;
  R := (C + 0);
  R := +C;
  R := (C);
  R := Swap(C);
  R := SC;
  Take(C + 0);
  Take(NU div 2);
  Take(Succ(NU));
  TakeSecond(1, C shl 1);
  Take(C);
  Take(1.5);
  (C + 0);
  (NU div 2);
  (Pred(C));
end.
