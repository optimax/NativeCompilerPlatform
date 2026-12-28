program GenericRecordConvertedValues;
{ A value of a generic record's type parameter converted to the record by its class operator Implicit in the record's methods,
  at an Integer, a string and a managed record, whose values then run code of their own (TO-DO-PAS "Native Pascal: Generic
  Records' Last Forms After the Given Results"; the generics draft, Documents/architecture/generics-v1-draft.md, section 12.11,
  item 2's part 3): Result := X, Exit(X), an inline variable given X, X given to a const and a value parameter of the record, and
  Result := F(X) of a function of the type parameter. Each line logs the managed record's operators in dcc64 37.0's order. The
  output is dcc64 37.0's. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  TTracked = record
    N: Integer;
    class operator Initialize(out Dest: TTracked);
    class operator Finalize(var Dest: TTracked);
    class operator Assign(var Dest: TTracked; const [Ref] Src: TTracked);
  end;

  TConv<T> = record
    A: T;
    K: Integer;
    class operator Implicit(const X: T): TConv<T>;
    function Filled(const X: T): TConv<T>;
    function Exited(const X: T): TConv<T>;
    function Inlined(const X: T): Integer;
    function Passed(const X: T): Integer;
    function Valued(const X: T): Integer;
    function Made(const X: T): T;
    function FromCall(const X: T): TConv<T>;
    function Taken(D: TConv<T>): Integer;
    function TakenConst(const D: TConv<T>): Integer;
  end;

var
  Counter: Integer;

class operator TTracked.Initialize(out Dest: TTracked);
begin
  Inc(Counter);
  Dest.N := Counter;
  Write('I', Dest.N, ' ');
end;

class operator TTracked.Finalize(var Dest: TTracked);
begin
  Write('F', Dest.N, ' ');
end;

class operator TTracked.Assign(var Dest: TTracked; const [Ref] Src: TTracked);
begin
  Write('A', Dest.N, '<', Src.N, ' ');
end;

class operator TConv<T>.Implicit(const X: T): TConv<T>;
begin
  Write('imp ');
  Result.A := X;
  Result.K := 7;
end;

function TConv<T>.Filled(const X: T): TConv<T>;
begin
  Result := X;
  Result.K := Result.K + 1;
end;

function TConv<T>.Exited(const X: T): TConv<T>;
begin
  Exit(X);
end;

function TConv<T>.Inlined(const X: T): Integer;
begin
  var D: TConv<T> := X;
  Result := D.K;
end;

function TConv<T>.Taken(D: TConv<T>): Integer;
begin
  Result := D.K + 1;
end;

function TConv<T>.TakenConst(const D: TConv<T>): Integer;
begin
  Result := D.K + 2;
end;

function TConv<T>.Passed(const X: T): Integer;
begin
  Result := TakenConst(X);
end;

function TConv<T>.Valued(const X: T): Integer;
begin
  Result := Taken(X);
end;

function TConv<T>.Made(const X: T): T;
begin
  Result := X;
end;

function TConv<T>.FromCall(const X: T): TConv<T>;
begin
  Result := Made(X);
end;

procedure Run;
var
  D, E: TConv<Integer>;
  S, U: TConv<string>;
  R, Q: TConv<TTracked>;
  Tr: TTracked;
begin
  WriteLn;
  E := D.Filled(4);
  WriteLn('int ', E.A, ' ', E.K, ' ', D.Exited(5).K, ' ', D.Inlined(6), ' ', D.Passed(7), ' ', D.Valued(8), ' ', D.FromCall(9).A);
  U := S.Filled('s');
  WriteLn('str ', U.A, ' ', U.K, ' ', S.Exited('t').A, ' ', S.Inlined('u'), ' ', S.Passed('v'), ' ', S.Valued('w'), ' ', S.FromCall('x').A);
  WriteLn('tracked');
  Q := R.Filled(Tr);
  WriteLn;
  WriteLn('filled ', Q.K);
  WriteLn('exited ', R.Exited(Tr).K);
  WriteLn('inlined ', R.Inlined(Tr));
  WriteLn('passed ', R.Passed(Tr));
  WriteLn('valued ', R.Valued(Tr));
  WriteLn('fromcall ', R.FromCall(Tr).K);
  WriteLn('end');
end;

begin
  try
    Run;
    WriteLn;
    WriteLn('done');
  except
    on E: Exception do WriteLn(E.ClassName, ': ', E.Message);
  end;
end.

(* Output:
I1 I2 I3 
imp int 4 8 imp 7 imp 7 imp 9 imp 8 imp 9
imp str s 8 imp t imp 7 imp 9 imp 8 imp x
tracked
I4 imp A4<3 A2<4 F4 
filled 8
I5 exited I6 imp A6<3 A5<6 F6 7
F5 inlined I7 I8 imp A8<3 A7<8 F8 F7 7
passed I9 imp A9<3 F9 9
valued I10 imp A10<3 I11 A11<10 F11 F10 8
I12 fromcall I13 I14 A13<3 imp A14<13 A12<14 F14 F13 7
F12 end
F3 F2 F1 
done
*)
