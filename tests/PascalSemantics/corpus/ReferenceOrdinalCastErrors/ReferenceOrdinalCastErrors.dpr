program ReferenceOrdinalCastErrors;
{ Typecasts between references and ordinals (TO-DO-PAS "Native Pascal: E2089 for Integers Cast to Strings and
  Procedural Values"), with dcc64 37.0's diagnostics on its lines: a pointer, a dynamic array or a plain procedural type
  and an ordinal of any size and kind are taken, both ways; a long string, an interface or a method reference (reference
  to) only with an ordinal of 8 bytes, and of a variable, a typed constant or an expression only, not of a true constant;
  a method pointer (of object) with none, E2089 for the others. A procedural value cast to an ordinal is its call: a
  procedure's E2089, a function's its result's typecast. As a place or a var argument, such a typecast reported E2089 or
  E2035 reports nothing more, one of another size E2064 or E2197. nil and a constant pointer cast to an ordinal, and a
  constant character to a PChar, are taken. Written for these checks. }

{$APPTYPE CONSOLE}

type
  TE = (e0, e1, e2);
  TBig = 0..$FFFFFFFFFF;
  TS7 = string[7];
  TArr = array of Integer;
  TProc = procedure;
  TProcP = procedure(X: Integer);
  TFuncI = function: Integer;
  TFuncS = function: string;
  TMeth = procedure of object;
  TRef = reference to procedure;
  TRefF = reference to function: Integer;

const
  CNI = NativeInt(5);
  CStr = 'abc';
  TNI: NativeInt = 5;
  TStr: string = 'abc';

function GetProc: TProc;
begin
  Result := nil;
end;

function GetRef: TRef;
begin
  Result := nil;
end;

procedure SetI(var X: Integer);
begin
end;

procedure SetNI(var X: NativeInt);
begin
end;

var
  S8: ShortInt; U8: Byte; U16: Word; S32: Integer; U32: Cardinal; S64: Int64; U64: UInt64; NI: NativeInt; Big: TBig;
  C: Char; AC: AnsiChar; B: Boolean; LB: LongBool; E: TE;
  S: string; AS_: AnsiString; WS: WideString; RS: RawByteString; US: UTF8String; SS: ShortString; S7: TS7;
  A: TArr; Pr: TProc; PP: TProcP; FI: TFuncI; FS: TFuncS; M: TMeth; R: TRef; RF: TRefF;
  P: Pointer; PC: PChar; II: IInterface;

begin
  S := string(S32);
  AS_ := AnsiString(U16);
  WS := WideString(S8);
  RS := RawByteString(U32);
  US := UTF8String(U8);
  S := string(NI);
  AS_ := AnsiString(U64);
  WS := WideString(S64);
  S := string(Big);
  S32 := Integer(S);
  U16 := Word(AS_);
  U32 := Cardinal(WS);
  NI := NativeInt(S);
  S64 := Int64(AS_);
  U64 := UInt64(WS);
  NI := NativeInt(RS);
  SS := ShortString(NI);
  S64 := Int64(SS);
  S7 := TS7(S64);
  S64 := Int64(S7);
  A := TArr(S8);
  A := TArr(C);
  A := TArr(B);
  S32 := Integer(A);
  C := Char(A);
  B := Boolean(A);
  Pr := TProc(S32);
  Pr := TProc(C);
  FI := TFuncI(B);
  S32 := Integer(Pr);
  NI := NativeInt(Pr);
  S32 := Integer(FI);
  S32 := Integer(FS);
  NI := NativeInt(FS);
  S32 := Integer(GetProc);
  M := TMeth(NI);
  M := TMeth(S32);
  M := TMeth(C);
  NI := NativeInt(M);
  R := TRef(S32);
  R := TRef(NI);
  R := TRef(C);
  RF := TRefF(U64);
  NI := NativeInt(R);
  NI := NativeInt(RF);
  S32 := Integer(GetRef);
  NI := NativeInt(GetRef);
  II := IInterface(U32);
  II := IInterface(Big);
  P := Pointer(C);
  PC := PChar(E);
  P := Pointer(LB);
  PC := PChar(AC);
  C := Char(P);
  E := TE(PC);
  LB := LongBool(P);
  B := Boolean(P);
  S := string(NativeInt(0));
  S := string(CNI);
  WS := WideString(Int64(5));
  II := IInterface(CNI);
  R := TRef(CNI);
  NI := NativeInt('abc');
  NI := NativeInt(CStr);
  S64 := Int64(CStr);
  S := string(TNI);
  NI := NativeInt(TStr);
  A := TArr(5);
  Pr := TProc(0);
  P := Pointer('A');
  S32 := Integer('a');
  string(S32) := S;
  string(NI) := S;
  Integer(S) := 5;
  NativeInt(S) := 5;
  TMeth(NI) := M;
  TRef(NI) := R;
  Integer(Pr) := 5;
  Integer(PP) := 5;
  SetI(Integer(S));
  SetNI(NativeInt(S));
  SetI(Integer(Pr));
  SetI(Integer(PP));
  TArr(S32) := A;
  Integer(A) := 5;
  Pointer(C) := P;
  B := Boolean(nil);
  C := Char(nil);
  E := TE(Pointer(1));
  PC := PChar('A');
end.
