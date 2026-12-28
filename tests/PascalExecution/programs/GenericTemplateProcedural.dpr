program GenericTemplateProcedural;
{ Generic routines lowered once, as HNIR templates, that call a value of a generic procedural type for a result of their type
  parameter or compare such values after @ (TO-DO-PAS "Native Pascal: Generic Procedural Values Compared, Typecast, Addressed
  or Called in Templates, and Template Routines as Plain Procedural Values"; Documents/architecture/generics-v1-draft.md,
  section 12.11, item 2's part 2): a TFunc<T> called with parentheses, its result assigned, passed on, chosen and dropped, at
  plain, counted and managed type arguments (a record holding a string; not a custom managed record's result); a plain procedural value and a method pointer compared with nil after @, with or
  without a const parameter of the type parameter, and with another of their type where none is const; a reference to a
  routine's @F, its variable's address. dcc64 37.0's output, at -O0 and -O2. Written for these checks. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  TTrio = record A, B, C: Integer; end;

  TNamed = record S: string; N: Integer; end;

  TPick<T> = function(const A, B: T): T;
  TPickV<T> = function(A, B: T): T;
  TKeep<T> = procedure(var A: T; const B: T) of object;
  TKeepV<T> = procedure(var A: T; B: T) of object;
  TCmp<T> = reference to function(const A, B: T): Integer;

  TU = class
    class function Made<T>(const F: TFunc<T>): T; static;
    class function MadeTwice<T>(const F: TFunc<T>): T; static;
    class function Chosen<T>(const F: TFunc<T>; const A: T): T; static;
    class procedure Dropped<T>(const F: TFunc<T>); static;
    class function Size<T>(const A: T): Integer; static;
    class function Passed<T>(const F: TFunc<T>): Integer; static;
    class function PlainNil<T>(const P, Q: TPick<T>): string; static;
    class function PlainCompared<T>(const P, Q: TPick<T>): string; static;
    class function ValueCompared<T>(const P, Q: TPickV<T>): string; static;
    class function MethodNil<T>(const K, L: TKeep<T>): string; static;
    class function MethodValueCompared<T>(const K, L: TKeepV<T>): string; static;
    class function RefCompared<T>(const F, G: TCmp<T>): string; static;
    class function PlainCode<T>(const P: TPickV<T>): Pointer; static;
    class function PlainCast<T>(const P: TPickV<T>): Pointer; static;
    class function MethodCode<T>(const K: TKeepV<T>): Pointer; static;
    class function MethodHalves<T>(const K: TKeepV<T>; Code, Data: Pointer): string; static;
  end;

  THolder = class
    N: Integer;
    procedure Keep(var A: Integer; const B: Integer);
    procedure KeepV(var A: Integer; B: Integer);
  end;


procedure THolder.Keep(var A: Integer; const B: Integer);
begin
  A := B + N;
end;

procedure THolder.KeepV(var A: Integer; B: Integer);
begin
  A := B - N;
end;

class function TU.Made<T>(const F: TFunc<T>): T;
begin
  Result := F();
end;

class function TU.MadeTwice<T>(const F: TFunc<T>): T;
var
  X: T;
begin
  X := F();
  Result := TU.Made<T>(F);
  if SizeOf(X) = 0 then Result := X;
end;

class function TU.Chosen<T>(const F: TFunc<T>; const A: T): T;
begin
  if Assigned(F) then Result := F() else Result := A;
end;

class procedure TU.Dropped<T>(const F: TFunc<T>);
begin
  F();
end;

class function TU.Size<T>(const A: T): Integer;
begin
  Result := SizeOf(A);
end;

class function TU.Passed<T>(const F: TFunc<T>): Integer;
begin
  Result := TU.Size<T>(F());
end;

class function TU.PlainNil<T>(const P, Q: TPick<T>): string;
begin
  Result := BoolToStr(@P = nil, True) + ' ' + BoolToStr(nil <> @Q, True) + ' ' + BoolToStr(Assigned(P), True);
end;

class function TU.PlainCompared<T>(const P, Q: TPick<T>): string;
begin
  Result := BoolToStr(@P = @Q, True) + ' ' + BoolToStr(@P <> @P, True);
end;

class function TU.ValueCompared<T>(const P, Q: TPickV<T>): string;
begin
  Result := BoolToStr(@P = nil, True) + ' ' + BoolToStr(@P = @Q, True) + ' ' + BoolToStr((@Q) <> (@P), True);
end;

class function TU.MethodNil<T>(const K, L: TKeep<T>): string;
begin
  Result := BoolToStr(@K = nil, True) + ' ' + BoolToStr(nil = @L, True);
end;

class function TU.MethodValueCompared<T>(const K, L: TKeepV<T>): string;
begin
  Result := BoolToStr(@K <> nil, True) + ' ' + BoolToStr(@K = @L, True) + ' ' + BoolToStr(@L <> @K, True);
end;

class function TU.RefCompared<T>(const F, G: TCmp<T>): string;
begin
  Result := BoolToStr(@F = nil, True) + ' ' + BoolToStr(@F = @G, True) + ' ' + BoolToStr(Assigned(G), True);
end;

class function TU.PlainCode<T>(const P: TPickV<T>): Pointer;
begin
  Result := @P;
end;

class function TU.PlainCast<T>(const P: TPickV<T>): Pointer;
begin
  Result := Pointer(@P);
end;

class function TU.MethodCode<T>(const K: TKeepV<T>): Pointer;
begin
  Result := @K;
end;

class function TU.MethodHalves<T>(const K: TKeepV<T>; Code, Data: Pointer): string;
begin
  Result := BoolToStr(TMethod(K).Code = Code, True) + ' ' + BoolToStr(TMethod(K).Data = Data, True);
end;

function Smaller(const A, B: Integer): Integer;
begin
  if A < B then Result := A else Result := B;
end;

function SmallerV(A, B: Integer): Integer;
begin
  if A < B then Result := A else Result := B;
end;

function Larger(const A, B: TTrio): TTrio;
begin
  if A.C > B.C then Result := A else Result := B;
end;

var
  N: Integer;

procedure ShowManaged;
var
  F: TFunc<TNamed>;
  M: TNamed;
begin
  F := function: TNamed begin Inc(N); Result.N := N * 10; Result.S := 'named' + IntToStr(N); end;
  M := TU.Made<TNamed>(F);
  WriteLn('made ', M.S, ' ', M.N);
  M := TU.Chosen<TNamed>(nil, M);
  WriteLn('chosen ', M.S, ' ', M.N, ' ', TU.MadeTwice<TNamed>(F).S);
  TU.Dropped<TNamed>(F);
  WriteLn('passed ', TU.Passed<TNamed>(F), ' ', N);
end;

var
  F1: TFunc<Integer>;
  F2: TFunc<string>;
  F3: TFunc<TTrio>;
  P1, P2: TPick<Integer>;
  R1: TPick<TTrio>;
  V1, V2: TPickV<Integer>;
  K1: TKeep<Integer>;
  KV1, KV2: TKeepV<Integer>;
  C1, C2: TCmp<Integer>;
  H, H2: THolder;
begin
  N := 5;
  F1 := function: Integer begin Inc(N); Result := N; end;
  WriteLn(TU.Made<Integer>(F1), ' ', TU.MadeTwice<Integer>(F1), ' ', TU.Chosen<Integer>(F1, 0), ' ', TU.Chosen<Integer>(nil, 42));
  TU.Dropped<Integer>(F1);
  WriteLn(N, ' ', TU.Passed<Integer>(F1), ' ', N);
  F2 := function: string begin Inc(N); Result := 'made' + IntToStr(N); end;
  WriteLn(TU.Made<string>(F2), ' ', TU.MadeTwice<string>(F2), ' ', TU.Chosen<string>(nil, 'none'), ' ', TU.Chosen<string>(F2, 'none'));
  TU.Dropped<string>(F2);
  WriteLn(N, ' ', TU.Passed<string>(F2));
  F3 := function: TTrio begin Inc(N); Result.A := 1; Result.B := 2; Result.C := N; end;
  WriteLn(TU.Made<TTrio>(F3).C, ' ', TU.MadeTwice<TTrio>(F3).C, ' ', TU.Passed<TTrio>(F3));
  ShowManaged;
  P1 := Smaller;
  P2 := nil;
  WriteLn(TU.PlainNil<Integer>(P1, P2), ' / ', TU.PlainNil<Integer>(nil, P1), ' / ', TU.PlainCompared<Integer>(P1, P1), ' / ', TU.PlainCompared<Integer>(P1, nil));
  R1 := Larger;
  WriteLn(TU.PlainNil<TTrio>(R1, nil), ' / ', TU.PlainNil<TTrio>(nil, R1));
  V1 := SmallerV;
  V2 := nil;
  WriteLn(TU.ValueCompared<Integer>(V1, V2), ' / ', TU.ValueCompared<Integer>(V1, V1), ' / ', TU.ValueCompared<Integer>(nil, V1));
  H := THolder.Create;
  H2 := THolder.Create;
  K1 := H.Keep;
  WriteLn(TU.MethodNil<Integer>(K1, nil), ' / ', TU.MethodNil<Integer>(nil, K1));
  KV1 := H.KeepV;
  KV2 := H2.KeepV;
  WriteLn(TU.MethodValueCompared<Integer>(KV1, KV1), ' / ', TU.MethodValueCompared<Integer>(KV1, KV2), ' / ', TU.MethodValueCompared<Integer>(KV1, nil));
  WriteLn(TU.PlainCode<Integer>(V1) = @SmallerV, ' ', TU.PlainCast<Integer>(V1) = @SmallerV, ' ', TU.PlainCode<Integer>(nil) = nil, ' ',
    TU.MethodCode<Integer>(KV2) = @THolder.KeepV, ' ', TU.MethodCode<Integer>(nil) = nil);
  WriteLn(TU.MethodHalves<Integer>(KV2, @THolder.KeepV, Pointer(H2)), ' ', TU.MethodHalves<Integer>(KV2, @THolder.KeepV, Pointer(H)), ' ',
    TU.MethodHalves<Integer>(nil, nil, nil));
  C1 := nil;
  C2 := function(const A, B: Integer): Integer begin Result := A - B; end;
  WriteLn(TU.RefCompared<Integer>(C1, C2), ' / ', TU.RefCompared<Integer>(C2, C2));
  H2.Free;
  H.Free;
  WriteLn('end');
end.

(* Output:
6 8 9 42
10 4 11
made12 made14 none made15
16 8
18 20 12
made named22 220
chosen named22 220 named24
passed 16 26
False False True / True True False / True False / False False
False False True / True True False
False False True / False True False / True False True
False True / True False
True True False / True True False / True False True
TRUE TRUE TRUE TRUE TRUE
True True True False True True
False False True / False False True
end
*)
