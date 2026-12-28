program GenericTemplateComparisons;
{ A generic procedural type's const parameter of its type parameter (TO-DO-PAS "Native Pascal: A Generic Procedural Type's
  const Parameter Flagged in Templates"; Documents/architecture/generics-v1-draft.md, section 12.10, item 10): generic routines
  that take, invoke, assign, pass on and make values of System.Generics.Defaults' TComparison<T> and of generic procedural
  types of the program's own (a plain one, a method pointer's), lowered once as templates; the routines given as those values
  note their const parameter's address and change the caller's variable while they run, so that a record of 4 bytes is a copy
  and one of 12 bytes the caller's variable, through a routine, an anonymous method, a method, a class method and a template's
  routine, invoked from a template, from code that is not generic and through the run-time library's TComparer<T>.Construct;
  an instance of a string. dcc64 37.0's output. Written for these checks. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Generics.Defaults;

type
  TQuad = record A, B: Word; end;
  TTrio = record A, B, C: Integer; end;
  TOrder<T> = function(const L, R: T): Integer;
  TOrderMethod<T> = function(const L, R: T): Integer of object;

  TU = class
    class function Pick<T>(const A, B: T; const Cmp: TComparison<T>): T; static;
    class function PickBy<T>(const A, B: T; Cmp: TOrder<T>): T; static;
    class function PickWith<T>(const A, B: T; const Cmp: TOrderMethod<T>): T; static;
    class function Order<T>(const L, R: T): Integer; static;
    class function Least<T>(const A, B: T): T; static;
    class function Through<T>(const A, B: T; Cmp: TComparison<T>): Integer; static;
    class function Held<T>(const A, B: T; const Cmp: TComparison<T>): Integer; static;
  end;

  TJudge = class
    Bias: Integer;
    function CompareQuads(const L, R: TQuad): Integer;
    function CompareTrios(const L, R: TTrio): Integer;
    class function Twice(const L, R: TTrio): Integer;
  end;

var
  Q1, Q2: TQuad;
  T1, T2: TTrio;
  Seen: Pointer;
  Changed: Boolean;
  Calls: Integer;

class function TU.Pick<T>(const A, B: T; const Cmp: TComparison<T>): T;
begin
  if Cmp(A, B) <= 0 then Result := A else Result := B;
end;

class function TU.PickBy<T>(const A, B: T; Cmp: TOrder<T>): T;
begin
  if Cmp(A, B) <= 0 then Result := A else Result := B;
end;

class function TU.PickWith<T>(const A, B: T; const Cmp: TOrderMethod<T>): T;
begin
  if Cmp(A, B) <= 0 then Result := A else Result := B;
end;

class function TU.Order<T>(const L, R: T): Integer;
begin
  Seen := @L;
  Inc(Calls);
  Result := -1;
end;

class function TU.Least<T>(const A, B: T): T;
begin
  Result := Pick<T>(A, B, Order<T>);
end;

class function TU.Through<T>(const A, B: T; Cmp: TComparison<T>): Integer;
begin
  if Assigned(Cmp) then Result := Cmp(B, A) else Result := 0;
end;

class function TU.Held<T>(const A, B: T; const Cmp: TComparison<T>): Integer;
var
  C: TComparison<T>;
begin
  C := Cmp;
  Result := Through<T>(A, B, C);
end;

function CompareQuads(const L, R: TQuad): Integer;
begin
  Seen := @L;
  Q1.A := Q1.A + 100;
  Changed := L.A = Q1.A;
  Result := L.A - R.A;
end;

function CompareTrios(const L, R: TTrio): Integer;
begin
  Seen := @L;
  T1.A := T1.A + 100;
  Changed := L.A = T1.A;
  Result := L.A - R.A;
end;

function TJudge.CompareQuads(const L, R: TQuad): Integer;
begin
  Seen := @L;
  Q1.A := Q1.A + Bias;
  Changed := L.A = Q1.A;
  Result := L.A - R.A;
end;

function TJudge.CompareTrios(const L, R: TTrio): Integer;
begin
  Seen := @L;
  T1.A := T1.A + Bias;
  Changed := L.A = T1.A;
  Result := L.A - R.A;
end;

class function TJudge.Twice(const L, R: TTrio): Integer;
begin
  Seen := @L;
  T1.A := T1.A + 1;
  Changed := L.A = T1.A;
  Result := 2 * (L.A - R.A);
end;

procedure Show(const What: string; Same: Boolean; Picked: Integer);
begin
  WriteLn(What, ': ', Same, ' ', Changed, ' ', Picked);
end;

var
  J: TJudge;
  Q: TQuad;
  T: TTrio;
  C: TComparison<TTrio>;
  O: TOrder<TQuad>;
begin
  J := TJudge.Create;
  J.Bias := 10;

  Q1.A := 1; Q2.A := 50;
  Q := TU.Pick<TQuad>(Q1, Q2, CompareQuads);
  Show('quad routine', Seen = @Q1, Q.A);
  Q := TU.Pick<TQuad>(Q1, Q2, function(const L, R: TQuad): Integer
    begin
      Seen := @L; Q1.A := Q1.A + 100; Changed := L.A = Q1.A; Result := L.A - R.A;
    end);
  Show('quad anonymous', Seen = @Q1, Q.A);
  Q := TU.PickBy<TQuad>(Q1, Q2, CompareQuads);
  Show('quad plain', Seen = @Q1, Q.A);
  Q := TU.PickWith<TQuad>(Q1, Q2, J.CompareQuads);
  Show('quad method', Seen = @Q1, Q.A);
  O := CompareQuads;
  Show('quad invoked', (O(Q1, Q2) <> 0) and (Seen = @Q1), Q1.A);
  Show('quad comparer', (TComparer<TQuad>.Construct(CompareQuads).Compare(Q1, Q2) <> 0) and (Seen = @Q1), Q1.A);

  T1.A := 1; T2.A := 50;
  T := TU.Pick<TTrio>(T1, T2, CompareTrios);
  Show('trio routine', Seen = @T1, T.A);
  T := TU.Pick<TTrio>(T1, T2, function(const L, R: TTrio): Integer
    begin
      Seen := @L; T1.A := T1.A + 100; Changed := L.A = T1.A; Result := L.A - R.A;
    end);
  Show('trio anonymous', Seen = @T1, T.A);
  T := TU.PickBy<TTrio>(T1, T2, CompareTrios);
  Show('trio plain', Seen = @T1, T.A);
  T := TU.PickWith<TTrio>(T1, T2, J.CompareTrios);
  Show('trio method', Seen = @T1, T.A);
  T := TU.Pick<TTrio>(T1, T2, TJudge.Twice);
  Show('trio class method', Seen = @T1, T.A);
  C := CompareTrios;
  Show('trio invoked', (C(T1, T2) <> 0) and (Seen = @T1), T1.A);
  Show('trio comparer', (TComparer<TTrio>.Construct(CompareTrios).Compare(T1, T2) <> 0) and (Seen = @T1), T1.A);

  Changed := False;
  TU.Least<TTrio>(T1, T2);
  Show('trio least', Seen = @T1, Calls);
  TU.Pick<TTrio>(T1, T2, TU.Order<TTrio>);
  Show('trio order', Seen = @T1, Calls);
  TU.Least<TQuad>(Q1, Q2);
  Show('quad least', Seen = @Q1, Calls);
  TU.Pick<TQuad>(Q1, Q2, TU.Order<TQuad>);
  Show('quad order', Seen = @Q1, Calls);
  WriteLn('trio held: ', TU.Held<TTrio>(T1, T2, CompareTrios), ' ', Seen = @T2);
  WriteLn('quad held: ', TU.Held<TQuad>(Q1, Q2, CompareQuads), ' ', Seen = @Q2);
  WriteLn('held nil: ', TU.Held<TTrio>(T1, T2, nil));
  WriteLn('string least: ', TU.Least<string>('b', 'a'), ' ', Calls);
  WriteLn('string pick: ', TU.Pick<string>('b', 'a', function(const L, R: string): Integer
    begin
      Result := CompareStr(L, R);
    end));
  J.Free;
end.

(* Output:
quad routine: FALSE FALSE 1
quad anonymous: FALSE FALSE 50
quad plain: FALSE FALSE 50
quad method: FALSE FALSE 50
quad invoked: FALSE FALSE 411
quad comparer: FALSE FALSE 511
trio routine: TRUE TRUE 50
trio anonymous: TRUE TRUE 50
trio plain: TRUE TRUE 50
trio method: TRUE TRUE 50
trio class method: TRUE TRUE 50
trio invoked: TRUE TRUE 412
trio comparer: TRUE TRUE 512
trio least: TRUE FALSE 1
trio order: TRUE FALSE 2
quad least: FALSE FALSE 3
quad order: FALSE FALSE 4
trio held: -562 TRUE
quad held: -461 FALSE
held nil: 0
string least: b 5
string pick: a
*)
