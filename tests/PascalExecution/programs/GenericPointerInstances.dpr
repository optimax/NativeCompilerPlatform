program GenericPointerInstances;
{ Generic instances of anonymous pointer types, as dcc64 37.0 makes them (TO-DO-PAS "Native Pascal: Anonymous Pointer Types in
  Generic Instances, as dcc64's"): each call whose argument gives a type parameter an anonymous pointer type makes an instance
  of its own, the same variable's twice too, two variables declared together too, a record's field, a pointer to any type,
  an anonymous array's element given to an open array of T, a var parameter's, of two type parameters either; one call
  made again in a loop is one instance, and so is one call in a generic body, for each of the body's instances; a named
  pointer (PMine, PInteger) is one instance; an anonymous array of anonymous pointers one for each variable; two generic
  instances written in a type section of an anonymous pointer each are two; in a generic routine's instance of one, a call
  that gives its type parameter is one instance; a value through an instance's result. }

{$APPTYPE CONSOLE}

type
  PMine = ^Integer;
  TCount = type Integer;
  TRec = record A: Integer; end;
  TFoo = class end;

  TBox<T> = class
    class var Count: Integer;
  end;

  TPair<K, V> = class
    class var Count: Integer;
  end;

  TUtil = class
    class procedure Infer<T>(const X: T);
    class procedure Twice<T>(const X: T);
    class procedure Elem<T>(const A: array of T);
    class procedure Change<T>(var X: T);
    class procedure Pair<K, V>(const X: K; const Y: V);
    class function Same<T>(const A: T): T;
    class procedure Body<T>;
  end;

  TGo<T> = class
    class procedure Go;
  end;

  TB1 = TBox<^Integer>;
  TB2 = TBox<^Integer>;

  THolder = record
    F: ^Integer;
  end;

var
  I: Integer;
  Q1: ^Integer;
  Q2: ^Integer;
  Q3, Q4: ^Integer;
  M: PMine;
  PI: PInteger;
  H: THolder;
  QD: ^Double;
  QS: ^string;
  QR: ^TRec;
  QC: ^TCount;
  QQ: ^PInteger;
  QF: ^TFoo;
  QP: ^Pointer;
  AP: array of ^Integer;
  U: Pointer;

class procedure TUtil.Infer<T>(const X: T);
begin
  Inc(TBox<T>.Count);
  Write(' ', TBox<T>.Count);
end;

class procedure TUtil.Twice<T>(const X: T);
begin
  Infer(X);
  Infer(X);
end;

class procedure TUtil.Elem<T>(const A: array of T);
begin
  Inc(TBox<T>.Count);
  Write(' ', TBox<T>.Count);
end;

class procedure TUtil.Change<T>(var X: T);
begin
  Inc(TBox<T>.Count);
  Write(' ', TBox<T>.Count);
end;

class procedure TUtil.Pair<K, V>(const X: K; const Y: V);
begin
  Inc(TPair<K, V>.Count);
  Write(' ', TPair<K, V>.Count);
end;

class function TUtil.Same<T>(const A: T): T;
begin
  Result := A;
end;

class procedure TUtil.Body<T>;
begin
  Infer(Q1);
  Infer(Q1);
end;

class procedure TGo<T>.Go;
begin
  TUtil.Infer(Q1);
end;

procedure Local;
begin
  TUtil.Infer(Q1);
end;

var
  K: Integer;

begin
  I := 5;
  Q1 := @I; Q2 := @I; Q3 := @I; Q4 := @I; M := @I; PI := @I; H.F := @I;
  QD := nil; QS := nil; QR := nil; QC := nil; QQ := nil; QF := nil; QP := nil;
  Write('same:');
  TUtil.Infer(Q1);
  TUtil.Infer(Q1);
  WriteLn;
  Write('two:');
  TUtil.Infer(Q2);
  TUtil.Infer(Q2);
  WriteLn;
  Write('together:');
  TUtil.Infer(Q3);
  TUtil.Infer(Q4);
  TUtil.Infer(Q3);
  WriteLn;
  Write('named:');
  TUtil.Infer(M);
  TUtil.Infer(M);
  TUtil.Infer(PI);
  TUtil.Infer(PI);
  WriteLn;
  Write('written:');
  Inc(TB1.Count);
  Inc(TB1.Count);
  Inc(TB2.Count, 10);
  WriteLn(' ', TB1.Count, ' ', TB2.Count);
  Write('field:');
  TUtil.Infer(H.F);
  TUtil.Infer(H.F);
  WriteLn;
  Write('targets:');
  TUtil.Infer(QD);
  TUtil.Infer(QD);
  TUtil.Infer(QS);
  TUtil.Infer(QS);
  TUtil.Infer(QR);
  TUtil.Infer(QR);
  TUtil.Infer(QC);
  TUtil.Infer(QC);
  TUtil.Infer(QQ);
  TUtil.Infer(QQ);
  TUtil.Infer(QF);
  TUtil.Infer(QF);
  TUtil.Infer(QP);
  TUtil.Infer(QP);
  WriteLn;
  Write('arrays:');
  TUtil.Infer(AP);
  TUtil.Infer(AP);
  TUtil.Elem(AP);
  TUtil.Elem(AP);
  WriteLn;
  Write('var:');
  TUtil.Change(Q1);
  TUtil.Change(Q1);
  WriteLn;
  Write('pair:');
  TUtil.Pair(Q1, 5);
  TUtil.Pair(Q1, 5);
  TUtil.Pair(5, Q1);
  TUtil.Pair(5, Q1);
  WriteLn;
  Write('loop:');
  for K := 1 to 3 do TUtil.Infer(Q1);
  WriteLn;
  Write('generic:');
  TGo<Integer>.Go;
  TGo<Integer>.Go;
  TGo<string>.Go;
  Local;
  Local;
  TUtil.Body<Integer>;
  TUtil.Body<Byte>;
  WriteLn;
  Write('twice:');
  TUtil.Twice(Q1);
  TUtil.Twice(Q1);
  WriteLn;
  U := TUtil.Same(Q1);
  WriteLn('value: ', TUtil.Same(Q1)^, ' ', U = Q1, ' ', TUtil.Same(Q1) <> nil);
end.

(* Output:
same: 1 1
two: 1 1
together: 1 1 1
named: 1 2 1 2
written: 2 10
field: 1 1
targets: 1 1 1 1 1 1 1 1 1 1 1 1 1 1
arrays: 1 2 1 1
var: 1 1
pair: 1 1 1 1
loop: 1 2 3
generic: 1 2 3 1 2 1 1 2 2
twice: 1 2 1 2
value: 5 TRUE TRUE
*)
