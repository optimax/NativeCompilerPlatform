program Win64TypeNames;

{ System's NativeInt, NativeUInt and PChar named in E2010 and E2014 as dcc64 37.0 names them, by the types they are on
  Win64: 'Int64', 'UInt64' and 'PWideChar' (TO-DO-PAS "Native Pascal: NativeInt, NativeUInt and PChar Named as dcc64 Names
  Them"); an alias of them too (IntPtr, UIntPtr, PWideChar, a program's), an open array's element, a typecast's and a
  function's result, a target's and a value's alike; a distinct type of them and a named pointer to them by their own names. }

{$APPTYPE CONSOLE}

type
  TMyInt = NativeInt;
  TMyPC = PChar;
  TDistInt = type NativeInt;
  TRec = record X: Integer; end;
  PNI = ^NativeInt;

var
  NI: NativeInt; NU: NativeUInt; PC: PChar; S: string; R: TRec; MI: TMyInt; MP: TMyPC; DI: TDistInt;
  PA: PAnsiChar; PW: PWideChar; IP: IntPtr; UP: UIntPtr; B: Boolean; P: Pointer; I: Integer;
  A: array of Integer; SA: array[0..2] of NativeInt; PN: PNI; PNInt: PNativeInt;

function GetNI: NativeInt; begin Result := 0; end;
procedure TakeS(X: string); begin end;
procedure TakeR(X: TRec); begin end;
procedure TakeNI(X: NativeInt); begin end;
procedure TakePC(X: PChar); begin end;
procedure TakeOpen(const X: array of NativeInt); begin end;
procedure TakeOpenPC(const X: array of PChar); begin end;

begin
  // E2010, the value's type.
  S := NI;
  S := NU;
  R := NI;
  R := NU;
  R := PC;
  R := MI;
  R := MP;
  R := PW;
  R := IP;
  R := UP;
  B := NI;
  B := PC;
  R := NativeInt(1);
  R := Length(A);
  R := High(A);
  R := SA[0];
  R := GetNI;
  R := PC + 1;
  R := PN^;
  TakeS(NI);
  TakeR(NU);
  TakeR(PC);
  // E2010, the target's type.
  NI := R;
  PC := R;
  NU := R;
  NI := S;
  PC := 1;
  PC := B;
  NI := 'a';
  NU := 1.5;
  TakeNI(S);
  TakePC(R);
  TakeOpen(S);
  TakeOpenPC(S);
  // E2014.
  NI;
  NU;
  PC;
  MI;
  MP;
  IP;
  UP;
  NativeInt(I);
  PChar(P);
  NativeUInt(I);
  SA[0];
  // By their own names.
  R := DI;
  R := PA;
  R := PN;
  R := PNInt;
  DI;
  R := NI + 1;
  NI * 2;
end.
