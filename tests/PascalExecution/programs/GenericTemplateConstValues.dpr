program GenericTemplateConstValues;
{ Generic routines with a const parameter of their type parameter, lowered once as HNIR templates, named as procedural values
  and addresses, and generic procedural values of such a parameter whose code templates take (TO-DO-PAS "Native Pascal: Template
  Routines With a const T Parameter as Procedural Values, and Their Code in Templates"; Documents/architecture/generics-v1-draft.md,
  section 12.10, item 10 and section 12.11, item 2's part 2): a static routine's instances at an Integer, records of 8 and 12
  bytes and a string as values of plain procedural types and of a reference to a routine, and their addresses through @ and
  Addr, called through them and compared with the values' @; a method's and a class method's instances as method pointers of
  types that are not generic and of a generic one, made in code that is not generic and in templates, called; templates taking
  a method pointer's TMethod, comparing two after @ and giving one's @ as a Pointer, and comparing two plain procedural values
  after @ and giving one's @, at an Integer, records of 8 and 12 bytes. Whether the routine is given the caller's variable
  (@X against the variable's address) where dcc64 passes it. dcc64 37.0's output, at -O0 and -O2. Written for these checks. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  TRec8 = record A, B: Integer; end;
  TRec12 = record A, B, C: Integer; end;

  TIntFunc = function(const X: Integer): string;
  TRec8Func = function(const X: TRec8): string;
  TRec12Func = function(const X: TRec12): string;
  TStrFunc = function(const X: string): string;
  TIntRef = reference to function(const X: Integer): string;
  TIntCode = function(const X: Integer): string;

  TShow<T> = function(const X: T): string of object;
  TIntShow = function(const X: Integer): string of object;
  TRec12Show = function(const X: TRec12): string of object;
  TPick<T> = function(const A, B: T): T;

  THolder = class
    N: Integer;
    function Show<T>(const X: T): string;
    class function Kind<T>(const X: T): string;
  end;

  TU = class
    class function At<T>(const X: T): string; static;
    class function Made<T>(H: THolder; const X: T): string; static;
    class function MadeClass<T>(const X: T): string; static;
    class function Halves<T>(const K, L: TShow<T>; Data: Pointer): string; static;
    class function Same<T>(const K, L: TShow<T>): string; static;
    class function Code<T>(const K: TShow<T>): Pointer; static;
    class function PlainCompared<T>(const P, Q: TPick<T>): string; static;
    class function PlainCode<T>(const P: TPick<T>): Pointer; static;
  end;

var
  Watched: Pointer;

function THolder.Show<T>(const X: T): string;
begin
  Result := IntToStr(SizeOf(X) + N) + BoolToStr(Pointer(@X) = Watched, True);
end;

class function THolder.Kind<T>(const X: T): string;
begin
  Result := ClassName + IntToStr(SizeOf(X));
end;

class function TU.At<T>(const X: T): string;
begin
  Result := IntToStr(SizeOf(X)) + BoolToStr(Pointer(@X) = Watched, True);
end;

class function TU.Made<T>(H: THolder; const X: T): string;
var
  K: TShow<T>;
begin
  K := H.Show<T>;
  Result := K(X);
end;

class function TU.MadeClass<T>(const X: T): string;
var
  K: TShow<T>;
begin
  K := THolder.Kind<T>;
  Result := K(X);
end;

class function TU.Halves<T>(const K, L: TShow<T>; Data: Pointer): string;
begin
  Result := BoolToStr(TMethod(K).Code = TMethod(L).Code, True) + ' ' + BoolToStr(TMethod(K).Data = Data, True);
end;

class function TU.Same<T>(const K, L: TShow<T>): string;
begin
  Result := BoolToStr(@K = @L, True) + ' ' + BoolToStr(@K <> nil, True);
end;

class function TU.Code<T>(const K: TShow<T>): Pointer;
begin
  Result := @K;
end;

class function TU.PlainCompared<T>(const P, Q: TPick<T>): string;
begin
  Result := BoolToStr(@P = @Q, True) + ' ' + BoolToStr(@P <> @P, True);
end;

class function TU.PlainCode<T>(const P: TPick<T>): Pointer;
begin
  Result := @P;
end;

function Smaller(const A, B: Integer): Integer;
begin
  if A < B then Result := A else Result := B;
end;

function Larger(const A, B: TRec12): TRec12;
begin
  if A.C > B.C then Result := A else Result := B;
end;

function Wider(const A, B: TRec8): TRec8;
begin
  if A.B > B.B then Result := A else Result := B;
end;

procedure Values;
var
  PI: TIntFunc;
  P8: TRec8Func;
  P12: TRec12Func;
  PS: TStrFunc;
  RI: TIntRef;
  GI: Integer;
  G8: TRec8;
  G12: TRec12;
  GS: string;
  Code: Pointer;
begin
  GI := 3; G8.A := 1; G8.B := 2; G12.C := 5; GS := 'abc';
  PI := TU.At<Integer>;
  P8 := TU.At<TRec8>;
  P12 := TU.At<TRec12>;
  PS := TU.At<string>;
  RI := TU.At<Integer>;
  Watched := @GI; Write(PI(GI), ' ', RI(GI), ' ');
  Watched := @G12; Write(P12(G12), ' ');
  Watched := @GS; Write(PS(GS), ' ');
  Watched := nil; WriteLn(P8(G8));
  WriteLn(Assigned(PI), ' ', @PI = @TU.At<Integer>, ' ', @P12 = @TU.At<TRec12>, ' ', @P8 = @TU.At<TRec8>, ' ', @PI = @TU.At<string>);
  Code := @TU.At<Integer>;
  Watched := @GI;
  WriteLn(Code = @PI, ' ', TIntCode(Code)(GI));
  Code := Addr(TU.At<TRec12>);
  Watched := @G12;
  WriteLn(Code = @P12, ' ', TRec12Func(Code)(G12));
end;

procedure Methods;
var
  H, H2: THolder;
  SI: TIntShow;
  S12: TRec12Show;
  GI, GI2: TShow<Integer>;
  G8: TShow<TRec8>;
  G12: TShow<TRec12>;
  I: Integer;
  R8: TRec8;
  R12: TRec12;
begin
  H := THolder.Create;
  H.N := 100;
  H2 := THolder.Create;
  H2.N := 200;
  I := 1;
  R8.A := 0; R8.B := 0;
  SI := H.Show<Integer>;
  S12 := H.Show<TRec12>;
  GI := H.Show<Integer>;
  GI2 := H2.Show<Integer>;
  G8 := H.Show<TRec8>;
  G12 := H2.Show<TRec12>;
  Watched := @I; Write(SI(I), ' ', GI(I), ' ', GI2(I), ' ');
  Watched := @R12; Write(S12(R12), ' ', G12(R12), ' ');
  Watched := nil; WriteLn(G8(R8));
  Watched := @R12;
  WriteLn(TU.Made<Integer>(H, I), ' ', TU.Made<TRec12>(H2, R12), ' ', TU.Made<string>(H, 'x'), ' ', TU.MadeClass<Integer>(I), ' ',
    TU.MadeClass<TRec12>(R12));
  WriteLn(TU.Halves<Integer>(GI, GI2, H2), ' ', TU.Halves<Integer>(GI, GI, H), ' ', TU.Halves<TRec12>(G12, G12, H2), ' ', TU.Halves<TRec8>(G8, G8, H));
  WriteLn(TU.Same<Integer>(GI, GI2), ' ', TU.Same<TRec12>(G12, G12), ' ', TU.Same<TRec8>(G8, nil));
  WriteLn(TU.Code<Integer>(GI) = TMethod(GI).Code, ' ', TU.Code<TRec12>(G12) = TMethod(G12).Code, ' ', TU.Code<TRec8>(G8) = TMethod(G8).Code, ' ',
    TU.Code<Integer>(nil) = nil);
  WriteLn(TMethod(SI).Code = TMethod(GI).Code, ' ', TMethod(S12).Code = TMethod(G12).Code, ' ', TMethod(SI).Data = Pointer(H));
  H2.Free;
  H.Free;
end;

procedure Plain;
var
  P1: TPick<Integer>;
  P12: TPick<TRec12>;
  P8: TPick<TRec8>;
begin
  P1 := Smaller;
  P12 := Larger;
  P8 := Wider;
  WriteLn(TU.PlainCompared<Integer>(P1, P1), ' ', TU.PlainCompared<Integer>(P1, nil), ' ', TU.PlainCompared<TRec12>(P12, P12), ' ',
    TU.PlainCompared<TRec8>(P8, P8), ' ', TU.PlainCompared<TRec8>(nil, P8));
  WriteLn(TU.PlainCode<Integer>(P1) = @Smaller, ' ', TU.PlainCode<TRec12>(P12) = @Larger, ' ', TU.PlainCode<TRec8>(P8) = @Wider, ' ',
    TU.PlainCode<Integer>(nil) = nil);
end;

begin
  Values;
  Methods;
  Plain;
  WriteLn('end');
end.

(* Output:
4False 4False 12True 8False 8False
TRUE TRUE TRUE TRUE FALSE
TRUE 4False
TRUE 12True
104False 104False 204False 112True 212True 108False
104False 212True 108False THolder4 THolder12
True False True True True True True True
True True True True False True
TRUE TRUE TRUE TRUE
TRUE TRUE TRUE
True False False False True False True False False False
TRUE TRUE TRUE TRUE
end
*)
