program TypedPointersApart;

{$APPTYPE CONSOLE}

// Typed pointer types of one target declared apart, which dcc64 37.0 gives to each other only under {$T+} (TO-DO-PAS
// "Native Pascal: E2010 for Typed Pointers of One Target Declared Apart"); dcc64's lines.

type
  PA = ^Integer;
  PB = PInteger;
  PC = type PInteger;
  PL = ^Longint;
  TRec = record
    X: Integer;
  end;
  PRec = ^TRec;
  PRec2 = ^TRec;
  TObj = object
    X: Integer;
  end;
  TObj2 = object(TObj)
    Y: Integer;
  end;
  PObj = ^TObj;
  PObj2 = ^TObj2;

procedure TakeNative(P: PNativeInt);
begin
end;

procedure TakeA(P: PA);
begin
end;

procedure TakeConst(const P: PInteger);
begin
end;

function Get(P: PInteger): PA;
begin
  Result := P;
end;

function GetBack(P: PA): PInteger;
begin
  Result := P;
end;

var
  I: Integer;
  N: NativeInt;
  X: PA;
  PI: PInteger;
  B: PB;
  C: PC;
  L: PL;
  Q: ^Integer;
  Q2: ^Integer;
  Q3, Q4: ^Integer;
  V: ^NativeInt;
  R: PRec;
  R2: PRec2;
  P: Pointer;
  O: PObj;
  O2: PObj2;
  S: ^Char;
  PS: PChar;
  BB: ^Byte;
  PBB: PByte;

begin
  PI := @I;
  V := @N;
  X := PI;
  PI := X;
  B := PI;
  PI := B;
  C := PI;
  PI := C;
  L := PI;
  Q := PI;
  PI := Q;
  Q := Q2;
  Q3 := Q4;
  TakeNative(V);
  TakeNative(@N);
  TakeA(PI);
  TakeConst(X);
  R := R2;
  P := X;
  X := P;
  O := O2;
  PS := S;
  S := PS;
  PBB := BB;
  X := PA(PI);
  X := nil;
  {$T+}
  X := PI;
  Q := Q2;
  TakeNative(V);
  R := R2;
  {$T-}
  X := {$T+}PI{$T-};
  X := PI{$T+};
  {$T-}
  X := PI;
  if Get(PI) <> nil then Writeln(GetBack(X)^);
end.
