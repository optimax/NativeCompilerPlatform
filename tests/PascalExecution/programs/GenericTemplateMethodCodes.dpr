program GenericTemplateMethodCodes;
{ A generic method's code, and a method pointer of a generic procedural type made of a TMethod, through templates (TO-DO-PAS
  "Native Pascal: A Template Method's Code, a Pointer Cast to a Generic Procedural Type and a TMethod's Method Pointer in
  Templates"; Documents/architecture/generics-v1-draft.md, section 12.10, item 10 and section 12.11, item 2's part 2): generic
  methods with a const parameter of their type parameter, an instance and a class method, whose code is taken in code that is not
  generic (@THolder.Show<Integer>, Addr) and in a generic routine (@THolder.Show<T>), at an Integer, records of 4, 8 and 12 bytes
  and a string; the code made a method pointer through TMethod of types that are not generic and of a generic one, in code that is
  not generic and in generic routines (TShow<T>(M) called, assigned, given to Assigned, its TMethod read back), the method's own
  method pointer's TMethod too, and a nil code. Whether the method is given the caller's variable (@X against the variable's
  address) where dcc64 passes it, but through a value of a generic procedural type at the record of 8 bytes, which npas passes as
  a copy (the Language Reference's section 16, item 343). dcc64 37.0's output, at -O0 and -O2. Written for these checks. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  TRec4 = record A: Integer; end;
  TRec8 = record A, B: Integer; end;
  TRec12 = record A, B, C: Integer; end;

  TIntShow = function(const X: Integer): string of object;
  TRec4Show = function(const X: TRec4): string of object;
  TRec8Show = function(const X: TRec8): string of object;
  TRec12Show = function(const X: TRec12): string of object;
  TStrShow = function(const X: string): string of object;
  TShow<T> = function(const X: T): string of object;

  THolder = class
    N: Integer;
    function Show<T>(const X: T): string;
    class function Kind<T>(const X: T): string;
  end;

  TU = class
    class function CodeOf<T>: Pointer; static;
    class function KindCode<T>: Pointer; static;
    class function CallMethod<T>(const M: TMethod; const X: T): string; static;
    class function CallMethodVar<T>(const M: TMethod; const X: T): string; static;
    class function IsSet<T>(const M: TMethod): Boolean; static;
    class function Passed<T>(const S: TShow<T>; const X: T): string; static;
    class function Given<T>(const M: TMethod; const X: T): string; static;
  end;

var
  Watched: Pointer;

function THolder.Show<T>(const X: T): string;
begin
  Result := IntToStr(SizeOf(X) + N) + BoolToStr(Pointer(@X) = Watched, True);
end;

class function THolder.Kind<T>(const X: T): string;
begin
  Result := ClassName + IntToStr(SizeOf(X)) + BoolToStr(Pointer(@X) = Watched, True);
end;

class function TU.CodeOf<T>: Pointer;
begin
  Result := @THolder.Show<T>;
end;

class function TU.KindCode<T>: Pointer;
begin
  Result := Addr(THolder.Kind<T>);
end;

class function TU.CallMethod<T>(const M: TMethod; const X: T): string;
begin
  Result := TShow<T>(M)(X);
end;

class function TU.CallMethodVar<T>(const M: TMethod; const X: T): string;
var
  S: TShow<T>;
begin
  S := TShow<T>(M);
  Result := S(X) + ' ' + BoolToStr(TMethod(S).Code = M.Code, True) + BoolToStr(TMethod(S).Data = M.Data, True) + BoolToStr(Assigned(S), True);
end;

class function TU.IsSet<T>(const M: TMethod): Boolean;
begin
  Result := Assigned(TShow<T>(M));
end;

class function TU.Passed<T>(const S: TShow<T>; const X: T): string;
begin
  Result := S(X);
end;

class function TU.Given<T>(const M: TMethod; const X: T): string;
begin
  Result := Passed<T>(TShow<T>(M), X);
end;

procedure Codes;
var
  H: THolder;
  M: TMethod;
  I: Integer;
  R4: TRec4;
  R8: TRec8;
  R12: TRec12;
  S: string;
begin
  H := THolder.Create;
  try
    H.N := 100;
    I := 1; R4.A := 2; R8.A := 3; R8.B := 4; R12.C := 5; S := 'abc';
    M.Data := H;
    M.Code := @THolder.Show<Integer>;
    Watched := @I; WriteLn('Integer: ', TIntShow(M)(I), ' ', TShow<Integer>(M)(I), ' ', TU.CallMethod<Integer>(M, I), ' ', TU.Given<Integer>(M, I));
    M.Code := @THolder.Show<TRec4>;
    Watched := @R4; WriteLn('TRec4: ', TRec4Show(M)(R4), ' ', TShow<TRec4>(M)(R4), ' ', TU.CallMethod<TRec4>(M, R4), ' ', TU.Given<TRec4>(M, R4));
    M.Code := @THolder.Show<TRec8>;
    Watched := @R8; Write('TRec8: ', TRec8Show(M)(R8), ' ');
    Watched := nil; WriteLn(TShow<TRec8>(M)(R8), ' ', TU.CallMethod<TRec8>(M, R8), ' ', TU.Given<TRec8>(M, R8));
    M.Code := Addr(THolder.Show<TRec12>);
    Watched := @R12; WriteLn('TRec12: ', TRec12Show(M)(R12), ' ', TShow<TRec12>(M)(R12), ' ', TU.CallMethod<TRec12>(M, R12), ' ', TU.Given<TRec12>(M, R12));
    M.Code := @THolder.Show<string>;
    Watched := @S; WriteLn('string: ', TStrShow(M)(S), ' ', TShow<string>(M)(S), ' ', TU.CallMethod<string>(M, S), ' ', TU.Given<string>(M, S));
    WriteLn('codes: ', @THolder.Show<Integer> = TU.CodeOf<Integer>, ' ', @THolder.Show<TRec12> = TU.CodeOf<TRec12>, ' ',
      @THolder.Show<TRec8> = TU.CodeOf<TRec8>, ' ', @THolder.Show<string> = TU.CodeOf<string>, ' ', @THolder.Show<Integer> = TU.CodeOf<TRec12>, ' ',
      TU.KindCode<TRec12> = @THolder.Kind<TRec12>);
    M.Code := TU.CodeOf<TRec12>;
    Watched := @R12; WriteLn('template code TRec12: ', TRec12Show(M)(R12), ' ', TU.CallMethodVar<TRec12>(M, R12));
    M.Code := TU.CodeOf<TRec8>;
    Watched := @R8; Write('template code TRec8: ', TRec8Show(M)(R8), ' ');
    Watched := nil; WriteLn(TU.CallMethodVar<TRec8>(M, R8));
    M.Code := TU.CodeOf<Integer>;
    Watched := @I; WriteLn('template code Integer: ', TIntShow(M)(I), ' ', TU.CallMethodVar<Integer>(M, I), ' ', TU.IsSet<Integer>(M));
    M.Data := THolder;
    M.Code := @THolder.Kind<TRec12>;
    Watched := @R12; WriteLn('class TRec12: ', TRec12Show(M)(R12), ' ', TU.CallMethod<TRec12>(M, R12));
    M.Code := TU.KindCode<Integer>;
    Watched := @I; WriteLn('class Integer: ', TIntShow(M)(I), ' ', TU.CallMethodVar<Integer>(M, I));
    M.Data := H;
    M.Code := nil;
    WriteLn('nil: ', TU.IsSet<Integer>(M), ' ', TU.IsSet<TRec8>(M), ' ', Assigned(TShow<Integer>(M)));
  finally
    H.Free;
  end;
end;

procedure Methods;
var
  H: THolder;
  M: TMethod;
  S12: TRec12Show;
  S8: TRec8Show;
  SS: TStrShow;
  R8: TRec8;
  R12: TRec12;
  S: string;
begin
  H := THolder.Create;
  try
    H.N := 200;
    R8.A := 1; R8.B := 2; R12.C := 3; S := 'x';
    S12 := H.Show<TRec12>;
    M := TMethod(S12);
    Watched := @R12; WriteLn('method TRec12: ', TU.CallMethodVar<TRec12>(M, R12), ' ', M.Code = @THolder.Show<TRec12>);
    S8 := H.Show<TRec8>;
    M := TMethod(S8);
    Watched := nil; WriteLn('method TRec8: ', TU.CallMethodVar<TRec8>(M, R8), ' ', M.Code = @THolder.Show<TRec8>);
    SS := H.Show<string>;
    M := TMethod(SS);
    Watched := @S; WriteLn('method string: ', TU.CallMethodVar<string>(M, S), ' ', M.Code = TU.CodeOf<string>);
  finally
    H.Free;
  end;
end;

begin
  try
    Codes;
    Methods;
  except
    on E: Exception do WriteLn(E.ClassName, ': ', E.Message);
  end;
  WriteLn('end');
end.

(* Output:
Integer: 104False 104False 104False 104False
TRec4: 104False 104False 104False 104False
TRec8: 108True 108False 108False 108False
TRec12: 112True 112True 112True 112True
string: 108False 108False 108False 108False
codes: TRUE TRUE TRUE TRUE FALSE TRUE
template code TRec12: 112True 112True TrueTrueTrue
template code TRec8: 108True 108False TrueTrueTrue
template code Integer: 104False 104False TrueTrueTrue TRUE
class TRec12: THolder12True THolder12True
class Integer: THolder4False THolder4False TrueTrueTrue
nil: FALSE FALSE FALSE
method TRec12: 212True TrueTrueTrue TRUE
method TRec8: 208False TrueTrueTrue TRUE
method string: 208False TrueTrueTrue TRUE
end
*)
