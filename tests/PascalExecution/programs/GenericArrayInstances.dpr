program GenericArrayInstances;
{ Generic instances of anonymous dynamic arrays and of other generic types' dynamic arrays, as dcc64 37.0 makes them (TO-DO-PAS
  "Native Pascal: An Anonymous array of X as TArray<X> in Generic Instances, as dcc64's"): TBox<array of Integer> written in
  code and in a type section is TBox<TArray<Integer>>, one class variable; a generic routine's instance inferred from a
  TArray<Integer>, a TMy<Integer> and an anonymous array of Integer is one, and so are the instances it names; a named
  array's is its own; two anonymous arrays are two instances, a routine's and a class's (TJar<array of Single> written twice);
  an array of array of Integer is TArray<TArray<Integer>>'s, but an array of TArray<Integer> declared apart is its own routine
  instance; an array of TCount is TArray<TCount>'s; of two type arguments, each such array as TArray's; TJar<TArray<T>> in two
  generic types' methods one instance for each T, not one for both types' T; Infer<array of Integer> written. An array of
  array of Integer, a TArray<TArray<Integer>> and a TArray<array of Integer> assigned to each other. }

{$APPTYPE CONSOLE}

uses
  System.TypInfo, System.SysUtils;

type
  TCount = type Integer;
  TInts = array of Integer;
  TMy<T> = array of T;

  TBox<T> = class
    class var Count: Integer;
  end;

  TJar<T> = class
    class var Count: Integer;
  end;

  TPair<K, V> = class
    class var Count: Integer;
  end;

  TUtil = class
    class procedure Infer<T>(const X: T);
    class procedure Named<T>(const X: T);
    class procedure Jar<T>(const X: T);
  end;

  TB1 = TBox<array of Double>;
  TB2 = TBox<TArray<Double>>;
  TB3 = TBox<array of Double>;

  TGo1<T> = class
    class procedure Go;
  end;

  TGo2<T> = class
    class procedure Go;
  end;

class procedure TGo1<T>.Go;
begin
  Inc(TJar<TArray<T>>.Count);
  Write(' ', TJar<TArray<T>>.Count);
end;

class procedure TGo2<T>.Go;
begin
  Inc(TJar<TArray<T>>.Count, 10);
  Write(' ', TJar<TArray<T>>.Count);
end;

class procedure TUtil.Infer<T>(const X: T);
begin
  Inc(TBox<T>.Count);
  Write(' ', TBox<T>.Count);
end;

class procedure TUtil.Named<T>(const X: T);
begin
  Write(' ', GetTypeName(TypeInfo(T)));
end;

class procedure TUtil.Jar<T>(const X: T);
begin
  Inc(TJar<T>.Count);
  Write(' ', TJar<T>.Count);
end;

var
  B: TArray<Integer>;
  D: TMy<Integer>;
  A: array of Integer;
  N: TInts;
  W1: array of Word;
  W2: array of Word;
  AA: array of array of Integer;
  TT: TArray<TArray<Integer>>;
  AT: array of TArray<Integer>;
  TA: TArray<array of Integer>;
  C1: array of TCount;
  C2: TArray<TCount>;

begin
  Inc(TBox<TArray<Integer>>.Count);
  Inc(TBox<array of Integer>.Count);
  Inc(TBox<array of Integer>.Count);
  WriteLn(TBox<TArray<Integer>>.ClassName, ' ', TBox<TArray<Integer>>.Count, ' ', TBox<array of Integer>.Count);

  Inc(TB1.Count);
  Inc(TB2.Count);
  Inc(TB3.Count, 10);
  WriteLn(TB1.Count, ' ', TB2.Count, ' ', TB3.Count, ' ', TB1 = TB2, ' ', TB2.ClassName = TB1.ClassName);

  Write('names:');
  TUtil.Named(B);
  TUtil.Named(D);
  TUtil.Named(A);
  WriteLn;
  Write('counts:');
  TUtil.Infer(B);
  TUtil.Infer(D);
  TUtil.Infer(A);
  TUtil.Infer(N);
  WriteLn(' ', TBox<TInts>.ClassName);

  Write('apart:');
  TUtil.Jar(W1);
  TUtil.Jar(W2);
  TUtil.Jar(W1);
  Inc(TJar<array of Single>.Count);
  WriteLn(' ', TJar<array of Single>.Count);

  Write('nested:');
  TUtil.Infer(AA);
  TUtil.Infer(TT);
  TUtil.Infer(AT);
  TUtil.Infer(TA);
  WriteLn(' ', TBox<TArray<TArray<Integer>>>.ClassName, ' ', TBox<TArray<TArray<Integer>>>.Count);

  Write('elements:');
  TUtil.Infer(C1);
  TUtil.Infer(C2);
  WriteLn;

  Inc(TPair<TArray<Integer>, TMy<Integer>>.Count);
  Inc(TPair<array of Integer, TArray<Integer>>.Count);
  Inc(TPair<TArray<Integer>, array of Integer>.Count);
  Inc(TPair<TMy<Integer>, TArray<Integer>>.Count);
  WriteLn(TPair<TArray<Integer>, TArray<Integer>>.ClassName, ' ', TPair<TArray<Integer>, TArray<Integer>>.Count);

  Write('parameters:');
  TGo1<Integer>.Go;
  TGo2<Integer>.Go;
  TGo2<string>.Go;
  TGo1<string>.Go;
  WriteLn;

  Write('written:');
  TUtil.Infer<array of Integer>(A);
  TUtil.Infer<TMy<Integer>>(D);
  WriteLn(' ', TBox<TArray<Integer>>.Count);

  SetLength(TT, 1);
  SetLength(TT[0], 2);
  TT[0][1] := 7;
  AA := TT;
  WriteLn(AA[0][1], ' ', Length(AA[0]));
  TT := nil;
  TT := AA;
  TA := TT;
  WriteLn(TT[0][1], ' ', TA[0][1], ' ', Pointer(TA) = Pointer(AA));
end.

(* Output:
TBox<System.TArray<System.Integer>> 3 3
2 2 10 TRUE TRUE
names: TArray<System.Integer> TArray<System.Integer> TArray<System.Integer>
counts: 4 5 6 1 TBox<GenericArrayInstances.TInts>
apart: 1 1 2 0
nested: 1 2 3 4 TBox<System.TArray<System.TArray<System.Integer>>> 4
elements: 1 2
TPair<System.TArray<System.Integer>,GenericArrayInstances.TMy<System.Integer>> 4
parameters: 1 11 10 11
written: 7 8 8
7 2
7 7 TRUE
*)
