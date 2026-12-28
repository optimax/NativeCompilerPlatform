program GenericTemplateNativeCasts;
{ Generic routines lowered once, as HNIR templates, that cast a pointer to native code to a generic procedural type of their type
  parameter, or give it to a variable of one by @F := P, and that compare a generic method pointer's code with a pointer (TO-DO-PAS
  "Native Pascal: A Pointer Cast to a Generic Procedural Type and a Method's Code Compared, in Templates"; Documents/architecture/
  generics-v1-draft.md, section 12.10, item 10 and section 12.11, item 2's part 2): the code a routine's address, called through
  procedural types of const and value parameters of the type parameter, beside an Integer and a Double, and returning one, at an
  Integer, a Byte, records of 1, 2, 3, 4, 8 and 12 bytes, a string, a dynamic array, an interface, a Double, an Extended, a Single, a
  Currency, a set of 64 elements and a string[7]; whether the routine is given the caller's variable (@A against the variable's
  address), but at the record of 8 bytes and the set, which npas passes as a copy through a generic procedural type (the Language
  Reference's section 16, item 343); the delegate made in a template returned, tested with Assigned, and nil; a method pointer's @
  against a TMethod's code, a pointer and nil, beside it on either side. dcc64 37.0's output, at -O0 and -O2. Written for these
  checks. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  TRec1 = record A: Byte; end;
  TRec2 = record A, B: Byte; end;
  TRec3 = record A, B, C: Byte; end;
  TRec4 = record A: Integer; end;
  TRec8 = record A, B: Integer; end;
  TRec12 = record A, B, C: Integer; end;
  TSet64 = set of 0..63;
  TS7 = string[7];

  IThing = interface
    function N: Integer;
  end;

  TThing = class(TInterfacedObject, IThing)
    FN: Integer;
    constructor Create(AN: Integer);
    function N: Integer;
  end;

  TPick<T> = function(const A, B: T): T;
  TPickV<T> = function(A, B: T): T;
  TMix<T> = function(N: Integer; const A: T; F: Double; B: T): T;
  TShow<T> = function(const X: T): string of object;
  TShowV<T> = function(X: T): string of object;

  THolder = class
    N: Integer;
    function Show<T>(const X: T): string;
    function ShowV<T>(X: T): string;
  end;

  TCodes = class
    class function Same<T>(const S: TShow<T>; const M: TMethod): string; static;
    class function SameV<T>(const S: TShowV<T>; P: Pointer): string; static;
    class function Made<T>(const M: TMethod; P: Pointer): string; static;
  end;

  TU = class
    class function Call<T>(Code: Pointer; const A, B: T): T; static;
    class function CallV<T>(Code: Pointer; A, B: T): T; static;
    class function CallMix<T>(Code: Pointer; N: Integer; const A: T; F: Double; B: T): T; static;
    class function Held<T>(Code: Pointer): TPick<T>; static;
    class function IsSet<T>(Code: Pointer): Boolean; static;
    class function Assigned2<T>(Code: Pointer; const A, B: T): T; static;
  end;

var
  WA, WB: Pointer;
  Seen: string;

constructor TThing.Create(AN: Integer);
begin
  inherited Create;
  FN := AN;
end;

function TThing.N: Integer;
begin
  Result := FN;
end;

function THolder.Show<T>(const X: T): string;
begin
  Result := IntToStr(SizeOf(X) + N);
end;

function THolder.ShowV<T>(X: T): string;
begin
  Result := IntToStr(SizeOf(X) - N);
end;

class function TCodes.Same<T>(const S: TShow<T>; const M: TMethod): string;
begin
  Result := BoolToStr(@S = M.Code, True) + BoolToStr(M.Code <> @S, True) + BoolToStr((@S) = M.Data, True);
end;

class function TCodes.SameV<T>(const S: TShowV<T>; P: Pointer): string;
begin
  Result := BoolToStr(@S = P, True) + BoolToStr(P = @S, True) + BoolToStr(@S <> P, True);
end;

class function TCodes.Made<T>(const M: TMethod; P: Pointer): string;
var
  S: TShow<T>;
begin
  S := TShow<T>(M);
  Result := BoolToStr(@S = P, True) + BoolToStr(P <> @S, True);
end;

procedure Codes;
var
  H: THolder;
  M: TMethod;
  SI: TShow<Integer>;
  S4: TShow<TRec4>;
  S8: TShow<TRec8>;
  S12: TShow<TRec12>;
  SS: TShow<string>;
  VI: TShowV<Integer>;
  V12: TShowV<TRec12>;
begin
  H := THolder.Create;
  try
    SI := H.Show<Integer>;
    M := TMethod(SI);
    WriteLn('code Integer: ', TCodes.Same<Integer>(SI, M), ' ', TCodes.Made<Integer>(M, @THolder.Show<Integer>), ' ', TCodes.Made<Integer>(M, @THolder.Show<TRec4>));
    M.Code := @THolder.Show<TRec4>;
    WriteLn('code Integer other: ', TCodes.Same<Integer>(SI, M));
    S4 := H.Show<TRec4>;
    M := TMethod(S4);
    WriteLn('code TRec4: ', TCodes.Same<TRec4>(S4, M), ' ', TCodes.Made<TRec4>(M, @THolder.Show<TRec4>));
    S8 := H.Show<TRec8>;
    M := TMethod(S8);
    WriteLn('code TRec8: ', TCodes.Same<TRec8>(S8, M), ' ', TCodes.Made<TRec8>(M, @THolder.Show<TRec8>));
    S12 := H.Show<TRec12>;
    M := TMethod(S12);
    WriteLn('code TRec12: ', TCodes.Same<TRec12>(S12, M), ' ', TCodes.Made<TRec12>(M, @THolder.Show<TRec12>), ' ', TCodes.Made<TRec12>(M, nil));
    SS := H.Show<string>;
    M := TMethod(SS);
    WriteLn('code string: ', TCodes.Same<string>(SS, M), ' ', TCodes.Made<string>(M, @THolder.Show<string>));
    VI := H.ShowV<Integer>;
    V12 := H.ShowV<TRec12>;
    WriteLn('code value: ', TCodes.SameV<Integer>(VI, @THolder.ShowV<Integer>), ' ', TCodes.SameV<Integer>(VI, nil), ' ',
      TCodes.SameV<TRec12>(V12, @THolder.ShowV<TRec12>), ' ', TCodes.SameV<TRec12>(nil, nil), ' ', TCodes.SameV<Integer>(nil, @THolder.ShowV<Integer>));
    M.Code := nil;
    M.Data := nil;
    WriteLn('code nil: ', TCodes.Same<Integer>(nil, M), ' ', TCodes.Made<Integer>(M, nil));
  finally
    H.Free;
  end;
end;

procedure Note(PA, PB: Pointer);
begin
  Seen := BoolToStr(PA = WA, True) + BoolToStr(PB = WB, True);
end;

class function TU.Call<T>(Code: Pointer; const A, B: T): T;
begin
  Result := TPick<T>(Code)(A, B);
end;

class function TU.CallV<T>(Code: Pointer; A, B: T): T;
begin
  Result := TPickV<T>(Code)(A, B);
end;

class function TU.CallMix<T>(Code: Pointer; N: Integer; const A: T; F: Double; B: T): T;
begin
  Result := TMix<T>(Code)(N, A, F, B);
end;

class function TU.Held<T>(Code: Pointer): TPick<T>;
begin
  Result := TPick<T>(Code);
end;

class function TU.IsSet<T>(Code: Pointer): Boolean;
begin
  Result := Assigned(TPick<T>(Code));
end;

class function TU.Assigned2<T>(Code: Pointer; const A, B: T): T;
var
  F: TPick<T>;
begin
  @F := Code;
  Result := F(A, B);
end;

function PickI(const A, B: Integer): Integer; begin Note(@A, @B); if A > B then Result := A else Result := B; end;
function PickIV(A, B: Integer): Integer; begin Note(@A, @B); if A > B then Result := A else Result := B; end;
function MixI(N: Integer; const A: Integer; F: Double; B: Integer): Integer; begin Note(@A, @B); Result := N * 1000 + Round(F) * 100 + A * 10 + B; end;

function PickB(const A, B: Byte): Byte; begin Note(@A, @B); if A > B then Result := A else Result := B; end;
function PickBV(A, B: Byte): Byte; begin Note(@A, @B); if A > B then Result := A else Result := B; end;
function MixB(N: Integer; const A: Byte; F: Double; B: Byte): Byte; begin Note(@A, @B); Result := N + Round(F) + A + B; end;

function Pick1(const A, B: TRec1): TRec1; begin Note(@A, @B); if A.A > B.A then Result := A else Result := B; end;
function Pick1V(A, B: TRec1): TRec1; begin Note(@A, @B); if A.A > B.A then Result := A else Result := B; end;
function Mix1(N: Integer; const A: TRec1; F: Double; B: TRec1): TRec1; begin Note(@A, @B); Result.A := N + Round(F) + A.A + B.A; end;

function Pick2(const A, B: TRec2): TRec2; begin Note(@A, @B); if A.B > B.B then Result := A else Result := B; end;
function Pick2V(A, B: TRec2): TRec2; begin Note(@A, @B); if A.B > B.B then Result := A else Result := B; end;
function Mix2(N: Integer; const A: TRec2; F: Double; B: TRec2): TRec2; begin Note(@A, @B); Result.A := N + Round(F); Result.B := A.B + B.B; end;

function Pick3(const A, B: TRec3): TRec3; begin Note(@A, @B); if A.C > B.C then Result := A else Result := B; end;
function Pick3V(A, B: TRec3): TRec3; begin Note(@A, @B); if A.C > B.C then Result := A else Result := B; end;
function Mix3(N: Integer; const A: TRec3; F: Double; B: TRec3): TRec3; begin Note(@A, @B); Result.A := N; Result.B := Round(F); Result.C := A.C + B.C; end;

function Pick4(const A, B: TRec4): TRec4; begin Note(@A, @B); if A.A > B.A then Result := A else Result := B; end;
function Pick4V(A, B: TRec4): TRec4; begin Note(@A, @B); if A.A > B.A then Result := A else Result := B; end;
function Mix4(N: Integer; const A: TRec4; F: Double; B: TRec4): TRec4; begin Note(@A, @B); Result.A := N * 1000 + Round(F) * 100 + A.A * 10 + B.A; end;

function Pick8(const A, B: TRec8): TRec8; begin Note(@A, @B); if A.B > B.B then Result := A else Result := B; end;
function Pick8V(A, B: TRec8): TRec8; begin Note(@A, @B); if A.B > B.B then Result := A else Result := B; end;
function Mix8(N: Integer; const A: TRec8; F: Double; B: TRec8): TRec8; begin Note(@A, @B); Result.A := N + Round(F); Result.B := A.B + B.B; end;

function Pick12(const A, B: TRec12): TRec12; begin Note(@A, @B); if A.C > B.C then Result := A else Result := B; end;
function Pick12V(A, B: TRec12): TRec12; begin Note(@A, @B); if A.C > B.C then Result := A else Result := B; end;
function Mix12(N: Integer; const A: TRec12; F: Double; B: TRec12): TRec12; begin Note(@A, @B); Result.A := N; Result.B := Round(F); Result.C := A.C + B.C; end;

function PickS(const A, B: string): string; begin Note(@A, @B); if A > B then Result := A else Result := B; end;
function PickSV(A, B: string): string; begin Note(@A, @B); if A > B then Result := A else Result := B; end;
function MixS(N: Integer; const A: string; F: Double; B: string): string; begin Note(@A, @B); Result := IntToStr(N) + IntToStr(Round(F)) + A + B; end;

function PickA(const A, B: TArray<Integer>): TArray<Integer>; begin Note(@A, @B); if Length(A) > Length(B) then Result := A else Result := B; end;
function PickAV(A, B: TArray<Integer>): TArray<Integer>; begin Note(@A, @B); if Length(A) > Length(B) then Result := A else Result := B; end;
function MixA(N: Integer; const A: TArray<Integer>; F: Double; B: TArray<Integer>): TArray<Integer>; begin Note(@A, @B); Result := [N, Round(F), Length(A), Length(B)]; end;

function PickT(const A, B: IThing): IThing; begin Note(@A, @B); if A.N > B.N then Result := A else Result := B; end;
function PickTV(A, B: IThing): IThing; begin Note(@A, @B); if A.N > B.N then Result := A else Result := B; end;
function MixT(N: Integer; const A: IThing; F: Double; B: IThing): IThing; begin Note(@A, @B); Result := TThing.Create(N + Round(F) + A.N + B.N); end;

function PickD(const A, B: Double): Double; begin Note(@A, @B); if A > B then Result := A else Result := B; end;
function PickDV(A, B: Double): Double; begin Note(@A, @B); if A > B then Result := A else Result := B; end;
function MixD(N: Integer; const A: Double; F: Double; B: Double): Double; begin Note(@A, @B); Result := N + F + A * 10 + B * 100; end;

function PickE(const A, B: Extended): Extended; begin Note(@A, @B); if A > B then Result := A else Result := B; end;
function PickEV(A, B: Extended): Extended; begin Note(@A, @B); if A > B then Result := A else Result := B; end;
function MixE(N: Integer; const A: Extended; F: Double; B: Extended): Extended; begin Note(@A, @B); Result := N + F + A * 10 + B * 100; end;

function PickF(const A, B: Single): Single; begin Note(@A, @B); if A > B then Result := A else Result := B; end;
function PickFV(A, B: Single): Single; begin Note(@A, @B); if A > B then Result := A else Result := B; end;
function MixF(N: Integer; const A: Single; F: Double; B: Single): Single; begin Note(@A, @B); Result := N + F + A * 10 + B * 100; end;

function PickC(const A, B: Currency): Currency; begin Note(@A, @B); if A > B then Result := A else Result := B; end;
function PickCV(A, B: Currency): Currency; begin Note(@A, @B); if A > B then Result := A else Result := B; end;
function MixC(N: Integer; const A: Currency; F: Double; B: Currency): Currency; begin Note(@A, @B); Result := N + F + A * 10 + B * 100; end;

function PickSet(const A, B: TSet64): TSet64; begin Note(@A, @B); if 63 in A then Result := A else Result := B; end;
function PickSetV(A, B: TSet64): TSet64; begin Note(@A, @B); if 63 in A then Result := A else Result := B; end;
function MixSet(N: Integer; const A: TSet64; F: Double; B: TSet64): TSet64; begin Note(@A, @B); Result := A + B + [N]; if F > 1 then Include(Result, 3); end;

function PickS7(const A, B: TS7): TS7; begin Note(@A, @B); if A > B then Result := A else Result := B; end;
function PickS7V(A, B: TS7): TS7; begin Note(@A, @B); if A > B then Result := A else Result := B; end;
function MixS7(N: Integer; const A: TS7; F: Double; B: TS7): TS7; begin Note(@A, @B); Result := TS7(IntToStr(N) + IntToStr(Round(F)) + string(A) + string(B)); end;

function SetText(const S: TSet64): string;
var
  I: Integer;
begin
  Result := '';
  for I := 0 to 63 do
    if I in S then Result := Result + IntToStr(I) + ',';
end;

procedure Others;
var
  F1, F2, FR: Single;
  C1, C2, CR: Currency;
  Q1, Q2, QR: TSet64;
  T1, T2, TR: TS7;
  Line: string;
begin
  F1 := 1.5; F2 := 0.25; WA := @F1; WB := @F2;
  FR := TU.Call<Single>(@PickF, F1, F2); Line := FloatToStr(FR) + ' ' + Seen;
  FR := TU.CallV<Single>(@PickFV, F1, F2); Line := Line + ' / ' + FloatToStr(FR) + ' ' + Seen;
  FR := TU.CallMix<Single>(@MixF, 5, F1, 2.0, F2); Line := Line + ' / ' + FloatToStr(FR) + ' ' + Seen;
  WriteLn('Single: ', Line);

  C1 := 1.5; C2 := 0.25; WA := @C1; WB := @C2;
  CR := TU.Call<Currency>(@PickC, C1, C2); Line := CurrToStr(CR) + ' ' + Seen;
  CR := TU.CallV<Currency>(@PickCV, C1, C2); Line := Line + ' / ' + CurrToStr(CR) + ' ' + Seen;
  CR := TU.CallMix<Currency>(@MixC, 5, C1, 2.0, C2); Line := Line + ' / ' + CurrToStr(CR) + ' ' + Seen;
  WriteLn('Currency: ', Line);

  Q1 := [1, 63]; Q2 := [2, 40]; WA := nil; WB := nil;
  QR := TU.Call<TSet64>(@PickSet, Q1, Q2); Line := SetText(QR) + ' ' + Seen;
  QR := TU.CallV<TSet64>(@PickSetV, Q1, Q2); Line := Line + ' / ' + SetText(QR) + ' ' + Seen;
  QR := TU.CallMix<TSet64>(@MixSet, 5, Q1, 2.0, Q2); Line := Line + ' / ' + SetText(QR) + ' ' + Seen;
  WriteLn('set: ', Line);

  T1 := 'ab'; T2 := 'ac'; WA := @T1; WB := @T2;
  TR := TU.Call<TS7>(@PickS7, T1, T2); Line := string(TR) + ' ' + Seen;
  TR := TU.CallV<TS7>(@PickS7V, T1, T2); Line := Line + ' / ' + string(TR) + ' ' + Seen;
  TR := TU.CallMix<TS7>(@MixS7, 5, T1, 2.0, T2); Line := Line + ' / ' + string(TR) + ' ' + Seen;
  WriteLn('string[7]: ', Line, ' ', SizeOf(TS7));
end;

procedure Run;
var
  I1, I2, IR: Integer;
  B1, B2, BR: Byte;
  R1a, R1b, R1r: TRec1;
  R2a, R2b, R2r: TRec2;
  R3a, R3b, R3r: TRec3;
  R4a, R4b, R4r: TRec4;
  R8a, R8b, R8r: TRec8;
  R12a, R12b, R12r: TRec12;
  S1, S2, SR: string;
  A1, A2, AR: TArray<Integer>;
  T1, T2, TR: IThing;
  D1, D2, DR: Double;
  E1, E2, ER: Extended;
  P: TPick<Integer>;
  Line: string;
begin
  I1 := 3; I2 := 7; WA := @I1; WB := @I2;
  IR := TU.Call<Integer>(@PickI, I1, I2); Line := IntToStr(IR) + ' ' + Seen;
  IR := TU.CallV<Integer>(@PickIV, I1, I2); Line := Line + ' / ' + IntToStr(IR) + ' ' + Seen;
  IR := TU.CallMix<Integer>(@MixI, 5, I1, 2.0, I2); Line := Line + ' / ' + IntToStr(IR) + ' ' + Seen;
  IR := TU.Assigned2<Integer>(@PickI, I2, I1); Line := Line + ' / ' + IntToStr(IR);
  WriteLn('Integer: ', Line);

  B1 := 200; B2 := 9; WA := @B1; WB := @B2;
  BR := TU.Call<Byte>(@PickB, B1, B2); Line := IntToStr(BR) + ' ' + Seen;
  BR := TU.CallV<Byte>(@PickBV, B1, B2); Line := Line + ' / ' + IntToStr(BR) + ' ' + Seen;
  BR := TU.CallMix<Byte>(@MixB, 5, B2, 2.0, B2); Line := Line + ' / ' + IntToStr(BR) + ' ' + Seen;
  WriteLn('Byte: ', Line);

  R1a.A := 4; R1b.A := 6; WA := @R1a; WB := @R1b;
  R1r := TU.Call<TRec1>(@Pick1, R1a, R1b); Line := IntToStr(R1r.A) + ' ' + Seen;
  R1r := TU.CallV<TRec1>(@Pick1V, R1a, R1b); Line := Line + ' / ' + IntToStr(R1r.A) + ' ' + Seen;
  R1r := TU.CallMix<TRec1>(@Mix1, 5, R1a, 2.0, R1b); Line := Line + ' / ' + IntToStr(R1r.A) + ' ' + Seen;
  WriteLn('TRec1: ', Line);

  R2a.A := 1; R2a.B := 8; R2b.A := 2; R2b.B := 5; WA := @R2a; WB := @R2b;
  R2r := TU.Call<TRec2>(@Pick2, R2a, R2b); Line := IntToStr(R2r.A) + ',' + IntToStr(R2r.B) + ' ' + Seen;
  R2r := TU.CallV<TRec2>(@Pick2V, R2a, R2b); Line := Line + ' / ' + IntToStr(R2r.A) + ',' + IntToStr(R2r.B) + ' ' + Seen;
  R2r := TU.CallMix<TRec2>(@Mix2, 5, R2a, 2.0, R2b); Line := Line + ' / ' + IntToStr(R2r.A) + ',' + IntToStr(R2r.B) + ' ' + Seen;
  WriteLn('TRec2: ', Line);

  R3a.A := 1; R3a.B := 2; R3a.C := 3; R3b.A := 4; R3b.B := 5; R3b.C := 6; WA := @R3a; WB := @R3b;
  R3r := TU.Call<TRec3>(@Pick3, R3a, R3b); Line := IntToStr(R3r.A) + ',' + IntToStr(R3r.B) + ',' + IntToStr(R3r.C) + ' ' + Seen;
  R3r := TU.CallV<TRec3>(@Pick3V, R3a, R3b); Line := Line + ' / ' + IntToStr(R3r.A) + ',' + IntToStr(R3r.B) + ',' + IntToStr(R3r.C) + ' ' + Seen;
  R3r := TU.CallMix<TRec3>(@Mix3, 5, R3a, 2.0, R3b); Line := Line + ' / ' + IntToStr(R3r.A) + ',' + IntToStr(R3r.B) + ',' + IntToStr(R3r.C) + ' ' + Seen;
  WriteLn('TRec3: ', Line);

  R4a.A := 9; R4b.A := 2; WA := @R4a; WB := @R4b;
  R4r := TU.Call<TRec4>(@Pick4, R4a, R4b); Line := IntToStr(R4r.A) + ' ' + Seen;
  R4r := TU.CallV<TRec4>(@Pick4V, R4a, R4b); Line := Line + ' / ' + IntToStr(R4r.A) + ' ' + Seen;
  R4r := TU.CallMix<TRec4>(@Mix4, 5, R4a, 2.0, R4b); Line := Line + ' / ' + IntToStr(R4r.A) + ' ' + Seen;
  WriteLn('TRec4: ', Line);

  R8a.A := 1; R8a.B := 2; R8b.A := 3; R8b.B := 4; WA := nil; WB := nil;
  R8r := TU.Call<TRec8>(@Pick8, R8a, R8b); Line := IntToStr(R8r.A) + ',' + IntToStr(R8r.B) + ' ' + Seen;
  R8r := TU.CallV<TRec8>(@Pick8V, R8a, R8b); Line := Line + ' / ' + IntToStr(R8r.A) + ',' + IntToStr(R8r.B) + ' ' + Seen;
  R8r := TU.CallMix<TRec8>(@Mix8, 5, R8a, 2.0, R8b); Line := Line + ' / ' + IntToStr(R8r.A) + ',' + IntToStr(R8r.B) + ' ' + Seen;
  WriteLn('TRec8: ', Line);

  R12a.A := 1; R12a.B := 2; R12a.C := 30; R12b.A := 4; R12b.B := 5; R12b.C := 6; WA := @R12a; WB := @R12b;
  R12r := TU.Call<TRec12>(@Pick12, R12a, R12b); Line := IntToStr(R12r.A) + ',' + IntToStr(R12r.B) + ',' + IntToStr(R12r.C) + ' ' + Seen;
  R12r := TU.CallV<TRec12>(@Pick12V, R12a, R12b); Line := Line + ' / ' + IntToStr(R12r.A) + ',' + IntToStr(R12r.B) + ',' + IntToStr(R12r.C) + ' ' + Seen;
  R12r := TU.CallMix<TRec12>(@Mix12, 5, R12a, 2.0, R12b); Line := Line + ' / ' + IntToStr(R12r.A) + ',' + IntToStr(R12r.B) + ',' + IntToStr(R12r.C) + ' ' + Seen;
  R12r := TU.Assigned2<TRec12>(@Pick12, R12b, R12a); Line := Line + ' / ' + IntToStr(R12r.C);
  WriteLn('TRec12: ', Line);

  S1 := 'pear'; S2 := 'apple'; WA := @S1; WB := @S2;
  SR := TU.Call<string>(@PickS, S1, S2); Line := SR + ' ' + Seen;
  SR := TU.CallV<string>(@PickSV, S1, S2); Line := Line + ' / ' + SR + ' ' + Seen;
  SR := TU.CallMix<string>(@MixS, 5, S1, 2.0, S2); Line := Line + ' / ' + SR + ' ' + Seen;
  WriteLn('string: ', Line);

  A1 := [1, 2, 3]; A2 := [4]; WA := @A1; WB := @A2;
  AR := TU.Call<TArray<Integer>>(@PickA, A1, A2); Line := IntToStr(Length(AR)) + ' ' + Seen;
  AR := TU.CallV<TArray<Integer>>(@PickAV, A1, A2); Line := Line + ' / ' + IntToStr(Length(AR)) + ' ' + Seen;
  AR := TU.CallMix<TArray<Integer>>(@MixA, 5, A1, 2.0, A2); Line := Line + ' / ' + IntToStr(AR[0]) + IntToStr(AR[1]) + IntToStr(AR[2]) + IntToStr(AR[3]) + ' ' + Seen;
  WriteLn('array: ', Line);

  T1 := TThing.Create(11); T2 := TThing.Create(22); WA := @T1; WB := @T2;
  TR := TU.Call<IThing>(@PickT, T1, T2); Line := IntToStr(TR.N) + ' ' + Seen;
  TR := TU.CallV<IThing>(@PickTV, T1, T2); Line := Line + ' / ' + IntToStr(TR.N) + ' ' + Seen;
  TR := TU.CallMix<IThing>(@MixT, 5, T1, 2.0, T2); Line := Line + ' / ' + IntToStr(TR.N) + ' ' + Seen;
  WriteLn('interface: ', Line);
  TR := nil; T1 := nil; T2 := nil;

  D1 := 1.5; D2 := 0.25; WA := @D1; WB := @D2;
  DR := TU.Call<Double>(@PickD, D1, D2); Line := FloatToStr(DR) + ' ' + Seen;
  DR := TU.CallV<Double>(@PickDV, D1, D2); Line := Line + ' / ' + FloatToStr(DR) + ' ' + Seen;
  DR := TU.CallMix<Double>(@MixD, 5, D1, 2.0, D2); Line := Line + ' / ' + FloatToStr(DR) + ' ' + Seen;
  DR := TU.Assigned2<Double>(@PickD, D2, D1); Line := Line + ' / ' + FloatToStr(DR);
  WriteLn('Double: ', Line);

  E1 := 2.5; E2 := 0.75; WA := @E1; WB := @E2;
  ER := TU.Call<Extended>(@PickE, E1, E2); Line := FloatToStr(ER) + ' ' + Seen;
  ER := TU.CallV<Extended>(@PickEV, E1, E2); Line := Line + ' / ' + FloatToStr(ER) + ' ' + Seen;
  ER := TU.CallMix<Extended>(@MixE, 5, E1, 2.0, E2); Line := Line + ' / ' + FloatToStr(ER) + ' ' + Seen;
  WriteLn('Extended: ', Line, ' ', SizeOf(Extended));

  P := TU.Held<Integer>(@PickI);
  WA := nil; WB := nil;
  WriteLn('held: ', P(4, 5), ' ', TU.IsSet<Integer>(@PickI), ' ', TU.IsSet<Integer>(nil), ' ', Assigned(TU.Held<TRec12>(nil)));
end;

begin
  try
    Run;
    Others;
    Codes;
  except
    on E: Exception do WriteLn(E.ClassName, ': ', E.Message);
  end;
  WriteLn('end');
end.

(* Output:
Integer: 7 FalseFalse / 7 FalseFalse / 5237 FalseFalse / 7
Byte: 200 FalseFalse / 200 FalseFalse / 25 FalseFalse
TRec1: 6 FalseFalse / 6 FalseFalse / 17 FalseFalse
TRec2: 1,8 FalseFalse / 1,8 FalseFalse / 7,13 FalseFalse
TRec3: 4,5,6 TrueTrue / 4,5,6 FalseFalse / 5,2,9 TrueFalse
TRec4: 9 FalseFalse / 9 FalseFalse / 5292 FalseFalse
TRec8: 3,4 FalseFalse / 3,4 FalseFalse / 7,6 FalseFalse
TRec12: 1,2,30 TrueTrue / 1,2,30 FalseFalse / 5,2,36 TrueFalse / 30
string: pear FalseFalse / pear FalseFalse / 52pearapple FalseFalse
array: 3 FalseFalse / 3 FalseFalse / 5231 FalseFalse
interface: 22 FalseFalse / 22 FalseFalse / 40 FalseFalse
Double: 1.5 FalseFalse / 1.5 FalseFalse / 47 FalseFalse / 1.5
Extended: 2.5 FalseFalse / 2.5 FalseFalse / 107 FalseFalse 8
held: 5 TRUE FALSE FALSE
Single: 1.5 FalseFalse / 1.5 FalseFalse / 47 FalseFalse
Currency: 1.5 FalseFalse / 1.5 FalseFalse / 47 FalseFalse
set: 1,63, FalseFalse / 1,63, FalseFalse / 1,2,3,5,40,63, FalseFalse
string[7]: ac FalseFalse / ac FalseFalse / 52abac FalseFalse 8
code Integer: TrueFalseFalse TrueFalse FalseTrue
code Integer other: FalseTrueFalse
code TRec4: TrueFalseFalse TrueFalse
code TRec8: TrueFalseFalse TrueFalse
code TRec12: TrueFalseFalse TrueFalse FalseTrue
code string: TrueFalseFalse TrueFalse
code value: TrueTrueFalse FalseFalseTrue TrueTrueFalse TrueTrueFalse FalseFalseTrue
code nil: TrueFalseTrue TrueFalse
end
*)
