program GenericTemplateMethodPointers;
{ A method pointer of a generic procedural type built from a TMethod whose code is the method's own (TO-DO-PAS "Native Pascal:
  A Method Pointer of a Generic Procedural Type Built From a TMethod Called as Its Method Takes Its Parameters";
  Documents/architecture/generics-v1-draft.md, section 12.10, item 10): TOrderMethod<T>'s const parameters of T are passed by
  the platform's rule, a record of 8 bytes as a copy, where the method takes the caller's variable, so such a method pointer
  calls the method through the type's adapter, as one made of the method named on its object does; called from code that is
  not generic and through templates, at records of 4, 8 and 12 bytes (the 4 and 12 bytes' noting their const parameter's
  address and changing the caller's variable while they run; the 8 bytes' only their values, the copy being the Language
  Reference's section 16, item 343); a method pointer's TMethod and @ its method's code and object, made again of them, its
  half written, of a class method, of a published method's address, nil. dcc64 37.0's output. Written for these checks. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  TQuad = record A, B: Word; end;
  TPair = record A, B: Integer; end;
  TTrio = record A, B, C: Integer; end;
  TOrderMethod<T> = function(const L, R: T): Integer of object;

  TU = class
    class function PickWith<T>(const A, B: T; const Cmp: TOrderMethod<T>): T; static;
    class function Called<T>(Cmp: TOrderMethod<T>; const A, B: T): Integer; static;
  end;

{$M+}
  TJudge = class
  public
    Bias: Integer;
  published
    function CompareQuads(const L, R: TQuad): Integer;
    function ComparePairs(const L, R: TPair): Integer;
    function CompareTrios(const L, R: TTrio): Integer;
    class function TwicePairs(const L, R: TPair): Integer;
  end;
{$M-}

var
  Q1, Q2: TQuad;
  P1, P2: TPair;
  T1, T2: TTrio;
  Seen: Pointer;
  Changed: Boolean;

class function TU.PickWith<T>(const A, B: T; const Cmp: TOrderMethod<T>): T;
begin
  if Cmp(A, B) <= 0 then Result := A else Result := B;
end;

class function TU.Called<T>(Cmp: TOrderMethod<T>; const A, B: T): Integer;
begin
  Result := Cmp(A, B);
end;

function TJudge.CompareQuads(const L, R: TQuad): Integer;
begin
  Seen := @L;
  Q1.A := Q1.A + Bias;
  Changed := L.A = Q1.A;
  Result := L.A - R.A;
end;

function TJudge.ComparePairs(const L, R: TPair): Integer;
begin
  Result := (L.A - R.A) * 1000 + (L.B - R.B) + Bias;
end;

function TJudge.CompareTrios(const L, R: TTrio): Integer;
begin
  Seen := @L;
  T1.A := T1.A + Bias;
  Changed := L.A = T1.A;
  Result := L.A - R.A + L.C - R.C;
end;

class function TJudge.TwicePairs(const L, R: TPair): Integer;
begin
  Result := 2 * ((L.A - R.A) * 1000 + (L.B - R.B));
end;

procedure Show(const What: string; Same: Boolean; Value: Integer);
begin
  WriteLn(What, ': ', Same, ' ', Changed, ' ', Value);
end;

var
  J, K: TJudge;
  M, N: TMethod;
  EQ: TOrderMethod<TQuad>;
  EP, EP2: TOrderMethod<TPair>;
  ET: TOrderMethod<TTrio>;
  Q: TQuad;
  P: TPair;
  T: TTrio;
begin
  J := TJudge.Create;
  J.Bias := 10;
  K := TJudge.Create;
  K.Bias := 7;

  Q1.A := 1; Q1.B := 2; Q2.A := 50; Q2.B := 60;
  M.Code := @TJudge.CompareQuads; M.Data := J;
  EQ := TOrderMethod<TQuad>(M);
  Show('quad direct', (EQ(Q1, Q2) <> 0) and (Seen = @Q1), Q1.A);
  Q := TU.PickWith<TQuad>(Q1, Q2, EQ);
  Show('quad template', Seen = @Q1, Q.A);

  P1.A := 3; P1.B := 4; P2.A := 1; P2.B := 9;
  M.Code := @TJudge.ComparePairs; M.Data := J;
  EP := TOrderMethod<TPair>(M);
  WriteLn('pair direct: ', EP(P1, P2));
  P := TU.PickWith<TPair>(P1, P2, EP);
  WriteLn('pair template: ', P.A, ' ', P.B);
  WriteLn('pair called: ', TU.Called<TPair>(EP, P2, P1));
  WriteLn('pair data: ', TU.Called<TPair>(TOrderMethod<TPair>(M), P1, P1));

  T1.A := 1; T1.C := 5; T2.A := 50; T2.C := 6;
  M.Code := @TJudge.CompareTrios; M.Data := J;
  ET := TOrderMethod<TTrio>(M);
  Show('trio direct', (ET(T1, T2) <> 0) and (Seen = @T1), T1.A);
  T := TU.PickWith<TTrio>(T1, T2, ET);
  Show('trio template', Seen = @T1, T.A);

  EP := J.ComparePairs;
  N := TMethod(EP);
  WriteLn('pair parts: ', N.Code = @TJudge.ComparePairs, ' ', N.Data = Pointer(J), ' ', @EP = @TJudge.ComparePairs);
  EP2 := TOrderMethod<TPair>(N);
  WriteLn('pair again: ', EP2(P1, P2), ' ', TU.Called<TPair>(EP2, P1, P2));
  TMethod(EP2).Data := K;
  WriteLn('pair other: ', EP2(P1, P2), ' ', TMethod(EP2).Data = Pointer(K), ' ', TMethod(EP2).Code = @TJudge.ComparePairs);

  EP := TJudge.TwicePairs;
  N := TMethod(EP);
  WriteLn('pair class: ', EP(P1, P2), ' ', N.Data = Pointer(TJudge), ' ', N.Code = @TJudge.TwicePairs);
  EP2 := TOrderMethod<TPair>(N);
  WriteLn('pair class again: ', EP2(P1, P2), ' ', TU.Called<TPair>(EP2, P2, P1));

  M.Code := J.MethodAddress('ComparePairs'); M.Data := K;
  EP := TOrderMethod<TPair>(M);
  WriteLn('pair published: ', EP(P1, P2), ' ', TU.Called<TPair>(EP, P1, P2));

  M.Code := nil; M.Data := J;
  EP := TOrderMethod<TPair>(M);
  WriteLn('pair nil: ', Assigned(EP), ' ', TMethod(EP).Code = nil);
  EP := nil;
  WriteLn('pair nil parts: ', TMethod(EP).Code = nil, ' ', TMethod(EP).Data = nil, ' ', @EP = nil);

  K.Free;
  J.Free;
end.

(* Output:
quad direct: FALSE FALSE 11
quad template: FALSE FALSE 11
pair direct: 2005
pair template: 1 9
pair called: -1985
pair data: 10
trio direct: TRUE TRUE 11
trio template: TRUE TRUE 21
pair parts: TRUE TRUE TRUE
pair again: 2005 2005
pair other: 2002 TRUE TRUE
pair class: 3990 TRUE TRUE
pair class again: 3990 -3990
pair published: 2002 2002
pair nil: FALSE TRUE
pair nil parts: TRUE TRUE TRUE
*)
